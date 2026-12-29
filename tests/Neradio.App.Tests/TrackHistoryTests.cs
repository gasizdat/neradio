using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class TrackHistoryTests
{
    private const string Titled = "Titled Tone";
    private const string Heard = ".history .row-title";

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task TitlesHeardAreListedAlsoAfterARestart(Platform platform)
    {
        var stream = TestStreams.Shared.Url("/titles.mp3");
        var library = TestStations.Recent(TestStations.Entry(Titled, stream, null, "news"));
        var data = new Dictionary<string, byte[]> { ["library.json"] = library };
        await using var app = await AppSession.StartAsync(platform, data);
        string[] newestFirst = [TestStreams.Titles[1], TestStreams.Titles[0]];

        await app.ClickAsync(".player-controls .play-btn");
        await app.GoToAsync("now");
        await app.WaitForAsync(Heard, TestStreams.Titles[1]);
        Assert.Equal(newestFirst, await app.TextsAsync(Heard));

        await app.RestartAsync();
        await app.GoToAsync("now");
        await app.WaitForAsync(Heard, TestStreams.Titles[0]);
        Assert.Equal(newestFirst, await app.TextsAsync(Heard));

        foreach (var desktop in new[] { false, true })
        {
            await app.UseLayoutAsync(desktop);
            await app.WaitForAsync(Heard, TestStreams.Titles[1]);
            var isCut = await app.Page.EvaluateAsync<bool>("document.querySelector('.main').scrollWidth > document.querySelector('.main').clientWidth + 0.5");
            Assert.False(isCut, "The page scrolls sideways.");
            await app.Page.EvaluateAsync("document.querySelector('.history').scrollIntoView({ block: 'end' })");
            await app.ScreenshotAsync($"heard-{(desktop ? "desktop" : "phone")}");
        }
    }
}
