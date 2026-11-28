using Neradio.Core.Playback;
using Neradio.Core.Stations;

namespace Neradio.UI;

// The player bar and Now playing say the same, from this one place.
public static class PlayerStatus
{
    public static string Line(PlayerState state, string? title) => state switch
    {
        PlayerState.Playing => title ?? "No track titles from this station",
        PlayerState.Connecting => "Connecting…",
        PlayerState.Reconnecting => "Reconnecting…",
        PlayerState.Interrupted => "Waiting for the call or alarm to end",
        PlayerState.Unsupported => "This station's format isn't supported",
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
}
