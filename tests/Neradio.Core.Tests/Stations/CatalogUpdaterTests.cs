using System.Net;
using System.Text;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Playback;

namespace Neradio.Core.Tests.Stations;

public sealed class CatalogUpdaterTests
{
    private const string Catalog = """{"version": 1, "stations": [{"name": "Catalog one", "streams": ["https://c1.example/live"]}]}""";
    private const string OldCatalog = """{"version": 1, "stations": [{"name": "Old one", "streams": ["https://o1.example/live"]}]}""";
    private const string StarterList = """{"version": 1, "stations": [{"name": "Starter", "streams": ["https://s.example/live"]}]}""";

    private static readonly Uri Url = new("https://github.com/gasizdat/neradio-catalog/releases/latest/download/stations.json.gz");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
    private readonly MemoryFolder _folder = new();
    private readonly FakeHttp _http;
    private CatalogUpdater? _updater;

    public CatalogUpdaterTests()
    {
        _http = new FakeHttp(_time);
    }

    // This start's, made once the test has set up the data folder.
    private CatalogUpdater Updater => _updater ??= NextStart();

    [Fact]
    public async Task SecondStartInADay()
    {
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(3));
        _http.Bytes(Url, Gzip.Pack(Catalog), etag: "\"v2\"");

        var stored = await Updater.UpdateAsync(CancellationToken.None);

        Assert.Null(stored);
        Assert.Empty(_http.Requests);
    }

    [Fact]
    public async Task NextDay()
    {
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        _http.Status(Url, HttpStatusCode.NotModified);

        await Updater.UpdateAsync(CancellationToken.None);

        Assert.Single(_http.Requests);
    }

    [Fact]
    public async Task OfflineStart()
    {
        StoreCatalog(OldCatalog);
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        var state = _folder.Text("catalog.state.json");
        _http.Refuse(Url);

        var stored = await Updater.UpdateAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromMinutes(5));
        await Updater.UpdateAsync(CancellationToken.None);

        Assert.Null(stored);
        Assert.Equal(state, _folder.Text("catalog.state.json"));
        Assert.Equal(Gzip.Pack(OldCatalog), _folder.Files["catalog.json.gz"]);
        Assert.Equal(2, _http.Requests.Count);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"etag": "\"v1\"", "checked": 5}""")]
    [InlineData("""{"etag": "\"v1\""}""")]
    public async Task DamagedStateCountsAsNoCheckAndNoETag(string state)
    {
        _folder.Put("catalog.state.json", state);
        _http.Bytes(Url, Gzip.Pack(Catalog), etag: "\"v2\"");

        await Updater.UpdateAsync(CancellationToken.None);

        var request = Assert.Single(_http.Requests);
        Assert.False(request.Message.Headers.Contains("If-None-Match"));
    }

    [Fact]
    public async Task CheckTimeAheadOfNowCountsAsNoCheck()
    {
        StoreState("\"v1\"", _time.GetUtcNow() + TimeSpan.FromDays(30));
        _http.Status(Url, HttpStatusCode.NotModified);

        await Updater.UpdateAsync(CancellationToken.None);

        Assert.Single(_http.Requests);
    }

    [Fact]
    public async Task CatalogUnchanged()
    {
        StoreCatalog(OldCatalog);
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        _http.Status(Url, HttpStatusCode.NotModified);

        var stored = await Updater.UpdateAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromHours(23));
        await Updater.UpdateAsync(CancellationToken.None);

        Assert.Null(stored);
        var request = Assert.Single(_http.Requests);
        Assert.Equal(["\"v1\""], request.Message.Headers.GetValues("If-None-Match"));
        Assert.Equal(Gzip.Pack(OldCatalog), _folder.Files["catalog.json.gz"]);
    }

    [Fact]
    public async Task CatalogChanged()
    {
        StoreCatalog(OldCatalog);
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        var body = Gzip.Pack(Catalog);
        _http.Bytes(Url, body, "application/octet-stream", "\"v2\"");

        var stored = await Updater.UpdateAsync(CancellationToken.None);
        _http.Status(Url, HttpStatusCode.NotModified);
        _time.Advance(TimeSpan.FromHours(25));
        await Updater.UpdateAsync(CancellationToken.None);

        Assert.NotNull(stored);
        Assert.Equal(["Catalog one"], stored.Select(station => station.Name));
        Assert.Equal(body, _folder.Files["catalog.json.gz"]);
        Assert.Equal(["\"v1\""], _http.Requests[0].Message.Headers.GetValues("If-None-Match"));
        Assert.Equal(["\"v2\""], _http.Requests[1].Message.Headers.GetValues("If-None-Match"));
    }

    [Fact]
    public async Task FirstCheckSendsNoETag()
    {
        _http.Bytes(Url, Gzip.Pack(Catalog), etag: "W/\"v2\"");

        var stored = await Updater.UpdateAsync(CancellationToken.None);
        _http.Status(Url, HttpStatusCode.NotModified);
        _time.Advance(TimeSpan.FromHours(25));
        await NextStart().UpdateAsync(CancellationToken.None);

        Assert.NotNull(stored);
        Assert.False(_http.Requests[0].Message.Headers.Contains("If-None-Match"));
        Assert.Equal(["W/\"v2\""], _http.Requests[1].Message.Headers.GetValues("If-None-Match"));
    }

    // A 304 for the ETag would keep the starter list until the next release.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NoETagWithoutAListedCatalog(bool fileThere)
    {
        if (fileThere)
            _folder.Put("catalog.json.gz", "not gzip");
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        _http.Bytes(Url, Gzip.Pack(Catalog), etag: "\"v1\"");

        var stored = await Updater.UpdateAsync(CancellationToken.None);

        var request = Assert.Single(_http.Requests);
        Assert.False(request.Message.Headers.Contains("If-None-Match"));
        Assert.NotNull(stored);
        Assert.Equal(Gzip.Pack(Catalog), _folder.Files["catalog.json.gz"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UnreadableDownload(bool gzipped)
    {
        StoreCatalog(OldCatalog);
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        var broken = gzipped ? Gzip.Pack("<html>Not found</html>") : Encoding.UTF8.GetBytes("<html>Not found</html>");
        _http.Bytes(Url, broken, "text/html", "\"v2\"");

        var stored = await Updater.UpdateAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromHours(23));
        await Updater.UpdateAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromHours(2));
        await Updater.UpdateAsync(CancellationToken.None);

        Assert.Null(stored);
        Assert.Equal(Gzip.Pack(OldCatalog), _folder.Files["catalog.json.gz"]);
        Assert.Equal(2, _http.Requests.Count);
        Assert.Equal(["\"v1\""], _http.Requests[1].Message.Headers.GetValues("If-None-Match"));
    }

    // A name with the byte 0xFF, which UTF-8 never has: the reader throws for it as it reads the name.
    [Fact]
    public async Task DownloadThatIsntUtf8()
    {
        StoreCatalog(OldCatalog);
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        var text = Encoding.UTF8.GetBytes("""{"version": 1, "stations": [{"name": "Bad ?name", "streams": ["https://x.example/live"]}]}""");
        text[Array.IndexOf(text, (byte)'?')] = 0xFF;
        _http.Bytes(Url, Gzip.Pack(text), "application/octet-stream", "\"v2\"");

        var stored = await Updater.UpdateAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromHours(2));
        await NextStart().UpdateAsync(CancellationToken.None);

        Assert.Null(stored);
        Assert.Equal(Gzip.Pack(OldCatalog), _folder.Files["catalog.json.gz"]);
        Assert.Single(_http.Requests);
    }

    [Fact]
    public async Task InterruptedDownload()
    {
        StoreCatalog(OldCatalog);
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        var state = _folder.Text("catalog.state.json");
        _http.Stream(Url, "application/octet-stream");

        var update = Updater.UpdateAsync(CancellationToken.None);
        var body = _http.LastBody(Url);
        var packed = Gzip.Pack(Catalog);
        body.Send(packed[..(packed.Length / 2)]);
        body.Fail();
        var stored = await update;

        Assert.Null(stored);
        Assert.Equal(Gzip.Pack(OldCatalog), _folder.Files["catalog.json.gz"]);
        Assert.Equal(state, _folder.Text("catalog.state.json"));
    }

    [Fact]
    public async Task ServerErrorLeavesTheStateUnchanged()
    {
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        var state = _folder.Text("catalog.state.json");
        _http.Status(Url, HttpStatusCode.InternalServerError);

        var stored = await Updater.UpdateAsync(CancellationToken.None);

        Assert.Null(stored);
        Assert.Equal(state, _folder.Text("catalog.state.json"));
        Assert.False(_folder.Files.ContainsKey("catalog.json.gz"));
    }

    [Fact]
    public async Task TimeoutCountsAsAFailedCheck()
    {
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        var state = _folder.Text("catalog.state.json");
        _http.Hang(Url);

        var update = Updater.UpdateAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromSeconds(59));
        Assert.False(update.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));
        var stored = await update;

        Assert.Null(stored);
        Assert.Equal(state, _folder.Text("catalog.state.json"));
    }

    [Fact]
    public async Task CheckingUntilTheCheckFails()
    {
        _http.Refuse(Url);
        var changes = 0;
        Updater.CheckingChanged += () => changes++;
        Assert.True(Updater.IsChecking);

        await Updater.UpdateAsync(CancellationToken.None);

        Assert.False(Updater.IsChecking);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task CheckNotDueEndsChecking()
    {
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(3));

        await Updater.UpdateAsync(CancellationToken.None);

        Assert.False(Updater.IsChecking);
    }

    // The catalog is taken in next, which ends Browse's notice.
    [Fact]
    public async Task StillCheckingWhenACatalogIsStored()
    {
        _http.Bytes(Url, Gzip.Pack(Catalog), etag: "\"v2\"");
        var changes = 0;
        Updater.CheckingChanged += () => changes++;

        await Updater.UpdateAsync(CancellationToken.None);

        Assert.True(Updater.IsChecking);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task CheckWithoutAnAnswerDoesntDelayTheStations()
    {
        _http.Hang(Url);
        var starter = new ListFile("""{"version": 1, "stations": [{"name": "Starter", "streams": ["https://s.example/live"]}]}""");
        var library = new UserLibrary(new StationLibrary(starter, _folder), _folder, _time);

        var update = Updater.UpdateAsync(CancellationToken.None);
        var stations = await library.GetStationsAsync();

        Assert.False(update.IsCompleted);
        Assert.Equal(["Starter"], stations.Select(station => station.Name));
    }

    [Fact]
    public async Task CatalogThatCantBeSavedLeavesTheOldOne()
    {
        StoreCatalog(OldCatalog);
        StoreState("\"v1\"", _time.GetUtcNow() - TimeSpan.FromHours(25));
        var state = _folder.Text("catalog.state.json");
        _http.Bytes(Url, Gzip.Pack(Catalog), etag: "\"v2\"");
        _folder.FailWritesTo = "catalog.json.gz";

        var stored = await Updater.UpdateAsync(CancellationToken.None);

        Assert.Null(stored);
        Assert.Equal(Gzip.Pack(OldCatalog), _folder.Files["catalog.json.gz"]);
        Assert.Equal(state, _folder.Text("catalog.state.json"));
    }

    // As the app makes it at a start, over that start's stations, which it reads before it checks.
    private CatalogUpdater NextStart()
    {
        var list = new StationLibrary(new ListFile(StarterList), _folder);
        list.GetStationsAsync().GetAwaiter().GetResult();
        return new CatalogUpdater(new HttpClient(_http), _folder, _time, list);
    }

    private void StoreCatalog(string json) => _folder.Files["catalog.json.gz"] = Gzip.Pack(json);

    private void StoreState(string etag, DateTimeOffset checkedAt)
    {
        var at = checkedAt.ToString("O");
        var escaped = etag.Replace("\"", "\\\"");
        _folder.Put("catalog.state.json", $$"""{"etag": "{{escaped}}", "checked": "{{at}}"}""");
    }
}
