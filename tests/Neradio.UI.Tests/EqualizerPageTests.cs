using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Neradio.Core;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Stations;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class EqualizerPageTests : ScreenContext
{
    private const string OnStation = "now/equalizer";

    public EqualizerPageTests()
    {
        StationList = """
            {"version": 1, "stations": [
                {"name": "Jazz Lounge", "streams": ["https://a.example/live"]},
                {"name": "Night Owl", "streams": ["https://b.example/live"]}
            ]}
            """;
    }

    // Ten bands

    [Fact]
    public void CutTheLowBandsWhilePlaying()
    {
        Load();
        Play(Known("Jazz Lounge"));
        var page = Render<EqualizerPage>();

        for (var band = 0; band < 3; band++)
            Sliders(page)[band].Change("-12");

        Assert.Equal([-12, -12, -12, 0, 0, 0, 0, 0, 0, 0], Engine.Streams.Single().Bands);
        Assert.False(Engine.Streams.Single().IsStopped);
    }

    [Fact]
    public void Range()
    {
        var page = Render<EqualizerPage>();

        Sliders(page)[0].Change("13");
        Sliders(page)[1].Change("-13");

        Assert.Equal([12, -12], Settings.Equalizer[..2]);
        Assert.Equal(["+12", "-12", "0"], Gains(page)[..3]);
    }

    // As while a slider moves.
    [Fact]
    public void MovingABandIsHeardBeforeItsSaved()
    {
        Load();
        Play(Known("Jazz Lounge"));
        var page = Render<EqualizerPage>();

        Sliders(page)[0].Input("6");

        Assert.Equal(6, Engine.Streams.Single().Bands[0]);
        Assert.Equal(0, Settings.Equalizer[0]);
        Assert.Equal("+6", Gains(page)[0]);
        Sliders(page)[0].Change("6");
        Assert.Equal(6, new Settings(Folder).Equalizer[0]);
    }

    // Dragged away and back before it's let go, a slider sends no change.
    [Fact]
    public void DragThatEndsWhereItBeganLeavesNothingBehind()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        Player.SetBands(station, Jazz);
        Player.SetBands(null, Rock);
        var page = Render<NowEqualizerPage>();
        Sliders(page)[0].Input("5");
        Sliders(page)[0].Input("4");

        Chip(page, "Global · Rock").Click();
        Assert.Equal(["Global · Rock"], Chosen(page));
        Sliders(page)[1].Change("0");

        Assert.Equal([4, 0, 2, -1, -2, -1, 1, 3, 4, 4], station.Equalizer);
        Assert.Equal(Rock, Settings.Equalizer);
    }

    [Fact]
    public void PresetAfterADragThatEndsWhereItBegan()
    {
        var page = Render<EqualizerPage>();
        Sliders(page)[0].Input("5");
        Sliders(page)[0].Input("0");

        Chip(page, "Pop").Click();

        Assert.Equal(["Pop"], Chosen(page));
        Assert.Equal(["-1", "+1", "+2", "+3", "+2", "0", "-1", "-1", "+1", "+1"], Gains(page));
    }

    [Fact]
    public void GlobalStaysChosenAfterADragThatEndsWhereItBegan()
    {
        Load();
        Play(Known("Jazz Lounge"));
        var page = Render<NowEqualizerPage>();

        Sliders(page)[0].Input("3");
        Sliders(page)[0].Input("0");

        Assert.Equal(["Global · Flat"], Chosen(page));
    }

    // The station's own setting and the global one are both Rock's own bands.
    [Fact]
    public void GlobalChosenAfterADragThatEndsWhereItBegan()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        Player.SetBands(null, Rock);
        Player.SetBands(station, Rock);
        var page = Render<NowEqualizerPage>();
        Sliders(page)[0].Input("5");
        Sliders(page)[0].Input("4");

        Chip(page, "Global · Rock").Click();

        Assert.Equal(["Global · Rock"], Chosen(page));
    }

    [Fact]
    public void LeftInTheMiddleOfADrag()
    {
        Load();
        Play(Known("Jazz Lounge"));
        var page = Render<NowEqualizerPage>();
        Sliders(page)[0].Input("6");

        Renderer.DisposeComponents();

        Assert.Equal(Preset.Flat.Bands, Engine.Streams.Single().Bands);
        Assert.Null(Known("Jazz Lounge").Equalizer);
    }

    // As when a switch to the station can't connect, and the one before is selected again.
    [Fact]
    public void ScreenKeepsToTheStationItOpenedFor()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        var page = Render<NowEqualizerPage>();

        Play(Known("Night Owl"));
        Chip(page, "Jazz").Click();

        Assert.Equal("Jazz Lounge", page.Find(".section-head h2").TextContent);
        Assert.Equal(Jazz, station.Equalizer);
        Assert.Null(Known("Night Owl").Equalizer);
    }

    // Swedish writes a minus that a range input can't read.
    [Fact]
    public void SlidersReadTheirNumbersInEveryCulture()
    {
        Settings.SetEqualizer([-3, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
        try
        {
            var page = Render<EqualizerPage>();

            var slider = Sliders(page)[0];
            Assert.Equal("-12", slider.GetAttribute("min"));
            Assert.Equal("12", slider.GetAttribute("max"));
            Assert.Equal("-3", slider.GetAttribute("value"));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    // Built-in presets

    [Fact]
    public void ChooseAPreset()
    {
        var page = Render<EqualizerPage>();

        Chip(page, "Bass").Click();

        Assert.Equal(Bass, Settings.Equalizer);
        Assert.Equal(["Bass"], Chosen(page));
        Assert.Equal(["+6", "+5", "+4", "+2", "0", "0", "0", "0", "0", "0"], Gains(page));
    }

    [Fact]
    public void MovingABandAfterAPreset()
    {
        var page = Render<EqualizerPage>();
        Chip(page, "Rock").Click();

        Sliders(page)[0].Change("0");

        Assert.Equal(["Custom"], Chosen(page));
        Assert.Equal([4, 3, 2, -1, -2, -1, 1, 3, 4, 4], Preset.BuiltIn.Single(preset => preset.Name == "Rock").Bands);
    }

    [Fact]
    public void FlatOnAFirstRun()
    {
        var page = Render<EqualizerPage>();

        Assert.Equal(["Flat"], Chosen(page));
        string[] builtIn = ["Flat", "Bass", "Treble", "Vocal", "Rock", "Pop", "Jazz", "Classical", "Electronic"];
        Assert.Equal(builtIn, page.FindAll(".chips .chip").Select(chip => chip.TextContent));
    }

    // Equalizer screen

    [Fact]
    public void NoStationSelected()
    {
        var page = Render<NowEqualizerPage>();

        Assert.Equal("Global setting", page.Find(".section-head h2").TextContent);
        Assert.DoesNotContain("Global ·", page.Markup);
        Assert.Empty(page.FindAll(".section-head a"));
    }

    // "Equalizer screen on a station's setting" holds this rule.
    [Fact]
    public void StationWithItsOwnSetting()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        Player.SetBands(station, Jazz);

        var page = Render<NowEqualizerPage>();

        Assert.Equal("Jazz Lounge", page.Find(".section-head h2").TextContent);
        Assert.Contains("Has its own setting.", page.Markup);
        Assert.Equal(["Jazz"], Chosen(page));
        Assert.Equal(["+3", "+2", "+1", "+2", "-1", "-1", "0", "+1", "+2", "+3"], Gains(page));
    }

    // "Equalizer screen on the global setting" holds the rules of these two tests.
    [Fact]
    public void GlobalSettingWhileAStationHasItsOwn()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        Player.SetBands(station, Jazz);
        Player.SetBands(null, Rock);
        var page = Render<EqualizerPage>();
        Assert.Contains("Jazz Lounge has its own setting, Jazz, so changes here don't reach it.", Hints(page));

        Chip(page, "Pop").Click();

        Assert.Equal(Pop, Settings.Equalizer);
        Assert.Equal(Jazz, station.Equalizer);
        Assert.Equal(Jazz, Engine.Streams.Single().Bands);
    }

    [Fact]
    public void NoNoteWhileThePlayingStationHasTheGlobalSetting()
    {
        Load();
        Play(Known("Jazz Lounge"));

        var page = Render<EqualizerPage>();

        Assert.Equal(["For every station with no setting of its own."], Hints(page));
    }

    // "Equalizer screen on a station's setting" holds this rule.
    // Each screen keeps to its setting: the global one doesn't switch to a station's, and the
    // station's only links to the global one.
    [Fact]
    public void StationsScreenLinksToTheGlobalSetting()
    {
        Load();
        Play(Known("Jazz Lounge"));

        var app = RenderApp(OnStation);

        var link = app.WaitForElement(".section-head a");
        Assert.Equal("Edit the global setting", link.TextContent);
        NavigateTo(link.GetAttribute("href")!);

        app.WaitForAssertion(() => Assert.Equal("Global setting", app.Find(".section-head h2").TextContent));
        Assert.Empty(app.FindAll(".section-head a, .section-head button"));
        Assert.DoesNotContain("Global ·", app.Markup);
    }

    // "Equalizer screen on the global setting" holds the rules of these four tests.
    [Fact]
    public void StationsWithTheirOwnSettingAreListed()
    {
        Load();
        Player.SetBands(Known("Night Owl"), Jazz);
        Player.SetBands(Known("Jazz Lounge"), [1, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

        var page = Render<EqualizerPage>();

        page.WaitForAssertion(() => Assert.NotNull(Owners(page)));
        Assert.Equal(["Jazz Lounge", "Night Owl"], Owners(page)!.QuerySelectorAll(".row-title").Select(title => title.TextContent));
        Assert.Equal(["Custom", "Jazz"], Owners(page)!.QuerySelectorAll(".row-meta").Select(meta => meta.TextContent));
    }

    [Fact]
    public void UseGlobalFromTheList()
    {
        Load();
        var station = Known("Night Owl");
        Player.SetBands(station, Jazz);
        var page = Render<EqualizerPage>();

        page.WaitForAssertion(() => Assert.NotNull(Owners(page)));
        Owners(page)!.QuerySelector("button")!.Click();

        Assert.Null(station.Equalizer);
        Assert.Null(Owners(page));
    }

    [Fact]
    public void NoListWithoutStationsOfTheirOwn()
    {
        Load();

        var page = Render<EqualizerPage>();

        Assert.Null(Owners(page));
    }

    // The list is for the global setting's screen.
    [Fact]
    public void NoListOnAStationsScreen()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        Player.SetBands(station, Jazz);

        var page = Render<NowEqualizerPage>();

        Assert.Null(Owners(page));
    }

    // The user's presets

    [Fact]
    public void SaveAPreset()
    {
        var page = Render<EqualizerPage>();
        Chip(page, "Bass").Click();
        Sliders(page)[9].Change("3");

        Button(page, "Save as preset").Click();
        page.Find("#preset-name").Input(" Late night ");
        Button(page, "Save").Click();

        var preset = Assert.Single(Settings.Presets);
        Assert.Equal("Late night", preset.Name);
        Assert.Equal([6, 5, 4, 2, 0, 0, 0, 0, 0, 3], preset.Bands);
        Assert.Equal("Late night", page.FindAll(".chips .chip")[9].TextContent);
        Assert.Equal(["Late night"], Chosen(page));
        Assert.Empty(page.FindAll(".sheet"));
    }

    [Fact]
    public void NameTaken()
    {
        var app = RenderApp("settings/equalizer");

        Button(app, "Save as preset").Click();
        app.Find("#preset-name").Input("rock");
        Button(app, "Save").Click();

        Assert.Empty(Settings.Presets);
        Assert.Equal(Messages.PresetNameTaken, app.Find(".toast").TextContent);
        Assert.Single(app.FindAll(".sheet"));
    }

    [Fact]
    public void EmptyNameCantBeSaved()
    {
        var page = Render<EqualizerPage>();

        Button(page, "Save as preset").Click();
        page.Find("#preset-name").Input("  ");

        Assert.True(Button(page, "Save").HasAttribute("disabled"));
    }

    [Fact]
    public void RenameAPreset()
    {
        Settings.AddPreset("Late night", Bass);
        var page = Render<EqualizerPage>();

        page.Find("[aria-label='Rename Late night']").Click();
        page.Find("#preset-name").Input("Evening");
        Button(page, "Save").Click();

        Assert.Equal(["Evening"], Settings.Presets.Select(preset => preset.Name));
        Assert.Equal("Evening", page.Find(".list .row-title").TextContent);
    }

    [Fact]
    public void DeleteAPresetInUse()
    {
        Load();
        var preset = Settings.AddPreset("Late night", [1, 1, 1, 1, 1, 1, 1, 1, 1, 1])!;
        var station = Known("Jazz Lounge");
        Play(station);
        Player.SetBands(station, preset.Bands);
        var page = Render<NowEqualizerPage>();
        Assert.Equal(["Late night"], Chosen(page));

        page.Find("[aria-label='Delete Late night']").Click();

        Assert.Empty(Settings.Presets);
        Assert.Equal(preset.Bands, station.Equalizer);
        Assert.Equal(preset.Bands, Engine.Streams.Single().Bands);
        Assert.Equal(["Custom"], Chosen(page));
    }

    // A station's own setting

    [Fact]
    public void GiveAStationItsOwnSetting()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        var page = Render<NowEqualizerPage>();
        Assert.Contains("Plays with the global setting.", page.Markup);

        Chip(page, "Jazz").Click();

        Assert.Equal(Jazz, station.Equalizer);
        Assert.Equal(Preset.Flat.Bands, Settings.Equalizer);
        Assert.Equal(Jazz, Engine.Streams.Single().Bands);
        Assert.Equal(["Jazz"], Chosen(page));
        Assert.Contains("Has its own setting.", page.Markup);
    }

    [Fact]
    public void BandOnAStationWithTheGlobalSetting()
    {
        Load();
        Player.SetBands(null, Rock);
        var station = Known("Jazz Lounge");
        Play(station);
        var page = Render<NowEqualizerPage>();

        Sliders(page)[0].Input("0");
        Assert.Equal(0, Engine.Streams.Single().Bands[0]);
        Assert.Equal(["Custom"], Chosen(page));
        Sliders(page)[0].Change("0");

        Assert.Equal([0, 3, 2, -1, -2, -1, 1, 3, 4, 4], station.Equalizer);
        Assert.Equal(Rock, Settings.Equalizer);
        Assert.Equal(["Custom"], Chosen(page));
    }

    // "Global choice" holds this rule.
    [Fact]
    public void GlobalIsChosenWhileTheStationHasNoSettingOfItsOwn()
    {
        Load();
        Player.SetBands(null, Rock);
        Play(Known("Jazz Lounge"));

        var page = Render<NowEqualizerPage>();

        Assert.Equal(["Global · Rock"], Chosen(page));
        Assert.Equal("Global · Rock", page.FindAll(".chips .chip")[0].TextContent);
    }

    [Fact]
    public void PresetEqualToTheGlobalSetting()
    {
        Load();
        Player.SetBands(null, Rock);
        var station = Known("Jazz Lounge");
        Play(station);
        var page = Render<NowEqualizerPage>();

        Chip(page, "Rock").Click();

        Assert.Equal(Rock, station.Equalizer);
        Assert.Equal(["Rock"], Chosen(page));
        Player.SetBands(null, Pop);
        Assert.Equal(Rock, Engine.Streams.Single().Bands);
    }

    [Fact]
    public void SavedOnTheFly()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        Player.SetBands(station, Jazz);
        var page = Render<NowEqualizerPage>();

        Sliders(page)[0].Change("-5");

        var list = new StationLibrary(new ListFile(StationList), Folder);
        var restarted = new UserLibrary(list, new ListSources(new HttpClient(Http), Folder, Time), Folder, Time);
        var stations = restarted.GetStationsAsync().GetAwaiter().GetResult();
        Assert.Equal([-5, 2, 1, 2, -1, -1, 0, 1, 2, 3], stations[0].Equalizer);
        Assert.Equal(Preset.Flat.Bands, new Settings(Folder).Equalizer);
    }

    // "Global choice" holds this rule.
    [Fact]
    public void BackToTheGlobalSetting()
    {
        Load();
        var station = Known("Jazz Lounge");
        Player.SetBands(null, Rock);
        Play(station);
        Player.SetBands(station, Jazz);
        var page = Render<NowEqualizerPage>();

        Chip(page, "Global · Rock").Click();

        Assert.Null(station.Equalizer);
        Assert.Equal(Rock, Engine.Streams.Single().Bands);
        Assert.Equal(["Global · Rock"], Chosen(page));
        Assert.Contains("Plays with the global setting.", page.Markup);
    }

    [Fact]
    public void OtherStationsUnchanged()
    {
        Load();
        Player.SetBands(Known("Jazz Lounge"), Jazz);

        Play(Known("Night Owl"));

        Assert.Equal(Preset.Flat.Bands, Engine.Streams.Single().Bands);
    }

    [Fact]
    public void StationsBandThatCantBeSaved()
    {
        Load();
        var station = Known("Jazz Lounge");
        Play(station);
        var app = RenderApp(OnStation);
        Folder.FailWritesTo = "library.json";

        app.WaitForElement(".eq input");
        Sliders(app)[0].Input("6");
        Sliders(app)[0].Change("6");

        Assert.Null(station.Equalizer);
        Assert.Equal(Preset.Flat.Bands, Engine.Streams.Single().Bands);
        Assert.Equal(["Global · Flat"], Chosen(app));
        Assert.Equal("The change couldn't be saved.", app.Find(".toast").TextContent);
    }

    // Equalizer row

    [Fact]
    public void OpenTheEqualizer()
    {
        Settings.SetEqualizer(Rock);
        var app = RenderApp("settings");

        var row = app.WaitForElement(".row-main[href='settings/equalizer']");
        Assert.Equal("Rock", row.QuerySelector(".row-meta")!.TextContent);
        NavigateTo(row.GetAttribute("href")!);

        app.WaitForAssertion(() => Assert.Equal("Equalizer", app.Find(".page-head h1").TextContent));
        Assert.Equal("Global setting", app.Find(".section-head h2").TextContent);
    }

    [Fact]
    public void CustomInTheRow()
    {
        Settings.SetEqualizer([1, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

        var settings = Render<SettingsPage>();

        Assert.Equal("Custom", settings.Find(".row-main[href='settings/equalizer'] .row-meta").TextContent);
    }

    [Fact]
    public void RowCountsTheStationsWithTheirOwn()
    {
        Load();
        Player.SetBands(Known("Jazz Lounge"), Jazz);

        var one = Render<SettingsPage>();
        Player.SetBands(Known("Night Owl"), Jazz);
        var two = Render<SettingsPage>();

        one.WaitForAssertion(() => Assert.Equal("Flat · 1 station has its own", EqualizerMeta(one)));
        two.WaitForAssertion(() => Assert.Equal("Flat · 2 stations have their own", EqualizerMeta(two)));
    }

    [Fact]
    public void EqualizerChangeThatCantBeSaved()
    {
        Load();
        Play(Known("Jazz Lounge"));
        var app = RenderApp("settings/equalizer");
        Folder.FailWritesTo = "settings.json";

        Chip(app, "Bass").Click();

        Assert.Equal(Preset.Flat.Bands, Settings.Equalizer);
        Assert.Equal(Preset.Flat.Bands, Engine.Streams.Single().Bands);
        Assert.Equal(["Flat"], Chosen(app));
        Assert.Equal("The change couldn't be saved.", app.Find(".toast").TextContent);
    }

    [Fact]
    public void MovedBandThatCantBeSaved()
    {
        Load();
        Play(Known("Jazz Lounge"));
        var page = Render<EqualizerPage>();
        Folder.FailWritesTo = "settings.json";

        Sliders(page)[0].Input("6");
        Sliders(page)[0].Change("6");

        Assert.Equal(Preset.Flat.Bands, Engine.Streams.Single().Bands);
        Assert.Equal("0", Gains(page)[0]);
    }

    [Fact]
    public void TopBarOfTheGlobalSetting()
    {
        var app = RenderApp("settings/equalizer");

        app.WaitForAssertion(() => Assert.Equal("Equalizer", app.Find(".topbar h1").TextContent));
        Assert.Equal("page", app.Find(".tabs .tab[href='settings']").GetAttribute("aria-current"));
        Assert.Equal("page", app.Find(".side .nav-item[href='settings']").GetAttribute("aria-current"));
        Assert.Null(app.Find(".side .nav-item[href='']").GetAttribute("aria-current"));
        app.Find(".topbar button[aria-label='Back']").Click();
        JSInterop.VerifyInvoke("history.back");
    }

    // Now playing's, as the screen it's opened from: on the phone, no tab is lit.
    [Fact]
    public void TopBarOfAStationsSetting()
    {
        Load();
        Play(Known("Jazz Lounge"));

        var app = RenderApp(OnStation);

        app.WaitForAssertion(() => Assert.Equal("Equalizer", app.Find(".topbar h1").TextContent));
        Assert.Empty(app.FindAll(".tabs .tab[aria-current]"));
        Assert.Equal("page", app.Find(".side .nav-item[href='now']").GetAttribute("aria-current"));
        Assert.Null(app.Find(".side .nav-item[href='settings']").GetAttribute("aria-current"));
        Assert.Equal("Jazz Lounge", app.Find(".section-head h2").TextContent);
        app.Find(".topbar button[aria-label='Back']").Click();
        JSInterop.VerifyInvoke("history.back");
    }

    [Fact]
    public void OpensAtTheTop()
    {
        var page = Render<EqualizerPage>();

        page.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.scrollToTop"));
    }

    // Equalizer button

    [Fact]
    public void OpenTheEqualizerFromNowPlaying()
    {
        Load();
        Play(Known("Jazz Lounge"));
        var app = RenderApp("now");

        var button = app.WaitForElement($".now-controls a[href='{OnStation}']");
        Assert.Equal("Equalizer", button.TextContent.Trim());
        NavigateTo(button.GetAttribute("href")!);

        app.WaitForAssertion(() => Assert.Equal("Jazz Lounge", app.Find(".section-head h2").TextContent));
    }

    [Fact]
    public void NoEqualizerButtonOnAnotherStationsPage()
    {
        Load();
        Play(Known("Jazz Lounge"));

        var page = Render<StationPage>(parameters => parameters.Add(p => p.Index, IndexOf("Night Owl")));

        Assert.Empty(page.FindAll($".now-controls a[href='{OnStation}']"));
    }

    private static float[] Bass => Preset.BuiltIn[1].Bands;

    private static float[] Rock => Preset.BuiltIn[4].Bands;

    private static float[] Pop => Preset.BuiltIn[5].Bands;

    private static float[] Jazz => Preset.BuiltIn[6].Bands;

    private static IReadOnlyList<IElement> Sliders<T>(IRenderedComponent<T> page)
        where T : IComponent => page.FindAll(".eq input");

    // Each band's readout, from 31 Hz up.
    private static string[] Gains<T>(IRenderedComponent<T> page)
        where T : IComponent =>
        page.FindAll(".eq-band .readout:first-child")
            .Select(readout => readout.TextContent)
            .ToArray();

    private static string[] Chosen<T>(IRenderedComponent<T> page)
        where T : IComponent =>
        page.FindAll(".chips .chip[aria-pressed='true']")
            .Select(chip => chip.TextContent)
            .ToArray();

    private static string[] Hints<T>(IRenderedComponent<T> page)
        where T : IComponent =>
        page.FindAll(".hint")
            .Select(hint => hint.TextContent)
            .ToArray();

    // The global setting's list of the stations with their own; null while it isn't shown.
    private static IElement? Owners<T>(IRenderedComponent<T> page)
        where T : IComponent =>
        page.FindAll(".section").SingleOrDefault(section => section.QuerySelector("h2")!.TextContent == "Stations with their own setting");

    private static string EqualizerMeta(IRenderedComponent<SettingsPage> settings) =>
        settings.Find(".row-main[href='settings/equalizer'] .row-meta").TextContent;

    private static IElement Chip<T>(IRenderedComponent<T> page, string name)
        where T : IComponent =>
        page.FindAll(".chips .chip").Single(chip => chip.TextContent == name);

    private static IElement Button<T>(IRenderedComponent<T> page, string text)
        where T : IComponent =>
        page.FindAll("button").Single(button => button.TextContent.Trim() == text);
}
