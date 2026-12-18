using System.Text.Json;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// Music under prompts is Android's, as only the phone lowers the station for another app's prompt.
public sealed class PromptVolumeTests
{
    [Fact]
    public async Task ChoicesFitOnThePhoneAndAreKeptAcrossARestart()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await app.UseLayoutAsync(desktop: false);
        await app.GoToAsync("settings");
        await app.WaitForAsync(".prompts .chip");

        var problems = await app.Page.EvaluateAsync<string[]>("""
            (() => {
                const chips = [...document.querySelectorAll('.prompts .chip')];
                const problems = chips
                    .filter(chip => chip.getBoundingClientRect().right > innerWidth + 0.5 || chip.scrollWidth > chip.clientWidth + 0.5)
                    .map(chip => chip.textContent + ': cut off');
                if (document.querySelector('.main').scrollWidth > document.querySelector('.main').clientWidth + 0.5) problems.push('the page scrolls sideways');
                return problems;
            })()
            """);
        Assert.Empty(problems);
        await app.ScreenshotAsync("settings-prompts-phone");

        await app.ClickAsync(".prompts .chip", "Silent");
        await app.WaitForAsync(".prompts .chip[aria-pressed=true]", "Silent");
        var settings = await app.ReadDataAsync("settings.json");
        using var json = JsonDocument.Parse(settings!);
        Assert.Equal(0, json.RootElement.GetProperty("promptVolume").GetSingle());

        await app.RestartAsync();
        await app.GoToAsync("settings");
        await app.WaitForAsync(".prompts .chip[aria-pressed=true]", "Silent");
    }

    [Fact]
    public async Task NotOnWindows()
    {
        await using var app = await AppSession.StartAsync(Platform.Windows);
        await app.GoToAsync("settings");
        await app.WaitForAsync("[role=switch]");

        Assert.False(await app.IsShownAsync(".prompts"), "Settings shows Music under prompts on Windows.");
    }
}
