using Microsoft.AspNetCore.Components.WebView.Maui;
using Microsoft.JSInterop;

namespace Neradio.App;

// The app's page draws the SVG logos for the system media controls, as neither platform's own decoder
// reads SVG.
public sealed class PageDrawing
{
    // Far more than a logo needs. Any file the platform's decoder can't read comes here, and it crosses
    // to the page as a string several times its size.
    private const int MaxSvgSize = 4 * 1024 * 1024;

    // A page that's gone never answers.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // The current one: Android may end the page in the background, and the app then makes a new one.
    public BlazorWebView? WebView { private get; set; }

    // Null for a file that can't be drawn, and when there's no page to draw it.
    public async Task<byte[]?> SvgToPngAsync(byte[] svg)
    {
        if (WebView is not { } webView || svg.Length > MaxSvgSize)
            return null;
        var data = Convert.ToBase64String(svg);
        var url = $"data:image/svg+xml;base64,{data}";
        using var timeout = new CancellationTokenSource(Timeout);
        var token = timeout.Token;
        // Stays so when no page runs, as the call below isn't made then.
        var drawing = Task.FromResult<string?>(null);
        await webView.TryDispatchAsync(services =>
        {
            var page = services.GetRequiredService<IJSRuntime>();
            var call = page.InvokeAsync<string?>("neradio.drawSvg", token, url);
            drawing = call.AsTask();
        }).ConfigureAwait(false);
        try
        {
            var png = await drawing.ConfigureAwait(false);
            return png is null ? null : Convert.FromBase64String(png);
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }
}
