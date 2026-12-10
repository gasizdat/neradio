using Bunit;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class SettingsPageTests : ScreenContext
{
    // Settings screen

    [Fact]
    public void OpenSettings()
    {
        var settings = Render<SettingsPage>();

        var crossfade = settings.Find(".switch");
        Assert.Contains("Crossfade between stations", crossfade.TextContent);
        Assert.Contains("The station playing fades into the next one over 2 seconds.", crossfade.TextContent);
        Assert.Equal("switch", crossfade.QuerySelector("input")!.GetAttribute("role"));
        Assert.True(crossfade.QuerySelector("input")!.HasAttribute("checked"));
    }

    [Fact]
    public void CreditShown()
    {
        var settings = Render<SettingsPage>();

        var credit = settings.Find(".credit");
        Assert.Contains("IPRD, the International Public Radio Directory, under the MIT license", credit.TextContent);
        Assert.Equal("https://github.com/gasizdat/neradio-catalog", credit.QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    public void OpensAtTheTop()
    {
        var settings = Render<SettingsPage>();

        settings.WaitForAssertion(() => JSInterop.VerifyInvoke("neradio.scrollToTop"));
    }

    // Crossfade setting

    [Fact]
    public void TurnedOff()
    {
        var settings = Render<SettingsPage>();

        settings.Find(".switch input").Change(false);

        Assert.False(Settings.Crossfade);
        Assert.False(new Core.Settings(Folder).Crossfade);
        Assert.False(settings.Find(".switch input").HasAttribute("checked"));
    }

    // A setting that can't be saved

    [Fact]
    public void DiskFull()
    {
        var app = RenderApp("settings");
        Folder.FailWritesTo = "settings.json";

        app.WaitForElement(".switch input").Change(false);

        Assert.True(Settings.Crossfade);
        app.WaitForAssertion(() => Assert.True(app.Find(".switch input").HasAttribute("checked")));
        Assert.Equal("The change couldn't be saved.", app.Find(".toast").TextContent);
    }
}
