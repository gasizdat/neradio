using System.Net;
using System.Net.Sockets;

namespace Neradio.App.Tests.Harness;

// The test stations, served from the PC: the engine tests' tones, looped for ever at their bitrate
// after a burst, and a logo. The phone reaches them on its own localhost through adb reverse.
//   /tone.mp3, /high.mp3   a 440 Hz and a 660 Hz tone; ?delay=<ms> holds the answer back that long
//   /logo.png              a 256 px picture
internal sealed class TestStreams : IDisposable
{
    // 64 kbps, as make-audio.cs encodes them.
    private const int BytesPerSecond = 8000;
    private const int BurstSeconds = 10;

    private readonly HttpListener _listener = new();
    private readonly Dictionary<string, byte[]> _audio;
    private readonly byte[] _logo = TestPictures.Png(256, 256);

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
        _ = ServeAsync();
    }

    public static TestStreams Shared { get; } = new();

    public int Port { get; }

    public string Url(string path) => $"http://localhost:{Port}{path}";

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
            if (context.Request.QueryString["delay"] is { } delay)
                await Task.Delay(int.Parse(delay));
            if (path == "/logo.png")
            {
                response.ContentType = "image/png";
                await response.OutputStream.WriteAsync(_logo);
            }
            else if (_audio.TryGetValue(path, out var audio))
            {
                response.ContentType = "audio/mpeg";
                response.SendChunked = true;
                await LoopAsync(audio, response.OutputStream);
            }
            else
            {
                response.StatusCode = 404;
            }
            response.Close();
        }
        // The app hung up, as it does when it stops a station.
        catch (Exception e) when (e is HttpListenerException or IOException or ObjectDisposedException)
        {
            response.Abort();
        }
    }

    private static async Task LoopAsync(byte[] audio, Stream output)
    {
        var sent = 0L;
        var started = DateTime.UtcNow;
        var at = 0;
        while (true)
        {
            var elapsed = DateTime.UtcNow - started;
            var due = (long)((BurstSeconds + elapsed.TotalSeconds) * BytesPerSecond);
            while (sent < due)
            {
                var length = (int)Math.Min(audio.Length - at, due - sent);
                await output.WriteAsync(audio.AsMemory(at, length));
                sent += length;
                at = (at + length) % audio.Length;
            }
            await output.FlushAsync();
            await Task.Delay(100);
        }
    }
}
