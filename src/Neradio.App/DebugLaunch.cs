#if DEBUG
namespace Neradio.App;

// The app tests' launch options (tests/Neradio.App.Tests), and DebugPlayback's on Windows:
//   --data <folder>      the user's data, in place of the app's data folder
//   --stations <file>    the station list, in place of the starter list
//   --level              logs the level of the mix, the tests' ear on the phone
// On Windows from the command line. On Android they're needed as the services are built, before the
// activity has its intent, so they come from a file the tests write, one per line. It's deleted once
// read, so the next launch by hand gets the user's own data, even after a run that crashed.
internal static class DebugLaunch
{
    private static readonly string[] Arguments = Read();

    public static bool Has(string name) => Arguments.Contains(name);

    public static string? Argument(string name)
    {
        var at = Array.IndexOf(Arguments, name);
        return at >= 0 && at + 1 < Arguments.Length ? Arguments[at + 1] : null;
    }

    private static string[] Read()
    {
#if ANDROID
        var path = Path.Combine(FileSystem.CacheDirectory, "launch-arguments");
        if (!File.Exists(path))
            return [];
        var lines = File.ReadAllLines(path);
        File.Delete(path);
        return lines;
#else
        return Environment.GetCommandLineArgs();
#endif
    }
}
#endif
