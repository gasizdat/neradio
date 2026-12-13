using System.Globalization;
using System.Text.RegularExpressions;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// A station on a link at half its bitrate, read from its page, which the test reads every 100 ms, and
// by ear. The first stall comes about 16 s after the play: 8 s to buffer the 4 s it starts with, then
// 8 s as they run out at half the speed they're played.
public sealed partial class RebufferTests
{
    private const double Share = 0.5;
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task EachStallWaitsLongerUpTo16SecondsAndPlaysOnWithAFadeIn(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayAsync(app);

        var stretches = await WatchAsync(app, seen => seen.Count(IsRebuffer) == 4, TimeSpan.FromMinutes(4));

        var rebuffers = stretches.Where(IsRebuffer).ToArray();
        var levels = rebuffers.Select(rebuffer => rebuffer.Level!.Value).ToArray();
        Assert.Equal([4, 8, 16, 16], levels);
        // The last one is still going.
        foreach (var rebuffer in rebuffers.SkipLast(1))
        {
            AssertLasts(rebuffer, rebuffer.Level!.Value / Share);
            var heard = app.Ear.LongestSilence(rebuffer.From + Second, rebuffer.To - Second);
            Assert.True(heard >= rebuffer.To - rebuffer.From - 2 * Second, $"Sound while it rebuffered from {rebuffer.From:T}.");
            // The paused stream only takes audio in, so the count never goes back.
            var counted = rebuffer.Seen.Select(seen => Counted(seen.Line)).OfType<int>().ToArray();
            var countsUp = Steps(counted).All(step => step.After >= step.Before);
            AssertCounts(counted, countsUp, "The status line counted");
            AssertFadesIn(app.Ear, rebuffer.To);
        }
        var plays = stretches
            .SkipWhile(stretch => !IsRebuffer(stretch))
            .Where(stretch => stretch.Lamp == "playing")
            .ToArray();
        Assert.Equal(3, plays.Length);
        foreach (var (play, level) in plays.Zip(levels))
        {
            AssertLasts(play, level / (1 - Share));
            var stutter = app.Ear.LongestSilence(play.From + Second, play.To - Second);
            Assert.True(stutter < TimeSpan.FromMilliseconds(300), $"Silent for {stutter.TotalMilliseconds} ms while it played from {play.From:T}.");
            // Audio still arrives as it plays, so a whole second can come back as a piece lands.
            var left = play.Seen.Select(seen => seen.Buffer).OfType<string>().Select(Seconds).ToArray();
            var countsDown = Steps(left).All(step => step.After <= step.Before + 1) && left[^1] < left[0];
            AssertCounts(left, countsDown, "Now playing's buffer showed");
        }
    }

    // Windows' media controls and the phone's headset button, which takes the session's state to pick a
    // pause or a play. Pressed once the stall has 2 s of audio, which the stop mustn't play. A play starts
    // the level over.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task MediaControlsShowARebufferAsPlayingAndTheirButtonStopsIt(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayAsync(app);
        var stretches = await WatchAsync(app, seen => seen.Count(IsRebuffer) == 2 && Counted(seen[^1].Seen[^1].Line) >= 2, TimeSpan.FromMinutes(2));
        Assert.Equal(8, stretches.Last().Level);

        Assert.True(await app.MediaControlsShowPlayingAsync(), "The media controls don't show the rebuffer as playing.");
        await app.PressPlayPauseAsync();
        await app.WaitForAsync(".now-title .lamp[data-status=stopped]");
        var stopped = DateTime.UtcNow;
        await Task.Delay(3000, TestContext.Current.CancellationToken);
        Assert.True(app.Ear.LongestSilence(stopped + Second, stopped + 3 * Second) >= 2 * Second, "Sound after the stop.");

        await app.PressPlayPauseAsync();
        var again = await WatchAsync(app, seen => seen.Any(IsRebuffer), TimeSpan.FromMinutes(1));
        Assert.Equal(4, again.Single(IsRebuffer).Level);
    }

    // In place of the title, with no count while the status line counts. The slow station reports no
    // titles, so its name comes back as the title once it plays on.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task MediaControlsSayBufferingWithNoCountUntilItPlaysOn(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayAsync(app);
        await WatchAsync(app, seen => seen.Any(IsRebuffer), TimeSpan.FromMinutes(1));

        await app.WaitForMediaControlsAsync(new MediaInfo("Buffering…", TestStations.Slow, HasPicture: false));
        var line = (await app.TextsAsync(".now-title:not(.hint)")).Single();
        Assert.True(Counted(line) is not null, $"The status line said {line} as the media controls said Buffering….");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.Slow, TestStations.Slow, HasPicture: false));
        Assert.True(await app.IsShownAsync(".now-title .lamp[data-status=playing]"), "The media controls showed the name again before the station played on.");
    }

    // What had arrived plays at once, and the new connection, which gets the whole bitrate but no burst,
    // plays once it has 4 s.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ConnectionLostWhileRebufferingPlaysWhatArrivedThenANewConnection(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayAsync(app);
        await WatchAsync(app, seen => seen.Any(IsRebuffer), TimeSpan.FromMinutes(1));
        await Task.Delay(4000, TestContext.Current.CancellationToken);

        var dropped = Drop();
        var after = await WatchAsync(app, PlaysAgain, TimeSpan.FromSeconds(30));

        Assert.Contains(after, stretch => stretch.Lamp == "reconnecting");
        var silence = app.Ear.LongestSilence(dropped, dropped + 3 * Second);
        Assert.True(silence < 3 * Second, "What had arrived didn't play when the connection was lost.");
        await app.Ear.WaitForSoundAsync();
    }

    // Almost nothing arrived since the stall, which plays out at once, and the new connection isn't held
    // up behind it: it plays after the first round's 1 s wait and the 4 s it buffers at the whole bitrate.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ConnectionLostWithNothingBufferedLetsANewConnectionPlay(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayAsync(app);
        await WatchAsync(app, seen => seen.Any(IsRebuffer), TimeSpan.FromMinutes(1));
        TestStreams.Shared.Share = 0;
        await Task.Delay(2000, TestContext.Current.CancellationToken);

        var dropped = Drop();
        var after = await WatchAsync(app, PlaysAgain, TimeSpan.FromSeconds(30));

        Assert.Contains(after, stretch => stretch.Lamp == "reconnecting");
        var played = after.Last().From - dropped;
        Assert.True(played < TimeSpan.FromSeconds(8), $"The new connection played {played.TotalSeconds:0.0} s after the drop.");
        await app.Ear.WaitForSoundAsync();
    }

    // Tone Two answers 2 s late, before the slow station has buffered its level: the slow one stays
    // silent, then stops, and Tone Two starts at full volume. Half a second in, a 2 s fade-in would be
    // at a quarter of it.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SwitchWhileRebufferingWaitsThenStartsTheNextStationAtFullVolume(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayAsync(app);
        await WatchAsync(app, seen => seen.Any(IsRebuffer), TimeSpan.FromMinutes(1));
        await Task.Delay(3000, TestContext.Current.CancellationToken);

        await app.GoToAsync("");
        var switched = DateTime.UtcNow;
        await app.ClickInRowAsync(TestStations.Second, "[aria-label='Play Tone Two']");
        await app.WaitForAsync(".now-mini-name .lamp[data-status=playing]");
        await app.Ear.WaitForSoundAsync();
        await Task.Delay(1000, TestContext.Current.CancellationToken);

        var beforeTheNext = TimeSpan.FromSeconds(1.8);
        Assert.True(app.Ear.LongestSilence(switched, switched + beforeTheNext) >= beforeTheNext - TimeSpan.FromSeconds(0.3), "Sound while the old station rebuffered.");
        var first = app.Ear.Between(switched, DateTime.UtcNow).First(level => level.Level >= Ear.Silence);
        var started = app.Ear.Between(first.At, first.At + TimeSpan.FromSeconds(0.5));
        Assert.Contains(started, level => level.Level >= 0.4f);
        Assert.Equal(TestStations.Second, (await app.TextsAsync(".now-mini-name")).Single());
    }

    // From the station's page, which shows its state once it's the player's.
    private static async Task PlayAsync(AppSession app)
    {
        TestStreams.Shared.Share = Share;
        await app.ClickInRowAsync(TestStations.Slow, ".row-link");
        await app.ClickAsync(".now-controls .play-btn");
        await app.WaitForAsync(".now-title .lamp");
    }

    // The new connection gets the whole bitrate.
    private static DateTime Drop()
    {
        TestStreams.Shared.Share = 1;
        var dropped = DateTime.UtcNow;
        TestStreams.Shared.Drop();
        return dropped;
    }

    private static bool IsRebuffer(Stretch stretch) => stretch.Lamp == "buffering";

    private static bool PlaysAgain(Stretch[] seen) =>
        seen.SkipWhile(stretch => stretch.Lamp != "reconnecting").Any(stretch => stretch.Lamp == "playing");

    // Within 15%, and the 100 ms the page is read in.
    private static void AssertLasts(Stretch stretch, double seconds)
    {
        var lasted = (stretch.To - stretch.From).TotalSeconds;
        Assert.True(Math.Abs(lasted - seconds) <= seconds * 0.15 + 0.2, $"{stretch.Lamp} from {stretch.From:T} lasted {lasted:0.0} s, not {seconds} s.");
    }

    // At least three values, each read against the one before it.
    private static void AssertCounts(int[] readings, bool isInOrder, string what)
    {
        var values = readings.Distinct().Count();
        Assert.True(values >= 3 && isInOrder, $"{what} {string.Join(", ", readings)}.");
    }

    private static (int Before, int After)[] Steps(int[] readings)
    {
        var next = readings.Skip(1);
        return readings.Zip(next, (before, after) => (before, after)).ToArray();
    }

    // The first sound after the pause is quieter than the tone, which it reaches within the next second.
    // From 3 s before the page showed it playing, which is still in the pause, so the first sound is the
    // resume's. The phone logs a level only as it changes, so the pause's silence can come before that.
    private static void AssertFadesIn(Ear ear, DateTime resumed)
    {
        var levels = ear.Between(resumed - 3 * Second, resumed + 3 * Second);
        var heard = levels.Where(level => level.Level >= Ear.Silence).ToArray();
        Assert.True(heard.Length > 0, $"Nothing heard within 3 s of the resume at {resumed:T}.");
        var first = heard[0];
        Assert.True(first.Level < 0.4f, $"The sound came back at {first.Level} at {first.At:T}, with no fade.");
        var after = ear.Between(first.At, first.At + Second);
        Assert.Contains(after, level => level.Level >= 0.4f);
    }

    // "Buffering… 5 / 8 s" counted 5.
    private static int? Counted(string line)
    {
        var match = BufferingPattern().Match(line);
        return match.Success ? int.Parse(match.Groups["counted"].Value, CultureInfo.InvariantCulture) : null;
    }

    // "Buffer: 12 s" is 12.
    private static int Seconds(string buffer)
    {
        var number = buffer.Split(' ')[1];
        return int.Parse(number, CultureInfo.InvariantCulture);
    }

    // The page's lamp, read every 100 ms until `until` holds for the stretches seen, as runs of one lamp.
    private static async Task<Stretch[]> WatchAsync(AppSession app, Func<Stretch[], bool> until, TimeSpan timeout)
    {
        const string read = """
            (() => {
                const status = document.querySelector('.now-title:not(.hint)');
                const buffer = document.querySelector('.now-title.buffer');
                return [status.querySelector('.lamp').dataset.status, status.textContent.trim(), buffer?.textContent.trim() ?? null];
            })()
            """;
        var deadline = DateTime.UtcNow + timeout;
        var seen = new List<Seen>();
        while (true)
        {
            var shown = await app.Page.EvaluateAsync<string?[]>(read);
            seen.Add(new Seen(DateTime.UtcNow, shown[0]!, shown[1]!, shown[2]));
            var stretches = Stretches(seen.ToArray());
            if (until(stretches))
                return stretches;
            var showed = stretches.Select(stretch => $"{stretch.Lamp} {stretch.Level} at {stretch.From:T}");
            Assert.True(DateTime.UtcNow < deadline, $"The page showed {string.Join(", ", showed)}.");
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }
    }

    private static Stretch[] Stretches(Seen[] seen)
    {
        var stretches = new List<Stretch>();
        var start = 0;
        for (var index = 1; index <= seen.Length; index++)
        {
            if (index < seen.Length && seen[index].Lamp == seen[start].Lamp)
                continue;
            var run = seen[start..index];
            var level = run
                .Select(each => BufferingPattern().Match(each.Line))
                .Where(match => match.Success)
                .Select(match => int.Parse(match.Groups["level"].Value, CultureInfo.InvariantCulture))
                .Cast<int?>()
                .Max();
            var to = index < seen.Length ? seen[index].At : run[^1].At;
            stretches.Add(new Stretch(run[0].Lamp, run[0].At, to, level, run));
            start = index;
        }
        return stretches.ToArray();
    }

    [GeneratedRegex(@"Buffering… (?<counted>\d+) / (?<level>\d+) s")]
    private static partial Regex BufferingPattern();

    private sealed record Seen(DateTime At, string Lamp, string Line, string? Buffer);

    // A run of one lamp, to when the next began, with the level a rebuffer waits for.
    private sealed record Stretch(string Lamp, DateTime From, DateTime To, int? Level, Seen[] Seen);
}
