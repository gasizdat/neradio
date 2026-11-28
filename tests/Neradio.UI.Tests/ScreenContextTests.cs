using Neradio.Core.Playback;

namespace Neradio.UI.Tests;

public sealed class ScreenContextTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");

    [Fact]
    public void StationPlaysOnTheFakes()
    {
        var station = Station("Jazz Lounge", Stream);

        Play(station);
        SendTitle(station, "Artist A - Song 1");

        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Equal("Artist A - Song 1", Player.Title);
    }
}
