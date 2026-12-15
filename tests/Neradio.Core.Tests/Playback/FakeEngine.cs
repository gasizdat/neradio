using Neradio.Core.Playback.Abstractions;

namespace Neradio.Core.Tests.Playback;

sealed class FakeEngine : IAudioEngine
{
    public List<FakeAudioStream> Streams { get; } = [];
    public float Volume { get; private set; } = 1;

    public IAudioStream Open(string contentType, float[] bands)
    {
        var stream = new FakeAudioStream(contentType) { Bands = bands };
        Streams.Add(stream);
        return stream;
    }

    public void SetVolume(float volume) => Volume = volume;
}

sealed class FakeAudioStream(string contentType) : IAudioStream
{
    private readonly MemoryStream _written = new();
    private TaskCompletionSource? _room;

    public string ContentType => contentType;
    public byte[] Written => _written.ToArray();
    public bool IsStopped { get; private set; }
    public bool IsLeaving { get; private set; }
    public int PlayOuts { get; private set; }
    // While it's set, writes wait for Drain, as they do on a full buffer.
    public bool IsFull { get; set; }
    public long Decoded { get; set; }
    public TimeSpan Buffered { get; set; }
    public TimeSpan RebufferLevel { get; set; } = TimeSpan.FromSeconds(4);
    public TimeSpan? WaitingFor { get; private set; }
    // Its audio has played to the end of what's buffered, after its connection ended.
    public bool HasRunOut { get; set; }
    public bool IsHeard => !HasRunOut && WaitingFor is null && !IsStopped;
    // What it opened with, then each SetBands.
    public float[] Bands { get; set; } = [];

    public event Action? Ready;
    public event Action? Playing;
    public event Action? Stalled;
    public event Action? Resumed;
    public event Action? Unsupported;
    public event Action<string>? TitleChanged;

    public void BeReady() => Ready?.Invoke();

    public void Play() => Playing?.Invoke();

    // Stall and Resume change the stream at once. Each raises its event only when told to, so a
    // test can deliver them in either order, as the engine's thread pool can.
    public void Stall(bool raise = true)
    {
        WaitingFor = RebufferLevel;
        if (raise)
            RaiseStalled();
    }

    public void Resume(bool raise = true)
    {
        WaitingFor = null;
        if (raise)
            RaiseResumed();
    }

    public void RaiseStalled() => Stalled?.Invoke();

    public void RaiseResumed() => Resumed?.Invoke();

    public void RejectFormat() => Unsupported?.Invoke();

    public void ChangeTitle(string title) => TitleChanged?.Invoke(title);

    public void Drain()
    {
        IsFull = false;
        _room?.TrySetResult();
    }

    public async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellation)
    {
        if (IsFull)
        {
            var room = new TaskCompletionSource();
            _room = room;
            using var registration = cancellation.Register(() => room.TrySetCanceled(cancellation));
            await room.Task.ConfigureAwait(false);
        }
        _written.Write(data.Span);
    }

    public void SetBands(float[] bands) => Bands = bands;

    public void PlayOut() => PlayOuts++;

    public void Leave() => IsLeaving = true;

    public void Dispose() => IsStopped = true;
}
