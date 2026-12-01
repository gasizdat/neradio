using System.Diagnostics;
using System.Text.RegularExpressions;

[assembly: AssemblyFixture(typeof(Neradio.App.Tests.Harness.PhoneRun))]

namespace Neradio.App.Tests.Harness;

// What the phone's tests share, set up by the first of them: the debug build installed, the test
// streams reachable on the phone's localhost, and its media volume at 0, as the ear is the mix's
// level. Once the last test is done, the phone is left as it was found: its rotation, its volume, the
// build the user had installed, and no data of the tests'.
public sealed partial class PhoneRun : IAsyncDisposable
{
    public const string Package = "io.github.gasizdat.neradio";

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static bool _isSetUp;
    private static string? _rotation;
    private static string? _autoRotation;
    private static string? _volume;
    private static string[]? _userBuild;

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
            _rotation = (await Adb.ShellAsync("settings get system user_rotation")).Trim();
            _autoRotation = (await Adb.ShellAsync("settings get system accelerometer_rotation")).Trim();
            var volume = await Adb.ShellAsync("cmd media_session volume --stream 3 --get");
            _volume = VolumePattern().Match(volume).Groups[1].Value;
            _userBuild = await KeepUserBuildAsync();
            _isSetUp = true;
            await InstallAsync();
            var port = TestStreams.Shared.Port;
            await Adb.RunAsync("reverse", $"tcp:{port}", $"tcp:{port}");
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
        await Adb.ShellAsync($"run-as {Package} rm -rf {PhoneApp.TestFolder} cache/launch-arguments");
        var port = TestStreams.Shared.Port;
        await Adb.RunAsync("reverse", "--remove", $"tcp:{port}");
        await Adb.ShellAsync($"settings put system accelerometer_rotation {_autoRotation}");
        await Adb.ShellAsync($"settings put system user_rotation {_rotation}");
        await Adb.ShellAsync($"cmd media_session volume --stream 3 --set {_volume}");
        if (_userBuild is not null)
        {
            await Adb.RunAsync(["install-multiple", "-r", .. _userBuild]);
            Directory.Delete(Path.GetDirectoryName(_userBuild[0])!, recursive: true);
        }
    }

    // A build that isn't debuggable, such as a release build the user listens with, is copied off the
    // phone to put back after the run. Installing over it keeps the user's data.
    // A debug build's APK holds no assemblies: Fast Deployment copies them beside it, which only the
    // build's own Install target does. It builds nothing new after dotnet build Neradio.slnx.
    public static async Task InstallAsync()
    {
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

    // A build installed from a bundle is a base APK and its splits.
    private static async Task<string[]?> KeepUserBuildAsync()
    {
        var package = await Adb.ShellAsync($"dumpsys package {Package}");
        if (!package.Contains("pkgFlags=") || package.Contains("DEBUGGABLE"))
            return null;
        var paths = await Adb.ShellAsync($"pm path {Package}");
        var folder = Path.Combine(Path.GetTempPath(), "neradio-app-tests", "user-build");
        Directory.CreateDirectory(folder);
        var apks = new List<string>();
        foreach (var line in paths.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var path = line["package:".Length..];
            var apk = Path.Combine(folder, Path.GetFileName(path));
            await Adb.RunAsync("pull", path, apk);
            apks.Add(apk);
        }
        return apks.ToArray();
    }

    [GeneratedRegex(@"volume is (\d+)")]
    private static partial Regex VolumePattern();
}
