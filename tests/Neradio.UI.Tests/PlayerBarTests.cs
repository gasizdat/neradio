using Bunit;
using Neradio.Core.Playback;

namespace Neradio.UI.Tests;

public sealed class PlayerBarTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");
    private readonly Core.Stations.Station _station = Station("Jazz Lounge", Stream);

    // Player bar

    [Fact]
    public void NothingSelected()
    {
        var bar = Render<PlayerBar>();

        Assert.Contains("Nothing is playing. Pick a station in Browse.", bar.Markup);
        Assert.Empty(bar.FindAll("button.play-btn"));
    }

    [Fact]
    public void StopFromThePlayerBar()
    {
        Play(_station);
        var bar = Render<PlayerBar>();

        bar.Find("button.play-btn").Click();

        Assert.Equal(PlayerState.Stopped, Player.State);
        Assert.Contains("Jazz Lounge", bar.Find(".now-mini-name").TextContent);
        Assert.Equal("Play Jazz Lounge", bar.Find("button.play-btn").GetAttribute("aria-label"));
    }

    [Fact]
    public void PlayFromThePlayerBar()
    {
        Play(_station);
        Player.Stop(StopKind.User);
        var bar = Render<PlayerBar>();

        bar.Find("button.play-btn").Click();
        Plays(_station);

        Assert.Equal(PlayerState.Playing, Player.State);
    }

    [Fact]
    public void PlayAfterAnUnsupportedFormat()
    {
        Serve(Stream);
        Player.Play(_station);
        Rejects();
        var bar = Render<PlayerBar>();

        bar.Find("button.play-btn").Click();

        Assert.Equal(PlayerState.Connecting, Player.State);
    }

    // Status line

    [Fact]
    public void TitleWhilePlaying()
    {
        Play(_station);
        var bar = Render<PlayerBar>();

        SendTitle(_station, "Artist A - Song 1");

        bar.WaitForAssertion(() => Assert.Equal("Artist A - Song 1", Line(bar)));
    }

    [Fact]
    public void EmptyTitle()
    {
        Play(_station);
        SendTitle(_station, "Artist A - Song 1");
        var bar = Render<PlayerBar>();

        SendTitle(_station, "");

        bar.WaitForAssertion(() => Assert.Equal("No track titles from this station", Line(bar)));
    }

    [Fact]
    public void Reconnecting()
    {
        Play(_station);
        var bar = Render<PlayerBar>();

        Drops(_station);

        bar.WaitForAssertion(() => Assert.Equal("Reconnecting…", Line(bar)));
        Assert.Contains("Jazz Lounge", bar.Find(".now-mini-name").TextContent);
    }

    [Fact]
    public void UnsupportedFormat()
    {
        Serve(Stream);
        Player.Play(_station);
        var bar = Render<PlayerBar>();

        Rejects();

        bar.WaitForAssertion(() => Assert.Equal("This station's format isn't supported", Line(bar)));
    }

    [Fact]
    public void InterruptedByACall()
    {
        Play(_station);
        var bar = Render<PlayerBar>();

        Player.Stop(StopKind.Interruption);

        bar.WaitForAssertion(() => Assert.Equal("Waiting for the call or alarm to end", Line(bar)));
        bar.Find("button.play-btn").Click();
        Player.EndInterruption();
        Assert.Equal(PlayerState.Stopped, Player.State);
    }

    [Fact]
    public void Connecting()
    {
        Serve(Stream);
        Player.Play(_station);

        var bar = Render<PlayerBar>();

        Assert.Equal("Connecting…", Line(bar));
    }

    // Screens follow the player

    [Fact]
    public void StoppedFromTheSystemMediaControls()
    {
        Play(_station);
        var bar = Render<PlayerBar>();

        // As the media notification and the media key do.
        Player.Stop(StopKind.User);

        bar.WaitForAssertion(() => Assert.Equal("Stopped", Line(bar)));
    }

    private static string Line(IRenderedComponent<PlayerBar> bar) => bar.Find(".now-mini-title").TextContent;
}
