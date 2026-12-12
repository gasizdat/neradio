using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class FavoritesTests
{
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task StarFromBrowseNowPlayingAndStationPage(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        await app.ClickInRowAsync(TestStations.First, ".star");
        await app.ClickInRowAsync("Station 03", ".play-btn");
        await app.ClickAsync("a.now-mini");
        await app.ClickAsync(".now-controls .star", "Add to Favorites");
        await app.GoToAsync("");
        await app.ClickInRowAsync("Station 04", ".row-link");
        await app.ClickAsync(".now-controls .star", "Add to Favorites");
        await app.WaitForAsync(".now-controls .star", "Remove from Favorites");
        await app.GoToAsync("groups/favorites");

        await app.WaitForAsync(".group-head h1", "Favorites");
        await app.WaitForAsync(".list .row");
        Assert.Equal([TestStations.First, "Station 03", "Station 04"], await app.RowsAsync());
    }
}
