using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// By ear: the app's audio session on Windows, the mix's level on the phone. The second station answers
// 2 seconds late, so a switch to it shows what the old station does meanwhile: with the crossfade on
// it plays on, then fades; with it off it stops at once.
public sealed class CrossfadeTests
{
    private static readonly TimeSpan Unheard = TimeSpan.FromMilliseconds(300);

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SwitchFadesWithTheCrossfadeOnAndStopsAtOnceWithItOff(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        var on = await SwitchAsync(app);
        Assert.True(on < Unheard, $"Silent for {on.TotalMilliseconds} ms in a crossfade.");

        await SetCrossfadeAsync(app, on: false);
        var off = await SwitchAsync(app);
        Assert.True(off > TimeSpan.FromSeconds(1), $"Silent for only {off.TotalMilliseconds} ms with the crossfade off.");

        await app.RestartAsync();
        await app.GoToAsync("settings");
        await app.WaitForAsync("[role=switch]");
        Assert.False(await app.Page.EvaluateAsync<bool>("document.querySelector('[role=switch]').checked"));
        var offAfterRestart = await SwitchAsync(app);
        Assert.True(offAfterRestart > TimeSpan.FromSeconds(1), $"Silent for only {offAfterRestart.TotalMilliseconds} ms with the crossfade off after a restart.");

        await SetCrossfadeAsync(app, on: true);
        await app.RestartAsync();
        var onAfterRestart = await SwitchAsync(app);
        Assert.True(onAfterRestart < Unheard, $"Silent for {onAfterRestart.TotalMilliseconds} ms in a crossfade after a restart.");
    }

    private static async Task SetCrossfadeAsync(AppSession app, bool on)
    {
        await app.GoToAsync("settings");
        await app.ClickAsync("[role=switch]");
        await app.Page.WaitAsync($"document.querySelector('[role=switch]').checked === {(on ? "true" : "false")}");
    }

    // Plays the first station, switches to the second, and gives the longest silence in the 4 seconds
    // after the switch, by which the second one has started.
    private static async Task<TimeSpan> SwitchAsync(AppSession app)
    {
        await app.GoToAsync("");
        await app.ClickInRowAsync(TestStations.First, "[aria-label='Play Tone One']");
        await app.Ear.WaitForSoundAsync();
        await Task.Delay(1000);
        var switched = DateTime.UtcNow;
        await app.ClickInRowAsync(TestStations.Second, "[aria-label='Play Tone Two']");
        await Task.Delay(6000);
        await app.Ear.WaitForSoundAsync();
        var silence = app.Ear.LongestSilence(switched, switched + TimeSpan.FromSeconds(4));
        await app.ClickInRowAsync(TestStations.Second, "[aria-label='Stop Tone Two']");
        return silence;
    }
}
