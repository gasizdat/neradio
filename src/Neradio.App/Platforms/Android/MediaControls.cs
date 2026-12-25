using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Media;
using Android.Media.Session;
using Android.Net.Wifi;
using Android.OS;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.UI;

namespace Neradio.App;

// The media session, its notification and the foreground service follow the player. The session
// stays active after a stop, so the notification and the headset buttons can play the station
// again: it's created once, for the app's lifetime, and not by the service.
internal sealed class MediaControls
{
    public const string PlayAction = "io.github.gasizdat.neradio.PLAY";
    public const string StopAction = "io.github.gasizdat.neradio.STOP";

    private const string Channel = "playback";
    private const int NotificationId = 1;
    private const int LogoSize = 512;

    private readonly Lock _gate = new();
    private readonly Context _context;
    private readonly Player _player;
    private readonly HttpClient _http;
    private readonly UserLibrary _library;
    private readonly PageDrawing _drawing;
    private readonly MediaSession _session;
    private readonly NotificationManager _notifications;
    private readonly PowerManager.WakeLock _wakeLock;
    private readonly WifiManager.WifiLock _wifiLock;
    private readonly AudioManager _audio;
    private readonly AudioFocusRequestClass _focus;
    private bool _hasFocus;
    private PlaybackService? _service;
    // StartForegroundService was called, and the service hasn't started yet.
    private bool _starting;
    // The logo is loaded again when the station or the user's logo for it changes, and when the station
    // is played while none shows.
    private (Station Station, string? UserLogo)? _logoKey;
    private Bitmap? _logo;
    private PlayerState _state;
    // What the notification shows. A StateChanged that changes none of it, such as a sleep timer, posts
    // nothing, so a notification the user swiped away doesn't come back.
    private (Station Station, string Name, string? Text, bool Active, Bitmap? Logo)? _notified;

    public MediaControls(Player player, HttpClient http, UserLibrary library, PageDrawing drawing)
    {
        _context = Android.App.Application.Context;
        _player = player;
        _http = http;
        _library = library;
        _drawing = drawing;
        _notifications = (NotificationManager)_context.GetSystemService(Context.NotificationService)!;
        var channel = new NotificationChannel(Channel, "Playback", NotificationImportance.Low);
        _notifications.CreateNotificationChannel(channel);

        var power = (PowerManager)_context.GetSystemService(Context.PowerService)!;
        _wakeLock = power.NewWakeLock(WakeLockFlags.Partial, "neradio:playback")!;
        var wifi = (WifiManager)_context.GetSystemService(Context.WifiService)!;
        // Android 14 replaces this mode with one that works only with the screen on. Before 14 it
        // keeps Wi-Fi awake with the screen off.
#pragma warning disable CA1422
        _wifiLock = wifi.CreateWifiLock(Android.Net.WifiMode.FullHighPerf, "neradio:playback")!;
#pragma warning restore CA1422

        _audio = (AudioManager)_context.GetSystemService(Context.AudioService)!;
        var attributes = new AudioAttributes.Builder()
            .SetUsage(AudioUsageKind.Media)!
            .SetContentType(AudioContentType.Music)!
            .Build()!;
        _focus = new AudioFocusRequestClass.Builder(AudioFocus.Gain)
            .SetAudioAttributes(attributes)!
            .SetOnAudioFocusChangeListener(new FocusListener(player))!
            .Build()!;
        // Android sends it only to receivers registered at run time.
        var noisy = new IntentFilter(AudioManager.ActionAudioBecomingNoisy);
        _context.RegisterReceiver(new NoisyReceiver(player), noisy);

        _session = new MediaSession(_context, "neradio");
        _session.SetCallback(new Callback(this));
        _session.Active = true;
        // Also on every change to the shown title.
        player.StateChanged += Update;
        // And on the user's names and logos, as on the playing station's.
        library.Changed += Update;
    }

    public void Play()
    {
        if (_player.Station is { } station)
            _player.Play(station);
    }

    public void Stop() => _player.Stop(StopKind.User);

    // The service calls this when it starts. Android ends the app unless it enters the foreground
    // in time, even if playback stopped in the meantime.
    public void Started(PlaybackService service)
    {
        lock (_gate)
        {
            _starting = false;
            var station = _player.Station;
            var state = _player.State;
            // Deleted as the service started.
            var notification = station is null ? EmptyNotice() : Notice(station, state);
            service.StartForeground(NotificationId, notification, Android.Content.PM.ForegroundService.TypeMediaPlayback);
            if (station is not null && IsActive(state))
            {
                _service = service;
                RequestFocus();
            }
            else
                Leave(service, station);
        }
    }

    private static bool IsActive(PlayerState state) =>
        state is PlayerState.Connecting or PlayerState.Playing or PlayerState.Buffering or PlayerState.Reconnecting or PlayerState.Interrupted;

    private void Update()
    {
        lock (_gate)
        {
            var state = _player.State;
            var station = _player.Station;
            if (station is null)
            {
                LetGo();
                return;
            }
            var logoKey = (station, station.UserLogo);
            var isNew = logoKey != _logoKey;
            if (isNew)
            {
                _logoKey = logoKey;
                // The user's picture is a file of the app's own, so a change to it posts once, with it.
                var picture = station.UserPicture is { } name ? _library.ReadPicture(name) : null;
                _logo = Scaled(picture);
            }
            // At start the device may be offline, or the page not there yet to draw an SVG.
            var isTriedAgain = state == PlayerState.Connecting && _state != PlayerState.Connecting && _logo is null;
            _state = state;
            if ((isNew || isTriedAgain) && station.UserPicture is null && station.DisplayLogo is { } url)
                _ = LoadLogoAsync(logoKey, url);

            // Focus is kept through an interruption, or it wouldn't come back when the interruption
            // ends.
            var active = IsActive(state);
            if (!active)
                AbandonFocus();

            _session.SetMetadata(Metadata(station, state));
            _session.SetPlaybackState(SessionState(state));
            HoldLocks(state is PlayerState.Connecting or PlayerState.Playing or PlayerState.Buffering or PlayerState.Reconnecting);

            // Android may refuse to start a foreground service from the background, as after a
            // call, so the service stays in the foreground until playback stops.
            if (active && _service is null && !_starting)
            {
                _starting = true;
                var intent = new Intent(_context, typeof(PlaybackService));
                try
                {
                    _context.StartForegroundService(intent);
                }
                // Refused from the background: Android 12's ForegroundServiceStartNotAllowedException.
                catch (Java.Lang.IllegalStateException)
                {
                    _starting = false;
                    // The stop updates the controls again.
                    _player.Stop(StopKind.System);
                }
                return;
            }
            if (!active && _service is { } service)
            {
                _service = null;
                Leave(service, station);
            }
            // A stopped station's notification is posted again only while it's shown, so a rename
            // doesn't bring back one the user swiped away. The session's metadata above still changes.
            var notified = (station, station.DisplayName, Text(state), active, _logo);
            if (!_starting && notified != _notified && (active || IsShown()))
            {
                _notified = notified;
                _notifications.Notify(NotificationId, Notice(station, state));
            }
        }
    }

    // Before the first station is selected, and once the selected one is deleted. A service that's still
    // starting leaves in Started.
    private void LetGo()
    {
        AbandonFocus();
        HoldLocks(false);
        if (_service is { } service)
        {
            _service = null;
            Leave(service, null);
        }
        // A stopped station's, which its service left behind.
        _notifications.Cancel(NotificationId);
        _session.SetMetadata(null);
        _session.SetPlaybackState(null);
        _logoKey = null;
        _logo = null;
        _notified = null;
    }

    private void AbandonFocus()
    {
        if (!_hasFocus)
            return;
        _audio.AbandonAudioFocusRequest(_focus);
        _hasFocus = false;
    }

    private bool IsShown()
    {
        var shown = _notifications.GetActiveNotifications() ?? [];
        return shown.Any(notification => notification.Id == NotificationId);
    }

    // Android ignores the request from an app in the background until its service is in the
    // foreground.
    private void RequestFocus()
    {
        var granted = _audio.RequestAudioFocus(_focus) == AudioFocusRequest.Granted;
        if (granted)
            _hasFocus = true;
        else
            // As during a call. The stop updates the controls again.
            _player.Stop(StopKind.System);
    }

    // The notification stays while there's a station, so it can play it again.
    private static void Leave(PlaybackService service, Station? station)
    {
        service.StopForeground(station is null ? StopForegroundFlags.Remove : StopForegroundFlags.Detach);
        service.StopSelf();
    }

    private void HoldLocks(bool hold)
    {
        if (hold && !_wakeLock.IsHeld)
        {
            _wakeLock.Acquire();
            _wifiLock.Acquire();
        }
        else if (!hold && _wakeLock.IsHeld)
        {
            _wakeLock.Release();
            _wifiLock.Release();
        }
    }

    // What the station waits for, or its track title: the session's title and the notification's text,
    // under the station's name.
    private string? Text(PlayerState state) => PlayerStatus.Waiting(state) ?? _player.Title;

    private MediaMetadata Metadata(Station station, PlayerState state)
    {
        var builder = new MediaMetadata.Builder()
            .PutString(MediaMetadata.MetadataKeyTitle, Text(state) ?? station.DisplayName)!
            .PutString(MediaMetadata.MetadataKeyArtist, station.DisplayName)!;
        if (_logo is not null)
            builder.PutBitmap(MediaMetadata.MetadataKeyArt, _logo);
        return builder.Build()!;
    }

    // Headset buttons toggle through PlayPause: a press stops a station that plays, connects or is
    // interrupted, and plays a stopped one. Android 13 and later draw a paused session with a play
    // button, so an interruption shows as playing: a press during a call is the user's stop. A
    // rebuffer, a connect and a reconnect, which can last minutes, show as playing too: a press on a
    // buffering session calls OnPlay, and Android 16 draws it with a spinner and no button.
    private static PlaybackState SessionState(PlayerState state)
    {
        var (shown, actions) = IsActive(state)
            ? (PlaybackStateCode.Playing, PlaybackState.ActionPause | PlaybackState.ActionStop)
            : (PlaybackStateCode.Stopped, PlaybackState.ActionPlay);
        return new PlaybackState.Builder()
            .SetState(shown, PlaybackState.PlaybackPositionUnknown, 1f)!
            .SetActions(actions | PlaybackState.ActionPlayPause)!
            .Build()!;
    }

    private Notification EmptyNotice() =>
        new Notification.Builder(_context, Channel)
            .SetSmallIcon(Android.Resource.Drawable.IcMediaPlay)!
            .SetContentTitle("neradio")!
            .Build()!;

    private Notification Notice(Station station, PlayerState state)
    {
        var active = IsActive(state);
        var open = new Intent(_context, typeof(MainActivity));
        var content = PendingIntent.GetActivity(_context, 0, open, PendingIntentFlags.Immutable);
        // Android 13 and later draw the buttons from the session; earlier versions from these.
        var action = active
            ? Button(Android.Resource.Drawable.IcMediaPause, "Stop", StopAction)
            : Button(Android.Resource.Drawable.IcMediaPlay, "Play", PlayAction);
        var style = new Notification.MediaStyle()
            .SetMediaSession(_session.SessionToken)!
            .SetShowActionsInCompactView(0);
        var builder = new Notification.Builder(_context, Channel)
            .SetSmallIcon(Android.Resource.Drawable.IcMediaPlay)!
            .SetContentTitle(station.DisplayName)!
            .SetContentText(Text(state))!
            .SetContentIntent(content)!
            .SetOngoing(active)!
            .SetVisibility(NotificationVisibility.Public)!
            .AddAction(action)!
            .SetStyle(style)!;
        if (_logo is not null)
            builder.SetLargeIcon(_logo);
        return builder.Build()!;
    }

    private Notification.Action Button(int icon, string title, string name)
    {
        var intent = new Intent(_context, typeof(NotificationButtonReceiver)).SetAction(name);
        var pending = PendingIntent.GetBroadcast(_context, 0, intent, PendingIntentFlags.Immutable);
        var image = Android.Graphics.Drawables.Icon.CreateWithResource(_context, icon);
        var label = new Java.Lang.String(title);
        var builder = new Notification.Action.Builder(image, label, pending);
        return builder.Build()!;
    }

    // The list's logo, from the network. One that can't be loaded shows no logo.
    private async Task LoadLogoAsync((Station Station, string? UserLogo) key, Uri url)
    {
        try
        {
            var bytes = await _http.GetByteArrayAsync(url).ConfigureAwait(false);
            var logo = Scaled(bytes);
            if (logo is null)
            {
                var drawn = await _drawing.SvgToPngAsync(bytes).ConfigureAwait(false);
                logo = Scaled(drawn);
            }
            if (logo is null)
                return;
            lock (_gate)
            {
                if (key != _logoKey)
                    return;
                _logo = logo;
            }
            Update();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
        }
    }

    // The session's metadata crosses to the system in one binder call, which a large bitmap
    // overflows. Null for no picture, or one that doesn't decode.
    private static Bitmap? Scaled(byte[]? picture) => picture is null ? null : PicturePicker.Decode(picture, LogoSized);

    // CreateScaledBitmap throws for a side of 0 px.
    private static (int Width, int Height) LogoSized(int width, int height)
    {
        var longer = Math.Max(width, height);
        var scale = Math.Min(1f, (float)LogoSize / longer);
        var scaledWidth = (int)(width * scale);
        var scaledHeight = (int)(height * scale);
        return (Math.Max(1, scaledWidth), Math.Max(1, scaledHeight));
    }

    private sealed class Callback(MediaControls controls) : MediaSession.Callback
    {
        public override void OnPlay() => controls.Play();
        public override void OnPause() => controls.Stop();
        public override void OnStop() => controls.Stop();
    }

    private sealed class FocusListener(Player player) : Java.Lang.Object, AudioManager.IOnAudioFocusChangeListener
    {
        public void OnAudioFocusChange(AudioFocus focusChange)
        {
            switch (focusChange)
            {
                case AudioFocus.Gain:
                    player.Duck(false);
                    player.EndInterruption();
                    break;
                // Android doesn't lower an AAudio player, as BASS's, for a prompt itself.
                case AudioFocus.LossTransientCanDuck:
                    player.Duck(true);
                    break;
                case AudioFocus.LossTransient:
                    player.Stop(StopKind.Interruption);
                    break;
                case AudioFocus.Loss:
                    player.Stop(StopKind.System);
                    break;
            }
        }
    }

    // Headphones unplugged, or a Bluetooth audio device gone.
    private sealed class NoisyReceiver(Player player) : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent) => player.Stop(StopKind.System);
    }
}
