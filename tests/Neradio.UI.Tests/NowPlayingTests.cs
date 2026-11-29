using Bunit;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class NowPlayingTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");

    // Selected station's details

    [Fact]
    public void StationWithEveryDetail()
    {
        var station = new Station
        {
            Name = "Jazz Lounge",
            PrimaryStream = Stream,
            Genres = ["jazz", "lounge"],
            Country = "US",
            Language = "en",
            Bitrate = 128,
        };
        Play(station);

        var now = Render<NowPlaying>();

        var terms = now.FindAll(".facts dt").Select(term => term.TextContent);
        var values = now.FindAll(".facts dd").Select(value => value.TextContent);
        Assert.Equal(["Genre", "Country", "Language", "Bitrate"], terms);
        Assert.Equal(["jazz, lounge", "US", "en", "128 kbps"], values);
    }

    [Fact]
    public void StationWithOnlyAName()
    {
        Play(Station("Jazz Lounge", Stream));

        var now = Render<NowPlaying>();

        Assert.Single(now.FindAll(".now .logo"));
        Assert.Equal("Jazz Lounge", now.Find(".now-name").TextContent);
        Assert.Empty(now.FindAll(".facts"));
    }

    [Fact]
    public void NothingSelected()
    {
        var now = Render<NowPlaying>();

        Assert.Contains("Nothing is playing yet.", now.Markup);
    }

    [Fact]
    public void OpensAtTheTop()
    {
        var now = Render<NowPlaying>();

        now.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.scrollToTop"));
    }

    [Fact]
    public void GroupsOfThePlayingStation()
    {
        StationList = ListedStation;
        var station = Known("Jazz Lounge");
        Library.Add(Library.Groups.First(), station);
        Library.CreateGroup("Night drive", station);
        Play(station);

        var now = Render<NowPlaying>();

        var chips = now.FindAll(".chip--member");
        Assert.Equal(["Favorites", "Night drive"], chips.Select(chip => chip.FirstChild!.TextContent));
        Assert.All(chips, chip => Assert.NotNull(chip.QuerySelector("button")));
        Assert.Equal("Add to group", now.Find(".chip--add").TextContent);
    }

    [Fact]
    public void StarOnNowPlaying()
    {
        StationList = ListedStation;
        var station = Known("Jazz Lounge");
        Play(station);
        var now = Render<NowPlaying>();
        Assert.Empty(now.FindAll(".chip--member"));

        now.Find(".now-controls .star").Click();

        Assert.Equal([station], Library.Groups.First().Stations);
        now.WaitForAssertion(() => Assert.Equal("Favorites", now.Find(".chip--member").FirstChild!.TextContent));
    }

    [Fact]
    public void NameAndLogoOnNowPlaying()
    {
        StationList = ListedStation;
        Play(Known("Jazz Lounge"));
        var now = Render<NowPlaying>();

        now.FindAll(".now-controls .btn").Single(button => button.TextContent.Contains("Name and logo")).Click();

        Assert.Equal("Jazz Lounge", now.Find(".sheet #station-name").GetAttribute("placeholder"));
    }

    // Now playing is the station's page, so it has no link to it.
    [Fact]
    public void NoLinkToTheStationPage()
    {
        StationList = ListedStation;
        Play(Known("Jazz Lounge"));

        var now = Render<NowPlaying>();

        Assert.DoesNotContain("Station page", now.Markup);
        Assert.Empty(now.FindAll(".page-head"));
    }

    // Now playing's status

    [Fact]
    public void SameStatusAsThePlayerBar()
    {
        var station = Station("Jazz Lounge", Stream);
        Play(station);
        SendTitle(station, "Artist A - Song 1");

        var now = Render<NowPlaying>();
        var bar = Render<PlayerBar>();

        Assert.Equal("Artist A - Song 1", now.Find(".now-title").TextContent.Trim());
        Assert.Equal(bar.Find(".now-mini-title").TextContent, now.Find(".now-title").TextContent.Trim());
    }

    [Fact]
    public void Stopped()
    {
        Play(Station("Jazz Lounge", Stream));
        Player.Stop(StopKind.User);

        var now = Render<NowPlaying>();

        Assert.Contains("Stopped", now.Find(".now-title").TextContent);
        Assert.Contains("Press play to tune in to the live broadcast.", now.Markup);
    }

    [Fact]
    public void UnsupportedFormat()
    {
        Serve(Stream);
        Player.Play(Station("Jazz Lounge", Stream));
        Rejects();

        var now = Render<NowPlaying>();

        Assert.Contains("This station's format isn't supported", now.Find(".now-title").TextContent);
    }

    // Screens follow the player

    [Fact]
    public void TitleChangesWhileNowPlayingIsShown()
    {
        var station = Station("Jazz Lounge", Stream);
        Play(station);
        var now = Render<NowPlaying>();
        var bar = Render<PlayerBar>();

        SendTitle(station, "Artist B - Song 2");

        now.WaitForAssertion(() => Assert.Equal("Artist B - Song 2", now.Find(".now-title").TextContent.Trim()));
        bar.WaitForAssertion(() => Assert.Equal("Artist B - Song 2", bar.Find(".now-mini-title").TextContent));
    }

    // Play and stop on Now playing

    [Fact]
    public void StopAndPlayAgain()
    {
        var station = Station("Jazz Lounge", Stream);
        Play(station);
        var now = Render<NowPlaying>();

        now.Find("button.play-btn--big").Click();
        Assert.Equal(PlayerState.Stopped, Player.State);
        now.Find("button.play-btn--big").Click();
        Plays(station);

        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Equal(2, Http.Bodies[Stream].Count);
    }

    private static string ListedStation =>
        $$"""{"version": 1, "stations": [{"name": "Jazz Lounge", "streams": ["{{Stream}}"]}]}""";
}
