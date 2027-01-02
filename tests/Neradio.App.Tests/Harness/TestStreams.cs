using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Neradio.App.Tests.Harness;

// The test stations, served from the PC: the engine tests' tones, looped for ever at their bitrate
// after a burst, and a logo. The phone reaches them on its own localhost through adb reverse.
//   /tone.mp3, /high.mp3   a 440 Hz and a 660 Hz tone; ?delay=<ms> holds the answer back that long
//   /titles.mp3            the 440 Hz tone with ICY titles: Titles[0], then Titles[1] 4 s of audio later
//   /slow.mp3              the 440 Hz tone with no burst, at the share of its bitrate Share says
//   /logo.png, /logo.webp, /logo.svg  a 256 px picture
//   /broken.svg            the SVG cut off in the middle
//   /large.svg             the SVG with a 5 MiB comment in it, more than the app draws
//   /huge.png              the PNG with 5 MiB after it, more than the app loads of a logo
//   /locked.mp3            401 Unauthorized, as a stream whose listener key has expired
//   /list.json             List, a station list a test adds by its address; not found while it's null
//   /switched.png          the PNG while HasSwitchedLogo is set; not found otherwise
// A request with no User-Agent is refused, as some stations' and logos' servers do.
internal sealed class TestStreams : IDisposable
{
    // 64 kbps, as make-audio.cs encodes them.
    private const int BytesPerSecond = 8000;
    private const int BurstSeconds = 10;

    // /titles.mp3's titles, in the order it sends them.
    public static readonly string[] Titles = ["Artist A - Song 1", "Artist B - Song 2"];

    private readonly HttpListener _listener = new();
    private readonly Dictionary<string, byte[]> _audio;
    private readonly byte[] _titled;
    private readonly byte[] _logo = TestPictures.Png(256, 256);
    private readonly byte[] _webpLogo = TestPictures.Webp(256, 256);
    private readonly byte[] _svgLogo = Encoding.UTF8.GetBytes("""<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256"><rect width="256" height="256" fill="red"/></svg>""");
    private readonly byte[] _brokenSvgLogo = Encoding.UTF8.GetBytes("""<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256"><rect width="256" """);
    private readonly byte[] _largeSvgLogo = Encoding.UTF8.GetBytes($"""<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256"><!--{new string('x', 5 * 1024 * 1024)}--><rect width="256" height="256" fill="red"/></svg>""");
    // A decoder stops at the picture's end, so without a limit it would show.
    private readonly byte[] _hugeLogo = [.. TestPictures.Png(256, 256), .. new byte[5 * 1024 * 1024]];
    private CancellationTokenSource _drop = new();
    private int _listRequests;
    private readonly ConcurrentQueue<string> _requested = new();

    private TestStreams()
    {
        Port = FreePort();
        _listener.Prefixes.Add($"http://localhost:{Port}/");
        _listener.Start();
        var folder = Path.Combine(AppContext.BaseDirectory, "Audio");
        _audio = new()
        {
            ["/tone.mp3"] = File.ReadAllBytes(Path.Combine(folder, "tone.mp3")),
            ["/high.mp3"] = File.ReadAllBytes(Path.Combine(folder, "high.mp3")),
        };
        _titled = WithTitles(_audio["/tone.mp3"]);
        _ = ServeAsync();
    }

    public static TestStreams Shared { get; } = new();

    public int Port { get; }

    // From 0 to 1, read as /slow.mp3 sends, so a change applies to the connection that's open.
    public double Share { get; set; } = 1;

    public byte[]? List { get; set; }

    public int ListRequests => Volatile.Read(ref _listRequests);

    public bool HasSwitchedLogo { get; set; }

    // Of that path and query.
    public int Requests(string path) => _requested.Count(requested => requested == path);

    public string Url(string path) => $"http://localhost:{Port}{path}";

    // Ends /slow.mp3's connections, as a lost link does. The old source isn't disposed, as a request that
    // has just begun may still read its token.
    public void Drop()
    {
        var dropped = Interlocked.Exchange(ref _drop, new CancellationTokenSource());
        dropped.Cancel();
    }

    public void Dispose() => _listener.Close();

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private async Task ServeAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
            _ = Task.Run(() => AnswerAsync(context));
        }
    }

    private async Task AnswerAsync(HttpListenerContext context)
    {
        var response = context.Response;
        try
        {
            var path = context.Request.Url!.AbsolutePath;
            _requested.Enqueue(context.Request.Url.PathAndQuery);
            if (context.Request.QueryString["delay"] is { } delay)
                await Task.Delay(int.Parse(delay));
            switch (path)
            {
                case var _ when string.IsNullOrEmpty(context.Request.UserAgent):
                    response.StatusCode = 403;
                    break;
                case "/logo.png":
                case "/switched.png" when HasSwitchedLogo:
                    response.ContentType = "image/png";
                    await response.OutputStream.WriteAsync(_logo);
                    break;
                case "/logo.webp":
                    response.ContentType = "image/webp";
                    await response.OutputStream.WriteAsync(_webpLogo);
                    break;
                case "/logo.svg":
                    response.ContentType = "image/svg+xml";
                    await response.OutputStream.WriteAsync(_svgLogo);
                    break;
                case "/broken.svg":
                    response.ContentType = "image/svg+xml";
                    await response.OutputStream.WriteAsync(_brokenSvgLogo);
                    break;
                case "/large.svg":
                    response.ContentType = "image/svg+xml";
                    await response.OutputStream.WriteAsync(_largeSvgLogo);
                    break;
                case "/huge.png":
                    response.ContentType = "image/png";
                    await response.OutputStream.WriteAsync(_hugeLogo);
                    break;
                case "/locked.mp3":
                    response.StatusCode = 401;
                    break;
                case "/list.json":
                    Interlocked.Increment(ref _listRequests);
                    if (List is { } list)
                    {
                        response.ContentType = "application/json";
                        await response.OutputStream.WriteAsync(list);
                    }
                    else
                    {
                        response.StatusCode = 404;
                    }
                    break;
                case "/titles.mp3":
                    response.ContentType = "audio/mpeg";
                    response.AddHeader("icy-metaint", $"{BytesPerSecond}");
                    response.SendChunked = true;
                    await LoopAsync(_titled, response.OutputStream, BurstSeconds, () => 1, CancellationToken.None);
                    break;
                case "/slow.mp3":
                    response.ContentType = "audio/mpeg";
                    response.SendChunked = true;
                    var dropped = Volatile.Read(ref _drop).Token;
                    await LoopAsync(_audio["/tone.mp3"], response.OutputStream, 0, () => Share, dropped);
                    break;
                case var _ when _audio.TryGetValue(path, out var audio):
                    response.ContentType = "audio/mpeg";
                    response.SendChunked = true;
                    await LoopAsync(audio, response.OutputStream, BurstSeconds, () => 1, CancellationToken.None);
                    break;
                default:
                    response.StatusCode = 404;
                    break;
            }
            response.Close();
        }
        // The app hung up, as it does when it stops a station, or the test dropped the connection.
        catch (Exception e) when (e is HttpListenerException or IOException or ObjectDisposedException or OperationCanceledException)
        {
            response.Abort();
        }
    }

    // Ten minutes of the audio with a metadata block after each second of it, so a test is over before
    // the first title comes round again.
    private static byte[] WithTitles(byte[] audio)
    {
        using var stream = new MemoryStream();
        for (var second = 0; second < 600; second++)
        {
            for (var at = 0; at < BytesPerSecond; at++)
                stream.WriteByte(audio[(second * BytesPerSecond + at) % audio.Length]);
            var title = second switch { 0 => Titles[0], 4 => Titles[1], _ => null };
            var block = MetadataBlock(title);
            stream.Write(block);
        }
        return stream.ToArray();
    }

    // Its length in 16s, then the title padded to it; a zero length alone when there's no update.
    private static byte[] MetadataBlock(string? title)
    {
        if (title is null)
            return [0];
        var text = Encoding.UTF8.GetBytes($"StreamTitle='{title}';");
        var length = (text.Length + 15) / 16;
        var block = new byte[1 + length * 16];
        block[0] = (byte)length;
        text.CopyTo(block, 1);
        return block;
    }

    // The bytes due are counted from a clock that a correction of the PC's time can't move, not from the
    // delays, which run long.
    private static async Task LoopAsync(byte[] audio, Stream output, int burstSeconds, Func<double> share, CancellationToken dropped)
    {
        var due = (double)burstSeconds * BytesPerSecond;
        var counted = Stopwatch.GetTimestamp();
        var at = 0;
        while (true)
        {
            var now = Stopwatch.GetTimestamp();
            var elapsed = Stopwatch.GetElapsedTime(counted, now);
            counted = now;
            due += elapsed.TotalSeconds * BytesPerSecond * share();
            while (due >= 1)
            {
                var length = (int)Math.Min(audio.Length - at, due);
                var piece = audio.AsMemory(at, length);
                await output.WriteAsync(piece, dropped);
                due -= length;
                at = (at + length) % audio.Length;
            }
            await output.FlushAsync(dropped);
            await Task.Delay(100, dropped);
        }
    }
}
