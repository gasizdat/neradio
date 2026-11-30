using Bunit;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

// The user's name for the station that plays, on Now playing and the player bar.
public sealed class RenamedStationTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");

    public RenamedStationTests()
    {
        StationList = $$"""{"version": 1, "stations": [{"name": "SomaFM n5MD", "streams": ["{{Stream}}"]}]}""";
    }

    [Fact]
    public void RenamedStationPlaying()
    {
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "Glitch", null, null);
        Play(station);

        var now = Render<NowPlaying>();
        var bar = Render<PlayerBar>();

        Assert.Equal("Glitch", now.Find(".now-name").TextContent);
        Assert.Equal("Glitch", bar.Find(".now-mini-name span:last-child").TextContent);
        Assert.Equal("Stop Glitch", bar.Find("button.play-btn").GetAttribute("aria-label"));
    }

    [Fact]
    public void RenamedWhilePlaying()
    {
        var station = Known("SomaFM n5MD");
        Play(station);
        var now = Render<NowPlaying>();
        var bar = Render<PlayerBar>();

        Library.Edit(station, "Glitch", null, null);

        now.WaitForAssertion(() => Assert.Equal("Glitch", now.Find(".now-name").TextContent));
        bar.WaitForAssertion(() => Assert.Equal("Glitch", bar.Find(".now-mini-name span:last-child").TextContent));
    }

    [Fact]
    public void RenamedStationOnNowPlaying()
    {
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "Glitch", null, null);
        Play(station);

        var now = Render<NowPlaying>();

        Assert.Equal("Glitch", now.Find(".now-name").TextContent);
        var note = now.Find(".now-name + .original");
        Assert.Equal("Renamed", note.QuerySelector(".tag")!.TextContent);
        Assert.Contains("Original name: SomaFM n5MD", note.TextContent);
    }

    [Fact]
    public void StationWithTheUsersLogoOnlyHasNoOriginalName()
    {
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "", Core.Stations.Station.InitialsTile, null);
        Play(station);

        var now = Render<NowPlaying>();

        Assert.DoesNotContain("Original name", now.Markup);
    }

    [Fact]
    public void ResetRemovesTheOriginalName()
    {
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "Glitch", null, null);
        Play(station);
        var now = Render<NowPlaying>();

        Library.ResetName(station);

        now.WaitForAssertion(() => Assert.DoesNotContain("Original name", now.Markup));
        Assert.Equal("SomaFM n5MD", now.Find(".now-name").TextContent);
    }
}
