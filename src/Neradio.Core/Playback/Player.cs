using Neradio.Core.Playback.Abstractions;
using Neradio.Core.Stations;

namespace Neradio.Core.Playback;

// Plays one station at a time and keeps it playing: it connects in rounds over the station's
// streams, with longer and longer waits between them, until playback stops.
public sealed class Player(HttpClient http, TimeProvider time, IAudioEngine engine, Settings settings)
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
    private const float DuckedVolume = 0.2f;

    private readonly Lock _gate = new();
    private Session? _session;
    // The connection whose audio plays, or played last and may still play from its buffer.
    private Connection? _audible;
    // The station switched from, whose audio plays out from its buffer into the selected one's.
    private Connection? _leaving;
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

    // Raised outside the player's lock, on any thread.
    public event Action<string>? TitleChanged;
    // Also when another station plays, and when the shown title changes, even when that isn't a
    // title change, such as an empty title. Raised like TitleChanged, so the state may have changed
    // again by the time a handler reads it.
    public event Action? StateChanged;

    // With the crossfade off, the station before stops at once. A crossfade under way finishes, as
    // its leaving audio is the engine's already.
    public void Play(Station station)
    {
        CancellationTokenSource? previous;
        Session session;
        lock (_gate)
        {
            previous = settings.Crossfade ? End(_audible) : End();
            _lastTitle = null;
            session = Start(station);
        }
        previous?.Cancel();
        StateChanged?.Invoke();
        _ = RunAsync(session);
    }

    // The station stays selected, and Play connects to its live broadcast again. An interruption
    // counts only while the station plays or connects; any other stop ends one. Only the user's
    // stop cancels the sleep timer.
    public void Stop(StopKind kind)
    {
        CancellationTokenSource? run;
        bool changed;
        lock (_gate)
        {
            if (kind == StopKind.Interruption && _session is null)
                return;
            var cancelled = kind == StopKind.User && EndSleepTimer();
            run = End();
            var before = State;
            State = kind == StopKind.Interruption ? PlayerState.Interrupted : PlayerState.Stopped;
            changed = State != before || cancelled;
        }
        run?.Cancel();
        if (changed)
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

    // While another app's short prompt plays. A stop gives the audio up, so the prompt's end may
    // never come: playing a station restores the volume too.
    public void Duck(bool ducked) => engine.SetVolume(ducked ? DuckedVolume : 1);

    // The old connection would hang until it timed out, so it's dropped even while audio still
    // arrives on it. Its buffered audio plays on.
    public void NetworkChanged()
    {
        Session? session;
        CancellationTokenSource old;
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
            changed = State is PlayerState.Playing or PlayerState.Buffering;
            if (changed)
                State = PlayerState.Reconnecting;
        }
        old.Cancel();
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

    // Whether the station plays, reconnects or is interrupted, it stops, and doesn't play again
    // after an interruption.
    private void SleepTimerRanOut(int number)
    {
        CancellationTokenSource? run;
        lock (_gate)
        {
            // A timer set again, or cancelled, since this one fired.
            if (_sleepTimer is null || number != _sleepTimers)
                return;
            EndSleepTimer();
            run = End();
            State = PlayerState.Stopped;
        }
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

    // Under the lock. False when no timer ran.
    private bool EndSleepTimer()
    {
        var ran = _sleepTimer is not null;
        _sleepTimer?.Dispose();
        _sleepTimer = null;
        return ran;
    }

    // Stops the audio, apart from the connection that leaves, if any, and the one that was leaving
    // before it stops too. The run it returns is cancelled once out of the lock: its awaits end on
    // the cancelling thread, and take the lock again.
    private CancellationTokenSource? End(Connection? leaving = null)
    {
        var session = _session;
        _session = null;
        _leaving?.Audio?.Dispose();
        _leaving = leaving;
        if (session?.Attempt != leaving)
            session?.Attempt?.Audio?.Dispose();
        if (_audible != leaving)
            _audible?.Audio?.Dispose();
        // Once the station's next connection is disposed, so the engine can't fade into it.
        leaving?.Audio?.Leave();
        _audible = null;
        Title = null;
        _titlePoll?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        return session?.Run;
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
        using var connection = new Connection(engine, time, token);
        connection.Playing += () => OnPlaying(session, url, connection);
        connection.Stalled += () => OnRebuffer(session, connection, stalled: true);
        connection.Resumed += () => OnRebuffer(session, connection, stalled: false);
        connection.TitleChanged += title => OnOggTitle(connection, title);
        lock (_gate)
        {
            ThrowIfEnded(session, token);
            session.Attempt = connection;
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
            // Lost while it played, its audio plays on from the buffer until another connection's plays.
            if (connection == _audible)
                connection.Audio!.PlayOut();
            else if (connection != _leaving)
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

    private void OnPlaying(Session session, Uri url, Connection connection)
    {
        string[] changes;
        bool changed;
        lock (_gate)
        {
            if (_session != session || session.Attempt != connection)
                return;
            changed = State != PlayerState.Playing;
            session.LastPlayed = url;
            connection.PlayingSince = time.GetTimestamp();
            // The engine plays a new stream only once the one before it has run out, so all of
            // that one's audio has been decoded.
            var rest = _audible?.ReachedTitles(long.MaxValue) ?? [];
            string[] waiting = connection.WaitingTitle is { } title ? [title] : [];
            var shown = Title;
            changes = Show([.. rest, .. waiting]);
            _audible?.Audio?.Dispose();
            _audible = connection;
            // A reconnect's stream waits for the level the lost one reached.
            connection.Audio!.RebufferLevel = session.Level;
            State = PlayerState.Playing;
            changed |= Title != shown;
        }
        if (changed)
            StateChanged?.Invoke();
        RaiseTitleChanged(changes);
    }

    // A stall and its resume can arrive in either order, so the state comes from the stream, and only
    // the level from which event this is. Only the audible connection's count, while it's open.
    private void OnRebuffer(Session session, Connection connection, bool stalled)
    {
        bool changed;
        lock (_gate)
        {
            if (_session != session || session.Attempt != connection || _audible != connection)
                return;
            var audio = connection.Audio!;
            if (stalled)
            {
                var doubled = session.Level * 2;
                session.Level = doubled < LastRebuffer ? doubled : LastRebuffer;
                audio.RebufferLevel = session.Level;
            }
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

    private void RaiseTitleChanged(string[] changes)
    {
        foreach (var change in changes)
            TitleChanged?.Invoke(change);
    }

    private void ShowReachedTitles()
    {
        string[] changes;
        bool shown;
        lock (_gate)
        {
            var decoded = _audible?.Audio?.Decoded ?? 0;
            var reached = _audible?.ReachedTitles(decoded) ?? [];
            var before = Title;
            changes = Show(reached);
            shown = Title != before;
        }
        if (shown)
            StateChanged?.Invoke();
        RaiseTitleChanged(changes);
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
        RaiseTitleChanged(changes);
    }

    // One station's playback, from Play until it stops.
    private sealed class Session(Station station)
    {
        private readonly Dictionary<Uri, HlsStream> _hls = [];

        public CancellationTokenSource Run { get; private set; } = new();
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
    }
}
