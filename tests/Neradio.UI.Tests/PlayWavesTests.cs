using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

// The waves around the big play button and the player bar's are the CSS's: bUnit sees the attribute that turns them on.
public sealed class PlayWavesTests : ScreenContext
{
    private static readonly Uri Jazz = new("https://a.example/live");
    private static readonly Uri Night = new("https://b.example/live");

    public PlayWavesTests()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "streams": ["{{Jazz}}"]},
                {"name": "Night Radio", "streams": ["{{Night}}"]}
            ]}
            """;
    }

    [Fact]
    public void WavesWhilePlaying()
    {
        Play(Known("Jazz Lounge"));

        var now = Render<NowPlaying>();

        Assert.True(HasWaves(now));
    }

    [Fact]
    public void NoWavesWhileConnecting()
    {
        Serve(Jazz);
        Player.Play(Known("Jazz Lounge"));

        var now = Render<NowPlaying>();

        Assert.Equal(PlayerState.Connecting, Player.State);
        Assert.False(HasWaves(now));
    }

    [Fact]
    public void NoWavesWhileReconnecting()
    {
        var station = Known("Jazz Lounge");
        Play(station);
        var now = Render<NowPlaying>();

        Drops(station);

        now.WaitForAssertion(() => Assert.Equal(PlayerState.Reconnecting, Player.State));
        now.WaitForAssertion(() => Assert.False(HasWaves(now)));
    }

    [Fact]
    public void NoWavesWhileInterrupted()
    {
        Play(Known("Jazz Lounge"));
        var now = Render<NowPlaying>();

        Player.Stop(StopKind.Interruption);

        now.WaitForAssertion(() => Assert.Equal(PlayerState.Interrupted, Player.State));
        now.WaitForAssertion(() => Assert.False(HasWaves(now)));
        // The button still stops the station, as it does in every active state.
        Assert.Equal("Stop Jazz Lounge", BigButton(now).GetAttribute("aria-label"));
    }

    [Fact]
    public void NoWavesWhileBufferingAndTheyComeBackOncePlayingOn()
    {
        Play(Known("Jazz Lounge"));
        var now = Render<NowPlaying>();

        Stalls();

        now.WaitForAssertion(() => Assert.Equal(PlayerState.Buffering, Player.State));
        now.WaitForAssertion(() => Assert.False(HasWaves(now)));
        Assert.Equal("Stop Jazz Lounge", BigButton(now).GetAttribute("aria-label"));
        Resumes();
        now.WaitForAssertion(() => Assert.True(HasWaves(now)));
    }

    [Fact]
    public void WavesStartAndStopWithThePlay()
    {
        Serve(Jazz);
        var now = Render<NowPlaying>();
        var station = Known("Jazz Lounge");

        Player.Play(station);
        Plays(station);

        now.WaitForAssertion(() => Assert.True(HasWaves(now)));
        BigButton(now).Click();
        Assert.Equal(PlayerState.Stopped, Player.State);
        now.WaitForAssertion(() => Assert.False(HasWaves(now)));
    }

    [Fact]
    public void NoWavesOnAnotherStationsPage()
    {
        Play(Known("Jazz Lounge"));

        var page = RenderPage("Night Radio");

        Assert.False(HasWaves(page));
    }

    [Fact]
    public void WavesOnThePlayingStationsPage()
    {
        Play(Known("Jazz Lounge"));

        var page = RenderPage("Jazz Lounge");

        Assert.True(HasWaves(page));
    }

    [Fact]
    public void WavesOnThePlayerBarWhilePlayingAndNotInTheOtherStates()
    {
        var station = Known("Jazz Lounge");
        Serve(Jazz);
        var bar = Render<PlayerBar>();

        Player.Play(station);
        bar.WaitForAssertion(() => Assert.Equal(PlayerState.Connecting, Player.State));
        Assert.False(BarHasWaves(bar));

        Plays(station);
        bar.WaitForAssertion(() => Assert.True(BarHasWaves(bar)));

        Stalls();
        bar.WaitForAssertion(() => Assert.Equal(PlayerState.Buffering, Player.State));
        bar.WaitForAssertion(() => Assert.False(BarHasWaves(bar)));
        Resumes();
        bar.WaitForAssertion(() => Assert.True(BarHasWaves(bar)));

        Drops(station);
        bar.WaitForAssertion(() => Assert.Equal(PlayerState.Reconnecting, Player.State));
        bar.WaitForAssertion(() => Assert.False(BarHasWaves(bar)));
    }

    [Fact]
    public void NoWavesOnThePlayerBarWhileInterruptedOrStopped()
    {
        Play(Known("Jazz Lounge"));
        var bar = Render<PlayerBar>();
        Assert.True(BarHasWaves(bar));

        Player.Stop(StopKind.Interruption);

        bar.WaitForAssertion(() => Assert.Equal(PlayerState.Interrupted, Player.State));
        bar.WaitForAssertion(() => Assert.False(BarHasWaves(bar)));
        Plays(Known("Jazz Lounge"));
        Player.Stop(StopKind.User);
        bar.WaitForAssertion(() => Assert.Equal(PlayerState.Stopped, Player.State));
        bar.WaitForAssertion(() => Assert.False(BarHasWaves(bar)));
    }

    [Fact]
    public void WavesOnThePlayingStationsRowAndNotOnTheOthers()
    {
        Play(Known("Jazz Lounge"));

        var browse = Render<Browse>();

        browse.WaitForElement(".row");
        Assert.Equal(["Jazz Lounge"], RowsWithWaves(browse));
    }

    [Fact]
    public void WavesOnThePlayingStationsRowInAGroupAndNotOnTheOthers()
    {
        Load();
        var night = Library.CreateGroup("Night drive")!;
        Library.Add(night, Known("Night Radio"));
        Library.Add(night, Known("Jazz Lounge"));
        Play(Known("Jazz Lounge"));

        var page = Render<GroupPage>(parameters => parameters.Add(p => p.Key, Routes.OfGroup(night)["groups/".Length..]));

        page.WaitForElement(".row");
        Assert.Equal(["Jazz Lounge"], RowsWithWaves(page));
    }

    [Fact]
    public void NoWavesOnTheRowsWhileTheStationRebuffers()
    {
        Play(Known("Jazz Lounge"));
        var browse = Render<Browse>();
        browse.WaitForElement(".row");

        Stalls();

        browse.WaitForAssertion(() => Assert.Equal(PlayerState.Buffering, Player.State));
        browse.WaitForAssertion(() => Assert.Empty(RowsWithWaves(browse)));
    }
    private IRenderedComponent<StationPage> RenderPage(string name)
    {
        var index = IndexOf(name);
        var page = Render<StationPage>(parameters => parameters.Add(p => p.Index, index));
        page.WaitForElement(".now");
        return page;
    }

    private static IElement BigButton<T>(IRenderedComponent<T> page) where T : IComponent =>
        page.Find("button.play-btn--big");

    private static string[] RowsWithWaves<T>(IRenderedComponent<T> page) where T : IComponent =>
        [.. page.FindAll(".row").Where(row => row.QuerySelector("button.play-btn")!.HasAttribute("data-waves")).Select(row => row.QuerySelector(".row-title > span")!.TextContent)];

    private static bool BarHasWaves(IRenderedComponent<PlayerBar> bar) =>
        bar.Find("button.play-btn").HasAttribute("data-waves");

    private static bool HasWaves<T>(IRenderedComponent<T> page) where T : IComponent
    {
        var button = BigButton(page);
        return button.HasAttribute("data-waves");
    }
}
