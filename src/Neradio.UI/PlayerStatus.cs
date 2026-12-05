using Neradio.Core.Playback;
using Neradio.Core.Stations;

namespace Neradio.UI;

// The player bar, Now playing and the system's media controls say the same, from this one place.
public static class PlayerStatus
{
    // The buffered audio and the level it waits for, while Buffering. The screens read them after the
    // state, so a station that has just played on can come with no level: its StateChanged follows.
    public static string Line(PlayerState state, string? title, TimeSpan? buffered, TimeSpan? waitingFor) => (state, buffered, waitingFor) switch
    {
        (PlayerState.Buffering, { } audio, { } level) => Buffering(audio, level),
        (PlayerState.Playing or PlayerState.Buffering, _, _) => title ?? "No track titles from this station",
        _ when Waiting(state) is { } words => words,
        (PlayerState.Unsupported, _, _) => "This station's format isn't supported",
        _ => "Stopped",
    };

    // What a selected station waits for while nothing is heard, with no count, as the media controls
    // show it in place of the title.
    public static string? Waiting(PlayerState state) => state switch
    {
        PlayerState.Connecting => "Connecting…",
        PlayerState.Reconnecting => "Reconnecting…",
        PlayerState.Buffering => "Buffering…",
        PlayerState.Interrupted => "Waiting for the call or alarm to end",
        _ => null,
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
