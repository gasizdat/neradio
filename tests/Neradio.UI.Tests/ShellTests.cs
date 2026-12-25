using Bunit;
using Neradio.Core.Playback;

namespace Neradio.UI.Tests;

// The layout itself is CSS: these check the parts the media queries switch between.
public sealed class ShellTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");
    private static readonly Uri News = new("https://b.example/news");

    public ShellTests()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "genres": ["jazz"], "streams": ["{{Stream}}"]},
                {"name": "Radio Bremen", "genres": ["news"], "streams": ["{{News}}"]}
            ]}
            """;
    }

    // Desktop layout

    [Fact]
    public void SideBar()
    {
        var app = RenderApp();

        var links = Screens(app);
        Assert.Equal(["Browse", "Now playing", "Groups", "Settings"], links.Select(link => link.TextContent.Trim()));
        Assert.Equal(["", "now", "groups", "settings"], links.Select(link => link.GetAttribute("href")));
        Assert.Equal(["page", null, null, null], links.Select(link => link.GetAttribute("aria-current")));

        NavigateTo("settings");

        app.WaitForAssertion(() => Assert.Equal([null, null, null, "page"], Screens(app).Select(link => link.GetAttribute("aria-current"))));
    }

    // The CSS hides the bar on Now playing, which bUnit can't see: the app tests check what is shown.
    [Fact]
    public void PlayerBarOnEveryScreen()
    {
        var app = RenderApp();
        Assert.Single(app.FindAll(".player .player-inner"));

        NavigateTo("now");

        app.WaitForAssertion(() => Assert.Equal("Now playing", app.Find(".page-head h1").TextContent));
        Assert.Single(app.FindAll(".player .player-inner"));
    }

    // The CSS hides a bar that has the mark; the station page has the player's controls itself.
    [Fact]
    public void PlayerBarMarkedOnTheSelectedStationsOwnPage()
    {
        Play(Known("Jazz Lounge"));

        var app = RenderApp(Routes.OfStation(IndexOf("Jazz Lounge")));

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".main .now-name").TextContent));
        Assert.Single(app.FindAll(".player .player-inner[data-own]"));
    }

    [Fact]
    public void PlayerBarNotMarkedOnAnotherStationsPageOrBrowse()
    {
        Play(Known("Jazz Lounge"));

        var app = RenderApp(Routes.OfStation(IndexOf("Radio Bremen")));

        app.WaitForAssertion(() => Assert.Equal("Radio Bremen", app.Find(".main .now-name").TextContent));
        Assert.Empty(app.FindAll(".player .player-inner[data-own]"));
        Assert.Single(app.FindAll(".player .now-mini"));
        NavigateTo("");
        app.WaitForAssertion(() => Assert.NotEmpty(app.FindAll(".row")));
        Assert.Empty(app.FindAll(".player .player-inner[data-own]"));
    }

    [Fact]
    public void PlayerBarMarkFollowsTheStationThatPlays()
    {
        Play(Known("Jazz Lounge"));
        var app = RenderApp(Routes.OfStation(IndexOf("Jazz Lounge")));
        app.WaitForAssertion(() => Assert.Single(app.FindAll(".player .player-inner[data-own]")));
        var bremen = Known("Radio Bremen");

        Serve(bremen.PrimaryStream);
        Player.Play(bremen);

        app.WaitForAssertion(() => Assert.Empty(app.FindAll(".player .player-inner[data-own]")));
        Player.Stop(StopKind.User);
        NavigateTo(Routes.OfStation(IndexOf("Radio Bremen")));
        app.WaitForAssertion(() => Assert.Single(app.FindAll(".player .player-inner[data-own]")));
    }

    [Fact]
    public void StationsNameAsTheHeading()
    {
        Play(Known("Jazz Lounge"));

        var app = RenderApp("now");

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".page h1").TextContent));
        Assert.Equal("page", Screens(app)[1].GetAttribute("aria-current"));
    }

    [Fact]
    public async Task FirstCatalogsStationNameAsTheHeading()
    {
        var app = RenderApp();
        app.WaitForElement(".row");
        await app.InvokeAsync(() => Library.TakeInCatalog(OneStationCatalog));

        NavigateTo(Routes.OfStation(2));

        app.WaitForAssertion(() => Assert.Equal("Catalog FM", app.Find(".topbar h1").TextContent));
    }

    [Fact]
    public async Task JustAddedStationsNameAsTheHeading()
    {
        var app = RenderApp();
        app.WaitForElement(".row");
        await app.InvokeAsync(() => Library.AddStation(new Uri("https://k1.example/live"), "Kitchen Radio"));

        NavigateTo(Routes.OfStation(IndexOf("Kitchen Radio")));

        app.WaitForAssertion(() => Assert.Equal("Kitchen Radio", app.Find(".topbar h1").TextContent));
    }

    // Without the wait for the library, the side bar would show no group until another screen opened.
    [Fact]
    public void GroupsInTheSideBar()
    {
        Folder.Put("library.json", """
            {"version": 1, "stations": [], "favorites": {"stations": []},
             "groups": [{"id": "0b6f3a52-8c1d-4e7a-9f20-6d5e4c3b2a19", "name": "Night drive", "stations": []}]}
            """);
        var load = HoldTheLoad();
        var app = RenderApp();
        Assert.Empty(YourGroups(app));

        load.SetResult();

        app.WaitForAssertion(() => Assert.Equal(["Favorites", "Night drive"], YourGroups(app).Select(Name)));
        var night = Library.Groups.ElementAt(1);
        var link = YourGroups(app)[1];
        Assert.Equal("groups/0b6f3a52-8c1d-4e7a-9f20-6d5e4c3b2a19", link.GetAttribute("href"));
        NavigateTo(link.GetAttribute("href")!);
        app.WaitForAssertion(() => Assert.Equal("page", YourGroups(app)[1].GetAttribute("aria-current")));
        Assert.Equal("page", Screens(app)[2].GetAttribute("aria-current"));
        Assert.Equal("Night drive", app.Find(".station-head h1").TextContent);

        Library.Edit(night, "Late drive", null, null);

        app.WaitForAssertion(() => Assert.Equal(["Favorites", "Late drive"], YourGroups(app).Select(Name)));
    }

    // "Back link on the desktop" holds this rule.
    [Fact]
    public void BackFromAStationPageOnTheDesktop()
    {
        var night = Library.CreateGroup("Night drive", Known("Jazz Lounge"))!;
        var groupPage = Routes.OfGroup(night);
        var app = RenderApp(groupPage);
        var row = app.WaitForElement(".row-link");
        NavigateTo(row.GetAttribute("href")!);
        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".now-name").TextContent));

        app.Find(".page .back").Click();
        // history.back is the WebView's: here it only runs as an interop call.
        JSInterop.VerifyInvoke("history.back");
        NavigateTo(groupPage);

        app.WaitForAssertion(() => Assert.Equal("Night drive", app.Find(".station-head h1").TextContent));
    }

    // Phone layout

    [Fact]
    public void TabBar()
    {
        var app = RenderApp();

        var tabs = app.FindAll(".tabs a.tab");
        Assert.Equal(["Browse", "Groups", "Settings"], tabs.Select(tab => tab.TextContent.Trim()));
        Assert.Equal(["", "groups", "settings"], tabs.Select(tab => tab.GetAttribute("href")));
        Assert.Equal(["page", null, null], tabs.Select(tab => tab.GetAttribute("aria-current")));
    }

    [Fact]
    public void MiniPlayerOpensNowPlaying()
    {
        Serve(Stream);
        var app = RenderApp();
        app.WaitForElement(".row button.play-btn").Click();

        Assert.Equal("now", app.Find(".now-mini").GetAttribute("href"));
        NavigateTo("now");

        // The CSS hides the mini-player on Now playing in the phone layout.
        app.WaitForAssertion(() => Assert.Equal("now", app.Find(".app").GetAttribute("data-route")));
        Assert.Equal("Jazz Lounge", app.Find(".topbar h1").TextContent);
        Assert.Single(app.FindAll(".topbar button[aria-label='Back']"));
    }

    [Fact]
    public void BrowseHasNoBackButton()
    {
        var app = RenderApp();

        Assert.Empty(app.FindAll(".topbar button[aria-label='Back']"));
        Assert.Equal("browse", app.Find(".app").GetAttribute("data-route"));
    }

    [Fact]
    public void BackFromNowPlaying()
    {
        var app = RenderApp();
        app.WaitForElement("input[type='search']").Input("jazz");
        app.Find(".chip[aria-pressed='false']").Click();
        NavigateTo("now");

        app.WaitForElement(".topbar button[aria-label='Back']").Click();
        // history.back is the WebView's: here it only runs as an interop call.
        JSInterop.VerifyInvoke("history.back");
        NavigateTo("");

        app.WaitForAssertion(() => Assert.Equal("jazz", app.Find("input[type='search']").GetAttribute("value")));
        Assert.Equal("true", app.Find(".chip:not(:first-child)").GetAttribute("aria-pressed"));
    }

    // Android's Back goes back in the WebView's history too.
    [Fact]
    public void BackFromAStationPage()
    {
        var app = RenderApp();
        app.WaitForElement("input[type='search']").Input("jazz");
        app.Find(".chip[aria-pressed='false']").Click();
        NavigateTo(app.Find(".row-link").GetAttribute("href")!);

        app.WaitForElement(".topbar button[aria-label='Back']").Click();
        JSInterop.VerifyInvoke("history.back");
        NavigateTo("");

        app.WaitForAssertion(() => Assert.Equal("jazz", app.Find("input[type='search']").GetAttribute("value")));
        Assert.Equal("true", app.Find(".chip:not(:first-child)").GetAttribute("aria-pressed"));
    }

    // Top bar's title

    [Fact]
    public void StationPageOnThePhone()
    {
        var app = RenderApp();

        NavigateTo(app.WaitForElement(".row-link").GetAttribute("href")!);

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".topbar h1").TextContent));
        Assert.Single(app.FindAll(".topbar button[aria-label='Back']"));
        Assert.Equal("page", app.FindAll(".tabs a.tab")[0].GetAttribute("aria-current"));
    }

    [Fact]
    public void NowPlayingsTitle()
    {
        Play(Known("Jazz Lounge"));

        var app = RenderApp("now");

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".topbar h1").TextContent));
        Assert.Single(app.FindAll(".topbar button[aria-label='Back']"));
    }

    [Fact]
    public void NowPlayingBeforeAnyStation()
    {
        var app = RenderApp("now");

        Assert.Equal("Now playing", app.Find(".topbar h1").TextContent);
    }

    [Fact]
    public void RenamedWhileNowPlayingIsShown()
    {
        var jazz = Known("Jazz Lounge");
        Play(jazz);
        var app = RenderApp("now");

        Library.Edit(jazz, "Smooth", null, null);

        app.WaitForAssertion(() => Assert.Equal("Smooth", app.Find(".topbar h1").TextContent));
    }

    [Fact]
    public void RenamedWhileItsPageIsShown()
    {
        Load();
        var night = Library.CreateGroup("Night drive")!;
        var app = RenderApp(Routes.OfGroup(night));
        app.WaitForAssertion(() => Assert.Equal("Night drive", app.Find(".topbar h1").TextContent));

        Library.Edit(night, "Late drive", null, null);

        app.WaitForAssertion(() => Assert.Equal("Late drive", app.Find(".topbar h1").TextContent));
    }

    [Fact]
    public void RenamedStationWhileItsPageIsShown()
    {
        var jazz = Known("Jazz Lounge");
        var app = RenderApp(Routes.OfStation(IndexOf("Jazz Lounge")));
        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".topbar h1").TextContent));

        Library.Edit(jazz, "Smooth", null, null);

        app.WaitForAssertion(() => Assert.Equal("Smooth", app.Find(".topbar h1").TextContent));
    }

    // Short messages

    // Radio Bremen's stream refuses the connection, so its first round plays nothing.
    [Fact]
    public void StationThatCouldNotBeReached()
    {
        Play(Known("Jazz Lounge"));
        var news = Known("Radio Bremen");
        Library.Edit(news, "Bremen News", null, null);
        var app = RenderApp();

        Player.Play(news);

        app.WaitForAssertion(() => Assert.Equal("Bremen News couldn't be reached.", app.Find(".toast").TextContent));
        var bar = app.Find(".player");
        Assert.Contains("Jazz Lounge", bar.QuerySelector(".now-mini-name")!.TextContent);
        Assert.Equal("playing", bar.QuerySelector(".lamp")!.GetAttribute("data-status"));
    }

    // Browse, Now playing, Groups and Settings, before the user's groups.
    private static AngleSharp.Dom.IElement[] Screens(IRenderedComponent<Main> app) =>
        app.FindAll(".side a.nav-item").Take(4).ToArray();

    private static AngleSharp.Dom.IElement[] YourGroups(IRenderedComponent<Main> app) =>
        app.FindAll(".side a.nav-item").Skip(4).ToArray();

    // The group's name, after its logo.
    private static string Name(AngleSharp.Dom.IElement link) => link.LastChild!.TextContent.Trim();
}
