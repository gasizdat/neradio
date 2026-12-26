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
    private const int DesktopWidth = 1200;
    private const int FileNameBox = 1148;
    private const int SaveNameBox = 1001;
    private const int OkButton = 1;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "neradio-app-tests", Guid.NewGuid().ToString("N"));
    private readonly List<Process> _others = [];
    private Process? _process;
    private CancellationTokenSource? _listening;

    public override Platform Platform => Platform.Windows;

    public bool IsInFront => Native.GetForegroundWindow() == _process!.MainWindowHandle;

    public bool IsMaximized => Native.IsZoomed(_process!.MainWindowHandle);

    private string DataFolder => Path.Combine(_folder, "data");

    private string StationList => Path.Combine(_folder, "stations.json");

    private string Link => Path.Combine(_folder, "link");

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

    public override Task UseLayoutAsync(bool desktop) => ResizeAsync(desktop ? DesktopWidth : 700);

    public override Task<byte[]> ScreenAsync() => Page.CaptureAsync();

    public override Task HideAsync()
    {
        Native.ShowWindow(_process!.MainWindowHandle, Native.Minimize);
        return Task.CompletedTask;
    }

    // The desktop takes the focus, and the window stays where it is.
    public override Task UnfocusAsync()
    {
        Native.SetForegroundWindow(Native.GetShellWindow());
        return Task.CompletedTask;
    }

    public override Task ReturnAsync()
    {
        var window = _process!.MainWindowHandle;
        Native.ShowWindow(window, Native.Restore);
        Native.SetForegroundWindow(window);
        return Task.CompletedTask;
    }

    public void Maximize() => Native.ShowWindow(_process!.MainWindowHandle, Native.ShowMaximized);

    // The app's file in another folder: a link to the build's, as the whole build takes hundreds of megabytes.
    // A junction, which needs no rights.
    public async Task<string> LinkAsync()
    {
        var build = Path.GetDirectoryName(AppTarget.WindowsApp)!;
        using var command = Process.Start(new ProcessStartInfo("cmd", $"/c mklink /J \"{Link}\" \"{build}\"") { CreateNoWindow = true })!;
        await command.WaitForExitAsync();
        return Path.Combine(Link, "Neradio.App.exe");
    }

    // The user starts the app again from the desktop, on the same data: this one comes to the front, and the
    // new one ends. Explorer starts it, as Windows lets only what the user is using, and what that starts,
    // take the front.
    public async Task StartAgainAsync(string path)
    {
        await UnfocusAsync();
        await ReadUntilAsync(() => Task.FromResult(IsInFront), false);
        var before = Running().Select(process => process.Id).ToArray();
        IEnumerable<Process> Started() => Running().Where(process => !before.Contains(process.Id));
        StartFromDesktop(path);
        try
        {
            await ReadUntilAsync(() => Task.FromResult(IsInFront), true);
            await ReadUntilAsync(() => Task.FromResult(Started().Count()), 0);
        }
        finally
        {
            foreach (var process in Started())
                process.Kill(entireProcessTree: true);
        }
    }

    // A further app, on data of its own that all of these share. No DevTools port, which this one has.
    public Process StartOther()
    {
        const string checkedState = "catalog.state.json";
        var folder = Path.Combine(_folder, "other");
        var data = Path.Combine(folder, "data");
        if (!Directory.Exists(data))
        {
            Directory.CreateDirectory(data);
            File.Copy(Path.Combine(DataFolder, checkedState), Path.Combine(data, checkedState));
        }
        var webView = Path.Combine(folder, "webview");
        var process = Start(data, webView, "");
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        _others.Add(process);
        return process;
    }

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

    // The keyboard's play/pause media key. With another app in Windows' media controls it could go there,
    // and play the user's music.
    public static async Task PressMediaKeyAsync()
    {
        var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        var others = manager
            .GetSessions()
            .Select(session => session.SourceAppUserModelId)
            .Where(id => !id.Contains("Neradio.App", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        Assert.SkipUnless(others.Length == 0, $"Another app is in Windows' media controls: {string.Join(", ", others)}.");
        Native.PressKey(Native.PlayPauseKey, 0, 0, 0);
        Native.PressKey(Native.PlayPauseKey, 0, Native.KeyUp, 0);
    }

    public override async Task ChooseImageAsync(string fileName, byte[] picture)
    {
        var path = await PutAsync("pictures", fileName, picture);
        await ClickAsync(".sheet .btn", "Choose image…");
        await PickAsync(path);
    }

    public override async Task ChooseListAsync(string fileName, byte[] list)
    {
        var path = await PutAsync("lists", fileName, list);
        await ClickAsync(".sheet .btn", "Choose a file");
        await PickAsync(path);
    }

    public override async Task<byte[]> ExportAsync(string fileName)
    {
        var folder = Path.Combine(_folder, "exports");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, fileName);
        await ExportToAsync(path);
        await WaitForAsync("[role=status]", $"Saved {fileName}.");
        return await File.ReadAllBytesAsync(path);
    }

    // Presses the group page's "Export" and saves to the path, which must be a new file's. The save
    // dialog, as the open one, takes the path in its name box, which sits deep in its own controls.
    // Its Save is posted: it makes the file through COM, which it can't while a sent click waits on it.
    public async Task ExportToAsync(string path)
    {
        await ClickAsync(".group-head .btn", "Export");
        var dialog = await FindDialogAsync(window => FindDescendant(window, SaveNameBox));
        var edit = FindDescendant(dialog, SaveNameBox);
        Native.SendMessage(edit, Native.SetText, 0, path);
        var save = Native.GetDlgItem(dialog, OkButton);
        Native.PostMessage(save, Native.Click, 0, 0);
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
        var webView = Path.Combine(_folder, "webview");
        _process = Start(DataFolder, webView, $"--remote-debugging-port={DevToolsPort}");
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
        // On the test PC the window opens 1424 px wide, where the desktop layout shows the Now playing pane in
        // place of the player bar that most tests read.
        await ResizeAsync(DesktopWidth);
    }

    protected override async Task StopAsync()
    {
        foreach (var other in _others)
        {
            other.Kill(entireProcessTree: true);
            other.Dispose();
        }
        _others.Clear();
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

    // The WebView's own processes let go of its profile a moment after the app exits. The link goes first, as
    // .NET 10 can't delete a folder that holds a junction.
    protected override async Task CleanUpAsync()
    {
        if (Directory.Exists(Link))
            Directory.Delete(Link);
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

    // The debug build's, also those started through a link to it, and not the user's own app.
    private static IEnumerable<Process> Running() =>
        Process
            .GetProcessesByName("Neradio.App")
            .Where(process => process.MainModule?.FileName is { } path && (path == AppTarget.WindowsApp || path.Contains("neradio-app-tests")));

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

    // The picker's dialog belongs to a broker, not to the app, and takes the file's path in its name
    // box with no focus needed.
    private static async Task PickAsync(string path)
    {
        var dialog = await FindDialogAsync(window => Native.GetDlgItem(window, FileNameBox));
        var nameBox = Native.GetDlgItem(dialog, FileNameBox);
        var comboBox = Native.FindWindowEx(nameBox, 0, "ComboBox", null);
        var edit = Native.FindWindowEx(comboBox, 0, "Edit", null);
        Native.SendMessage(edit, Native.SetText, 0, path);
        var ok = Native.GetDlgItem(dialog, OkButton);
        Native.SendMessage(ok, Native.Click, 0, null);
    }

    // The shown dialog in which the control is found.
    private static async Task<nint> FindDialogAsync(Func<nint, nint> control)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            nint dialog = 0;
            Native.EnumWindows((window, _) =>
            {
                var name = new StringBuilder(32);
                Native.GetClassName(window, name, name.Capacity);
                if (name.ToString() != "#32770" || !Native.IsWindowVisible(window) || control(window) == 0)
                    return true;
                dialog = window;
                return false;
            }, 0);
            if (dialog != 0)
                return dialog;
            await Task.Delay(100);
        }
        throw new TimeoutException("No file dialog opened.");
    }

    // Depth first, as the dialog's own controls hold it.
    private static nint FindDescendant(nint window, int id)
    {
        nint child = 0;
        while ((child = Native.FindWindowEx(window, child, null, null)) != 0)
        {
            if (Native.GetDlgCtrlID(child) == id && Native.IsWindowVisible(child))
                return child;
            var found = FindDescendant(child, id);
            if (found != 0)
                return found;
        }
        return 0;
    }

    private Process Start(string data, string webView, string browserArguments)
    {
        var start = new ProcessStartInfo(AppTarget.WindowsApp)
        {
            UseShellExecute = false,
            // All three, or an app left running would hold the test host's own, and dotnet test with it.
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList = { "--data", data, "--stations", StationList },
        };
        start.Environment["WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS"] = browserArguments;
        start.Environment["WEBVIEW2_USER_DATA_FOLDER"] = webView;
        return Process.Start(start)!;
    }

    // Through the desktop's own window, or it would be this process that starts the app.
    private void StartFromDesktop(string path)
    {
        const int desktopWindow = 8;
        const int needDispatch = 1;
        const int showNormal = 1;
        var type = Type.GetTypeFromProgID("Shell.Application")!;
        dynamic shell = Activator.CreateInstance(type)!;
        dynamic windows = shell.Windows();
        var handle = 0;
        dynamic desktop = windows.FindWindowSW(0, null, desktopWindow, ref handle, needDispatch);
        desktop.Document.Application.ShellExecute(path, $"--data \"{DataFolder}\"", Path.GetDirectoryName(path), "open", showNormal);
    }

    private async Task<string> PutAsync(string folderName, string fileName, byte[] content)
    {
        var folder = Path.Combine(_folder, folderName);
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, fileName);
        await File.WriteAllBytesAsync(path, content);
        return path;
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
        public const int ShowMaximized = 3;
        public const int Minimize = 6;
        public const int Restore = 9;
        public const byte PlayPauseKey = 0xB3;
        public const int KeyUp = 2;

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

        [DllImport("user32.dll", EntryPoint = "keybd_event")]
        public static extern void PressKey(byte key, byte scanCode, int flags, nint extraInfo);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(nint window, int command);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(nint window);

        [DllImport("user32.dll")]
        public static extern nint GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(nint window);

        [DllImport("user32.dll")]
        public static extern nint GetShellWindow();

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

        [DllImport("user32.dll")]
        public static extern int GetDlgCtrlID(nint window);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(nint window, int message, nint wParam, nint lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern nint FindWindowEx(nint parent, nint after, string? className, string? title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern nint SendMessage(nint window, int message, nint wParam, string? lParam);
    }
}
