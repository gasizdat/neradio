using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// The rings around a play button are two pseudo-elements with a CSS animation, which the page reports
// through its animations. The slow station stalls about 16 s after its play.
public sealed class WavesTests
{
    private const string Bar = ".player .now-mini";
    private const string BarButton = ".player .play-btn";
    private const string BigButton = ".now-controls .play-btn--big";
    private static readonly string[] BothRings = ["::after", "::before"];

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RingsRunOnEveryButtonOfThePlayingStationAndNotOnTheOtherRows(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");

        await app.GoToAsync("now");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
        var rings = await RingsAsync(app);
        Assert.Equal(BothRings, rings);
        var hiddenBar = await RingsAsync(app, BarButton);
        Assert.Empty(hiddenBar);
        await SaveScreenAsync(app, "waves-now-playing");

        await app.GoToAsync("stations/0");
        await app.WaitForAsync(".now-name", TestStations.First);
        var pageRings = await RingsAsync(app);
        Assert.Equal(BothRings, pageRings);
        var hiddenBarOnPage = await RingsAsync(app, BarButton);
        Assert.Empty(hiddenBarOnPage);
        await SaveScreenAsync(app, "waves-station-page");

        await app.GoToAsync("");
        await app.WaitForAsync(".list .row");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        Assert.True(await app.IsShownAsync(Bar), "No player bar on Browse.");
        var barRings = await RingsAsync(app, BarButton);
        Assert.Equal(BothRings, barRings);
        var (playingRow, others, running) = await RowButtonsAsync(app);
        Assert.Equal(BothRings, playingRow);
        Assert.True(others >= 1, "Browse's other rows show no play buttons.");
        Assert.Equal(0, running);
        await SaveScreenAsync(app, "waves-player-bar");

        await app.GoToAsync("now");
        await app.ClickAsync(".now-controls .play-btn");
        await app.WaitForAsync(".now-title .lamp[data-status=stopped]");
        var stopped = await RingsAsync(app);
        Assert.Empty(stopped);
        await app.GoToAsync("");
        await app.WaitForAsync(".now-mini .lamp[data-status=stopped]");
        var stoppedBar = await RingsAsync(app, BarButton);
        Assert.Empty(stoppedBar);
    }

    // The phone layout's mini-player is the same button, and a ring that passes the screen's edge would make
    // the page scroll sideways.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RingsRunOnTheMiniPlayerAndTheBarInBothLayoutsWithoutScrollingSideways(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");

        foreach (var desktop in new[] { false, true })
        {
            await app.UseLayoutAsync(desktop);
            await app.GoToAsync("");
            await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
            Assert.True(await app.IsShownAsync(Bar), $"No player bar on Browse, desktop layout: {desktop}.");
            var rings = await RingsAsync(app, BarButton);
            Assert.Equal(BothRings, rings);
            var scrolls = await app.Page.EvaluateAsync<string>("""
                (() => {
                    const main = document.querySelector('.main');
                    const page = document.scrollingElement;
                    if (page.scrollWidth > innerWidth) return `the page ${page.scrollWidth} > ${innerWidth}`;
                    return main.scrollWidth > main.clientWidth ? `${main.scrollWidth} > ${main.clientWidth}` : '';
                })()
                """);
            Assert.True(scrolls == "", $"Browse scrolls sideways with the bar's rings running, desktop layout {desktop}: {scrolls}.");
            await SaveScreenAsync(app, desktop ? "waves-player-bar-desktop" : "waves-player-bar-phone");
        }
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task BarRingsStopWhileTheStationRebuffersAndComeBackOncePlayingOn(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        TestStreams.Shared.Share = 0.5;
        await app.ClickInRowAsync(TestStations.Slow, ".play-btn");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        Assert.True(await app.IsShownAsync(Bar), "No player bar on Browse.");
        var playing = await RingsAsync(app, BarButton);
        Assert.Equal(BothRings, playing);

        await app.Page.WaitAsync("document.querySelector('.now-mini .lamp[data-status=buffering]')", TimeSpan.FromSeconds(40), "the stall");
        var buffering = await RingsAsync(app, BarButton);
        Assert.Empty(buffering);
        var label = await app.Page.EvaluateAsync<string>("document.querySelector('.player .play-btn').getAttribute('aria-label')");
        Assert.Equal("Stop " + TestStations.Slow, label);

        await app.Page.WaitAsync("document.querySelector('.now-mini .lamp[data-status=playing]')", TimeSpan.FromSeconds(40), "the play on");
        var again = await RingsAsync(app, BarButton);
        Assert.Equal(BothRings, again);
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task BarRingsPauseWhileTheAppIsHiddenAndRunAgainWhenItsBack(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        var front = await RingsAsync(app, BarButton);

        await app.HideAsync();
        await app.Page.WaitAsync("document.visibilityState === 'hidden'", TimeSpan.FromSeconds(10), "the page hidden");
        var hidden = await RingsAsync(app, BarButton);
        await app.ReturnAsync();
        await app.Page.WaitAsync("document.visibilityState === 'visible'", TimeSpan.FromSeconds(10), "the page shown again");
        var back = await RingsAsync(app, BarButton);

        Assert.Equal(BothRings, front);
        Assert.Empty(hidden);
        Assert.Equal(BothRings, back);
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ReducedMotionShowsOneStillRingOnThePlayerBar(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        var rings = await RingsAsync(app, BarButton);
        Assert.Equal(BothRings, rings);

        await app.Page.SendAsync("Emulation.setEmulatedMedia", new { features = new[] { new { name = "prefers-reduced-motion", value = "reduce" } } });

        await app.Page.WaitAsync("matchMedia('(prefers-reduced-motion: reduce)').matches", what: "reduced motion");
        var still = await RingsAsync(app, BarButton);
        Assert.Empty(still);
        var ring = await app.Page.EvaluateAsync<string>("""
            (() => {
                const button = document.querySelector('.player .play-btn');
                const before = getComputedStyle(button, '::before');
                const after = getComputedStyle(button, '::after');
                return [before.opacity, before.content, after.display].join('|');
            })()
            """);
        Assert.Equal("0.5|\"\"|none", ring);
    }

    // A ring that passes the page's edge would make Now playing scroll sideways. The narrow layout wraps
    // the controls, which puts the big button at the edge.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RingsDontMakeThePageScrollSideways(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");

        foreach (var desktop in new[] { false, true })
        {
            await app.UseLayoutAsync(desktop);
            await app.GoToAsync("now");
            await app.WaitForAsync(".now-title .lamp[data-status=playing]");
            var rings = await RingsAsync(app);
            Assert.Equal(BothRings, rings);
            var scrolls = await app.Page.EvaluateAsync<string>("""
                (() => {
                    const main = document.querySelector('.main');
                    return main.scrollWidth > main.clientWidth ? `${main.scrollWidth} > ${main.clientWidth}` : '';
                })()
                """);
            Assert.True(scrolls == "", $"Now playing scrolls sideways with the rings running: {scrolls}.");
        }
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RingsStopWhileTheStationRebuffersAndComeBackOncePlayingOn(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        TestStreams.Shared.Share = 0.5;
        await app.ClickInRowAsync(TestStations.Slow, ".row-link");
        await app.ClickAsync(".now-controls .play-btn");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
        var playing = await RingsAsync(app);
        Assert.Equal(BothRings, playing);

        await app.Page.WaitAsync("document.querySelector('.now-title .lamp[data-status=buffering]')", TimeSpan.FromSeconds(40), "the stall");
        var buffering = await RingsAsync(app);
        Assert.Empty(buffering);
        var label = await app.Page.EvaluateAsync<string>("document.querySelector('.now-controls .play-btn').getAttribute('aria-label')");
        Assert.Equal("Stop " + TestStations.Slow, label);

        await app.Page.WaitAsync("document.querySelector('.now-title .lamp[data-status=playing]')", TimeSpan.FromSeconds(40), "the play on");
        var again = await RingsAsync(app);
        Assert.Equal(BothRings, again);
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ReducedMotionShowsOneStillRing(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.GoToAsync("now");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
        var rings = await RingsAsync(app);
        Assert.Equal(BothRings, rings);

        await app.Page.SendAsync("Emulation.setEmulatedMedia", new { features = new[] { new { name = "prefers-reduced-motion", value = "reduce" } } });

        await app.Page.WaitAsync("matchMedia('(prefers-reduced-motion: reduce)').matches", what: "reduced motion");
        var still = await RingsAsync(app);
        Assert.Empty(still);
        var ring = await app.Page.EvaluateAsync<string>("""
            (() => {
                const button = document.querySelector('.now-controls .play-btn--big');
                const before = getComputedStyle(button, '::before');
                const after = getComputedStyle(button, '::after');
                return [before.opacity, before.content, after.display].join('|');
            })()
            """);
        Assert.Equal("0.5|\"\"|none", ring);
        await app.ScreenshotAsync("waves-reduced-motion");
    }

    // Windows' page draws no frame once the window is minimized, but the phone's draws them for as long
    // as the page asks, after the home button: it said hidden, and an animation frame came 52 times in a
    // second. So the page itself pauses the rings while it's hidden.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RingsPauseWhileTheAppIsHiddenAndRunAgainWhenItsBack(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayOnNowPlayingAsync(app);
        var front = await RingsAsync(app);

        await app.HideAsync();
        await app.Page.WaitAsync("document.visibilityState === 'hidden'", TimeSpan.FromSeconds(10), "the page hidden");
        var hidden = await RingsAsync(app);
        await app.ReturnAsync();
        await app.Page.WaitAsync("document.visibilityState === 'visible'", TimeSpan.FromSeconds(10), "the page shown again");
        var back = await RingsAsync(app);

        Assert.Equal(BothRings, front);
        Assert.Empty(hidden);
        Assert.Equal(BothRings, back);
    }

    // People listen with the screen off for hours, which is where an animation that runs on would cost
    // the most.
    [Fact]
    public async Task RingsPauseWhileThePhonesScreenIsOffAndRunAgainWhenItsOn()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        var phone = (PhoneApp)app;
        await PlayOnNowPlayingAsync(app);
        var front = await RingsAsync(app);

        await phone.SleepAsync();
        await app.Page.WaitAsync("document.visibilityState === 'hidden'", TimeSpan.FromSeconds(10), "the page hidden");
        var off = await RingsAsync(app);
        await app.ReturnAsync();
        await app.Page.WaitAsync("document.visibilityState === 'visible'", TimeSpan.FromSeconds(10), "the page shown again");
        var back = await RingsAsync(app);

        Assert.Equal(BothRings, front);
        Assert.Empty(off);
        Assert.Equal(BothRings, back);
    }

    // The owner's choice: a window that is shown but has lost the focus keeps its rings, as the audio
    // plays on.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task FramesGoOnWhileTheAppIsShownWithoutTheFocus(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayOnNowPlayingAsync(app);

        await app.UnfocusAsync();
        var unfocused = await FramesAsync(app);
        var rings = await RingsAsync(app);
        await app.ReturnAsync();

        Assert.False(unfocused.HasFocus, $"The page kept the focus: {unfocused}.");
        Assert.True(unfocused.Visibility == "visible" && unfocused.Frames >= 10, $"Without the focus: {unfocused}.");
        Assert.Equal(BothRings, rings);
    }

    // For a person to look at, and the rings of a group's row: the bar's rings beside the timer's time left, which
    // only the desktop's bar has, and the playing station's row in a group.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RingsBesideTheSleepTimersTimeLeftAndOnTheRowInAGroup(Platform platform)
    {
        var library = TestStations.Library(TestStreams.Shared, renamed: null, ("Evening", [0, 1, 2]));
        await using var app = await AppSession.StartAsync(platform, new Dictionary<string, byte[]> { ["library.json"] = library });
        if (app is WindowsApp windows)
            await windows.ResizeAsync(1000);
        await app.WaitForAsync(".list .row");
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");

        if (platform == Platform.Windows)
        {
            await app.ClickAsync(".player [aria-label='Sleep timer']");
            await app.WaitForAsync(".sheet");
            await app.ClickAsync(".sheet .chip", "30 min");
            await app.Page.WaitAsync("/^(29|30):\\d\\d$/.test(document.querySelector('.player .timer-chip')?.textContent ?? '')", what: "the time left on the bar");
            var barRings = await RingsAsync(app, BarButton);
            Assert.Equal(BothRings, barRings);
            await SaveScreenAsync(app, "waves-player-bar-timer");
        }

        await app.GoToAsync("groups");
        await app.ClickAsync(".group-card", "3 stations");
        await app.WaitForAsync(".group-head h1", "Evening");
        await app.WaitForAsync(".list .row");
        var (playingRow, others, running) = await RowButtonsAsync(app);
        Assert.Equal(BothRings, playingRow);
        Assert.True(others >= 1, "The group's other rows show no play buttons.");
        Assert.Equal(0, running);
        await SaveScreenAsync(app, "waves-group");
    }

    // From the screen itself: the phone's DevTools capture drew the rings' button with a stop icon at
    // half its size, which the screen doesn't show.
    private static async Task SaveScreenAsync(AppSession app, string name)
    {
        var path = Path.Combine(AppTarget.Screenshots, app.Platform.ToString(), name + ".png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var screen = await app.ScreenAsync();
        await File.WriteAllBytesAsync(path, screen);
    }

    private static async Task PlayOnNowPlayingAsync(AppSession app)
    {
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.GoToAsync("now");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
    }

    // The names of the rings that run on the selected station's big button, or on the one that the selector
    // names.
    private static Task<string[]> RingsAsync(AppSession app, string button = BigButton) =>
        app.Page.EvaluateAsync<string[]>($$"""
            (() => {
                const button = document.querySelector('{{button}}');
                return button.getAnimations({ subtree: true })
                    .filter(animation => animation.effect.pseudoElement && animation.playState === 'running')
                    .map(animation => animation.effect.pseudoElement)
                    .sort();
            })()
            """);

    // The rings that run on the playing station's row, and how many other rows' buttons there are and run an
    // animation.
    private static async Task<(string[] Playing, int Others, int Running)> RowButtonsAsync(AppSession app)
    {
        var read = await app.Page.EvaluateAsync<string>("""
            (() => {
                const buttons = [...document.querySelectorAll('.list .row .play-btn')];
                const running = button => button.getAnimations({ subtree: true })
                    .filter(animation => animation.effect.pseudoElement && animation.playState === 'running')
                    .map(animation => animation.effect.pseudoElement)
                    .sort();
                const playing = buttons.filter(button => button.getAttribute('aria-label').startsWith('Stop '));
                const others = buttons.filter(button => !playing.includes(button));
                return JSON.stringify({
                    playing: playing.flatMap(running),
                    others: others.length,
                    running: others.filter(button => button.getAnimations({ subtree: true }).length > 0).length
                });
            })()
            """);
        var rows = System.Text.Json.JsonDocument.Parse(read).RootElement;
        var rings = rows.GetProperty("playing").EnumerateArray().Select(ring => ring.GetString()!);
        return ([.. rings], rows.GetProperty("others").GetInt32(), rows.GetProperty("running").GetInt32());
    }

    // The page's visibility, the focus and the animation frames it draws in a second.
    private static async Task<Drawn> FramesAsync(AppSession app)
    {
        var read = await app.Page.EvaluateAsync<string>("""
            new Promise(resolve => {
                let frames = 0;
                let frame = requestAnimationFrame(function count() {
                    frames++;
                    frame = requestAnimationFrame(count);
                });
                setTimeout(() => {
                    cancelAnimationFrame(frame);
                    resolve(`${document.visibilityState} ${document.hasFocus()} ${frames}`);
                }, 1000);
            })
            """);
        var parts = read.Split(' ');
        return new Drawn(parts[0], parts[1] == "true", int.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture));
    }

    private sealed record Drawn(string Visibility, bool HasFocus, int Frames);
}
