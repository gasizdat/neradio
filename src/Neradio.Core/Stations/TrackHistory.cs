using System.Globalization;
using Neradio.Core.Playback;

namespace Neradio.Core.Stations;

// The titles each station reported while the user listened, kept in history.json. It follows the player
// once it's started. Every change comes on the UI's thread.
public sealed class TrackHistory(Player player, UserLibrary library, IUserDataFolder folder, TimeProvider time, IUiThread ui)
{
    private const string FileName = "history.json";
    private const int MaxTitles = 100;
    private const int MaxStations = 50;

    // A title that repeats the newest one within this is that one still on, as after a stop and a play.
    private static readonly TimeSpan SameTitle = TimeSpan.FromHours(1);

    // The station that reported a title last comes first. Replaced whole at each change, never written
    // into.
    private History[] _histories = [];
    // What the file holds, as far as this run knows.
    private byte[] _saved = TrackHistoryFile.Write([]);
    // Why the file couldn't be read. It isn't written over then.
    private Exception? _unreadable;

    // After each change, saved or not.
    public event Action? Changed;

    // The newest first; none until it's started.
    public HeardTitle[] Of(Station station) => _histories.FirstOrDefault(history => history.Station == station)?.Titles ?? [];

    // Once the stations are read. It reads the file first, so no title is written over one unread.
    public async Task StartAsync()
    {
        var stored = Read();
        await ui.RunAsync(() => Follow(stored)).ConfigureAwait(false);
    }

    // The station's title that's on doesn't come back: the player counts it as a change only once. A
    // clear that can't be saved changes nothing, and throws SaveFailedException.
    public void Clear(Station station)
    {
        var old = _histories;
        _histories = old.Where(history => history.Station != station).ToArray();
        try
        {
            Save();
        }
        catch (SaveFailedException)
        {
            _histories = old;
            throw;
        }
        Changed?.Invoke();
    }

    private void Follow(History[] stored)
    {
        var mayForget = library.MayForgetStations();
        var found = stored.Select(Find);
        _histories = Merged(found.Where(history => history.IsKnown || !mayForget));
        TrySave();

        library.ListsChanged += LookAgain;
        player.TitleChanged += OnTitle;
        var (station, title) = player.NowShown;
        if (station is not null && title is not null)
        {
            var now = time.GetUtcNow();
            Note(station, title, now);
        }
        Changed?.Invoke();
    }

    // A station that was deleted takes its history with it, and one that was kept unknown may be in the
    // list that came.
    private void LookAgain()
    {
        var histories = _histories
            .Where(history => !library.IsDeleted(history.Station))
            .Select(history => history.IsKnown ? history : Find(history));
        _histories = Merged(histories);
        TrySave();
        Changed?.Invoke();
    }

    private History Find(History history) =>
        library.Match(history.Station) is { } known ? new History(known, history.Titles, true) : history;

    // Those of one station become one, by time, in the first one's place. One alone keeps its order, as the
    // clock may have been set back between two titles.
    private static History[] Merged(IEnumerable<History> histories) =>
        histories
            .GroupBy(history => history.Station)
            .Select(same => same.Count() == 1 ? same.First() : new History(
                same.Key,
                same.SelectMany(history => history.Titles).OrderByDescending(heard => heard.At).Take(MaxTitles).ToArray(),
                same.First().IsKnown))
            .Take(MaxStations)
            .ToArray();

    // The time is the title's own, not the one the UI's thread gets to it.
    private void OnTitle(Station station, string title)
    {
        var at = time.GetUtcNow();
        _ = ui.RunAsync(() => Note(station, title, at));
    }

    private void Note(Station station, string title, DateTimeOffset at)
    {
        // Its title may still be on the way to the UI's thread.
        if (library.IsDeleted(station))
            return;
        var titles = Of(station);
        // A repeat isn't added, but its station still counts as the latest.
        var isRepeat = titles is [var newest, ..] && newest.Title == title && (at - newest.At).Duration() < SameTitle;
        if (!isRepeat)
        {
            var heard = new HeardTitle(at, title);
            titles = titles.Prepend(heard).Take(MaxTitles).ToArray();
        }
        var history = new History(station, titles, true);
        _histories = _histories
            .Where(other => other.Station != station)
            .Prepend(history)
            .Take(MaxStations)
            .ToArray();
        // One that can't be saved stays for this run, with no message, as the user changed nothing.
        TrySave();
        Changed?.Invoke();
    }

    // None when there's no file, when it's set aside, and when it can't be opened.
    private History[] Read()
    {
        try
        {
            byte[] content;
            using (var stream = folder.OpenRead(FileName))
            {
                if (stream is null)
                    return [];
                using var copy = new MemoryStream();
                stream.CopyTo(copy);
                content = copy.ToArray();
            }

            if (TrackHistoryFile.TryRead(content, out var histories))
            {
                _saved = content;
                return histories;
            }
            var stamp = time.GetUtcNow().ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);
            folder.Rename(FileName, $"history.{stamp}.json");
            return [];
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
            _unreadable = e;
            return [];
        }
    }

    private void TrySave()
    {
        try
        {
            Save();
        }
        catch (SaveFailedException)
        {
        }
    }

    // Writes only what differs from the file.
    private void Save()
    {
        if (_unreadable is not null)
            throw new SaveFailedException(_unreadable);
        var content = TrackHistoryFile.Write(_histories);
        if (content.AsSpan().SequenceEqual(_saved))
            return;
        try
        {
            folder.WriteAtomically(FileName, content);
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
            throw new SaveFailedException(e);
        }
        _saved = content;
    }

    // What a full or read-only disk throws, or a file another app holds.
    private static bool IsDiskFailure(Exception e) => e is IOException or UnauthorizedAccessException;
}
