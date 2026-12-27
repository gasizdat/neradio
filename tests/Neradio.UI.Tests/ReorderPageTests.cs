using Bunit;
using Neradio.Core.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class ReorderPageTests : ScreenContext
{
    public ReorderPageTests()
    {
        StationList = """
            {"version": 1, "stations": [
                {"name": "Coast", "genres": ["pop"], "country": "US", "streams": ["https://a.example/live"]},
                {"name": "Bremen", "genres": ["rock"], "country": "DE", "streams": ["https://b.example/live"]},
                {"name": "Alfa FM", "genres": ["jazz"], "country": "FR", "streams": ["https://c.example/live"]}
            ]}
            """;
    }

    // "Reorder" on a group's page

    [Fact]
    public void TwoStationsThenOne()
    {
        var two = NightDrive("Coast", "Bremen");
        var one = Library.CreateGroup("Sunday mornings", Known("Coast"))!;

        var app = RenderApp(Routes.OfGroup(two));

        var button = app.WaitForElement(".station-head a.btn");
        Assert.Equal("Reorder", button.TextContent);
        Assert.Equal(Routes.OfReorder(two), button.GetAttribute("href"));
        NavigateTo(Routes.OfGroup(one));
        app.WaitForAssertion(() => Assert.Equal("Sunday mornings", app.Find(".station-head h1").TextContent));
        Assert.Empty(app.FindAll(".station-head a.btn"));
    }

    // The Reorder screen

    [Fact]
    public void OpenIt()
    {
        var page = RenderPage(NightDrive("Coast", "Bremen"));

        Assert.Equal("Night drive", page.Find(".page-head h1").TextContent);
        Assert.Equal(["Coast", "Bremen"], Names(page));
        var rows = page.FindAll(".row");
        Assert.All(rows, row =>
        {
            Assert.NotNull(row.QuerySelector(".logo"));
            Assert.NotNull(row.QuerySelector(".drag-handle"));
            Assert.NotNull(row.QuerySelector(".pick-btn"));
            Assert.Null(row.QuerySelector("a"));
            Assert.Null(row.QuerySelector(".play-btn"));
            Assert.Single(row.QuerySelectorAll("button"));
        });
        Assert.Equal("pop · US", rows[0].QuerySelector(".row-meta")!.TextContent);
        Assert.Empty(page.FindAll(".order-moves"));
        page.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.watchOrder"));
    }

    [Fact]
    public void ReorderScreensTitle()
    {
        var night = NightDrive("Coast", "Bremen");
        var app = RenderApp(Routes.OfGroup(night));

        NavigateTo(app.WaitForElement(".station-head a.btn").GetAttribute("href")!);

        app.WaitForAssertion(() => Assert.Equal("Night drive - Reorder", app.Find(".topbar h1").TextContent));
        Assert.Single(app.FindAll(".topbar button[aria-label='Back']"));
        Assert.Equal("page", app.Find(".tabs .tab[href='groups']").GetAttribute("aria-current"));
        Assert.Empty(app.FindAll(".page .back"));
        Library.Edit(night, "Late drive", null, null);
        app.WaitForAssertion(() => Assert.Equal("Late drive - Reorder", app.Find(".topbar h1").TextContent));
    }

    [Fact]
    public void FavoritesHasAReorderScreenToo()
    {
        Load();
        var favorites = Library.Groups.First();
        Library.Add(favorites, Known("Coast"));
        Library.Add(favorites, Known("Bremen"));

        var app = RenderApp(Routes.OfReorder(favorites));

        app.WaitForAssertion(() => Assert.Equal("Favorites - Reorder", app.Find(".topbar h1").TextContent));
        Assert.Equal(2, app.FindAll(".reorder .row").Count);
    }

    [Fact]
    public void StarredMeanwhile()
    {
        Load();
        var favorites = Library.Groups.First();
        Library.Add(favorites, Known("Coast"));
        Library.Add(favorites, Known("Bremen"));
        var page = RenderPage(favorites);
        Press(page, "Name, A–Z");

        Library.Add(favorites, Known("Alfa FM"));

        page.WaitForAssertion(() => Assert.Equal(["Bremen", "Coast", "Alfa FM"], Names(page)));
    }

    [Fact]
    public void GroupDeleted()
    {
        var night = NightDrive("Coast", "Bremen");
        Library.Delete(night);

        var page = Render<ReorderPage>(parameters => parameters.Add(p => p.Key, Key(night)));

        page.WaitForAssertion(() => Assert.Contains("This group was deleted.", page.Markup));
        Assert.Empty(page.FindAll("button"));
        JSInterop.VerifyNotInvoke("neradio.watchOrder");
    }

    // The script would watch a bar that's gone.
    [Fact]
    public void LeftAsItOpens()
    {
        var night = NightDrive("Coast", "Bremen");
        var scroll = JSInterop.SetupVoid("neradio.scrollToTop");
        var page = RenderPage(night);

        Renderer.DisposeComponents();
        scroll.SetVoidResult();

        JSInterop.VerifyNotInvoke("neradio.watchOrder");
    }

    // Picking a station and moving it

    [Fact]
    public void DownByOne()
    {
        var page = RenderPage(NightDrive("Coast", "Bremen", "Alfa FM"));
        Pick(page, "Coast");

        Press(page, "Down");

        Assert.Equal(["Bremen", "Coast", "Alfa FM"], Names(page));
        Assert.Equal("true", PickButton(page, "Coast").GetAttribute("aria-pressed"));
        Assert.Equal("Coast", page.Find(".order-picked-name").TextContent);
        Assert.Equal("2 of 3", page.Find(".order-place").TextContent);
        Assert.Equal("2 of 3", page.Find("[role=status]").TextContent);
        Assert.Equal(1, JSInterop.VerifyInvoke("neradio.showPlace").Arguments[0]);
    }

    [Fact]
    public void TopUpAndBottom()
    {
        var page = RenderPage(NightDrive("Coast", "Bremen", "Alfa FM"));
        Pick(page, "Alfa FM");

        Press(page, "Up");
        Assert.Equal(["Coast", "Alfa FM", "Bremen"], Names(page));
        Press(page, "Top");
        Assert.Equal(["Alfa FM", "Coast", "Bremen"], Names(page));
        Press(page, "Bottom");

        Assert.Equal(["Coast", "Bremen", "Alfa FM"], Names(page));
        Assert.Equal("3 of 3", page.Find(".order-place").TextContent);
    }

    [Fact]
    public void ButtonsThatWouldntMoveItAreDisabled()
    {
        var page = RenderPage(NightDrive("Coast", "Bremen", "Alfa FM"));

        Pick(page, "Coast");
        Assert.Equal(["Top", "Up"], DisabledMoves(page));
        Pick(page, "Bremen");
        Assert.Empty(DisabledMoves(page));
        Pick(page, "Alfa FM");
        Assert.Equal(["Down", "Bottom"], DisabledMoves(page));
    }

    [Fact]
    public void PickAnotherOne()
    {
        var page = RenderPage(NightDrive("Coast", "Bremen"));
        Pick(page, "Coast");

        Pick(page, "Bremen");
        Assert.Equal("Bremen", page.Find(".order-picked-name").TextContent);
        Assert.Equal("false", PickButton(page, "Coast").GetAttribute("aria-pressed"));
        Pick(page, "Bremen");

        Assert.Empty(page.FindAll(".order-moves"));
        Assert.Empty(page.Find("[role=status]").TextContent);
    }

    [Fact]
    public void PickedStationLeavesTheGroup()
    {
        var night = NightDrive("Coast", "Bremen", "Alfa FM");
        var page = RenderPage(night);
        Pick(page, "Bremen");

        Library.Remove(night, Known("Bremen"));

        page.WaitForAssertion(() => Assert.Equal(["Coast", "Alfa FM"], Names(page)));
        Assert.Empty(page.FindAll(".order-moves"));
        Library.Add(night, Known("Bremen"));
        page.WaitForAssertion(() => Assert.Equal(3, Names(page).Length));
        Assert.Empty(page.FindAll(".order-moves"));
    }

    // A list that changes under a drag

    [Fact]
    public async Task SortedUnderADrag()
    {
        var page = RenderPage(NightDrive("Coast", "Bremen", "Alfa FM"));
        await page.InvokeAsync(() => page.Instance.Grabbed(0));
        Press(page, "Name, A–Z");

        await page.InvokeAsync(() => page.Instance.Dragged(0));

        Assert.Equal(["Coast", "Alfa FM", "Bremen"], Names(page));
    }

    [Fact]
    public async Task DraggedStationLeavesTheGroup()
    {
        var night = NightDrive("Coast", "Bremen", "Alfa FM");
        var page = RenderPage(night);
        await page.InvokeAsync(() => page.Instance.Grabbed(2));
        Library.Remove(night, Known("Alfa FM"));
        page.WaitForAssertion(() => Assert.Equal(2, Names(page).Length));

        await page.InvokeAsync(() => page.Instance.Dragged(0));

        Assert.Equal(["Coast", "Bremen"], Names(page));
    }

    // Sort, Done and Cancel

    [Theory]
    [InlineData("Name, A–Z", new[] { "Alfa FM", "Bremen", "Coast" })]
    [InlineData("Name, Z–A", new[] { "Coast", "Bremen", "Alfa FM" })]
    [InlineData("Country, A–Z", new[] { "Bremen", "Alfa FM", "Coast" })]
    [InlineData("Country, Z–A", new[] { "Coast", "Alfa FM", "Bremen" })]
    [InlineData("Genre, A–Z", new[] { "Alfa FM", "Coast", "Bremen" })]
    [InlineData("Genre, Z–A", new[] { "Bremen", "Coast", "Alfa FM" })]
    public void Sort(string choice, string[] expected)
    {
        var night = NightDrive("Coast", "Alfa FM", "Bremen");
        var page = RenderPage(night);

        Press(page, choice);

        Assert.Equal(expected, Names(page));
        Assert.Empty(page.FindAll(".sort-panel"));
        // As the page opened, and for the sort.
        JSInterop.VerifyInvoke("neradio.scrollToTop", calledTimes: 2);
        Assert.Equal(["Coast", "Alfa FM", "Bremen"], night.Stations.Select(station => station.Name));
    }

    [Fact]
    public void SortThenMove()
    {
        var page = RenderPage(NightDrive("Bremen", "Coast", "Alfa FM"));
        Press(page, "Name, A–Z");

        Drag(page, 2, 0);

        page.WaitForAssertion(() => Assert.Equal(["Coast", "Alfa FM", "Bremen"], Names(page)));
        Pick(page, "Coast");
        Press(page, "Down");
        Assert.Equal(["Alfa FM", "Coast", "Bremen"], Names(page));
    }

    [Fact]
    public void Done()
    {
        var night = NightDrive("Coast", "Bremen", "Alfa FM");
        var page = RenderPage(night);
        Press(page, "Name, A–Z");

        Press(page, "Done");
        Press(page, "Done");
        Press(page, "Cancel");

        Assert.Equal(["Alfa FM", "Bremen", "Coast"], night.Stations.Select(station => station.Name));
        JSInterop.VerifyInvoke("history.back", 1);
    }

    [Fact]
    public void CancelAfterASort()
    {
        var night = NightDrive("Coast", "Bremen", "Alfa FM");
        var page = RenderPage(night);
        Drag(page, 0, 2);
        Press(page, "Name, A–Z");

        Press(page, "Cancel");
        Press(page, "Cancel");

        Assert.Equal(["Coast", "Bremen", "Alfa FM"], night.Stations.Select(station => station.Name));
        JSInterop.VerifyInvoke("history.back", 1);
    }

    [Fact]
    public void OrderThatCantBeSaved()
    {
        var night = NightDrive("Coast", "Bremen", "Alfa FM");
        var page = RenderPage(night);
        Press(page, "Name, A–Z");
        Folder.FailWritesTo = "library.json";

        Press(page, "Done");

        Assert.Equal(["Alfa FM", "Bremen", "Coast"], Names(page));
        Assert.Equal(["Coast", "Bremen", "Alfa FM"], night.Stations.Select(station => station.Name));
        Assert.Equal("The change couldn't be saved.", Messages.Text);
        JSInterop.VerifyNotInvoke("history.back");
        Folder.FailWritesTo = null;
        Press(page, "Done");
        Assert.Equal(["Alfa FM", "Bremen", "Coast"], night.Stations.Select(station => station.Name));
        JSInterop.VerifyInvoke("history.back", 1);
    }

    private Group NightDrive(params string[] names)
    {
        Load();
        var stations = names.Select(Known);
        return Library.CreateGroup("Night drive", stations)!;
    }

    private IRenderedComponent<ReorderPage> RenderPage(Group group)
    {
        var page = Render<ReorderPage>(parameters => parameters.Add(p => p.Key, Key(group)));
        page.WaitForElement(".reorder .row");
        return page;
    }

    private static string Key(Group group) => Routes.OfGroup(group)["groups/".Length..];

    private static string[] Names(IRenderedComponent<ReorderPage> page) =>
        page.FindAll(".row-title > span").Select(title => title.TextContent).ToArray();

    private static AngleSharp.Dom.IElement PickButton(IRenderedComponent<ReorderPage> page, string name) =>
        page.Find($"button[aria-label='Move {name}']");

    private static void Pick(IRenderedComponent<ReorderPage> page, string name) => PickButton(page, name).Click();

    // As the script does: takes the station at a place, and lets it go above the row of the gap's.
    private static void Drag(IRenderedComponent<ReorderPage> page, int place, int gap) =>
        page.InvokeAsync(() =>
        {
            page.Instance.Grabbed(place);
            page.Instance.Dragged(gap);
        });

    // A button of the bar, opening "Sort" first for one of its choices.
    private static void Press(IRenderedComponent<ReorderPage> page, string text)
    {
        if (text.Contains(", "))
            page.Find(".order-sort").Click();
        page.FindAll(".order-bar button").Single(button => button.TextContent.Trim() == text).Click();
    }

    private static string[] DisabledMoves(IRenderedComponent<ReorderPage> page) =>
        page.FindAll(".order-moves button[disabled]").Select(button => button.TextContent).ToArray();
}
