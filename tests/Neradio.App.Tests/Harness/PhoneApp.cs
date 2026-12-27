using System.Diagnostics;
using System.Formats.Tar;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Neradio.App.Tests.Harness;

// The debug build on the phone, its files reached through run-as. Its launch options are a file the
// app reads and deletes as it starts (DebugLaunch).
internal sealed partial class PhoneApp : AppSession
{
    public const string TestFolder = "files/apptests";

    private const string Activity = PhoneRun.Package + "/crc640b41d2c63d2be6b3.MainActivity";
    private const string Home = "/data/user/0/" + PhoneRun.Package;
    private const int DevToolsPort = 9336;
    private const string PictureFolder = "/sdcard/Pictures/neradio-app-tests";
    private const string Downloads = "/storage/emulated/0/Download";

    // The files a test put in the phone's downloads, or saved there, by their path.
    private readonly List<string> _downloads = [];

    private Process? _logcat;
    private bool _isForwarded;
    private bool _hasPrompted;
    // Where the WebView's page starts on the screen, in its pixels, and their size in CSS pixels.
    private (int Left, int Top, double Scale)? _webView;

    private PhoneApp()
    {
        Log.Added += line =>
        {
            if (line.StartsWith("level: ", StringComparison.Ordinal))
                Ear.Add(float.Parse(line["level: ".Length..], CultureInfo.InvariantCulture));
        };
    }

    public override Platform Platform => Platform.Phone;

    // In portrait, whichever way the phone lies or the test before turned it. In landscape the photo
    // picker's grid has no room for a picture below its notice.
    public static async Task<PhoneApp> CreateAsync()
    {
        await PhoneRun.SetUpAsync();
        await Adb.ShellAsync("settings put system accelerometer_rotation 0");
        await Adb.ShellAsync("settings put system user_rotation 0");
        return new PhoneApp();
    }

    public override async Task<byte[]?> ReadDataAsync(string name)
    {
        var path = $"{TestFolder}/data/{name}";
        var exists = await RunAsAsync($"if [ -f {path} ]; then echo yes; fi");
        return exists.Trim() == "yes" ? await Adb.RunBytesAsync(null, "exec-out", "run-as", PhoneRun.Package, "cat", path) : null;
    }

    public override async Task<string[]> ListDataAsync(string folder)
    {
        var names = await RunAsAsync($"if [ -d {TestFolder}/data/{folder} ]; then ls {TestFolder}/data/{folder}; fi");
        return names.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    // Turned without the accelerometer, which PhoneRun turns back on after the run.
    public override async Task UseLayoutAsync(bool desktop)
    {
        await Adb.ShellAsync("settings put system accelerometer_rotation 0");
        await Adb.ShellAsync($"settings put system user_rotation {(desktop ? 1 : 0)}");
        await Page.WaitAsync(desktop ? "innerWidth >= 850" : "innerWidth < 850", TimeSpan.FromSeconds(10));
        _webView = null;
    }

    // Woken first, as a screen that timed out since the last tap captures as black.
    public override async Task<byte[]> ScreenAsync()
    {
        await WakeAsync();
        return await Adb.RunBytesAsync(null, "exec-out", "screencap", "-p");
    }

    public override Task HideAsync() => Adb.ShellAsync("input keyevent KEYCODE_HOME");

    public override Task UnfocusAsync() => Adb.ShellAsync("cmd statusbar expand-notifications");

    // The screen off, as the power button leaves it: the audio plays on and the page is still there.
    public Task SleepAsync() => Adb.ShellAsync("input keyevent KEYCODE_SLEEP");

    public override async Task ReturnAsync()
    {
        await WakeAsync();
        await Adb.ShellAsync("cmd statusbar collapse");
        await Adb.ShellAsync($"am start -n {Activity}");
    }

    // The page's renderer ended while the app is out of sight, as Android does to free memory, and the
    // app in front again, which makes a new page.
    public async Task ReplacePageAsync()
    {
        var endedUrl = Page.Url;
        await Adb.ShellAsync($"am start -f 0x20000000 -n {Activity} --ei killrenderer 3");
        await HideAsync();
        await Task.Delay(6000);
        await ClosePageAsync();
        await ReturnAsync();
        var page = await Cdp.ConnectAsync(DevToolsPort, TimeSpan.FromSeconds(60), endedUrl);
        await OpenAsync(page);
    }

    public override async Task<MediaInfo?> MediaControlsAsync()
    {
        var session = await MediaSessionAsync();
        if (session is null)
            return null;
        var metadata = MetadataPattern().Match(session);
        if (!metadata.Success)
            return null;
        // Title and artist, and the art when there is any.
        var hasPicture = int.Parse(metadata.Groups["size"].Value, CultureInfo.InvariantCulture) > 2;
        return new MediaInfo(metadata.Groups["title"].Value, metadata.Groups["artist"].Value, hasPicture);
    }

    public override async Task<bool> MediaControlsShowPlayingAsync()
    {
        var session = await MediaSessionAsync();
        var state = session is null ? null : StatePattern().Match(session);
        return state is { Success: true } && state.Groups["state"].Value == "PLAYING";
    }

    // A headset's one button sends play-pause, which Android turns into a pause or a play by what the
    // session shows.
    public override Task PressPlayPauseAsync() => Adb.ShellAsync("cmd media_session dispatch play-pause");

    // As a Bluetooth headset that picks a pause for a session that shows playing.
    public Task PressPauseAsync() => Adb.ShellAsync("cmd media_session dispatch pause");

    // The title and text of the app's notification, which Android 10 to 12 draw, and later ones keep.
    public Task WaitForNotificationAsync(string title, string? text) =>
        ReadUntilAsync<(string? Title, string? Text)?>(NotificationAsync, (title, text));

    public async Task<bool> HasNotificationAsync() => await NotificationAsync() is not null;

    // What the app holds of the phone, once it's these, in this order: "foreground service",
    // "notification", "wake lock", "Wi-Fi lock".
    public Task WaitForHoldsAsync(params string[] expected) => ReadUntilAsync(HoldsAsync, string.Join(", ", expected));

    // A notification's sound, over once this returns. Android's own UI plays it, and asks for the audio
    // as a navigation app does for an instruction: for a moment, with others lowered.
    public async Task PromptAsync()
    {
        var volume = await Adb.ShellAsync("cmd media_session volume --stream 5 --get");
        var doNotDisturb = await Adb.ShellAsync("settings get global zen_mode");
        Assert.SkipWhen(volume.Contains("volume is 0") || doNotDisturb.Trim() != "0", "The phone's notifications are silent.");
        var earlier = await Adb.ShellAsync("dumpsys audio");
        var before = Prompts(earlier).ToArray();
        _hasPrompted = true;
        await Adb.ShellAsync("cmd notification post neradio-app-tests Prompt");
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (true)
        {
            var audio = await Adb.ShellAsync("dumpsys audio");
            var client = Prompts(audio).Except(before).FirstOrDefault();
            if (client is not null && audio.Split('\n').Any(line => line.Contains("abandonAudioFocus()") && line.Contains($"clientId={client} ")))
                return;
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException(client is null ? "The notification asked for no audio." : "The notification's sound didn't end.");
            await Task.Delay(250);
        }
    }

    // Android's photo picker shows the newest picture first: the one just put in the tests' own folder
    // of the phone's pictures, which the run takes away again.
    public override async Task ChooseImageAsync(string fileName, byte[] picture)
    {
        await WakeAsync();
        var local = Path.Combine(Path.GetTempPath(), "neradio-app-tests", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(local)!);
        await File.WriteAllBytesAsync(local, picture);
        var path = $"{PictureFolder}/{fileName}";
        await Adb.RunAsync("push", local, path);
        File.Delete(local);
        await Adb.ShellAsync($"am broadcast -a android.intent.action.MEDIA_SCANNER_SCAN_FILE -d file://{path}");
        await IndexedAsync(fileName);
        await ClickAsync(".sheet .btn", "Choose image…");
        var (x, y) = await NewestPictureAsync();
        await Adb.ShellAsync($"input tap {x} {y}");
        var (doneX, doneY) = await DoneButtonAsync();
        await Adb.ShellAsync($"input tap {doneX} {doneY}");
        await PickerClosedAsync("photopicker");
    }

    // DocumentsUI lists a file just put in the phone's downloads first, among its recent files and in
    // the downloads.
    public override async Task ChooseListAsync(string fileName, byte[] list)
    {
        await WakeAsync();
        var local = Path.Combine(Path.GetTempPath(), "neradio-app-tests", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(local)!);
        await File.WriteAllBytesAsync(local, list);
        var path = $"{Downloads}/{fileName}";
        _downloads.Add(path);
        await Adb.RunAsync("push", local, path);
        File.Delete(local);
        await Adb.ShellAsync($"am broadcast -a android.intent.action.MEDIA_SCANNER_SCAN_FILE -d file://{path}");
        await DownloadedAsync(fileName);
        await ClickAsync(".sheet .btn", "Choose a file");
        var (x, y) = await DocumentsNodeAsync("android:id/title", fileName);
        await Adb.ShellAsync($"input tap {x} {y}");
        await PickerClosedAsync("documentsui");
    }

    // The save screen offers the name the app suggests, in the folder it saved to last, so the export
    // is found by its name in the media store.
    public override async Task<byte[]> ExportAsync(string fileName)
    {
        await WakeAsync();
        await ClickAsync(".group-head .btn", "Export");
        await DocumentsNodeAsync("android:id/title", fileName);
        // Before the save, so a run that fails after it still takes the file away.
        _downloads.Add($"{Downloads}/{fileName}");
        var (x, y) = await DocumentsNodeAsync("android:id/button1", null);
        await Adb.ShellAsync($"input tap {x} {y}");
        await PickerClosedAsync("documentsui");
        await WaitForAsync("[role=status]", $"Saved {fileName}.");
        var path = await DownloadedAsync(fileName);
        // Pulled, as the phone's shell takes no quotes from adb, and the name has spaces.
        var local = Path.Combine(Path.GetTempPath(), "neradio-app-tests", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(local)!);
        await Adb.RunAsync("pull", path, local);
        var saved = await File.ReadAllBytesAsync(local);
        File.Delete(local);
        return saved;
    }
    // A real tap, as Android's Back skips history that a script made without one.
    public async Task TapAsync(string selector, string? text = null)
    {
        await WaitForAsync(selector, text);
        await WakeAsync();
        var (left, top, scale) = _webView ??= await FindWebViewAsync();
        var rect = await Page.EvaluateAsync<double[]>($$"""
            (() => {
                const e = [...document.querySelectorAll({{Js(selector)}})].find(e => e.getClientRects().length > 0 && ({{Js(text)}} === null || e.textContent.trim().endsWith({{Js(text)}}) || e.getAttribute('aria-label') === {{Js(text)}}));
                e.scrollIntoView({ block: 'center' });
                const r = e.getBoundingClientRect();
                return [r.x + r.width / 2, r.y + r.height / 2];
            })()
            """);
        var x = left + (int)(rect[0] * scale);
        var y = top + (int)(rect[1] * scale);
        await Adb.ShellAsync($"input tap {x} {y}");
    }

    // A finger on the screen, at a point of the page in CSS pixels: "DOWN", "MOVE", "UP" or "CANCEL".
    public async Task TouchAsync(string action, double x, double y)
    {
        if (action == "DOWN")
            await WakeAsync();
        var (atX, atY) = await OnScreenAsync(x, y);
        await Adb.ShellAsync($"input motionevent {action} {atX} {atY}");
    }

    public async Task SwipeAsync(double x, double fromY, double toY)
    {
        await WakeAsync();
        var (atX, atFrom) = await OnScreenAsync(x, fromY);
        var (_, atTo) = await OnScreenAsync(x, toY);
        await Adb.ShellAsync($"input swipe {atX} {atFrom} {atX} {atTo} 400");
    }

    // As an update does: the build installed again over itself, which keeps the app's files.
    public async Task InstallOverAsync()
    {
        await StopAsync();
        await PhoneRun.InstallAsync();
        await StartAsync();
    }

    public async Task BackAsync()
    {
        await WakeAsync();
        await Adb.ShellAsync("input keyevent KEYCODE_BACK");
    }

    protected override async Task SeedAsync(byte[] stations, IReadOnlyDictionary<string, byte[]> data)
    {
        using var archive = new MemoryStream();
        using (var writer = new TarWriter(archive, TarEntryFormat.Ustar, leaveOpen: true))
        {
            Add(writer, "stations.json", stations);
            Add(writer, "data/", null);
            foreach (var (name, bytes) in data)
                Add(writer, "data/" + name, bytes);
        }
        await RunAsAsync($"rm -rf {TestFolder} && mkdir -p {TestFolder}");
        await Adb.RunBytesAsync(archive.ToArray(), "exec-in", "run-as", PhoneRun.Package, "sh", "-c", $"cd {TestFolder} && tar xf -");
    }

    protected override async Task StartAsync()
    {
        await Adb.ShellAsync($"am force-stop {PhoneRun.Package}");
        var arguments = $"--data\n{Home}/{TestFolder}/data\n--stations\n{Home}/{TestFolder}/stations.json\n--level\n";
        await Adb.RunBytesAsync(System.Text.Encoding.UTF8.GetBytes(arguments), "exec-in", "run-as", PhoneRun.Package, "sh", "-c", "mkdir -p cache && cat > cache/launch-arguments");
        var now = (await Adb.ShellAsync("date +'%m-%d %H:%M:%S.000'")).Trim();
        _logcat = Adb.Start(["logcat", "-v", "raw", "-T", now, "DOTNET:I", "*:S"]);
        _logcat.OutputDataReceived += (_, line) =>
        {
            if (line.Data is { } text)
                Log.Add(text);
        };
        _logcat.BeginOutputReadLine();
        // A new task, as one a test left with a picker on top would bring back only the picker.
        await Adb.ShellAsync($"am start -W -f 0x10008000 -n {Activity}");
        var socket = await DevToolsSocketAsync();
        await Adb.RunAsync("forward", $"tcp:{DevToolsPort}", $"localabstract:{socket}");
        _isForwarded = true;
        var page = await Cdp.ConnectAsync(DevToolsPort, TimeSpan.FromSeconds(60));
        await OpenAsync(page);
    }

    protected override async Task StopAsync()
    {
        if (_logcat is null)
            return;
        await ClosePageAsync();
        await Adb.ShellAsync($"am force-stop {PhoneRun.Package}");
        if (_isForwarded)
            await Adb.RunAsync("forward", "--remove", $"tcp:{DevToolsPort}");
        _isForwarded = false;
        _logcat.Kill();
        _logcat.Dispose();
        _logcat = null;
        _webView = null;
    }

    protected override async Task CleanUpAsync()
    {
        await RunAsAsync($"rm -rf {TestFolder}");
        // The shell can post a notification but not take it back: stopping the package it posts as does.
        if (_hasPrompted)
            await Adb.ShellAsync("am force-stop com.android.shell");
        await Adb.ScriptAsync($"""
            content delete --uri content://media/external/images/media --where "relative_path='Pictures/{Path.GetFileName(PictureFolder)}/'"
            rm -rf {PictureFolder}
            """);
        foreach (var path in _downloads)
        {
            await Adb.ScriptAsync($"""
                content delete --uri content://media/external/file --where "_data='{path}'"
                rm -f '{path}'
                """);
        }
    }

    private static void Add(TarWriter writer, string name, byte[]? bytes)
    {
        var entry = new UstarTarEntry(bytes is null ? TarEntryType.Directory : TarEntryType.RegularFile, name);
        if (bytes is not null)
            entry.DataStream = new MemoryStream(bytes);
        writer.WriteEntry(entry);
    }

    // The app's record in the media sessions' dump, up to the next session's, so a match in it can't be
    // another app's.
    private static async Task<string?> MediaSessionAsync()
    {
        var sessions = await Adb.ShellAsync("dumpsys media_session");
        var at = sessions.IndexOf($"package={PhoneRun.Package}", StringComparison.Ordinal);
        if (at < 0)
            return null;
        var next = sessions.IndexOf("package=", at + 1, StringComparison.Ordinal);
        return next < 0 ? sessions[at..] : sessions[at..next];
    }

    private static async Task<string> HoldsAsync()
    {
        var services = await Adb.ShellAsync($"dumpsys activity services {PhoneRun.Package}");
        var power = await Adb.ShellAsync("dumpsys power");
        var wifi = await Adb.ShellAsync("dumpsys wifi");
        (string Name, bool IsHeld)[] holds =
        [
            ("foreground service", services.Contains("isForeground=true")),
            ("notification", await NotificationAsync() is not null),
            ("wake lock", WakeLockPattern().IsMatch(power)),
            ("Wi-Fi lock", WifiLockPattern().IsMatch(wifi)),
        ];
        return string.Join(", ", holds.Where(hold => hold.IsHeld).Select(hold => hold.Name));
    }

    // The clients that asked for the audio as a notification's sound does, in the audio service's dump.
    private static IEnumerable<string> Prompts(string audio) =>
        PromptPattern().Matches(audio).Select(prompt => prompt.Groups["client"].Value);

    // From the app's record of its notification up to the next record, so a match in it can't be
    // another app's. The dump also lists notifications that are gone, but not as records.
    private static async Task<(string? Title, string? Text)?> NotificationAsync()
    {
        var notifications = await Adb.ShellAsync("dumpsys notification --noredact");
        var record = NotificationRecordPattern().Match(notifications);
        if (!record.Success)
            return null;
        var next = notifications.IndexOf("NotificationRecord(", record.Index + record.Length, StringComparison.Ordinal);
        var shown = next < 0 ? notifications[record.Index..] : notifications[record.Index..next];
        var title = NotificationTitlePattern().Match(shown);
        var text = NotificationTextPattern().Match(shown);
        // A text of null is dumped as "android.text=null".
        return (title.Success ? title.Groups["value"].Value : null, text.Success ? text.Groups["value"].Value : null);
    }

    private static Task<string> RunAsAsync(string command) =>
        Adb.RunAsync("shell", $"run-as {PhoneRun.Package} sh -c '{command}'");

    private static async Task<string> DevToolsSocketAsync()
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
        while (true)
        {
            var process = (await Adb.ShellAsync($"pidof {PhoneRun.Package} || true")).Trim();
            var sockets = await Adb.ShellAsync("cat /proc/net/unix");
            var socket = $"webview_devtools_remote_{process}";
            if (process.Length > 0 && sockets.Contains(socket))
                return socket;
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("The app's WebView opened no DevTools socket.");
            await Task.Delay(250);
        }
    }

    // Taps need the screen on and unlocked; a phone locked with a PIN skips the test.
    private static async Task WakeAsync()
    {
        await Adb.ShellAsync("input keyevent KEYCODE_WAKEUP");
        await Adb.ShellAsync("wm dismiss-keyguard");
        await Task.Delay(500);
        var window = await Adb.ShellAsync("dumpsys window");
        Assert.SkipWhen(window.Contains("isKeyguardShowing=true"), "The phone is locked, and this test needs real taps.");
    }

    private async Task<(int X, int Y)> OnScreenAsync(double x, double y)
    {
        var (left, top, scale) = _webView ??= await FindWebViewAsync();
        return (left + (int)(x * scale), top + (int)(y * scale));
    }

    private async Task<(int Left, int Top, double Scale)> FindWebViewAsync()
    {
        await Adb.ShellAsync("uiautomator dump /data/local/tmp/neradio-ui.xml");
        var ui = await Adb.ShellAsync("cat /data/local/tmp/neradio-ui.xml");
        await Adb.ShellAsync("rm /data/local/tmp/neradio-ui.xml");
        var bounds = WebViewPattern().Match(ui);
        Assert.True(bounds.Success, "No WebView on the screen.");
        var left = int.Parse(bounds.Groups["left"].Value, CultureInfo.InvariantCulture);
        var top = int.Parse(bounds.Groups["top"].Value, CultureInfo.InvariantCulture);
        var scale = await Page.EvaluateAsync<double>("devicePixelRatio");
        return (left, top, scale);
    }

    // Until then the picker's newest picture is one of the user's.
    private static async Task IndexedAsync(string fileName)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (true)
        {
            var found = await Adb.ScriptAsync($"""content query --uri content://media/external/images/media --projection _id --where "_display_name='{fileName}' AND relative_path='Pictures/{Path.GetFileName(PictureFolder)}/'" """);
            if (found.Contains("_id="))
                return;
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"The phone's media store didn't take {fileName}.");
            await Task.Delay(250);
        }
    }

    // The picker takes several pictures, and returns them with its button below the grid, which a
    // selection adds as the last labelled node on the screen.
    private static async Task<(int X, int Y)> DoneButtonAsync()
    {
        await Task.Delay(1000);
        var ui = await Adb.ShellAsync("uiautomator dump /data/local/tmp/neradio-ui.xml >/dev/null && cat /data/local/tmp/neradio-ui.xml && rm /data/local/tmp/neradio-ui.xml");
        var button = LabelledBoundsPattern().Matches(ui).Last();
        var side = button.Groups.Values.Skip(1).Select(group => int.Parse(group.Value, CultureInfo.InvariantCulture)).ToArray();
        return ((side[0] + side[2]) / 2, (side[1] + side[3]) / 2);
    }

    [GeneratedRegex(@"text=""[^""]+""[^>]*bounds=""\[(\d+),(\d+)\]\[(\d+),(\d+)\]""")]
    private static partial Regex LabelledBoundsPattern();

    // Until the window in front is no longer the picker's, named by its package.
    private static async Task PickerClosedAsync(string picker)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(15);
        while ((await Adb.ShellAsync("dumpsys window | grep mCurrentFocus || true")).Contains(picker))
        {
            if (DateTime.UtcNow > deadline)
            {
                var ui = await Adb.ShellAsync("uiautomator dump /data/local/tmp/neradio-ui.xml >/dev/null && cat /data/local/tmp/neradio-ui.xml && rm /data/local/tmp/neradio-ui.xml");
                var labels = LabelPattern().Matches(ui).Select(label => label.Groups[1].Value);
                throw new TimeoutException($"The photo picker stayed open: {string.Join(" | ", labels)}");
            }
            await Task.Delay(250);
        }
    }

    [GeneratedRegex(@"(?:text|content-desc)=""([^""]+)""")]
    private static partial Regex LabelPattern();

    // The picker's grid of square tiles, the newest at the top left. Its labels are in the phone's
    // language, so the tiles are found by their shape.
    private static async Task<(int X, int Y)> NewestPictureAsync()
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            var window = await Adb.ShellAsync("dumpsys window | grep mCurrentFocus || true");
            if (window.Contains("photopicker"))
            {
                var ui = await Adb.ShellAsync("uiautomator dump /data/local/tmp/neradio-ui.xml >/dev/null && cat /data/local/tmp/neradio-ui.xml && rm /data/local/tmp/neradio-ui.xml");
                var tile = BoundsPattern()
                    .Matches(ui)
                    .Select(bounds => bounds.Groups.Values.Skip(1).Select(group => int.Parse(group.Value, CultureInfo.InvariantCulture)).ToArray())
                    .FirstOrDefault(side => side[2] - side[0] == side[3] - side[1] && side[2] - side[0] >= 200);
                if (tile is not null)
                    return ((tile[0] + tile[2]) / 2, (tile[1] + tile[3]) / 2);
            }
            await Task.Delay(500);
        }
        // Such as Play Protect's question about an app installed over adb, which hides the picker.
        var front = await Adb.ShellAsync("dumpsys window | grep mCurrentFocus || true");
        throw new TimeoutException($"No photo picker with pictures opened. In front: {front.Trim()}");
    }

    [GeneratedRegex(@"bounds=""\[(\d+),(\d+)\]\[(\d+),(\d+)\]""")]
    private static partial Regex BoundsPattern();

    // The centre of DocumentsUI's node of that id, and of that text when one is given. Its labels are
    // in the phone's language, so a button is found by its id.
    private static async Task<(int X, int Y)> DocumentsNodeAsync(string id, string? text)
    {
        var shown = text is null ? "[^\"]*" : Regex.Escape(text);
        var node = new Regex($"text=\"{shown}\" resource-id=\"{Regex.Escape(id)}\"[^>]*bounds=\"\\[(\\d+),(\\d+)\\]\\[(\\d+),(\\d+)\\]\"");
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            var window = await Adb.ShellAsync("dumpsys window | grep mCurrentFocus || true");
            if (window.Contains("documentsui"))
            {
                var ui = await Adb.ShellAsync("uiautomator dump /data/local/tmp/neradio-ui.xml >/dev/null && cat /data/local/tmp/neradio-ui.xml && rm /data/local/tmp/neradio-ui.xml");
                var found = node.Match(ui);
                if (found.Success)
                {
                    var side = found.Groups.Values.Skip(1).Select(group => int.Parse(group.Value, CultureInfo.InvariantCulture)).ToArray();
                    return ((side[0] + side[2]) / 2, (side[1] + side[3]) / 2);
                }
            }
            await Task.Delay(500);
        }
        var front = await Adb.ShellAsync("dumpsys window | grep mCurrentFocus || true");
        throw new TimeoutException($"DocumentsUI showed no {id} {text}. In front: {front.Trim()}");
    }

    // The path of the file of that name in the downloads, once the media store has it.
    private static async Task<string> DownloadedAsync(string fileName)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (true)
        {
            var found = await Adb.ScriptAsync($"""content query --uri content://media/external/file --projection _data --where "_display_name='{fileName}' AND relative_path='Download/'" """);
            var path = DataPattern().Match(found);
            if (path.Success)
                return path.Groups["path"].Value.Trim();
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"The phone's media store has no {fileName} in its downloads.");
            await Task.Delay(250);
        }
    }

    [GeneratedRegex(@"_data=(?<path>[^\r\n]+)")]
    private static partial Regex DataPattern();

    // Its req=3 is AUDIOFOCUS_GAIN_TRANSIENT_MAY_DUCK.
    [GeneratedRegex(@"requestAudioFocus\(\) .*clientId=(?<client>\S+) callingPack=com\.android\.systemui req=3 ")]
    private static partial Regex PromptPattern();

    [GeneratedRegex(@"metadata: size=(?<size>\d+), description=(?<title>[^,\n]*), (?<artist>[^,\n]*),")]
    private static partial Regex MetadataPattern();

    [GeneratedRegex(@"state=PlaybackState \{state=(?<state>[A-Z_]+)")]
    private static partial Regex StatePattern();

    [GeneratedRegex(@"PARTIAL_WAKE_LOCK\s+'neradio:playback'")]
    private static partial Regex WakeLockPattern();

    [GeneratedRegex(@"WifiLock\{neradio:playback")]
    private static partial Regex WifiLockPattern();

    [GeneratedRegex(@"NotificationRecord\(0x[0-9a-f]+: pkg=" + PhoneRun.Package + @" user=\S+ id=1 ")]
    private static partial Regex NotificationRecordPattern();

    [GeneratedRegex(@"android\.title=String \((?<value>.*)\)")]
    private static partial Regex NotificationTitlePattern();

    [GeneratedRegex(@"android\.text=String \((?<value>.*)\)")]
    private static partial Regex NotificationTextPattern();

    [GeneratedRegex(@"class=""android\.webkit\.WebView""[^>]*bounds=""\[(?<left>\d+),(?<top>\d+)\]")]
    private static partial Regex WebViewPattern();
}
