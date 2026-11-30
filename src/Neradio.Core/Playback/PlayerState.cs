namespace Neradio.Core.Playback;

public enum PlayerState
{
    Stopped,
    Connecting,
    Playing,
    // Silent after its audio ran out, until enough is buffered to play on. Counts as playing.
    Buffering,
    Reconnecting,
    // Stopped by an interruption, and plays again when it ends.
    Interrupted,
    // Stopped because no stream of the station is in a format the app can play.
    Unsupported,
}
