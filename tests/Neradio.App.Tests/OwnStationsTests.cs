using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// Stations the user adds by their address, and deletes again.
public sealed class OwnStationsTests
{
    private const string Own = "Own Tone";

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task AddedStationPlaysAndIsFoundAfterARestart(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        await AddAsync(app, Own);
        await app.ClickAsync(".now-controls .play-btn");
        await app.Ear.WaitForSoundAsync();
        await app.RestartAsync();
        await app.TypeAsync("input[type=search]", "own tone");

        await app.ClickInRowAsync(Own, ".row-link");
        await app.WaitForAsync(".now-name", Own);
        await app.WaitForAsync(".now-controls .btn", "Delete station");
    }

    // The next station played gets the media controls back.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task DeleteWhileItPlaysLetsGoOfTheMediaControls(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await AddAsync(app, Own);
        await app.ClickAsync(".now-controls .play-btn");
        await app.Ear.WaitForSoundAsync();
        await app.WaitForMediaControlsAsync(new MediaInfo(Own, Own, HasPicture: false));
        if (app is PhoneApp playing)
            await playing.WaitForHoldsAsync("foreground service", "notification", "wake lock", "Wi-Fi lock");

        await app.ClickAsync(".now-controls .btn", "Delete station");

        await app.WaitForAsync("[role=status]", $"Deleted {Own}.");
        await app.WaitForAsync(".player .hint", "Nothing is playing. Pick a station in Browse.");
        Assert.Equal("settings/lists", await app.RouteAsync());
        await app.WaitForMediaControlsAsync(null);
        if (app is PhoneApp phone)
            await phone.WaitForHoldsAsync();
        // Past the audio that was already on its way out.
        await Task.Delay(1000, TestContext.Current.CancellationToken);
        Assert.InRange(app.Ear.LevelAt(DateTime.UtcNow), 0, Ear.Silence);

        await app.GoToAsync("");
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));
    }

    // A stopped station's notification stays, so it can play it again. A deleted one's doesn't.
    [Fact]
    public async Task DeleteOfAStoppedStationTakesItsNotification()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        var phone = (PhoneApp)app;
        await AddAsync(app, Own);
        await app.ClickAsync(".now-controls .play-btn");
        await app.Ear.WaitForSoundAsync();
        await app.ClickAsync(".now-controls .play-btn");
        await phone.WaitForHoldsAsync("notification");

        await app.ClickAsync(".now-controls .btn", "Delete station");

        await phone.WaitForHoldsAsync();
        await app.WaitForMediaControlsAsync(null);
    }

    // Both presses in one go, so the station is gone by the time the playback service starts. Android ends
    // an app whose service doesn't enter the foreground within 10 s.
    [Fact]
    public async Task DeleteRightAfterPlayLeavesTheAppRunning()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        var phone = (PhoneApp)app;
        foreach (var name in new[] { "Own Tone A", "Own Tone B", "Own Tone C" })
        {
            await AddAsync(app, name);
            await app.WaitForAsync(".now-controls .btn", "Delete station");
            await app.Page.EvaluateAsync("""
                (() => {
                    const shown = [...document.querySelectorAll('.now-controls button')].filter(e => e.getClientRects().length > 0);
                    shown.find(e => e.matches('.play-btn')).click();
                    shown.find(e => e.textContent.trim() === 'Delete station').click();
                })()
                """);
            await app.WaitForAsync("[role=status]", $"Deleted {name}.");
        }

        await Task.Delay(12000, TestContext.Current.CancellationToken);

        await phone.WaitForHoldsAsync();
        await app.WaitForAsync(".player .hint", "Nothing is playing. Pick a station in Browse.");
        await app.GoToAsync("");
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.Ear.WaitForSoundAsync();
    }

    private static async Task AddAsync(AppSession app, string name)
    {
        await app.GoToAsync("settings/lists");
        await app.ClickAsync(".btn", "Add a station");
        var query = Uri.EscapeDataString(name);
        await app.TypeAsync("#station-address", TestStreams.Shared.Url($"/tone.mp3?station={query}"));
        await app.TypeAsync("#new-station", name);
        await app.ClickAsync(".sheet .btn--primary", "Add");
        await app.WaitForAsync(".now-name", name);
    }
}
