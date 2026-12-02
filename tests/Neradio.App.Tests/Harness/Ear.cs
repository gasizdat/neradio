namespace Neradio.App.Tests.Harness;

// What the app plays, as a level from 0 to 1 over time: the app's audio session on Windows, and the
// mix's level the debug build logs on the phone. Each level holds until the next one.
internal sealed class Ear
{
    // Below it, nothing is heard: the tones play at 0.5.
    public const float Silence = 0.05f;

    private readonly Lock _gate = new();
    private readonly List<(DateTime At, float Level)> _levels = [];

    public void Add(float level)
    {
        lock (_gate)
            _levels.Add((DateTime.UtcNow, level));
    }

    public async Task WaitForSoundAsync(TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(20));
        while (LevelAt(DateTime.UtcNow) < Silence)
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("The app played nothing.");
            await Task.Delay(50);
        }
    }

    public float LevelAt(DateTime at)
    {
        lock (_gate)
            return _levels.LastOrDefault(level => level.At <= at).Level;
    }

    public (DateTime At, float Level)[] Between(DateTime from, DateTime to)
    {
        lock (_gate)
            return _levels.Where(level => level.At >= from && level.At < to).ToArray();
    }

    // The longest time from `from` to `to` with nothing heard. The tones' loops have gaps of a few
    // tens of milliseconds where the MP3 encoder padded them.
    public TimeSpan LongestSilence(DateTime from, DateTime to)
    {
        (DateTime At, float Level)[] levels;
        lock (_gate)
            levels = _levels.ToArray();
        var longest = TimeSpan.Zero;
        DateTime? silentSince = LevelAt(from) < Silence ? from : null;
        foreach (var (at, level) in levels.Where(level => level.At > from && level.At < to))
        {
            if (level < Silence)
                silentSince ??= at;
            else if (silentSince is { } since)
            {
                longest = Max(longest, at - since);
                silentSince = null;
            }
        }
        if (silentSince is { } still)
            longest = Max(longest, to - still);
        return longest;
    }

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;
}
