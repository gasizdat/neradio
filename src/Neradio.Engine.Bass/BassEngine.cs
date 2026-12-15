using ManagedBass;
using ManagedBass.Fx;
using ManagedBass.Mix;
using Neradio.Core.Playback.Abstractions;

namespace Neradio.Engine.Bass;

// Every stream plays through one mixer. A stream joins it paused, and takes over once about 4
// seconds of its audio are buffered and the one before it has run out after its connection ended,
// leaves or is gone, in the same mix. The mixer plays only while it has a stream, so the device's
// output stops with playback.
// Pausing it keeps the audio it had mixed ahead, about half a second, which would play when the next
// station starts: setting its position drops that audio. Stopping it doesn't.
internal sealed class BassEngine : IAudioEngine
{
    // BASS_CONFIG_AM_DISABLE, which ManagedBass doesn't name. 2 leaves Android's codecs only AAC.
    private const Configuration AndroidCodecs = (Configuration)58;
    // Q30's 60 seconds. BASS sizes a push stream's buffer by it.
    private const int BufferMilliseconds = 60_000;
    // Q42's crossfade between stations.
    private const double FadeSeconds = 2;
    // Long enough to keep a stream that plays on after rebuffering from clicking, too short to hear.
    private const double ResumeFadeSeconds = 0.1;

    private readonly int _mixer;
    // In the mixer's format, as a mixer's envelope counts it.
    private readonly long _fadeBytes;
    // Holds starting and pausing the mixer against the streams that come and go.
    private readonly Lock _gate = new();
    private MixerSource? _current;
    private MixerSource? _next;

    public BassEngine()
        : this(decoding: false)
    {
    }

    // The engine tests': BASS's "no sound" device, and a mixer they pull the audio from as fast as
    // BASS mixes it. Pulling it runs the same mix-time syncs as playing it.
    internal BassEngine(bool decoding)
    {
        if (OperatingSystem.IsAndroid())
            ManagedBass.Bass.Configure(AndroidCodecs, 2);
        ManagedBass.Bass.NetBufferLength = BufferMilliseconds;
        ManagedBass.Bass.Init(decoding ? 0 : -1, 48000);
        ManagedBass.Bass.PluginLoad("bassopus");
        // Loads BASS_FX, whose effects BASS can't create until then.
        if (BassFx.Version.Major == 0)
            throw new InvalidOperationException("BASS_FX couldn't be loaded.");
        var flags = BassFlags.Float | BassFlags.MixerNonStop;
        _mixer = BassMix.CreateMixerStream(48000, 2, decoding ? flags | BassFlags.Decode : flags);
        _fadeBytes = ManagedBass.Bass.ChannelSeconds2Bytes(_mixer, FadeSeconds);
        ResumeFadeBytes = ManagedBass.Bass.ChannelSeconds2Bytes(_mixer, ResumeFadeSeconds);
    }

    // In the mixer's format, as _fadeBytes.
    public long ResumeFadeBytes { get; }
    internal int Mixer => _mixer;

    public IAudioStream Open(string contentType, float[] bands)
    {
#if WINDOWS
        MixerSource source = IsAac(contentType) ? new AacSource(this, bands) : new FileSource(this, bands);
#else
        MixerSource source = new FileSource(this, bands);
#endif
        return Open(source);
    }

    public void SetVolume(float volume) =>
        ManagedBass.Bass.ChannelSetAttribute(_mixer, ChannelAttribute.Volume, volume);

    public void Add(int channel) =>
        BassMix.MixerAddChannel(_mixer, channel, BassFlags.MixerChanPause | BassFlags.MixerChanNoRampin);

    public bool IsCurrent(MixerSource source) => Volatile.Read(ref _current) == source;

    // Also runs on the mixer thread, in a stall sync, so it takes no lock: the switch happens
    // in the mix where the old stream runs out after its connection ended, or where the next one is
    // ready to replace a leaving one, which then fades into it. One that rebuffers keeps its place.
    // A stream that has run out is claimed first, as it could play on after rebuffering, and handed
    // back if the next one was taken meanwhile.
    public void TakeOver()
    {
        var next = Volatile.Read(ref _next);
        var current = Volatile.Read(ref _current);
        if (next is not { IsReady: true } || current is { IsLeaving: false } and not { HasRunOut: true, HasEnded: true })
            return;
        var claimed = current is { HasRunOut: true };
        if (claimed && !current!.TryReplace())
            return;
        if (Interlocked.CompareExchange(ref _next, null, next) != next)
        {
            if (claimed)
                current!.KeepAfterAll();
            return;
        }
        Volatile.Write(ref _current, next);
        if (current is { HasRunOut: false })
        {
            current.FadeOut(_fadeBytes);
            next.FadeIn(_fadeBytes);
        }
        next.Play();
    }

    public void Remove(MixerSource source)
    {
        lock (_gate)
        {
            Interlocked.CompareExchange(ref _next, null, source);
            var removed = Interlocked.CompareExchange(ref _current, null, source);
            if (removed == source)
                TakeOver();
            if (Volatile.Read(ref _current) is null && Volatile.Read(ref _next) is null)
            {
                ManagedBass.Bass.ChannelPause(_mixer);
                ManagedBass.Bass.ChannelSetPosition(_mixer, 0);
            }
        }
    }

    // Also the engine tests', for a source they make.
    internal IAudioStream Open(MixerSource source)
    {
        lock (_gate)
        {
            Volatile.Write(ref _next, source);
            ManagedBass.Bass.ChannelPlay(_mixer);
        }
        return source;
    }
#if WINDOWS

    // BASS would hand AAC to Media Foundation and wait for 1 MiB of it.
    private static bool IsAac(string contentType) =>
        contentType.Contains("aac", StringComparison.OrdinalIgnoreCase);
#endif
}
