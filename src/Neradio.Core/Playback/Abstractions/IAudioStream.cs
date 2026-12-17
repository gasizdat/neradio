namespace Neradio.Core.Playback.Abstractions;

// One connection's audio in the engine. Disposing it stops its audio at once, even while it leaves;
// it raises no event after that, and drops what's written. Disposing it again, or after the engine
// has freed it, does nothing. The events can come on any thread.
public interface IAudioStream : IDisposable
{
    // How far decoding has got, counted in the bytes written.
    long Decoded { get; }
    // The audio buffered ahead of what's heard.
    TimeSpan Buffered { get; }
    // How much audio the next stall waits for: 4 seconds until it's set.
    TimeSpan RebufferLevel { get; set; }
    // While the stream rebuffers, how much audio it waits for, which was RebufferLevel at the stall.
    TimeSpan? WaitingFor { get; }
    // Its audio is what plays: it has neither run out nor stalled.
    bool IsHeard { get; }

    // Raised once, when enough audio is buffered for the stream to start, even if the one before it
    // hasn't given way yet. It can arrive after Playing.
    event Action? Ready;
    // Raised once, when the stream's audio starts to play.
    event Action? Playing;
    // Raised when its audio runs out while it plays and its connection is open: it falls silent and
    // rebuffers. Each stall is raised once, and its Resumed can be raised before it.
    event Action? Stalled;
    // Raised when it plays on after a stall.
    event Action? Resumed;
    event Action? Unsupported;
    // An Ogg stream's title, raised when decoding reaches the track that carries it.
    event Action<string>? TitleChanged;

    // Completes once the stream's buffer, 60 seconds of audio, has room for the data.
    ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellation);

    // The equalizer's gains in dB, from −12 to +12, for the bands at 31, 62, 125, 250 and 500 Hz and
    // 1, 2, 4, 8 and 16 kHz, heard at once. A band at or above half the stream's sample rate does
    // nothing.
    void SetBands(float[] bands);

    // Its connection has ended: a stream that rebuffers plays what it has at once, and it doesn't
    // rebuffer again. A next stream takes over once its audio has run out.
    void PlayOut();

    // For a switch to another station: the stream plays on from its buffer until the next stream
    // opened is ready, then fades out as that one fades in, and the engine frees it. If its buffer
    // runs out first, it falls silent, and the next one starts without a fade. A stream that
    // rebuffers plays on at once, as PlayOut.
    void Leave();
}
