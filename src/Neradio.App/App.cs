using Microsoft.AspNetCore.Components.WebView.Maui;
using Neradio.UI;

namespace Neradio.App;

public sealed class App : Application
{
    private readonly ContentPage _page = new() { BackgroundColor = Colors.Black };

    protected override Window CreateWindow(IActivationState? activationState)
    {
        _page.Content = NewWebView();
        return new Window(_page) { Title = "Neradio" };
    }

#if DEBUG && ANDROID
    // Ends the WebView's renderer as Android does, for the hand check: loading chrome://kill does it.
    internal void KillRendererIn(TimeSpan delay) =>
        _page.Dispatcher.DispatchDelayed(delay, () =>
        {
            var webView = (Android.Webkit.WebView)_page.Content.Handler!.PlatformView!;
            webView.LoadUrl("chrome://kill");
        });
#endif

    private BlazorWebView NewWebView()
    {
        var root = new RootComponent { Selector = "#app", ComponentType = typeof(Main) };
        // Black, also before the page loads, so an OLED screen stays off behind it.
        var webView = new BlazorWebView { HostPage = "wwwroot/index.html", BackgroundColor = Colors.Black };
        webView.RootComponents.Add(root);
#if ANDROID
        webView.HandlerChanged += (_, _) => KeepAppWhenRendererGoes(webView);
#endif
        return webView;
    }

#if ANDROID
    // A new BlazorWebView starts a new renderer, and its screens read the player as it is now.
    private void KeepAppWhenRendererGoes(BlazorWebView webView)
    {
        if (webView.Handler?.PlatformView is not Android.Webkit.WebView platform)
            return;
        var maui = platform.WebViewClient;
        var client = new RendererGoneClient(maui, () => _page.Dispatcher.Dispatch(() => _page.Content = NewWebView()));
        platform.SetWebViewClient(client);
    }
#endif
}
