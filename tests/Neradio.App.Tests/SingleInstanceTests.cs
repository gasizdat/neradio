using System.Diagnostics;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// Windows only: Android runs an app as one process.
public sealed class SingleInstanceTests
{
    private static readonly TimeSpan Unheard = TimeSpan.FromMilliseconds(300);

    [Fact]
    public async Task StartedAgainTheOpenWindowComesToTheFrontAndPlaysOn()
    {
        await using var app = await StartAsync();
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.GoToAsync("now");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
        await app.Ear.WaitForSoundAsync();
        await Task.Delay(1000, TestContext.Current.CancellationToken);
        var started = DateTime.UtcNow;

        await app.StartAgainAsync(AppTarget.WindowsApp);
        await Task.Delay(1000, TestContext.Current.CancellationToken);

        var silence = app.Ear.LongestSilence(started, DateTime.UtcNow);
        Assert.True(silence < Unheard, $"Silent for {silence.TotalMilliseconds} ms.");
        Assert.Equal("now", await app.RouteAsync());
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
    }

    [Fact]
    public async Task StartedAgainWhileMinimizedTheWindowIsMaximizedAsItWas()
    {
        await using var app = await StartAsync();
        app.Maximize();
        await app.HideAsync();
        Assert.False(app.IsMaximized, "The window didn't minimize.");

        await app.StartAgainAsync(AppTarget.WindowsApp);

        Assert.True(app.IsMaximized, "The window isn't maximized.");
    }

    [Fact]
    public async Task StartedFromAnotherFolderTheOpenWindowComesToTheFront()
    {
        await using var app = await StartAsync();
        var link = await app.LinkAsync();

        await app.StartAgainAsync(link);
    }

    [Fact]
    public async Task StartedAtOnceOnOtherDataOneWindowOpensBesideThisOne()
    {
        await using var app = await StartAsync();

        Process[] others = [app.StartOther(), app.StartOther(), app.StartOther()];

        var opened = await Task.WhenAll(others.Select(OpensAsync));
        Assert.Single(opened, true);
        Assert.All(others.Where(other => other.HasExited), other => Assert.Equal(0, other.ExitCode));
        Assert.True(await app.IsShownAsync(".list .row"), "The app on the first data shows no stations.");
    }

    [Fact]
    public async Task StartedAfterItWasClosedItOpens()
    {
        await using var app = await StartAsync();
        var closed = app.StartOther();
        Assert.True(await OpensAsync(closed), "The app didn't open.");

        closed.CloseMainWindow();
        var other = app.StartOther();

        Assert.True(await OpensAsync(other), "The app didn't open after it was closed.");
        Assert.True(closed.HasExited, "The closed app still runs.");
    }

    [Fact]
    public async Task StartedAfterACrashItOpens()
    {
        await using var app = await StartAsync();
        var crashed = app.StartOther();
        Assert.True(await OpensAsync(crashed), "The app didn't open.");

        crashed.Kill();
        var other = app.StartOther();

        Assert.True(await OpensAsync(other), "The app didn't open after a crash.");
    }

    private static async Task<WindowsApp> StartAsync() => (WindowsApp)await AppSession.StartAsync(Platform.Windows);

    // Whether its window opens, and stays for a second.
    private static async Task<bool> OpensAsync(Process process)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (!process.HasExited && process.MainWindowHandle == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(100);
            process.Refresh();
        }
        await Task.Delay(1000);
        return !process.HasExited && process.MainWindowHandle != 0;
    }
}
