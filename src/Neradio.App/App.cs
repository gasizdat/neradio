using Microsoft.AspNetCore.Components.WebView.Maui;
using Neradio.UI;

namespace Neradio.App;

public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var root = new RootComponent { Selector = "#app", ComponentType = typeof(Main) };
        // Black, also before the page loads, so an OLED screen stays off behind it.
        var webView = new BlazorWebView { HostPage = "wwwroot/index.html", BackgroundColor = Colors.Black };
        webView.RootComponents.Add(root);
        var page = new ContentPage { Content = webView, BackgroundColor = Colors.Black };
        return new Window(page) { Title = "Neradio" };
    }
}
