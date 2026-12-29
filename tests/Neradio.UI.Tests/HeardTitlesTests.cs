using System.Globalization;
using Bunit;
using Neradio.Core.Stations;

namespace Neradio.UI.Tests;

public sealed class HeardTitlesTests : ScreenContext
{
    private const string Section = ".history";
    private const string Titles = ".history .row-title";
    private const string ClearButton = ".section-head button:contains('Clear')";

    public HeardTitlesTests()
    {
        StationList = """{"version": 1, "stations": [{"name": "A", "streams": ["https://a.example/live"]}, {"name": "B", "streams": ["https://b.example/live"]}]}""";
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Advance(TimeSpan.FromDays(30).TotalSeconds);
        Advance(TimeSpan.FromHours(12).TotalSeconds);
    }

    [Fact]
    public void HeardTodayAndYesterday()
    {
        var now = Time.GetUtcNow();
        Heard(("A", [(now.AddHours(-1), "Today's"), (now.AddDays(-1), "Yesterday's")]));

        var page = RenderPage("A");

        Assert.Equal(["Today's", "Yesterday's"], TextsOf(page, Titles));
        var today = now.AddHours(-1).ToString("HH:mm", CultureInfo.InvariantCulture);
        var yesterday = now.AddDays(-1).ToString("MM/dd/yyyy HH:mm", CultureInfo.InvariantCulture);
        Assert.Equal([today, yesterday], TextsOf(page, ".history-time"));
    }

    [Fact]
    public void TitleChangesWhileThePageIsShown()
    {
        FollowTitles();
        var station = Known("A");
        Play(station);
        var page = RenderApp("now");

        SendTitle(station, "Artist A - Song 1");
        SendTitle(station, "Artist B - Song 2");

        page.WaitForAssertion(() => Assert.Equal(["Artist B - Song 2", "Artist A - Song 1"], TextsOf(page, Titles)));
    }

    [Fact]
    public void MoreThanTen()
    {
        Heard(("A", Songs(30)));
        var page = RenderPage("A");
        Assert.Equal(10, page.FindAll(Titles).Count);

        page.Find("button:contains('Show all 30')").Click();

        Assert.Equal(30, page.FindAll(Titles).Count);
        Assert.Empty(page.FindAll("button:contains('Show all')"));
    }

    [Fact]
    public void AnotherStationStartsWithTheNewestAgain()
    {
        Heard(("A", Songs(30)), ("B", Songs(20)));
        var a = Known("A");
        var b = Known("B");
        var view = Render<StationView>(parameters => parameters.Add(component => component.Station, a));
        view.Find("button:contains('Show all')").Click();

        view.Render(parameters => parameters.Add(component => component.Station, b));

        Assert.Equal(10, view.FindAll(Titles).Count);
    }

    [Fact]
    public void StationNeverHeard()
    {
        Heard(("A", Songs(1)));

        var page = RenderPage("B");

        Assert.Empty(page.FindAll(Section));
        Assert.DoesNotContain("Heard on this station", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Clear()
    {
        Heard(("A", Songs(3)), ("B", Songs(2)));
        var page = RenderPage("A");

        page.Find(ClearButton).Click();

        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Section)));
        var other = RenderPage("B");
        Assert.Equal(2, other.FindAll(Titles).Count);
    }

    [Fact]
    public void ClearThatCantBeSaved()
    {
        Heard(("A", Songs(3)));
        var page = RenderPage("A");
        Folder.FailWritesTo = "history.json";

        page.Find(ClearButton).Click();

        Assert.Equal(3, page.FindAll(Titles).Count);
        Assert.Equal("The change couldn't be saved.", Messages.Text);
    }

    [Fact]
    public void TitleThatCantBeSavedShowsWithNoMessage()
    {
        FollowTitles();
        var station = Known("A");
        Play(station);
        var page = RenderApp("now");
        Folder.FailWritesTo = "history.json";

        SendTitle(station, "Artist A - Song 1");

        page.WaitForAssertion(() => Assert.Equal(["Artist A - Song 1"], TextsOf(page, Titles)));
        Assert.Null(Messages.Text);
    }

    private (DateTimeOffset At, string Title)[] Songs(int count)
    {
        var now = Time.GetUtcNow();
        return Enumerable.Range(1, count)
            .Select(number => (now.AddMinutes(-number), $"Song {number}"))
            .ToArray();
    }

    // The saved history, read as at a start.
    private void Heard(params (string Station, (DateTimeOffset At, string Title)[] Titles)[] stations)
    {
        var entries = stations.Select(station =>
        {
            var titles = station.Titles.Select(heard => $$"""{"at": "{{heard.At:O}}", "title": "{{heard.Title}}"}""");
            var stream = $"https://{station.Station.ToLowerInvariant()}.example/live";
            return $$"""{"name": "{{station.Station}}", "streams": ["{{stream}}"], "titles": [{{string.Join(", ", titles)}}]}""";
        });
        Folder.Put("history.json", $$"""{"version": 1, "stations": [{{string.Join(", ", entries)}}]}""");
        FollowTitles();
    }

    private IRenderedComponent<Main> RenderPage(string name)
    {
        var index = IndexOf(name);
        return RenderApp($"stations/{index}");
    }

    private static string[] TextsOf(IRenderedComponent<Main> page, string selector) =>
        page.FindAll(selector).Select(element => element.TextContent.Trim()).ToArray();
}
