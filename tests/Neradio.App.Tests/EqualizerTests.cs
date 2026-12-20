using System.Text.Json;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// By ear, as CrossfadeTests. The tones are 440 Hz, which Vocal's 500 Hz band raises by about 3 dB;
// Bass's bands are too far below it to be heard there.
public sealed class EqualizerTests
{
    private const float Raised = 1.2f;

    // As the station's own setting: the global one stays Flat.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task PresetChosenFromNowPlayingIsHeardAndKeptAcrossARestart(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayAsync(app);
        var flat = Loudest(app.Ear);

        await app.GoToAsync("now");
        await app.ClickAsync(".now-controls .btn", "Equalizer");
        await app.WaitForAsync(".section-head h2", TestStations.First);
        await app.ClickAsync(".chips .chip", "Vocal");
        await app.WaitForAsync(".chip[aria-pressed=true]", "Vocal");
        await Task.Delay(1500, TestContext.Current.CancellationToken);
        var vocal = Loudest(app.Ear);
        Assert.True(vocal > flat * Raised, $"Vocal played at {vocal}, Flat at {flat}.");

        await app.RestartAsync();
        await PlayAsync(app);
        var restarted = Loudest(app.Ear);
        Assert.True(restarted > flat * Raised, $"Vocal played at {restarted} after a restart, Flat at {flat}.");
        await app.GoToAsync("settings");
        await app.WaitForAsync(".row-main[href='settings/equalizer'] .row-meta", "Flat · 1 station has its own");
    }

    // Each step is heard and saved, as a slider's release is.
    [Fact]
    public async Task KeyboardStepsABand()
    {
        await using var app = await AppSession.StartAsync(Platform.Windows);
        await app.GoToAsync("settings/equalizer");
        await app.WaitForAsync(".eq input");
        await app.Page.EvaluateAsync("document.querySelector('.eq input').focus()");

        await PressAsync(app, "ArrowUp", 38);
        await PressAsync(app, "ArrowUp", 38);
        await PressAsync(app, "ArrowDown", 40);

        await app.WaitForAsync(".eq-band .readout", "+1");
        var settings = await app.ReadDataAsync("settings.json");
        using var json = JsonDocument.Parse(settings!);
        var bands = json.RootElement.GetProperty("equalizer").EnumerateArray().Select(band => band.GetSingle());
        Assert.Equal([1, 0, 0, 0, 0, 0, 0, 0, 0, 0], bands);
        Assert.Equal("1", await app.Page.EvaluateAsync<string>("document.querySelector('.eq input').value"));
    }

    private static async Task PlayAsync(AppSession app)
    {
        await app.ClickInRowAsync(TestStations.First, "[aria-label='Play Tone One']");
        await app.Ear.WaitForSoundAsync();
        await Task.Delay(1500);
    }

    // Over the last second: the tone's loop seam reads as silence for a moment.
    private static float Loudest(Ear ear)
    {
        var now = DateTime.UtcNow;
        var from = now - TimeSpan.FromSeconds(1);
        var heard = ear.Between(from, now).Select(level => level.Level);
        return heard.Append(ear.LevelAt(from)).Max();
    }

    // As real input: a range input ignores the key events a script makes.
    private static async Task PressAsync(AppSession app, string key, int code)
    {
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "rawKeyDown", key, code = key, windowsVirtualKeyCode = code });
        await app.Page.SendAsync("Input.dispatchKeyEvent", new { type = "keyUp", key, code = key, windowsVirtualKeyCode = code });
    }
}
