using Microsoft.AspNetCore.Components.WebView.Maui;
using Neradio.Core.Stations;
using Neradio.UI;

namespace Neradio.App;

public sealed class App : Application
{
    // Far more than a logo needs.
    private const int MaxListLogoSize = 4 * 1024 * 1024;
#if ANDROID
    // A renderer that crashes as it loads the screens would otherwise be made again for ever.
    // Android ending one in the background doesn't count.
    private const int MaxCrashRebuilds = 3;

    private int _crashRebuilds;
#endif
    private readonly HttpClient _http;

    public App(HttpClient http, UserLibrary library, CatalogUpdater updater)
    {
        _http = http;
        // Not awaited, so the check never delays the start or playback; on the thread pool, as reading
        // the stored catalog parses megabytes.
        _ = Task.Run(() => UpdateCatalogAsync(library, updater));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var page = new ContentPage { BackgroundColor = Colors.Black };
        var window = new Window(page) { Title = "Neradio" };
        page.Content = NewWebView(window);
        return window;
    }

#if DEBUG && ANDROID
    // Ends the WebView's renderer as Android does, for the hand check: loading chrome://kill does it.
    internal void KillRendererIn(TimeSpan delay)
    {
        var page = Windows[0].Page!;
        page.Dispatcher.DispatchDelayed(delay, () =>
        {
            var webView = (Android.Webkit.WebView)((ContentPage)page).Content.Handler!.PlatformView!;
            webView.LoadUrl("chrome://kill");
        });
    }
#endif

    // The library is changed only on the UI's thread.
    private static async Task UpdateCatalogAsync(UserLibrary library, CatalogUpdater updater)
    {
        await library.GetStationsAsync().ConfigureAwait(false);
        var catalog = await updater.UpdateAsync(CancellationToken.None).ConfigureAwait(false);
        if (catalog is not null)
            await MainThread.InvokeOnMainThreadAsync(() => library.TakeInCatalog(catalog)).ConfigureAwait(false);
    }

    private BlazorWebView NewWebView(Window window)
    {
        var root = new RootComponent { Selector = "#app", ComponentType = typeof(Main) };
        // Black, also before the page loads, so an OLED screen stays off behind it.
        var webView = new BlazorWebView { HostPage = "wwwroot/index.html", BackgroundColor = Colors.Black };
        webView.RootComponents.Add(root);
        webView.WebResourceRequested += ServeListLogo;
#if ANDROID
        webView.HandlerChanged += (_, _) => KeepAppWhenRendererGoes(window, webView);
#endif
        return webView;
    }

    // The status is sent before the logo comes, so one that can't be loaded comes empty, and the page
    // shows the initials.
    private void ServeListLogo(object? sender, WebViewWebResourceRequestedEventArgs e)
    {
        if (PictureUrls.ListLogoAskedFor(e.Uri) is not { } logo)
            return;
        e.Handled = true;
        var type = PictureUrls.ListLogoType(logo);
        var headers = type is null ? null : new Dictionary<string, string> { ["Content-Type"] = type };
        var content = LoadAsync(logo);
        e.SetResponse(200, "OK", headers, content);
    }

    // A list can name a station's stream as its logo, which never ends. The client's timeout covers only
    // the answer's headers here, so it's set for the whole of it.
    private async Task<Stream?> LoadAsync(Uri logo)
    {
        try
        {
            using var timeout = new CancellationTokenSource(_http.Timeout);
            var token = timeout.Token;
            using var response = await _http.GetAsync(logo, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return null;
            await response.Content.LoadIntoBufferAsync(MaxListLogoSize, token).ConfigureAwait(false);
            var bytes = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
            return new MemoryStream(bytes);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

#if ANDROID
    private void KeepAppWhenRendererGoes(Window window, BlazorWebView webView)
    {
        if (webView.Handler?.PlatformView is not Android.Webkit.WebView platform)
            return;
        var maui = platform.WebViewClient;
        void Gone(bool didCrash) => window.Dispatcher.Dispatch(() => RebuildWhenShown(window, didCrash));
        var client = new RendererGoneClient(maui, Gone);
        platform.SetWebViewClient(client);
    }

    // Android's advice: a renderer ended in the background is made again once the app shows, or the
    // new one is the first thing ended again.
    private void RebuildWhenShown(Window window, bool didCrash)
    {
        if (didCrash && ++_crashRebuilds > MaxCrashRebuilds)
            return;
        if (IsShown())
        {
            Rebuild(window);
            return;
        }
        void OnActivated(object? sender, EventArgs e)
        {
            window.Activated -= OnActivated;
            Rebuild(window);
        }
        window.Activated += OnActivated;
    }

    // A new BlazorWebView starts a new renderer, and its screens read the player as it is now. MAUI
    // doesn't disconnect a view taken off a page, so the old screens would stay subscribed to the
    // player, and the old WebView in memory.
    private void Rebuild(Window window)
    {
        var page = (ContentPage)window.Page!;
        page.Content.Handler?.DisconnectHandler();
        page.Content = NewWebView(window);
    }

    private static bool IsShown()
    {
        if (Platform.CurrentActivity is not AndroidX.Lifecycle.ILifecycleOwner activity)
            return false;
        var state = activity.Lifecycle.CurrentState;
        return state.IsAtLeast(AndroidX.Lifecycle.Lifecycle.State.Resumed!);
    }
#endif
}
