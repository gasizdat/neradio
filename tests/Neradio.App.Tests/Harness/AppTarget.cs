// One app at a time: they'd share the sound, the phone and the DevTools ports.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Neradio.App.Tests.Harness;

public enum Platform
{
    Windows,
    Phone,
}

// Which platforms the run asked for, and where the built debug app is. The app tests take the PC's
// sound and the phone's screen, so they run only when asked: NERADIO_APP_TESTS=windows, phone, or
// windows,phone. Build the app first: dotnet build Neradio.slnx.
internal static class AppTarget
{
    public const string Variable = "NERADIO_APP_TESTS";

    public static TheoryData<Platform> Platforms => [Platform.Windows, Platform.Phone];

    public static string RepositoryRoot { get; } = FindRoot();

    public static string WindowsApp =>
        Path.Combine(RepositoryRoot, @"src\Neradio.App\bin\Debug\net10.0-windows10.0.19041.0\win-x64\Neradio.App.exe");

    public static string PhoneApp =>
        Path.Combine(RepositoryRoot, @"src\Neradio.App\bin\Debug\net10.0-android\io.github.gasizdat.neradio-Signed.apk");

    // Kept after the run, for a person to compare with the concept demo.
    public static string Screenshots => Path.Combine(RepositoryRoot, @"TestResults\app-tests");

    public static void SkipUnlessAsked(Platform platform)
    {
        var asked = Environment.GetEnvironmentVariable(Variable) ?? "";
        var platforms = asked.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var name = platform.ToString();
        Assert.SkipUnless(platforms.Contains(name, StringComparer.OrdinalIgnoreCase), $"The run didn't ask for the app tests on {name}: {Variable}=windows, phone or windows,phone.");
        var app = platform == Platform.Windows ? WindowsApp : PhoneApp;
        Assert.SkipUnless(File.Exists(app), $"There's no built debug app at {app}: build Neradio.slnx first.");
    }

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Neradio.slnx")))
            folder = folder.Parent!;
        return folder.FullName;
    }
}
