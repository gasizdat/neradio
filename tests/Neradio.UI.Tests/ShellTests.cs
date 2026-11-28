using Bunit;

namespace Neradio.UI.Tests;

// The layout itself is CSS: these check the parts the media queries switch between.
public sealed class ShellTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");

    public ShellTests()
    {
        StationList = $$"""{"version": 1, "stations": [{"name": "Jazz Lounge", "genres": ["jazz"], "streams": ["{{Stream}}"]}]}""";
    }

    // Desktop layout

    [Fact]
    public void SideBar()
    {
        var app = RenderApp();

        var links = app.FindAll(".side a.nav-item");
        Assert.Equal(["Browse", "Now playing"], links.Select(link => link.TextContent.Trim()));
        Assert.Equal("page", links[0].GetAttribute("aria-current"));
        Assert.Null(links[1].GetAttribute("aria-current"));

        NavigateTo("now");

        app.WaitForAssertion(() => Assert.Equal("page", app.FindAll(".side a.nav-item")[1].GetAttribute("aria-current")));
        Assert.Null(app.FindAll(".side a.nav-item")[0].GetAttribute("aria-current"));
    }

    [Fact]
    public void PlayerBarOnEveryScreen()
    {
        var app = RenderApp();
        Assert.Single(app.FindAll(".player .player-inner"));

        NavigateTo("now");

        app.WaitForAssertion(() => Assert.Equal("Now playing", app.Find(".page-head h1").TextContent));
        Assert.Single(app.FindAll(".player .player-inner"));
    }

    // Phone layout

    [Fact]
    public void OnlyOneTabScreen()
    {
        var app = RenderApp();

        Assert.Empty(app.FindAll(".tabs"));
    }

    [Fact]
    public void MiniPlayerOpensNowPlaying()
    {
        Serve(Stream);
        var app = RenderApp();
        app.WaitForElement(".row button.play-btn").Click();

        Assert.Equal("now", app.Find(".now-mini").GetAttribute("href"));
        NavigateTo("now");

        // The CSS hides the mini-player on Now playing in the phone layout.
        app.WaitForAssertion(() => Assert.Equal("now", app.Find(".app").GetAttribute("data-route")));
        Assert.Equal("Now playing", app.Find(".topbar h1").TextContent);
        Assert.Single(app.FindAll(".topbar button[aria-label='Back']"));
    }

    [Fact]
    public void BrowseHasNoBackButton()
    {
        var app = RenderApp();

        Assert.Empty(app.FindAll(".topbar button[aria-label='Back']"));
        Assert.Equal("browse", app.Find(".app").GetAttribute("data-route"));
    }

    [Fact]
    public void BackFromNowPlaying()
    {
        var app = RenderApp();
        app.WaitForElement("input[type='search']").Input("jazz");
        app.Find(".chip[aria-pressed='false']").Click();
        NavigateTo("now");

        app.WaitForElement(".topbar button[aria-label='Back']").Click();
        // history.back is the WebView's: here it only runs as an interop call.
        JSInterop.VerifyInvoke("history.back");
        NavigateTo("");

        app.WaitForAssertion(() => Assert.Equal("jazz", app.Find("input[type='search']").GetAttribute("value")));
        Assert.Equal("true", app.Find(".chip:not(:first-child)").GetAttribute("aria-pressed"));
    }
}
