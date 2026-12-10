using System.Text;
using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

public sealed class StationLibraryTests
{
    private const string StarterList = """{"version": 1, "stations": [{"name": "Starter", "streams": ["https://s.example/live"]}]}""";

    private const string Catalog = """
        {"version": 1, "stations": [
            {"name": "Catalog one", "streams": ["https://c1.example/live"]},
            {"name": "Catalog two", "streams": ["https://c2.example/live"]}
        ]}
        """;

    [Fact]
    public async Task StationsComeInListOrder()
    {
        var file = new ListFile("""
            {"version": 1, "stations": [
                {"name": "One", "streams": ["https://a.example/live"]},
                {"name": "Two", "streams": ["https://b.example/live"]},
                {"name": "Three", "streams": ["https://c.example/live"]}
            ]}
            """);
        var library = new StationLibrary(file, new MemoryFolder());

        var stations = await library.GetStationsAsync();

        Assert.Equal(["One", "Two", "Three"], stations.Select(station => station.Name));
    }

    [Fact]
    public async Task FileIsReadOnce()
    {
        var file = new ListFile("""{"version": 1, "stations": [{"name": "One", "streams": ["https://a.example/live"]}]}""");
        var library = new StationLibrary(file, new MemoryFolder());

        var first = await library.GetStationsAsync();
        var second = await library.GetStationsAsync();

        Assert.Equal(1, file.Opened);
        Assert.Same(first, second);
    }

    [Fact]
    public async Task RejectedListYieldsNoStations()
    {
        var file = new ListFile("""{"version": 2, "stations": [{"name": "One", "streams": ["https://a.example/live"]}]}""");
        var library = new StationLibrary(file, new MemoryFolder());

        var stations = await library.GetStationsAsync();

        Assert.Empty(stations);
    }

    [Fact]
    public async Task StarterListLoadsEveryStation()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "stations.json");
        var text = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
        var library = new StationLibrary(new ListFile(text), new MemoryFolder());

        var stations = await library.GetStationsAsync();

        var entries = text.Split("\"name\"").Length - 1;
        Assert.NotEmpty(stations);
        Assert.Equal(entries, stations.Length);
    }

    [Fact]
    public async Task StartWithAStoredCatalog()
    {
        var starter = new ListFile(StarterList);
        var folder = new MemoryFolder();
        folder.Files["catalog.json.gz"] = Gzip.Pack(Catalog);
        var library = new StationLibrary(starter, folder);

        var stations = await library.GetStationsAsync();

        Assert.Equal(["Catalog one", "Catalog two"], stations.Select(station => station.Name));
        Assert.False(library.IsStarterList);
        Assert.Equal(0, starter.Opened);
    }

    [Fact]
    public async Task FirstRunOffline()
    {
        var library = new StationLibrary(new ListFile(StarterList), new MemoryFolder());

        var stations = await library.GetStationsAsync();

        Assert.Equal(["Starter"], stations.Select(station => station.Name));
        Assert.True(library.IsStarterList);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StoredFileThatIsntAGzippedListFallsBackToTheStarterList(bool gzipped)
    {
        var folder = new MemoryFolder();
        var notAList = Encoding.UTF8.GetBytes("<html>Not found</html>");
        folder.Files["catalog.json.gz"] = gzipped ? Gzip.Pack("<html>Not found</html>") : notAList;
        var library = new StationLibrary(new ListFile(StarterList), folder);

        var stations = await library.GetStationsAsync();

        Assert.Equal(["Starter"], stations.Select(station => station.Name));
        Assert.True(library.IsStarterList);
    }

    // As one written before the reader skipped such names: the byte 0xFF, which UTF-8 never has.
    [Fact]
    public async Task StoredCatalogWithANameThatIsntUtf8()
    {
        var text = Encoding.UTF8.GetBytes(Catalog.Replace("Catalog two", "Catalog ?"));
        text[Array.IndexOf(text, (byte)'?')] = 0xFF;
        var folder = new MemoryFolder();
        folder.Files["catalog.json.gz"] = Gzip.Pack(text);
        var library = new StationLibrary(new ListFile(StarterList), folder);

        var stations = await library.GetStationsAsync();

        Assert.Equal(["Catalog one"], stations.Select(station => station.Name));
        Assert.False(library.IsStarterList);
    }

    // The catalog is read without an await, which a caller on the UI's thread mustn't wait out.
    [Fact]
    public async Task ReadingTheCatalogDoesntHoldUpTheCaller()
    {
        using var gate = new ManualResetEventSlim();
        var folder = new MemoryFolder { HoldOpens = gate };
        folder.Files["catalog.json.gz"] = Gzip.Pack(Catalog);
        var library = new StationLibrary(new ListFile(StarterList), folder);
        try
        {
            var call = Task.Factory.StartNew(library.GetStationsAsync, TaskCreationOptions.LongRunning);
            var timeout = Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            var first = await Task.WhenAny(call, timeout);

            Assert.Same(call, first);
            var reading = await call;
            Assert.False(reading.IsCompleted);
            gate.Set();
            var stations = await reading;
            Assert.Equal(["Catalog one", "Catalog two"], stations.Select(station => station.Name));
        }
        finally
        {
            gate.Set();
        }
    }
}
