using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// Browse's compact search bar, in both layouts. The drop-down draws the head's controls again, and the
// head's keep their place off screen, so its controls are found inside it.
public sealed class BrowseToolbarTests
{
    private const string Compact = "!!document.querySelector('.filters-btn')";
    private const string Open = "!!document.querySelector('.filters-panel')";
    private const string ScrollTop = "document.querySelector('.main').scrollTop";

    // The first row of the list just under the bar, by its name.
    private const string FirstRowUnderTheBar = """
        (() => {
            const bar = document.querySelector('.search-bar').getBoundingClientRect();
            const row = document.querySelector('.list .row');
            return Math.abs(row.getBoundingClientRect().top - bar.bottom) < 1.5 ? row.querySelector('.row-title span').textContent.trim() : null;
        })()
        """;

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SearchFieldPinsAndSearchesFromTheFirstMatch(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        foreach (var desktop in new[] { false, true })
        {
            var layout = desktop ? "desktop" : "phone";
            await app.UseLayoutAsync(desktop);
            await ScrollToAsync(app, 0);
            await Task.Delay(300, TestContext.Current.CancellationToken);
            Assert.False(await app.Page.EvaluateAsync<bool>(Compact), $"{layout}: a drop-down button at the top");
            Assert.True(await app.IsShownAsync(".catalog-notice"), $"{layout}: no notice at the top");
            await app.ScreenshotAsync($"browse-toolbar-top-{layout}");

            await ScrollToAsync(app, 600);
            await app.Page.WaitAsync(Compact, what: $"{layout}: the compact bar");
            await app.TypeAsync("input[type=search]", "station");
            await app.Page.WaitAsync($"{FirstRowUnderTheBar} === 'Station 03'", what: $"{layout}: Station 03 under the bar");
            var pinned = await app.Page.EvaluateAsync<bool>("""
                (() => {
                    const main = document.querySelector('.main').getBoundingClientRect();
                    const bar = document.querySelector('.search-bar').getBoundingClientRect();
                    const field = document.querySelector('.search input');
                    const covering = document.elementFromPoint(bar.left + 4, bar.top + bar.height / 2);
                    return Math.abs(bar.top - main.top) < 1 && field.value === 'station' && !!covering.closest('.search-bar');
                })()
                """);
            Assert.True(pinned, $"{layout}: the bar isn't pinned above the rows with its text");
            await app.ScreenshotAsync($"browse-toolbar-compact-{layout}");

            await app.TypeAsync("input[type=search]", "refused");
            await app.Page.WaitAsync($"{ScrollTop} === 0 && !{Compact}", what: $"{layout}: the full head for few matches");

            await app.TypeAsync("input[type=search]", "tone");
            await app.WaitForAsync(".row-title span", "Tone One");
            await Task.Delay(300, TestContext.Current.CancellationToken);
            Assert.Equal(0, await app.Page.EvaluateAsync<double>(ScrollTop));
            await app.TypeAsync("input[type=search]", "");
        }
    }

    // Real presses, as the browser scrolls to a field that's typed in, which a value set by a script doesn't make
    // it do. The phone's keyboard opens over the page's lower part.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task TypingInThePinnedFieldDoesntScrollTheList(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        foreach (var desktop in new[] { false, true })
        {
            var layout = desktop ? "desktop" : "phone";
            await app.UseLayoutAsync(desktop);
            await ScrollToAsync(app, 1000);
            await app.Page.WaitAsync(Compact, what: $"{layout}: the compact bar");

            var field = await CentreAsync(app, ".search input");
            await PressAsync(app, platform, field);
            await app.Page.WaitAsync("document.activeElement?.matches('.search input')", what: $"{layout}: the field focused");
            if (platform == Platform.Phone)
                await app.Page.WaitAsync("visualViewport.height < innerHeight - 100", what: $"{layout}: the keyboard");
            await Task.Delay(500, TestContext.Current.CancellationToken);
            Assert.Equal(1000, await app.Page.EvaluateAsync<double>(ScrollTop), 1.0);

            foreach (var letter in "station")
            {
                await PressLetterAsync(app, letter);
                await Task.Delay(300, TestContext.Current.CancellationToken);
                Assert.Equal("Station 03", await app.Page.EvaluateAsync<string?>(FirstRowUnderTheBar));
            }

            await PressTabAsync(app);
            await app.Page.WaitAsync("document.activeElement?.matches('.filters-btn')", what: $"{layout}: the drop-down button focused");
            await Task.Delay(300, TestContext.Current.CancellationToken);
            Assert.Equal("Station 03", await app.Page.EvaluateAsync<string?>(FirstRowUnderTheBar));

            await app.TypeAsync("input[type=search]", "");
            await app.Page.EvaluateAsync("document.activeElement.blur()");
            if (platform == Platform.Phone)
                await app.Page.WaitAsync("visualViewport.height > innerHeight - 100", what: $"{layout}: the keyboard gone");
        }
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task FocusedRowIsntUnderTheBar(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await ScrollToAsync(app, 1000);
        await app.Page.WaitAsync(Compact, what: "the compact bar");
        const string underTheBar = "document.activeElement.getBoundingClientRect().top < document.querySelector('.search-bar').getBoundingClientRect().bottom - 1";

        await app.Page.EvaluateAsync("""
            (() => {
                const bar = document.querySelector('.search-bar').getBoundingClientRect();
                window.covered = [...document.querySelectorAll('.list .star')].findLast(star => star.getBoundingClientRect().top < bar.bottom - 8);
                covered.focus({ preventScroll: true });
            })()
            """);
        Assert.True(await app.Page.EvaluateAsync<bool>(underTheBar));
        await app.Page.EvaluateAsync("covered.blur(); covered.focus()");

        await app.Page.WaitAsync($"document.activeElement === covered && !({underTheBar})", what: "the focused row below the bar");
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task FiltersDropDown(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        foreach (var desktop in new[] { false, true })
        {
            var layout = desktop ? "desktop" : "phone";
            await app.UseLayoutAsync(desktop);
            await ScrollToAsync(app, 600);
            await app.Page.WaitAsync(Compact, what: $"{layout}: the compact bar");
            var top = await app.Page.EvaluateAsync<double>(ScrollTop);

            await app.ClickAsync(".filters-btn");
            await app.Page.WaitAsync(Open);
            Assert.Equal(top, await app.Page.EvaluateAsync<double>(ScrollTop));
            Assert.False(await app.IsShownAsync(".search-bar .catalog-notice"));
            await app.ScreenshotAsync($"browse-toolbar-dropdown-{layout}");

            await app.ClickAsync(".filters-panel .chip", "ambient");
            await app.Page.WaitAsync($"{FirstRowUnderTheBar} === 'Tone One'", what: $"{layout}: ambient from its first station");
            Assert.True(await app.Page.EvaluateAsync<bool>(Open), $"{layout}: a chip closed the drop-down");
            await app.WaitForAsync(".filters-btn .dot");

            // Space on a chip, which a key aimed at a button doesn't scroll the list with.
            await app.Page.EvaluateAsync("[...document.querySelectorAll('.filters-panel .chip')].find(chip => chip.textContent === 'news').focus()");
            await PressSpaceAsync(app);
            await app.Page.WaitAsync($"{FirstRowUnderTheBar} === 'Station 03'", what: $"{layout}: news from its first station");
            Assert.True(await app.Page.EvaluateAsync<bool>(Open), $"{layout}: Space on a chip closed the drop-down");

            var list = await app.Page.EvaluateAsync<double[]>("""
                (() => {
                    const main = document.querySelector('.main').getBoundingClientRect();
                    const panel = document.querySelector('.filters-panel').getBoundingClientRect();
                    return [main.left + main.width / 2, (panel.bottom + main.bottom) / 2];
                })()
                """);
            await ScrollOverAsync(app, platform, list);
            await app.WaitGoneAsync(".filters-panel");
            Assert.True(await app.Page.EvaluateAsync<bool>(Compact));
            // A scroll within 300 ms of the user's input counts as theirs, and no one opens the drop-down
            // and chooses in it as fast.
            await Task.Delay(400, TestContext.Current.CancellationToken);

            await app.ClickAsync(".filters-btn");
            await app.ClickAsync(".filters-panel .chip", "All");
            await app.WaitGoneAsync(".filters-btn .dot");
            await app.ClickAsync(".filters-panel .segment", "Name");
            await app.WaitForAsync(".filters-btn .dot");
            await app.ClickAsync(".filters-panel .segment", "All");
            await app.WaitGoneAsync(".filters-btn .dot");

            await app.ClickAsync(".filters-btn", "Filters");
            await app.WaitGoneAsync(".filters-panel");

            await app.ClickAsync(".filters-btn");
            await app.ClickAsync(".filters-panel .chip", "jazz");
            await app.Page.WaitAsync($"{ScrollTop} === 0 && !{Compact} && !{Open}", what: $"{layout}: the full head for jazz");
            await app.WaitForAsync(".browse > .chips .chip[aria-pressed=true]", "jazz");
            Assert.True(await app.IsShownAsync(".catalog-notice"), $"{layout}: no notice back at the top");
            await app.ClickAsync(".browse > .chips .chip", "All");
        }
    }

    // A scroll that starts on the bar, or a key aimed at a row's button, scrolls the list too: the list
    // never moves under the open drop-down.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ScrollingOverTheOpenDropDown(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        foreach (var desktop in new[] { false, true })
        {
            var layout = desktop ? "desktop" : "phone";
            await app.UseLayoutAsync(desktop);
            await ScrollToAsync(app, 600);
            await app.Page.WaitAsync(Compact, what: $"{layout}: the compact bar");
            await OpenAsync(app);
            var top = await app.Page.EvaluateAsync<double>(ScrollTop);

            var segments = await CentreAsync(app, ".filters-panel .segmented");
            await ScrollOverAsync(app, platform, segments);
            await Task.Delay(500, TestContext.Current.CancellationToken);
            var isOpen = await app.Page.EvaluateAsync<bool>(Open);
            var after = await app.Page.EvaluateAsync<double>(ScrollTop);
            Assert.True(!isOpen || after == top, $"{layout}: the list moved under the drop-down");

            await OpenAsync(app);
            var field = await CentreAsync(app, ".search input");
            await ScrollOverAsync(app, platform, field);
            await app.WaitGoneAsync(".filters-panel");

            await OpenAsync(app);
            await app.Page.EvaluateAsync("document.querySelector('.list .star').focus({ preventScroll: true })");
            await PressPageDownAsync(app);
            await app.WaitGoneAsync(".filters-panel");
        }
    }

    // The head's end moves as the catalog notice goes or the chips wrap anew, with no scroll.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task CompactFollowsTheHeadsHeight(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await ScrollToAsync(app, 600);
        await app.Page.WaitAsync(Compact);
        var top = await app.Page.EvaluateAsync<double>(ScrollTop);

        await app.Page.EvaluateAsync("document.querySelector('.browse > .segmented').style.marginBottom = '2000px'");
        await app.Page.WaitAsync($"!{Compact}", what: "the full head as it grows");
        await app.Page.EvaluateAsync("document.querySelector('.browse > .segmented').style.marginBottom = ''");
        await app.Page.WaitAsync(Compact, what: "the compact bar as the head shrinks");
        Assert.Equal(top, await app.Page.EvaluateAsync<double>(ScrollTop));
    }

    // The phone's chips are one row that scrolls sideways, and a swipe along them isn't a scroll of the
    // list.
    [Fact]
    public async Task SwipingTheDropDownsChipsOnThePhone()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await app.UseLayoutAsync(desktop: false);
        await ScrollToAsync(app, 600);
        await app.Page.WaitAsync(Compact);
        await app.ClickAsync(".filters-btn");
        await app.Page.WaitAsync(Open);

        var chips = await CentreAsync(app, ".filters-panel .chips");
        await TouchScrollAsync(app, chips, xDistance: -150, yDistance: 0);
        await app.ClickAsync(".filters-panel .chip", "news");

        await app.Page.WaitAsync($"{FirstRowUnderTheBar} === 'Station 03'");
        Assert.True(await app.Page.EvaluateAsync<bool>(Open), "a swipe along the chips closed the drop-down");
    }

    // A window too short for the whole head isn't compact at the top, and a drop-down taller than it
    // scrolls on its own.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ShortWindow(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.UseLayoutAsync(desktop: true);
        await ScrollToAsync(app, 0);
        await app.Page.EvaluateAsync("document.querySelector('.main').style.maxHeight = '140px'");
        await app.Page.WaitAsync("document.querySelector('.browse > .chips').getBoundingClientRect().top > document.querySelector('.main').getBoundingClientRect().bottom");
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.False(await app.Page.EvaluateAsync<bool>(Compact), "a drop-down button at the top of a short window");

        await ScrollToAsync(app, 600);
        await app.Page.WaitAsync(Compact);
        await OpenAsync(app);
        var panel = await app.Page.EvaluateAsync<double[]>("""
            (() => {
                const main = document.querySelector('.main').getBoundingClientRect();
                const panel = document.querySelector('.filters-panel');
                return [panel.getBoundingClientRect().bottom - main.bottom, panel.scrollHeight - panel.clientHeight];
            })()
            """);
        Assert.True(panel[0] <= 1, $"the drop-down runs {panel[0]} px past the list's area");
        Assert.True(panel[1] > 0, "the drop-down doesn't need to scroll");

        var top = await app.Page.EvaluateAsync<double>(ScrollTop);
        await WheelAsync(app, ".filters-panel");
        await app.Page.WaitAsync("document.querySelector('.filters-panel').scrollTop > 0", what: "the drop-down scrolled");
        // On past its end, which the list doesn't take up.
        foreach (var _ in Enumerable.Range(0, 3))
            await WheelAsync(app, ".filters-panel");
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.True(await app.Page.EvaluateAsync<bool>(Open), "scrolling the drop-down closed it");
        Assert.Equal(top, await app.Page.EvaluateAsync<double>(ScrollTop));
        await app.Page.EvaluateAsync("document.querySelector('.main').style.maxHeight = ''");
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task CompactAgainBackFromAStationPage(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await ScrollToAsync(app, 600);
        await app.Page.WaitAsync(Compact);

        await app.ClickInRowAsync("Station 20", ".row-link");
        await app.WaitForAsync(".now-name", "Station 20");
        await app.GoToAsync("");

        await app.Page.WaitAsync(Compact, what: "the compact bar back on Browse");
        Assert.True(await app.Page.EvaluateAsync<double>(ScrollTop) > 0);
    }

    private static async Task ScrollToAsync(AppSession app, int top)
    {
        await app.Page.EvaluateAsync($"document.querySelector('.main').scrollTop = {top}");
        await app.Page.WaitAsync($"Math.abs({ScrollTop} - {top}) < 1");
    }

    private static Task<double[]> CentreAsync(AppSession app, string selector) =>
        app.Page.EvaluateAsync<double[]>($"(r => [r.left + r.width / 2, r.top + r.height / 2])(document.querySelector('{selector}').getBoundingClientRect())");

    // A real wheel turn, over the element's centre.
    private static async Task WheelAsync(AppSession app, string over)
    {
        var at = await CentreAsync(app, over);
        await app.Page.SendAsync("Input.dispatchMouseEvent", new { type = "mouseWheel", x = at[0], y = at[1], deltaX = 0, deltaY = 120 });
    }

    // A scroll and a choice that come as fast as this would count the scroll as the user's.
    private static async Task OpenAsync(AppSession app)
    {
        await Task.Delay(400);
        if (!await app.Page.EvaluateAsync<bool>(Open))
            await app.ClickAsync(".filters-btn");
        await app.Page.WaitAsync(Open);
    }

    // As each platform's user scrolls: the wheel on Windows, touch on the phone.
    private static Task ScrollOverAsync(AppSession app, Platform platform, double[] at) =>
        platform switch
        {
            Platform.Windows => app.Page.SendAsync("Input.dispatchMouseEvent", new { type = "mouseWheel", x = at[0], y = at[1], deltaX = 0, deltaY = 120 }),
            _ => TouchScrollAsync(app, at, xDistance: 0, yDistance: -100),
        };

    private static Task TouchScrollAsync(AppSession app, double[] at, int xDistance, int yDistance) =>
        app.Page.SendAsync("Input.synthesizeScrollGesture", new { x = at[0], y = at[1], xDistance, yDistance, gestureSourceType = "touch", speed = 600 });

    private static async Task PressSpaceAsync(AppSession app)
    {
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "keyDown", key = " ", code = "Space", windowsVirtualKeyCode = 32, text = " " });
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "keyUp", key = " ", code = "Space", windowsVirtualKeyCode = 32 });
    }

    // A mouse press on Windows, where a tap that's made up doesn't focus a field, and a tap on the phone,
    // which opens its keyboard.
    private static async Task PressAsync(AppSession app, Platform platform, double[] at)
    {
        if (platform == Platform.Phone)
        {
            await app.Page.SendAsync("Input.synthesizeTapGesture", new { x = at[0], y = at[1] });
            return;
        }
        await app.Page.SendAsync("Input.dispatchMouseEvent", new { type = "mousePressed", x = at[0], y = at[1], button = "left", clickCount = 1 });
        await app.Page.SendAsync("Input.dispatchMouseEvent", new { type = "mouseReleased", x = at[0], y = at[1], button = "left", clickCount = 1 });
    }

    private static async Task PressLetterAsync(AppSession app, char letter)
    {
        var key = letter.ToString();
        var code = (int)char.ToUpperInvariant(letter);
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "keyDown", key, text = key, windowsVirtualKeyCode = code });
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "keyUp", key, windowsVirtualKeyCode = code });
    }

    private static async Task PressTabAsync(AppSession app)
    {
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "rawKeyDown", key = "Tab", code = "Tab", windowsVirtualKeyCode = 9 });
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "keyUp", key = "Tab", code = "Tab", windowsVirtualKeyCode = 9 });
    }

    private static async Task PressPageDownAsync(AppSession app)
    {
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "rawKeyDown", key = "PageDown", code = "PageDown", windowsVirtualKeyCode = 34 });
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "keyUp", key = "PageDown", code = "PageDown", windowsVirtualKeyCode = 34 });
    }
}
