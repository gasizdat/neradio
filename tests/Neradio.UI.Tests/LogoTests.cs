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

    // A list's logo on http, which the app serves to the page

    [Fact]
    public void HttpsLogoAsItIs()
    {
        var logo = new Uri("https://a.example/logo.png");

        Assert.Equal("https://a.example/logo.png", PictureUrls.ListLogo(logo));
    }

    [Fact]
    public void AppFindsTheHttpLogoItsAddressNames()
    {
        var logo = new Uri("http://b.example/logos/a b.png?size=2");

        var address = PictureUrls.ListLogo(logo)!;

        Assert.StartsWith("https://0.0.0.1/list-logo?", address);
        var request = new Uri(address);
        Assert.Equal(logo, PictureUrls.ListLogoAskedFor(request));
    }

    // Windows passes every request the page makes, to any server, through the app.
    [Theory]
    [InlineData("https://0.0.0.1/_framework/blazor.webview.js")]
    [InlineData("https://b.example/list-logo?http%3A%2F%2Fb.example%2Flogo.png")]
    public void NoLogoInAnyOtherRequest(string request)
    {
        var uri = new Uri(request);

        Assert.Null(PictureUrls.ListLogoAskedFor(uri));
    }

    // A list can name the app's address itself, as an https logo, with anything after it.
    [Theory]
    [InlineData("https://0.0.0.1/list-logo")]
    [InlineData("https://0.0.0.1/list-logo?")]
    [InlineData("https://0.0.0.1/list-logo?logo.png")]
    [InlineData("https://0.0.0.1/list-logo?%E0%A4%A")]
    [InlineData("https://0.0.0.1/list-logo?file%3A%2F%2F%2Fdata%2Flibrary.json")]
    [InlineData("https://0.0.0.1/list-logo?ftp%3A%2F%2Fb.example%2Flogo.png")]
    [InlineData("https://0.0.0.1/list-logo?https%3A%2F%2Fb.example%2Flogo.png")]
    public void NoLogoInAnAddressTheAppDidntMake(string request)
    {
        var uri = new Uri(request);

        Assert.Null(PictureUrls.ListLogoAskedFor(uri));
    }

    [Theory]
    [InlineData("http://b.example/logo.SVG", "image/svg+xml")]
    [InlineData("http://b.example/logos/a%20b.png?size=2", "image/png")]
    [InlineData("http://b.example/logo.php?id=2", null)]
    [InlineData("http://b.example/", null)]
    public void HttpLogosTypeFromItsName(string logo, string? type)
    {
        var uri = new Uri(logo);

        Assert.Equal(type, PictureUrls.ListLogoType(uri));
    }

    // The user's pictures, as the screens show them

    [Fact]
    public void ReplacedPictureReadAgainAfterAChange()
    {
        StoredPicture("a.png", [1, 2, 3]);
        var station = Known("Jazz Lounge");
        Render<Logo>(parameters => parameters.Add(p => p.Station, station));
        Folder.Files["logos/a.png"] = [4, 5, 6];

        Library.CreateGroup("Night drive");

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));
        Assert.Equal("data:image/png;base64,BAUG", logo.Find("img").GetAttribute("src"));
    }

    // Pictures named by hand in library.json; the app itself writes only PNG.
    [Theory]
    [InlineData("PHOTO.JPG", "image/jpeg")]
    [InlineData("logo.svg", "image/svg+xml")]
    [InlineData("cover.BMP", "image/bmp")]
    public void PictureTypeFromItsName(string name, string type)
    {
        StoredPicture(name, [1, 2, 3]);
        var station = Known("Jazz Lounge");

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        Assert.Equal($"data:{type};base64,AQID", logo.Find("img").GetAttribute("src"));
    }

    [Fact]
    public void PictureWithoutAnExtension()
    {
        StoredPicture("picture", [1, 2, 3]);
        var station = Known("Jazz Lounge");

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        Assert.Empty(logo.FindAll("img"));
        Assert.Equal("JL", logo.Find(".logo").TextContent.Trim());
    }

    [Fact]
    public void PictureThatCantBeRead()
    {
        StoredPicture("a.png", [1, 2, 3]);
        var station = Known("Jazz Lounge");
        Folder.FailOpensWith = new IOException("The file is in use.");

        var logo = Render<Logo>(parameters => parameters.Add(p => p.Station, station));

        Assert.Empty(logo.FindAll("img"));
        Assert.Equal("JL", logo.Find(".logo").TextContent.Trim());
    }

    [Fact]
    public void GroupWithoutAPicture()
    {
        Load();
        var night = Library.CreateGroup("Night drive")!;

        var logo = Render<GroupLogo>(parameters => parameters.Add(p => p.Group, night));
        var favorites = Render<GroupLogo>(parameters => parameters.Add(p => p.Group, Library.Groups.First()));

        Assert.Equal("ND", logo.Find(".logo").TextContent.Trim());
        Assert.Empty(logo.FindAll("img"));
        Assert.Equal($"--h: {StationLook.Hue(night)}", logo.Find(".logo").GetAttribute("style"));
        Assert.Equal("F", favorites.Find(".logo").TextContent.Trim());
        Assert.Equal("--h: 81", favorites.Find(".logo").GetAttribute("style"));
    }

    [Fact]
    public void GroupsPicture()
    {
        Load();
        var night = Library.CreateGroup("Night drive")!;
        Library.Edit(night, "Night drive", null, [1, 2, 3]);

        var logo = Render<GroupLogo>(parameters => parameters.Add(p => p.Group, night));

        Assert.Equal("data:image/png;base64,AQID", logo.Find("img").GetAttribute("src"));
    }

    private static string ListWithALogo =>
        $$"""{"version": 1, "stations": [{"name": "Jazz Lounge", "streams": ["{{Stream}}"], "logo": "https://a.example/logo.png"}]}""";

    // Jazz Lounge with the user's picture of that name, as after editing library.json by hand.
    private void StoredPicture(string name, byte[] picture)
    {
        StationList = ListWithALogo;
        Folder.Put("library.json", $$"""
            {"version": 1, "stations": [{"name": "Jazz Lounge", "streams": ["{{Stream}}"], "userLogo": "{{name}}"}],
             "favorites": {"stations": []}, "groups": []}
            """);
        Folder.Files[$"logos/{name}"] = picture;
    }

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
