using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// The Now playing pane and the player bar on wide windows, which the CSS draws: the window is sized to the
// widths the specs name. The test PC's screen is 1920 by 1080 at 100%, so 1800 px fits.
public sealed class PaneTests
{
    private const string Bar = ".player .now-mini";
    // The station's name on each of its two pages, told apart by the station page's Back link: the address
    // changes before the page does, and a click on the page that's leaving is lost.
    private const string NowPlayingName = ".main .page:not(:has(.back)) .now-name";
    private const string StationPageName = ".main .page:has(.back) .now-name";

    [Fact]
    public async Task PaneAndPlayerBarFollowTheScreenAndTheSelectedStation()
    {
        await using var app = await StartWideAsync(1400);
        Assert.False(await app.IsShownAsync(".pane"), "A pane before any station is selected.");
        Assert.True(await app.IsShownAsync(".player .hint"), "The player bar doesn't say that nothing plays.");

        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".pane .now-name", TestStations.First);
        Assert.False(await app.IsShownAsync(Bar), "The player bar shows beside the pane.");

        await app.GoToAsync("stations/1");
        await app.WaitForAsync(".main .now-name", TestStations.Second);
        Assert.Equal(TestStations.First, (await app.TextsAsync(".pane .now-name")).Single());

        await app.GoToAsync("now/equalizer");
        await app.WaitForAsync(".pane .play-btn--big");
        Assert.Equal(TestStations.First, (await app.TextsAsync(".pane .now-name")).Single());

        await app.GoToAsync("now");
        await app.WaitForAsync(".main .now-name", TestStations.First);
        Assert.False(await app.IsShownAsync(".pane"), "A pane on Now playing.");
        Assert.False(await app.IsShownAsync(Bar), "A player bar on Now playing.");

        await app.GoToAsync("stations/0");
        await app.WaitForAsync(StationPageName, TestStations.First);
        Assert.False(await app.IsShownAsync(".pane"), "A pane on the selected station's own page.");
        Assert.False(await app.IsShownAsync(Bar), "A player bar on the selected station's own page.");
    }

    [Fact]
    public async Task PanePlaysStopsAndCarriesTheWavesAndTheSleepTimer()
    {
        await using var app = await StartWideAsync(1400);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".pane .lamp[data-status=playing]");
        var rings = await app.Page.EvaluateAsync<string[]>("""
            [...document.querySelector('.pane .play-btn--big').getAnimations({ subtree: true })
                .filter(animation => animation.effect.pseudoElement && animation.playState === 'running')
                .map(animation => animation.effect.pseudoElement)].sort()
            """);
        Assert.Equal(["::after", "::before"], rings);
        var barRings = await app.Page.EvaluateAsync<int>("document.querySelector('.player .play-btn').getAnimations({ subtree: true }).length");
        Assert.Equal(0, barRings);

        await app.ClickAsync(".pane [aria-label='Sleep timer']");
        await app.WaitForAsync(".sheet");
        var sheet = await app.Page.EvaluateAsync<double[]>("(r => [r.x, r.y, r.width, r.height, innerWidth, innerHeight])(document.querySelector('.sheet-layer').getBoundingClientRect())");
        Assert.True(sheet[0] == 0 && sheet[1] == 0 && sheet[2] == sheet[4] && sheet[3] == sheet[5], $"The sheet covers {string.Join(", ", sheet)}, not the window.");
        await app.ClickAsync(".sheet .chip", "30 min");
        await app.GoToAsync("now");
        await app.Page.WaitAsync("/^(29|30):\\d\\d$/.test(document.querySelector('.page .timer-chip')?.textContent ?? '')", what: "the time left on Now playing");

        await app.GoToAsync("stations/1");
        await app.ClickAsync(".pane .play-btn--big");
        await app.WaitForAsync(".pane .lamp[data-status=stopped]");
        await app.WaitForAsync(".pane [aria-label='Play Tone One']");
    }

    [Fact]
    public async Task PaneComesWithTheWidthAndPlaybackGoesOn()
    {
        await using var app = await StartWideAsync(1279);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        Assert.False(await app.IsShownAsync(".pane"), "A pane at 1279 px.");
        Assert.True(await app.IsShownAsync(Bar), "No player bar at 1279 px.");

        await ((WindowsApp)app).ResizeAsync(1280);
        await app.WaitForAsync(".pane .now-name", TestStations.First);
        Assert.False(await app.IsShownAsync(Bar), "The player bar shows beside the pane at 1280 px.");
        await ((WindowsApp)app).ResizeAsync(1200);
        await app.WaitGoneAsync(".pane");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        await ((WindowsApp)app).ResizeAsync(1400);
        await app.WaitForAsync(".pane .lamp[data-status=playing]");
    }

    [Fact]
    public async Task PageAndPaneShareTheWindowAtEachWidth()
    {
        await using var app = await StartWideAsync(1280);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".pane .now-name");
        var windows = (WindowsApp)app;

        var narrow = await MeasureAsync(app);
        Assert.True(narrow.Page >= 640, $"At 1280 px Browse's page is {narrow.Page} px wide.");
        Assert.True(narrow.Pane >= 340, $"At 1280 px the pane is {narrow.Pane} px wide.");
        Assert.Equal(1, narrow.Columns);
        Assert.Equal(0, narrow.Overflow);

        await windows.ResizeAsync(1600);
        var wide = await MeasureAsync(app);
        // The page fills its column, less the scroll bar that Browse's list has.
        Assert.Equal(880, wide.Main);
        Assert.True(wide.Page is > 850 and <= 880, $"At 1600 px Browse's page is {wide.Page} px wide.");
        Assert.True(Math.Abs(wide.MainRight - wide.PaneLeft) <= 1, $"The page ends at {wide.MainRight} px and the pane starts at {wide.PaneLeft} px.");
        Assert.Equal(1, wide.Columns);
        Assert.Equal(0, wide.Overflow);

        await windows.ResizeAsync(1800);
        var widest = await MeasureAsync(app);
        Assert.Equal(2, widest.Columns);
        Assert.True(widest.LogoBesideDetails, "The pane's logo isn't beside its details at 1800 px.");
        Assert.Equal(0, widest.Overflow);
        await app.ScreenshotAsync("pane-1800");
    }

    // For a person to look at; the run keeps them in TestResults/app-tests.
    [Fact]
    public async Task ScreenshotsOfThePaneBesideEachScreen()
    {
        AppTarget.SkipUnlessAsked(Platform.Windows);
        var library = TestStations.Library(TestStreams.Shared, renamed: null, ("Evening", [0, 1, 2]));
        await using var app = await AppSession.StartAsync(Platform.Windows, new Dictionary<string, byte[]> { ["library.json"] = library });
        var windows = (WindowsApp)app;
        await app.ClickInRowAsync(TestStations.First, ".play-btn");

        foreach (var width in new[] { 1280, 1800 })
        {
            await windows.ResizeAsync(width);
            await app.GoToAsync("");
            await app.WaitForAsync(".pane .now-name");
            await app.ScreenshotAsync($"pane-browse-{width}");
            await app.GoToAsync("groups");
            await app.ClickAsync(".group-card", "3 stations");
            await app.WaitForAsync(".group-head h1", "Evening");
            await app.WaitForAsync(".list .row");
            await app.ScreenshotAsync($"pane-group-{width}");
            await app.GoToAsync("now/equalizer");
            await app.WaitForAsync(".pane .now-name");
            await app.ScreenshotAsync($"pane-equalizer-{width}");
        }
        await windows.ResizeAsync(1000);
        await app.GoToAsync("now");
        await app.WaitForAsync(".main .now-name");
        await app.ScreenshotAsync("now-playing-1000");
    }

    // Now playing and the selected station's own page have the player's controls themselves, so no bar repeats
    // them: in the desktop layout from 850 px, which is Windows at 1000 px and the phone in landscape, and in
    // the phone layout. Another station's page has no controls for the selected one.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task NoPlayerBarOnNowPlayingNorTheSelectedStationsPageBelowTheWidthOfThePane(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        if (app is WindowsApp windows)
            await windows.ResizeAsync(1000);
        else
            await app.UseLayoutAsync(desktop: true);
        await app.WaitForAsync(".list .row");
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        Assert.True(await app.IsShownAsync(Bar), "No player bar on Browse.");
        await app.GoToAsync("stations/0");
        await app.WaitForAsync(".main .now-name", TestStations.First);
        Assert.False(await app.IsShownAsync(Bar), "A player bar on the selected station's own page, playing.");

        await app.GoToAsync("now");
        await app.WaitForAsync(NowPlayingName, TestStations.First);
        Assert.False(await app.IsShownAsync(Bar), "A player bar on Now playing.");
        await app.ClickAsync(".now-controls .play-btn");
        await app.WaitForAsync(".now-title .lamp[data-status=stopped]");
        await app.GoToAsync("");
        await app.WaitForAsync(".now-mini .lamp[data-status=stopped]");
        Assert.True(await app.IsShownAsync(Bar), "No player bar on Browse again.");
        await app.GoToAsync("stations/0");
        await app.WaitForAsync(".main .now-name", TestStations.First);
        Assert.False(await app.IsShownAsync(Bar), "A player bar on the selected station's own page, stopped.");
        await app.GoToAsync("stations/1");
        await app.WaitForAsync(".main .now-name", TestStations.Second);
        Assert.True(await app.IsShownAsync(Bar), "No player bar on another station's page.");

        await app.UseLayoutAsync(desktop: false);
        await app.GoToAsync("now");
        await app.WaitForAsync(".main .now-name", TestStations.First);
        Assert.False(await app.IsShownAsync(Bar), "A mini-player on Now playing in the phone layout.");
        await app.GoToAsync("stations/0");
        await app.WaitForAsync(StationPageName, TestStations.First);
        Assert.False(await app.IsShownAsync(Bar), "A mini-player on the selected station's own page in the phone layout.");
        await app.GoToAsync("stations/1");
        await app.WaitForAsync(".main .now-name", TestStations.Second);
        Assert.True(await app.IsShownAsync(Bar), "No mini-player on another station's page in the phone layout.");
    }

    // A phone in landscape is about 850 px wide: the desktop layout, with no pane.
    [Fact]
    public async Task NoPaneOnThePhoneInLandscape()
    {
        AppTarget.SkipUnlessAsked(Platform.Phone);
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await app.UseLayoutAsync(desktop: true);

        await app.ClickInRowAsync(TestStations.First, ".play-btn");

        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        Assert.False(await app.IsShownAsync(".pane"), "A pane on the phone in landscape.");
        Assert.True(await app.IsShownAsync(Bar), "No player bar on the phone in landscape.");
    }

    private static async Task<AppSession> StartWideAsync(int width)
    {
        AppTarget.SkipUnlessAsked(Platform.Windows);
        var app = await AppSession.StartAsync(Platform.Windows);
        await ((WindowsApp)app).ResizeAsync(width);
        await app.WaitForAsync(".list .row");
        return app;
    }

    private static async Task<Measure> MeasureAsync(AppSession app)
    {
        var numbers = await app.Page.EvaluateAsync<double[]>("""
            (() => {
                const width = selector => document.querySelector(selector).getBoundingClientRect().width;
                const main = document.querySelector('.main').getBoundingClientRect();
                const pane = document.querySelector('.pane').getBoundingClientRect();
                const now = getComputedStyle(document.querySelector('.pane .now'));
                const art = document.querySelector('.pane .now-art').getBoundingClientRect();
                const info = document.querySelector('.pane .now-info').getBoundingClientRect();
                const overflow = Math.max(
                    document.scrollingElement.scrollWidth - innerWidth,
                    document.querySelector('.main').scrollWidth - document.querySelector('.main').clientWidth,
                    document.querySelector('.pane-scroll').scrollWidth - document.querySelector('.pane-scroll').clientWidth);
                return [width('.page'), pane.width, main.right, pane.left, now.gridTemplateColumns.split(' ').length, art.right <= info.left ? 1 : 0, overflow, main.width];
            })()
            """);
        return new Measure(
            numbers[0],
            numbers[1],
            numbers[2],
            numbers[3],
            (int)numbers[4],
            numbers[5] == 1,
            (int)numbers[6],
            numbers[7]);
    }

    private sealed record Measure(double Page, double Pane, double MainRight, double PaneLeft, int Columns, bool LogoBesideDetails, int Overflow, double Main);
}
