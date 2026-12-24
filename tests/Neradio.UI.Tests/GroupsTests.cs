using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class GroupsTests : ScreenContext
{
    private static readonly Uri Lounge = new("https://a.example/lounge");
    private static readonly Uri News = new("https://b.example/news");

    public GroupsTests()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "streams": ["{{Lounge}}"], "genres": ["jazz"], "country": "DE"},
                {"name": "Radio Bremen", "streams": ["{{News}}"]}
            ]}
            """;
    }

    // Groups screen

    [Fact]
    public void FirstRun()
    {
        var groups = RenderGroups();

        var card = Assert.Single(groups.FindAll(".group-card"));
        Assert.Equal("Favorites", card.QuerySelector(".row-title > span")!.TextContent);
        Assert.Equal("Built in", card.QuerySelector(".tag")!.TextContent);
        Assert.Equal("0 stations", card.QuerySelector(".row-meta")!.TextContent);
        Assert.NotNull(card.QuerySelector(".logo"));
    }

    [Fact]
    public void GroupsInOrder()
    {
        var jazz = Known("Jazz Lounge");
        var favorites = Library.Groups.First();
        Library.Add(favorites, jazz);
        Library.Add(favorites, Known("Radio Bremen"));
        Library.CreateGroup("Night drive", jazz);

        var groups = RenderGroups();

        var cards = groups.FindAll(".group-card");
        Assert.Equal(["Favorites", "Night drive"], cards.Select(card => card.QuerySelector(".row-title > span")!.TextContent));
        Assert.Equal(["2 stations", "1 station"], cards.Select(card => card.QuerySelector(".row-meta")!.TextContent));
        Assert.Null(cards[1].QuerySelector(".tag"));
    }

    [Fact]
    public void OpenAGroup()
    {
        Load();
        var night = Library.CreateGroup("Night drive")!;
        var app = RenderApp("groups");
        var href = app.WaitForElement(".group-card:nth-child(2)").GetAttribute("href")!;

        NavigateTo(href);

        app.WaitForAssertion(() => Assert.Equal("Night drive", app.Find(".station-head h1").TextContent));
        Assert.Equal(Routes.OfGroup(night), href);
    }

    [Fact]
    public void OpensAtTheTop()
    {
        var groups = RenderGroups();

        groups.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.scrollToTop"));
    }

    // As at start: a change before the stored groups are read would write over them.
    [Fact]
    public void ChangeAtStart()
    {
        Folder.Put("library.json", """
            {"version": 1, "stations": [], "favorites": {"stations": []},
             "groups": [{"id": "0b6f3a52-8c1d-4e7a-9f20-6d5e4c3b2a19", "name": "Night drive", "stations": []}]}
            """);
        var load = HoldTheLoad();

        var groups = Render<Groups>();

        Assert.Empty(groups.FindAll(".group-card"));
        Assert.Empty(groups.FindAll("button"));
        load.SetResult();
        groups.WaitForElement(".page-head button").Click();
        groups.WaitForElement("#new-group").Input("Sunday mornings");
        groups.FindAll(".sheet button").Single(button => button.TextContent == "Create").Click();
        Assert.Equal(["Favorites", "Night drive", "Sunday mornings"], Library.Groups.Select(group => group.Name));
        Assert.Contains("Night drive", Folder.Text("library.json"));
    }

    // New group from the Groups screen

    [Fact]
    public void CreateAGroup()
    {
        var groups = RenderGroups();
        groups.Find(".page-head button").Click();

        groups.Find("#new-group").Input("Night drive");
        groups.FindAll(".sheet button").Single(button => button.TextContent == "Create").Click();

        var night = Library.Groups.Last();
        Assert.Equal("Night drive", night.Name);
        Assert.Empty(night.Stations);
        var navigation = Services.GetRequiredService<NavigationManager>();
        Assert.Equal($"http://localhost/{Routes.OfGroup(night)}", navigation.Uri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void NoNameTyped(string name)
    {
        var groups = RenderGroups();
        groups.Find(".page-head button").Click();

        groups.Find("#new-group").Input(name);
        groups.FindAll(".sheet button").Single(button => button.TextContent == "Create").Click();

        Assert.Single(Library.Groups);
        Assert.Single(groups.FindAll(".sheet"));
        Assert.Equal(Messages.NameNeeded, Messages.Text);
    }

    [Fact]
    public void CancelANewGroup()
    {
        var groups = RenderGroups();
        groups.Find(".page-head button").Click();

        groups.Find("#new-group").Input("Night drive");
        groups.FindAll(".sheet button").Single(button => button.TextContent == "Cancel").Click();

        Assert.Single(Library.Groups);
        Assert.Empty(groups.FindAll(".sheet"));
    }

    // Recently played

    [Fact]
    public void RecentStationsInOrder()
    {
        Library.AddRecent(Known("Radio Bremen"));
        Library.AddRecent(Known("Jazz Lounge"));

        var groups = RenderGroups();

        Assert.Equal("Recently played", groups.Find(".section-head h2").TextContent);
        Assert.Equal(["Jazz Lounge", "Radio Bremen"], RecentNames(groups));
        var row = groups.Find(".row");
        Assert.Equal(Routes.OfStation(IndexOf("Jazz Lounge")), row.QuerySelector(".row-link")!.GetAttribute("href"));
        Assert.Equal(StationLook.Details(Known("Jazz Lounge")), row.QuerySelector(".row-meta")!.TextContent);
        Assert.NotNull(row.QuerySelector(".logo"));
        Assert.NotNull(row.QuerySelector(".star"));
    }

    [Fact]
    public void PlayARecentStation()
    {
        Library.AddRecent(Known("Radio Bremen"));
        Library.AddRecent(Known("Jazz Lounge"));
        var recent = new RecentStations(Player, Library, new InlineUiThread());
        recent.Start();
        var groups = RenderGroups();
        Serve(News);

        groups.Find("[aria-label='Play Radio Bremen']").Click();
        Assert.Equal(["Jazz Lounge", "Radio Bremen"], RecentNames(groups));
        Plays(Known("Radio Bremen"));

        groups.WaitForAssertion(() => Assert.Equal(["Radio Bremen", "Jazz Lounge"], RecentNames(groups)));
        Assert.Same(Known("Radio Bremen"), Player.Station);
    }

    [Fact]
    public void RenamedRecentStation()
    {
        var bremen = Known("Radio Bremen");
        Library.AddRecent(bremen);
        Library.Edit(bremen, "Glitch", null, null);

        var groups = RenderGroups();

        Assert.Equal(["Glitch"], RecentNames(groups));
    }

    [Fact]
    public void NothingPlayedYet()
    {
        var groups = RenderGroups();

        Assert.Empty(groups.FindAll(".section"));
        Assert.DoesNotContain("Recently played", groups.Markup);
    }

    [Fact]
    public void RecentlyPlayedIsNotOfferedAsAGroup()
    {
        var jazz = Known("Jazz Lounge");
        Library.AddRecent(jazz);

        var sheet = Render<AddToGroupSheet>(parameters => parameters.Add(add => add.Station, jazz));

        Assert.Equal(["Favorites"], sheet.FindAll(".check-name").Select(name => name.TextContent));
    }

    [Fact]
    public void ClearTheRecentStations()
    {
        Library.AddRecent(Known("Jazz Lounge"));
        var groups = RenderGroups();

        groups.Find(".section-head button").Click();

        Assert.Empty(groups.FindAll(".section"));
        Assert.Empty(Library.Recent);
        Assert.Null(Messages.Text);
    }

    [Fact]
    public void ClearThatCantBeSaved()
    {
        Library.AddRecent(Known("Jazz Lounge"));
        var groups = RenderGroups();
        Folder.FailWritesTo = "library.json";

        groups.Find(".section-head button").Click();

        Assert.Equal(["Jazz Lounge"], RecentNames(groups));
        Assert.Equal("The change couldn't be saved.", Messages.Text);
    }

    private static string[] RecentNames(IRenderedComponent<Groups> groups) =>
        groups
            .FindAll(".row .row-title > span:first-child")
            .Select(name => name.TextContent)
            .ToArray();

    private IRenderedComponent<Groups> RenderGroups()
    {
        var groups = Render<Groups>();
        groups.WaitForElement(".group-card");
        return groups;
    }
}
