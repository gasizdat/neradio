using Bunit;
using Neradio.Core.Stations;

namespace Neradio.UI.Tests;

public sealed class LogoTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");

    [Fact]
    public void NoLogo()
    {
        var station = Station("Jazz Lounge", Stream);

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        Assert.Equal("JL", logo.Find(".logo").TextContent.Trim());
        Assert.Empty(logo.FindAll("img"));
    }

    [Fact]
    public void InitialsSkipFmAndRadio()
    {
        Assert.Equal("CR", StationLook.Initials("Radio Classic Rock FM"));
        Assert.Equal("R", StationLook.Initials("Radio"));
    }

    [Fact]
    public void InitialsSkipAWordThatStartsWithAnEmoji()
    {
        Assert.Equal("JL", StationLook.Initials("🎷 Jazz Lounge"));
    }

    // The image hides itself in the browser, so the tile under it shows.
    [Fact]
    public void LogoFailsToLoad()
    {
        var station = new Station { Name = "Jazz Lounge", PrimaryStream = Stream, Logo = new Uri("https://a.example/logo.png") };

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        var image = logo.Find(".logo img");
        Assert.Equal("this.hidden = true", image.GetAttribute("onerror"));
        Assert.Equal("JL", logo.Find(".logo").TextContent.Trim());
    }

    [Fact]
    public void LogoTooSmall()
    {
        var station = new Station { Name = "Jazz Lounge", PrimaryStream = Stream, Logo = new Uri("https://a.example/logo.png") };

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        var onLoad = logo.Find(".logo img").GetAttribute("onload");
        Assert.Contains("this.naturalWidth < 48 || this.naturalHeight < 48", onLoad);
    }

    // Fixed values, so a change to the hash, which would recolor every tile, fails here.
    [Fact]
    public void SameColorEverywhere()
    {
        var withId = WithId("5F0C2B7E-3D4A-4C1B-9E8F-0A1B2C3D4E5F");
        var withoutId = Station("Jazz Lounge", Stream);

        Assert.Equal(320, StationLook.Hue(withId));
        Assert.Equal(45, StationLook.Hue(withoutId));
        Assert.Equal(StationLook.Hue(withoutId), StationLook.Hue(Station("Jazz Lounge", Stream)));
    }

    [Fact]
    public void SameColorInEveryComponent()
    {
        var station = Station("Jazz Lounge", Stream);
        Play(station);

        var bar = Render<PlayerBar>();
        var now = Render<Pages.NowPlaying>();

        var expected = $"--h: {StationLook.Hue(station)}";
        Assert.Equal(expected, bar.Find(".logo").GetAttribute("style"));
        Assert.Equal(expected, now.Find(".logo").GetAttribute("style"));
    }

    [Fact]
    public void InitialsOfTheUsersName()
    {
        StationList = $$"""{"version": 1, "stations": [{"name": "Jazz Lounge", "streams": ["{{Stream}}"]}]}""";
        var station = Known("Jazz Lounge");
        Library.Edit(station, "Night Owl", null, null);

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        Assert.Equal("NO", logo.Find(".logo").TextContent.Trim());
    }

    [Fact]
    public void TheUsersPicture()
    {
        StationList = ListWithALogo;
        var station = Known("Jazz Lounge");
        byte[] picture = [1, 2, 3];
        Library.Edit(station, "", null, picture);
        Play(station);

        var bar = Render<PlayerBar>();
        var now = Render<Pages.NowPlaying>();
        var browse = Render<Pages.Browse>();

        var expected = "data:image/png;base64,AQID";
        browse.WaitForElement(".row");
        Assert.Equal(expected, bar.Find(".logo img").GetAttribute("src"));
        Assert.Equal(expected, now.Find(".logo img").GetAttribute("src"));
        Assert.Equal(expected, browse.Find(".row .logo img").GetAttribute("src"));
    }

    [Fact]
    public void InitialsTileInPlaceOfTheListsLogo()
    {
        StationList = ListWithALogo;
        var station = Known("Jazz Lounge");
        Library.Edit(station, "", Core.Stations.Station.InitialsTile, null);

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        Assert.Empty(logo.FindAll("img"));
        Assert.Equal("JL", logo.Find(".logo").TextContent.Trim());
    }

    [Fact]
    public void ListsLogoAgainAfterAReset()
    {
        StationList = ListWithALogo;
        var station = Known("Jazz Lounge");
        Library.Edit(station, "", Core.Stations.Station.InitialsTile, null);
        Library.ResetLogo(station);

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        Assert.Equal("https://a.example/logo.png", logo.Find("img").GetAttribute("src"));
    }

    private static string ListWithALogo =>
        $$"""{"version": 1, "stations": [{"name": "Jazz Lounge", "streams": ["{{Stream}}"], "logo": "https://a.example/logo.png"}]}""";

    // Only the station list reader gives a station its ID.
    private static Station WithId(string id)
    {
        var json = $$"""{"version": 1, "stations": [{"id": "{{id}}", "name": "Jazz Lounge", "streams": ["{{Stream}}"]}]}""";
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        using var list = new MemoryStream(bytes);
        StationListReader.TryRead(list, out var stations);
        return stations[0];
    }
}
