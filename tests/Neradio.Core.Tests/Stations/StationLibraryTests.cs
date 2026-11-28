using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

public sealed class StationLibraryTests
{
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
        var library = new StationLibrary(file);

        var stations = await library.GetStationsAsync();

        Assert.Equal(["One", "Two", "Three"], stations.Select(station => station.Name));
    }

    [Fact]
    public async Task FileIsReadOnce()
    {
        var file = new ListFile("""{"version": 1, "stations": [{"name": "One", "streams": ["https://a.example/live"]}]}""");
        var library = new StationLibrary(file);

        var first = await library.GetStationsAsync();
        var second = await library.GetStationsAsync();

        Assert.Equal(1, file.Opened);
        Assert.Same(first, second);
    }

    [Fact]
    public async Task RejectedListYieldsNoStations()
    {
        var file = new ListFile("""{"version": 2, "stations": [{"name": "One", "streams": ["https://a.example/live"]}]}""");
        var library = new StationLibrary(file);

        var stations = await library.GetStationsAsync();

        Assert.Empty(stations);
    }

    [Fact]
    public async Task StarterListLoadsEveryStation()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "stations.json");
        var text = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
        var library = new StationLibrary(new ListFile(text));

        var stations = await library.GetStationsAsync();

        var entries = text.Split("\"name\"").Length - 1;
        Assert.NotEmpty(stations);
        Assert.Equal(entries, stations.Length);
    }
}
