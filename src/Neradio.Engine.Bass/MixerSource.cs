using ManagedBass;
using ManagedBass.Fx;
using ManagedBass.Mix;
using Neradio.Core.Playback.Abstractions;

namespace Neradio.Engine.Bass;

// One connection's audio: a decoding channel in the engine's mixer, once there's audio to decode.
internal abstract class MixerSource : IAudioStream
{
    // Q30: playback starts once this much audio is buffered.
    private const double StartSeconds = 4;
    // Whether its audio has run out: a stream that plays on after rebuffering and one that TakeOver
    // replaces each take it from RunOut by compare-exchange, so only one of them can. PlaysOut holds
    // it while it's unpaused after its connection ended, maybe with nothing left to play.
    private const int Plays = 0;
    private const int RunOut = 1;
    private const int Replaced = 2;
    private const int PlaysOut = 3;
    // The state takes the low bits, and the count of its stalls the rest.
    private const int States = 4;
    protected const double BufferSeconds = 60;
    // How often a write waiting for room in the buffer tries again.
    protected static readonly TimeSpan Retry = TimeSpan.FromMilliseconds(100);
    // The equalizer's bands, in Hz, each one octave wide.
    private static readonly float[] Centers = [31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000];

    // BASS holds these as raw function pointers, so they must live as long as the channel.
    private readonly SyncProcedure _stalled;
    // A stream can't be freed from its own sync.
    private readonly SyncProcedure _fadedOut;
    private readonly BassEngine _engine;
    private int _isReady;
    private int _state;
    private volatile bool _isLeaving;
    // Its connection has ended, so it doesn't rebuffer.
    private volatile bool _hasEnded;
    private volatile bool _isDisposed;
    // While it rebuffers, the ticks of audio it waits for; 0 otherwise.
    private long _waitingTicks;
    // The latest gains, which the equalizer starts with once the channel exists. Under the gate.
    private float[] _bands;
    private int _equalizer;
    // The bands below half the channel's rate: the peak EQ takes no band at or above it.
    private int _bandCount;

    protected MixerSource(BassEngine engine, float[] bands)
    {
        _engine = engine;
        _bands = bands;
        _stalled = (_, _, data, _) =>
        {
            if (data == 0)
                Stall();
            // Audio again. Unpausing a channel that's still empty raises neither.
            else if (!Move(RunOut, Plays))
                Move(PlaysOut, Plays);
        };
        _fadedOut = (_, _, _, _) => ThreadPool.QueueUserWorkItem(_ => Dispose());
    }

    public abstract long Decoded { get; }
    public TimeSpan Buffered => TimeSpan.FromSeconds(BufferedSeconds);
    public TimeSpan RebufferLevel { get; set; } = TimeSpan.FromSeconds(StartSeconds);

    public TimeSpan? WaitingFor
    {
        get
        {
            var ticks = Interlocked.Read(ref _waitingTicks);
            return ticks == 0 ? null : TimeSpan.FromTicks(ticks);
        }
    }

    public bool IsReady => Volatile.Read(ref _isReady) != 0;
    public bool IsHeard => _engine.IsCurrent(this) && !HasRunOut;
    // Replaced and PlaysOut count too.
    public bool HasRunOut => Volatile.Read(ref _state) % States != Plays;
    public bool IsLeaving => _isLeaving;
    public bool HasEnded => _hasEnded;

    public event Action? Ready;
    public event Action? Playing;
    public event Action? Stalled;
    public event Action? Resumed;
    public event Action? Unsupported;
    public event Action<string>? TitleChanged;

    // Holds the writes and what they change against Dispose.
    protected Lock Gate { get; } = new();
    protected int Channel { get; private set; }
    protected bool IsDisposed => _isDisposed;
    protected abstract double BufferedSeconds { get; }

    public abstract ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellation);

    public void SetBands(float[] bands)
    {
        lock (Gate)
        {
            _bands = bands;
            if (_equalizer != 0)
                ApplyBands();
        }
    }

    public void Play()
    {
        BassMix.ChannelFlags(Channel, BassFlags.Default, BassFlags.MixerChanPause);
        Raise(() => Playing?.Invoke());
    }

    public void PlayOut()
    {
        _hasEnded = true;
        // A stall reads it after it has counted the stream as run out, so one of the two takes over.
        Interlocked.MemoryBarrier();
        CheckRebuffered();
        _engine.TakeOver();
    }

    public void Leave()
    {
        _isLeaving = true;
        PlayOut();
    }

    // In TakeOver, before it replaces a stream that has run out. False when the stream has played on
    // after rebuffering first.
    public bool TryReplace() => Move(RunOut, Replaced);

    // In TakeOver, when it couldn't replace the stream after all.
    public void KeepAfterAll() => Move(Replaced, RunOut);

    // In TakeOver, before Play.
    public void FadeIn(long length) => Fade(0, 1, length);

    // In TakeOver. Freed once it's silent.
    public void FadeOut(long length)
    {
        // Below 1 while it still fades in. Without an envelope, BASS leaves it as it is.
        var level = 1f;
        BassMix.ChannelGetEnvelopePosition(Channel, MixEnvelope.Volume, ref level);
        Fade(level, 0, length);
        BassMix.ChannelSetSync(Channel, SyncFlags.MixerEnvelope | SyncFlags.Mixtime | SyncFlags.Onetime, (long)MixEnvelope.Volume, _fadedOut);
    }

    public void Dispose()
    {
        lock (Gate)
        {
            if (_isDisposed)
                return;
            _isDisposed = true;
            if (Channel != 0)
                ManagedBass.Bass.StreamFree(Channel);
            // Freed with the channel, and BASS may give its handle to another stream's.
            _equalizer = 0;
            Release();
        }
        _engine.Remove(this);
    }

    // Under the gate.
    protected void Attach(int channel)
    {
        Channel = channel;
        var info = ManagedBass.Bass.ChannelGetInfo(channel);
        _bandCount = Centers.Count(center => center < info.Frequency / 2f);
        _equalizer = ManagedBass.Bass.ChannelSetFX(channel, EffectType.PeakEQ, 0);
        ApplyBands();
        _engine.Add(channel);
        // A mixer sync can only be set on a channel that's in the mixer already.
        BassMix.ChannelSetSync(channel, SyncFlags.Stalled | SyncFlags.Mixtime, 0, _stalled);
    }

    // Outside the gate: the core's handlers take its lock, under which it disposes streams.
    protected void CheckReady()
    {
        CheckRebuffered();
        if (IsReady || BufferedSeconds < StartSeconds)
            return;
        // Both a write and the thread that creates the channel check it.
        if (Interlocked.CompareExchange(ref _isReady, 1, 0) != 0)
            return;
        Raise(() => Ready?.Invoke());
        _engine.TakeOver();
    }

    protected void RaiseUnsupported() => Raise(() => Unsupported?.Invoke());

    protected void RaiseTitleChanged(string title) => Raise(() => TitleChanged?.Invoke(title));

    // What Dispose wakes or frees besides the channel, under the gate.
    protected virtual void Release()
    {
    }

    // On the mixer thread. A stream that's still current once a ready one has had the chance to
    // replace it, and whose connection is open, rebuffers: paused in the mixer, it waits for its
    // level. The pause comes before the level is set, so a check that sees the level unpauses it after
    // the pause. A write may have checked before the level was set, so it's checked again from here.
    private void Stall()
    {
        Move(Plays, States + RunOut);
        _engine.TakeOver();
        if (_hasEnded || !_engine.IsCurrent(this))
            return;
        BassMix.ChannelFlags(Channel, BassFlags.MixerChanPause, BassFlags.MixerChanPause);
        Interlocked.Exchange(ref _waitingTicks, RebufferLevel.Ticks);
        Raise(() => Stalled?.Invoke());
        ThreadPool.QueueUserWorkItem(_ => CheckRebuffered());
    }

    // Plays on once the level is buffered, or once its connection has ended, with a short fade-in
    // where the channel would otherwise start mid-wave. A check claims only the stall it read, so it
    // loses to another check, to a later stall, and to TakeOver replacing it. The level stays until
    // a claim, so if TakeOver hands the stream back, the next check plays it on. The channel stays
    // paused until the claim's done, so no new stall can set another level in between. Once its
    // connection has ended, it may have nothing left to play, and then no sync comes: it counts as
    // run out again unless audio has flowed, so the next stream can still replace it, and as another
    // stall, so no check that read this one can claim it.
    private void CheckRebuffered()
    {
        var state = Volatile.Read(ref _state);
        var waiting = Interlocked.Read(ref _waitingTicks);
        if (state % States != RunOut || waiting == 0)
            return;
        var hasEnded = _hasEnded;
        var level = TimeSpan.FromTicks(waiting);
        if (!hasEnded && BufferedSeconds < level.TotalSeconds)
            return;
        var claimed = state - RunOut + (hasEnded ? PlaysOut : Plays);
        if (Interlocked.CompareExchange(ref _state, claimed, state) != state)
            return;
        Interlocked.Exchange(ref _waitingTicks, 0);
        FadeIn(_engine.ResumeFadeBytes);
        BassMix.ChannelFlags(Channel, BassFlags.Default, BassFlags.MixerChanPause);
        if (hasEnded && Move(PlaysOut, States + RunOut))
            _engine.TakeOver();
        Raise(() => Resumed?.Invoke());
    }

    // Under the gate.
    private void ApplyBands()
    {
        for (var band = 0; band < _bandCount; band++)
        {
            var parameters = new PeakEQParameters
            {
                lBand = band,
                fBandwidth = 1,
                fCenter = Centers[band],
                fGain = _bands[band],
            };
            ManagedBass.Bass.FXSetParameters(_equalizer, parameters);
        }
    }

    // Keeps the count of stalls, unless `to` adds States to it.
    private bool Move(int from, int to)
    {
        while (true)
        {
            var state = Volatile.Read(ref _state);
            if (state % States != from)
                return false;
            if (Interlocked.CompareExchange(ref _state, state - from + to, state) == state)
                return true;
        }
    }

    // An envelope starts in the mix where it's set, and its last level holds after it.
    private void Fade(float from, float to, long length)
    {
        MixerNode[] nodes = [new() { Position = 0, Value = from }, new() { Position = length, Value = to }];
        BassMix.ChannelSetEnvelope(Channel, MixEnvelope.Volume, nodes, nodes.Length);
    }

    // Never raised on the caller's thread, which can be the mixer's, inside a sync.
    private void Raise(Action raise) => ThreadPool.QueueUserWorkItem(_ =>
    {
        if (!_isDisposed)
            raise();
    });
}
