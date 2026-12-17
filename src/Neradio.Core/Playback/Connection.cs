using Neradio.Core.Playback.Abstractions;
using Neradio.Core.Stations;

namespace Neradio.Core.Playback;

// One attempt to connect to a stream, and the connection it becomes once its audio plays. Its
// token is cancelled when no data has arrived within the limit, and when the stream's format is
// unsupported. Disposing it leaves its audio playing: that's for its owner to stop.
internal sealed class Connection : IDisposable
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly IAudioEngine _engine;
    private readonly CancellationTokenSource _stall;
    private readonly CancellationTokenSource _cancel;
    // ICY titles, each with how many bytes of audio came before it.
    private readonly Queue<(long At, string Title)> _titles = new();
    // Its audio can outlive it, and the engine can still reject that audio's format. Holds its bands
    // against its audio opening, too.
    private readonly Lock _gate = new();
    private TimeSpan _limit = Limit;
    private long _written;
    private volatile bool _isUnsupported;
    private bool _isDisposed;
    private float[] _bands = Preset.Flat.Bands;

    public Connection(IAudioEngine engine, TimeProvider time, Station station, CancellationToken cancellation)
    {
        _engine = engine;
        Station = station;
        _stall = new CancellationTokenSource(Limit, time);
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellation, _stall.Token);
    }

    public Station Station { get; }
    public CancellationToken Token => _cancel.Token;
    public IAudioStream? Audio { get; private set; }
    public bool IsUnsupported => _isUnsupported;
    // A timestamp of the time provider.
    public long? PlayingSince { get; set; }
    // The engine can decode an Ogg title before the audio that carries it plays.
    public string? WaitingTitle { get; set; }

    public event Action? Ready;
    public event Action? Playing;
    public event Action? Stalled;
    public event Action? Resumed;
    // An Ogg title, which the engine raises when decoding reaches it.
    public event Action<string>? TitleChanged;

    public void Open(string contentType)
    {
        lock (_gate)
            Audio = _engine.Open(contentType, _bands);
        Audio.Ready += () => Ready?.Invoke();
        Audio.Playing += () => Playing?.Invoke();
        Audio.Stalled += () => Stalled?.Invoke();
        Audio.Resumed += () => Resumed?.Invoke();
        Audio.Unsupported += Reject;
        Audio.TitleChanged += title => TitleChanged?.Invoke(title);
    }

    // Its audio's, or the ones its audio opens with. Also once it's disposed, as its audio plays on.
    public void SetBands(float[] bands)
    {
        lock (_gate)
        {
            _bands = bands;
            Audio?.SetBands(bands);
        }
    }

    // HLS data arrives a segment at a time, so its limit counts the playlist's target duration too.
    public void AllowFor(TimeSpan targetDuration) => _limit = Limit + targetDuration;

    public void Received() => _stall.CancelAfter(_limit);

    // A full buffer isn't a stall: the limit only runs while the connection waits for data.
    public async ValueTask WriteAsync(ReadOnlyMemory<byte> audio)
    {
        _stall.CancelAfter(Timeout.InfiniteTimeSpan);
        await Audio!.WriteAsync(audio, Token).ConfigureAwait(false);
        _written += audio.Length;
        _stall.CancelAfter(_limit);
    }

    public void AddTitle(string title)
    {
        lock (_titles)
            _titles.Enqueue((_written, title));
    }

    // Takes out, in order, the titles whose audio decoding has reached.
    public string[] ReachedTitles(long decoded)
    {
        lock (_titles)
        {
            var reached = new List<string>();
            while (_titles.TryPeek(out var next) && next.At <= decoded)
            {
                _titles.Dequeue();
                reached.Add(next.Title);
            }
            return reached.ToArray();
        }
    }

    public void Reject()
    {
        lock (_gate)
        {
            if (_isDisposed)
                return;
            _isUnsupported = true;
            _cancel.Cancel();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _isDisposed = true;
            _cancel.Dispose();
            _stall.Dispose();
        }
    }
}
