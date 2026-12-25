using Bunit;
using Microsoft.JSInterop;
using Neradio.Core.Playback;

namespace Neradio.UI.Tests;

// The pane is rendered only while the window is at least 1280 px wide, which the script tells the shell:
// these set what it answers, and call the shell as it does when the width crosses 1280 px. Which of them
// the CSS shows is for the app tests.
public sealed class NowPaneTests : ScreenContext
{
    private static readonly Uri Jazz = new("https://a.example/live");
    private static readonly Uri News = new("https://b.example/news");

    public NowPaneTests()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "streams": ["{{Jazz}}"]},
                {"name": "Radio Bremen", "streams": ["{{News}}"]}
            ]}
            """;
    }

    [Fact]
    public void PaneBesideBrowse()
    {
        var jazz = Known("Jazz Lounge");
        Play(jazz);
        SendTitle(jazz, "Song A");
        WatchWide.SetResult(true);

        var app = RenderApp();

        var pane = app.WaitForElement(".pane");
        Assert.Equal("Jazz Lounge", pane.QuerySelector(".now-name")!.TextContent);
        Assert.Equal("Song A", pane.QuerySelector(".now-title")!.TextContent.Trim());
        Assert.Single(pane.QuerySelectorAll(".logo"));
        Assert.Single(pane.QuerySelectorAll("button.play-btn--big"));
        Assert.Contains("In your groups", pane.TextContent);
        Assert.NotNull(app.Find(".app").GetAttribute("data-wide"));
        Assert.NotEmpty(app.FindAll(".list .row"));
    }

    [Fact]
    public void PaneBesideAnotherStationsPage()
    {
        Play(Known("Jazz Lounge"));
        WatchWide.SetResult(true);

        var app = RenderApp(Routes.OfStation(IndexOf("Radio Bremen")));

        app.WaitForElement(".pane");
        Assert.Equal("Radio Bremen", app.Find(".main .now-name").TextContent);
        Assert.Equal("Jazz Lounge", app.Find(".pane .now-name").TextContent);
    }

    [Fact]
    public void PaneOfAnOwnStation()
    {
        Load();
        var (kitchen, _) = Library.AddStation(new Uri("https://k1.example/live"), "Kitchen Radio");
        Play(kitchen);
        WatchWide.SetResult(true);

        var app = RenderApp("groups/favorites");

        var pane = app.WaitForElement(".pane");
        Assert.Equal("Kitchen Radio", pane.QuerySelector(".now-name")!.TextContent);
        Assert.DoesNotContain("Delete station", pane.TextContent);
    }

    [Fact]
    public void PaneBesideTheEqualizer()
    {
        Play(Known("Jazz Lounge"));
        WatchWide.SetResult(true);

        var app = RenderApp("now/equalizer");

        var pane = app.WaitForElement(".pane");
        Assert.Equal("Jazz Lounge", pane.QuerySelector(".now-name")!.TextContent);
        Assert.Single(pane.QuerySelectorAll("button.play-btn--big"));
        Assert.Equal("station-equalizer", app.Find(".app").GetAttribute("data-route"));
    }

    [Fact]
    public void NoPaneOnNowPlaying()
    {
        Play(Known("Jazz Lounge"));
        WatchWide.SetResult(true);

        var app = RenderApp("now");

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".page .now-name").TextContent));
        app.WaitForAssertion(() => Assert.NotNull(app.Find(".app").GetAttribute("data-wide")));
        Assert.Empty(app.FindAll(".pane"));
    }

    [Fact]
    public void NoPaneOnTheSelectedStationsPage()
    {
        Play(Known("Jazz Lounge"));
        WatchWide.SetResult(true);

        var app = RenderApp(Routes.OfStation(IndexOf("Jazz Lounge")));

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".page .now-name").TextContent));
        app.WaitForAssertion(() => Assert.NotNull(app.Find(".app").GetAttribute("data-wide")));
        Assert.Empty(app.FindAll(".pane"));
    }

    [Fact]
    public void NoPaneBeforeAStationIsSelected()
    {
        WatchWide.SetResult(true);

        var app = RenderApp();

        app.WaitForElement(".row");
        app.WaitForAssertion(() => Assert.NotNull(app.Find(".app").GetAttribute("data-wide")));
        Assert.Empty(app.FindAll(".pane"));
        Assert.Contains("Nothing is playing", app.Find(".player").TextContent);
    }

    [Fact]
    public void NoPaneOnANarrowerWindow()
    {
        Play(Known("Jazz Lounge"));

        var app = RenderApp();

        app.WaitForElement(".row");
        Assert.Empty(app.FindAll(".pane"));
        Assert.Null(app.Find(".app").GetAttribute("data-wide"));
        Assert.Single(app.FindAll(".player .now-mini"));
    }

    [Fact]
    public void PaneAppearsWithTheFirstStationPlayed()
    {
        Serve(Jazz);
        WatchWide.SetResult(true);
        var app = RenderApp();
        app.WaitForElement(".row");
        Assert.Empty(app.FindAll(".pane"));

        app.Find(".row button.play-btn").Click();

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".pane .now-name").TextContent));
    }

    [Fact]
    public async Task PaneComesAndGoesWithTheWidthAndPlaybackGoesOn()
    {
        Play(Known("Jazz Lounge"));
        var app = RenderApp();
        app.WaitForElement(".row");
        Assert.Empty(app.FindAll(".pane"));

        await WidenAsync(app, true);

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".pane .now-name").TextContent));
        Assert.Equal(PlayerState.Playing, Player.State);

        await WidenAsync(app, false);

        app.WaitForAssertion(() => Assert.Empty(app.FindAll(".pane")));
        Assert.Null(app.Find(".app").GetAttribute("data-wide"));
        Assert.Equal(PlayerState.Playing, Player.State);
    }

    [Fact]
    public void StopFromThePane()
    {
        Play(Known("Jazz Lounge"));
        WatchWide.SetResult(true);
        var app = RenderApp();
        var button = app.WaitForElement(".pane button.play-btn--big");
        Assert.Equal("Stop Jazz Lounge", button.GetAttribute("aria-label"));

        button.Click();

        Assert.Equal(PlayerState.Stopped, Player.State);
        app.WaitForAssertion(() => Assert.Equal("Play Jazz Lounge", app.Find(".pane button.play-btn--big").GetAttribute("aria-label")));
        Assert.Equal("stopped", app.Find(".pane .lamp").GetAttribute("data-status"));
    }

    [Fact]
    public void SleepTimerSetInThePaneShowsOnNowPlaying()
    {
        Play(Known("Jazz Lounge"));
        WatchWide.SetResult(true);
        var app = RenderApp();
        var pane = app.WaitForElement(".pane");
        pane.QuerySelector("button[aria-label='Sleep timer']")!.Click();
        app.FindAll(".sheet .chip").Single(chip => chip.TextContent == "30 min").Click();
        Advance(10 * 60);

        NavigateTo("now");

        app.WaitForAssertion(() => Assert.Equal("20:00", app.Find(".page .timer-chip").TextContent));
    }

    // The pane's station follows the player when another one is played from a list.
    [Fact]
    public void PaneFollowsTheStationThatPlays()
    {
        var jazz = Known("Jazz Lounge");
        Play(jazz);
        WatchWide.SetResult(true);
        var app = RenderApp();
        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".pane .now-name").TextContent));
        var bremen = Known("Radio Bremen");

        Serve(bremen.PrimaryStream);
        Player.Play(bremen);

        app.WaitForAssertion(() => Assert.Equal("Radio Bremen", app.Find(".pane .now-name").TextContent));
    }

    private async Task WidenAsync(IRenderedComponent<Main> app, bool isWide)
    {
        var shell = (DotNetObjectReference<Shell>)JSInterop.Invocations["neradio.watchWide"][^1].Arguments[0]!;
        await app.InvokeAsync(() => shell.Value.WideChanged(isWide));
    }
}
