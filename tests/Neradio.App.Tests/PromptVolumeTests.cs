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

    // The tone peaks at 0.5. The phone's log comes seconds late, so the levels are read once it has
    // caught up, and the tone's loop seam reads as silence for a moment.
    [Theory]
    [InlineData("Not lowered", 0.5f)]
    [InlineData("Half", 0.25f)]
    [InlineData("A fifth", 0.1f)]
    [InlineData("Silent", 0f)]
    public async Task PromptLowersTheStationToTheChoiceAndBack(string choice, float lowered)
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await app.GoToAsync("settings");
        await app.ClickAsync(".prompts .chip", choice);
        await app.WaitForAsync(".prompts .chip[aria-pressed=true]", choice);
        await app.GoToAsync("");
        await app.ClickInRowAsync(TestStations.First, "[aria-label='Play Tone One']");
        await app.Ear.WaitForSoundAsync();
        await Task.Delay(3000, TestContext.Current.CancellationToken);
        var from = DateTime.UtcNow;
        await Task.Delay(2000, TestContext.Current.CancellationToken);

        await ((PhoneApp)app).PromptAsync();

        await Task.Delay(6000, TestContext.Current.CancellationToken);
        float[] expected = lowered == 0.5f ? [0.5f] : [0.5f, lowered, 0.5f];
        Assert.Equal(expected, Held(app.Ear, from, DateTime.UtcNow));
    }

    [Fact]
    public async Task NotOnWindows()
    {
        await using var app = await AppSession.StartAsync(Platform.Windows);
        await app.GoToAsync("settings");
        await app.WaitForAsync("[role=switch]");

        Assert.False(await app.IsShownAsync(".prompts"), "Settings shows Music under prompts on Windows.");
    }

    // The levels heard for longer than a loop seam or a passing step, each once until it changes.
    private static float[] Held(Ear ear, DateTime from, DateTime to)
    {
        var levels = ear.Between(from, to).Prepend((At: from, Level: ear.LevelAt(from))).ToArray();
        var ends = levels.Skip(1).Select(level => level.At).Append(to);
        var held = levels
            .Zip(ends, (level, end) => (level.Level, Length: end - level.At))
            .Where(level => level.Length > TimeSpan.FromMilliseconds(300))
            .Select(level => level.Level)
            .ToArray();
        return held.Where((level, at) => at == 0 || level != held[at - 1]).ToArray();
    }
}
