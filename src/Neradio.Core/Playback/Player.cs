using Neradio.Core.Playback.Abstractions;
using Neradio.Core.Stations;

namespace Neradio.Core.Playback;

// Plays one station at a time and keeps it playing: it connects in rounds over the station's
// streams, with longer and longer waits between them, until playback stops.
public sealed class Player(HttpClient http, TimeProvider time, IAudioEngine engine, Settings settings, UserLibrary library)
{
    // Before the second round and each one after it. The last wait repeats.
    private static readonly TimeSpan[] Waits =
    [
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4),
        TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(16), TimeSpan.FromSeconds(30),
    ];
    // Audio that plays this long starts the waits over.
    private static readonly TimeSpan Settled = TimeSpan.FromSeconds(60);
    // How much audio a stall waits for: the first one, and the most any waits for.
    private static readonly TimeSpan FirstRebuffer = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan LastRebuffer = TimeSpan.FromSeconds(16);
    // How often decoding is checked on, for the ICY titles waiting for their audio.
    private static readonly TimeSpan TitlePoll = TimeSpan.FromMilliseconds(250);

    private readonly Lock _gate = new();
    private Session? _session;
    // The connection whose audio plays, or played last and may still play from its buffer.
    private Connection? _audible;
    // The station switched from: held while the selected one connects, then fading out into it.
    private Connection? _leaving;
    // Until the selected station's connection is ready, or its first round plays nothing. Its
    // connection is _leaving.
    private Hold? _held;
    private ITimer? _titlePoll;
    // A title that repeats this one isn't a title change, even after a reconnect.
    private string? _lastTitle;
    private ITimer? _sleepTimer;
    // Tells a timer set again apart from the one before it, which may still fire.
    private int _sleepTimers;
    private long _sleepStarted;
    private TimeSpan _sleepDuration;
    // While Buffering. The stream's own clears as it resumes, before the state changes.
    private TimeSpan? _waitingFor;

    public PlayerState State { get; private set; }
    public Station? Station { get; private set; }
    public string? Title { get; private set; }

    // The audio buffered ahead of what's heard.
    public TimeSpan? Buffered
    {
        get
        {
            lock (_gate)
                return _audible?.Audio?.Buffered;
        }
    }

    // How much audio the station waits for while it's Buffering.
    public TimeSpan? WaitingFor
    {
        get
        {
            lock (_gate)
                return State == PlayerState.Buffering ? _waitingFor : null;
        }
    }

    public TimeSpan? SleepTimeLeft
    {
        get
        {
            lock (_gate)
                return _sleepTimer is null ? null : _sleepDuration - time.GetElapsedTime(_sleepStarted);
        }
    }

    // The station and the title it shows, read together.
    public (Station? Station, string? Title) NowShown
    {
        get
        {
            lock (_gate)
                return (Station, Title);
        }
    }

    // With the station that reported the title. Raised outside the player's lock, on any thread.
    public event Action<Station, string>? TitleChanged;
    // Also when another station plays, and when the shown title changes, even when that isn't a
    // title change, such as an empty title. Raised like TitleChanged, so the state may have changed
    // again by the time a handler reads it.
    public event Action? StateChanged;
    // Raised after StateChanged, when a switch is cancelled: the station played couldn't be reached,
    // and the one before it is selected again.
    public event Action<Station>? SwitchCancelled;

    // Stopped, with no connection until it's played, as the last station at start. Once a station is
    // selected, as one the user played before then, it stays so.
    public void Select(Station station)
    {
        lock (_gate)
        {
            if (Station is not null)
                return;
            Station = station;
        }
        StateChanged?.Invoke();
    }

    // The station before plays on until the new one is ready, unless its connection has ended and
    // nothing of it is heard. Playing it again before then cancels the switch.
    public void Play(Station station)
    {
        CancellationTokenSource?[] runs;
        Session? session;
        lock (_gate)
        {
            // A press that came in as it was deleted. Deselect stops one that got here before it.
            if (library.IsDeleted(station))
                return;
            if (_held?.Session.Station == station)
            {
                runs = [_session!.Run];
                session = TakeBack();
            }
            else
            {
                runs = Switch();
                _lastTitle = null;
                session = Start(station);
            }
        }
        foreach (var run in runs)
            run?.Cancel();
        StateChanged?.Invoke();
        if (session is not null)
            _ = RunAsync(session);
    }

    // The station stays selected, and Play connects to its live broadcast again. An interruption
    // counts only while the station plays or connects; any other stop ends one. Only the user's
    // stop cancels the sleep timer.
    public void Stop(StopKind kind)
    {
        CancellationTokenSource?[] runs;
        bool changed;
        lock (_gate)
        {
            if (kind == StopKind.Interruption && _session is null)
                return;
            var cancelled = kind == StopKind.User && EndSleepTimer();
            runs = End();
            var before = State;
            State = kind == StopKind.Interruption ? PlayerState.Interrupted : PlayerState.Stopped;
            changed = State != before || cancelled;
        }
        foreach (var run in runs)
            run?.Cancel();
        if (changed)
            StateChanged?.Invoke();
    }

    // For a station that's deleted. The selected one stops as by the user's stop, and none is selected. The
    // one switched from falls silent, and the switch ends: the selected station goes on with nothing to go
    // back to.
    public void Deselect(Station station)
    {
        CancellationTokenSource?[] runs;
        bool isSelected;
        lock (_gate)
        {
            isSelected = Station == station;
            if (isSelected)
            {
                EndSleepTimer();
                runs = End();
                State = PlayerState.Stopped;
                Station = null;
            }
            else
                runs = [EndSwitchFrom(station)];
        }
        foreach (var run in runs)
            run?.Cancel();
        if (isSelected)
            StateChanged?.Invoke();
    }

    // The station plays again as if the user had played it, but a repeat of its last title still
    // isn't a title change.
    public void EndInterruption()
    {
        Session session;
        lock (_gate)
        {
            if (State != PlayerState.Interrupted)
                return;
            session = Start(Station!);
        }
        StateChanged?.Invoke();
        _ = RunAsync(session);
    }

    // While another app's short prompt plays. The level is read at a prompt's start, so a choice made
    // during one applies from the next. A stop gives the audio up, so the prompt's end may never come:
    // playing a station restores the volume too.
    public void Duck(bool ducked) => engine.SetVolume(ducked ? settings.PromptVolume : 1);

    // The old connection would hang until it timed out, so it's dropped even while audio still
    // arrives on it. Its buffered audio plays on. So does a held station's, whose level starts over,
    // and the selected station's first round starts over and decides the switch.
    public void NetworkChanged()
    {
        Session? session;
        CancellationTokenSource old;
        CancellationTokenSource? held = null;
        bool changed;
        lock (_gate)
        {
            session = _session;
            if (session is null)
                return;
            if (session.Attempt != _audible)
                session.Attempt?.Audio?.Dispose();
            // Its read ends only once the run is cancelled: until then, its stalls would count
            // toward the level that starts over here.
            session.Attempt = null;
            old = session.Restart();
            if (_held is not null)
            {
                _held.Session.Attempt = null;
                held = _held.Session.Restart();
            }
            changed = State is PlayerState.Playing or PlayerState.Buffering;
            if (changed)
                State = PlayerState.Reconnecting;
        }
        old.Cancel();
        held?.Cancel();
        if (changed)
            StateChanged?.Invoke();
        _ = RunAsync(session);
    }

    // Replaces a timer that runs. Raises StateChanged, as the screens show the time left.
    public void SetSleepTimer(TimeSpan duration)
    {
        lock (_gate)
        {
            _sleepTimer?.Dispose();
            _sleepStarted = time.GetTimestamp();
            _sleepDuration = duration;
            var number = ++_sleepTimers;
            _sleepTimer = time.CreateTimer(_ => SleepTimerRanOut(number), null, duration, Timeout.InfiniteTimeSpan);
        }
        StateChanged?.Invoke();
    }

    // Raises StateChanged when a timer ran.
    public void CancelSleepTimer()
    {
        bool cancelled;
        lock (_gate)
            cancelled = EndSleepTimer();
        if (cancelled)
            StateChanged?.Invoke();
    }

    // The station's streams take the bands at once, unsaved, as while a slider moves, also before it
    // has a setting of its own; with null, those of every station with none.
    public void HearBands(Station? station, float[] bands)
    {
        lock (_gate)
        {
            var reached = Connections().Where(connection => station is null ? connection.Station.Equalizer is null : connection.Station == station);
            foreach (var connection in reached)
                connection.SetBands(bands);
        }
    }

    // Saves the global setting, with null, or the station's own, which it has from then on. Every
    // stream then takes its station's bands: when the change can't be saved, the saved ones again,
    // and it throws SaveFailedException.
    public void SetBands(Station? station, float[] bands) => Save(() =>
    {
        if (station is null)
            settings.SetEqualizer(bands);
        else
            library.SetEqualizer(station, bands);
    });

    // The station plays with the global setting again, as SetBands.
    public void UseGlobal(Station station) => Save(() => library.SetEqualizer(station, null));

    // Whether the station plays, reconnects or is interrupted, it stops, and doesn't play again
    // after an interruption.
    private void SleepTimerRanOut(int number)
    {
        CancellationTokenSource?[] runs;
        lock (_gate)
        {
            // A timer set again, or cancelled, since this one fired.
            if (_sleepTimer is null || number != _sleepTimers)
                return;
            EndSleepTimer();
            runs = End();
            State = PlayerState.Stopped;
        }
        foreach (var run in runs)
            run?.Cancel();
        // Even when the station was stopped already: the timer itself ended, and the screens show it.
        StateChanged?.Invoke();
    }

    // From the primary stream, with the waits started over, at full volume.
    private Session Start(Station station)
    {
        var session = new Session(station);
        _session = session;
        engine.SetVolume(1);
        Station = station;
        State = PlayerState.Connecting;
        _titlePoll ??= time.CreateTimer(_ => ShowReachedTitles(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _titlePoll.Change(TitlePoll, TitlePoll);
        return session;
    }

    // Saved outside the lock: the library's Changed handlers take the media controls' lock, under
    // which they stop the player.
    private void Save(Action save)
    {
        try
        {
            save();
        }
        finally
        {
            lock (_gate)
            {
                foreach (var connection in Connections())
                    connection.SetBands(BandsOf(connection.Station));
            }
        }
    }

    private float[] BandsOf(Station station) => station.Equalizer ?? settings.Equalizer;

    // Under the lock: every connection whose audio is heard, or may be.
    private IEnumerable<Connection> Connections()
    {
        Connection?[] connections = [_session?.Attempt, _audible, _leaving, _held?.Session.Attempt];
        return connections
            .OfType<Connection>()
            .Distinct();
    }

    // Under the lock. False when no timer ran.
    private bool EndSleepTimer()
    {
        var ran = _sleepTimer is not null;
        _sleepTimer?.Dispose();
        _sleepTimer = null;
        return ran;
    }

    // Stops all the audio, a held station's too. The runs it returns are cancelled once out of the
    // lock: their awaits end on the cancelling thread, and take the lock again.
    private CancellationTokenSource?[] End()
    {
        var session = _session;
        var held = _held;
        _session = null;
        _held = null;
        _leaving?.Audio?.Dispose();
        _leaving = null;
        session?.Attempt?.Audio?.Dispose();
        _audible?.Audio?.Dispose();
        _audible = null;
        Title = null;
        _titlePoll?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        return [session?.Run, held?.Session.Run];
    }

    // Under the lock, before another station starts. The selected one is held while its connection
    // is open or its audio is heard; otherwise it stops. A held one stays held, and the station
    // selected since, which was never heard, stops. A station fading out stops at once. Returns the
    // runs to cancel, as End does.
    private CancellationTokenSource?[] Switch()
    {
        var session = _session;
        if (_held is not null)
        {
            session!.Attempt?.Audio?.Dispose();
            _session = null;
            return [session.Run];
        }
        if (_audible is not { } audible || audible != session!.Attempt && !audible.Audio!.IsHeard)
            return End();

        _leaving?.Audio?.Dispose();
        _leaving = audible;
        // From here, its Ogg titles wait for a cancel, which shows the last. One audible since it was
        // ready, which hasn't played yet, keeps the title its audio starts with.
        if (audible.PlayingSince is not null)
            audible.WaitingTitle = null;
        _held = new Hold(session, Title, _lastTitle);
        _session = null;
        _audible = null;
        Title = null;
        if (session.Attempt == audible)
            return [];
        // Between connections: only its play-out goes on.
        session.Attempt?.Audio?.Dispose();
        session.Attempt = null;
        return [session.Run];
    }

    // Under the lock: the held station is the selected one again, in the state it's in, with the
    // title its audio has reached, which isn't a title change. The station selected since stops.
    // Returns the held station's session if its run has ended, to run again.
    private Session? TakeBack()
    {
        var held = _held!;
        var session = held.Session;
        var audible = _leaving!;
        _session!.Attempt?.Audio?.Dispose();
        _session = session;
        _audible = audible;
        _leaving = null;
        _held = null;
        Station = session.Station;
        Title = held.Title;
        _lastTitle = held.LastTitle;
        var audio = audible.Audio!;
        var reached = audible.ReachedTitles(audio.Decoded);
        string[] waiting = audible.WaitingTitle is { } title ? [title] : [];
        Show([.. reached, .. waiting]);
        _waitingFor = audio.WaitingFor;
        State = (session.Attempt, _waitingFor) switch
        {
            (null, _) => PlayerState.Reconnecting,
            (_, null) => PlayerState.Playing,
            _ => PlayerState.Buffering,
        };
        if (session.Attempt is not null)
            return null;
        session.Renew();
        return session;
    }

    // Under the lock, once the selected station's connection is ready: the held station gives way,
    // with a crossfade if it's heard. Returns its run, to cancel.
    private CancellationTokenSource? EndHold(Connection connection)
    {
        if (_held is not { } held)
            return null;
        var leaving = _leaving!;
        if (settings.Crossfade && leaving.Audio!.IsHeard)
            leaving.Audio.Leave();
        else
        {
            leaving.Audio!.Dispose();
            _leaving = null;
        }
        _audible = connection;
        _held = null;
        return held.Session.Run;
    }

    // Under the lock, when the station switched from is this one, held or fading out. Returns its run, to
    // cancel, while it's held.
    private CancellationTokenSource? EndSwitchFrom(Station station)
    {
        if (_leaving?.Station != station)
            return null;
        var held = _held;
        _held = null;
        _leaving.Audio?.Dispose();
        _leaving = null;
        return held?.Session.Run;
    }

    // A stop or a network change has ended the run, though its token may not be cancelled yet.
    private void ThrowIfEnded(Session session, CancellationToken token)
    {
        if (_session != session || session.Run.Token != token)
            throw new OperationCanceledException(token);
    }

    private async Task RunAsync(Session session)
    {
        var token = session.Run.Token;
        try
        {
            while (true)
            {
                if (session.Rounds > 0)
                {
                    var wait = Waits[Math.Min(session.Rounds, Waits.Length) - 1];
                    await time.DelayAsync(wait, token).ConfigureAwait(false);
                }
                var played = await RoundAsync(session, token).ConfigureAwait(false);
                if (played is null && CancelSwitch(session, token))
                    return;
                bool unsupported;
                bool changed;
                lock (_gate)
                {
                    ThrowIfEnded(session, token);
                    var before = State;
                    unsupported = session.Streams.All(session.Skipped.Contains);
                    if (unsupported)
                    {
                        End();
                        State = PlayerState.Unsupported;
                    }
                    else
                    {
                        session.Rounds = played >= Settled ? 0 : session.Rounds + 1;
                        State = PlayerState.Reconnecting;
                    }
                    changed = State != before;
                }
                if (changed)
                    StateChanged?.Invoke();
                if (unsupported)
                    return;
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    // After a round that played nothing. While a station is held, that was the selected station's
    // first round, which decides the switch: it's cancelled.
    private bool CancelSwitch(Session session, CancellationToken token)
    {
        Session? renewed;
        lock (_gate)
        {
            ThrowIfEnded(session, token);
            if (_held is null)
                return false;
            renewed = TakeBack();
        }
        StateChanged?.Invoke();
        SwitchCancelled?.Invoke(session.Station);
        if (renewed is not null)
            _ = RunAsync(renewed);
        return true;
    }

    // Tries each stream once, without waits, until one plays: a playlist's streams in its place.
    // Returns how long its audio played before its connection was lost; null when none played.
    private async Task<TimeSpan?> RoundAsync(Session session, CancellationToken token)
    {
        var tried = new HashSet<Uri>();
        foreach (var url in session.RoundOrder())
        {
            var played = await ConnectAsync(session, url, tried, token).ConfigureAwait(false);
            if (played is not null)
                return played;
        }
        return null;
    }

    // A station's stream URL, or one a playlist lists: either can be a playlist, HLS included.
    private Task<TimeSpan?> ConnectAsync(Session session, Uri url, HashSet<Uri> tried, CancellationToken token) =>
        Playlists.IsPlaylist(url) ? PlaylistAsync(session, url, tried, token) : StreamAsync(session, url, tried, token);

    // Downloaded each time a round reaches it. A playlist that can't be downloaded within the
    // limit, or lists no usable stream, is a stream that failed to connect. A server that answers
    // with audio is asked again as a stream, for its titles: the URL is in tried already, so not
    // through StreamAsync.
    private async Task<TimeSpan?> PlaylistAsync(Session session, Uri url, HashSet<Uri> tried, CancellationToken token)
    {
        if (session.Skipped.Contains(url) || !tried.Add(url))
            return null;

        var (text, isAudio) = await DownloadPlaylistAsync(url, token).ConfigureAwait(false);
        if (isAudio)
            return await AttemptAsync(session, url, connection => IcyStream.ReadAsync(http, url, connection), null, token).ConfigureAwait(false);
        if (text is null)
            return null;
        if (Playlists.IsHls(text))
        {
            var hls = session.Hls(url, time);
            return await AttemptAsync(session, url, connection => hls.ReadAsync(http, url, text, connection), hls.Rewind, token).ConfigureAwait(false);
        }

        var streams = Playlists.Entries(url, text);
        foreach (var stream in streams)
        {
            var played = await ConnectAsync(session, stream, tried, token).ConfigureAwait(false);
            if (played is not null)
                return played;
        }
        if (streams.Length > 0 && streams.All(session.Skipped.Contains))
            session.Skipped.Add(url);
        return null;
    }

    private async Task<(string? Text, bool IsAudio)> DownloadPlaylistAsync(Uri url, CancellationToken token)
    {
        using var limit = new CancellationTokenSource(Connection.Limit, time);
        using var download = CancellationTokenSource.CreateLinkedTokenSource(token, limit.Token);
        try
        {
            return await Playlists.DownloadUnlessAudioAsync(http, url, download.Token).ConfigureAwait(false);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException)
        {
            token.ThrowIfCancellationRequested();
            return (null, false);
        }
    }

    private Task<TimeSpan?> StreamAsync(Session session, Uri url, HashSet<Uri> tried, CancellationToken token)
    {
        if (session.Skipped.Contains(url) || !tried.Add(url))
            return Task.FromResult<TimeSpan?>(null);
        return AttemptAsync(session, url, connection => IcyStream.ReadAsync(http, url, connection), null, token);
    }

    // The rewind is for audio dropped before it played: what it downloaded is downloaded again.
    private async Task<TimeSpan?> AttemptAsync(Session session, Uri url, Func<Connection, Task> read, Action? rewind, CancellationToken token)
    {
        using var connection = new Connection(engine, time, session.Station, token);
        connection.Ready += () => OnReady(session, connection);
        connection.Playing += () => OnPlaying(session, url, connection);
        connection.Stalled += () => OnRebuffer(session, connection, stalled: true);
        connection.Resumed += () => OnRebuffer(session, connection, stalled: false);
        connection.TitleChanged += title => OnOggTitle(connection, title);
        lock (_gate)
        {
            ThrowIfEnded(session, token);
            session.Attempt = connection;
            // From here, a change to the bands reaches it.
            connection.SetBands(BandsOf(session.Station));
        }
        try
        {
            await read(connection).ConfigureAwait(false);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException)
        {
        }

        lock (_gate)
        {
            if (session.Attempt == connection)
                session.Attempt = null;
            // Lost while it played, or while it's held or fades out, its audio plays on from the
            // buffer until another connection's plays.
            if (connection == _audible || connection == _leaving)
                connection.Audio!.PlayOut();
            else
            {
                connection.Audio?.Dispose();
                rewind?.Invoke();
            }
            ThrowIfEnded(session, token);
            if (connection.IsUnsupported)
                session.Skipped.Add(url);
            if (connection.PlayingSince is not { } since)
                return null;
            return time.GetElapsedTime(since);
        }
    }

    private void OnReady(Session session, Connection connection)
    {
        CancellationTokenSource? held;
        lock (_gate)
        {
            if (_session != session || session.Attempt != connection)
                return;
            held = EndHold(connection);
        }
        held?.Cancel();
    }

    private void OnPlaying(Session session, Uri url, Connection connection)
    {
        string[] changes;
        Station station;
        bool changed;
        CancellationTokenSource? held;
        lock (_gate)
        {
            if (session.Attempt != connection)
                return;
            // Held between its Ready and its Playing: it plays, for a cancel to take back, but shows
            // nothing.
            if (_held?.Session == session && _leaving == connection)
            {
                session.LastPlayed = url;
                connection.PlayingSince = time.GetTimestamp();
                connection.Audio!.RebufferLevel = session.Level;
                return;
            }
            if (_session != session)
                return;
            // Playing can arrive before Ready.
            held = EndHold(connection);
            changed = State != PlayerState.Playing;
            session.LastPlayed = url;
            connection.PlayingSince = time.GetTimestamp();
            // The engine plays a new stream only once the one before it has run out, so all of
            // that one's audio has been decoded. One audible since it was ready has none before it.
            var before = _audible == connection ? null : _audible;
            var rest = before?.ReachedTitles(long.MaxValue) ?? [];
            string[] waiting = connection.WaitingTitle is { } title ? [title] : [];
            var shown = Title;
            changes = Show([.. rest, .. waiting]);
            before?.Audio?.Dispose();
            _audible = connection;
            // A reconnect's stream waits for the level the lost one reached.
            connection.Audio!.RebufferLevel = session.Level;
            State = PlayerState.Playing;
            changed |= Title != shown;
            station = session.Station;
        }
        held?.Cancel();
        if (changed)
            StateChanged?.Invoke();
        RaiseTitleChanged(station, changes);
    }

    // A stall and its resume can arrive in either order, so the state comes from the stream, and only
    // the level from which event this is. Only the audible connection's count, while it's open, and
    // a held one's, which change only its level.
    private void OnRebuffer(Session session, Connection connection, bool stalled)
    {
        bool changed;
        lock (_gate)
        {
            var isHeld = _held?.Session == session && _leaving == connection;
            var isAudible = _session == session && _audible == connection;
            if (session.Attempt != connection || !isHeld && !isAudible)
                return;
            var audio = connection.Audio!;
            if (stalled)
            {
                var doubled = session.Level * 2;
                session.Level = doubled < LastRebuffer ? doubled : LastRebuffer;
                audio.RebufferLevel = session.Level;
            }
            if (isHeld)
                return;
            var before = State;
            _waitingFor = audio.WaitingFor;
            State = _waitingFor is null ? PlayerState.Playing : PlayerState.Buffering;
            changed = State != before;
        }
        if (changed)
            StateChanged?.Invoke();
    }

    // Shows each title in turn. Returns those that count as title changes.
    private string[] Show(IEnumerable<string> titles)
    {
        var changes = new List<string>();
        foreach (var title in titles)
        {
            var trimmed = title.Trim();
            Title = trimmed.Length == 0 ? null : trimmed;
            if (Title is null || Title == _lastTitle)
                continue;
            _lastTitle = Title;
            changes.Add(Title);
        }
        return changes.ToArray();
    }

    private void RaiseTitleChanged(Station station, string[] changes)
    {
        foreach (var change in changes)
            TitleChanged?.Invoke(station, change);
    }

    private void ShowReachedTitles()
    {
        string[] changes;
        Station? station;
        bool shown;
        lock (_gate)
        {
            station = Station;
            var decoded = _audible?.Audio?.Decoded ?? 0;
            var reached = _audible?.ReachedTitles(decoded) ?? [];
            var before = Title;
            changes = Show(reached);
            shown = Title != before;
        }
        if (shown)
            StateChanged?.Invoke();
        // Without a station, there are no titles either.
        RaiseTitleChanged(station!, changes);
    }

    private void OnOggTitle(Connection connection, string title)
    {
        string[] changes;
        bool shown;
        lock (_gate)
        {
            if (connection != _audible)
            {
                connection.WaitingTitle = title;
                return;
            }
            var before = Title;
            changes = Show([title]);
            shown = Title != before;
        }
        if (shown)
            StateChanged?.Invoke();
        RaiseTitleChanged(connection.Station, changes);
    }

    // One station's playback, from Play until it stops.
    private sealed class Session(Station station)
    {
        private readonly Dictionary<Uri, HlsStream> _hls = [];

        public CancellationTokenSource Run { get; private set; } = new();
        public Station Station => station;
        public Uri[] Streams { get; } = [station.PrimaryStream, .. station.AlternateStreams];
        public HashSet<Uri> Skipped { get; } = [];
        public Uri? LastPlayed { get; set; }
        // Rounds since the waits started over.
        public int Rounds { get; set; }
        public Connection? Attempt { get; set; }
        // How much audio the next stall waits for. A reconnect keeps it.
        public TimeSpan Level { get; set; } = FirstRebuffer;

        // The stream that played last first, even one a playlist listed, then the others in the
        // station's order.
        public IEnumerable<Uri> RoundOrder() =>
            LastPlayed is null ? Streams : Streams.Where(url => url != LastPlayed).Prepend(LastPlayed);

        // Kept across reconnects, so that one goes on after the last segment downloaded.
        public HlsStream Hls(Uri url, TimeProvider time)
        {
            if (!_hls.TryGetValue(url, out var hls))
            {
                hls = new HlsStream(time);
                _hls.Add(url, hls);
            }
            return hls;
        }

        // Starts the waits and the stalls' level over, in a new run. Returns the old run, to cancel.
        public CancellationTokenSource Restart()
        {
            var old = Run;
            Run = new CancellationTokenSource();
            Rounds = 0;
            Level = FirstRebuffer;
            return old;
        }

        // A run again after its own ended, with the waits and the level kept.
        public void Renew() => Run = new CancellationTokenSource();
    }

    // A station switched from, with what it showed at the switch.
    private sealed record Hold(Session Session, string? Title, string? LastTitle);
}
