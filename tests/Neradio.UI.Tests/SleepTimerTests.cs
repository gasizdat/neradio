using Bunit;
using Neradio.Core.Playback;

namespace Neradio.UI.Tests;

public sealed class SleepTimerTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");
    private readonly Core.Stations.Station _station = Station("Jazz Lounge", Stream);

    // Setting the sleep timer from the screens

    [Fact]
    public void SetTheTimer()
    {
        Play(_station);
        var timer = Render<SleepTimer>();

        Choose(timer, "30 min");
        Advance(30 * 60);

        Assert.Equal(PlayerState.Stopped, Player.State);
    }

    [Fact]
    public void ChoicesAreTheConceptDemos()
    {
        var timer = Render<SleepTimer>();

        timer.Find("button[aria-label='Sleep timer']").Click();

        var choices = timer.FindAll(".sheet .chip").Select(chip => chip.TextContent);
        Assert.Equal(["15 min", "30 min", "45 min", "60 min", "90 min"], choices);
    }

    [Fact]
    public void SetWhileNothingPlays()
    {
        var timer = Render<SleepTimer>();

        Choose(timer, "15 min");

        Assert.Equal(TimeSpan.FromMinutes(15), Player.SleepTimeLeft);
    }

    // Time left on the sleep timer

    [Fact]
    public void TimeLeft()
    {
        Play(_station);
        var timer = Render<SleepTimer>();
        Choose(timer, "30 min");

        Advance(10 * 60);

        timer.WaitForAssertion(() => Assert.Equal("20:00", timer.Find(".timer-chip").TextContent));
    }

    [Fact]
    public void CountsDownEverySecond()
    {
        var timer = Render<SleepTimer>();
        Choose(timer, "15 min");

        Advance(1);

        timer.WaitForAssertion(() => Assert.Equal("14:59", timer.Find(".timer-chip").TextContent));
    }

    [Fact]
    public void SetOnOneScreenShownOnTheOther()
    {
        Play(_station);
        var app = RenderApp("now");

        Choose(app.FindComponents<SleepTimer>()[0], "30 min");

        app.WaitForAssertion(() => Assert.Equal("30:00", app.Find(".player .timer-chip").TextContent));
    }

    [Fact]
    public void MiniPlayerOnThePhone()
    {
        Play(_station);
        var bar = Render<PlayerBar>();
        Assert.Single(bar.FindAll(".sleep-idle"));

        Player.SetSleepTimer(TimeSpan.FromMinutes(30));

        // Without the sleep-idle class, the phone layout's CSS shows the button.
        bar.WaitForAssertion(() => Assert.Equal("30:00", bar.Find(".timer-chip").TextContent));
        Assert.Empty(bar.FindAll(".sleep-idle"));
    }

    // Cancelling the sleep timer from the screens

    [Fact]
    public void Cancel()
    {
        Play(_station);
        var timer = Render<SleepTimer>();
        Choose(timer, "30 min");

        timer.Find("button[aria-label='Sleep timer']").Click();
        timer.FindAll(".sheet .btn").Single(button => button.TextContent == "Cancel the timer").Click();

        Assert.Null(Player.SleepTimeLeft);
        timer.WaitForAssertion(() => Assert.Empty(timer.FindAll(".timer-chip")));
    }

    [Fact]
    public void SetItAgain()
    {
        Play(_station);
        var timer = Render<SleepTimer>();
        Choose(timer, "15 min");
        Advance(10 * 60);

        Choose(timer, "30 min");

        Assert.Equal(TimeSpan.FromMinutes(30), Player.SleepTimeLeft);
    }

    [Fact]
    public void TickStopsWhenNoTimerRuns()
    {
        var timer = Render<SleepTimer>();
        Choose(timer, "15 min");
        var renders = timer.RenderCount;

        Player.CancelSleepTimer();
        timer.WaitForAssertion(() => Assert.Empty(timer.FindAll(".timer-chip")));
        var afterCancel = timer.RenderCount;
        Advance(5);

        Assert.True(afterCancel > renders);
        Assert.Equal(afterCancel, timer.RenderCount);
    }

    private static void Choose(IRenderedComponent<SleepTimer> timer, string choice)
    {
        timer.Find("button[aria-label='Sleep timer']").Click();
        timer.FindAll(".sheet .chip").Single(chip => chip.TextContent == choice).Click();
    }
}
