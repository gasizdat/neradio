using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Neradio.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private const int DocumentRequest = 4207;

    // The document screen the app opened last.
    private static TaskCompletionSource<Android.Net.Uri?>? _document;

    // The document the user picked or made, or null when they cancelled. One screen is open at a time:
    // a second press, as a quick double tap makes before the first screen shows, gets null.
    internal static Task<Android.Net.Uri?> StartForResultAsync(Intent intent)
    {
        if (_document is { Task.IsCompleted: false })
            return Task.FromResult<Android.Net.Uri?>(null);
        var result = new TaskCompletionSource<Android.Net.Uri?>();
        _document = result;
        // Its replacement, the Activity Result API, registers each launcher before the activity starts.
#pragma warning disable CS0618
        Platform.CurrentActivity!.StartActivityForResult(intent, DocumentRequest);
#pragma warning restore CS0618
        return result.Task;
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != DocumentRequest)
            return;
        var uri = resultCode == Result.Ok ? data?.Data : null;
        _document?.TrySetResult(uri);
    }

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

    // Each extra is removed once handled: Android recreates the activity from the intent it started
    // with, which would play the URL, or end the renderer, again.
    private static void HandleDebugIntent(Intent? intent)
    {
        if (intent?.HasExtra("killrenderer") == true)
        {
            var seconds = intent.GetIntExtra("killrenderer", 0);
            intent.RemoveExtra("killrenderer");
            var delay = TimeSpan.FromSeconds(seconds);
            ((App)Microsoft.Maui.Controls.Application.Current!).KillRendererIn(delay);
        }
        var url = intent?.GetStringExtra("url");
        if (url is null)
            return;
        var logo = intent!.GetStringExtra("logo");
        int? sleep = intent.HasExtra("sleep") ? intent.GetIntExtra("sleep", 0) : null;
        intent.RemoveExtra("url");
        intent.RemoveExtra("logo");
        intent.RemoveExtra("sleep");
        DebugPlayback.Play(url, logo, sleep);
    }
#endif
}
