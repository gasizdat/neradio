using System.Text.Json;

namespace Neradio.App.Tests.Harness;

// What the system's media controls show for the app.
internal sealed record MediaInfo(string? Title, string? Artist, bool HasPicture);

// The built debug app, started on a data folder and a station list of the test's own, and driven
// through its WebView's DevTools.
internal abstract class AppSession : IAsyncDisposable
{
    // The first shown element that the selector matches, and whose text ends with the given one or
    // whose label is it.
    private const string Find = """
        ((selector, text) => [...document.querySelectorAll(selector)].find(e =>
            e.getClientRects().length > 0 &&
            (text === null || e.textContent.trim().endsWith(text) || e.getAttribute('aria-label') === text)))
        """;

    public Cdp Page { get; private set; } = null!;
    public AppLog Log { get; } = new();
    public Ear Ear { get; } = new();
    public abstract Platform Platform { get; }

    // With the files of the data folder to start with, by their names in it, such as "library.json".
    // Unless it checks for the catalog, the app has just checked for it, so it lists the test's own
    // station list and doesn't download the catalog from GitHub.
    public static async Task<AppSession> StartAsync(Platform platform, IReadOnlyDictionary<string, byte[]>? data = null, bool checksCatalog = false)
    {
        AppTarget.SkipUnlessAsked(platform);
        AppSession app = platform == Platform.Windows ? new WindowsApp() : await PhoneApp.CreateAsync();
        try
        {
            var stations = TestStations.List(TestStreams.Shared);
            var files = new Dictionary<string, byte[]>(data ?? new Dictionary<string, byte[]>());
            if (!checksCatalog)
                files.TryAdd("catalog.state.json", JustChecked());
            await app.SeedAsync(stations, files);
            await app.StartAsync();
            return app;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    public async Task RestartAsync()
    {
        await StopAsync();
        await StartAsync();
    }

    public abstract Task<byte[]?> ReadDataAsync(string name);

    public abstract Task<string[]> ListDataAsync(string folder);

    // The desktop layout, or the phone's: a window wider or narrower than 850 px on Windows, and
    // landscape or portrait on the phone.
    public abstract Task UseLayoutAsync(bool desktop);

    // The PNG of the screen as it shows, a pixel to each device pixel. The page's viewport must be all
    // of it, as the window's is on Windows and the WebView's is on a phone that draws edge to edge. The
    // phone's own: in landscape on the A73 its WebView's DevTools capture drew the player bar elsewhere
    // and smaller than the screen shows it.
    public abstract Task<byte[]> ScreenAsync();

    // The app out of sight, as a minimized window or the phone's home screen leaves it.
    public abstract Task HideAsync();

    // The app in sight but not in front: another window has the focus, or the phone's notification
    // shade is pulled down over it.
    public abstract Task UnfocusAsync();

    // The app in front again, after either.
    public abstract Task ReturnAsync();

    public abstract Task<MediaInfo?> MediaControlsAsync();

    // Whether the media controls show the app as playing, so their button and a headset's pause it.
    public abstract Task<bool> MediaControlsShowPlayingAsync();

    // The media controls' play/pause, as a press on Windows' flyout or a headset's one button on the phone.
    public abstract Task PressPlayPauseAsync();

    // Presses the open sheet's "Choose image…" and picks the picture, as a file of that name.
    public abstract Task ChooseImageAsync(string fileName, byte[] picture);

    // Presses the open sheet's "Choose a file" and picks the list, as a file of that name.
    public abstract Task ChooseListAsync(string fileName, byte[] list);

    // Presses the group page's "Export", saves it as a new file of the name the app suggests, which is
    // given, and reads back what was saved.
    public abstract Task<byte[]> ExportAsync(string fileName);

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        await CleanUpAsync();
    }

    public async Task ClickAsync(string selector, string? text = null)
    {
        await WaitForAsync(selector, text);
        await Page.EvaluateAsync($"{Find}({Js(selector)}, {Js(text)}).click()");
    }

    public async Task TypeAsync(string selector, string value)
    {
        await WaitForAsync(selector);
        await Page.EvaluateAsync($$"""
            (() => {
                const input = {{Find}}({{Js(selector)}}, null);
                input.value = {{Js(value)}};
                input.dispatchEvent(new Event('input', { bubbles: true }));
                input.dispatchEvent(new Event('change', { bubbles: true }));
            })()
            """);
    }

    // Browse draws only the rows on screen and near it, so this scrolls the list, half a screen at a
    // time and round to the top again, until the station's row is drawn, then puts it mid-screen.
    public Task ShowRowAsync(string station) =>
        Page.WaitAsync($$"""
            (() => {
                const row = [...document.querySelectorAll('.row')].find(row => row.getClientRects().length > 0 && row.querySelector('.row-title span').textContent.trim() === {{Js(station)}});
                if (row) {
                    row.scrollIntoView({ block: 'center' });
                    return true;
                }
                const main = document.querySelector('.main');
                const atEnd = main.scrollTop + main.clientHeight >= main.scrollHeight - 1;
                main.scrollTop = atEnd ? 0 : main.scrollTop + main.clientHeight / 2;
                return false;
            })()
            """, what: $"{station}'s row");

    // In the shown row of the station of that name, as Browse and a group's page list them.
    public async Task ClickInRowAsync(string station, string selector)
    {
        await ShowRowAsync(station);
        var find = $"[...document.querySelectorAll('.row')].find(row => row.getClientRects().length > 0 && row.querySelector('.row-title span').textContent.trim() === {Js(station)})?.querySelector({Js(selector)})";
        await Page.WaitAsync(find, what: $"{selector} in {station}'s row");
        await Page.EvaluateAsync($"{find}.click()");
    }

    // The names of the stations in the shown list.
    public Task<string[]> RowsAsync() =>
        Page.EvaluateAsync<string[]>("[...document.querySelectorAll('.row')].filter(row => row.getClientRects().length > 0).map(row => row.querySelector('.row-title span').textContent.trim())");

    public Task WaitForAsync(string selector, string? text = null) =>
        Page.WaitAsync($"{Find}({Js(selector)}, {Js(text)})", what: $"{selector} {text}");

    public Task WaitGoneAsync(string selector, string? text = null) =>
        Page.WaitAsync($"!{Find}({Js(selector)}, {Js(text)})", what: $"{selector} {text} to go");

    public Task<bool> IsShownAsync(string selector, string? text = null) =>
        Page.EvaluateAsync<bool>($"!!{Find}({Js(selector)}, {Js(text)})");

    // Windows' session follows the app's a moment later, and a logo comes from the network.
    // Null once they show nothing of the app's.
    public Task WaitForMediaControlsAsync(MediaInfo? expected) => ReadUntilAsync(MediaControlsAsync, expected);

    // The text of each shown element the selector matches.
    public Task<string[]> TextsAsync(string selector) =>
        Page.EvaluateAsync<string[]>($"[...document.querySelectorAll({Js(selector)})].filter(e => e.getClientRects().length > 0).map(e => e.textContent.trim())");

    // As the address names it: "" for Browse, "groups/favorites" for Favorites.
    public Task<string> RouteAsync() => Page.EvaluateAsync<string>("location.pathname.substring(1)");

    // For a test's own steps, not for the ones it checks.
    public async Task GoToAsync(string route)
    {
        await Page.EvaluateAsync($"Blazor.navigateTo({Js(route)})");
        await Page.WaitAsync($"location.pathname === {Js("/" + route)}");
    }

    public async Task ScreenshotAsync(string name)
    {
        var path = Path.Combine(AppTarget.Screenshots, Platform.ToString(), name + ".png");
        await Page.ScreenshotAsync(path);
    }

    protected static string Js(string? value) => JsonSerializer.Serialize(value);

    // An hour back: the app takes a check time ahead of its own clock for none, and the phone's clock
    // may be behind the PC's. A day is far longer than a run.
    private static byte[] JustChecked()
    {
        var checkedAt = DateTimeOffset.UtcNow - TimeSpan.FromHours(1);
        return JsonSerializer.SerializeToUtf8Bytes(new { etag = (string?)null, @checked = checkedAt });
    }

    // Every 250 ms, for up to 15 s.
    protected static async Task ReadUntilAsync<T>(Func<Task<T>> read, T expected)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(15);
        var shown = await read();
        while (!EqualityComparer<T>.Default.Equals(shown, expected) && DateTime.UtcNow < deadline)
        {
            await Task.Delay(250);
            shown = await read();
        }
        Assert.Equal(expected, shown);
    }

    protected abstract Task SeedAsync(byte[] stations, IReadOnlyDictionary<string, byte[]> data);

    // Starts the app and sets Page once Browse shows its stations.
    protected abstract Task StartAsync();

    protected abstract Task StopAsync();

    protected abstract Task CleanUpAsync();

    // Before the app stops, which a start that failed may have left with no page.
    protected async Task ClosePageAsync()
    {
        if (Page is { } page)
            await page.DisposeAsync();
        Page = null!;
    }

    protected async Task OpenAsync(Cdp page)
    {
        Page = page;
        await Page.WaitAsync("document.querySelector('.list .row')", TimeSpan.FromSeconds(30), "Browse's stations");
    }
}
