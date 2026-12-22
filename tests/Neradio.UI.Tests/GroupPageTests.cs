using System.Text.Json;
using Bunit;
using Neradio.Core.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class GroupPageTests : ScreenContext
{
    private static readonly Uri Lounge = new("https://a.example/lounge");
    private static readonly Uri News = new("https://b.example/news");
    private static readonly byte[] PictureBytes = [1, 2, 3];

    public GroupPageTests()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "genres": ["jazz"], "country": "US", "streams": ["{{Lounge}}"]},
                {"name": "Radio Bremen", "streams": ["{{News}}"]}
            ]}
            """;
    }

    // A group's page

    [Fact]
    public void GroupWithStations()
    {
        var night = NightDrive("Radio Bremen", "Jazz Lounge");

        var page = RenderPage(night);

        Assert.Equal("Night drive", page.Find(".station-head h1").TextContent);
        Assert.Equal("2 stations", page.Find(".station-head .row-meta").TextContent);
        Assert.Contains("Name and logo", page.Find(".station-head .btn").TextContent);
        var rows = page.FindAll(".row");
        Assert.Equal(["Radio Bremen", "Jazz Lounge"], rows.Select(row => row.QuerySelector(".row-title > span")!.TextContent));
        Assert.Equal("jazz · US", rows[1].QuerySelector(".row-meta")!.TextContent);
        Assert.All(rows, row =>
        {
            Assert.NotNull(row.QuerySelector(".logo"));
            Assert.NotNull(row.QuerySelector(".play-btn"));
            Assert.Equal("Remove from Night drive", row.QuerySelector(".icon-btn")!.GetAttribute("aria-label"));
        });
    }

    [Fact]
    public void RemoveFromTheGroupsPage()
    {
        var night = NightDrive("Jazz Lounge", "Radio Bremen");
        var page = RenderPage(night);

        page.FindAll(".row")[0].QuerySelector(".icon-btn")!.Click();

        Assert.Equal([Known("Radio Bremen")], night.Stations);
        Assert.NotEqual(-1, IndexOf("Jazz Lounge"));
        page.WaitForAssertion(() => Assert.Single(page.FindAll(".row")));
    }

    [Fact]
    public void PlayFromTheGroupsPage()
    {
        Serve(Lounge);
        var night = NightDrive("Jazz Lounge");
        var page = RenderPage(night);

        page.Find(".row .play-btn").Click();

        Assert.Same(Known("Jazz Lounge"), Player.Station);
    }

    [Fact]
    public void RowLogoOpensTheStationPage()
    {
        var night = NightDrive("Radio Bremen");

        var page = RenderPage(night);

        var link = page.Find(".row-link");
        Assert.NotNull(link.QuerySelector(".logo"));
        Assert.Equal(Routes.OfStation(IndexOf("Radio Bremen")), link.GetAttribute("href"));
        Assert.Empty(page.FindAll(".row-link button"));
    }

    // A station from no list, such as a hand check's (DebugPlayback), joins the known ones when the
    // user adds it, after the page read them.
    [Fact]
    public void StationThatJoinedSinceHasNoPageLink()
    {
        var night = NightDrive("Jazz Lounge");
        var page = RenderPage(night);

        Library.Add(night, Station("Hand check", new Uri("https://c.example/check")));

        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll(".row").Count));
        var links = page.FindAll(".row-link");
        Assert.Equal(Routes.OfStation(IndexOf("Jazz Lounge")), links[0].GetAttribute("href"));
        Assert.False(links[1].HasAttribute("href"));
        Assert.DoesNotContain("stations/-1", page.Markup);
    }

    [Fact]
    public void FavoritesPage()
    {
        Load();

        var page = RenderPage(Library.Groups.First());

        Assert.Contains("Favorites can be renamed and given a logo, but not deleted.", page.Find(".original").TextContent);
        Assert.Equal("Built in", page.Find(".original .tag").TextContent);
    }

    [Fact]
    public void EmptyGroup()
    {
        var night = NightDrive();

        var page = RenderPage(night);

        Assert.Contains("Add stations from their page.", page.Markup);
        Assert.Empty(page.FindAll(".row"));
    }

    [Fact]
    public void OpensAtTheTop()
    {
        var page = RenderPage(NightDrive());

        page.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.scrollToTop"));
    }

    // Blazor keeps the page, as from the side bar or the mouse's Back button. The sheet, left open,
    // would save its group's name and logo to the other group.
    [Fact]
    public void AnotherGroupsPage()
    {
        var night = NightDrive();
        var sunday = Library.CreateGroup("Sunday mornings")!;
        var app = RenderApp(Routes.OfGroup(sunday));
        app.WaitForElement(".station-head .btn").Click();
        app.WaitForElement(".sheet");

        NavigateTo(Routes.OfGroup(night));

        app.WaitForAssertion(() => Assert.Equal("Night drive", app.Find(".station-head h1").TextContent));
        Assert.Empty(app.FindAll(".sheet"));
        JSInterop.VerifyInvoke("neradio.scrollToTop", calledTimes: 2);
        Assert.Equal("Sunday mornings", sunday.Name);
        Assert.Equal("Night drive", night.Name);
    }

    // As after any change, which renders the page again.
    [Fact]
    public void SameGroupsPageAgain()
    {
        var night = NightDrive();
        var page = RenderPage(night);
        page.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.scrollToTop"));
        OpenTheSheet(page);
        page.Find("#group-name").Input("Late drive");

        page.Render(parameters => parameters.Add(p => p.Key, page.Instance.Key));

        Assert.Equal("Late drive", page.Find("#group-name").GetAttribute("value"));
        JSInterop.VerifyInvoke("neradio.scrollToTop", calledTimes: 1);
    }

    // A group's name and logo sheet

    [Fact]
    public void RenameAGroup()
    {
        var night = NightDrive();
        var app = RenderApp(Routes.OfGroup(night));
        app.WaitForElement(".station-head .btn").Click();

        app.Find("#group-name").Input("Late drive");
        SheetButton(app, "Save").Click();

        Assert.Equal("Late drive", night.Name);
        app.WaitForAssertion(() => Assert.Equal("Late drive", app.Find(".station-head h1").TextContent));
        Assert.Contains(app.FindAll(".side .nav-item"), link => link.TextContent.EndsWith("Late drive", StringComparison.Ordinal));
        Assert.Empty(app.FindAll(".sheet"));
        NavigateTo("groups");
        app.WaitForAssertion(() => Assert.Equal("Late drive", app.FindAll(".group-card .row-title > span:first-child")[1].TextContent));
    }

    [Fact]
    public void PictureForAGroup()
    {
        var night = NightDrive();
        var page = RenderPage(night);
        OpenTheSheet(page);
        Picker.Next = PictureBytes;

        SheetButton(page, "Choose image…").Click();
        SheetButton(page, "Save").Click();

        Assert.Equal(PictureBytes, Library.ReadPicture(night.Picture!));
        page.WaitForAssertion(() => Assert.Equal("data:image/png;base64,AQID", page.Find(".station-head .logo img").GetAttribute("src")));
    }

    [Fact]
    public void TakeThePictureAway()
    {
        var night = NightDrive();
        Library.Edit(night, "Night drive", null, PictureBytes);
        var page = RenderPage(night);
        OpenTheSheet(page);

        SheetButton(page, "Initials").Click();
        SheetButton(page, "Save").Click();

        Assert.Null(night.Picture);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".station-head .logo img")));
        Assert.Equal("ND", page.Find(".station-head .logo").TextContent.Trim());
    }

    [Fact]
    public void InitialsOnlyWhileTheGroupHasAPicture()
    {
        var page = RenderPage(NightDrive());

        OpenTheSheet(page);

        Assert.DoesNotContain(page.FindAll(".sheet button"), button => button.TextContent.Trim() == "Initials");
    }

    [Fact]
    public void Cancel()
    {
        var night = NightDrive();
        var page = RenderPage(night);
        OpenTheSheet(page);
        Picker.Next = PictureBytes;

        page.Find("#group-name").Input("Late drive");
        SheetButton(page, "Choose image…").Click();
        SheetButton(page, "Cancel").Click();

        Assert.Equal("Night drive", night.Name);
        Assert.Null(night.Picture);
        Assert.Empty(Folder.List("logos"));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".sheet")));
    }

    [Fact]
    public void SaveThatCantBeSaved()
    {
        var night = NightDrive();
        var page = RenderPage(night);
        OpenTheSheet(page);
        Picker.Next = PictureBytes;
        page.Find("#group-name").Input("Late drive");
        SheetButton(page, "Choose image…").Click();
        Folder.FailWritesTo = "library.json";

        SheetButton(page, "Save").Click();

        Assert.Equal("Night drive", night.Name);
        Assert.Null(night.Picture);
        Assert.Empty(Folder.List("logos"));
        Assert.Equal("The change couldn't be saved.", Messages.Text);
        Assert.Equal("Late drive", page.Find("#group-name").GetAttribute("value"));
        Assert.Equal("data:image/png;base64,AQID", page.Find(".sheet .logo img").GetAttribute("src"));
    }

    // A later translation can then still name it.
    [Fact]
    public void FavoritesGivenOnlyAPicture()
    {
        Load();
        var favorites = Library.Groups.First();
        var page = RenderPage(favorites);
        OpenTheSheet(page);
        Picker.Next = PictureBytes;

        SheetButton(page, "Choose image…").Click();
        SheetButton(page, "Save").Click();

        Assert.NotNull(favorites.Picture);
        using var file = JsonDocument.Parse(Folder.Text("library.json"));
        var stored = file.RootElement.GetProperty("favorites");
        Assert.False(stored.TryGetProperty("name", out _));
    }

    [Fact]
    public void FavoritesCantBeDeletedFromTheSheet()
    {
        Load();
        var page = RenderPage(Library.Groups.First());

        OpenTheSheet(page);

        Assert.DoesNotContain("Delete group", page.Find(".sheet").TextContent);
    }

    // Deleting a group from its sheet

    [Fact]
    public void DeleteAGroup()
    {
        var night = NightDrive("Jazz Lounge");
        var app = RenderApp(Routes.OfGroup(night));
        app.WaitForElement(".station-head .btn").Click();

        SheetButton(app, "Delete group").Click();

        Assert.Equal(["Favorites"], Library.Groups.Select(group => group.Name));
        app.WaitForAssertion(() => Assert.Single(app.FindAll(".group-card")));
        Assert.Equal("Deleted Night drive. Its stations are still in the app.", app.Find(".toast").TextContent);
        Assert.NotEqual(-1, IndexOf("Jazz Lounge"));
    }

    [Fact]
    public void BackToADeletedGroupsPage()
    {
        var night = NightDrive();
        var groupPage = Routes.OfGroup(night);
        var app = RenderApp(groupPage);
        app.WaitForElement(".station-head .btn").Click();
        SheetButton(app, "Delete group").Click();
        app.WaitForElement(".group-card");

        NavigateTo(groupPage);

        app.WaitForAssertion(() => Assert.Contains("This group was deleted.", app.Find(".page").TextContent));
    }

    // Night drive, holding the stations of those names.
    private Group NightDrive(params string[] names)
    {
        Load();
        var night = Library.CreateGroup("Night drive")!;
        foreach (var name in names)
            Library.Add(night, Known(name));
        return night;
    }

    // Export

    [Fact]
    public void ExportOnAGroupsPage()
    {
        Load();
        var night = Library.CreateGroup("Night drive")!;

        foreach (var group in new[] { Library.Groups.First(), night })
        {
            var page = RenderPage(group);
            Assert.Single(page.FindAll(".station-head .btn"), button => button.TextContent == "Export");
        }
    }

    [Fact]
    public void ExportAGroup()
    {
        var night = NightDrive("Radio Bremen", "Jazz Lounge");
        var target = new FakeListTarget();
        ListPicker.Target = target;
        var page = RenderPage(night);

        Export(page);

        page.WaitForAssertion(() => Assert.Equal("Saved Night drive.json.", Messages.Text));
        using var written = new MemoryStream(target.Content);
        Assert.True(StationListReader.TryRead(written, out var stations));
        Assert.Equal(["Radio Bremen", "Jazz Lounge"], stations.Select(station => station.Name));
        Assert.False(target.IsDeleted);
    }

    [Fact]
    public void SavedNamesTheFileAsItWasSaved()
    {
        var night = NightDrive("Jazz Lounge");
        ListPicker.Target = new FakeListTarget { Name = "Night drive (1).json" };
        var page = RenderPage(night);

        Export(page);

        page.WaitForAssertion(() => Assert.Equal("Saved Night drive (1).json.", Messages.Text));
    }

    [Fact]
    public void DialogsFileName()
    {
        var night = NightDrive("Jazz Lounge");
        var page = RenderPage(night);

        Export(page);

        page.WaitForAssertion(() => Assert.Equal("Night drive.json", ListPicker.SuggestedName));
    }

    [Fact]
    public void FileNameReplacesWhatWindowsDoesntAllow()
    {
        Load();
        var group = Library.CreateGroup("Rock/Pop: \"best\" <live>?*|\\")!;
        var page = RenderPage(group);

        Export(page);

        page.WaitForAssertion(() => Assert.Equal("Rock_Pop_ _best_ _live_____.json", ListPicker.SuggestedName));
    }

    [Fact]
    public void DialogCancelled()
    {
        var night = NightDrive("Jazz Lounge");
        var page = RenderPage(night);

        Export(page);

        page.WaitForAssertion(() => Assert.Equal("Night drive.json", ListPicker.SuggestedName));
        Assert.Null(Messages.Text);
    }

    [Fact]
    public void WriteThatFailsDeletesANewFile()
    {
        var night = NightDrive("Jazz Lounge");
        var target = new FakeListTarget(isNew: true) { FailsWrite = true };
        ListPicker.Target = target;
        var page = RenderPage(night);

        Export(page);

        page.WaitForAssertion(() => Assert.Equal("The list couldn't be saved.", Messages.Text));
        Assert.True(target.IsDeleted);
    }

    [Fact]
    public void WriteThatFailsKeepsAFileTheUserReplaced()
    {
        var night = NightDrive("Jazz Lounge");
        var target = new FakeListTarget(isNew: false) { FailsWrite = true };
        ListPicker.Target = target;
        var page = RenderPage(night);

        Export(page);

        page.WaitForAssertion(() => Assert.Equal("The list couldn't be saved.", Messages.Text));
        Assert.False(target.IsDeleted);
    }

    // "Large groups" holds this rule.
    // The script reports an 800-pixel viewport, as Blazor's does: 13 rows, and 10 drawn on each side.
    [Fact]
    public async Task LargeGroup()
    {
        var entries = Enumerable.Range(0, 5_000).Select(n => $$"""{"name": "Station {{n}}", "streams": ["https://s{{n}}.example/live"]}""");
        StationList = $$"""{"version": 1, "stations": [{{string.Join(",", entries)}}]}""";
        JSInterop.SetupVoid("Blazor._internal.Virtualize.init");
        Load();
        var stations = await Library.GetStationsAsync();
        var large = Library.CreateGroup("Large", stations)!;
        var page = RenderPage(large);
        page.WaitForElement(".row");

        ScrollList(page, "OnSpacerBeforeVisible", 0, 800);

        page.WaitForAssertion(() => Assert.InRange(page.FindAll(".row").Count, 13, 40));
        Assert.Equal("Station 0", RowNames(page)[0]);

        ScrollList(page, "OnSpacerAfterVisible", 0, 800);

        page.WaitForAssertion(() => Assert.Equal("Station 4999", RowNames(page)[^1]));
        Assert.InRange(page.FindAll(".row").Count, 13, 40);
    }

    private static void Export(IRenderedComponent<GroupPage> page) =>
        page.FindAll(".station-head .btn").Single(button => button.TextContent == "Export").Click();

    private static string[] RowNames(IRenderedComponent<GroupPage> page) =>
        page.FindAll(".row-title > span:first-child").Select(title => title.TextContent).ToArray();

    // What Blazor's script calls on Virtualize as a spacer scrolls into view, as in BrowseTests.
    private void ScrollList(IRenderedComponent<GroupPage> page, string spacerVisible, float spacerSize, float containerSize)
    {
        var reference = JSInterop.Invocations["Blazor._internal.Virtualize.init"][^1].Arguments[0]!;
        var callbacks = reference.GetType().GetProperty("Value")!.GetValue(reference)!;
        var method = callbacks.GetType().GetMethod(spacerVisible)!;
        page.InvokeAsync(() => method.Invoke(callbacks, [spacerSize, 0f, containerSize]));
    }

    private IRenderedComponent<GroupPage> RenderPage(Group group)
    {
        var route = Routes.OfGroup(group);
        var key = route["groups/".Length..];
        var page = Render<GroupPage>(parameters => parameters.Add(p => p.Key, key));
        page.WaitForElement(".station-head");
        return page;
    }

    private static void OpenTheSheet(IRenderedComponent<GroupPage> page) => page.Find(".station-head .btn").Click();

    private static AngleSharp.Dom.IElement SheetButton(IRenderedComponent<GroupPage> page, string text) =>
        page.FindAll(".sheet button").Single(button => button.TextContent.Trim() == text);

    private static AngleSharp.Dom.IElement SheetButton(IRenderedComponent<Main> app, string text) =>
        app.FindAll(".sheet button").Single(button => button.TextContent.Trim() == text);
}
