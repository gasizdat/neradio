using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Neradio.App.Tests.Harness;

// The WebView's DevTools protocol, on WebView2's debugging port or on the phone's forwarded socket.
internal sealed class Cdp : IAsyncDisposable
{
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    private readonly ClientWebSocket _socket = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> _calls = new();
    private readonly CancellationTokenSource _closing = new();
    private Task _receiving = Task.CompletedTask;
    private int _lastId;

    private Cdp(string url) => Url = url;

    public string Url { get; }

    // The app's page, once the WebView has opened it, and not the one at the given URL, which has ended.
    public static async Task<Cdp> ConnectAsync(int port, TimeSpan timeout, string? endedUrl = null)
    {
        using var http = new HttpClient();
        var deadline = DateTime.UtcNow + timeout;
        while (true)
        {
            var debuggerUrl = await PageUrlAsync(http, port, endedUrl);
            if (debuggerUrl is not null)
            {
                var cdp = new Cdp(debuggerUrl);
                await cdp._socket.ConnectAsync(new Uri(debuggerUrl), CancellationToken.None);
                cdp._receiving = cdp.ReceiveAsync();
                return cdp;
            }
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"No page on the DevTools port {port}.");
            await Task.Delay(250);
        }
    }

    public async Task<JsonElement> SendAsync(string method, object? parameters = null)
    {
        var id = Interlocked.Increment(ref _lastId);
        var call = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _calls[id] = call;
        var message = JsonSerializer.SerializeToUtf8Bytes(new { id, method, @params = parameters ?? new { } });
        await _socket.SendAsync(message, WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);
        return await call.Task.WaitAsync(CallTimeout);
    }

    // The script's value, awaited when it's a promise. A script that throws fails the test.
    public async Task<JsonElement> EvaluateAsync(string script)
    {
        var result = await SendAsync("Runtime.evaluate", new { expression = script, awaitPromise = true, returnByValue = true });
        if (result.TryGetProperty("exceptionDetails", out var exception))
            throw new InvalidOperationException($"The script threw: {exception}\n{script}");
        var value = result.GetProperty("result");
        return value.TryGetProperty("value", out var json) ? json.Clone() : default;
    }

    public async Task<T> EvaluateAsync<T>(string script)
    {
        var value = await EvaluateAsync(script);
        return value.Deserialize<T>()!;
    }

    public async Task WaitAsync(string condition, TimeSpan? timeout = null, string? what = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        while (true)
        {
            var value = await EvaluateAsync($"!!({condition})");
            if (value.ValueKind == JsonValueKind.True)
                return;
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"Timed out waiting for {what ?? condition}.");
            await Task.Delay(100);
        }
    }

    public async Task ScreenshotAsync(string path)
    {
        var bytes = await CaptureAsync();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, bytes);
    }

    public async Task<byte[]> CaptureAsync()
    {
        var result = await SendAsync("Page.captureScreenshot", new { format = "png" });
        var data = result.GetProperty("data").GetString()!;
        return Convert.FromBase64String(data);
    }

    public async ValueTask DisposeAsync()
    {
        await _closing.CancelAsync();
        _socket.Abort();
        try
        {
            await _receiving;
        }
        catch (Exception e) when (e is OperationCanceledException or WebSocketException)
        {
        }
        _socket.Dispose();
        _closing.Dispose();
    }

    private static async Task<string?> PageUrlAsync(HttpClient http, int port, string? endedUrl)
    {
        try
        {
            var json = await http.GetStringAsync($"http://localhost:{port}/json");
            var targets = JsonNode.Parse(json)!.AsArray();
            var page = targets.FirstOrDefault(target => (string?)target!["type"] == "page" && ((string?)target["url"])?.StartsWith("https://0.0.0.1/") == true && (string?)target["webSocketDebuggerUrl"] != endedUrl);
            return (string?)page?["webSocketDebuggerUrl"];
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    private async Task ReceiveAsync()
    {
        var buffer = new byte[64 * 1024];
        using var message = new MemoryStream();
        while (!_closing.IsCancellationRequested)
        {
            var part = await _socket.ReceiveAsync(buffer, _closing.Token);
            if (part.MessageType == WebSocketMessageType.Close)
                return;
            message.Write(buffer, 0, part.Count);
            if (!part.EndOfMessage)
                continue;
            var text = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
            message.SetLength(0);
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (!root.TryGetProperty("id", out var id) || !_calls.TryRemove(id.GetInt32(), out var call))
                continue;
            if (root.TryGetProperty("error", out var error))
                call.SetException(new InvalidOperationException($"DevTools error: {error}"));
            else
                call.SetResult(root.GetProperty("result").Clone());
        }
    }
}
