namespace Neradio.App.Tests.Harness;

// The debug build's DebugPlayback lines, as they arrive: standard output on Windows, logcat on the
// phone. Each is "neradio HH:mm:ss.fff <text>", kept as its text.
internal sealed class AppLog
{
    private const string Prefix = "neradio ";

    private readonly Lock _gate = new();
    private readonly List<string> _lines = [];

    public event Action<string>? Added;

    public int Count
    {
        get
        {
            lock (_gate)
                return _lines.Count;
        }
    }

    public void Add(string line)
    {
        var at = line.IndexOf(Prefix, StringComparison.Ordinal);
        if (at < 0)
            return;
        // After the prefix and the time.
        var text = line[(at + Prefix.Length)..];
        var space = text.IndexOf(' ');
        text = space < 0 ? text : text[(space + 1)..];
        lock (_gate)
            _lines.Add(text);
        Added?.Invoke(text);
    }

    // A line from the one at index on, such as "state: Playing".
    public async Task WaitForAsync(string text, int from = 0, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(20));
        while (true)
        {
            lock (_gate)
            {
                if (_lines.Skip(from).Contains(text))
                    return;
            }
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"No \"{text}\" in the app's log.");
            await Task.Delay(50);
        }
    }
}
