using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Neradio.App.WinUI;

public partial class App : MauiWinUIApplication
{
    private const int AnyProcess = -1;
    private const int Restore = 9;

    // Held for as long as the app runs: it's the lock on the user's data, and a later copy's call to come to
    // the front.
    private EventWaitHandle _startedAgain = null!;

    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        // Before anything reads the user's data: two copies would overwrite each other's changes to it.
        var name = StartedAgainName();
        _startedAgain = new EventWaitHandle(false, EventResetMode.AutoReset, name, out var isFirst);
        if (!isFirst)
        {
            // The user has just started this copy, so only it can let the first one take the front.
            AllowSetForegroundWindow(AnyProcess);
            _startedAgain.Set();
            Environment.Exit(0);
        }
        base.OnLaunched(args);
        IPlatformApplication.Current!.Services.GetRequiredService<MediaControls>();
        var window = (Microsoft.UI.Xaml.Window)IPlatformApplication.Current.Application.Windows[0].Handler!.PlatformView!;
        var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        ThreadPool.RegisterWaitForSingleObject(_startedAgain, (_, _) => BringToFront(handle), null, Timeout.Infinite, executeOnlyOnce: false);
#if DEBUG
        if (DebugLaunch.Argument("--url") is { } url)
            DebugPlayback.Play(url, DebugLaunch.Argument("--logo"));
#endif
    }

    // Windows' paths ignore case, and an event's name can't hold a "\".
    private static string StartedAgainName()
    {
        var folder = new UserDataFolder();
        var path = folder.Root.ToUpperInvariant();
        var bytes = Encoding.UTF8.GetBytes(path);
        var hash = SHA256.HashData(bytes);
        return "neradio-" + Convert.ToHexString(hash);
    }

    private static void BringToFront(nint window)
    {
        if (IsIconic(window))
            ShowWindow(window, Restore);
        SetForegroundWindow(window);
    }

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int process);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint window, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);
}
