using System.Text;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Playback;

namespace Neradio.Core.Tests.Stations;

public sealed class TrackHistoryTests
{
    private const string A = """{"name": "A", "streams": ["https://a.example/live"]}""";
    private const string B = """{"name": "B", "streams": ["https://b.example/live"]}""";
    private const string K = """{"name": "Kitchen", "streams": ["https://k.example/live"]}""";

    private static readonly Uri ListUrl = new("https://example.org/kitchen.json");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 8, 0, 0, TimeSpan.Zero));
    private readonly MemoryFolder _folder = new();
    private readonly FakeHttp _http;
    // The newest start's.
    private string _builtIn = $"{A}, {B}";
    private FakeEngine _engine = new();
    private Player? _player;
    private UserLibrary? _library;
    private ListSources? _sources;
    private TrackHistory? _history;

    public TrackHistoryTests()
    {
        _http = new FakeHttp(_time);
    }

    // Titles heard are noted

    [Fact]
    public async Task TwoSongs()
    {
        await StartAsync();
        var station = await PlayAsync("A");

        Reports("Artist A - Song 1");
        var first = _time.GetUtcNow();
        Advance(TimeSpan.FromSeconds(5));
        Reports("Artist B - Song 2");

        var second = _time.GetUtcNow();
        Assert.Equal([new(second, "Artist B - Song 2"), new(first, "Artist A - Song 1")], _history!.Of(station));
    }

    [Fact]
    public async Task StoppedAndPlayedWithinASong()
    {
        await StartAsync();
        var station = await PlayAsync("A");
        Reports("Artist A - Song 1");
        var first = _time.GetUtcNow();
        _player!.Stop(StopKind.User);
        Advance(TimeSpan.FromMinutes(1));

        await PlayAsync("A");
        Reports("Artist A - Song 1");

        Assert.Equal([new(first, "Artist A - Song 1")], _history!.Of(station));
    }

    [Fact]
    public async Task PlayedRightAfterAStart()
    {
        await StartAsync();
        await PlayAsync("A");
        Reports("Old song");
        Advance(TimeSpan.FromDays(1));
        await StartAsync(isFollowing: false);
        var station = await PlayAsync("A");
        Reports("New song");

        await _history!.StartAsync();

        Assert.Equal(["New song", "Old song"], TitlesOf(station));
    }

    [Fact]
    public async Task SameTitleOnAnotherDay()
    {
        await StartAsync();
        var station = await PlayAsync("A");
        Reports("Song A");
        var monday = _time.GetUtcNow();
        _player!.Stop(StopKind.User);
        Advance(TimeSpan.FromDays(2));

        await PlayAsync("A");
        Reports("Song A");

        var wednesday = _time.GetUtcNow();
        Assert.Equal([new(wednesday, "Song A"), new(monday, "Song A")], _history!.Of(station));
    }

    [Fact]
    public async Task SameTitleAfterTheClockIsSetBack()
    {
        await StartAsync();
        await PlayAsync("A");
        Reports("Song A");
        SetClockBack(TimeSpan.FromDays(2));
        await StartAsync();

        var station = await PlayAsync("A");
        Reports("Song A");

        Assert.Equal(["Song A", "Song A"], TitlesOf(station));
    }

    [Fact]
    public async Task NewestTitleStaysFirstAfterTheClockIsSetBack()
    {
        await StartAsync();
        await PlayAsync("A");
        Reports("Old song");
        SetClockBack(TimeSpan.FromDays(1));
        await StartAsync();
        await PlayAsync("A");
        Reports("New song");

        await StartAsync();

        var station = await StationAsync("A");
        Assert.Equal(["New song", "Old song"], TitlesOf(station));
    }

    [Fact]
    public async Task StationThatSendsNoTitles()
    {
        await StartAsync();
        var station = await PlayAsync("A");

        Reports("   ");

        Assert.Empty(_history!.Of(station));
        Assert.False(_folder.Files.ContainsKey("history.json"));
    }

    [Fact]
    public async Task CancelledSwitch()
    {
        await StartAsync();
        var first = await PlayAsync("A");
        Reports("Artist A - Song 1");
        var other = await StationAsync("B");
        _http.Hang(other.PrimaryStream);

        _player!.Play(other);
        Advance(TimeSpan.FromSeconds(30));

        Assert.Same(first, _player.Station);
        Assert.Empty(_history!.Of(other));
        Assert.Equal(["Artist A - Song 1"], TitlesOf(first));
    }

    // How much is kept

    [Fact]
    public async Task Restart()
    {
        await StartAsync();
        await PlayAsync("A");
        Reports("Artist A - Song 1 — Ünïcode Кино");
        var at = _time.GetUtcNow();

        await StartAsync();

        var station = await StationAsync("A");
        Assert.Equal([new(at, "Artist A - Song 1 — Ünïcode Кино")], _history!.Of(station));
        Assert.Contains("Ünïcode Кино", _folder.Text("history.json"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task StationThatJoinsTheCatalog()
    {
        await StartAsync();
        await PlayAsync("A");
        Reports("Song");
        _builtIn = """{"id": "9a1d4c2e-7b3f-4e8a-8c5d-1f2e3a4b5c6d", "name": "A", "streams": ["https://other.example/live", "https://a.example/live"]}""";
        await StartAsync();
        var joined = await StationAsync("A");
        Assert.Equal(["Song"], TitlesOf(joined));
        // Only the ID ties it to what was noted before.
        _builtIn = """{"id": "9a1d4c2e-7b3f-4e8a-8c5d-1f2e3a4b5c6d", "name": "A", "streams": ["https://other.example/live"]}""";

        await StartAsync();

        var later = await StationAsync("A");
        Assert.Equal(["Song"], TitlesOf(later));
    }

    [Fact]
    public async Task AddressesChangedInTwoSteps()
    {
        _builtIn = """{"name": "A", "streams": ["https://old.example/live"]}""";
        await StartAsync();
        await PlayAsync("A");
        Reports("Song");
        _builtIn = """{"name": "A", "streams": ["https://old.example/live", "https://new.example/live"]}""";
        await StartAsync();
        _builtIn = """{"name": "A", "streams": ["https://new.example/live"]}""";

        await StartAsync();

        var station = await StationAsync("A");
        Assert.Equal(["Song"], TitlesOf(station));
    }

    [Fact]
    public async Task TwoStationsBecomeOne()
    {
        await StartAsync();
        var a = await PlayAsync("A");
        Reports("First");
        Advance(TimeSpan.FromMinutes(1));
        await PlayAsync("B");
        Reports("Second");
        Advance(TimeSpan.FromMinutes(1));
        await PlayAsync("A");
        Reports("Third");
        _builtIn = """{"name": "Both", "streams": ["https://a.example/live", "https://b.example/live"]}""";

        await StartAsync();

        var station = await StationAsync("Both");
        Assert.Equal(["Third", "Second", "First"], TitlesOf(station));
    }

    [Fact]
    public async Task TheHundredAndFirstTitle()
    {
        await StartAsync();
        var station = await PlayAsync("A");

        for (var number = 1; number <= 101; number++)
            Reports($"Song {number}");

        var titles = TitlesOf(station);
        Assert.Equal(100, titles.Length);
        Assert.Equal("Song 101", titles[0]);
        Assert.Equal("Song 2", titles[^1]);
    }

    [Fact]
    public async Task TheFiftyFirstStation()
    {
        var entries = Enumerable.Range(0, 51)
            .Select(number => $$"""{"name": "S{{number}}", "streams": ["https://s{{number}}.example/live"]}""");
        _builtIn = string.Join(", ", entries);
        await StartAsync();

        for (var number = 0; number <= 50; number++)
        {
            await PlayAsync($"S{number}");
            Reports($"Song {number}");
        }

        var first = await StationAsync("S0");
        var second = await StationAsync("S1");
        Assert.Empty(_history!.Of(first));
        Assert.Equal(["Song 1"], TitlesOf(second));
        Assert.DoesNotContain("\"Song 0\"", _folder.Text("history.json"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task StationThatRepeatsItsTitleCountsAsTheLatest()
    {
        var entries = Enumerable.Range(0, 51)
            .Select(number => $$"""{"name": "S{{number}}", "streams": ["https://s{{number}}.example/live"]}""");
        _builtIn = string.Join(", ", entries);
        await StartAsync();
        for (var number = 0; number < 50; number++)
        {
            await PlayAsync($"S{number}");
            Reports($"Song {number}");
        }

        await PlayAsync("S0");
        Reports("Song 0");
        await PlayAsync("S50");
        Reports("Song 50");

        var first = await StationAsync("S0");
        var second = await StationAsync("S1");
        Assert.Equal(["Song 0"], TitlesOf(first));
        Assert.Empty(_history!.Of(second));
    }

    // History of a station that's gone

    [Fact]
    public async Task StationOfARemovedList()
    {
        var entry = await HeardInAListAsync();
        _library!.RemoveList(entry);

        await StartAsync();

        Assert.DoesNotContain("Song", _folder.Text("history.json"), StringComparison.Ordinal);
        await AddListAsync();
        var station = await StationAsync("Kitchen");
        Assert.Empty(_history!.Of(station));
    }

    [Fact]
    public async Task RecentStationOfARemovedList()
    {
        var entry = await HeardInAListAsync();
        var station = await StationAsync("Kitchen");
        _library!.AddRecent(station);
        _library.RemoveList(entry);

        await StartAsync();

        var recent = await StationAsync("Kitchen");
        Assert.Equal(["Song"], TitlesOf(recent));
    }

    [Fact]
    public async Task StationKnownOnlyByItsEqualizerSetting()
    {
        var entry = await HeardInAListAsync();
        var station = await StationAsync("Kitchen");
        _library!.SetEqualizer(station, Preset.BuiltIn[1].Bands);
        _library.RemoveList(entry);

        await StartAsync();

        var kept = await StationAsync("Kitchen");
        Assert.Equal(["Song"], TitlesOf(kept));
    }

    [Fact]
    public async Task OwnStationInNoGroup()
    {
        await StartAsync();
        var (station, _) = _library!.AddStation(new Uri("https://mine.example/live"), "Mine");
        Play(station);
        Reports("Song");

        await StartAsync();

        var kept = await StationAsync("Mine");
        Assert.Equal(["Song"], TitlesOf(kept));
    }

    [Fact]
    public async Task CatalogThatCantBeReadAtOneStart()
    {
        _builtIn = """{"name": "Catalog one", "streams": ["https://c1.example/live"]}""";
        await StartAsync();
        await PlayAsync("Catalog one");
        Reports("Song");
        var catalog = await StationAsync("Catalog one");
        _builtIn = A;
        await StartAsync(isStarterList: true);
        Assert.Contains("Song", _folder.Text("history.json"), StringComparison.Ordinal);

        _library!.TakeInCatalog([new() { Name = catalog.Name, PrimaryStream = catalog.PrimaryStream }]);

        var station = await StationAsync("Catalog one");
        Assert.Equal(["Song"], TitlesOf(station));
    }

    [Fact]
    public async Task ListThatCantBeReadAtOneStart()
    {
        await HeardInAListAsync();
        var copy = _folder.Files.Keys.Single(name => name.StartsWith("lists/", StringComparison.Ordinal));
        var content = _folder.Files[copy];
        _folder.Put(copy, "broken");
        await StartAsync();

        _folder.Files[copy] = content;
        await StartAsync();

        var station = await StationAsync("Kitchen");
        Assert.Equal(["Song"], TitlesOf(station));
    }

    [Fact]
    public async Task ListsIndexDamaged()
    {
        await HeardInAListAsync();
        _folder.Put("lists.json", "broken");
        await StartAsync();
        await StartAsync();

        await AddListAsync();

        var station = await StationAsync("Kitchen");
        Assert.Equal(["Song"], TitlesOf(station));
    }

    [Fact]
    public async Task DeletedAndAddedAgain()
    {
        await StartAsync();
        var address = new Uri("https://mine.example/live");
        var (station, _) = _library!.AddStation(address, "Mine");
        Play(station);
        Reports("Song");

        _library.DeleteStation(station);
        // Its stream still plays, until it's deselected.
        Reports("Too late");
        _player!.Deselect(station);
        var (again, _) = _library.AddStation(address, "Mine");

        Assert.Empty(_history!.Of(station));
        Assert.Empty(_history.Of(again));
        Assert.DoesNotContain("Too late", _folder.Text("history.json"), StringComparison.Ordinal);
        await StartAsync();
        var restarted = await StationAsync("Mine");
        Assert.Empty(_history!.Of(restarted));
    }

    [Fact]
    public async Task GroupsDataDamaged()
    {
        await StartAsync();
        var (station, _) = _library!.AddStation(new Uri("https://mine.example/live"), "Mine");
        Play(station);
        Reports("Song");
        var library = _folder.Files["library.json"];
        _folder.Put("library.json", "broken");
        await StartAsync();
        await StartAsync();
        Assert.Contains("Song", _folder.Text("history.json"), StringComparison.Ordinal);

        var aside = _folder.Files.Keys.Single(name => name.StartsWith("library.", StringComparison.Ordinal) && name != "library.json");
        _folder.Files.Remove(aside);
        _folder.Files["library.json"] = library;
        await StartAsync();

        var restored = await StationAsync("Mine");
        Assert.Equal(["Song"], TitlesOf(restored));
    }

    // History that can't be saved or read

    [Fact]
    public async Task StorageIsFull()
    {
        await StartAsync();
        var station = await PlayAsync("A");
        _folder.FailWritesTo = "history.json";

        Reports("Song 1");
        Reports("Song 2");

        Assert.Equal(["Song 2", "Song 1"], TitlesOf(station));
    }

    [Theory]
    [InlineData("broken")]
    [InlineData("""{"version": 2, "stations": []}""")]
    public async Task DamagedFile(string content)
    {
        _folder.Put("history.json", content);

        await StartAsync();

        var station = await StationAsync("A");
        Assert.Empty(_history!.Of(station));
        var aside = _folder.Files.Keys.Single(name => name.StartsWith("history.", StringComparison.Ordinal));
        Assert.Equal(content, _folder.Text(aside));
        Assert.NotEqual("history.json", aside);
    }

    [Fact]
    public async Task FileHeldByAnotherProgram()
    {
        await StartAsync();
        await PlayAsync("A");
        Reports("Old song");
        var saved = _folder.Text("history.json");
        await StartWithTheFileHeldAsync();

        var station = await PlayAsync("A");
        Reports("New song");

        Assert.Equal(["New song"], TitlesOf(station));
        Assert.Equal(saved, _folder.Text("history.json"));
        await StartAsync();
        var restarted = await StationAsync("A");
        Assert.Equal(["Old song"], TitlesOf(restarted));
    }

    // Clearing

    [Fact]
    public async Task Clear()
    {
        await StartAsync();
        var a = await PlayAsync("A");
        Reports("Song A");
        var b = await PlayAsync("B");
        Reports("Song B");

        _history!.Clear(b);
        Reports("Song B");

        Assert.Empty(_history.Of(b));
        Assert.Equal(["Song A"], TitlesOf(a));
        Assert.DoesNotContain("Song B", _folder.Text("history.json"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClearThatCantBeSaved()
    {
        await StartAsync();
        var station = await PlayAsync("A");
        Reports("Song");
        _folder.FailWritesTo = "history.json";

        Assert.Throws<SaveFailedException>(() => _history!.Clear(station));

        Assert.Equal(["Song"], TitlesOf(station));
    }

    [Fact]
    public async Task ClearWhileTheSavedHistoryCantBeOpened()
    {
        _folder.Put("history.json", "held");
        await StartWithTheFileHeldAsync();
        var station = await PlayAsync("A");
        Reports("Song");

        Assert.Throws<SaveFailedException>(() => _history!.Clear(station));

        Assert.Equal(["Song"], TitlesOf(station));
        Assert.Equal("held", _folder.Text("history.json"));
    }

    // The list at ListUrl with Kitchen in it, and a title heard on it.
    private async Task<ListEntry> HeardInAListAsync()
    {
        await StartAsync();
        var entry = await AddListAsync();
        await PlayAsync("Kitchen");
        Reports("Song");
        return entry;
    }

    private async Task<ListEntry> AddListAsync()
    {
        var bytes = Encoding.UTF8.GetBytes($$"""{"version": 1, "stations": [{{K}}]}""");
        _http.Bytes(ListUrl, bytes, "application/json");
        var preparation = await _sources!.PrepareUrlAsync(ListUrl.AbsoluteUri);
        var added = _library!.AddList(preparation.List!);
        return added.Entry!;
    }

    // A start of the app over the same folder. The starter list is what's listed until a catalog is stored.
    private async Task StartAsync(bool isFollowing = true, bool isStarterList = false)
    {
        _player?.Stop(StopKind.System);
        var json = $$"""{"version": 1, "stations": [{{_builtIn}}]}""";
        if (isStarterList)
            _folder.Files.Remove("catalog.json.gz");
        else
            _folder.Files["catalog.json.gz"] = Gzip.Pack(json);
        var client = new HttpClient(_http);
        var list = new StationLibrary(new ListFile(json), _folder);
        _sources = new ListSources(client, _folder, _time);
        _library = new UserLibrary(list, _sources, _folder, _time);
        _engine = new FakeEngine();
        _player = new Player(client, _time, _engine, new Settings(_folder), _library);
        var ui = new InlineUiThread();
        _history = new TrackHistory(_player, _library, _folder, _time, ui);
        if (!isFollowing)
            return;
        await _library.GetStationsAsync();
        await _history.StartAsync();
    }

    // A start at which the history can't be opened.
    private async Task StartWithTheFileHeldAsync()
    {
        await StartAsync(isFollowing: false);
        await _library!.GetStationsAsync();
        _folder.FailOpensWith = new IOException("The file is in use.");
        await _history!.StartAsync();
        _folder.FailOpensWith = null;
    }

    private async Task<Station> StationAsync(string name)
    {
        var stations = await _library!.GetStationsAsync();
        return stations.Last(station => station.Name == name);
    }

    private async Task<Station> PlayAsync(string name)
    {
        var station = await StationAsync(name);
        Play(station);
        return station;
    }

    private void Play(Station station)
    {
        _http.Stream(station.PrimaryStream, "audio/ogg");
        _player!.Play(station);
        _http.LastBody(station.PrimaryStream).Send([1]);
        _engine.Streams[^1].Play();
    }

    // The playing stream's title, which counts at once, as an Ogg stream's does.
    private void Reports(string title) => _engine.Streams[^1].ChangeTitle(title);

    private string[] TitlesOf(Station station) => _history!.Of(station).Select(heard => heard.Title).ToArray();

    private void Advance(TimeSpan time) => _time.Advance(time);

    // As a correction of the device's clock does.
    private void SetClockBack(TimeSpan time) => _time.AdjustTime(_time.GetUtcNow() - time);
}
