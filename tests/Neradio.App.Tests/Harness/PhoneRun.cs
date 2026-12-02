using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

[assembly: AssemblyFixture(typeof(Neradio.App.Tests.Harness.PhoneRun))]

namespace Neradio.App.Tests.Harness;

// What the phone's tests share, set up by the first of them: the debug build installed, the test
// streams reachable on the phone's localhost, and its media volume at 0, as the ear is the mix's
// level. Once the last test is done, the phone is left as it was found: its rotation, its volume, the
// build the user had installed, and no data of the tests'. What it was found as is kept on the PC
// until it's put back, so the run after one that was killed puts it back instead.
public sealed partial class PhoneRun : IAsyncDisposable
{
    public const string Package = "io.github.gasizdat.neradio";

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static bool _isSetUp;
    private static string? _rotation;
    private static string? _autoRotation;
    private static string? _volume;
    private static string[]? _userBuild;

    private static string Found => Path.Combine(Path.GetTempPath(), "neradio-app-tests", "phone-as-found");

    private static string FoundSettings => Path.Combine(Found, "settings.txt");

    public static async Task SetUpAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_isSetUp)
                return;
            Assert.SkipUnless(File.Exists(Adb.Executable), $"There's no adb at {Adb.Executable}: set ANDROID_HOME.");
            var devices = await Adb.RunAsync("devices");
            Assert.SkipUnless(devices.Contains("\tdevice"), "There's no phone attached to adb.");
            var found = File.Exists(FoundSettings) ? await FoundByAKilledRunAsync() : await FoundNowAsync();
            (_rotation, _autoRotation, _volume) = (found[0], found[1], found[2]);
            Directory.CreateDirectory(Found);
            _userBuild = await KeepUserBuildAsync();
            var port = TestStreams.Shared.Port;
            var portText = port.ToString(CultureInfo.InvariantCulture);
            await File.WriteAllLinesAsync(FoundSettings, [_rotation, _autoRotation, _volume, portText]);
            // Before the install, as DisposeAsync removes it, and adb fails to remove one that isn't there.
            await Adb.RunAsync("reverse", $"tcp:{port}", $"tcp:{port}");
            _isSetUp = true;
            await InstallAsync();
            await Adb.ShellAsync("cmd media_session volume --stream 3 --set 0");
        }
        finally
        {
            Gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_isSetUp)
            return;
        await Adb.ShellAsync($"am force-stop {Package}");
        // After a failed install the user's build is still there, with no data of the tests', and run-as
        // can't reach it.
        await Adb.ShellAsync($"run-as {Package} rm -rf {PhoneApp.TestFolder} cache/launch-arguments || true");
        var port = TestStreams.Shared.Port;
        await Adb.RunAsync("reverse", "--remove", $"tcp:{port}");
        await Adb.ShellAsync($"settings put system accelerometer_rotation {_autoRotation}");
        await Adb.ShellAsync($"settings put system user_rotation {_rotation}");
        await Adb.ShellAsync($"cmd media_session volume --stream 3 --set {_volume}");
        if (_userBuild is not null)
            await Adb.RunAsync(["install-multiple", "-r", .. _userBuild]);
        Directory.Delete(Found, recursive: true);
    }

    // A debug build's APK holds no assemblies: Fast Deployment copies them beside it, which only the
    // build's own Install target does. It builds nothing new after dotnet build Neradio.slnx. It keeps
    // a record of what it installed, and skips the APK when the record says it's there, even after
    // another build replaced it: so the APK goes first, through adb.
    public static async Task InstallAsync()
    {
        await Adb.RunAsync("install", "-r", AppTarget.PhoneApp);
        var project = Path.Combine(AppTarget.RepositoryRoot, @"src\Neradio.App\Neradio.App.csproj");
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList = { "build", project, "-f", "net10.0-android", "-t:Install", "-v:q", "-nologo" },
        };
        using var build = Process.Start(start)!;
        var output = build.StandardOutput.ReadToEndAsync();
        var errors = build.StandardError.ReadToEndAsync();
        await build.WaitForExitAsync();
        Assert.True(build.ExitCode == 0, $"Installing the debug build failed:\n{await output}\n{await errors}");
    }

    // Rotation, accelerometer and volume.
    private static async Task<string[]> FoundNowAsync()
    {
        var rotation = (await Adb.ShellAsync("settings get system user_rotation")).Trim();
        var autoRotation = (await Adb.ShellAsync("settings get system accelerometer_rotation")).Trim();
        var volume = await Adb.ShellAsync("cmd media_session volume --stream 3 --get");
        return [rotation, autoRotation, VolumePattern().Match(volume).Groups[1].Value];
    }

    // The phone is as the killed run left it, so what it was found as comes from the PC, and the killed
    // run's port is no longer forwarded.
    private static async Task<string[]> FoundByAKilledRunAsync()
    {
        var found = await File.ReadAllLinesAsync(FoundSettings);
        var reverses = await Adb.RunAsync("reverse", "--list");
        if (reverses.Contains($"tcp:{found[3]} "))
            await Adb.RunAsync("reverse", "--remove", $"tcp:{found[3]}");
        return found;
    }

    // A build that isn't debuggable, such as a release build the user listens with, is copied off the
    // phone to put back after the run; installing over it keeps the user's data. A debug build found
    // installed is a killed run's, with the user's build kept from before it, if there was one. A build
    // installed from a bundle is a base APK and its splits.
    private static async Task<string[]?> KeepUserBuildAsync()
    {
        var package = await Adb.ShellAsync($"dumpsys package {Package}");
        var kept = Directory.GetFiles(Found, "*.apk");
        if (package.Contains("DEBUGGABLE"))
            return kept.Length > 0 ? kept : null;
        if (!package.Contains("pkgFlags="))
            return null;
        foreach (var old in kept)
            File.Delete(old);
        var paths = await Adb.ShellAsync($"pm path {Package}");
        var apks = new List<string>();
        foreach (var line in paths.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var path = line["package:".Length..];
            var apk = Path.Combine(Found, Path.GetFileName(path));
            await Adb.RunAsync("pull", path, apk);
            apks.Add(apk);
        }
        return apks.ToArray();
    }

    [GeneratedRegex(@"volume is (\d+)")]
    private static partial Regex VolumePattern();
}
