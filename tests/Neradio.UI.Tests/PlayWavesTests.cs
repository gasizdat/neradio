using Bunit;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

// The waves around the big play button are the CSS's: bUnit sees the attribute that turns them on.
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
    public void NoWavesOnTheSmallButtons()
    {
        Play(Known("Jazz Lounge"));

        var browse = Render<Browse>();
        var bar = Render<PlayerBar>();

        browse.WaitForElement(".row");
        var playing = browse.FindAll(".row button.play-btn").Single(button => button.GetAttribute("aria-label") == "Stop Jazz Lounge");
        Assert.Null(playing.GetAttribute("data-waves"));
        Assert.Null(bar.Find("button.play-btn").GetAttribute("data-waves"));
    }

    private IRenderedComponent<StationPage> RenderPage(string name)
    {
        var index = IndexOf(name);
        var page = Render<StationPage>(parameters => parameters.Add(p => p.Index, index));
        page.WaitForElement(".now");
        return page;
    }

    private static AngleSharp.Dom.IElement BigButton<T>(IRenderedComponent<T> page) where T : Microsoft.AspNetCore.Components.IComponent =>
        page.Find("button.play-btn--big");

    private static bool HasWaves<T>(IRenderedComponent<T> page) where T : Microsoft.AspNetCore.Components.IComponent
    {
        var button = BigButton(page);
        return button.HasAttribute("data-waves");
    }
}
