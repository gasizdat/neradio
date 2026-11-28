using ManagedBass;
using ManagedBass.Mix;
using Neradio.Core.Playback.Abstractions;

namespace Neradio.Engine.Bass;

// Every stream plays through one mixer. A stream joins it paused, and takes over once about 4
// seconds of its audio are buffered and the one before it has run out or leaves, in the same mix. The
// mixer plays only while it has a stream, so the device's output stops with playback.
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

    private readonly int _mixer;
    // In the mixer's format, as a mixer's envelope counts it.
    private readonly long _fadeBytes;
    // Holds starting and pausing the mixer against the streams that come and go.
    private readonly Lock _gate = new();
    private MixerSource? _current;
    private MixerSource? _next;

    public BassEngine()
    {
        if (OperatingSystem.IsAndroid())
            ManagedBass.Bass.Configure(AndroidCodecs, 2);
        ManagedBass.Bass.NetBufferLength = BufferMilliseconds;
        ManagedBass.Bass.Init(-1, 48000);
        ManagedBass.Bass.PluginLoad("bassopus");
        _mixer = BassMix.CreateMixerStream(48000, 2, BassFlags.Float | BassFlags.MixerNonStop);
        _fadeBytes = ManagedBass.Bass.ChannelSeconds2Bytes(_mixer, FadeSeconds);
    }

    public IAudioStream Open(string contentType)
    {
#if WINDOWS
        MixerSource source = IsAac(contentType) ? new AacSource(this) : new FileSource(this);
#else
        MixerSource source = new FileSource(this);
#endif
        lock (_gate)
        {
            Volatile.Write(ref _next, source);
            ManagedBass.Bass.ChannelPlay(_mixer);
        }
        return source;
    }

    public void SetVolume(float volume) =>
        ManagedBass.Bass.ChannelSetAttribute(_mixer, ChannelAttribute.Volume, volume);

    public void Add(int channel) =>
        BassMix.MixerAddChannel(_mixer, channel, BassFlags.MixerChanPause | BassFlags.MixerChanNoRampin);

    // Also runs on the mixer thread, in a stall sync, so it takes no lock: the switch happens
    // in the mix where the old stream runs out, or where the next one is ready to replace a
    // leaving one, which then fades into it.
    public void TakeOver()
    {
        var next = Volatile.Read(ref _next);
        var current = Volatile.Read(ref _current);
        if (next is not { IsReady: true } || current is { HasRunOut: false, IsLeaving: false })
            return;
        if (Interlocked.CompareExchange(ref _next, null, next) != next)
            return;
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
#if WINDOWS

    // BASS would hand AAC to Media Foundation and wait for 1 MiB of it.
    private static bool IsAac(string contentType) =>
        contentType.Contains("aac", StringComparison.OrdinalIgnoreCase);
#endif
}
