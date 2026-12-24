using System.Text.Json;
using System.Text.Json.Nodes;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class LayoutTests
{
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task PhoneLayoutBelow850PixelsAndDesktopFromThere(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        if (app is WindowsApp windows)
            await windows.ResizeAsync(849);
        else
            await app.UseLayoutAsync(desktop: false);
        await app.WaitForAsync(".tabs");
        Assert.False(await app.IsShownAsync(".side"));
        Assert.Equal(["Browse", "Groups", "Settings"], await app.TextsAsync(".tabs .tab"));

        if (app is WindowsApp wide)
            await wide.ResizeAsync(850);
        else
            await app.UseLayoutAsync(desktop: true);
        await app.WaitForAsync(".side");
        Assert.False(await app.IsShownAsync(".tabs"));
        Assert.False(await app.IsShownAsync(".topbar"));
    }

    // The tabs share the width, and the bar sits on the screen's bottom edge, padded by the gesture
    // bar's inset once, not twice.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task TabBarHasThreeTabsAcrossAndTheInsetOnce(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.UseLayoutAsync(desktop: false);

        var bar = await app.Page.EvaluateAsync<double[]>("""
            (() => {
                const probe = document.createElement('div');
                probe.style.paddingBottom = 'env(safe-area-inset-bottom, 0px)';
                document.body.append(probe);
                const inset = parseFloat(getComputedStyle(probe).paddingBottom);
                probe.remove();
                const tabs = document.querySelector('.tabs');
                const r = tabs.getBoundingClientRect();
                const widths = [...tabs.querySelectorAll('.tab')].map(t => t.getBoundingClientRect().width);
                return [r.bottom, innerHeight, parseFloat(getComputedStyle(tabs).paddingBottom), inset, r.width, ...widths];
            })()
            """);

        // Within a device pixel, as the phone's are a third of a CSS pixel.
        Assert.InRange(bar[0] - bar[1], -0.5, 0.5);
        Assert.InRange(bar[2] - bar[3], -0.5, 0.5);
        Assert.All(bar[5..], width => Assert.InRange(width - bar[4] / 3, -0.5, 0.5));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task BrowseRowsFitOnThePhone(Platform platform)
    {
        var library = TestStations.Library(TestStreams.Shared, renamed: "A rather long name of my own for this station");
        await using var app = await AppSession.StartAsync(platform, new Dictionary<string, byte[]> { ["library.json"] = library });
        await app.UseLayoutAsync(desktop: false);
        await app.WaitForAsync(".row .tag", "Edited");

        var overlaps = await app.Page.EvaluateAsync<string[]>("""
            [...document.querySelectorAll('.list .row')].flatMap(row => {
                const r = row.getBoundingClientRect();
                const main = row.querySelector('.row-main').getBoundingClientRect();
                const actions = row.querySelector('.row-actions').getBoundingClientRect();
                const name = row.querySelector('.row-title span').textContent.trim();
                const problems = [];
                if (actions.right > r.right + 0.5 || actions.left < r.left) problems.push(name + ': buttons outside the row');
                if (main.right > actions.left + 0.5) problems.push(name + ': text under the buttons');
                if (row.scrollWidth > row.clientWidth + 0.5) problems.push(name + ': row overflows');
                return problems;
            })
            """);

        Assert.Empty(overlaps);
        await app.ScreenshotAsync("browse-rows-phone");
    }

    // Ten vertical sliders in one row, which scrolls sideways if it must; the page itself doesn't.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task EqualizerBandsFitOnThePhone(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.UseLayoutAsync(desktop: false);
        await app.GoToAsync("settings/equalizer");
        await app.WaitForAsync(".eq input");

        var problems = await app.Page.EvaluateAsync<string[]>("""
            (() => {
                const eq = document.querySelector('.eq');
                const row = eq.getBoundingClientRect();
                const sliders = [...eq.querySelectorAll('input')];
                const problems = sliders
                    .filter(slider => slider.getBoundingClientRect().height <= slider.getBoundingClientRect().width)
                    .map(slider => slider.getAttribute('aria-label') + ': not vertical');
                if (row.left < 0 || row.right > innerWidth + 0.5) problems.push('the row is wider than the screen');
                eq.scrollLeft = eq.scrollWidth;
                const last = sliders.at(-1).getBoundingClientRect();
                if (last.left < row.left - 0.5 || last.right > row.right + 0.5) problems.push('16k is out of reach');
                if (document.querySelector('.main').scrollWidth > document.querySelector('.main').clientWidth + 0.5) problems.push('the page scrolls sideways');
                return problems;
            })()
            """);

        Assert.Empty(problems);
        await app.ScreenshotAsync("equalizer-phone");
    }

    // A long name beside the link to the global setting, and Global before the presets.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task StationsEqualizerFitsOnThePhone(Platform platform)
    {
        const string name = "A rather long name of my own for this station";
        var library = TestStations.Library(TestStreams.Shared, renamed: name);
        await using var app = await AppSession.StartAsync(platform, new Dictionary<string, byte[]> { ["library.json"] = library });
        await app.UseLayoutAsync(desktop: false);
        await app.ClickInRowAsync(name, $"[aria-label='Play {name}']");
        await app.GoToAsync("now/equalizer");
        await app.WaitForAsync(".chip[aria-pressed=true]", "Global · Flat");

        var problems = await app.Page.EvaluateAsync<string[]>("""
            (() => {
                const head = document.querySelector('.section-head');
                const title = head.querySelector('h2').getBoundingClientRect();
                const link = head.querySelector('a').getBoundingClientRect();
                const problems = [];
                if (link.right > innerWidth + 0.5) problems.push('the link is off the screen');
                if (title.right > link.left + 0.5 && title.bottom > link.top + 0.5) problems.push('the name runs under the link');
                if (document.querySelector('.main').scrollWidth > document.querySelector('.main').clientWidth + 0.5) problems.push('the page scrolls sideways');
                return problems;
            })()
            """);

        Assert.Empty(problems);
        await app.ScreenshotAsync("station-equalizer-phone");
    }

    // The × has a larger target than it shows, and the tag is no taller for it.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task EqualizerTagIsAsTallAsTheOthers(Platform platform)
    {
        var library = JsonNode.Parse(TestStations.Library(TestStreams.Shared, renamed: "Renamed Tone"))!;
        library["stations"]![0]!["equalizer"] = new JsonArray(3, 2, 1, 2, -1, -1, 0, 1, 2, 3);
        var data = new Dictionary<string, byte[]> { ["library.json"] = JsonSerializer.SerializeToUtf8Bytes(library) };
        await using var app = await AppSession.StartAsync(platform, data);
        await app.UseLayoutAsync(desktop: false);
        await app.GoToAsync("stations/0");
        await app.WaitForAsync(".original .tag", "Jazz");

        var heights = await app.Page.EvaluateAsync<double[]>("[...document.querySelectorAll('.original .tag')].map(tag => tag.getBoundingClientRect().height)");

        Assert.Equal(2, heights.Length);
        Assert.InRange(heights[1] - heights[0], -0.5, 0.5);
        await app.ScreenshotAsync("equalizer-tag-phone");
    }

    // The phone's WebView scales text with the system's font size, and a row of a fixed height would let
    // its text spill into the next.
    [Fact]
    public async Task BrowseRowsGrowWithALargerSystemFont()
    {
        AppTarget.SkipUnlessAsked(Platform.Phone);
        var scale = (await Adb.ShellAsync("settings get system font_scale")).Trim();
        await Adb.ShellAsync("settings put system font_scale 2.0");
        try
        {
            await using var app = await AppSession.StartAsync(Platform.Phone);

            var overlaps = await app.Page.EvaluateAsync<string[]>("""
                [...document.querySelectorAll('.list .row')].flatMap((row, i, rows) => {
                    const r = row.getBoundingClientRect();
                    const main = row.querySelector('.row-main').getBoundingClientRect();
                    const name = row.querySelector('.row-title span').textContent.trim();
                    const problems = [];
                    if (main.top < r.top - 0.5 || main.bottom > r.bottom + 0.5) problems.push(name + ': text outside the row');
                    if (i > 0 && r.top < rows[i - 1].getBoundingClientRect().bottom - 0.5) problems.push(name + ': row over the one before');
                    return problems;
                })
                """);

            Assert.Empty(overlaps);
            Assert.True(await app.Page.EvaluateAsync<double>("parseFloat(getComputedStyle(document.querySelector('.row-title')).fontSize)") > 15);
            await app.ScreenshotAsync("browse-rows-larger-font");
        }
        finally
        {
            await Adb.ShellAsync($"settings put system font_scale {(scale == "null" ? "1.0" : scale)}");
        }
    }

    // Browse's list ends with Virtualize's spacer, after its last row.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task BrowsesLastRowHasNoDivider(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        await app.ShowRowAsync(TestStations.HugeLogo);
        var rows = await app.RowsAsync();
        Assert.Equal(TestStations.HugeLogo, rows[^1]);

        // A device pixel on the phone: 0.71 px there.
        var borders = await app.Page.EvaluateAsync<double[]>("[...document.querySelectorAll('.list .row')].slice(-2).map(row => parseFloat(getComputedStyle(row).borderBottomWidth))");
        Assert.True(borders[0] > 0);
        Assert.Equal(0, borders[1]);
    }

    // Through the app: the test logos are on http://localhost, which a WebView counts as secure and
    // could load itself, but an http logo from anywhere else it doesn't load on the app's https page.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task HttpLogosShowThroughTheAppAndMissingOrHugeOnesLeaveTheInitials(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        var throughTheApp = "img.src.startsWith(location.origin + '/')";
        var shown = $"{throughTheApp} && img.complete && img.naturalWidth > 0 && !img.hidden";
        var hidden = $"{throughTheApp} && img.hidden";
        await app.Page.WaitAsync(RowLogo(TestStations.First, shown), what: $"{TestStations.First}'s logo");
        await app.ShowRowAsync(TestStations.SvgLogo);
        await app.Page.WaitAsync(RowLogo(TestStations.SvgLogo, shown), what: $"{TestStations.SvgLogo}'s logo");
        await app.ShowRowAsync(TestStations.MissingLogo);
        await app.Page.WaitAsync(RowLogo(TestStations.MissingLogo, hidden), what: $"{TestStations.MissingLogo}'s initials");
        await app.ShowRowAsync(TestStations.HugeLogo);
        await app.Page.WaitAsync(RowLogo(TestStations.HugeLogo, hidden), what: $"{TestStations.HugeLogo}'s initials");
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task StationPageOpensAtItsTopFromAScrolledBrowse(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        await app.Page.EvaluateAsync("document.querySelector('.main').scrollTop = 100000");
        await app.Page.WaitAsync("document.querySelector('.main').scrollTop > 0");
        await app.ClickInRowAsync($"Station {TestStations.Count:00}", ".row-link");
        await app.WaitForAsync(".now-name", $"Station {TestStations.Count:00}");

        Assert.Equal(0, await app.Page.EvaluateAsync<double>("document.querySelector('.main').scrollTop"));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SideBarGroupOpensAtItsTopWithNoSheet(Platform platform)
    {
        var all = Enumerable.Range(0, TestStations.Count).ToArray();
        var library = TestStations.Library(TestStreams.Shared, renamed: null, ("Everything", all), ("Few", [0, 1]));
        await using var app = await AppSession.StartAsync(platform, new Dictionary<string, byte[]> { ["library.json"] = library });
        await app.UseLayoutAsync(desktop: true);

        await app.ClickAsync(".side .nav-item", "Everything");
        await app.WaitForAsync(".group-head h1", "Everything");
        await app.Page.EvaluateAsync("document.querySelector('.main').scrollTop = 100000");
        await app.ClickAsync(".group-head .btn", "Name and logo");
        await app.WaitForAsync(".sheet");
        await app.ClickAsync(".side .nav-item", "Few");

        await app.WaitForAsync(".group-head h1", "Few");
        Assert.False(await app.IsShownAsync(".sheet"));
        Assert.Equal(0, await app.Page.EvaluateAsync<double>("document.querySelector('.main').scrollTop"));
    }

    // Real taps, then Android's Back, which skips history a script made without a gesture.
    [Fact]
    public async Task AndroidBackFromAStationPageAndAGroupPage()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        var phone = (PhoneApp)app;
        await app.UseLayoutAsync(desktop: false);

        await phone.TapAsync(".row .row-title span", TestStations.First);
        await app.WaitForAsync(".now-name", TestStations.First);
        await phone.BackAsync();
        await app.Page.WaitAsync("location.pathname === '/'");

        await phone.TapAsync(".tabs .tab", "Groups");
        await app.WaitForAsync(".group-card");
        await phone.TapAsync(".group-card", "0 stations");
        await app.WaitForAsync(".group-head h1", "Favorites");
        await phone.BackAsync();
        await app.Page.WaitAsync("location.pathname === '/groups'");
        Assert.Equal("groups", await app.RouteAsync());
    }

    // For a person to compare with the concept demo; the run keeps them in TestResults/app-tests.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ScreenshotsOfEachScreenInBothLayouts(Platform platform)
    {
        var library = TestStations.Library(TestStreams.Shared, renamed: "My own tone", ("Evening", [0, 1, 2]));
        await using var app = await AppSession.StartAsync(platform, new Dictionary<string, byte[]> { ["library.json"] = library });
        await app.ClickInRowAsync("My own tone", ".play-btn");

        foreach (var desktop in new[] { true, false })
        {
            var layout = desktop ? "desktop" : "phone";
            await app.UseLayoutAsync(desktop);
            await ShootAsync(app, "", ".list .row", $"browse-{layout}");
            await ShootAsync(app, "now", ".now-name", $"now-playing-{layout}");
            await ShootAsync(app, "stations/1", ".now-name", $"station-page-{layout}");
            await app.ClickAsync(".now-controls .btn", "Name and logo");
            await app.WaitForAsync(".sheet");
            await app.ScreenshotAsync($"station-sheet-{layout}");
            await app.ClickAsync(".sheet .btn", "Cancel");
            await app.ClickAsync(".chip--add");
            await app.WaitForAsync(".sheet");
            await app.ScreenshotAsync($"add-to-group-sheet-{layout}");
            await app.ClickAsync(".sheet .btn--primary", "Done");
            await ShootAsync(app, "groups", ".group-card", $"groups-{layout}");
            await app.ClickAsync(".page-head .btn", "New group");
            await app.ClickAsync(".sheet .btn--primary", "Create");
            await app.WaitForAsync(".toast");
            await app.ScreenshotAsync($"new-group-sheet-and-message-{layout}");
            await app.ClickAsync(".sheet .btn", "Cancel");
            await app.ClickAsync(".group-card", "3 stations");
            await app.WaitForAsync(".group-head h1", "Evening");
            await app.WaitForAsync(".list .row");
            await app.ScreenshotAsync($"group-page-{layout}");
            await app.ClickAsync(".group-head .btn", "Name and logo");
            await app.WaitForAsync(".sheet");
            await app.ScreenshotAsync($"group-sheet-{layout}");
            await app.ClickAsync(".sheet .btn", "Cancel");
            await ShootAsync(app, "settings", ".switch", $"settings-{layout}");
        }
    }

    // Whether the logo of the station's row in Browse meets the condition on its img.
    private static string RowLogo(string station, string condition) => $$"""
        (() => {
            const row = [...document.querySelectorAll('.row')].find(row => row.querySelector('.row-title span').textContent.trim() === {{JsonSerializer.Serialize(station)}});
            const img = row?.querySelector('.logo img');
            return !!img && ({{condition}});
        })()
        """;

    private static async Task ShootAsync(AppSession app, string route, string shown, string name)
    {
        await app.GoToAsync(route);
        await app.WaitForAsync(shown);
        await app.ScreenshotAsync(name);
    }
}
