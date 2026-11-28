namespace Neradio.Core.Playback.Abstractions;

// One connection's audio in the engine. Disposing it stops its audio at once, even while it leaves;
// it raises no event after that, and drops what's written. Disposing it again, or after the engine
// has freed it, does nothing. The events can come on any thread.
public interface IAudioStream : IDisposable
{
    // How far decoding has got, counted in the bytes written.
    long Decoded { get; }

    // Raised once, when the stream's audio starts to play.
    event Action? Playing;
    event Action? Unsupported;
    // An Ogg stream's title, raised when decoding reaches the track that carries it.
    event Action<string>? TitleChanged;

    // Completes once the stream's buffer, 60 seconds of audio, has room for the data.
    ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellation);

    // For a switch to another station: the stream plays on from its buffer until the next stream
    // opened is ready, then fades out as that one fades in, and the engine frees it. If its buffer
    // runs out first, it falls silent, and the next one starts without a fade.
    void Leave();
}
