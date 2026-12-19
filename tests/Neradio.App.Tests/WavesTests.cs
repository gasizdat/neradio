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
        Assert.Equal(BothRings, await RingsAsync(app));
        await app.ScreenshotAsync("waves-now-playing");

        await app.GoToAsync("");
        await app.WaitForAsync(".list .row");
        var (small, running) = await SmallButtonsAsync(app);
        Assert.True(small >= 2, "Browse's rows and the player bar show no play buttons.");
        Assert.Equal(0, running);

        await app.GoToAsync("now");
        await app.ClickAsync(".now-controls .play-btn");
        await app.WaitForAsync(".now-title .lamp[data-status=stopped]");
        Assert.Empty(await RingsAsync(app));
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
        Assert.Equal(BothRings, await RingsAsync(app));

        await app.Page.WaitAsync("document.querySelector('.now-title .lamp[data-status=buffering]')", TimeSpan.FromSeconds(40), "the stall");
        Assert.Empty(await RingsAsync(app));
        Assert.Equal("Stop " + TestStations.Slow, await app.Page.EvaluateAsync<string>("document.querySelector('.now-controls .play-btn').getAttribute('aria-label')"));

        await app.Page.WaitAsync("document.querySelector('.now-title .lamp[data-status=playing]')", TimeSpan.FromSeconds(40), "the play on");
        Assert.Equal(BothRings, await RingsAsync(app));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ReducedMotionShowsOneStillRing(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.GoToAsync("now");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
        Assert.Equal(BothRings, await RingsAsync(app));

        await app.Page.SendAsync("Emulation.setEmulatedMedia", new { features = new[] { new { name = "prefers-reduced-motion", value = "reduce" } } });

        await app.Page.WaitAsync("matchMedia('(prefers-reduced-motion: reduce)').matches", what: "reduced motion");
        Assert.Empty(await RingsAsync(app));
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
}
