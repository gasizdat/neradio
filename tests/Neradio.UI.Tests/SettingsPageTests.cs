using Bunit;
using Microsoft.Extensions.DependencyInjection;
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

    // Crossfade switch

    // "Crossfade between stations" (playback) holds the rule of a crossfade turned off.
    [Fact]
    public void TurnedOff()
    {
        var settings = Render<SettingsPage>();

        settings.Find(".switch input").Change(false);

        Assert.False(Settings.Crossfade);
        Assert.False(new Core.Settings(Folder).Crossfade);
        Assert.False(settings.Find(".switch input").HasAttribute("checked"));
    }

    // Music under prompts

    [Fact]
    public void PromptVolumeAFifthByDefault()
    {
        var settings = Render<SettingsPage>();

        var prompts = settings.Find(".prompts");
        Assert.Contains("Music under prompts", prompts.TextContent);
        Assert.Contains("It keeps playing, and comes back after.", prompts.TextContent);
        var chips = settings.FindAll(".prompts .chip");
        Assert.Equal(["Not lowered", "Half", "A fifth", "Silent"], chips.Select(chip => chip.TextContent));
        Assert.Equal(["false", "false", "true", "false"], chips.Select(chip => chip.GetAttribute("aria-pressed")));
    }

    [Fact]
    public void ChooseHalf()
    {
        var settings = Render<SettingsPage>();

        settings.Find(".prompts .chip:nth-child(2)").Click();
        Player.Duck(true);

        var pressed = settings.FindAll(".prompts .chip[aria-pressed=true]");
        Assert.Equal("Half", Assert.Single(pressed).TextContent);
        Assert.Equal(0.5f, new Core.Settings(Folder).PromptVolume);
        Assert.Equal(0.5f, Engine.Volume);
    }

    [Fact]
    public void PromptVolumeFromDamagedSettings()
    {
        Settings.SetPromptVolume(0);
        Folder.Put("settings.json", """{"promptVolume": "silent"}""");
        Services.AddSingleton(new Core.Settings(Folder));

        var settings = Render<SettingsPage>();

        var pressed = settings.FindAll(".prompts .chip[aria-pressed=true]");
        Assert.Equal("A fifth", Assert.Single(pressed).TextContent);
    }

    [Fact]
    public void NotOnWindows()
    {
        Services.AddSingleton(new DeviceAudio(LowersForPrompts: false));

        var settings = Render<SettingsPage>();

        Assert.Empty(settings.FindAll(".prompts"));
        Assert.Contains("Crossfade between stations", settings.Find(".switch").TextContent);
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

    [Fact]
    public void PromptVolumeThatCantBeSaved()
    {
        var app = RenderApp("settings");
        Folder.FailWritesTo = "settings.json";

        app.WaitForElement(".prompts .chip:nth-child(4)").Click();
        Player.Duck(true);

        Assert.Equal(0.2f, Settings.PromptVolume);
        Assert.Equal(0.2f, Engine.Volume);
        app.WaitForAssertion(() => Assert.Equal("A fifth", app.Find(".prompts .chip[aria-pressed=true]").TextContent));
        Assert.Equal("The change couldn't be saved.", app.Find(".toast").TextContent);
    }
}
