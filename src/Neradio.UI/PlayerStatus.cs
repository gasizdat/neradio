using Neradio.Core.Playback;
using Neradio.Core.Stations;

namespace Neradio.UI;

// The player bar and Now playing say the same, from this one place.
public static class PlayerStatus
{
    // The buffered audio and the level it waits for, while Buffering. The screens read them after the
    // state, so a station that has just played on can come with no level: its StateChanged follows.
    public static string Line(PlayerState state, string? title, TimeSpan? buffered, TimeSpan? waitingFor) => (state, buffered, waitingFor) switch
    {
        (PlayerState.Buffering, { } audio, { } level) => Buffering(audio, level),
        (PlayerState.Playing or PlayerState.Buffering, _, _) => title ?? "No track titles from this station",
        (PlayerState.Connecting, _, _) => "Connecting…",
        (PlayerState.Reconnecting, _, _) => "Reconnecting…",
        (PlayerState.Interrupted, _, _) => "Waiting for the call or alarm to end",
        (PlayerState.Unsupported, _, _) => "This station's format isn't supported",
        _ => "Stopped",
    };

    // The lamp's data-status in the CSS.
    public static string Lamp(PlayerState state) => state.ToString().ToLowerInvariant();

    // Whether the station's button stops it rather than plays it. During an interruption it stops
    // it for good, as the media notification's button does.
    public static bool IsActive(Player player, Station station) =>
        player.Station == station && player.State is not (PlayerState.Stopped or PlayerState.Unsupported);

    public static void Toggle(Player player, Station station)
    {
        if (IsActive(player, station))
            player.Stop(StopKind.User);
        else
            player.Play(station);
    }

    // In whole seconds, rounded down. The level is reached as the stream plays on.
    private static string Buffering(TimeSpan audio, TimeSpan level)
    {
        var seconds = (int)Math.Min(audio.TotalSeconds, level.TotalSeconds);
        return $"Buffering… {seconds} / {(int)level.TotalSeconds} s";
    }
}
