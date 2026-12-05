using Neradio.Core.Playback;

namespace Neradio.UI.Tests;

public sealed class PlayerStatusTests
{
    [Fact]
    public void BufferingInWholeSeconds()
    {
        var line = PlayerStatus.Line(PlayerState.Buffering, "Song", TimeSpan.FromSeconds(5.9), TimeSpan.FromSeconds(8));

        Assert.Equal("Buffering… 5 / 8 s", line);
    }

    // Read as the station plays on, after it has reached its level.
    [Fact]
    public void NeverMoreBufferedThanTheLevel()
    {
        var line = PlayerStatus.Line(PlayerState.Buffering, "Song", TimeSpan.FromSeconds(9), TimeSpan.FromSeconds(8));

        Assert.Equal("Buffering… 8 / 8 s", line);
    }

    // Read a moment after the station played on, before its StateChanged.
    [Fact]
    public void BufferingWithNoLevel()
    {
        var line = PlayerStatus.Line(PlayerState.Buffering, "Song", TimeSpan.FromSeconds(9), null);

        Assert.Equal("Song", line);
    }

    // Read a moment after the station stalled, before its StateChanged.
    [Fact]
    public void PlayingWithALevel()
    {
        var line = PlayerStatus.Line(PlayerState.Playing, "Song", TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(4));

        Assert.Equal("Song", line);
    }

    [Theory]
    [InlineData(PlayerState.Connecting, "Connecting…")]
    [InlineData(PlayerState.Reconnecting, "Reconnecting…")]
    [InlineData(PlayerState.Buffering, "Buffering…")]
    [InlineData(PlayerState.Interrupted, "Waiting for the call or alarm to end")]
    [InlineData(PlayerState.Playing, null)]
    [InlineData(PlayerState.Stopped, null)]
    [InlineData(PlayerState.Unsupported, null)]
    public void WaitingSaysWhatTheStationWaitsForWithNoCount(PlayerState state, string? words)
    {
        Assert.Equal(words, PlayerStatus.Waiting(state));
    }
}
