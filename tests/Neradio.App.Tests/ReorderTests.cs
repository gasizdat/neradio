using System.Text.Json;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// A group's Reorder screen: dragging with a mouse on Windows and a finger on the phone, and the rest
// that only the built app shows.
public sealed class ReorderTests
{
    private const string Group = "Night drive";
    private const int Long = 500;

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task DragDownAndUp(Platform platform)
    {
        await using var app = await StartAsync(platform, "Alfa", "Bravo", "Coast");
        await OpenReorderAsync(app);

        await DragOntoAsync(app, "Alfa", "Bravo", below: true);
        await WaitForOrderAsync(app, "Bravo", "Alfa", "Coast");
        await DragOntoAsync(app, "Coast", "Bravo", below: false);
        await WaitForOrderAsync(app, "Coast", "Bravo", "Alfa");
        await app.ClickAsync(".order-tools .btn", "Done");

        await app.WaitForAsync(".group-head h1", Group);
        await WaitForOrderAsync(app, "Coast", "Bravo", "Alfa");
        Assert.False(await app.IsShownAsync(".drag-copy"));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task DragPastTheEdgeAndBack(Platform platform)
    {
        await using var app = await StartAsync(platform, LongNames());
        await OpenReorderAsync(app);
        var area = await ListAreaAsync(app);
        var handle = await HandleAsync(app, "Long 003");

        await PointerAsync(app, "DOWN", handle.X, handle.Y);
        var downSpeed = await HoldAtAsync(app, handle.X, area.Bottom - 2);
        var (before, after) = await DropMidListAsync(app, handle.X, area);
        Assert.True(Number(before) > 20, $"Dropped after {before}");
        await WaitForNeighboursAsync(app, "Long 003", before, after);

        // The bar has stuck to the top since, above where it opened.
        area = await ListAreaAsync(app);
        handle = await HandleAsync(app, "Long 003");
        await PointerAsync(app, "DOWN", handle.X, handle.Y);
        var upSpeed = await HoldAtAsync(app, handle.X, area.Top + 2);
        var (above, below) = await DropMidListAsync(app, handle.X, area);
        Assert.True(Number(below) < Number(before), $"Dropped before {below}");
        await WaitForNeighboursAsync(app, "Long 003", above, below);

        // About as fast at either edge.
        Assert.InRange(upSpeed / downSpeed, 0.6, 1.6);
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task DragCutOffOrLeftMovesNothing(Platform platform)
    {
        await using var app = await StartAsync(platform, "Alfa", "Bravo", "Coast");
        await OpenReorderAsync(app);
        var library = await app.ReadDataAsync("library.json");
        var handle = await HandleAsync(app, "Alfa");
        var target = await HandleAsync(app, "Coast");

        await PointerAsync(app, "DOWN", handle.X, handle.Y);
        await PointerAsync(app, "MOVE", handle.X, target.Y + 20);
        await app.WaitForAsync(".drag-copy");
        Assert.True(await app.Page.EvaluateAsync<bool>("getComputedStyle(document.querySelector('.drag-copy')).borderBottomWidth !== '0px'"));
        if (app is PhoneApp phone)
            await phone.TouchAsync("CANCEL", handle.X, target.Y + 20);
        else
        {
            await app.Page.EvaluateAsync("document.querySelector('.main').dispatchEvent(new PointerEvent('pointercancel', { pointerId: 1 }))");
            await PointerAsync(app, "UP", handle.X, target.Y + 20);
        }
        await app.WaitGoneAsync(".drag-copy");
        await WaitForOrderAsync(app, "Alfa", "Bravo", "Coast");

        await PointerAsync(app, "DOWN", handle.X, handle.Y);
        await PointerAsync(app, "MOVE", handle.X, target.Y + 20);
        await app.WaitForAsync(".drag-copy");
        await app.GoToAsync("groups/favorites");
        await app.WaitGoneAsync(".drag-copy");
        await app.WaitGoneAsync(".drop-line");
        await PointerAsync(app, "UP", handle.X, target.Y + 20);

        Assert.Equal(library, await app.ReadDataAsync("library.json"));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task PressAtTheEdgeMovesNothing(Platform platform)
    {
        await using var app = await StartAsync(platform, LongNames());
        await OpenReorderAsync(app);
        var library = await app.ReadDataAsync("library.json");
        var name = await ScrollARowToTheBottomEdgeAsync(app);
        var handle = await HandleAsync(app, name);
        var scrolled = await app.Page.EvaluateAsync<double>("document.querySelector('.main').scrollTop");

        await PointerAsync(app, "DOWN", handle.X, handle.Y);
        await app.WaitForAsync(".drag-copy");
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.Equal(scrolled, await app.Page.EvaluateAsync<double>("document.querySelector('.main').scrollTop"));
        await PointerAsync(app, "UP", handle.X, handle.Y);
        await app.WaitGoneAsync(".drag-copy");

        await app.ClickAsync(".order-tools .btn", "Done");
        await app.WaitForAsync(".group-head h1", Group);
        Assert.Equal(library, await app.ReadDataAsync("library.json"));
    }

    // A station picked while "Sort" is open makes the bar taller, and the room under it less.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SortChoicesFollowTheBar(Platform platform)
    {
        await using var app = await StartAsync(platform, "Alfa", "Bravo");
        await OpenReorderAsync(app);
        await app.ClickAsync(".order-sort");
        await app.WaitForAsync(".sort-panel");

        await app.ClickAsync("button[aria-label='Move Bravo']");
        await app.WaitForAsync(".order-moves");

        await app.Page.WaitAsync("""
            (() => {
                const bar = document.querySelector('.order-bar');
                const room = document.querySelector('.main').getBoundingClientRect().bottom - bar.getBoundingClientRect().bottom;
                return Math.abs(parseFloat(bar.style.getPropertyValue('--room')) - room) < 1;
            })()
            """, what: "the choices to fit under the bar");
    }

    [Fact]
    public async Task SwipeOnARowScrolls()
    {
        await using var app = await StartAsync(Platform.Phone, LongNames());
        var phone = (PhoneApp)app;
        await OpenReorderAsync(app);
        var library = await app.ReadDataAsync("library.json");
        var area = await ListAreaAsync(app);

        await phone.SwipeAsync(100, area.Bottom - 40, area.Top + 40);

        await app.Page.WaitAsync("document.querySelector('.main').scrollTop > 100", what: "the list to scroll");
        await app.ClickAsync(".order-tools .btn", "Done");
        await app.WaitForAsync(".group-head h1", Group);
        Assert.Equal(library, await app.ReadDataAsync("library.json"));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task MovesInALongGroup(Platform platform)
    {
        await using var app = await StartAsync(platform, LongNames());
        await app.UseLayoutAsync(desktop: false);
        await OpenReorderAsync(app);
        await app.ClickAsync("button[aria-label='Move Long 001']");

        await ScrollToEndAsync(app);
        foreach (var control in (string[])[".order-sort", ".order-tools .btn--primary", ".order-picked-name", ".order-place", ".order-moves"])
            Assert.True(await IsInViewAsync(app, control), control);
        await app.ClickAsync(".order-moves .btn", "Down");

        await app.WaitForAsync(".order-place", $"2 of {Long}");
        await WaitForRowInViewAsync(app, "Long 001");
        await app.ClickAsync(".order-moves .btn", "Bottom");
        await app.WaitForAsync(".order-place", $"{Long} of {Long}");
        await WaitForRowInViewAsync(app, "Long 001");
        await app.ClickAsync(".order-moves .btn", "Up");
        await app.WaitForAsync(".order-place", $"{Long - 1} of {Long}");
        await WaitForRowInViewAsync(app, "Long 001");
        await app.ClickAsync(".order-moves .btn", "Top");
        await app.WaitForAsync(".order-place", $"1 of {Long}");
        await WaitForRowInViewAsync(app, "Long 001");
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SortByNameIsKeptOverARestart(Platform platform)
    {
        string[] sorted = ["Alfa FM", "radio beta", "Ràdio Valira", "Radio Zulu"];
        await using var app = await StartAsync(platform, "Radio Zulu", "radio beta", "Ràdio Valira", "Alfa FM");
        await OpenReorderAsync(app);

        await app.ClickAsync(".order-sort");
        await app.ClickAsync(".sort-panel .btn", "Name, A–Z");
        await WaitForOrderAsync(app, sorted);
        await app.ClickAsync(".order-tools .btn", "Done");
        await app.WaitForAsync(".group-head h1", Group);
        await app.RestartAsync();
        await app.GoToAsync("groups");
        await app.ClickAsync(".group-card", "4 stations");

        await WaitForOrderAsync(app, sorted);
    }

    [Fact]
    public async Task AndroidsBackDropsTheOrder()
    {
        await using var app = await StartAsync(Platform.Phone, "Bravo", "Alfa");
        var phone = (PhoneApp)app;
        await app.UseLayoutAsync(desktop: false);
        await app.GoToAsync("groups");
        await phone.TapAsync(".group-card", "2 stations");
        await phone.TapAsync(".group-head a.btn", "Reorder");
        await phone.TapAsync(".order-sort");
        await phone.TapAsync(".sort-panel .btn", "Name, A–Z");
        await WaitForOrderAsync(app, "Alfa", "Bravo");

        await phone.BackAsync();

        await app.WaitForAsync(".group-head h1", Group);
        await WaitForOrderAsync(app, "Bravo", "Alfa");
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task Screenshots(Platform platform)
    {
        await using var app = await StartAsync(platform, "Alfa", "Bravo", "A rather long name of a station that goes on and on");
        foreach (var desktop in (bool[])[true, false])
        {
            var layout = desktop ? "desktop" : "phone";
            await app.UseLayoutAsync(desktop);
            await OpenReorderAsync(app);
            await app.ClickAsync("button[aria-label='Move Bravo']");
            await app.ScreenshotAsync($"reorder-{layout}");
            await app.ClickAsync(".order-sort");
            await app.ScreenshotAsync($"reorder-sort-{layout}");
            // Every choice can be scrolled to.
            Assert.True(await app.Page.EvaluateAsync<bool>("document.querySelector('.sort-panel').getBoundingClientRect().bottom <= document.querySelector('.main').getBoundingClientRect().bottom + 1"));
            Assert.True(await app.Page.EvaluateAsync<bool>("document.querySelector('.main').scrollWidth <= document.querySelector('.main').clientWidth"));
            await app.GoToAsync("groups");
        }
    }

    [Fact]
    public async Task LargerSystemFont()
    {
        AppTarget.SkipUnlessAsked(Platform.Phone);
        var scale = (await Adb.ShellAsync("settings get system font_scale")).Trim();
        await Adb.ShellAsync("settings put system font_scale 2.0");
        try
        {
            await using var app = await StartAsync(Platform.Phone, "Alfa", "Bravo", "Coast");
            await app.UseLayoutAsync(desktop: false);
            await OpenReorderAsync(app);
            await app.ClickAsync("button[aria-label='Move Bravo']");

            Assert.True(await app.Page.EvaluateAsync<bool>("document.querySelector('.main').scrollWidth <= document.querySelector('.main').clientWidth"));
            await app.ScreenshotAsync("reorder-larger-font");
            Assert.True(await app.Page.EvaluateAsync<bool>("[...document.querySelectorAll('.order-moves .btn')].every(button => button.scrollWidth <= button.clientWidth)"));
        }
        finally
        {
            await Adb.ShellAsync($"settings put system font_scale {(scale == "null" ? "1.0" : scale)}");
        }
    }

    private static string[] LongNames() => Enumerable.Range(1, Long).Select(number => $"Long {number:000}").ToArray();

    private static int Number(string name) => int.Parse(name["Long ".Length..]);

    // The app with a group of stations of its own, in that order.
    private static Task<AppSession> StartAsync(Platform platform, params string[] names)
    {
        var stations = names.Select((name, at) =>
        {
            var url = TestStreams.Shared.Url($"/tone.mp3?reorder={at}");
            return TestStations.Entry(name, url, null, "news");
        });
        var members = Enumerable.Range(0, names.Length);
        var groups = new[] { new { id = Guid.NewGuid().ToString("D"), name = Group, stations = members } };
        var library = new { version = 1, stations, favorites = new { stations = Array.Empty<int>() }, groups };
        var data = new Dictionary<string, byte[]> { ["library.json"] = JsonSerializer.SerializeToUtf8Bytes(library) };
        return AppSession.StartAsync(platform, data);
    }

    private static async Task OpenReorderAsync(AppSession app)
    {
        await app.GoToAsync("groups");
        await app.ClickAsync(".group-card:not([href$=favorites])");
        await app.ClickAsync(".group-head a.btn", "Reorder");
        await app.WaitForAsync(".reorder .row");
    }

    private static Task WaitForOrderAsync(AppSession app, params string[] names)
    {
        var joined = string.Join('|', names);
        var expected = JsonSerializer.Serialize(joined);
        var listed = string.Join(", ", names);
        return app.Page.WaitAsync($"[...document.querySelectorAll('.list .row .row-title span')].map(e => e.textContent.trim()).join('|') === {expected}", what: $"the order {listed}");
    }

    // Scrolls the first row whose handle is below that edge up to it, and returns its station's name.
    private static Task<string> ScrollARowToTheBottomEdgeAsync(AppSession app) =>
        app.Page.EvaluateAsync<string>("""
            (() => {
                const main = document.querySelector('.main');
                const edge = main.getBoundingClientRect().bottom - 20;
                const centre = row => {
                    const box = row.querySelector('.drag-handle').getBoundingClientRect();
                    return box.y + box.height / 2;
                };
                const row = [...document.querySelectorAll('.list .row')].find(row => centre(row) > edge);
                main.scrollTop += centre(row) - edge;
                return row.querySelector('.row-title span').textContent.trim();
            })()
            """);

    private static string Row(string name) =>
        $"[...document.querySelectorAll('.list .row')].find(row => row.querySelector('.row-title span').textContent.trim() === {JsonSerializer.Serialize(name)})";

    // The centre of the station's handle.
    private static async Task<(double X, double Y)> HandleAsync(AppSession app, string name)
    {
        await app.Page.WaitAsync(Row(name), what: $"{name}'s row");
        var at = await app.Page.EvaluateAsync<double[]>($$"""
            (() => {
                const box = {{Row(name)}}.querySelector('.drag-handle').getBoundingClientRect();
                return [box.x + box.width / 2, box.y + box.height / 2];
            })()
            """);
        return (at[0], at[1]);
    }

    private static async Task<(double Top, double Bottom)> ListAreaAsync(AppSession app)
    {
        var area = await app.Page.EvaluateAsync<double[]>("[document.querySelector('.order-bar').getBoundingClientRect().bottom, document.querySelector('.main').getBoundingClientRect().bottom]");
        return (area[0], area[1]);
    }

    // "DOWN", "MOVE" with the button or finger held, or "UP".
    private static async Task PointerAsync(AppSession app, string action, double x, double y)
    {
        if (app is PhoneApp phone)
        {
            await phone.TouchAsync(action, x, y);
            return;
        }
        var (type, buttons) = action switch
        {
            "DOWN" => ("mousePressed", 1),
            "UP" => ("mouseReleased", 0),
            _ => ("mouseMoved", 1),
        };
        await app.Page.SendAsync("Input.dispatchMouseEvent", new { type, x, y, button = "left", buttons, clickCount = 1 });
    }

    private static async Task DragOntoAsync(AppSession app, string station, string target, bool below)
    {
        var from = await HandleAsync(app, station);
        var to = await HandleAsync(app, target);
        var y = to.Y + (below ? 20 : -20);
        await PointerAsync(app, "DOWN", from.X, from.Y);
        await PointerAsync(app, "MOVE", from.X, (from.Y + y) / 2);
        await PointerAsync(app, "MOVE", from.X, y);
        await app.WaitForAsync(".drop-line");
        await PointerAsync(app, "UP", from.X, y);
    }

    // Holds the pointer there while the list scrolls, and returns how fast it did, in px a second.
    private static async Task<double> HoldAtAsync(AppSession app, double x, double y)
    {
        await PointerAsync(app, "MOVE", x, y);
        await Task.Delay(500);
        var speed = await app.Page.EvaluateAsync<double>("""
            new Promise(done => {
                const main = document.querySelector('.main');
                const from = main.scrollTop;
                const at = performance.now();
                setTimeout(() => done(Math.abs(main.scrollTop - from) / (performance.now() - at) * 1000), 2000);
            })
            """);
        await Task.Delay(1500);
        return speed;
    }

    // Lets the station go in the middle of the list, and returns the names on either side of the line.
    private static async Task<(string Before, string After)> DropMidListAsync(AppSession app, double x, (double Top, double Bottom) area)
    {
        var y = (area.Top + area.Bottom) / 2;
        await PointerAsync(app, "MOVE", x, y);
        await Task.Delay(500);
        var names = await app.Page.EvaluateAsync<string[]>("""
            (() => {
                const line = document.querySelector('.drop-line').getBoundingClientRect();
                const at = line.top + line.height / 2;
                const rows = [...document.querySelectorAll('.list .row')];
                const next = rows.findIndex(row => row.getBoundingClientRect().top >= at - 3);
                return [rows[next - 1], rows[next]].map(row => row.querySelector('.row-title span').textContent.trim());
            })()
            """);
        await PointerAsync(app, "UP", x, y);
        return (names[0], names[1]);
    }

    private static Task WaitForNeighboursAsync(AppSession app, string station, string before, string after) =>
        app.Page.WaitAsync($$"""
            (() => {
                const names = [...document.querySelectorAll('.list .row .row-title span')].map(e => e.textContent.trim());
                const at = names.indexOf({{JsonSerializer.Serialize(station)}});
                return at > 0 && names[at - 1] === {{JsonSerializer.Serialize(before)}} && names[at + 1] === {{JsonSerializer.Serialize(after)}};
            })()
            """, what: $"{station} between {before} and {after}");

    private static async Task ScrollToEndAsync(AppSession app)
    {
        await app.Page.EvaluateAsync("document.querySelector('.main').scrollTop = 1000000");
        await app.Page.WaitAsync($"{Row($"Long {Long:000}")}", what: "the last row");
    }

    private static Task<bool> IsInViewAsync(AppSession app, string selector) =>
        app.Page.EvaluateAsync<bool>($$"""
            (() => {
                const box = document.querySelector({{JsonSerializer.Serialize(selector)}}).getBoundingClientRect();
                const main = document.querySelector('.main').getBoundingClientRect();
                return box.height > 0 && box.top >= main.top - 1 && box.bottom <= main.bottom + 1;
            })()
            """);

    // Wholly between the bar and the bottom of the list.
    private static Task WaitForRowInViewAsync(AppSession app, string name) =>
        app.Page.WaitAsync($$"""
            (() => {
                const row = {{Row(name)}};
                if (!row) return false;
                const box = row.getBoundingClientRect();
                const bar = document.querySelector('.order-bar').getBoundingClientRect();
                const main = document.querySelector('.main').getBoundingClientRect();
                return box.top >= bar.bottom - 1 && box.bottom <= main.bottom + 1;
            })()
            """, what: $"{name}'s row in view");
}
