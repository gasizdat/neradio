using System.Text.Json;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class RecentStationsTests
{
    private const string LastStation = "Last Tone";
    private const string PlayButton = ".player-controls .play-btn";
    private const string StoppedLamp = ".now-mini .lamp[data-status=stopped]";
    private const string PlayingLamp = ".now-mini .lamp[data-status=playing]";

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task LastStationIsSelectedAfterARestartAndPlaysAtOnePress(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayUntilKeptAsync(app, TestStations.First);

        await app.RestartAsync();
        var requests = TestStreams.Shared.Requests("/tone.mp3");
        await app.WaitForAsync(".now-mini-name", TestStations.First);
        await Task.Delay(3000, TestContext.Current.CancellationToken);
        Assert.True(await app.IsShownAsync(StoppedLamp), "The last station isn't shown as stopped.");
        Assert.Equal(requests, TestStreams.Shared.Requests("/tone.mp3"));

        await app.ClickAsync(PlayButton);
        await app.WaitForAsync(PlayingLamp);
        Assert.Equal(requests + 1, TestStreams.Shared.Requests("/tone.mp3"));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RecentlyPlayedFitsBothLayouts(Platform platform)
    {
        var library = TestStations.Recent(
            Entry("A rather long name for a station that played last of all", null),
            Entry("Short Tone", TestStreams.Shared.Url("/logo.png")));
        await using var app = await StartAsync(platform, library);
        await app.GoToAsync("groups");

        foreach (var desktop in new[] { false, true })
        {
            await app.UseLayoutAsync(desktop);
            await app.WaitForAsync(".section-head h2", "Recently played");

            var problems = await app.Page.EvaluateAsync<string[]>("""
                (() => {
                    const problems = [...document.querySelectorAll('.list .row')].flatMap(row => {
                        const r = row.getBoundingClientRect();
                        const main = row.querySelector('.row-main').getBoundingClientRect();
                        const actions = row.querySelector('.row-actions').getBoundingClientRect();
                        const name = row.querySelector('.row-title span').textContent.trim();
                        return [
                            ...(actions.right > r.right + 0.5 ? [name + ': buttons outside the row'] : []),
                            ...(main.right > actions.left + 0.5 ? [name + ': text under the buttons'] : []),
                        ];
                    });
                    const title = document.querySelector('.section-head h2').getBoundingClientRect();
                    const clear = document.querySelector('.section-head button').getBoundingClientRect();
                    if (clear.left < title.right || clear.right > innerWidth) problems.push('Clear runs into the heading or off the screen');
                    const main = document.querySelector('.main');
                    if (main.scrollWidth > main.clientWidth + 0.5) problems.push('the page scrolls sideways');
                    return problems;
                })()
                """);

            Assert.Empty(problems);
            Assert.Equal(2, (await app.RowsAsync()).Length);
            await app.ScreenshotAsync($"recently-played-{(desktop ? "desktop" : "phone")}");
        }
    }

    // Its button goes to the app that played last, so the app plays before it restarts.
    [Fact]
    public async Task HeadsetButtonAfterAStart()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await PlayUntilKeptAsync(app, TestStations.First);
        await app.RestartAsync();
        await app.WaitForAsync(StoppedLamp);

        await app.PressPlayPauseAsync();

        await app.WaitForAsync(PlayingLamp);
        Assert.Equal([TestStations.First], await app.TextsAsync(".now-mini-name"));
    }

    [Fact]
    public async Task NoNotificationAtStart()
    {
        await using var app = await StartAsync(Platform.Phone, TestStations.Recent(Entry(LastStation, null)));
        await app.WaitForMediaControlsAsync(new MediaInfo(LastStation, LastStation, HasPicture: false));
        await Task.Delay(3000, TestContext.Current.CancellationToken);
        Assert.False(await ((PhoneApp)app).HasNotificationAsync(), "A notification is shown before the station plays.");

        await app.ClickAsync(PlayButton);
        await ((PhoneApp)app).WaitForNotificationAsync(LastStation, null);
    }

    [Fact]
    public async Task MediaKeyAfterAStart()
    {
        await using var app = await StartAsync(Platform.Windows, TestStations.Recent(Entry(LastStation, null)));
        await app.WaitForMediaControlsAsync(new MediaInfo(LastStation, LastStation, HasPicture: false));

        await WindowsApp.PressMediaKeyAsync();

        await app.WaitForAsync(PlayingLamp);
    }

    // As for a device that's offline at start and online once the user plays the station.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task LogoThatDidntLoadAtStartShowsOnceTheStationIsPlayed(Platform platform)
    {
        var streams = TestStreams.Shared;
        streams.HasSwitchedLogo = false;
        await using var app = await StartAsync(platform, TestStations.Recent(Entry(LastStation, streams.Url("/switched.png"))));
        await app.WaitForMediaControlsAsync(new MediaInfo(LastStation, LastStation, HasPicture: false));

        streams.HasSwitchedLogo = true;
        await app.ClickAsync(PlayButton);

        await app.WaitForMediaControlsAsync(new MediaInfo(LastStation, LastStation, HasPicture: true));
    }

    // The app's page draws it, and may not be there yet when the station is selected.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SvgLogoOfTheLastStationShowsOnceItsPlayed(Platform platform)
    {
        await using var app = await StartAsync(platform, TestStations.Recent(Entry(LastStation, TestStreams.Shared.Url("/logo.svg"))));
        await app.WaitForAsync(StoppedLamp);

        await app.ClickAsync(PlayButton);

        await app.WaitForMediaControlsAsync(new MediaInfo(LastStation, LastStation, HasPicture: true));
    }

    // On a stream of its own, as entries that share one are one station.
    private static object Entry(string name, string? logo) =>
        TestStations.Entry(name, TestStreams.Shared.Url($"/tone.mp3?recent={name.Length}"), logo, "ambient");

    private static Task<AppSession> StartAsync(Platform platform, byte[] library) =>
        AppSession.StartAsync(platform, new Dictionary<string, byte[]> { ["library.json"] = library });

    // The station is saved a moment after it's heard.
    private static async Task PlayUntilKeptAsync(AppSession app, string station)
    {
        await app.ClickInRowAsync(station, ".play-btn");
        await app.WaitForAsync(PlayingLamp);
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (await RecentCountAsync(app) == 0)
        {
            Assert.True(DateTime.UtcNow < deadline, $"{station} plays, but isn't kept as recent.");
            await Task.Delay(250);
        }
    }

    private static async Task<int> RecentCountAsync(AppSession app)
    {
        var json = await app.ReadDataAsync("library.json");
        if (json is null)
            return 0;
        using var library = JsonDocument.Parse(json);
        return library.RootElement.GetProperty("recent").GetArrayLength();
    }
}
