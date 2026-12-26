using System.Text;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class StationPageTests : ScreenContext
{
    private static readonly Uri Somafm = new("https://a.example/live");
    private static readonly Uri Plain = new("https://b.example/plain");
    private static readonly byte[] PictureBytes = [1, 2, 3];

    public StationPageTests()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "SomaFM n5MD", "genres": ["electronic", "ambient"], "country": "US", "language": "en", "bitrate": 128,
                 "logo": "https://a.example/logo.png", "streams": ["{{Somafm}}"]},
                {"name": "Plain Station", "streams": ["{{Plain}}"]}
            ]}
            """;
    }

    // What the station page shows

    [Fact]
    public void StationWithEveryDetail()
    {
        var page = RenderPage("SomaFM n5MD");

        Assert.Single(page.FindAll(".now-art .logo"));
        Assert.Equal("SomaFM n5MD", page.Find(".now-name").TextContent);
        Assert.Equal("Play SomaFM n5MD", page.Find(".now-controls .play-btn--big").GetAttribute("aria-label"));
        Assert.Single(page.FindAll(".now-controls .star"));
        Assert.Single(page.FindAll(".now-controls [aria-label='Sleep timer']"));
        Assert.Contains("Name and logo", page.Find(".now-controls .btn").TextContent);
        var terms = page.FindAll(".facts dt").Select(term => term.TextContent);
        var values = page.FindAll(".facts dd").Select(value => value.TextContent);
        Assert.Equal(["Genre", "Country", "Language", "Bitrate"], terms);
        Assert.Equal(["electronic, ambient", "US", "en", "128 kbps"], values);
    }

    [Fact]
    public void StationLeftTheCatalog()
    {
        Folder.Put("library.json", """
            {"version": 1, "stations": [{"name": "Gone Station", "streams": ["https://gone.example/live"]}],
             "favorites": {"stations": [0]}, "groups": []}
            """);
        Serve(new Uri("https://gone.example/live"));
        var page = RenderPage("Gone Station");

        var note = page.Find(".tag--warn");
        Assert.Equal("Not in any station list now", note.TextContent);
        Assert.Contains("It stays in your groups.", note.ParentElement!.TextContent);
        page.Find(".now-controls .play-btn").Click();
        Assert.Equal("Gone Station", Player.Station!.Name);
        Assert.Equal(PlayerState.Connecting, Player.State);
    }

    [Fact]
    public void StationInTheCatalog()
    {
        var page = RenderPage("SomaFM n5MD");

        Assert.Empty(page.FindAll(".tag--warn"));
        Assert.DoesNotContain("Not in any station list now", page.Markup);
    }

    [Fact]
    public void StationOfARemovedList()
    {
        var entry = AddList("""{"name": "Kitchen One", "streams": ["https://k1.example/live"]}""");
        var station = Known("Kitchen One");
        Library.Add(Library.Groups.First(), station);
        Library.RemoveList(entry);

        var page = RenderPage("Kitchen One");

        var note = page.Find(".tag--warn");
        Assert.Equal("Not in any station list now", note.TextContent);
        Assert.Contains("It stays in your groups.", note.ParentElement!.TextContent);
    }

    [Fact]
    public void RenamedStationOfARemovedListInNoGroup()
    {
        var entry = AddList("""{"name": "Kitchen One", "streams": ["https://k1.example/live"]}""");
        var station = Known("Kitchen One");
        Library.Edit(station, "Glitch", null, null);
        Library.RemoveList(entry);

        var page = RenderPage("Kitchen One");

        var note = page.Find(".tag--warn");
        Assert.Equal("Not in any station list now", note.TextContent);
        Assert.DoesNotContain("group", note.ParentElement!.TextContent, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void StationInAListTheUserAdded()
    {
        AddList("""{"name": "Kitchen One", "streams": ["https://k1.example/live"]}""");

        var page = RenderPage("Kitchen One");

        Assert.Empty(page.FindAll(".tag--warn"));
    }

    [Fact]
    public void StationTheUserAddedByItsAddress()
    {
        AddOwn();

        var page = RenderPage("Kitchen Radio");

        Assert.Empty(page.FindAll(".tag--warn"));
        Assert.Single(DeleteButtons(page));
    }

    // Deleting an own station

    [Fact]
    public async Task DeleteAnOwnStation()
    {
        var station = AddOwn();
        Library.Add(Library.Groups.First(), station);
        Play(station);
        var page = RenderPage("Kitchen Radio");

        DeleteButtons(page).Single().Click();

        Assert.Equal("Deleted Kitchen Radio.", Messages.Text);
        Assert.DoesNotContain(station, await Library.GetShownAsync());
        Assert.Empty(Library.Groups.First().Stations);
        Assert.Null(Player.Station);
        Assert.Equal(PlayerState.Stopped, Player.State);
        JSInterop.VerifyInvoke("history.back", 1);
        page.WaitForAssertion(() => AssertSaysDeleted(page));
    }

    [Fact]
    public async Task DeleteThatCantBeSaved()
    {
        var station = AddOwn();
        Library.Add(Library.Groups.First(), station);
        Play(station);
        var page = RenderPage("Kitchen Radio");
        Folder.FailWritesTo = "library.json";

        DeleteButtons(page).Single().Click();

        Assert.Equal("The change couldn't be saved.", Messages.Text);
        Assert.Contains(station, await Library.GetShownAsync());
        Assert.Equal([station], Library.Groups.First().Stations);
        Assert.Equal(PlayerState.Playing, Player.State);
        JSInterop.VerifyNotInvoke("history.back");
        Assert.Equal("Kitchen Radio", page.Find(".now-name").TextContent);
    }

    [Fact]
    public void NoDeleteForACatalogsStation()
    {
        var page = RenderPage("Plain Station");

        Assert.Empty(DeleteButtons(page));
    }

    // The button goes as the list comes in, with the page open.
    [Fact]
    public void NoDeleteOnceAListHasTheStation()
    {
        AddOwn();
        var page = RenderPage("Kitchen Radio");

        AddList("""{"name": "Kitchen One", "streams": ["https://k1.example/live"]}""");

        page.WaitForAssertion(() => Assert.Empty(DeleteButtons(page)));
    }

    [Fact]
    public void BackToADeletedStationsPage()
    {
        var station = AddOwn();
        var app = RenderApp(Routes.OfStation(IndexOf("Kitchen Radio")));
        app.WaitForAssertion(() => Assert.Equal("Kitchen Radio", app.Find(".topbar h1").TextContent));
        NavigateTo("");
        app.WaitForElement(".row");
        Library.DeleteStation(station);

        NavigateTo(Routes.OfStation(IndexOf("Kitchen Radio")));

        app.WaitForAssertion(() => AssertSaysDeleted(app));
        Assert.Equal("Station", app.Find(".topbar h1").TextContent);
    }

    [Fact]
    public void StationWithOnlyAName()
    {
        var page = RenderPage("Plain Station");

        Assert.Equal("Plain Station", page.Find(".now-name").TextContent);
        Assert.Empty(page.FindAll(".facts"));
    }

    [Fact]
    public void PlayFromThePage()
    {
        Serve(Plain);
        var page = RenderPage("Plain Station");

        page.Find(".now-controls .play-btn").Click();

        Assert.Equal(PlayerState.Connecting, Player.State);
        Assert.Equal("Plain Station", Player.Station!.Name);
        page.WaitForAssertion(() => Assert.Equal("Stop Plain Station", page.Find(".now-controls .play-btn").GetAttribute("aria-label")));
    }

    [Fact]
    public void PageOfAStationThatIsntPlaying()
    {
        var somafm = Known("SomaFM n5MD");
        Play(somafm);
        SendTitle(somafm, "Song A");
        Serve(Plain);
        var page = RenderPage("Plain Station");

        Assert.Empty(page.FindAll(".now-title"));
        Assert.DoesNotContain("Song A", page.Markup);
        page.Find(".now-controls .play-btn").Click();
        Assert.Equal("Plain Station", Player.Station!.Name);
    }

    [Fact]
    public void PageOfThePlayingStation()
    {
        var somafm = Known("SomaFM n5MD");
        Play(somafm);
        SendTitle(somafm, "Song A");

        var page = RenderPage("SomaFM n5MD");

        Assert.Equal("playing", page.Find(".now-title .lamp").GetAttribute("data-status"));
        Assert.Equal("Song A", page.Find(".now-title").TextContent.Trim());
    }

    [Fact]
    public void NoBufferOnAnotherStationsPage()
    {
        Play(Known("SomaFM n5MD"));
        Buffers(23);

        var page = RenderPage("Plain Station");

        Assert.Empty(page.FindAll(".buffer"));
    }

    // The page of a stopped station that isn't the selected one doesn't say to press play.
    [Fact]
    public void NoPressPlayHintOnAnotherStationsPage()
    {
        Play(Known("SomaFM n5MD"));
        Player.Stop(StopKind.User);

        var page = RenderPage("Plain Station");

        Assert.DoesNotContain("Press play", page.Markup);
    }

    [Fact]
    public void OpensAtTheTop()
    {
        var page = RenderPage("Plain Station");

        page.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.scrollToTop"));
    }

    // Before the library has loaded, nothing on the page can change it.
    [Fact]
    public void NoControlBeforeTheLoad()
    {
        var load = HoldTheLoad();

        var page = Render<StationPage>(parameters => parameters.Add(p => p.Index, 1));

        Assert.Empty(page.FindAll("button"));
        load.SetResult();
        page.WaitForAssertion(() => Assert.Equal("Plain Station", page.Find(".now-name").TextContent));
        Assert.NotEmpty(page.FindAll("button"));
    }

    // Renamed and Your logo notes

    [Fact]
    public void RenamedStation()
    {
        Library.Edit(Known("SomaFM n5MD"), "Glitch", null, null);

        var page = RenderPage("SomaFM n5MD");

        Assert.Equal("Glitch", page.Find(".now-name").TextContent);
        var note = page.Find(".original");
        Assert.Equal("Renamed", note.QuerySelector(".tag")!.TextContent);
        Assert.Contains("Original name: SomaFM n5MD", note.TextContent);
        Assert.Contains("Reset name", note.QuerySelector("button")!.TextContent);
    }

    [Fact]
    public void RenamedStationOnItsPage()
    {
        Library.Edit(Known("SomaFM n5MD"), "Glitch", null, null);

        var page = RenderPage("SomaFM n5MD");

        Assert.Equal("Renamed", page.Find(".original .tag").TextContent);
        Assert.Contains("SomaFM n5MD", page.Find(".original").TextContent);
    }

    [Fact]
    public void ResetNameFromThePage()
    {
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "Glitch", null, PictureBytes);
        var page = RenderPage("SomaFM n5MD");

        Note(page, "Renamed").QuerySelector("button")!.Click();

        page.WaitForAssertion(() => Assert.Equal("SomaFM n5MD", page.Find(".now-name").TextContent));
        Assert.Equal(["Your logo"], Notes(page));
        Assert.NotNull(station.UserPicture);
    }

    [Fact]
    public void ResetLogoFromThePage()
    {
        Library.Edit(Known("SomaFM n5MD"), "", null, PictureBytes);
        var page = RenderPage("SomaFM n5MD");
        Assert.Equal(["Your logo"], Notes(page));

        Note(page, "Your logo").QuerySelector("button")!.Click();

        page.WaitForAssertion(() => Assert.Equal("https://a.example/logo.png", page.Find(".now-art .logo img").GetAttribute("src")));
        Assert.Empty(Notes(page));
    }

    // On a station that isn't playing too.
    [Fact]
    public void StationWithItsOwnEqualizer()
    {
        Player.SetBands(Known("SomaFM n5MD"), Jazz);

        var page = RenderPage("SomaFM n5MD");

        Assert.Equal(["Jazz"], Notes(page));
        Assert.Single(Note(page, "Jazz").QuerySelectorAll("button[aria-label='Use the global equalizer']"));
    }

    [Fact]
    public void RemoveTheEqualizerFromThePage()
    {
        var station = Known("SomaFM n5MD");
        Player.SetBands(null, Rock);
        Player.SetBands(station, Jazz);
        Play(station);
        var page = RenderPage("SomaFM n5MD");

        Note(page, "Jazz").QuerySelector("button")!.Click();

        Assert.Null(station.Equalizer);
        Assert.Equal(Rock, Engine.Streams.Single().Bands);
        page.WaitForAssertion(() => Assert.Empty(Notes(page)));
    }

    [Fact]
    public void StationTheUserDidntChange()
    {
        var page = RenderPage("SomaFM n5MD");

        Assert.Empty(page.FindAll(".original"));
    }

    // Both notes go, and the marks elsewhere with them.
    [Fact]
    public void ResetRemovesTheMark()
    {
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "Glitch", Core.Stations.Station.InitialsTile, null);
        Play(station);
        var page = RenderPage("SomaFM n5MD");
        var browse = Render<Browse>();
        var now = Render<NowPlaying>();

        Note(page, "Renamed").QuerySelector("button")!.Click();
        page.WaitForAssertion(() => Assert.Single(Notes(page)));
        Note(page, "Your logo").QuerySelector("button")!.Click();

        page.WaitForAssertion(() => Assert.Empty(Notes(page)));
        browse.WaitForAssertion(() => Assert.Empty(browse.FindAll(".row .tag")));
        now.WaitForAssertion(() => Assert.Empty(now.FindAll(".original")));
    }

    // Groups on the station page

    [Fact]
    public void StationInTwoGroups()
    {
        var station = Known("SomaFM n5MD");
        var night = Library.CreateGroup("Night drive", station)!;
        Library.Add(Library.Groups.First(), station);

        var page = RenderPage("SomaFM n5MD");

        Assert.Equal(["Favorites", "Night drive"], MemberChips(page));
        Assert.Equal(["Remove from Favorites", "Remove from Night drive"], page.FindAll(".chip--member button").Select(button => button.GetAttribute("aria-label")));
        Assert.Equal("Add to group", page.Find(".chip--add").TextContent);
        Assert.Contains(station, night.Stations);
    }

    [Fact]
    public void RemoveFromAGroup()
    {
        var station = Known("SomaFM n5MD");
        var night = Library.CreateGroup("Night drive", station)!;
        Library.Add(Library.Groups.First(), station);
        var page = RenderPage("SomaFM n5MD");

        page.Find(".chip--member button[aria-label='Remove from Night drive']").Click();

        Assert.Empty(night.Stations);
        page.WaitForAssertion(() => Assert.Equal(["Favorites"], MemberChips(page)));
    }

    [Fact]
    public void StationInNoGroup()
    {
        Load();
        Library.CreateGroup("Night drive");

        var page = RenderPage("SomaFM n5MD");

        Assert.Empty(MemberChips(page));
        Assert.Equal("Add to a group", page.Find(".chip--add").TextContent);
    }

    // Add to group sheet

    [Fact]
    public void TickAGroup()
    {
        var station = Known("SomaFM n5MD");
        var plain = Known("Plain Station");
        var night = Library.CreateGroup("Night drive", plain)!;
        var page = RenderPage("SomaFM n5MD");
        page.Find(".chip--add").Click();

        Box(page, "Night drive").Change(true);

        Assert.Equal([plain, station], night.Stations);
        page.WaitForAssertion(() => Assert.True(Box(page, "Night drive").HasAttribute("checked")));
    }

    [Fact]
    public void ClearAGroup()
    {
        var station = Known("SomaFM n5MD");
        var favorites = Library.Groups.First();
        Library.Add(favorites, station);
        var page = RenderPage("SomaFM n5MD");
        page.Find(".chip--add").Click();
        Assert.True(Box(page, "Favorites").HasAttribute("checked"));

        Box(page, "Favorites").Change(false);

        Assert.Empty(favorites.Stations);
    }

    [Fact]
    public void SheetListsEveryGroup()
    {
        var station = Known("SomaFM n5MD");
        Library.CreateGroup("Night drive", station);
        var page = RenderPage("SomaFM n5MD");

        page.Find(".chip--add").Click();

        var rows = page.FindAll(".sheet .check-row");
        Assert.Equal(["Favorites", "Night drive"], rows.Select(row => row.QuerySelector(".check-name")!.TextContent));
        Assert.Equal(["0 stations", "1 station"], rows.Select(row => row.QuerySelector(".row-meta")!.TextContent));
        Assert.All(rows, row => Assert.NotNull(row.QuerySelector(".logo")));
    }

    [Fact]
    public void CreateAndAdd()
    {
        var station = Known("SomaFM n5MD");
        Library.CreateGroup("Sunday mornings");
        var page = RenderPage("SomaFM n5MD");
        page.Find(".chip--add").Click();

        page.Find("#new-group-name").Input("Night drive");
        page.Find(".sheet .field .btn").Click();

        var night = Library.Groups.Last();
        Assert.Equal(["Favorites", "Sunday mornings", "Night drive"], Library.Groups.Select(group => group.Name));
        Assert.Equal([station], night.Stations);
        page.WaitForAssertion(() => Assert.True(Box(page, "Night drive").HasAttribute("checked")));
        Assert.Equal("", page.Find("#new-group-name").GetAttribute("value"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NoNameTyped(string name)
    {
        Known("SomaFM n5MD");
        var page = RenderPage("SomaFM n5MD");
        page.Find(".chip--add").Click();

        page.Find("#new-group-name").Input(name);
        page.Find(".sheet .field .btn").Click();

        Assert.Single(Library.Groups);
        Assert.Equal(Messages.NameNeeded, Messages.Text);
    }

    [Fact]
    public void CreateAndAddThatCantBeSaved()
    {
        Known("SomaFM n5MD");
        var page = RenderPage("SomaFM n5MD");
        page.Find(".chip--add").Click();
        Folder.FailWritesTo = "library.json";

        page.Find("#new-group-name").Input("Night drive");
        page.Find(".sheet .field .btn").Click();

        Assert.Single(Library.Groups);
        Assert.Equal("The change couldn't be saved.", Messages.Text);
        Assert.Single(page.FindAll(".sheet .check-row"));
    }

    // Name and logo sheet

    [Fact]
    public void RenameFromTheSheet()
    {
        var station = Known("SomaFM n5MD");
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);

        page.Find("#station-name").Input("Glitch");
        SheetButton(page, "Save").Click();

        Assert.Equal("Glitch", station.DisplayName);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".sheet")));
        Assert.Equal("Glitch", page.Find(".now-name").TextContent);
    }

    [Fact]
    public void SheetStartsFromTheUsersChoices()
    {
        Library.Edit(Known("SomaFM n5MD"), "Glitch", Core.Stations.Station.InitialsTile, null);
        var page = RenderPage("SomaFM n5MD");

        OpenTheSheet(page);

        Assert.Equal("Glitch", page.Find("#station-name").GetAttribute("value"));
        Assert.Equal("SomaFM n5MD", page.Find("#station-name").GetAttribute("placeholder"));
        Assert.Empty(page.FindAll(".sheet .logo img"));
    }

    [Fact]
    public void HttpLogoThroughTheAppOnThePageAndInTheSheet()
    {
        StationList = $$"""{"version": 1, "stations": [{"name": "Plain Station", "logo": "http://b.example/logo.png", "streams": ["{{Plain}}"]}]}""";
        var page = RenderPage("Plain Station");

        OpenTheSheet(page);

        var expected = "https://0.0.0.1/list-logo?http%3A%2F%2Fb.example%2Flogo.png";
        Assert.Equal(expected, page.Find(".now-art .logo img").GetAttribute("src"));
        Assert.Equal(expected, page.Find(".sheet .logo img").GetAttribute("src"));
    }

    [Fact]
    public void EmptyNameResets()
    {
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "Glitch", null, null);
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);

        page.Find("#station-name").Input("");
        SheetButton(page, "Save").Click();

        Assert.Equal("SomaFM n5MD", station.DisplayName);
        Assert.Null(station.UserName);
    }

    [Fact]
    public void PictureFromTheSheet()
    {
        var station = Known("SomaFM n5MD");
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);
        Picker.Next = PictureBytes;

        SheetButton(page, "Choose image…").Click();

        page.WaitForAssertion(() => Assert.Equal("data:image/png;base64,AQID", page.Find(".sheet .logo img").GetAttribute("src")));
        Assert.Empty(Folder.List("logos"));
        SheetButton(page, "Save").Click();
        Assert.Equal(PictureBytes, Library.ReadPicture(station.UserPicture!));
        page.WaitForAssertion(() => Assert.Equal("data:image/png;base64,AQID", page.Find(".now-art .logo img").GetAttribute("src")));
    }

    [Fact]
    public void InitialsFromTheSheet()
    {
        var station = Known("SomaFM n5MD");
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);

        SheetButton(page, "Initials").Click();
        Assert.Empty(page.FindAll(".sheet .logo img"));
        SheetButton(page, "Save").Click();

        Assert.Equal(Core.Stations.Station.InitialsTile, station.UserLogo);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".now-art .logo img")));
    }

    [Fact]
    public void OwnLogoOnlyForAStationWithOne()
    {
        var page = RenderPage("Plain Station");

        OpenTheSheet(page);

        Assert.DoesNotContain(page.FindAll(".sheet .btn"), button => button.TextContent.Contains("own logo"));
    }

    [Fact]
    public void Cancel()
    {
        var station = Known("SomaFM n5MD");
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);
        Picker.Next = PictureBytes;

        page.Find("#station-name").Input("Glitch");
        SheetButton(page, "Choose image…").Click();
        SheetButton(page, "Cancel").Click();

        Assert.Null(station.UserName);
        Assert.Null(station.UserLogo);
        Assert.Empty(Folder.List("logos"));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".sheet")));
    }

    [Fact]
    public void ResetToTheOriginal()
    {
        var station = Known("SomaFM n5MD");
        Library.Edit(station, "Glitch", null, PictureBytes);
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);

        SheetButton(page, "Reset to the original").Click();
        Assert.Equal("", page.Find("#station-name").GetAttribute("value"));
        Assert.Equal("https://a.example/logo.png", page.Find(".sheet .logo img").GetAttribute("src"));
        SheetButton(page, "Save").Click();

        Assert.Equal("SomaFM n5MD", station.DisplayName);
        Assert.Equal(new Uri("https://a.example/logo.png"), station.DisplayLogo);
        Assert.Empty(Folder.List("logos"));
    }

    [Fact]
    public void ResetToTheOriginalOnlyOnceAChoiceDiffers()
    {
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);
        Assert.DoesNotContain(page.FindAll(".sheet .btn"), button => button.TextContent.Contains("Reset to the original"));

        page.Find("#station-name").Input("Glitch");

        Assert.Contains(page.FindAll(".sheet .btn"), button => button.TextContent.Contains("Reset to the original"));
    }

    [Fact]
    public void SaveThatCantBeSaved()
    {
        var station = Known("SomaFM n5MD");
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);
        Picker.Next = PictureBytes;
        page.Find("#station-name").Input("Glitch");
        SheetButton(page, "Choose image…").Click();
        Folder.FailWritesTo = "library.json";

        SheetButton(page, "Save").Click();

        Assert.Null(station.UserName);
        Assert.Null(station.UserLogo);
        Assert.Empty(Folder.List("logos"));
        Assert.Equal("The change couldn't be saved.", Messages.Text);
        Assert.Equal("Glitch", page.Find("#station-name").GetAttribute("value"));
        Assert.Equal("data:image/png;base64,AQID", page.Find(".sheet .logo img").GetAttribute("src"));
    }

    // The user-library's picture scenarios, as the sheet sees them

    [Fact]
    public void PickerCancelled()
    {
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);
        Picker.Next = null;

        SheetButton(page, "Choose image…").Click();

        Assert.Equal(1, Picker.Opened);
        Assert.Equal("https://a.example/logo.png", page.Find(".sheet .logo img").GetAttribute("src"));
        Assert.Null(Messages.Text);
    }

    [Fact]
    public void NotAPicture()
    {
        var page = RenderPage("SomaFM n5MD");
        OpenTheSheet(page);
        Picker.IsBroken = true;

        SheetButton(page, "Choose image…").Click();

        Assert.Equal("https://a.example/logo.png", page.Find(".sheet .logo img").GetAttribute("src"));
        Assert.Equal(Messages.PictureUnreadable, Messages.Text);
    }

    private Station AddOwn()
    {
        Load();
        return Library.AddStation(new Uri("https://k1.example/live"), "Kitchen Radio").Station;
    }

    private static IEnumerable<AngleSharp.Dom.IElement> DeleteButtons(IRenderedComponent<StationPage> page) =>
        page.FindAll(".now-controls .btn").Where(button => button.TextContent == "Delete station");

    private static void AssertSaysDeleted<T>(IRenderedComponent<T> screen)
        where T : Microsoft.AspNetCore.Components.IComponent
    {
        Assert.Equal("This station was deleted.", screen.Find(".page .hint").TextContent);
        Assert.Empty(screen.FindAll(".page .star, .page .play-btn, .page .now"));
    }

    private ListEntry AddList(params string[] entries)
    {
        Load();
        var json = $$"""{"version": 1, "stations": [{{string.Join(", ", entries)}}]}""";
        var bytes = Encoding.UTF8.GetBytes(json);
        var sources = Services.GetRequiredService<ListSources>();
        var preparation = sources.PrepareFileAsync("kitchen.json", new MemoryStream(bytes)).GetAwaiter().GetResult();
        return Library.AddList(preparation.List!).Entry!;
    }

    private IRenderedComponent<StationPage> RenderPage(string name)
    {
        var index = IndexOf(name);
        var page = Render<StationPage>(parameters => parameters.Add(p => p.Index, index));
        page.WaitForElement(".now");
        return page;
    }

    private static float[] Rock => Core.Preset.BuiltIn[4].Bands;

    private static float[] Jazz => Core.Preset.BuiltIn[6].Bands;

    private static void OpenTheSheet(IRenderedComponent<StationPage> page) =>
        page.FindAll(".now-controls .btn").Single(button => button.TextContent.Contains("Name and logo")).Click();

    private static AngleSharp.Dom.IElement SheetButton(IRenderedComponent<StationPage> page, string text) =>
        page.FindAll(".sheet button").Single(button => button.TextContent.Trim() == text);

    private static string[] Notes(IRenderedComponent<StationPage> page) =>
        page.FindAll(".original .tag").Select(tag => tag.TextContent.Trim()).ToArray();

    private static AngleSharp.Dom.IElement Note(IRenderedComponent<StationPage> page, string tag) =>
        page.FindAll(".original").Single(note => note.QuerySelector(".tag")!.TextContent.Trim() == tag);

    private static string[] MemberChips(IRenderedComponent<StationPage> page) =>
        page.FindAll(".chip--member").Select(chip => chip.FirstChild!.TextContent).ToArray();

    private static AngleSharp.Dom.IElement Box(IRenderedComponent<StationPage> page, string group) =>
        page.FindAll(".sheet .check-row")
            .Single(row => row.QuerySelector(".check-name")!.TextContent == group)
            .QuerySelector("input")!;
}
