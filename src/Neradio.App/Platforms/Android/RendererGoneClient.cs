using Android.Webkit;
using AWebView = Android.Webkit.WebView;

namespace Neradio.App;

// Without an OnRenderProcessGone that returns true, Android kills the app's process along with the
// WebView's renderer, and the station with it. MAUI's own client is internal, so this one passes it
// every call it handles.
internal sealed class RendererGoneClient(WebViewClient maui, Action<bool> gone) : WebViewClient
{
    public override bool ShouldOverrideUrlLoading(AWebView? view, IWebResourceRequest? request) =>
        maui.ShouldOverrideUrlLoading(view, request);

    public override WebResourceResponse? ShouldInterceptRequest(AWebView? view, IWebResourceRequest? request) =>
        maui.ShouldInterceptRequest(view, request);

    public override void OnPageFinished(AWebView? view, string? url) => maui.OnPageFinished(view, url);

    public override void DoUpdateVisitedHistory(AWebView? view, string? url, bool isReload) =>
        maui.DoUpdateVisitedHistory(view, url, isReload);

    public override bool OnRenderProcessGone(AWebView? view, RenderProcessGoneDetail? detail)
    {
        // False when Android ended it, as it does to free memory.
        var didCrash = detail?.DidCrash() ?? false;
        gone(didCrash);
        return true;
    }
}
