using System.Numerics;
using System.Runtime.InteropServices;
using ManagedBass;
using Neradio.Core.Playback.Abstractions;

namespace Neradio.Engine.Bass.Tests;

// The engine on BASS's "no sound" device, its mix pulled as fast as BASS makes it. The test files
// hold 5 seconds of a tone peaking at 0.5: 440 Hz, and 660 Hz in high.mp3.
public sealed class BassEngineTests
{
    private const int Rate = 48000;
    private const int Channels = 2;
    // The mix is pulled in steps this long, as a playing mixer would take it.
    private const double Step = 0.02;
    private const float Quiet = 0.01f;
    private const float Loud = 0.3f;
    // Each MP3 file starts with up to this much near-silence: the encoder's delay and its tag frame.
    // It's heard again wherever a file repeats.
    private const double LeadIn = 0.1;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    // Long enough for an event the thread pool raises to have come.
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(300);

    private readonly BassEngine _engine = new(decoding: true);

    [Theory]
    [InlineData("tone.mp3")]
    [InlineData("tone.ogg")]
    [InlineData("tone.opus")]
    public async Task FormatPlays(string file)
    {
        var feed = Open(file);

        await feed.WriteAsync(20);

        Until(() => feed.Has("Playing"));
        var mix = Pull(1);
        Assert.True(Peak(mix) > Loud);
    }

    [Fact]
    public async Task AacPlaysThroughWindowsDecoder()
    {
        Assert.SkipUnless(HasAacDecoder(), "This Windows has no Media Foundation AAC decoder.");
        var feed = Open("tone.aac");

        await feed.WriteAsync(10);

        Until(() => feed.Has("Playing"));
        var mix = Pull(1);
        Assert.True(Peak(mix) > Loud);
    }

    [Fact]
    public async Task SilentUntilFourSecondsAreBuffered()
    {
        var feed = Open("tone.mp3");

        await feed.WriteAsync(3);
        Thread.Sleep(Settle);

        Assert.False(feed.Has("Playing"));
        var before = Pull(1);
        Assert.True(Peak(before) < Quiet);

        await feed.WriteAsync(2);

        Until(() => feed.Has("Playing"));
        var after = Pull(1);
        Assert.True(Peak(after) > Loud);
    }

    [Fact]
    public async Task NextStreamPlaysOnceTheOldOnesAudioRunsOut()
    {
        var old = Open("tone.mp3");
        await old.WriteAsync(5);
        Until(() => old.Has("Playing"));
        old.Stream.PlayOut();
        var next = Open("high.mp3");
        await next.WriteAsync(10);
        var first = Pull(1);
        Thread.Sleep(Settle);
        Assert.False(next.Has("Playing"));

        var rest = Pull(8);

        Until(() => next.Has("Playing"));
        Assert.True(Peak(first) > Loud);
        Assert.True(LongestSilence(rest) <= LeadIn);
        Assert.False(old.Has("Stalled"));
    }

    [Fact]
    public async Task DecodedGrowsAsTheAudioIsMixed()
    {
        var feed = Open("tone.mp3");
        await feed.WriteAsync(10);
        Until(() => feed.Has("Playing"));
        var before = feed.Stream.Decoded;

        Pull(2);

        var after = feed.Stream.Decoded;
        Assert.True(after > before);
        Assert.True(after <= feed.Written);
    }

    [Fact]
    public async Task WebPageIsUnsupported()
    {
        var line = "<!DOCTYPE html><html><body>Not audio</body></html>\n"u8;
        var page = new byte[1024 * 1024];
        for (var i = 0; i < page.Length; i++)
            page[i] = line[i % line.Length];
        var stream = _engine.Open("text/html");
        var unsupported = false;
        stream.Unsupported += () => unsupported = true;

        await stream.WriteAsync(page, TestContext.Current.CancellationToken);

        Until(() => unsupported);
    }

    [Fact]
    public async Task DataWithNoAacFrameIsUnsupported()
    {
        var stream = _engine.Open("audio/aac");
        var unsupported = false;
        stream.Unsupported += () => unsupported = true;

        await stream.WriteAsync(new byte[64 * 1024], TestContext.Current.CancellationToken);

        Until(() => unsupported);
    }

    [Fact]
    public async Task OggTitlesFollowTheChainedStreams()
    {
        var feed = Open("chained.ogg");

        await feed.WriteAsync(10);
        Until(() => feed.Has("Playing"));
        Thread.Sleep(Settle);

        Assert.True(feed.Has("Title Artist One - Title One"));
        Assert.False(feed.Has("Title Artist Two - Title Two"));

        Pull(6);

        Until(() => feed.Has("Title Artist Two - Title Two"));
    }

    [Fact]
    public async Task WriteWaitsOnceSixtySecondsAreBuffered()
    {
        var feed = Open("tone.mp3");
        await feed.WriteAsync(1);
        Until(() => feed.Stream.Buffered > TimeSpan.Zero);

        var written = 1;
        Task write;
        do
        {
            write = feed.WriteAsync(1).AsTask();
            written++;
            await Task.WhenAny(write, Task.Delay(Settle, TestContext.Current.CancellationToken));
        }
        while (write.IsCompleted && written < 70);

        Assert.InRange(written, 59, 62);
        Assert.False(write.IsCompleted);

        Pull(5);

        await write.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task DisposedStreamRaisesNothingAndTheNextTakesOver()
    {
        var old = Open("tone.mp3");
        await old.WriteAsync(10);
        Until(() => old.Has("Playing"));
        var next = Open("high.mp3");
        await next.WriteAsync(10);

        old.Stream.Dispose();
        await old.WriteAsync(5);

        Until(() => next.Has("Playing"));
        var mix = Pull(13);
        Thread.Sleep(Settle);
        Assert.Equal(["Playing", "Ready"], old.Raised.Order());
        var played = Part(mix, 0, 10);
        Assert.True(LongestSilence(played) <= LeadIn);
        Assert.True(Peak(played, 440) < Quiet);
        var after = Part(mix, 12, 13);
        Assert.True(Peak(after) < Quiet);
    }

    [Fact]
    public async Task StallWaitsForTheLevel()
    {
        var feed = await StalledAsync(TimeSpan.FromSeconds(8));

        Assert.Equal(TimeSpan.FromSeconds(8), feed.Stream.WaitingFor);
        await feed.WriteAsync(5);
        Thread.Sleep(Settle);
        Assert.False(feed.Has("Resumed"));
        var waiting = Pull(1);
        Assert.True(Peak(waiting) < Quiet);

        await feed.WriteAsync(4);

        Until(() => feed.Has("Resumed"));
        Assert.Null(feed.Stream.WaitingFor);
        var resumed = Pull(1);
        Assert.True(Peak(resumed) > Loud);
    }

    [Fact]
    public async Task ResumeFadesIn()
    {
        var feed = await StalledAsync(TimeSpan.FromSeconds(4));
        await feed.WriteAsync(5);
        Until(() => feed.Has("Resumed"));

        var mix = Pull(0.2);

        var peaks = Peaks(mix);
        Assert.True(peaks[0] < 0.1f);
        for (var window = 1; window < 10; window++)
            Assert.True(peaks[window] >= peaks[window - 1]);
        Assert.True(peaks[11] > 0.45f);
    }

    [Fact]
    public async Task PlayOutPlaysWhatsBufferedAtOnce()
    {
        var feed = await StalledAsync(TimeSpan.FromSeconds(4));
        await feed.WriteAsync(2);
        Thread.Sleep(Settle);
        Assert.False(feed.Has("Resumed"));

        feed.Stream.PlayOut();

        Until(() => feed.Has("Resumed"));
        var mix = Pull(4);
        Thread.Sleep(Settle);
        var buffered = Part(mix, 0, 1.5);
        Assert.True(Peak(buffered) > Loud);
        var after = Part(mix, 3, 4);
        Assert.True(Peak(after) < Quiet);
        var stalls = feed.Raised.Count(raised => raised == "Stalled");
        Assert.Equal(1, stalls);
    }

    [Fact]
    public async Task NextStreamPlaysAfterAPlayOutWithNothingBuffered()
    {
        var old = await StalledAsync(TimeSpan.FromSeconds(4));
        old.Stream.PlayOut();
        var next = Open("high.mp3");

        await next.WriteAsync(10);

        Until(() => next.Has("Playing"));
        var mix = Pull(1);
        Assert.True(Peak(mix, 660) > Loud);
    }

    [Fact]
    public async Task LeavingWhileRebufferingPlaysOnAtOnce()
    {
        var feed = await StalledAsync(TimeSpan.FromSeconds(4));
        await feed.WriteAsync(2);

        feed.Stream.Leave();

        Until(() => feed.Has("Resumed"));
        var mix = Pull(1);
        Assert.True(Peak(mix) > Loud);
    }

    [Fact]
    public async Task LeavingStreamCrossfadesIntoTheNext()
    {
        var old = Open("tone.mp3");
        await old.WriteAsync(30);
        Until(() => old.Has("Playing"));
        Pull(1);
        old.Stream.Leave();
        var next = Open("high.mp3");

        await next.WriteAsync(10);

        Until(() => next.Has("Playing"));
        var mix = Pull(3);
        Assert.Equal(0, LongestSilence(mix));
        var middle = Part(mix, 0.95, 1.05);
        Assert.InRange(Peak(middle, 440), 0.15f, 0.35f);
        Assert.InRange(Peak(middle, 660), 0.15f, 0.35f);
        var after = Part(mix, 2.5, 3);
        Assert.True(Peak(after, 440) < Quiet);
        Assert.True(Peak(after, 660) > 0.45f);
        Until(() => old.Stream.Buffered == TimeSpan.Zero);
    }

    [Fact]
    public async Task NextStreamStartsWithoutAFadeOnceTheLeavingOneHasRunOut()
    {
        var old = Open("tone.mp3");
        await old.WriteAsync(5);
        Until(() => old.Has("Playing"));
        old.Stream.Leave();
        Pull(6);
        var next = Open("high.mp3");

        await next.WriteAsync(10);

        Until(() => next.Has("Playing"));
        var mix = Pull(LeadIn + 0.01);
        // 2 seconds' fade would be at 5% here.
        var started = Part(mix, LeadIn, LeadIn + 0.01);
        Assert.True(Peak(started) > 0.4f);
        Assert.False(old.Has("Stalled"));
    }

    [Fact]
    public async Task NextStreamIsReadyWhileTheOldOnePlays()
    {
        var old = Open("tone.mp3");
        await old.WriteAsync(30);
        Until(() => old.Has("Playing"));
        var next = Open("high.mp3");

        await next.WriteAsync(10);

        Until(() => next.Has("Ready"));
        var mix = Pull(1);
        Thread.Sleep(Settle);
        Assert.False(next.Has("Playing"));
        Assert.True(old.Stream.IsHeard);
        Assert.False(next.Stream.IsHeard);
        Assert.True(Peak(mix, 440) > Loud);
        Assert.True(Peak(mix, 660) < Quiet);
    }

    [Fact]
    public async Task ReadyIsRaisedOnceWhenWrittenFromTwoThreads()
    {
        var feed = Open("tone.mp3");
        var path = Path.Combine(AppContext.BaseDirectory, "Audio", "tone.mp3");
        var file = await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken);

        var writers = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
        {
            for (var write = 0; write < 2; write++)
                await feed.Stream.WriteAsync(file, TestContext.Current.CancellationToken);
        }));
        await Task.WhenAll(writers);

        Until(() => feed.Has("Playing"));
        Thread.Sleep(Settle);
        var ready = feed.Raised.Count(raised => raised == "Ready");
        Assert.Equal(1, ready);
    }

    [Fact]
    public async Task HeardWhilePlayingAndNotOnceRunOut()
    {
        var feed = Open("tone.mp3");
        await feed.WriteAsync(5);
        Until(() => feed.Has("Playing"));
        Assert.True(feed.Stream.IsHeard);

        feed.Stream.PlayOut();
        Pull(6);

        Until(() => !feed.Stream.IsHeard);
        Assert.False(feed.Has("Stalled"));
    }

    [Fact]
    public async Task NotHeardWhileRebuffering()
    {
        var feed = await StalledAsync(TimeSpan.FromSeconds(4));

        Assert.False(feed.Stream.IsHeard);
        await feed.WriteAsync(5);
        Until(() => feed.Has("Resumed"));
        Assert.True(feed.Stream.IsHeard);
    }

    [Fact]
    public async Task ReadyStreamWaitsWhileTheCurrentOneRebuffers()
    {
        var old = await StalledAsync(TimeSpan.FromSeconds(4));
        var next = Open("high.mp3");
        await next.WriteAsync(10);
        Until(() => next.Has("Ready"));
        var waiting = Pull(1);
        Thread.Sleep(Settle);
        Assert.False(next.Has("Playing"));
        Assert.True(Peak(waiting) < Quiet);

        old.Stream.Dispose();

        Until(() => next.Has("Playing"));
        var mix = Pull(LeadIn + 0.01);
        // 2 seconds' fade would be at 5% here.
        var started = Part(mix, LeadIn, LeadIn + 0.01);
        Assert.True(Peak(started) > 0.4f);
    }

    [Fact]
    public async Task ReadyStreamStartsOnlyOnceTheOldOneLeaves()
    {
        var old = Open("tone.mp3");
        await old.WriteAsync(30);
        Until(() => old.Has("Playing"));
        var next = Open("high.mp3");
        await next.WriteAsync(10);
        Until(() => next.Has("Ready"));
        Pull(1);
        Thread.Sleep(Settle);
        Assert.False(next.Has("Playing"));

        old.Stream.Leave();

        Until(() => next.Has("Playing"));
        var mix = Pull(3);
        Assert.Equal(0, LongestSilence(mix));
        var middle = Part(mix, 0.95, 1.05);
        Assert.InRange(Peak(middle, 440), 0.15f, 0.35f);
        Assert.InRange(Peak(middle, 660), 0.15f, 0.35f);
        var after = Part(mix, 2.5, 3);
        Assert.True(Peak(after, 440) < Quiet);
    }

    [Fact]
    public async Task ReadyStreamStartsAtFullVolumeOnceThePlayingOneIsDisposed()
    {
        var old = Open("tone.mp3");
        await old.WriteAsync(30);
        Until(() => old.Has("Playing"));
        var next = Open("high.mp3");
        await next.WriteAsync(10);
        Until(() => next.Has("Ready"));
        Pull(1);

        old.Stream.Dispose();

        Until(() => next.Has("Playing"));
        var mix = Pull(LeadIn + 0.01);
        var started = Part(mix, LeadIn, LeadIn + 0.01);
        Assert.True(Peak(started) > 0.4f);
    }

    // A stream that played 4.5 seconds, then stalled with its connection open. What's written next
    // goes on from the middle of the file, past its lead-in.
    private async Task<Feed> StalledAsync(TimeSpan level)
    {
        var feed = Open("tone.mp3");
        await feed.WriteAsync(4.5);
        Until(() => feed.Has("Playing"));
        feed.Stream.RebufferLevel = level;
        Pull(6);
        Until(() => feed.Has("Stalled"));
        return feed;
    }

    private Feed Open(string file)
    {
        var contentType = Path.GetExtension(file) switch
        {
            ".aac" => "audio/aac",
            ".mp3" => "audio/mpeg",
            _ => "audio/ogg",
        };
        var stream = _engine.Open(contentType);
        return new Feed(stream, file);
    }

    private float[] Pull(double seconds)
    {
        var samples = new float[(int)(Rate * seconds) * Channels];
        var step = (int)(Rate * Step) * Channels;
        var chunk = new float[step];
        for (var offset = 0; offset < samples.Length; offset += step)
        {
            var length = Math.Min(step, samples.Length - offset);
            var bytes = length * sizeof(float);
            var pulled = ManagedBass.Bass.ChannelGetData(_engine.Mixer, chunk, bytes | (int)DataFlags.Float);
            Assert.Equal(bytes, pulled);
            Array.Copy(chunk, 0, samples, offset, length);
        }
        return samples;
    }

    private static float[] Part(float[] mix, double from, double to)
    {
        var start = (int)(Rate * from) * Channels;
        var end = (int)(Rate * to) * Channels;
        return mix[start..end];
    }

    private static float Peak(float[] samples) => samples.Max(Math.Abs);

    // The amplitude of one tone in the left channel.
    private static float Peak(float[] samples, double frequency)
    {
        var sum = Complex.Zero;
        var frames = samples.Length / Channels;
        for (var frame = 0; frame < frames; frame++)
        {
            var angle = -2 * Math.PI * frequency * frame / Rate;
            sum += samples[frame * Channels] * Complex.FromPolarCoordinates(1, angle);
        }
        return (float)(2 * sum.Magnitude / frames);
    }

    // The peak of each 10 ms.
    private static float[] Peaks(float[] samples)
    {
        var windows = samples.Chunk(Rate * Channels / 100);
        return windows.Select(window => Peak(window)).ToArray();
    }

    // In seconds, counted in windows of 10 ms.
    private static double LongestSilence(float[] samples)
    {
        var longest = 0;
        var run = 0;
        foreach (var peak in Peaks(samples))
        {
            run = peak < Quiet ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }
        return longest / 100.0;
    }

    private static void Until(Func<bool> condition) =>
        Assert.True(SpinWait.SpinUntil(condition, Timeout));

    private static bool HasAacDecoder()
    {
        var type = Type.GetTypeFromCLSID(new Guid("32d186a7-218f-4c75-8876-dd77273a8999"));
        try
        {
            Activator.CreateInstance(type!);
            return true;
        }
        catch (COMException)
        {
            return false;
        }
    }

    // A stream fed from a test file, which repeats for as long as it's written, with the events it
    // raised in order.
    private sealed class Feed
    {
        private const double FileSeconds = 5;

        private readonly byte[] _audio;
        private readonly List<string> _raised = [];

        public Feed(IAudioStream stream, string file)
        {
            Stream = stream;
            var path = Path.Combine(AppContext.BaseDirectory, "Audio", file);
            _audio = File.ReadAllBytes(path);
            stream.Ready += () => Add("Ready");
            stream.Playing += () => Add("Playing");
            stream.Stalled += () => Add("Stalled");
            stream.Resumed += () => Add("Resumed");
            stream.Unsupported += () => Add("Unsupported");
            stream.TitleChanged += title => Add($"Title {title}");
        }

        public IAudioStream Stream { get; }
        public long Written { get; private set; }

        public string[] Raised
        {
            get
            {
                lock (_raised)
                    return [.. _raised];
            }
        }

        public bool Has(string raised) => Raised.Contains(raised);

        public ValueTask WriteAsync(double seconds)
        {
            var length = (int)(_audio.Length * seconds / FileSeconds);
            var data = new byte[length];
            for (var i = 0; i < length; i++)
                data[i] = _audio[(Written + i) % _audio.Length];
            Written += length;
            return Stream.WriteAsync(data, TestContext.Current.CancellationToken);
        }

        private void Add(string raised)
        {
            lock (_raised)
                _raised.Add(raised);
        }
    }
}
