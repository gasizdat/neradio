using Neradio.Core;
using Neradio.Core.Playback;
using Neradio.Core.Playback.Abstractions;
using Neradio.Core.Stations;
using Neradio.Engine.Bass;
using Neradio.UI;

namespace Neradio.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif
        builder.Services.AddNeradioCore();
        builder.Services.AddNeradioEngineBass();
        builder.Services.AddSingleton<IStationListFile, StationListFile>();
        builder.Services.AddSingleton<IUserDataFolder, UserDataFolder>();
        builder.Services.AddSingleton<IUiThread, UiThread>();
        builder.Services.AddSingleton<PageDrawing>();
        builder.Services.AddNeradioUI();
        var android = OperatingSystem.IsAndroid();
        builder.Services.AddSingleton(new DeviceAudio(android));
#if ANDROID || WINDOWS
        builder.Services.AddSingleton<MediaControls>();
        builder.Services.AddSingleton<IPicturePicker, PicturePicker>();
        builder.Services.AddSingleton<IListFilePicker, ListFilePicker>();
#endif

        var app = builder.Build();
        // From the start, as a headset button can play the station before any window opens.
        var player = app.Services.GetRequiredService<Player>();
        Connectivity.Current.ConnectivityChanged += (_, _) => player.NetworkChanged();
#if DEBUG
        if (DebugLaunch.Has("--level"))
        {
            var engine = app.Services.GetRequiredService<IAudioEngine>();
            DebugPlayback.LogLevel(engine);
        }
#endif
        return app;
    }
}
