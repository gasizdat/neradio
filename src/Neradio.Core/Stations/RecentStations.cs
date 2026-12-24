using Neradio.Core.Playback;

namespace Neradio.Core.Stations;

// Selects the station that played last, then follows the player and keeps each station that plays as the
// latest.
public sealed class RecentStations(Player player, UserLibrary library, IUiThread ui)
{
    // The playing station once it's kept, until it stops: a title, a rebuffer, a reconnect, a call or a
    // cancelled switch doesn't bring it back after the user cleared the list.
    private Station? _noted;

    // On the UI's thread, once the stations are read.
    public void Start()
    {
        if (library.Recent.FirstOrDefault() is { } last)
            player.Select(last);
        player.StateChanged += () => _ = ui.RunAsync(Look);
        Look();
    }

    // The state is read before the station: a switch cancelled between the two would otherwise show the
    // station that couldn't be reached as playing.
    private void Look()
    {
        switch (player.State)
        {
            case PlayerState.Playing when player.Station is { } station && station != _noted:
                _noted = station;
                Keep(station);
                break;
            case PlayerState.Stopped or PlayerState.Unsupported:
                _noted = null;
                break;
        }
    }

    // One that can't be saved is left out with no message, as the user made no change.
    private void Keep(Station station)
    {
        try
        {
            library.AddRecent(station);
        }
        catch (SaveFailedException)
        {
        }
    }
}
