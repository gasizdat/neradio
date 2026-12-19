using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// The rings around the big play button are two pseudo-elements with a CSS animation, which the page
// reports through its animations. The slow station stalls about 16 s after its play.
public sealed class WavesTests
{
    private static readonly string[] BothRings = ["::after", "::before"];

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RingsRunWhileTheStationPlaysAndOnTheBigButtonOnly(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");

        await app.GoToAsync("now");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
        var rings = await RingsAsync(app);
        Assert.Equal(BothRings, rings);
        await SaveScreenAsync(app, "waves-now-playing");

        await app.GoToAsync("stations/0");
        await app.WaitForAsync(".now-name", TestStations.First);
        var pageRings = await RingsAsync(app);
        Assert.Equal(BothRings, pageRings);
        await SaveScreenAsync(app, "waves-station-page");

        await app.GoToAsync("");
        await app.WaitForAsync(".list .row");
        var (small, running) = await SmallButtonsAsync(app);
        Assert.True(small >= 2, "Browse's rows and the player bar show no play buttons.");
        Assert.Equal(0, running);

        await app.GoToAsync("now");
        await app.ClickAsync(".now-controls .play-btn");
        await app.WaitForAsync(".now-title .lamp[data-status=stopped]");
        var stopped = await RingsAsync(app);
        Assert.Empty(stopped);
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

    // The names of the rings that run on the selected station's big button.
    private static Task<string[]> RingsAsync(AppSession app) =>
        app.Page.EvaluateAsync<string[]>("""
            (() => {
                const button = document.querySelector('.now-controls .play-btn--big');
                return button.getAnimations({ subtree: true })
                    .filter(animation => animation.effect.pseudoElement && animation.playState === 'running')
                    .map(animation => animation.effect.pseudoElement)
                    .sort();
            })()
            """);

    // The play buttons of the rows and the player bar, and how many of them run an animation.
    private static async Task<(int Total, int Running)> SmallButtonsAsync(AppSession app)
    {
        var counts = await app.Page.EvaluateAsync<int[]>("""
            (() => {
                const buttons = [...document.querySelectorAll('.play-btn:not(.play-btn--big)')];
                return [buttons.length, buttons.filter(button => button.getAnimations({ subtree: true }).length > 0).length];
            })()
            """);
        return (counts[0], counts[1]);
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
