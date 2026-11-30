using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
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
                {"name": "Jazz Lounge", "streams": ["{{Lounge}}"]},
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

    private IRenderedComponent<Groups> RenderGroups()
    {
        var groups = Render<Groups>();
        groups.WaitForElement(".group-card");
        return groups;
    }
}
