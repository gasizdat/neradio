using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.UI;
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
    private readonly HttpClient _http;
    private readonly UserLibrary _library;
    private readonly PageDrawing _drawing;
    // Holds the controls: they go when it's collected.
    private readonly MediaPlayer _host;
    private readonly SystemMediaTransportControls _controls;
    // The logo is loaded again when the station or the user's logo for it changes, and when the station
    // is played while none shows.
    private (Station Station, string? UserLogo)? _shown;
    private PlayerState _state;

    public MediaControls(Player player, HttpClient http, UserLibrary library, PageDrawing drawing)
    {
        _player = player;
        _http = http;
        _library = library;
        _drawing = drawing;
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
            var display = _controls.DisplayUpdater;
            // None before the first one is selected, and once the selected one is deleted.
            if (_player.Station is not { } station)
            {
                _shown = null;
                _controls.IsEnabled = false;
                display.ClearAll();
                display.Update();
                return;
            }
            var state = _player.State;
            _controls.IsEnabled = true;
            _controls.PlaybackStatus = Status(state);
            display.Type = MediaPlaybackType.Music;
            display.MusicProperties.Title = PlayerStatus.Waiting(state) ?? _player.Title ?? station.DisplayName;
            display.MusicProperties.Artist = station.DisplayName;
            var shown = (station, station.UserLogo);
            var isNew = shown != _shown;
            if (isNew)
            {
                _shown = shown;
                var picture = station.UserPicture is { } name ? _library.ReadPicture(name) : null;
                display.Thumbnail = picture is null ? null : Thumbnail(picture);
            }
            // At start the device may be offline, or the page not there yet to draw an SVG.
            var isTriedAgain = state == PlayerState.Connecting && _state != PlayerState.Connecting && display.Thumbnail is null;
            _state = state;
            if ((isNew || isTriedAgain) && station.UserPicture is null && station.DisplayLogo is { } url)
                _ = LoadLogoAsync(shown, url);
            display.Update();
        }
    }

    // The list's logo, from the network. One that can't be loaded or decoded shows no logo.
    private async Task LoadLogoAsync((Station Station, string? UserLogo) key, Uri url)
    {
        try
        {
            var bytes = await _http.GetByteArrayAsync(url).ConfigureAwait(false);
            var png = await ToPngAsync(bytes).ConfigureAwait(false);
            if (png is null)
                return;
            lock (_gate)
            {
                if (key != _shown)
                    return;
                var display = _controls.DisplayUpdater;
                display.Thumbnail = Thumbnail(png);
                display.Update();
            }
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
        }
    }

    private async Task<byte[]?> ToPngAsync(byte[] logo)
    {
        try
        {
            return await PicturePicker.ToPngAsync(logo).ConfigureAwait(false);
        }
        catch (COMException)
        {
            return await _drawing.SvgToPngAsync(logo).ConfigureAwait(false);
        }
    }

    // Windows clones the stream before reading it, which a wrapped .NET stream can't do.
    private static RandomAccessStreamReference Thumbnail(byte[] picture)
    {
        var stream = new InMemoryRandomAccessStream();
        var buffer = picture.AsBuffer();
        stream.WriteAsync(buffer).AsTask().GetAwaiter().GetResult();
        stream.Seek(0);
        return RandomAccessStreamReference.CreateFromStream(stream);
    }

    // A station that connects shows as playing, so the key stops it.
    private static MediaPlaybackStatus Status(PlayerState state) => state switch
    {
        PlayerState.Connecting or PlayerState.Playing or PlayerState.Buffering or PlayerState.Reconnecting => MediaPlaybackStatus.Playing,
        _ => MediaPlaybackStatus.Stopped,
    };
}
