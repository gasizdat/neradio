using Bunit;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class NowPlayingTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");

    // Now playing is the selected station's page

    // "What the station page shows" (station-page) holds the rules of these two tests.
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
    public void OwnStationHasNoDelete()
    {
        Load();
        var (kitchen, _) = Library.AddStation(Stream, "Kitchen Radio");
        Play(kitchen);

        var now = Render<NowPlaying>();

        Assert.Equal("Kitchen Radio", now.Find(".now-name").TextContent);
        Assert.DoesNotContain("Delete station", now.Markup);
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

    // "Groups on the station page" (station-page) holds this rule.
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

    // "The star" (group-screens) holds this rule.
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

    // "Name and logo sheet" (station-page) holds this rule.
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

    [Fact]
    public void Buffering()
    {
        var station = Station("Jazz Lounge", Stream);
        Play(station);
        SendTitle(station, "Artist A - Song 1");
        Stalls();
        Resumes();
        var now = Render<NowPlaying>();

        Buffers(5);
        Stalls();

        now.WaitForAssertion(() => Assert.Equal("Buffering… 5 / 8 s", Status(now)));
        Assert.Equal("buffering", now.Find(".now-title .lamp").GetAttribute("data-status"));
    }

    [Fact]
    public void BufferingCountsUp()
    {
        Play(Station("Jazz Lounge", Stream));
        Buffers(2);
        Stalls();
        var now = Render<NowPlaying>();

        Buffers(3);
        Advance(1);

        now.WaitForAssertion(() => Assert.Equal("Buffering… 3 / 4 s", Status(now)));
    }

    [Fact]
    public void TitleAfterBuffering()
    {
        var station = Station("Jazz Lounge", Stream);
        Play(station);
        SendTitle(station, "Artist A - Song 1");
        Stalls();
        var now = Render<NowPlaying>();

        Resumes();

        now.WaitForAssertion(() => Assert.Equal("Artist A - Song 1", Status(now)));
    }

    [Fact]
    public void ConnectionLostWhileBuffering()
    {
        var station = Station("Jazz Lounge", Stream);
        Play(station);
        Stalls();
        var now = Render<NowPlaying>();

        Drops(station);

        now.WaitForAssertion(() => Assert.Equal("Reconnecting…", Status(now)));
    }

    [Fact]
    public void NetworkChangeWhileBuffering()
    {
        Play(Station("Jazz Lounge", Stream));
        Stalls();
        var now = Render<NowPlaying>();

        Player.NetworkChanged();

        now.WaitForAssertion(() => Assert.Equal("Reconnecting…", Status(now)));
    }

    // Buffered audio

    [Fact]
    public void BufferWhilePlaying()
    {
        Play(Station("Jazz Lounge", Stream));
        Buffers(23.6);

        var now = Render<NowPlaying>();

        Assert.Equal("Buffer: 23 s", Buffer(now));
    }

    [Fact]
    public void BufferDrains()
    {
        Play(Station("Jazz Lounge", Stream));
        Buffers(23);
        var now = Render<NowPlaying>();

        Buffers(20);
        Advance(1);

        now.WaitForAssertion(() => Assert.Equal("Buffer: 20 s", Buffer(now)));
    }

    [Fact]
    public void BufferWhileReconnecting()
    {
        var station = Station("Jazz Lounge", Stream);
        Play(station);
        Buffers(12);
        var now = Render<NowPlaying>();

        Drops(station);
        Buffers(11);
        Advance(1);

        now.WaitForAssertion(() => Assert.Equal("Buffer: 11 s", Buffer(now)));
        Assert.Equal(PlayerState.Reconnecting, Player.State);
    }

    [Fact]
    public void NoBufferWhileReconnectingBeforeAnyAudioPlayed()
    {
        Player.Play(Station("Jazz Lounge", Stream));
        Advance(1);

        var now = Render<NowPlaying>();

        Assert.Equal(PlayerState.Reconnecting, Player.State);
        Assert.Empty(now.FindAll(".buffer"));
    }

    [Fact]
    public void NoBufferWhileStopped()
    {
        Play(Station("Jazz Lounge", Stream));
        Player.Stop(StopKind.User);

        var now = Render<NowPlaying>();

        Assert.Empty(now.FindAll(".buffer"));
    }

    [Fact]
    public void NoBufferWhileConnecting()
    {
        Serve(Stream);
        Player.Play(Station("Jazz Lounge", Stream));

        var now = Render<NowPlaying>();

        Assert.Empty(now.FindAll(".buffer"));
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

    private static string Status(IRenderedComponent<NowPlaying> now) => now.Find(".now-title").TextContent.Trim();

    private static string Buffer(IRenderedComponent<NowPlaying> now) => now.Find(".buffer").TextContent;

    private static string ListedStation =>
        $$"""{"version": 1, "stations": [{"name": "Jazz Lounge", "streams": ["{{Stream}}"]}]}""";
}
