using Bunit;
using Neradio.UI.Pages;

namespace Neradio.UI.Tests;

public sealed class StarTests : ScreenContext
{
    private static readonly Uri Lounge = new("https://a.example/lounge");
    private static readonly Uri News = new("https://b.example/news");

    public StarTests()
    {
        StationList = $$"""
            {"version": 1, "stations": [
                {"name": "Radio Bremen", "streams": ["{{News}}"]},
                {"name": "Jazz Lounge", "streams": ["{{Lounge}}"]}
            ]}
            """;
    }

    // The star

    [Fact]
    public void StarAStation()
    {
        var bremen = Known("Radio Bremen");
        var favorites = Library.Groups.First();
        Library.Add(favorites, bremen);
        var browse = Render<Browse>();

        var star = browse.WaitForElement(".row:nth-child(2) .star");
        Assert.Equal("false", star.GetAttribute("aria-pressed"));
        star.Click();

        Assert.Equal([bremen, Known("Jazz Lounge")], favorites.Stations);
        browse.WaitForAssertion(() => Assert.Equal("true", browse.Find(".row:nth-child(2) .star").GetAttribute("aria-pressed")));
        Assert.Equal("Remove from Favorites", browse.Find(".row:nth-child(2) .star").GetAttribute("aria-label"));
    }

    [Fact]
    public void UnstarAStation()
    {
        var jazz = Known("Jazz Lounge");
        var favorites = Library.Groups.First();
        Library.Add(favorites, jazz);
        Play(jazz);
        var now = Render<NowPlaying>();
        var browse = Render<Browse>();
        var page = Render<StationPage>(parameters => parameters.Add(p => p.Index, IndexOf("Jazz Lounge")));
        var bar = Render<PlayerBar>();
        browse.WaitForElement(".row");

        now.Find(".now-controls .star").Click();

        Assert.Empty(favorites.Stations);
        now.WaitForAssertion(() => Assert.Equal("false", now.Find(".star").GetAttribute("aria-pressed")));
        browse.WaitForAssertion(() => Assert.Equal("false", browse.Find(".row:nth-child(2) .star").GetAttribute("aria-pressed")));
        page.WaitForAssertion(() => Assert.Equal("false", page.Find(".now-controls .star").GetAttribute("aria-pressed")));
        bar.WaitForAssertion(() => Assert.Equal("false", bar.Find(".star").GetAttribute("aria-pressed")));
        Assert.Equal("Add to Favorites", bar.Find(".star").GetAttribute("aria-label"));
    }

    [Fact]
    public void RenamedFavorites()
    {
        Load();
        Library.Edit(Library.Groups.First(), "Best", null, null);

        var browse = Render<Browse>();

        var star = browse.WaitForElement(".row .star");
        Assert.Equal("Add to Best", star.GetAttribute("aria-label"));
    }

    // The phone layout's CSS hides the star inside the player, which on the phone is the mini-player.
    [Fact]
    public void MiniPlayerOnThePhone()
    {
        Play(Known("Jazz Lounge"));

        var app = RenderApp();

        Assert.Single(app.FindAll(".player .player-controls .star"));
    }

    // A station that plays before the library has loaded, as a hand check's can.
    [Fact]
    public void NoStarBeforeTheLoad()
    {
        Play(Station("Hand check", Lounge));

        var bar = Render<PlayerBar>();

        Assert.Empty(bar.FindAll(".star"));
    }
}
