using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Neradio.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
#if DEBUG
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        HandleDebugIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        HandleDebugIntent(intent);
    }

    private static void HandleDebugIntent(Intent? intent)
    {
        if (intent?.HasExtra("killrenderer") == true)
        {
            var seconds = intent.GetIntExtra("killrenderer", 0);
            // Or the renderer would be ended again each time Android recreates the activity from it.
            intent.RemoveExtra("killrenderer");
            var delay = TimeSpan.FromSeconds(seconds);
            ((App)Microsoft.Maui.Controls.Application.Current!).KillRendererIn(delay);
        }
        var url = intent?.GetStringExtra("url");
        if (url is null)
            return;
        var logo = intent!.GetStringExtra("logo");
        int? sleep = intent.HasExtra("sleep") ? intent.GetIntExtra("sleep", 0) : null;
        DebugPlayback.Play(url, logo, sleep);
    }
#endif
}
