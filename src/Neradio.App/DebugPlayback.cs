#if DEBUG
using Neradio.Core.Playback;
using Neradio.Core.Stations;

namespace Neradio.App;

// For hand checks: plays a stream URL given at launch, and logs the player's state and titles to the
// console, which is logcat on Android. A logo URL can come with it, and on Android a sleep timer in
// seconds: --es logo <URL> --ei sleep <seconds>. On Android, --ei killrenderer <seconds> ends the
// WebView's renderer that many seconds later, as Android does in the background.
//   Android: adb shell am start -f 0x20000000 -n io.github.gasizdat.neradio/crc640b41d2c63d2be6b3.MainActivity --es url <URL>
//   Windows: Neradio.App.exe --url <URL> [--logo <URL>]
internal static class DebugPlayback
{
    private static Player? _player;

    public static void Play(string url, string? logo = null, int? sleep = null)
    {
        if (_player is null)
            Watch();
        var logoUrl = logo is null ? null : new Uri(logo);
        var station = new Station { Name = "Hand check", PrimaryStream = new Uri(url), Logo = logoUrl };
        Log($"play {url}");
        _player!.Play(station);
        if (sleep is { } seconds)
        {
            Log($"sleep timer: {seconds} s");
            var duration = TimeSpan.FromSeconds(seconds);
            _player.SetSleepTimer(duration);
        }
    }

    private static void Watch()
    {
        var player = IPlatformApplication.Current!.Services.GetRequiredService<Player>();
        _player = player;
        player.TitleChanged += title => Log($"title change: {title}");
        // StateChanged comes for titles too, which aren't state changes, and on threads at once. Each
        // reads the state as it is by then, so a rebuffer over within milliseconds may not show.
        var state = (int)player.State;
        player.StateChanged += () =>
        {
            var now = player.State;
            if (Interlocked.Exchange(ref state, (int)now) == (int)now)
                return;
            var waiting = player.WaitingFor is { } level ? $", waits for {level.TotalSeconds} s" : "";
            var buffered = player.Buffered is { } audio ? $", buffered {audio.TotalSeconds:0.0} s" : "";
            Log($"state: {now}{waiting}{buffered}");
        };
    }

    private static void Log(string line) => Console.WriteLine($"neradio {DateTime.Now:HH:mm:ss.fff} {line}");
}
#endif
