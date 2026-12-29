using System.Text;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Playback;

namespace Neradio.Core.Tests.Stations;

public sealed class StartupUpdatesTests
{
    private const string StarterList = """{"version": 1, "stations": [{"name": "Starter", "streams": ["https://s.example/live"]}]}""";
    private const string Catalog = """{"version": 1, "stations": [{"name": "Catalog one", "streams": ["https://c1.example/live"]}]}""";
    private const string K1 = """{"name": "Kitchen One", "streams": ["https://k1.example/live"]}""";
    private const string K2 = """{"name": "Kitchen Two", "streams": ["https://k2.example/live"]}""";

    private static readonly Uri ListUrl = new("https://example.org/kitchen.json");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 12, 8, 0, 0, TimeSpan.Zero));
    private readonly MemoryFolder _folder = new();
    private readonly FakeHttp _http;
    private readonly HeldUiThread _ui = new();
    // The newest start's.
    private ListSources? _sources;
    private Player? _player;

    public StartupUpdatesTests()
    {
        _http = new FakeHttp(_time);
    }

    [Fact]
    public async Task EachChangeRunsOnTheUiThread()
    {
        await AddListAsync(K1);
        _time.Advance(TimeSpan.FromHours(25));
        _http.Bytes(CatalogUpdater.CatalogUrl, Gzip.Pack(Catalog), "application/gzip");
        ServeList(K1, K2);
        var (library, updates) = await StartAsync();
        var index = _folder.Text("lists.json");
        var listRequests = ListRequests();

        var running = updates.RunAsync(CancellationToken.None);
        await SelectLastStationAsync();
        await FollowTitlesAsync();
        await _ui.WaitForStepAsync();
        Assert.True(library.ListsStarterList);
        _ui.RunNext();
        Assert.False(library.ListsStarterList);
        await _ui.WaitForStepAsync();
        Assert.Equal(listRequests, ListRequests());
        _ui.RunNext();
        await _ui.WaitForStepAsync();
        Assert.Equal(listRequests + 1, ListRequests());
        Assert.Equal(index, _folder.Text("lists.json"));
        _ui.RunNext();
        await running;

        Assert.NotEqual(index, _folder.Text("lists.json"));
        Assert.Equal(5, _ui.Ran);
    }

    [Fact]
    public async Task ListThatNeverAnswersDelaysNeitherTheFirstCatalogNorTheStations()
    {
        await AddListAsync(K1);
        _time.Advance(TimeSpan.FromHours(25));
        _http.Bytes(CatalogUpdater.CatalogUrl, Gzip.Pack(Catalog), "application/gzip");
        _http.Hang(ListUrl);
        var (library, updates) = await StartAsync();

        var running = updates.RunAsync(CancellationToken.None);
        await SelectLastStationAsync();
        await FollowTitlesAsync();
        await _ui.WaitForStepAsync();
        _ui.RunNext();
        await _ui.WaitForStepAsync();
        _ui.RunNext();

        Assert.False(running.IsCompleted);
        Assert.False(library.ListsStarterList);
        Assert.True(library.GetStationsAsync().IsCompletedSuccessfully);
    }

    // The catalog's download can take minutes.
    [Fact]
    public async Task LastStationIsSelectedBeforeTheCatalogsCheck()
    {
        var (earlier, _) = await StartAsync();
        var station = (await earlier.GetStationsAsync()).Single();
        earlier.AddRecent(station);
        _http.Hang(CatalogUpdater.CatalogUrl);
        var (_, updates) = await StartAsync();

        _ = updates.RunAsync(CancellationToken.None);
        await _ui.WaitForStepAsync();
        Assert.Empty(_http.Requests);
        Assert.Null(_player!.Station);
        _ui.RunNext();

        Assert.Equal("Starter", _player.Station?.Name);
    }

    [Fact]
    public async Task ListChanged()
    {
        await AddListAsync(K1);
        _time.Advance(TimeSpan.FromHours(25));
        ServeList(K1, K2);
        var (library, updates) = await StartAsync(isCatalogDue: false);

        await RunAsync(updates);

        Assert.Equal(["Starter", "Kitchen One"], await ShownAsync(library));
        var (restarted, _) = await StartAsync(isCatalogDue: false);
        Assert.Equal(["Starter", "Kitchen One", "Kitchen Two"], await ShownAsync(restarted));
    }

    [Fact]
    public async Task GroupAfterAnUpdate()
    {
        var (library, entry) = await AddListAsync(K1);
        library.CreateGroup(entry.GroupName, library.StationsOf(entry));
        _time.Advance(TimeSpan.FromHours(25));
        ServeList(K1, K2);
        var (_, updates) = await StartAsync(isCatalogDue: false);

        await RunAsync(updates);

        var (restarted, _) = await StartAsync(isCatalogDue: false);
        var group = restarted.Groups.Last();
        Assert.Equal("kitchen", group.Name);
        Assert.Equal(["Kitchen One"], group.Stations.Select(station => station.Name));
    }

    [Fact]
    public async Task RemovedForGood()
    {
        var (library, entry) = await AddListAsync(K1);
        library.RemoveList(entry);
        _time.Advance(TimeSpan.FromHours(25));
        var requests = _http.Requests.Count;
        var (_, updates) = await StartAsync(isCatalogDue: false);

        await RunAsync(updates);

        Assert.Equal(requests, _http.Requests.Count);
    }

    // The list at ListUrl, added at a start before this one, with the catalog checked then.
    private async Task<(UserLibrary Library, ListEntry Entry)> AddListAsync(params string[] entries)
    {
        ServeList(entries);
        var (library, _) = await StartAsync(isCatalogDue: false);
        var sources = _sources!;
        var preparation = await sources.PrepareUrlAsync(ListUrl.AbsoluteUri);
        var added = library.AddList(preparation.List!);
        return (library, added.Entry!);
    }

    private int ListRequests() => _http.Requested.Count(url => url == ListUrl);

    private void ServeList(params string[] entries)
    {
        var json = $$"""{"version": 1, "stations": [{{string.Join(", ", entries)}}]}""";
        var bytes = Encoding.UTF8.GetBytes(json);
        _http.Bytes(ListUrl, bytes, "application/json");
    }

    private async Task<(UserLibrary Library, StartupUpdates Updates)> StartAsync(bool isCatalogDue = true)
    {
        if (!isCatalogDue)
        {
            var checkedAt = _time.GetUtcNow().ToString("O");
            _folder.Put("catalog.state.json", $$"""{"etag": null, "checked": "{{checkedAt}}"}""");
        }
        var client = new HttpClient(_http);
        var list = new StationLibrary(new ListFile(StarterList), _folder);
        _sources = new ListSources(client, _folder, _time);
        var library = new UserLibrary(list, _sources, _folder, _time);
        var updater = new CatalogUpdater(client, _folder, _time, list);
        await library.GetStationsAsync();
        _player = new Player(client, _time, new FakeEngine(), new Settings(_folder), library);
        var recent = new RecentStations(_player, library, _ui);
        var history = new TrackHistory(_player, library, _folder, _time, _ui);
        var updates = new StartupUpdates(library, recent, history, updater, _sources, _ui);
        return (library, updates);
    }

    // The first step.
    private async Task SelectLastStationAsync()
    {
        await _ui.WaitForStepAsync();
        _ui.RunNext();
    }

    // The second.
    private async Task FollowTitlesAsync()
    {
        await _ui.WaitForStepAsync();
        _ui.RunNext();
    }

    // Runs every step as it comes.
    private async Task RunAsync(StartupUpdates updates)
    {
        var running = updates.RunAsync(CancellationToken.None);
        while (!running.IsCompleted)
        {
            var step = _ui.WaitForStepAsync();
            await Task.WhenAny(step, running);
            if (step.IsCompleted)
                _ui.RunNext();
        }
        await running;
    }

    private static async Task<string[]> ShownAsync(UserLibrary library)
    {
        var shown = await library.GetShownAsync();
        return shown.Select(station => station.Name).ToArray();
    }

    // Holds each step for the UI's thread until the test runs it.
    private sealed class HeldUiThread : IUiThread
    {
        private readonly Queue<(Action Action, TaskCompletionSource Done)> _steps = new();
        private TaskCompletionSource _stepCame = new();

        public int Ran { get; private set; }

        public Task RunAsync(Action action)
        {
            var done = new TaskCompletionSource();
            lock (_steps)
            {
                _steps.Enqueue((action, done));
                _stepCame.TrySetResult();
            }
            return done.Task;
        }

        public Task WaitForStepAsync()
        {
            lock (_steps)
                return _steps.Count > 0 ? Task.CompletedTask : _stepCame.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }

        public void RunNext()
        {
            (Action Action, TaskCompletionSource Done) step;
            lock (_steps)
            {
                step = _steps.Dequeue();
                if (_steps.Count == 0)
                    _stepCame = new TaskCompletionSource();
            }
            step.Action();
            Ran++;
            step.Done.SetResult();
        }
    }
}
