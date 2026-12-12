using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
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

    private CatalogUpdater Updater => Services.GetRequiredService<CatalogUpdater>();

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

    // A station already known only from the user's data, as after a list was removed: its route stays
    // its index among all the stations, while it shows in the list's place.
    [Fact]
    public void StationsOfAListTheUserAdded()
    {
        Folder.Put("library.json", """
            {"version": 1, "stations": [{"name": "Kitchen One", "streams": ["https://k1.example/live"]}],
             "favorites": {"stations": [0]}, "groups": []}
            """);
        Load();

        AddList("""{"name": "Kitchen Two", "streams": ["https://k2.example/live"]}""", """{"name": "Kitchen One", "streams": ["https://k1.example/live"]}""");
        var browse = RenderBrowse();

        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station", "Kitchen Two", "Kitchen One"], Names(browse));
        var links = browse.FindAll(".row-link").Select(link => link.GetAttribute("href"));
        string[] routes = ["Jazz Lounge", "Radio Bremen", "Plain Station", "Kitchen Two", "Kitchen One"];
        Assert.Equal(routes.Select(name => Routes.OfStation(IndexOf(name))), links);
        Assert.Equal(Routes.OfStation(3), Routes.OfStation(IndexOf("Kitchen One")));
    }

    [Fact]
    public void StationOfARemovedList()
    {
        var entry = AddList("""{"name": "Kitchen One", "streams": ["https://k1.example/live"]}""");
        var browse = RenderBrowse();
        browse.WaitForAssertion(() => Assert.Contains("Kitchen One", Names(browse)));

        browse.InvokeAsync(() => Library.RemoveList(entry));

        browse.WaitForAssertion(() => Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station"], Names(browse)));
    }

    [Fact]
    public void ListAddedWhileBrowsing()
    {
        var browse = RenderBrowse();

        browse.InvokeAsync(() => AddList("""{"name": "Kitchen One", "streams": ["https://k1.example/live"]}"""));

        browse.WaitForAssertion(() => Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station", "Kitchen One"], Names(browse)));
    }

    // The script reports an 800-pixel viewport, as Blazor's does: 13 rows, and 10 drawn on each side.
    [Fact]
    public void LongList()
    {
        var entries = Enumerable.Range(0, 20_000).Select(n => $$"""{"name": "Station {{n}}", "streams": ["https://s{{n}}.example/live"]}""");
        StationList = $$"""{"version": 1, "stations": [{{string.Join(",", entries)}}]}""";
        JSInterop.SetupVoid("Blazor._internal.Virtualize.init");
        var browse = Render<Browse>();
        browse.WaitForElement(".row");

        ScrollList(browse, "OnSpacerBeforeVisible", 0, 800);

        browse.WaitForAssertion(() => Assert.InRange(browse.FindAll(".row").Count, 13, 40));
        Assert.Equal("Station 0", Names(browse)[0]);

        ScrollList(browse, "OnSpacerAfterVisible", 0, 800);

        browse.WaitForAssertion(() => Assert.Equal("Station 19999", Names(browse)[^1]));
        Assert.InRange(browse.FindAll(".row").Count, 13, 40);
    }

    [Fact]
    public async Task FirstCatalogsStationsListedOnceTakenIn()
    {
        var browse = RenderBrowse();

        await browse.InvokeAsync(() => Library.TakeInCatalog(OneStationCatalog));

        browse.WaitForAssertion(() => Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station", "Catalog FM"], Names(browse)));
        Assert.Equal(Routes.OfStation(3), browse.FindAll(".row-link")[3].GetAttribute("href"));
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

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".now-name").TextContent));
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
    public void RenamedWhileSearching()
    {
        var browse = RenderBrowse();
        Search(browse, "glitch");
        Assert.Empty(Names(browse));

        var bremen = Known("Radio Bremen");
        Library.Edit(bremen, "Glitch", null, null);

        browse.WaitForAssertion(() => Assert.Equal(["Glitch"], Names(browse)));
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
    public async Task ChosenGenreKeptUnderAFirstCatalogsSpelling()
    {
        var browse = RenderBrowse();
        Chip(browse, "jazz").Click();
        var one = new Uri("https://j1.example/live");
        var two = new Uri("https://j2.example/live");
        Station[] catalog =
        [
            new Station { Name = "Jazz One", PrimaryStream = one, Genres = ["Jazz"] },
            new Station { Name = "Jazz Two", PrimaryStream = two, Genres = ["Jazz"] },
        ];

        await browse.InvokeAsync(() => Library.TakeInCatalog(catalog));

        browse.WaitForAssertion(() => Assert.Equal("true", Chip(browse, "Jazz").GetAttribute("aria-pressed")));
        Assert.Equal(["Jazz Lounge", "Jazz One", "Jazz Two"], Names(browse));
    }

    [Fact]
    public async Task ChosenGenreThatAFirstCatalogPushesOutOfTheChips()
    {
        var browse = RenderBrowse();
        Chip(browse, "news").Click();
        var catalog = Enumerable
            .Range(0, 60)
            .Select(number =>
            {
                var stream = new Uri($"https://c{number}.example/live");
                return new Station { Name = $"Catalog {number}", PrimaryStream = stream, Genres = [$"genre {number % 30:00}"] };
            })
            .ToArray();

        await browse.InvokeAsync(() => Library.TakeInCatalog(catalog));

        browse.WaitForAssertion(() => Assert.Equal("true", Chip(browse, "All").GetAttribute("aria-pressed")));
        Assert.DoesNotContain(browse.FindAll(".chip"), chip => chip.TextContent == "news");
        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Plain Station", "Catalog 0"], Names(browse)[..4]);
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

    // Genres g01 to g30 have two stations each, g31 to g40 one.
    [Fact]
    public void OnlyTheMostCommonGenres()
    {
        var entries = Enumerable.Range(1, 40).SelectMany(n =>
        {
            var genre = $"g{n:00}";
            var copies = n <= 30 ? 2 : 1;
            return Enumerable.Range(0, copies).Select(copy => $$"""{"name": "{{genre}} station {{copy}}", "genres": ["{{genre}}"], "streams": ["https://{{genre}}-{{copy}}.example/live"]}""");
        });
        StationList = $$"""{"version": 1, "stations": [{{string.Join(",", entries)}}]}""";
        var browse = RenderBrowse();

        var chips = browse.FindAll(".chip").Select(chip => chip.TextContent).ToArray();
        Assert.Equal(["All", .. Enumerable.Range(1, 30).Select(n => $"g{n:00}")], chips);
        Search(browse, "g35");
        Assert.Equal(["g35 station 0"], Names(browse));
    }

    [Fact]
    public void ChipShowsTheMostCommonSpelling()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "One", "genres": ["pop"], "streams": ["{{Lounge}}"]},
                {"name": "Two", "genres": ["Pop"], "streams": ["{{News}}"]},
                {"name": "Three", "genres": ["Pop"], "streams": ["{{Plain}}"]}
            ]}
            """;
        var browse = RenderBrowse();

        Assert.Equal(["All", "Pop"], browse.FindAll(".chip").Select(chip => chip.TextContent));
        Chip(browse, "Pop").Click();
        Assert.Equal(["One", "Two", "Three"], Names(browse));
    }

    // What the search looks in

    [Fact]
    public void SearchByCountryName()
    {
        var browse = RenderBrowse();

        Search(browse, "germ");

        Assert.Equal(["Radio Bremen"], Names(browse));
    }

    [Fact]
    public void SearchInNamesOnly()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Rock Antenne", "streams": ["{{Lounge}}"]},
                {"name": "Classic Hits", "genres": ["rock"], "streams": ["{{News}}"]}
            ]}
            """;
        var browse = RenderBrowse();

        Scope(browse, "Name").Click();
        Search(browse, "rock");

        Assert.Equal(["Rock Antenne"], Names(browse));
    }

    [Fact]
    public void NameSearchFromAWordsStart()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Zen FM", "streams": ["{{Lounge}}"]},
                {"name": "Radio Zeta", "streams": ["{{News}}"]},
                {"name": "Jazz FM", "streams": ["{{Plain}}"]}
            ]}
            """;
        var browse = RenderBrowse();

        Scope(browse, "Name").Click();
        Search(browse, "z");
        Assert.Equal(["Zen FM", "Radio Zeta"], Names(browse));

        Scope(browse, "All").Click();
        Assert.Equal(["Zen FM", "Radio Zeta", "Jazz FM"], Names(browse));
    }

    [Theory]
    [InlineData("Radio-Zeta")]
    [InlineData("(Z)ero")]
    public void NameSearchAfterAHyphenOrABracket(string name)
    {
        StationList = $$"""{"version": 1, "stations": [{"name": "{{name}}", "streams": ["{{Lounge}}"]}]}""";
        var browse = RenderBrowse();

        Scope(browse, "Name").Click();
        Search(browse, "z");

        Assert.Equal([name], Names(browse));
    }

    [Fact]
    public void NameSearchByAWordOfTheListsName()
    {
        StationList = $$"""{"version": 1, "stations": [{"name": "SomaFM n5MD", "streams": ["{{Lounge}}"]}]}""";
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "Glitch", null, null);
        var browse = RenderBrowse();

        Scope(browse, "Name").Click();
        Search(browse, "n5md");

        Assert.Equal(["Glitch"], Names(browse));
    }

    [Fact]
    public void SearchInGenresOnly()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Rock Antenne", "streams": ["{{Lounge}}"]},
                {"name": "Classic Hits", "genres": ["rock"], "streams": ["{{News}}"]}
            ]}
            """;
        var browse = RenderBrowse();

        Scope(browse, "Genre").Click();
        Search(browse, "rock");

        Assert.Equal(["Classic Hits"], Names(browse));
    }

    [Fact]
    public void SearchInCountriesOnly()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Radio Bremen", "country": "DE", "streams": ["{{News}}"]},
                {"name": "Germany Hits", "country": "US", "streams": ["{{Lounge}}"]}
            ]}
            """;
        var browse = RenderBrowse();

        Scope(browse, "Country").Click();
        Search(browse, "germany");

        Assert.Equal(["Radio Bremen"], Names(browse));
    }

    [Fact]
    public void CountryDotNetDoesntKnowMatchesByItsCode()
    {
        StationList = $$"""{"version": 1, "stations": [{"name": "Somewhere FM", "country": "QQ", "streams": ["{{Lounge}}"]}]}""";
        var browse = RenderBrowse();

        Scope(browse, "Country").Click();
        Search(browse, "qq");

        Assert.Equal(["Somewhere FM"], Names(browse));
    }

    [Fact]
    public void BackToAll()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Rock Antenne", "streams": ["{{Lounge}}"]},
                {"name": "Classic Hits", "genres": ["rock"], "streams": ["{{News}}"]}
            ]}
            """;
        var browse = RenderBrowse();
        Scope(browse, "Name").Click();
        Search(browse, "rock");

        Scope(browse, "All").Click();

        Assert.Equal(["Rock Antenne", "Classic Hits"], Names(browse));
    }

    [Fact]
    public void AllIsChosenFirst()
    {
        var browse = RenderBrowse();

        Assert.Equal(["All", "Name", "Genre", "Country"], browse.FindAll(".segment").Select(segment => segment.TextContent));
        Assert.Equal("true", Scope(browse, "All").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void ScopeKeptOnComingBack()
    {
        var app = RenderApp();
        app.WaitForElement(".segment").Click();
        app.FindAll(".segment").Single(segment => segment.TextContent == "Country").Click();
        NavigateTo("groups");
        app.WaitForElement(".group-card");

        NavigateTo("");

        app.WaitForAssertion(() => Assert.Equal(
            ["false", "false", "false", "true"],
            app.FindAll(".segment").Select(segment => segment.GetAttribute("aria-pressed"))));
    }

    // The catalog notice

    [Fact]
    public void GettingTheCatalog()
    {
        var browse = RenderBrowse();

        Assert.Equal("Getting the full station catalog…", browse.Find(".catalog-notice").TextContent);
    }

    // Offline: FakeHttp refuses the catalog's address.
    [Fact]
    public async Task CatalogNotYetDownloaded()
    {
        var browse = RenderBrowse();
        Assert.Contains("Getting", browse.Find(".catalog-notice").TextContent);

        await Updater.UpdateAsync(CancellationToken.None);

        browse.WaitForAssertion(() => Assert.Equal(
            "Showing a few starter stations. neradio gets the full catalog at a later start.",
            browse.Find(".catalog-notice").TextContent));
    }

    [Fact]
    public void CatalogListed()
    {
        Folder.Files["catalog.json.gz"] = Core.Tests.Stations.Gzip.Pack(StationList);

        var browse = RenderBrowse();

        Assert.Empty(browse.FindAll(".catalog-notice"));
    }

    [Fact]
    public async Task NoticeGoesOnceTheCatalogIsTakenIn()
    {
        var browse = RenderBrowse();

        await browse.InvokeAsync(() => Library.TakeInCatalog(OneStationCatalog));

        browse.WaitForAssertion(() => Assert.Empty(browse.FindAll(".catalog-notice")));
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

    private ListEntry AddList(params string[] entries)
    {
        Load();
        var json = $$"""{"version": 1, "stations": [{{string.Join(", ", entries)}}]}""";
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        var sources = Services.GetRequiredService<ListSources>();
        var preparation = sources.PrepareFileAsync("kitchen.json", new MemoryStream(bytes)).GetAwaiter().GetResult();
        return Library.AddList(preparation.List!).Entry!;
    }

    private IRenderedComponent<Browse> RenderBrowse()
    {
        var browse = Render<Browse>();
        browse.WaitForElement(".row");
        return browse;
    }

    // What Blazor's script calls on Virtualize as a spacer scrolls into view: the spacer is the space
    // for the rows not drawn before the list's rows, or after them.
    private void ScrollList(IRenderedComponent<Browse> browse, string spacerVisible, float spacerSize, float containerSize)
    {
        var reference = JSInterop.Invocations["Blazor._internal.Virtualize.init"][^1].Arguments[0]!;
        var callbacks = reference.GetType().GetProperty("Value")!.GetValue(reference)!;
        var method = callbacks.GetType().GetMethod(spacerVisible)!;
        browse.InvokeAsync(() => method.Invoke(callbacks, [spacerSize, 0f, containerSize]));
    }

    private static void Search(IRenderedComponent<Browse> browse, string text) =>
        browse.Find("input[type='search']").Input(text);

    private static AngleSharp.Dom.IElement Scope(IRenderedComponent<Browse> browse, string name) =>
        browse.FindAll(".segment").Single(segment => segment.TextContent == name);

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
