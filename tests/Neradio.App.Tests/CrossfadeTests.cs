using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// By ear: the app's audio session on Windows, the mix's level on the phone. The second station answers
// 2 seconds late, so a switch to it shows what the old station does meanwhile: it plays on until the
// new one is ready, then fades into it, or with the crossfade off stops at once as it starts. Slow
// Tone sends no burst, so it has only a few seconds buffered: what covers a longer wait is what it
// downloads meanwhile.
public sealed class CrossfadeTests
{
    private static readonly TimeSpan Unheard = TimeSpan.FromMilliseconds(300);

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SwitchHasNoSilenceWithTheCrossfadeOnOrOff(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        var on = await SwitchAsync(app);
        Assert.True(on < Unheard, $"Silent for {on.TotalMilliseconds} ms in a crossfade.");

        await SetCrossfadeAsync(app, on: false);
        var off = await SwitchAsync(app);
        Assert.True(off < Unheard, $"Silent for {off.TotalMilliseconds} ms with the crossfade off.");

        await app.RestartAsync();
        await app.GoToAsync("settings");
        await app.WaitForAsync("[role=switch]");
        Assert.False(await app.Page.EvaluateAsync<bool>("document.querySelector('[role=switch]').checked"));
        var offAfterRestart = await SwitchAsync(app);
        Assert.True(offAfterRestart < Unheard, $"Silent for {offAfterRestart.TotalMilliseconds} ms with the crossfade off after a restart.");

        await SetCrossfadeAsync(app, on: true);
        await app.RestartAsync();
        var onAfterRestart = await SwitchAsync(app);
        Assert.True(onAfterRestart < Unheard, $"Silent for {onAfterRestart.TotalMilliseconds} ms in a crossfade after a restart.");
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SwitchToALateStationKeepsTheOldOneHeardUntilItStarts(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlaySlowToneAsync(app);
        var switched = DateTime.UtcNow;

        await app.ClickInRowAsync(TestStations.Late, "[aria-label='Play Late Tone']");
        await app.WaitForAsync(".now-mini-name .lamp[data-status=playing]");
        await Task.Delay(1000, TestContext.Current.CancellationToken);

        var silence = app.Ear.LongestSilence(switched, DateTime.UtcNow);
        Assert.True(silence < Unheard, $"Silent for {silence.TotalMilliseconds} ms while Late Tone connected.");
    }

    // Locked Tone answers 401, so the switch is cancelled as soon as its first round ends.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SwitchToAStationThatCantBeReachedKeepsTheOldOne(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlaySlowToneAsync(app);
        var switched = DateTime.UtcNow;

        await app.ClickInRowAsync(TestStations.Locked, "[aria-label='Play Locked Tone']");
        await app.WaitForAsync(".toast", $"{TestStations.Locked} couldn't be reached.");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.Slow, TestStations.Slow, HasPicture: false));
        await Task.Delay(8000, TestContext.Current.CancellationToken);

        var silence = app.Ear.LongestSilence(switched, DateTime.UtcNow);
        Assert.True(silence < Unheard, $"Silent for {silence.TotalMilliseconds} ms after the switch was cancelled.");
        Assert.Equal(TestStations.Slow, (await app.TextsAsync(".now-mini-name")).Single());
        Assert.True(await app.IsShownAsync(".now-mini-name .lamp[data-status=playing]"), "The player bar doesn't show Slow Tone playing.");
    }

    private static async Task PlaySlowToneAsync(AppSession app)
    {
        TestStreams.Shared.Share = 1;
        await app.ClickInRowAsync(TestStations.Slow, "[aria-label='Play Slow Tone']");
        await app.Ear.WaitForSoundAsync();
        await Task.Delay(1000);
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
