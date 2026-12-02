using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using NAudio.CoreAudioApi;
using Windows.Media.Control;

namespace Neradio.App.Tests.Harness;

// The Windows app, unpackaged, started from its build folder. Its WebView keeps its own profile in the
// test's folder too, beside the data.
internal sealed class WindowsApp : AppSession
{
    private const int DevToolsPort = 9335;
    private const int FileNameBox = 1148;
    private const int OkButton = 1;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "neradio-app-tests", Guid.NewGuid().ToString("N"));
    private Process? _process;
    private CancellationTokenSource? _listening;

    public override Platform Platform => Platform.Windows;

    private string DataFolder => Path.Combine(_folder, "data");

    private string StationList => Path.Combine(_folder, "stations.json");

    public override Task<byte[]?> ReadDataAsync(string name)
    {
        var path = Path.Combine(DataFolder, name);
        var bytes = File.Exists(path) ? File.ReadAllBytes(path) : null;
        return Task.FromResult(bytes);
    }

    public override Task<string[]> ListDataAsync(string folder)
    {
        var path = Path.Combine(DataFolder, folder);
        string[] names = Directory.Exists(path) ? Directory.GetFiles(path).Select(Path.GetFileName).OfType<string>().ToArray() : [];
        return Task.FromResult(names);
    }

    public override Task UseLayoutAsync(bool desktop) => ResizeAsync(desktop ? 1200 : 700);

    // The window sized so the page is that many CSS pixels wide.
    public async Task ResizeAsync(int width)
    {
        var window = _process!.MainWindowHandle;
        var scale = await Page.EvaluateAsync<double>("devicePixelRatio");
        for (var attempt = 0; attempt < 3; attempt++)
        {
            Native.GetWindowRect(window, out var bounds);
            var inner = await Page.EvaluateAsync<int>("innerWidth");
            if (inner == width)
                return;
            var outer = bounds.Right - bounds.Left + (int)Math.Round((width - inner) * scale);
            Native.MoveWindow(window, bounds.Left, bounds.Top, outer, (int)(900 * scale), true);
            await Page.WaitAsync($"innerWidth !== {inner}", TimeSpan.FromSeconds(5));
        }
        Assert.Equal(width, await Page.EvaluateAsync<int>("innerWidth"));
    }

    public override async Task<MediaInfo?> MediaControlsAsync()
    {
        var session = await MediaSessionAsync();
        if (session is null)
            return null;
        var properties = await session.TryGetMediaPropertiesAsync();
        var hasPicture = false;
        if (properties.Thumbnail is { } thumbnail)
        {
            using var picture = await thumbnail.OpenReadAsync();
            hasPicture = picture.Size > 0;
        }
        return new MediaInfo(properties.Title, properties.Artist, hasPicture);
    }

    public override async Task<bool> MediaControlsShowPlayingAsync()
    {
        var session = await MediaSessionAsync();
        var playback = session?.GetPlaybackInfo();
        return playback?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
    }

    // The app's own session's button, not the keyboard's media key, which goes to whichever app
    // Windows picks.
    public override async Task PressPlayPauseAsync()
    {
        var session = await MediaSessionAsync();
        Assert.True(await session!.TryTogglePlayPauseAsync(), "Windows' media controls didn't take the press.");
    }

    // The picker's dialog belongs to a broker, not to the app, and takes the file's path in its name
    // box with no focus needed.
    public override async Task ChooseImageAsync(string fileName, byte[] picture)
    {
        var folder = Path.Combine(_folder, "pictures");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, fileName);
        await File.WriteAllBytesAsync(path, picture);
        await ClickAsync(".sheet .btn", "Choose image…");
        var dialog = await FindDialogAsync();
        var nameBox = Native.GetDlgItem(dialog, FileNameBox);
        var comboBox = Native.FindWindowEx(nameBox, 0, "ComboBox", null);
        var edit = Native.FindWindowEx(comboBox, 0, "Edit", null);
        Native.SendMessage(edit, Native.SetText, 0, path);
        var ok = Native.GetDlgItem(dialog, OkButton);
        Native.SendMessage(ok, Native.Click, 0, null);
    }

    protected override Task SeedAsync(byte[] stations, IReadOnlyDictionary<string, byte[]> data)
    {
        Directory.CreateDirectory(DataFolder);
        File.WriteAllBytes(StationList, stations);
        foreach (var (name, bytes) in data)
        {
            var path = Path.Combine(DataFolder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
        }
        return Task.CompletedTask;
    }

    protected override async Task StartAsync()
    {
        var start = new ProcessStartInfo(AppTarget.WindowsApp)
        {
            UseShellExecute = false,
            // All three, or an app left running would hold the test host's own, and dotnet test with it.
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList = { "--data", DataFolder, "--stations", StationList },
        };
        start.Environment["WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS"] = $"--remote-debugging-port={DevToolsPort}";
        start.Environment["WEBVIEW2_USER_DATA_FOLDER"] = Path.Combine(_folder, "webview");
        _process = Process.Start(start)!;
        _process.OutputDataReceived += (_, line) =>
        {
            if (line.Data is { } text)
                Log.Add(text);
        };
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
        _listening = new CancellationTokenSource();
        var process = _process.Id;
        var listening = _listening.Token;
        _ = Task.Run(() => Listen(process, listening));
        var page = await Cdp.ConnectAsync(DevToolsPort, TimeSpan.FromSeconds(60));
        await OpenAsync(page);
    }

    protected override async Task StopAsync()
    {
        if (_process is null)
            return;
        await ClosePageAsync();
        await _listening!.CancelAsync();
        _process.CloseMainWindow();
        if (!_process.WaitForExit(TimeSpan.FromSeconds(10)))
            _process.Kill(entireProcessTree: true);
        _process.Dispose();
        _process = null;
    }

    // The WebView's own processes let go of its profile a moment after the app exits.
    protected override async Task CleanUpAsync()
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                Directory.Delete(_folder, recursive: true);
                return;
            }
            catch (IOException) when (attempt < 60)
            {
                await Task.Delay(250);
            }
        }
    }

    // A copy of the app the user plays at the same time would have a session too, which the tests must
    // neither read nor press.
    private static async Task<GlobalSystemMediaTransportControlsSession?> MediaSessionAsync()
    {
        var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        var sessions = manager
            .GetSessions()
            .Where(session => session.SourceAppUserModelId.Contains("Neradio.App", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        Assert.True(sessions.Length <= 1, "Another Neradio.App is in Windows' media controls: close it for the app tests.");
        return sessions.FirstOrDefault();
    }

    private static async Task<nint> FindDialogAsync()
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            nint dialog = 0;
            Native.EnumWindows((window, _) =>
            {
                var name = new StringBuilder(32);
                Native.GetClassName(window, name, name.Capacity);
                if (name.ToString() != "#32770" || !Native.IsWindowVisible(window) || Native.GetDlgItem(window, FileNameBox) == 0)
                    return true;
                dialog = window;
                return false;
            }, 0);
            if (dialog != 0)
                return dialog;
            await Task.Delay(100);
        }
        throw new TimeoutException("No file picker opened.");
    }

    // The app's audio session's peak, every 20 ms, as BASS plays to the default device.
    private void Listen(int process, CancellationToken listening)
    {
        using var devices = new MMDeviceEnumerator();
        using var device = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        AudioSessionControl? session = null;
        while (!listening.IsCancellationRequested)
        {
            if (session is null)
            {
                device.AudioSessionManager.RefreshSessions();
                var sessions = device.AudioSessionManager.Sessions;
                session = Enumerable
                    .Range(0, sessions.Count)
                    .Select(index => sessions[index])
                    .FirstOrDefault(each => each.GetProcessID == (uint)process);
            }
            Ear.Add(session?.AudioMeterInformation.MasterPeakValue ?? 0);
            Thread.Sleep(20);
        }
    }

    private static class Native
    {
        public const int SetText = 0x000C;
        public const int Click = 0x00F5;

        public delegate bool EnumWindowsProc(nint window, nint parameter);

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        public static extern bool MoveWindow(nint window, int x, int y, int width, int height, bool repaint);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(nint window, out Rect rect);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc callback, nint parameter);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(nint window, StringBuilder name, int capacity);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(nint window);

        [DllImport("user32.dll")]
        public static extern nint GetDlgItem(nint dialog, int id);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern nint FindWindowEx(nint parent, nint after, string? className, string? title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern nint SendMessage(nint window, int message, nint wParam, string? lParam);
    }
}
