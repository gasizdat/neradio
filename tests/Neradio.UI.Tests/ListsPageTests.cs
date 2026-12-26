using System.Text;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Neradio.Core.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class ListsPageTests : ScreenContext
{
    private const string Kitchen = """
        {"version": 1, "stations": [
          {"name": "Kitchen One", "streams": ["https://k1.example/live"]},
          {"name": "Kitchen Two", "streams": ["https://k2.example/live"]},
          {"name": "Kitchen Three", "streams": ["https://k3.example/live"]}]}
        """;

    private static readonly Uri ClubUrl = new("https://example.org/lists/club.json");

    public ListsPageTests()
    {
        StationList = """
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "streams": ["https://a.example/lounge"]},
                {"name": "Radio Bremen", "streams": ["https://b.example/news"]}
            ]}
            """;
    }

    private ListSources Sources => Services.GetRequiredService<ListSources>();

    // Settings screen

    [Fact]
    public void OpenStationLists()
    {
        AddList("kitchen.json", Kitchen);
        AddList("club.json", Club(1));
        var app = RenderApp("settings");

        var row = app.WaitForElement(".row-main[href='settings/lists']");
        app.WaitForAssertion(() => Assert.Equal("The catalog, and 2 lists you added", app.Find(".row-main[href='settings/lists'] .row-meta").TextContent));
        NavigateTo(row.GetAttribute("href")!);

        app.WaitForAssertion(() => Assert.Equal("Station lists", app.Find(".page-head h1").TextContent));
    }

    // Station lists screen

    [Fact]
    public async Task CatalogAndOneList()
    {
        Load();
        Http.Bytes(ClubUrl, Encoding.UTF8.GetBytes(Club(12)), "application/json");
        var preparation = await Sources.PrepareUrlAsync(ClubUrl.AbsoluteUri);
        Library.AddList(preparation.List!);

        var page = Render<ListsPage>();

        var rows = page.FindAll(".list .row");
        Assert.Equal(2, rows.Count);
        Assert.Equal("Station catalog", rows[0].QuerySelector(".row-title > span")!.TextContent);
        Assert.Equal("Built in", rows[0].QuerySelector(".tag")!.TextContent);
        Assert.Equal("2 stations", rows[0].QuerySelector(".row-meta")!.TextContent);
        Assert.Equal("club.json", rows[1].QuerySelector(".row-title > span")!.TextContent);
        Assert.Equal("From example.org · 12 stations", rows[1].QuerySelector(".row-meta")!.TextContent);
    }

    [Fact]
    public void NoListsOfTheUsers()
    {
        var page = Render<ListsPage>();

        var row = Assert.Single(page.FindAll(".list .row"));
        Assert.Equal("Station catalog", row.QuerySelector(".row-title > span")!.TextContent);
        Assert.Null(row.QuerySelector("button"));
        Assert.Equal(["Add a list from a file or a web address", "Add a station"], page.FindAll(".inline .btn").Select(button => button.TextContent));
    }

    [Fact]
    public void StarterListsCountShowsUntilTheCatalogComes()
    {
        var page = Render<ListsPage>();
        Assert.Equal("2 stations", page.Find(".list .row .row-meta").TextContent);

        Library.TakeInCatalog(OneStationCatalog);

        page.WaitForAssertion(() => Assert.Equal("3 stations", page.Find(".list .row .row-meta").TextContent));
    }

    [Fact]
    public void TopBarOfStationLists()
    {
        var app = RenderApp("settings/lists");

        app.WaitForAssertion(() => Assert.Equal("Station lists", app.Find(".topbar h1").TextContent));
        Assert.Equal("page", app.Find(".tabs .tab[href='settings']").GetAttribute("aria-current"));
        Assert.Equal("page", app.Find(".side .nav-item[href='settings']").GetAttribute("aria-current"));
        app.Find(".topbar button[aria-label='Back']").Click();
        JSInterop.VerifyInvoke("history.back");
    }

    [Fact]
    public void NothingToChangeUntilTheLibraryHasLoaded()
    {
        var load = HoldTheLoad();
        var page = Render<ListsPage>();

        Assert.Empty(page.FindAll(".inline .btn"));
        Assert.Empty(page.FindAll(".list .row-meta"));

        load.SetResult();
        page.WaitForElement(".inline .btn");
    }

    // Adding a list from a file

    [Fact]
    public async Task PlainList()
    {
        ListPicker.Next = ("kitchen.json", Encoding.UTF8.GetBytes(Kitchen));
        var page = OpenSheet();

        page.Find(".sheet .inline .btn").Click();

        page.WaitForAssertion(() => Assert.Equal("Added kitchen.json: 3 new stations.", page.Find(".sheet .added").TextContent));
        var shown = await Library.GetShownAsync();
        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Kitchen One", "Kitchen Two", "Kitchen Three"], shown.Select(station => station.Name));
        Assert.Equal("kitchen.json", page.FindAll(".list .row")[1].QuerySelector(".row-title > span")!.TextContent);
    }

    [Fact]
    public void KnownStationsAreCounted()
    {
        var known = Kitchen.Replace("https://k1.example/live", "https://a.example/lounge", StringComparison.Ordinal);
        ListPicker.Next = ("kitchen.json", Encoding.UTF8.GetBytes(known));
        var page = OpenSheet();

        page.Find(".sheet .inline .btn").Click();

        page.WaitForAssertion(() => Assert.Equal("Added kitchen.json: 2 new stations, 1 already known.", page.Find(".sheet .added").TextContent));
    }

    [Fact]
    public void HintNamesTheFormats()
    {
        var page = OpenSheet();

        var hint = page.Find(".sheet .hint").TextContent;
        Assert.All([".json", ".m3u", ".pls", "gzipped"], format => Assert.Contains(format, hint, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("photo.jpg", "not a list", "That isn't a station list.")]
    [InlineData("empty.json", """{"version": 1, "stations": []}""", "That list holds no stations.")]
    public void FileThatAddsNothing(string name, string content, string message)
    {
        ListPicker.Next = (name, Encoding.UTF8.GetBytes(content));
        var page = OpenSheet();

        page.Find(".sheet .inline .btn").Click();

        page.WaitForAssertion(() => Assert.Equal(message, Messages.Text));
        Assert.Empty(Library.Lists);
        Assert.Empty(page.FindAll(".sheet .added"));
    }

    [Fact]
    public void PickerCancelled()
    {
        var page = OpenSheet();

        page.Find(".sheet .inline .btn").Click();

        Assert.Equal(1, ListPicker.Opened);
        Assert.Null(Messages.Text);
        Assert.Empty(Library.Lists);
        Assert.Empty(Folder.Files);
    }

    [Fact]
    public void FileThatCantBeRead()
    {
        ListPicker.Next = ("cloud.json", Encoding.UTF8.GetBytes(Kitchen));
        ListPicker.FailsRead = true;
        var page = OpenSheet();

        page.Find(".sheet .inline .btn").Click();

        page.WaitForAssertion(() => Assert.Equal("The file couldn't be read.", Messages.Text));
        Assert.Empty(Library.Lists);
    }

    [Fact]
    public void FileThatCantBeOpened()
    {
        ListPicker.Next = ("cloud.json", Encoding.UTF8.GetBytes(Kitchen));
        ListPicker.FailsOpen = true;
        var page = OpenSheet();

        page.Find(".sheet .inline .btn").Click();

        page.WaitForAssertion(() => Assert.Equal("The file couldn't be read.", Messages.Text));
        Assert.Empty(Library.Lists);
    }

    [Fact]
    public void HugeFile()
    {
        ListPicker.Next = ("huge.json", new byte[ListContent.MaxSize + 1]);
        var page = OpenSheet();

        page.Find(".sheet .inline .btn").Click();

        page.WaitForAssertion(() => Assert.Equal("That list is too large. A list can be up to 32 MB.", Messages.Text));
        Assert.Empty(Library.Lists);
    }

    // Adding a list from a web address

    [Fact]
    public void ListFromAWebAddress()
    {
        Http.Bytes(ClubUrl, Encoding.UTF8.GetBytes(Club(2)), "application/json");
        var page = OpenSheet();

        AddAddress(page, ClubUrl.AbsoluteUri);

        page.WaitForAssertion(() => Assert.Equal("Added club.json: 2 new stations.", page.Find(".sheet .added").TextContent));
        Assert.Equal(ClubUrl, Assert.Single(Library.Lists).Url);
    }

    [Theory]
    [InlineData("example")]
    [InlineData("ftp://example.org/stations.json")]
    public void AddressThatIsntAWebAddress(string address)
    {
        var page = OpenSheet();

        AddAddress(page, address);

        page.WaitForAssertion(() => Assert.Equal("Type a web address that starts with http:// or https://.", Messages.Text));
        Assert.Empty(Library.Lists);
    }

    [Fact]
    public void Offline()
    {
        Http.Refuse(ClubUrl);
        var page = OpenSheet();

        AddAddress(page, ClubUrl.AbsoluteUri);

        page.WaitForAssertion(() => Assert.Equal("The list couldn't be downloaded.", Messages.Text));
        Assert.Empty(Library.Lists);
    }

    [Fact]
    public void SameAddressTwice()
    {
        Http.Bytes(ClubUrl, Encoding.UTF8.GetBytes(Club(2)), "application/json");
        var page = OpenSheet();
        AddAddress(page, ClubUrl.AbsoluteUri);
        page.WaitForElement(".sheet .added");
        page.Find(".sheet-actions .btn").Click();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".sheet")));
        page.Find(".inline .btn").Click();
        page.WaitForElement("#list-address");

        AddAddress(page, ClubUrl.AbsoluteUri);

        page.WaitForAssertion(() => Assert.Equal("That list is already there.", Messages.Text));
        Assert.Single(Library.Lists);
    }

    [Fact]
    public void SheetIsDisabledWhileADownloadRuns()
    {
        Http.Hang(ClubUrl);
        var page = OpenSheet();

        AddAddress(page, ClubUrl.AbsoluteUri);

        page.WaitForAssertion(() => Assert.Equal("Downloading the list…", page.Find(".sheet .busy").TextContent));
        Assert.All(page.FindAll(".sheet .inline .btn, .sheet input"), element => Assert.True(element.HasAttribute("disabled")));
        // The download runs off the UI's thread, and starts its timeout before it sends the request.
        // Nothing renders when the request goes out, so it's waited for without the page.
        Assert.True(SpinWait.SpinUntil(() => Http.Requests.Count > 0, TimeSpan.FromSeconds(5)));
        Advance(60);
        page.WaitForAssertion(() => Assert.Equal("The list couldn't be downloaded.", Messages.Text));
        Assert.All(page.FindAll(".sheet .inline .btn, .sheet input"), element => Assert.False(element.HasAttribute("disabled")));
    }

    [Fact]
    public void SheetClosedWhileADownloadRuns()
    {
        Http.Stream(ClubUrl, "application/json");
        var page = OpenSheet();
        AddAddress(page, ClubUrl.AbsoluteUri);
        // Nothing renders when the request goes out, so it's waited for without the page.
        Assert.True(SpinWait.SpinUntil(() => Http.Bodies[ClubUrl].Count > 0, TimeSpan.FromSeconds(5)));

        page.Find(".sheet-head .icon-btn").Click();
        var writes = Folder.Writes;
        var body = Http.LastBody(ClubUrl);
        body.Send(Encoding.UTF8.GetBytes(Club(3)));
        body.End();

        // The download's copy is written, then discarded, with nothing to render.
        Assert.True(SpinWait.SpinUntil(() => Folder.Writes > writes && !Folder.List("lists").Any(), TimeSpan.FromSeconds(5)));
        Assert.Empty(page.FindAll(".sheet"));
        Assert.Empty(Library.Lists);
        Assert.Null(Messages.Text);
    }

    // A group from an added list

    [Fact]
    public void AcceptTheOffer()
    {
        ListPicker.Next = ("kitchen.json", Encoding.UTF8.GetBytes(Kitchen));
        var page = OpenSheet();
        page.Find(".sheet .inline .btn").Click();
        var offer = page.WaitForElement(".sheet-actions .btn--primary");
        Assert.Equal("Make a group “kitchen”", offer.TextContent);

        offer.Click();

        page.WaitForAssertion(() => Assert.Equal("Made the group kitchen.", Messages.Text));
        var group = Library.Groups.Last();
        Assert.Equal("kitchen", group.Name);
        Assert.Equal(["Kitchen One", "Kitchen Two", "Kitchen Three"], group.Stations.Select(station => station.Name));
        Assert.Empty(page.FindAll(".sheet"));
    }

    [Fact]
    public void NoOfferForAListWithoutAName()
    {
        ListPicker.Next = (".json", Encoding.UTF8.GetBytes(Kitchen));
        var page = OpenSheet();

        page.Find(".sheet .inline .btn").Click();

        page.WaitForElement(".sheet .added");
        Assert.Empty(page.FindAll(".sheet-actions .btn--primary"));
        Assert.Equal("Done", page.Find(".sheet-actions .btn").TextContent);
    }

    [Fact]
    public void DeclineTheOffer()
    {
        ListPicker.Next = ("kitchen.json", Encoding.UTF8.GetBytes(Kitchen));
        var page = OpenSheet();
        page.Find(".sheet .inline .btn").Click();
        page.WaitForElement(".sheet .added");

        page.Find(".sheet-actions .btn").Click();

        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".sheet")));
        Assert.Single(Library.Groups);
        Assert.Single(Library.Lists);
    }

    [Fact]
    public void GroupThatCantBeSaved()
    {
        ListPicker.Next = ("kitchen.json", Encoding.UTF8.GetBytes(Kitchen));
        var page = OpenSheet();
        page.Find(".sheet .inline .btn").Click();
        var offer = page.WaitForElement(".sheet-actions .btn--primary");
        Folder.FailWritesTo = "library.json";

        offer.Click();

        page.WaitForAssertion(() => Assert.Equal("The group couldn't be saved.", Messages.Text));
        Assert.Single(Library.Groups);
        Assert.Single(Library.Lists);
    }

    // Removing a list

    [Fact]
    public async Task RemoveAList()
    {
        var entry = AddList("kitchen.json", Kitchen);
        var stations = Library.StationsOf(entry);
        Library.Add(Library.Groups.First(), stations[0]);
        var page = Render<ListsPage>();

        page.Find("button[aria-label='Remove kitchen.json']").Click();

        Assert.Equal("Removed kitchen.json. 1 of its stations stays, as you grouped, changed or added it.", Messages.Text);
        Assert.Single(page.FindAll(".list .row"));
        var shown = await Library.GetShownAsync();
        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Kitchen One"], shown.Select(station => station.Name));
    }

    [Fact]
    public void RemovalMessage()
    {
        Load();
        Library.AddStation(new Uri("https://k3.example/live"), "Mine");
        var fourth = Kitchen.Replace("]}", """, {"name": "Kitchen Four", "streams": ["https://k4.example/live"]}]}""", StringComparison.Ordinal);
        var entry = AddList("kitchen.json", fourth);
        var stations = Library.StationsOf(entry);
        Library.Add(Library.Groups.First(), stations[0]);
        Library.Edit(stations[1], "Glitch", null, null);
        var page = Render<ListsPage>();

        page.Find("button[aria-label='Remove kitchen.json']").Click();

        Assert.Equal("Removed kitchen.json. 3 of its stations stay, as you grouped, changed or added them.", Messages.Text);
    }

    // "Removal message" holds this rule, with the one before it.
    [Fact]
    public void RemoveAListNoneOfWhoseStationsStay()
    {
        AddList("kitchen.json", Kitchen);
        var page = Render<ListsPage>();

        page.Find("button[aria-label='Remove kitchen.json']").Click();

        Assert.Equal("Removed kitchen.json.", Messages.Text);
    }

    [Fact]
    public void RemovalThatCantBeSaved()
    {
        AddList("kitchen.json", Kitchen);
        var page = Render<ListsPage>();
        Folder.FailWritesTo = "lists.json";

        page.Find("button[aria-label='Remove kitchen.json']").Click();

        Assert.Equal("The change couldn't be saved.", Messages.Text);
        Assert.Equal(2, page.FindAll(".list .row").Count);
        Assert.Single(Library.Lists);
    }

    // Adding a station by its address

    [Fact]
    public void AddAStation()
    {
        Serve(new Uri("https://k1.example/live"));
        var app = OpenStationSheet();

        AddStation(app, " https://k1.example/live ", " Kitchen Radio ");

        app.WaitForAssertion(() => Assert.Equal("Kitchen Radio", app.Find(".now-name").TextContent));
        Assert.Empty(app.FindAll(".sheet"));
        Assert.Null(Messages.Text);
        Assert.Empty(Http.Requests);
        app.Find(".now-controls .play-btn").Click();
        Assert.Equal([new Uri("https://k1.example/live")], Http.Requested);
        Assert.Equal("Kitchen Radio", Player.Station!.Name);
    }

    [Theory]
    [InlineData("a.example")]
    [InlineData("ftp://a.example/live")]
    [InlineData("")]
    public async Task NotAWebAddress(string address)
    {
        var app = OpenStationSheet();

        AddStation(app, address, "Kitchen Radio");

        app.WaitForAssertion(() => Assert.Equal(Messages.WebAddressNeeded, Messages.Text));
        Assert.Equal(address, app.Find("#station-address").GetAttribute("value") ?? "");
        Assert.Equal("Kitchen Radio", app.Find("#new-station").GetAttribute("value"));
        Assert.Equal(2, (await Library.GetStationsAsync()).Length);
    }

    [Fact]
    public async Task NoName()
    {
        var app = OpenStationSheet();

        AddStation(app, "https://k1.example/live", "  ");

        app.WaitForAssertion(() => Assert.Equal("Type a name for the station first.", Messages.Text));
        Assert.Equal("https://k1.example/live", app.Find("#station-address").GetAttribute("value"));
        Assert.Equal(2, (await Library.GetStationsAsync()).Length);
    }

    [Fact]
    public async Task AddressOfAStationInTheCatalog()
    {
        var app = OpenStationSheet();

        AddStation(app, "http://a.example/lounge", "Mine");

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".now-name").TextContent));
        Assert.Equal("Jazz Lounge is already there.", Messages.Text);
        Assert.Equal(2, (await Library.GetStationsAsync()).Length);
    }

    [Fact]
    public async Task StationThatCantBeSaved()
    {
        var app = OpenStationSheet();
        Folder.FailWritesTo = "library.json";

        AddStation(app, "https://k1.example/live", "Kitchen Radio");

        app.WaitForAssertion(() => Assert.Equal("The change couldn't be saved.", Messages.Text));
        Assert.Equal("https://k1.example/live", app.Find("#station-address").GetAttribute("value"));
        Assert.Equal("Kitchen Radio", app.Find("#new-station").GetAttribute("value"));
        Assert.Equal(2, (await Library.GetStationsAsync()).Length);
    }

    // Without the router, the sheet stays, as it does in the app until the script has opened the page.
    [Fact]
    public void SecondPressOnAddOpensThePageOnce()
    {
        var opened = 0;
        Services.GetRequiredService<NavigationManager>().LocationChanged += (_, _) => opened++;
        var page = Render<ListsPage>();
        page.FindAll(".inline .btn")[1].Click();
        page.Find("#station-address").Input("https://k1.example/live");
        page.Find("#new-station").Input("Kitchen Radio");

        page.Find(".sheet .btn--primary").Click();
        page.Find(".sheet .btn--primary").Click();

        Assert.Equal(1, opened);
        Assert.Null(Messages.Text);
    }

    [Fact]
    public void StationSheetClosed()
    {
        var app = OpenStationSheet();

        app.FindAll(".sheet-actions .btn")[0].Click();

        app.WaitForAssertion(() => Assert.Empty(app.FindAll(".sheet")));
    }

    private IRenderedComponent<Main> OpenStationSheet()
    {
        var app = RenderApp("settings/lists");
        app.WaitForElement(".inline .btn");
        app.FindAll(".inline .btn")[1].Click();
        app.WaitForElement(".sheet[aria-label='Add a station']");
        return app;
    }

    private static void AddStation(IRenderedComponent<Main> app, string address, string name)
    {
        app.Find("#station-address").Input(address);
        app.Find("#new-station").Input(name);
        app.Find(".sheet .btn--primary").Click();
    }

    private IRenderedComponent<ListsPage> OpenSheet()
    {
        var page = Render<ListsPage>();
        page.Find(".inline .btn").Click();
        return page;
    }

    private static void AddAddress(IRenderedComponent<ListsPage> page, string address)
    {
        page.Find("#list-address").Input(address);
        page.Find(".sheet .field .btn").Click();
    }

    private ListEntry AddList(string name, string json)
    {
        Load();
        var bytes = Encoding.UTF8.GetBytes(json);
        var preparation = Sources.PrepareFileAsync(name, new MemoryStream(bytes)).GetAwaiter().GetResult();
        return Library.AddList(preparation.List!).Entry!;
    }

    private static string Club(int count)
    {
        var entries = Enumerable
            .Range(1, count)
            .Select(number => $$"""{"name": "Club {{number}}", "streams": ["https://club{{number}}.example/live"]}""");
        return $$"""{"version": 1, "stations": [{{string.Join(", ", entries)}}]}""";
    }
}
