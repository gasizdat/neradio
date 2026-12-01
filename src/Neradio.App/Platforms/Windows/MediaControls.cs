using System.Runtime.InteropServices.WindowsRuntime;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Windows.Media;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace Neradio.App;

// Windows' media controls and the media keys follow the player. They come from a Windows media
// player that plays nothing: an app without a package or a window handle has no other way to
// them.
internal sealed class MediaControls
{
    private readonly Lock _gate = new();
    private readonly Player _player;
    private readonly UserLibrary _library;
    // Holds the controls: they go when it's collected.
    private readonly MediaPlayer _host;
    private readonly SystemMediaTransportControls _controls;
    // Windows fetches the logo each time it's set, so it's set only when the station or the user's
    // logo for it changes.
    private (Station Station, string? UserLogo)? _shown;

    public MediaControls(Player player, UserLibrary library)
    {
        _player = player;
        _library = library;
        _host = new MediaPlayer();
        _host.CommandManager.IsEnabled = false;
        _controls = _host.SystemMediaTransportControls;
        _controls.IsPlayEnabled = true;
        _controls.IsPauseEnabled = true;
        _controls.IsStopEnabled = true;
        _controls.ButtonPressed += Pressed;
        // Also on every change to the shown title.
        player.StateChanged += Update;
        // And on the user's names and logos, as on the playing station's.
        library.Changed += Update;
    }

    // The play/pause key sends Pause while the controls show Playing, and Play otherwise.
    private void Pressed(SystemMediaTransportControls sender, SystemMediaTransportControlsButtonPressedEventArgs args)
    {
        switch (args.Button)
        {
            case SystemMediaTransportControlsButton.Play when _player.Station is { } station:
                _player.Play(station);
                break;
            case SystemMediaTransportControlsButton.Pause or SystemMediaTransportControlsButton.Stop:
                _player.Stop(StopKind.User);
                break;
        }
    }

    private void Update()
    {
        lock (_gate)
        {
            if (_player.Station is not { } station)
                return;
            _controls.IsEnabled = true;
            _controls.PlaybackStatus = Status(_player.State);
            var display = _controls.DisplayUpdater;
            display.Type = MediaPlaybackType.Music;
            display.MusicProperties.Title = _player.Title ?? station.DisplayName;
            display.MusicProperties.Artist = station.DisplayName;
            var shown = (station, station.UserLogo);
            if (shown != _shown)
            {
                _shown = shown;
                display.Thumbnail = Thumbnail(station);
            }
            display.Update();
        }
    }

    private RandomAccessStreamReference? Thumbnail(Station station)
    {
        if (station.UserPicture is { } picture)
        {
            var bytes = _library.ReadPicture(picture);
            if (bytes is null)
                return null;
            // Windows clones the stream before reading it, which a wrapped .NET stream can't do.
            var stream = new InMemoryRandomAccessStream();
            var buffer = bytes.AsBuffer();
            stream.WriteAsync(buffer).AsTask().GetAwaiter().GetResult();
            stream.Seek(0);
            return RandomAccessStreamReference.CreateFromStream(stream);
        }
        return station.DisplayLogo is { } logo ? RandomAccessStreamReference.CreateFromUri(logo) : null;
    }

    // A station that connects shows as playing, so the key stops it.
    private static MediaPlaybackStatus Status(PlayerState state) => state switch
    {
        PlayerState.Connecting or PlayerState.Playing or PlayerState.Buffering or PlayerState.Reconnecting => MediaPlaybackStatus.Playing,
        _ => MediaPlaybackStatus.Stopped,
    };
}
