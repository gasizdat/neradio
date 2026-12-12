using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class RestartTests
{
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ChangesAreKeptAcrossARestart(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await MakeChangesAsync(app);

        await app.RestartAsync();

        await CheckChangesAsync(app);
    }

    [Fact]
    public async Task ChangesAreKeptAfterInstallingOverTheInstalledBuild()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await MakeChangesAsync(app);

        await ((PhoneApp)app).InstallOverAsync();

        await CheckChangesAsync(app);
    }

    private static async Task MakeChangesAsync(AppSession app)
    {
        await app.ClickInRowAsync(TestStations.First, ".star");
        await app.ClickInRowAsync("Station 03", ".row-link");
        await app.ClickAsync(".chip--add", "Add to a group");
        await app.TypeAsync("#new-group-name", "Kept");
        await app.ClickAsync(".sheet .btn", "Create and add");
        await app.ClickAsync(".sheet .btn--primary", "Done");
        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.TypeAsync("#station-name", "Renamed three");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForAsync(".now-name", "Renamed three");
        await app.GoToAsync("settings");
        await app.ClickAsync("[role=switch]");
        await app.Page.WaitAsync("document.querySelector('[role=switch]').checked === false");
    }

    private static async Task CheckChangesAsync(AppSession app)
    {
        Assert.Contains("Renamed three", await app.RowsAsync());
        await app.GoToAsync("groups/favorites");
        await app.WaitForAsync(".group-head h1", "Favorites");
        await app.WaitForAsync(".list .row");
        Assert.Equal([TestStations.First], await app.RowsAsync());
        await app.GoToAsync("groups");
        await app.ClickAsync(".group-card .row-title", "Kept");
        await app.WaitForAsync(".group-head h1", "Kept");
        await app.WaitForAsync(".list .row");
        Assert.Equal(["Renamed three"], await app.RowsAsync());
        await app.GoToAsync("settings");
        await app.WaitForAsync("[role=switch]");
        Assert.False(await app.Page.EvaluateAsync<bool>("document.querySelector('[role=switch]').checked"));
    }
}
