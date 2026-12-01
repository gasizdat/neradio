namespace Neradio.App.WinUI;

public partial class App : MauiWinUIApplication
{
    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        base.OnLaunched(args);
        IPlatformApplication.Current!.Services.GetRequiredService<MediaControls>();
#if DEBUG
        if (DebugLaunch.Argument("--url") is { } url)
            DebugPlayback.Play(url, DebugLaunch.Argument("--logo"));
#endif
    }
}
