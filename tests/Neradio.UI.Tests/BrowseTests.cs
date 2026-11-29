using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Neradio.Core.Playback;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class BrowseTests : ScreenContext
{
    private static readonly Uri Lounge = new("https://a.example/lounge");
    private static readonly Uri News = new("https://b.example/news");
    private static readonly Uri Plain = new("https://c.example/plain");

    public BrowseTests()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "genres": ["jazz", "lounge"], "country": "US", "streams": ["{{Lounge}}"]},
                {"name": "Radio Bremen", "genres": ["news"], "country": "DE", "streams": ["{{News}}"]},
                {"name": "Plain Station", "streams": ["{{Plain}}"]}
            ]}
            """;
    }

    // Station list

    [Fact]
    public void RowsShowWhatTheListSays()
    {
        var browse = RenderBrowse();

        var row = browse.FindAll(".row")[0];
        Assert.Single(row.QuerySelectorAll(".logo"));
        Assert.Equal("Jazz Lounge", row.QuerySelector(".row-title")!.TextContent);
        Assert.Equal("jazz, lounge · US", row.QuerySelector(".row-meta")!.TextContent);
    }

    [Fact]
    public void StationWithoutGenresOrCountry()
    {
        var browse = RenderBrowse();

        var row = browse.FindAll(".row")[2];
        Assert.Equal("Plain Station", row.QuerySelector(".row-title")!.TextContent);
        Assert.Null(row.QuerySelector(".row-meta"));
    }

    [Fact]
    public void SameOrderAsTheList()
    {
        var browse = RenderBrowse();

        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station"], Names(browse));
    }

    [Fact]
    public void StationThatLeftItsList()
    {
        Folder.Put("library.json", """
            {"version": 1, "stations": [{"name": "Gone Station", "streams": ["https://gone.example/live"]}],
             "favorites": {"stations": [0]}, "groups": []}
            """);

        var browse = RenderBrowse();

        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station", "Gone Station"], Names(browse));
    }

    [Fact]
    public void StarAndPlayOnEachRow()
    {
        var browse = RenderBrowse();

        Assert.All(browse.FindAll(".row"), row =>
        {
            Assert.NotNull(row.QuerySelector(".row-actions .star"));
            Assert.NotNull(row.QuerySelector(".row-actions .play-btn"));
        });
    }

    // Opening a station's page

    [Fact]
    public void RowOpensTheStationPage()
    {
        var app = RenderApp();
        var link = app.WaitForElement(".row-link");
        Assert.Contains("Jazz Lounge", link.TextContent);

        NavigateTo(link.GetAttribute("href")!);

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".station-head h1").TextContent));
    }

    [Fact]
    public void LogoOpensThePage()
    {
        var browse = RenderBrowse();

        var link = browse.Find(".row-link");
        Assert.NotNull(link.QuerySelector(".logo"));
        Assert.Equal(Routes.OfStation(0), link.GetAttribute("href"));
    }

    // The buttons are outside the row's link.
    [Fact]
    public void ButtonsDontOpenThePage()
    {
        Serve(Lounge);
        var browse = RenderBrowse();

        Assert.Empty(browse.FindAll(".row-link button"));
        PlayButton(browse, 0).Click();

        Assert.Equal("Jazz Lounge", Player.Station!.Name);
        Assert.Equal("http://localhost/", Services.GetRequiredService<NavigationManager>().Uri);
    }

    // Its index is in the whole list, not in the rows shown.
    [Fact]
    public void FilteredRowOpensItsOwnStation()
    {
        var browse = RenderBrowse();

        Chip(browse, "news").Click();
        Search(browse, "bremen");

        var link = browse.Find(".row-link");
        Assert.Equal(Routes.OfStation(IndexOf("Radio Bremen")), link.GetAttribute("href"));
        Assert.Equal("stations/1", link.GetAttribute("href"));
    }

    // The user's names, and their marks

    [Fact]
    public void RenamedStationInBrowse()
    {
        var bremen = Known("Radio Bremen");
        Library.Edit(bremen, "Glitch", null, null);

        var browse = RenderBrowse();

        Assert.Equal(["Jazz Lounge", "Glitch", "Plain Station"], Names(browse));
        Assert.DoesNotContain("Radio Bremen", browse.Markup);
    }

    [Fact]
    public void RenamedStationsRow()
    {
        var bremen = Known("Radio Bremen");
        Library.Edit(bremen, "Glitch", null, null);

        var browse = RenderBrowse();

        var row = browse.FindAll(".row")[1];
        Assert.Equal("Glitch", row.QuerySelector(".row-title > span")!.TextContent);
        Assert.Equal("Edited", row.QuerySelector(".row-title .tag")!.TextContent);
    }

    [Fact]
    public void StationWithTheUsersLogoOnly()
    {
        var bremen = Known("Radio Bremen");
        Library.Edit(bremen, "", Core.Stations.Station.InitialsTile, null);

        var browse = RenderBrowse();

        Assert.Equal([false, true, false], Tagged(browse));
    }

    [Fact]
    public void StationTheUserDidntChange()
    {
        var browse = RenderBrowse();

        Assert.Equal([false, false, false], Tagged(browse));
    }

    [Fact]
    public void ResetRemovesTheMark()
    {
        var station = Known("Radio Bremen");
        Library.Edit(station, "Glitch", Core.Stations.Station.InitialsTile, null);
        var browse = RenderBrowse();

        Library.ResetName(station);
        Library.ResetLogo(station);

        browse.WaitForAssertion(() => Assert.Equal([false, false, false], Tagged(browse)));
        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station"], Names(browse));
    }

    [Fact]
    public void RenamedWhileBrowsing()
    {
        var browse = RenderBrowse();

        var bremen = Known("Radio Bremen");
        Library.Edit(bremen, "Glitch", null, null);

        browse.WaitForAssertion(() => Assert.Equal(["Jazz Lounge", "Glitch", "Plain Station"], Names(browse)));
    }

    [Fact]
    public void PlayButtonNamesTheUsersName()
    {
        var bremen = Known("Radio Bremen");
        Library.Edit(bremen, "Glitch", null, null);

        var browse = RenderBrowse();

        Assert.Equal("Play Glitch", PlayButton(browse, 1).GetAttribute("aria-label"));
    }

    // Playing from Browse

    [Fact]
    public void PlayAStation()
    {
        Serve(Lounge);
        var browse = RenderBrowse();

        PlayButton(browse, 0).Click();

        browse.WaitForAssertion(() => Assert.Equal(["true", "false", "false"], Marked(browse)));
        Assert.Equal(PlayerState.Connecting, Player.State);
        Assert.Equal("Stop Jazz Lounge", PlayButton(browse, 0).GetAttribute("aria-label"));
    }

    [Fact]
    public void PlayAnotherStation()
    {
        Serve(Lounge);
        Serve(News);
        var browse = RenderBrowse();
        PlayButton(browse, 0).Click();

        PlayButton(browse, 1).Click();

        browse.WaitForAssertion(() => Assert.Equal(["false", "true", "false"], Marked(browse)));
        Assert.Equal("Radio Bremen", Player.Station!.Name);
    }

    [Fact]
    public void StopFromTheRow()
    {
        Serve(Lounge);
        var browse = RenderBrowse();
        PlayButton(browse, 0).Click();

        PlayButton(browse, 0).Click();

        browse.WaitForAssertion(() => Assert.Equal(["false", "false", "false"], Marked(browse)));
        Assert.Equal(PlayerState.Stopped, Player.State);
    }

    // Search

    [Fact]
    public void SearchByName()
    {
        var browse = RenderBrowse();

        Search(browse, "lounge");

        Assert.Equal(["Jazz Lounge"], Names(browse));
    }

    [Fact]
    public void SearchByCountry()
    {
        var browse = RenderBrowse();

        Search(browse, " de ");

        Assert.Equal(["Radio Bremen"], Names(browse));
    }

    [Fact]
    public void NothingMatches()
    {
        var browse = RenderBrowse();

        Search(browse, "polka");

        Assert.Empty(browse.FindAll(".row"));
        Assert.Contains("No station matches “polka”.", browse.Markup);
    }

    [Fact]
    public void SearchCleared()
    {
        var browse = RenderBrowse();
        Search(browse, "lounge");

        Search(browse, "");

        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station"], Names(browse));
    }

    [Fact]
    public void SearchByTheUsersName()
    {
        var bremen = Known("Radio Bremen");
        Library.Edit(bremen, "Glitch", null, null);
        var browse = RenderBrowse();

        Search(browse, "glitch");

        Assert.Equal(["Glitch"], Names(browse));
    }

    [Fact]
    public void RenamedStationsListName()
    {
        var bremen = Known("Radio Bremen");
        Library.Edit(bremen, "Glitch", null, null);
        var browse = RenderBrowse();

        Search(browse, "bremen");

        Assert.Equal(["Glitch"], Names(browse));
    }

    // Genre filter

    [Fact]
    public void ChipsInAlphabeticalOrder()
    {
        var browse = RenderBrowse();

        var chips = browse.FindAll(".chip").Select(chip => chip.TextContent);
        Assert.Equal(["All", "jazz", "lounge", "news"], chips);
        Assert.Equal("true", Chip(browse, "All").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void FilterByGenre()
    {
        var browse = RenderBrowse();

        Chip(browse, "news").Click();

        Assert.Equal(["Radio Bremen"], Names(browse));
    }

    [Fact]
    public void GenreAndSearchTogether()
    {
        var browse = RenderBrowse();

        Chip(browse, "jazz").Click();
        Search(browse, "bremen");

        Assert.Empty(browse.FindAll(".row"));
    }

    [Fact]
    public void BackToAllGenres()
    {
        var browse = RenderBrowse();
        Chip(browse, "news").Click();

        Chip(browse, "All").Click();

        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station"], Names(browse));
    }

    [Fact]
    public void GenresIgnoreLetterCase()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "genres": ["Jazz"], "streams": ["{{Lounge}}"]},
                {"name": "Jazz Cafe", "genres": ["jazz"], "streams": ["{{News}}"]}
            ]}
            """;
        var browse = RenderBrowse();

        Assert.Equal(["All", "Jazz"], browse.FindAll(".chip").Select(chip => chip.TextContent));
        Chip(browse, "Jazz").Click();
        Assert.Equal(["Jazz Lounge", "Jazz Cafe"], Names(browse));
    }

    [Fact]
    public void NoStationsAtAll()
    {
        StationList = """{"version": 1, "stations": []}""";

        var browse = Render<Browse>();

        browse.WaitForAssertion(() => Assert.Contains("There are no stations to show.", browse.Markup));
        Assert.DoesNotContain("No station matches", browse.Markup);
    }

    // Scroll position: the script keeps it, Browse asks for it back.

    [Fact]
    public void ScrollPutBackOnceTheListShows()
    {
        var browse = RenderBrowse();

        browse.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.restoreBrowseScroll"));
    }

    [Fact]
    public void ScrollNotPutBackOnLaterRenders()
    {
        var browse = RenderBrowse();
        browse.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.restoreBrowseScroll"));

        Search(browse, "lounge");
        Chip(browse, "jazz").Click();

        JSInterop.VerifyInvoke("neradio.restoreBrowseScroll", calledTimes: 1);
    }

    private IRenderedComponent<Browse> RenderBrowse()
    {
        var browse = Render<Browse>();
        browse.WaitForElement(".row");
        return browse;
    }

    private static void Search(IRenderedComponent<Browse> browse, string text) =>
        browse.Find("input[type='search']").Input(text);

    private static AngleSharp.Dom.IElement Chip(IRenderedComponent<Browse> browse, string name) =>
        browse.FindAll(".chip").Single(chip => chip.TextContent == name);

    private static AngleSharp.Dom.IElement PlayButton(IRenderedComponent<Browse> browse, int row) =>
        browse.FindAll(".row button.play-btn")[row];

    private static string[] Names(IRenderedComponent<Browse> browse) =>
        browse.FindAll(".row-title > span:first-child").Select(title => title.TextContent).ToArray();

    private static bool[] Tagged(IRenderedComponent<Browse> browse) =>
        browse.FindAll(".row").Select(row => row.QuerySelector(".tag") is not null).ToArray();

    private static string?[] Marked(IRenderedComponent<Browse> browse) =>
        browse.FindAll(".row").Select(row => row.GetAttribute("data-playing")).ToArray();
}
