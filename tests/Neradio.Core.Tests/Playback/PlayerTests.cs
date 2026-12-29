using System.Net;
using System.Text;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Stations;

namespace Neradio.Core.Tests.Playback;

public sealed class PlayerTests
{
    private static readonly Uri Primary = new("https://a.example/live");
    private static readonly Uri Alternate = new("https://b.example/live");
    private static readonly Uri Other = new("https://c.example/live");
    private static readonly Uri Pls = new("https://lists.example/station.pls");
    private static readonly Uri M3u = new("https://lists.example/station.m3u");
    private static readonly Uri Hls = new("https://lists.example/station.m3u8");

    private readonly FakeTimeProvider _time = new();
    private readonly SettableClock _clock;
    private readonly FakeEngine _engine = new();
    private readonly FakeHttp _http;
    private readonly MemoryFolder _folder = new();
    private readonly Settings _settings;
    private readonly UserLibrary _library;
    private readonly Player _player;
    private readonly DateTimeOffset _start;
    private readonly List<string> _titleChanges = [];
    // Each title change's station, in step with _titleChanges.
    private readonly List<Station> _titleStations = [];
    private readonly List<PlayerState> _stateChanges = [];
    private readonly List<Station> _cancelledSwitches = [];

    public PlayerTests()
    {
        _clock = new SettableClock(_time);
        _http = new FakeHttp(_time);
        var client = new HttpClient(_http);
        _settings = new Settings(_folder);
        var list = new StationLibrary(new ListFile("""{"version": 1, "stations": []}"""), _folder);
        _library = new UserLibrary(list, new ListSources(client, _folder, _time), _folder, _time);
        _player = new Player(client, _clock, _engine, _settings, _library);
        _player.TitleChanged += (station, title) =>
        {
            _titleStations.Add(station);
            _titleChanges.Add(title);
        };
        _player.StateChanged += () => _stateChanges.Add(_player.State);
        _player.SwitchCancelled += _cancelledSwitches.Add;
        _start = _time.GetUtcNow();
    }

    // One station at a time

    [Fact]
    public void PlayingAnotherStation()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];

        var second = Station(Other);
        _player.Play(second);
        Assert.Same(second, _player.Station);
        Assert.False(first.IsLeaving);
        Assert.False(first.IsStopped);
        Plays(Other);

        Assert.True(first.IsLeaving);
        Assert.False(first.IsStopped);
        Assert.False(_engine.Streams[1].IsStopped);
        Assert.False(_engine.Streams[1].IsLeaving);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void PlayingAnotherStationWithTheCrossfadeOff()
    {
        _settings.SetCrossfade(false);
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];

        var second = Station(Other);
        _player.Play(second);
        Assert.Same(second, _player.Station);
        Assert.False(first.IsStopped);
        Plays(Other);

        Assert.True(first.IsStopped);
        Assert.False(_engine.Streams[1].IsStopped);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void PlayingAStationWhileNothingIsHeard()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _http.LastBody(Primary).End();
        var first = _engine.Streams[0];
        first.HasRunOut = true;
        var second = Station(Other);

        _player.Play(second);
        Assert.True(first.IsStopped);
        Advance(1);
        Advance(2);

        Assert.Same(second, _player.Station);
        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Equal([0, 0, 1, 3], RequestTimes());
        Assert.Empty(_cancelledSwitches);
    }

    // Crossfade between stations

    [Fact]
    public void SwitchWithNoPause()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];
        _player.Play(Station(Other));

        Ready(Other);

        Assert.True(first.IsLeaving);
        Assert.False(first.IsStopped);
        Assert.Equal(PlayerState.Connecting, _player.State);
        _engine.Streams[1].Play();
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void NewStationSlowToConnect()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];
        _player.Play(Station(Other));

        for (var second = 0; second < 40; second++)
        {
            Advance(1);
            _http.LastBody(Primary).Send([2]);
            _http.LastBody(Other).Send([3]);
        }
        Assert.Equal(41, first.Written.Length);
        Assert.False(first.IsLeaving);
        Plays(Other);

        Assert.True(first.IsLeaving);
        Assert.Equal([Primary, Other], _http.Requested);
    }

    [Fact]
    public void OneDownloadAtATime()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Play(Station(Other));

        Ready(Other);
        _http.LastBody(Primary).Send([9]);
        Advance(600);

        Assert.DoesNotContain((byte)9, _engine.Streams[0].Written);
        Assert.Equal([Primary, Other], _http.Requested);
    }

    [Fact]
    public void PlainPlayDoesNotFade()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        _player.Stop(StopKind.User);

        _player.Play(station);
        Plays(Primary);

        Assert.All(_engine.Streams, stream => Assert.False(stream.IsLeaving));
    }

    [Fact]
    public void SwitchWhileConnecting()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        _player.Play(Station(Primary));

        _player.Play(Station(Other));

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.False(_engine.Streams[0].IsLeaving);
    }

    // Its buffered audio plays on, but its reconnect stops.
    [Fact]
    public void SwitchWhileReconnecting()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        Listen(Primary, 60);
        _http.LastBody(Primary).End();
        _http.LastBody(Primary).Send([1]);

        _player.Play(Station(Other));
        Advance(5);

        Assert.False(_engine.Streams[0].IsLeaving);
        Assert.False(_engine.Streams[0].IsStopped);
        Assert.True(_engine.Streams[1].IsStopped);
        Assert.Equal(2, RequestTimes(Primary).Length);
    }

    [Fact]
    public void OldStationsConnectionLostDuringASwitch()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];
        _player.Play(Station(Other));

        _http.LastBody(Primary).End();
        Advance(5);

        Assert.Equal(1, first.PlayOuts);
        Assert.False(first.IsStopped);
        Assert.Equal([Primary, Other], _http.Requested);
    }

    [Fact]
    public void NewStationNeverConnects()
    {
        _http.Stream(Primary);
        var first = Station(Primary);
        _player.Play(first);
        Plays(Primary);
        var second = Station(Other);

        _player.Play(second);

        Assert.Same(first, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.False(_engine.Streams[0].IsStopped);
        Assert.False(_engine.Streams[0].IsLeaving);
        Assert.Equal([second], _cancelledSwitches);
        Advance(30);
        Assert.Single(RequestTimes(Other));
    }

    [Fact]
    public void NetworkChangeWhileTheOldStationPlaysOut()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        var first = Station(Primary);
        _player.Play(first);
        Plays(Primary);
        StallTimes(1);
        _player.Play(Station(Other));
        Advance(5);

        _player.NetworkChanged();
        Assert.Equal(1, _engine.Streams[0].PlayOuts);
        Assert.False(_engine.Streams[0].IsStopped);
        Advance(9);
        Assert.Empty(_cancelledSwitches);
        Advance(1);

        Assert.Equal([0, 0, 5, 15], RequestTimes());
        Assert.Same(first, _player.Station);
        Plays(Primary);
        Assert.Equal(TimeSpan.FromSeconds(4), _engine.Streams[^1].RebufferLevel);
    }

    // Selected station during a crossfade

    [Fact]
    public void SelectedStationWhileTheOldOnePlaysOut()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _stateChanges.Clear();
        var second = Station(Other);

        _player.Play(second);

        Assert.Same(second, _player.Station);
        Assert.Equal(PlayerState.Connecting, _player.State);
        Assert.Equal([PlayerState.Connecting], _stateChanges);
    }

    [Fact]
    public void OldStationsIcyTitleArrivesDuringTheOverlap()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        SendIcy("Artist B - Song 2");
        var old = _engine.Streams[0];
        _http.Stream(Other);

        _player.Play(Station(Other));
        old.Decoded = old.Written.Length;
        Advance(0.25);
        Plays(Other);

        Assert.Null(_player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void OldStationsOggTitleArrivesDuringTheOverlap()
    {
        _http.Stream(Primary, "audio/ogg");
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var old = _engine.Streams[0];

        _player.Play(Station(Other));
        old.ChangeTitle("Artist A - Song 1");
        Plays(Other);

        Assert.Null(_player.Title);
        Assert.Empty(_titleChanges);
    }

    [Fact]
    public void OldStationShownAgain()
    {
        var first = PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        _http.Hang(Other);
        _player.Play(Station(Other));
        SendIcy("Artist B - Song 2");
        SendIcy("Artist C - Song 3");
        var old = _engine.Streams[0];
        old.Decoded = old.Written.Length;
        Advance(5);
        SendIcy();

        Advance(5);

        Assert.Same(first, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Equal("Artist C - Song 3", _player.Title);
        Assert.Equal(PlayerState.Playing, _stateChanges[^1]);
        Decode();
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void OldStationsOggTitleShownAgain()
    {
        _http.Stream(Primary, "audio/ogg");
        _http.Hang(Other);
        var first = Station(Primary);
        _player.Play(first);
        _http.LastBody(Primary).Send([1]);
        var old = _engine.Streams[0];
        old.ChangeTitle("Artist A - Song 1");
        old.Play();
        _player.Play(Station(Other));
        old.ChangeTitle("Artist B - Song 2");
        Advance(5);
        _http.LastBody(Primary).Send([1]);

        Advance(5);

        Assert.Same(first, _player.Station);
        Assert.Equal("Artist B - Song 2", _player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void EachTitleAroundASwitchComesWithItsStation()
    {
        var first = PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        _http.Stream(Other, metaInt: 4);
        var second = Station(Other);
        _player.Play(second);
        SendIcy("Artist B - Song 2", Other);
        _engine.Streams[^1].Play();
        Decode();

        Assert.Equal(["Artist A - Song 1", "Artist B - Song 2"], _titleChanges);
        Assert.Equal([first, second], _titleStations);
    }

    [Fact]
    public void TitleAfterACancelledSwitchComesWithTheOldStation()
    {
        var first = PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        _http.Hang(Other);
        _player.Play(Station(Other));
        Advance(5);
        SendIcy();
        Advance(5);
        Assert.Same(first, _player.Station);

        SendIcy("Artist B - Song 2");
        Decode();

        Assert.Equal(["Artist A - Song 1", "Artist B - Song 2"], _titleChanges);
        Assert.Equal([first, first], _titleStations);
    }

    // What ends a crossfade

    [Theory]
    [InlineData(StopKind.User)]
    [InlineData(StopKind.Interruption)]
    [InlineData(StopKind.System)]
    public void StopWhileTheOldStationPlaysOut(StopKind kind)
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Play(Station(Other));

        _player.Stop(kind);
        Advance(30);

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.Equal([Primary, Other], _http.Requested);
        Assert.Empty(_cancelledSwitches);
    }

    [Fact]
    public void StopDuringTheCrossfade()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Play(Station(Other));
        Plays(Other);

        _player.Stop(StopKind.User);

        Assert.All(_engine.Streams, stream => Assert.True(stream.IsStopped));
    }

    [Fact]
    public void SleepTimerRunsOutWhileTheOldStationPlaysOut()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(1));
        _player.Play(Station(Other));

        for (var second = 0; second < 60; second++)
        {
            Advance(1);
            _http.LastBody(Primary).Send([1]);
            _http.LastBody(Other).Send([1]);
        }

        Assert.All(_engine.Streams, stream => Assert.True(stream.IsStopped));
        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    [Fact]
    public void ThirdStation()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _http.Stream(Alternate);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];
        _player.Play(Station(Other));

        _player.Play(Station(Alternate));
        Assert.True(_engine.Streams[1].IsStopped);
        Assert.False(first.IsStopped);
        Assert.False(first.IsLeaving);
        Plays(Alternate);

        Assert.True(first.IsLeaving);
        Assert.False(_engine.Streams[2].IsLeaving);
    }

    [Fact]
    public void ThirdStationThatCannotBeReached()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        var first = Station(Primary);
        _player.Play(first);
        Plays(Primary);
        _player.Play(Station(Other));
        var third = Station(Alternate);

        _player.Play(third);

        Assert.Same(first, _player.Station);
        Assert.False(_engine.Streams[0].IsStopped);
        Assert.Equal([third], _cancelledSwitches);
    }

    // The second station is audible once it's ready, before its Playing arrives.
    [Fact]
    public void ThirdStationDuringTheFade()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _http.Stream(Alternate);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];
        _player.Play(Station(Other));
        Ready(Other);
        var second = _engine.Streams[1];

        _player.Play(Station(Alternate));
        Assert.True(first.IsStopped);
        Assert.False(second.IsStopped);
        Assert.False(second.IsLeaving);
        second.Play();
        Assert.Equal(PlayerState.Connecting, _player.State);
        Plays(Alternate);

        Assert.True(second.IsLeaving);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    // Its Playing arrives while it's held. Taken back, it counts as played: its title shows, and once
    // it has played a minute, a lost connection reconnects at once.
    [Fact]
    public void ThirdStationBetweenTheSecondsReadyAndItsPlaying()
    {
        _http.Stream(Primary);
        _http.Stream(Other, "audio/ogg");
        _http.Hang(Alternate);
        _player.Play(Station(Primary));
        Plays(Primary);
        var second = Station(Other);
        _player.Play(second);
        _http.LastBody(Other).Send([1]);
        var stream = _engine.Streams[1];
        stream.ChangeTitle("Artist A - Song 1");
        stream.BeReady();
        _player.Play(Station(Alternate));
        stream.Play();
        Advance(5);
        _http.LastBody(Other).Send([1]);

        Advance(5);

        Assert.Same(second, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Equal("Artist A - Song 1", _player.Title);
        Listen(Other, 60);
        _http.LastBody(Other).End();
        Assert.Equal([0, 70], RequestTimes(Other));
    }

    [Fact]
    public void NewStationInAnUnsupportedFormat()
    {
        _http.Stream(Primary);
        _http.Stream(Other, "audio/flac");
        var first = Station(Primary);
        _player.Play(first);
        Plays(Primary);
        var second = Station(Other);
        _player.Play(second);

        _engine.Streams[1].RejectFormat();

        Assert.False(_engine.Streams[0].IsStopped);
        Assert.Same(first, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Equal([second], _cancelledSwitches);
    }

    // The new station's first round decides a switch

    [Fact]
    public void NewStationAnswersAnHttpError()
    {
        _http.Stream(Primary);
        _http.Status(Other, HttpStatusCode.Unauthorized);
        var first = Station(Primary);
        _player.Play(first);
        Plays(Primary);
        var second = Station(Other);

        _player.Play(second);

        Assert.Same(first, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.False(_engine.Streams[0].IsStopped);
        Assert.False(_engine.Streams[0].IsLeaving);
        Assert.Equal([second], _cancelledSwitches);
    }

    [Fact]
    public void SecondStreamPlays()
    {
        _http.Stream(Primary);
        _http.Stream(Alternate);
        _player.Play(Station(Primary));
        Plays(Primary);
        var second = Station(Other, Alternate);

        _player.Play(second);
        Plays(Alternate);

        Assert.Same(second, _player.Station);
        Assert.True(_engine.Streams[0].IsLeaving);
        Assert.Empty(_cancelledSwitches);
    }

    [Fact]
    public void OldStationLostBeforeTheRoundEnds()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        var first = Station(Primary);
        _player.Play(first);
        Plays(Primary);
        StallTimes(1);
        _player.Play(Station(Other));
        _http.LastBody(Primary).End();
        _engine.Streams[0].HasRunOut = true;
        _stateChanges.Clear();

        Advance(10);

        Assert.Same(first, _player.Station);
        Assert.Equal([PlayerState.Reconnecting], _stateChanges);
        Assert.Equal([0, 0, 10], RequestTimes());
        Plays(Primary);
        Assert.Equal(TimeSpan.FromSeconds(8), _engine.Streams[^1].RebufferLevel);
    }

    [Fact]
    public void OldStationRebufferingWhenTheSwitchIsCancelled()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Play(Station(Other));
        _engine.Streams[0].Stall();
        Advance(5);
        _http.LastBody(Primary).Send([1]);

        Advance(5);

        Assert.Equal(PlayerState.Buffering, _player.State);
        Assert.Equal(TimeSpan.FromSeconds(4), _player.WaitingFor);
    }

    [Fact]
    public void BackToTheOldStation()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        var first = Station(Primary);
        _player.Play(first);
        Plays(Primary);
        _player.Play(Station(Other));
        _stateChanges.Clear();

        _player.Play(first);

        Assert.Same(first, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Equal([PlayerState.Playing], _stateChanges);
        Assert.False(_engine.Streams[0].IsStopped);
        Assert.False(_engine.Streams[0].IsLeaving);
        Assert.Equal([Primary, Other], _http.Requested);
        Assert.Empty(_cancelledSwitches);
        _http.LastBody(Primary).Send([2]);
        Assert.Equal([1, 2], _engine.Streams[0].Written);
    }

    [Fact]
    public void SecondSwitchAfterACancel()
    {
        _http.Stream(Primary);
        _http.Stream(Alternate);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Play(Station(Other));
        var first = _engine.Streams[0];

        _player.Play(Station(Alternate));
        Assert.False(first.IsStopped);
        Assert.False(first.IsLeaving);
        Plays(Alternate);

        Assert.True(first.IsLeaving);
    }

    [Fact]
    public void LaterLossesReconnect()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var second = Station(Other);
        _player.Play(second);
        Plays(Other);

        _http.Refuse(Other);
        _http.LastBody(Other).End();
        Advance(1);
        Advance(2);

        Assert.Same(second, _player.Station);
        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Equal([0, 1, 3], RequestTimes(Other));
        Assert.Empty(_cancelledSwitches);
    }

    [Fact]
    public void PlainPlayOfAStationThatCannotBeReached()
    {
        _player.Play(Station(Other));
        Advance(1);
        Advance(2);

        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Equal([0, 1, 3], RequestTimes());
        Assert.Empty(_cancelledSwitches);
    }

    // The crossfade setting

    // Without a leaving stream, the engine has nothing to fade from.
    [Fact]
    public void CrossfadeOff()
    {
        _settings.SetCrossfade(false);
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];

        _player.Play(Station(Other));
        Assert.False(first.IsStopped);
        Ready(Other);

        Assert.True(first.IsStopped);
        Assert.All(_engine.Streams, stream => Assert.False(stream.IsLeaving));
    }

    [Fact]
    public void SettingTurnedOffDuringACrossfade()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Play(Station(Other));
        Plays(Other);

        _settings.SetCrossfade(false);

        var first = _engine.Streams[0];
        Assert.True(first.IsLeaving);
        Assert.False(first.IsStopped);
    }

    [Fact]
    public void CrossfadeTurnedOnAgain()
    {
        _settings.SetCrossfade(false);
        _settings.SetCrossfade(true);
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.Play(Station(Other));
        Plays(Other);

        var first = _engine.Streams[0];
        Assert.True(first.IsLeaving);
        Assert.False(first.IsStopped);
    }

    // Stopping a live stream

    [Fact]
    public void StopAndPlayAgain()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);

        _player.Stop(StopKind.User);
        Advance(60);
        _player.Play(station);
        Plays(Primary);

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.Equal(2, _engine.Streams.Count);
        Assert.Equal([0, 60], RequestTimes());
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void StoppedStationStaysSelected()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);

        _player.Stop(StopKind.User);

        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.Same(station, _player.Station);
        Assert.True(_engine.Streams[0].IsStopped);
    }

    [Fact]
    public void SelectedStationIsStoppedUntilItsPlayed()
    {
        _http.Stream(Primary);
        var station = Station(Primary);

        _player.Select(station);

        Assert.Same(station, _player.Station);
        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.Equal([PlayerState.Stopped], _stateChanges);
        Advance(60);
        Assert.Empty(_http.Requests);
        _player.Play(station);
        Plays(Primary);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void SelectAfterAPlayChangesNothing()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        _stateChanges.Clear();

        _player.Select(Station(Other));

        Assert.Same(station, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Empty(_stateChanges);
    }

    [Fact]
    public void StoppingWhileReconnecting()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _http.Refuse(Primary);
        _http.LastBody(Primary).End();
        Assert.Equal(PlayerState.Reconnecting, _player.State);

        _player.Stop(StopKind.User);
        Advance(600);

        Assert.Single(_http.Requests);
    }

    // A deleted station

    [Fact]
    public void DeleteWhileItPlays()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        _stateChanges.Clear();

        _player.Deselect(station);

        Assert.Null(_player.Station);
        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.Equal([PlayerState.Stopped], _stateChanges);
        Assert.True(_engine.Streams[0].IsStopped);
        Advance(60);
        Assert.Single(_http.Requests);
    }

    [Fact]
    public void DeleteWhileItsStopped()
    {
        var station = Station(Primary);
        _player.Select(station);
        _stateChanges.Clear();

        _player.Deselect(station);

        Assert.Null(_player.Station);
        Assert.Single(_stateChanges);
    }

    [Fact]
    public void DeleteDuringAnInterruption()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        _player.Stop(StopKind.Interruption);

        _player.Deselect(station);
        _player.EndInterruption();

        Assert.Null(_player.Station);
        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    [Fact]
    public void DeleteAStationThePlayerDoesntHave()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));
        _stateChanges.Clear();

        _player.Deselect(Station(Other));

        Assert.Same(station, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.NotNull(_player.SleepTimeLeft);
        Assert.Empty(_stateChanges);
    }

    [Fact]
    public void DeleteWhileTheSleepTimerRuns()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _player.Deselect(station);
        _player.Play(Station(Other));
        Plays(Other);
        Listen(Other, 31 * 60);

        Assert.Null(_player.SleepTimeLeft);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void DeleteAsAnotherStationConnects()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        var old = Station(Primary);
        _player.Play(old);
        Plays(Primary);
        var selected = Station(Other);
        _player.Play(selected);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _player.Deselect(old);

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.Same(selected, _player.Station);
        Assert.Equal(PlayerState.Connecting, _player.State);
        Advance(10);
        Assert.Same(selected, _player.Station);
        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Empty(_cancelledSwitches);
        Advance(1);
        Assert.Equal([0, 11], RequestTimes(Other));
        Assert.Single(RequestTimes(Primary));
        Assert.NotNull(_player.SleepTimeLeft);
    }

    [Fact]
    public void DeleteASilentOldStation()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        var old = Station(Primary);
        _player.Play(old);
        Plays(Primary);
        _engine.Streams[0].Stall();
        var selected = Station(Other);
        _player.Play(selected);

        _player.Deselect(old);
        Advance(10);

        Assert.Same(selected, _player.Station);
        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Empty(_cancelledSwitches);
    }

    [Fact]
    public void DeleteTheStationThatConnectsWhileAnotherIsHeld()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var selected = Station(Other);
        _player.Play(selected);

        _player.Deselect(selected);
        Advance(60);

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.Null(_player.Station);
        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.Empty(_cancelledSwitches);
        Assert.Equal(2, _http.Requests.Count);
    }

    [Fact]
    public void DeleteTheOldStationDuringACrossfade()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        var old = Station(Primary);
        _player.Play(old);
        Plays(Primary);
        var selected = Station(Other);
        _player.Play(selected);
        Plays(Other);
        Assert.True(_engine.Streams[0].IsLeaving);

        _player.Deselect(old);

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.False(_engine.Streams[1].IsStopped);
        Assert.Same(selected, _player.Station);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    // A press on Play that comes in as the station is deleted.
    [Fact]
    public async Task PlayOfADeletedStation()
    {
        await _library.GetStationsAsync();
        var (station, _) = _library.AddStation(Primary, "Station");
        _library.DeleteStation(station);
        _player.Deselect(station);

        _player.Play(station);

        Assert.Null(_player.Station);
        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.Empty(_stateChanges);
        Assert.Empty(_http.Requests);
    }

    // Lost connections

    [Fact]
    public void ServerClosesTheConnection()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        Listen(Primary, 60);

        _http.LastBody(Primary).End();

        Assert.Equal([0, 60], RequestTimes());
    }

    [Fact]
    public void StalledStream()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        Listen(Primary, 60);

        Advance(9.9);
        Assert.Single(_http.Requests);
        Advance(0.1);

        Assert.Equal([0, 70], RequestTimes());
    }

    [Fact]
    public void ShortPauseInTheData()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        Advance(9);
        _http.LastBody(Primary).Send([2]);
        Advance(9);

        Assert.Single(_http.Requests);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void AttemptWithoutAudioDataFor10Seconds()
    {
        _http.Stream(Primary);
        _http.Stream(Alternate);
        _player.Play(Station(Primary, Alternate));

        Advance(9.9);
        Assert.Single(_http.Requests);
        Advance(0.1);

        Assert.Equal([Primary, Alternate], _http.Requested);
        Assert.Equal([0, 10], RequestTimes());
        Assert.True(_engine.Streams[0].IsStopped);
    }

    // Connection rounds

    [Fact]
    public void DeadPrimaryWhenStarting()
    {
        _http.Stream(Alternate);

        _player.Play(Station(Primary, Alternate));
        Plays(Alternate);

        Assert.Equal([Primary, Alternate], _http.Requested);
        Assert.Equal([0, 0], RequestTimes());
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void LostConnectionOnAnAlternate()
    {
        _http.Stream(Alternate);
        _player.Play(Station(Primary, Alternate));
        Plays(Alternate);
        Listen(Alternate, 60);
        _http.Refuse(Alternate);

        _http.LastBody(Alternate).End();

        Assert.Equal([Primary, Alternate, Alternate, Primary], _http.Requested);
    }

    [Fact]
    public void ReconnectingIsShown()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);

        _http.LastBody(Primary).End();

        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Same(station, _player.Station);
    }

    // Network changes

    [Fact]
    public void PlayingConnectionIsDropped()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        Advance(5);
        var old = _http.LastBody(Primary);

        _player.NetworkChanged();
        old.Send([9]);

        Assert.Equal([0, 5], RequestTimes());
        Assert.DoesNotContain((byte)9, _engine.Streams[0].Written);
        Assert.False(_engine.Streams[0].IsStopped);
        Assert.False(_engine.Streams[0].IsLeaving);
        Assert.Equal(PlayerState.Reconnecting, _player.State);
    }

    [Fact]
    public void RoundUnderWayIsAbandoned()
    {
        _http.Hang(Primary);
        _player.Play(Station(Primary, Alternate));
        Advance(5);

        _player.NetworkChanged();
        Advance(5);
        Assert.Equal([Primary, Primary], _http.Requested);
        Advance(5);

        Assert.Equal([Primary, Primary, Alternate], _http.Requested);
        Assert.Equal([0, 5, 15], RequestTimes());
    }

    [Fact]
    public void WaitInProgressIsSkipped()
    {
        _player.Play(Station(Primary));
        Advance(1);
        Advance(0.5);

        _player.NetworkChanged();

        Assert.Equal([0, 1, 1.5], RequestTimes());
    }

    [Fact]
    public void FirstRoundOnTheNewNetworkFails()
    {
        _player.Play(Station(Primary));
        foreach (var wait in new[] { 1, 2, 4, 8, 16, 30 })
            Advance(wait);
        Advance(10);

        _player.NetworkChanged();
        Advance(0.9);
        Assert.Equal(8, _http.Requests.Count);
        Advance(0.1);

        double[] rounds = [0, 1, 3, 7, 15, 31, 61, 71, 72];
        Assert.Equal(rounds, RequestTimes());
    }

    [Fact]
    public void NetworkChangeWhileAnAlternatePlays()
    {
        _http.Stream(Alternate);
        _player.Play(Station(Primary, Alternate));
        Plays(Alternate);

        _player.NetworkChanged();

        Assert.Equal([Primary, Alternate, Alternate], _http.Requested);
    }

    [Fact]
    public void NetworkChangeAfterAStop()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Stop(StopKind.User);

        _player.NetworkChanged();

        Assert.Single(_http.Requests);
        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    // Buffered audio while reconnecting

    [Fact]
    public void BufferedAudioPlaysUntilTheNewConnectionPlays()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        Listen(Primary, 60);

        _http.LastBody(Primary).End();
        Assert.False(_engine.Streams[0].IsStopped);
        Plays(Primary);

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.False(_engine.Streams[0].IsLeaving);
        Assert.False(_engine.Streams[1].IsStopped);
    }

    [Fact]
    public void FailedAttemptLeavesTheBufferedAudioPlaying()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        Listen(Primary, 60);

        _http.LastBody(Primary).End();
        _http.LastBody(Primary).End();

        Assert.False(_engine.Streams[0].IsStopped);
        Assert.True(_engine.Streams[1].IsStopped);
    }

    // Rebuffering

    [Fact]
    public void RepeatedStalls()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        var stream = _engine.Streams[0];

        foreach (var seconds in new[] { 4, 8, 16, 16 })
        {
            stream.Stall();
            var level = TimeSpan.FromSeconds(seconds);
            Assert.Equal(level, stream.WaitingFor);
            Assert.Equal(level, _player.WaitingFor);
            Assert.Equal(PlayerState.Buffering, _player.State);
            stream.Resume();
            Assert.Equal(PlayerState.Playing, _player.State);
        }
    }

    [Fact]
    public void ManyStalls()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        var stream = _engine.Streams[0];

        for (var stall = 0; stall < 50; stall++)
        {
            stream.Stall();
            stream.Resume();
        }
        stream.Stall();

        Assert.Equal(TimeSpan.FromSeconds(16), _player.WaitingFor);
        Assert.Equal(TimeSpan.FromSeconds(16), stream.RebufferLevel);
    }

    [Fact]
    public void StateChangesThroughARebuffer()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _engine.Streams[0].Stall();
        _engine.Streams[0].Resume();

        PlayerState[] states = [PlayerState.Connecting, PlayerState.Playing, PlayerState.Buffering, PlayerState.Playing];
        Assert.Equal(states, _stateChanges);
    }

    [Fact]
    public void ResumedArrivesBeforeStalled()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        var stream = _engine.Streams[0];

        stream.Stall(raise: false);
        stream.Resume(raise: false);
        stream.RaiseResumed();
        stream.RaiseStalled();

        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Null(_player.WaitingFor);
        Assert.Equal(TimeSpan.FromSeconds(8), stream.RebufferLevel);
        Assert.Equal([PlayerState.Connecting, PlayerState.Playing], _stateChanges);
    }

    [Fact]
    public void WaitingForOnlyWhileBuffering()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        var stream = _engine.Streams[0];
        stream.Stall();

        stream.Resume(raise: false);
        Assert.Equal(TimeSpan.FromSeconds(4), _player.WaitingFor);
        stream.RaiseResumed();
        Assert.Null(_player.WaitingFor);

        stream.Stall();
        _http.LastBody(Primary).End();
        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Null(_player.WaitingFor);
    }

    [Fact]
    public void LevelKeptAcrossAReconnect()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        StallTimes(2);

        _http.LastBody(Primary).End();
        Advance(1);
        Plays(Primary);
        _engine.Streams[1].Stall();

        Assert.Equal(TimeSpan.FromSeconds(16), _engine.Streams[1].WaitingFor);
    }

    [Fact]
    public void LevelKeptAfterALongStretchWithoutStalls()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        StallTimes(2);

        Listen(Primary, 3600);
        _engine.Streams[0].Stall();

        Assert.Equal(TimeSpan.FromSeconds(16), _player.WaitingFor);
    }

    [Fact]
    public void NetworkChangeStartsTheLevelOver()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        StallTimes(3);

        _player.NetworkChanged();
        Plays(Primary);
        _engine.Streams[1].Stall();

        Assert.Equal(TimeSpan.FromSeconds(4), _player.WaitingFor);
    }

    [Fact]
    public void StallAsTheNetworkChanges()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        StallTimes(3);
        var old = _engine.Streams[0];

        old.Stall(raise: false);
        _player.NetworkChanged();
        old.RaiseStalled();
        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Plays(Primary);
        _engine.Streams[1].Stall();

        Assert.Equal(TimeSpan.FromSeconds(4), _player.WaitingFor);
    }

    // An HLS station's next connection waits for its playlist, while the dropped one's read may not
    // have ended yet.
    [Fact]
    public void DroppedHlsConnectionStallsWhileThePlaylistDownloads()
    {
        var held = new Uri("https://lists.example/101.ts");
        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n#EXTINF:10,\n101.ts\n");
        _http.Bytes(new Uri("https://lists.example/100.ts"), MpegTsWriter.Segment([100]));
        _http.Stream(held, "video/mp2t");
        _player.Play(Station(Hls));
        var old = _engine.Streams[0];
        old.Play();
        _http.LastBody(held).IgnoresCancellation = true;
        _http.Hang(Hls);

        _player.NetworkChanged();
        old.Stall();
        old.Resume();
        old.Stall();
        old.Play();

        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Null(_player.WaitingFor);
        Assert.Equal(TimeSpan.FromSeconds(4), old.RebufferLevel);
    }

    [Fact]
    public void PlayingTheStationAgainStartsTheLevelOver()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        StallTimes(3);

        _player.Stop(StopKind.User);
        _player.Play(station);
        Plays(Primary);
        _engine.Streams[1].Stall();

        Assert.Equal(TimeSpan.FromSeconds(4), _player.WaitingFor);
    }

    [Fact]
    public void InterruptionStartsTheLevelOver()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        StallTimes(3);

        _player.Stop(StopKind.Interruption);
        _player.EndInterruption();
        Plays(Primary);
        _engine.Streams[1].Stall();

        Assert.Equal(TimeSpan.FromSeconds(4), _player.WaitingFor);
    }

    [Fact]
    public void ConnectionLostWhileRebuffering()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _engine.Streams[0].Stall();

        _http.LastBody(Primary).End();
        Assert.Equal(1, _engine.Streams[0].PlayOuts);
        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Advance(1);
        Plays(Primary);

        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void NetworkChangeWhileRebuffering()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _engine.Streams[0].Stall();
        _stateChanges.Clear();

        _player.NetworkChanged();

        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Equal([PlayerState.Reconnecting], _stateChanges);
        Assert.Equal(1, _engine.Streams[0].PlayOuts);
    }

    [Fact]
    public void OnlyTheAudibleConnectionPlaysOut()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        _http.LastBody(Primary).Send([1]);
        _http.LastBody(Primary).End();
        Advance(1);
        Plays(Primary);

        _player.Play(Station(Other));
        Plays(Other);

        Assert.Equal(0, _engine.Streams[0].PlayOuts);
        Assert.True(_engine.Streams[0].IsStopped);
        Assert.True(_engine.Streams[1].IsLeaving);
    }

    [Fact]
    public void StallFromALostConnectionIsIgnored()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _http.LastBody(Primary).End();
        _stateChanges.Clear();

        _engine.Streams[0].Stall();

        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Empty(_stateChanges);
        Assert.Equal(TimeSpan.FromSeconds(4), _engine.Streams[0].RebufferLevel);
    }

    [Fact]
    public void StallFromTheStreamLeftAtASwitchIsIgnored()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Play(Station(Other));
        _stateChanges.Clear();

        _engine.Streams[0].Stall();
        Plays(Other);
        _engine.Streams[1].Stall();

        Assert.Equal([PlayerState.Playing, PlayerState.Buffering], _stateChanges);
        Assert.Equal(TimeSpan.FromSeconds(4), _player.WaitingFor);
    }

    [Fact]
    public void BufferedAudio()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Assert.Null(_player.Buffered);
        Plays(Primary);
        _engine.Streams[0].Buffered = TimeSpan.FromSeconds(23);
        Assert.Equal(TimeSpan.FromSeconds(23), _player.Buffered);

        _engine.Streams[0].Stall();
        Assert.Equal(TimeSpan.FromSeconds(23), _player.Buffered);
        _http.LastBody(Primary).End();
        Assert.Equal(TimeSpan.FromSeconds(23), _player.Buffered);
        _player.Stop(StopKind.User);

        Assert.Null(_player.Buffered);
    }

    [Fact]
    public void NoBufferedAudioBeforeAnyPlayed()
    {
        _player.Play(Station(Primary));
        Advance(1);

        Assert.Equal(PlayerState.Reconnecting, _player.State);
        Assert.Null(_player.Buffered);
    }

    [Fact]
    public void RebufferingCountsTowardThe60Seconds()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        Listen(Primary, 10);
        _engine.Streams[0].Stall();
        Listen(Primary, 50);

        _http.LastBody(Primary).End();

        Assert.Equal([0, 60], RequestTimes());
    }

    [Fact]
    public void StopWhileRebuffering()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _engine.Streams[0].Stall();

        _player.Stop(StopKind.User);

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    // The new station starts at full volume once the old one is disposed.
    [Fact]
    public void SwitchWhileRebuffering()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];
        first.Stall();

        _player.Play(Station(Other));
        Assert.Equal(PlayerState.Connecting, _player.State);
        _http.LastBody(Primary).Send([2]);
        Assert.Equal([1, 2], first.Written);
        Assert.Equal(0, first.PlayOuts);
        Ready(Other);

        Assert.True(first.IsStopped);
        Assert.False(first.IsLeaving);
    }

    [Fact]
    public void OldStationsBufferRunsOutFirst()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];
        _player.Play(Station(Other));
        _stateChanges.Clear();

        first.Stall();
        Assert.Equal(TimeSpan.FromSeconds(8), first.RebufferLevel);
        first.Resume();
        first.Stall();
        Assert.Equal(TimeSpan.FromSeconds(16), first.RebufferLevel);
        first.Resume();
        Plays(Other);

        Assert.Equal([PlayerState.Playing], _stateChanges);
        Assert.True(first.IsLeaving);
        Assert.Equal(TimeSpan.FromSeconds(4), _engine.Streams[1].RebufferLevel);
    }

    [Fact]
    public void OldStationRunsOutDuringACrossfade()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var first = _engine.Streams[0];
        _player.Play(Station(Other));
        Plays(Other);
        _stateChanges.Clear();

        first.Stall();

        Assert.Empty(_stateChanges);
        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Equal(TimeSpan.FromSeconds(4), _engine.Streams[1].RebufferLevel);
    }

    // Waits between rounds

    [Fact]
    public void EveryStreamKeepsFailing()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary, Alternate));
        Plays(Primary);
        Listen(Primary, 60);
        _http.Refuse(Primary);

        _http.LastBody(Primary).End();
        foreach (var wait in new[] { 1, 2, 4, 8, 16, 30, 30 })
            Advance(wait);

        double[] rounds = [60, 61, 63, 67, 75, 91, 121, 151];
        Assert.Equal([0, .. rounds], RequestTimes(Primary));
        Assert.Equal(rounds, RequestTimes(Alternate));
    }

    [Fact]
    public void LongOutage()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        Listen(Primary, 60);
        _http.Refuse(Primary);
        _http.LastBody(Primary).End();

        for (var second = 0; second < 3600; second++)
            Advance(1);

        var times = RequestTimes();
        Assert.Equal(30, times[^1] - times[^2]);
        Assert.True(60 + 3600 - times[^1] < 30);
    }

    [Fact]
    public void StreamDropsSoonAfterReconnecting()
    {
        _player.Play(Station(Primary));
        _http.Stream(Primary);
        Advance(1);
        Plays(Primary);
        Listen(Primary, 20);

        _http.LastBody(Primary).End();
        Advance(1.9);
        Assert.Equal([0, 1], RequestTimes());
        Advance(0.1);

        Assert.Equal([0, 1, 23], RequestTimes());
    }

    [Fact]
    public void StreamDropsAfterPlayingAWhile()
    {
        _player.Play(Station(Primary));
        _http.Stream(Primary);
        Advance(1);
        Plays(Primary);
        Listen(Primary, 60);

        _http.LastBody(Primary).End();

        Assert.Equal([0, 1, 61], RequestTimes());
    }

    [Fact]
    public void ClockSetForwardWhilePlaying()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _clock.Shift = TimeSpan.FromHours(1);
        Listen(Primary, 10);

        _http.LastBody(Primary).End();
        Assert.Single(_http.Requests);
        Advance(1);

        Assert.Equal([0, 11], RequestTimes());
    }

    // Playlist URLs

    // "Streams from a playlist" holds this rule.
    [Fact]
    public void PlsPlaylist()
    {
        _http.Text(Pls, "[playlist]\nNumberOfEntries=2\nFile2=https://b.example/live\nFile1=https://a.example/live\n", "audio/x-scpls");
        _http.Stream(Alternate);

        _player.Play(Station(Pls));
        Plays(Alternate);

        Assert.Equal([Pls, Primary, Alternate], _http.Requested);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void M3uPlaylist()
    {
        _http.Text(M3u, "#EXTM3U\n#EXTINF:-1,Station\nlive\n");
        var listed = new Uri("https://lists.example/live");
        _http.Stream(listed);

        _player.Play(Station(M3u));
        Plays(listed);

        Assert.Equal([M3u, listed], _http.Requested);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void PlaylistWithAByteOrderMark()
    {
        _http.Text(M3u, "﻿#EXTM3U\nhttps://a.example/live\n");
        _http.Stream(Primary);

        _player.Play(Station(M3u));
        Plays(Primary);

        Assert.Equal([M3u, Primary], _http.Requested);
    }

    [Fact]
    public void HlsPlaylistIsNotAListOfStreams()
    {
        var segment = new Uri("https://lists.example/100.ts");
        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n", "application/vnd.apple.mpegurl");
        _http.Bytes(segment, MpegTsWriter.Segment([1, 2, 3]));

        _player.Play(Station(Hls));
        _engine.Streams[0].Play();

        Assert.Equal([Hls, segment], _http.Requested);
        Assert.Equal("audio/aac", _engine.Streams[0].ContentType);
        Assert.Equal([1, 2, 3], _engine.Streams[0].Written);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void HlsPlaylistListedInAPlaylist()
    {
        var listed = new Uri("https://lists.example/hls/live.m3u8");
        var segment = new Uri("https://lists.example/hls/100.ts");
        _http.Text(M3u, "#EXTM3U\nhttps://lists.example/hls/live.m3u8\n");
        _http.Text(listed, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n");
        _http.Bytes(segment, MpegTsWriter.Segment([1, 2, 3]));

        _player.Play(Station(M3u));
        _engine.Streams[0].Play();

        Assert.Equal([M3u, listed, segment], _http.Requested);
        Assert.Equal("audio/aac", _engine.Streams[0].ContentType);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void HlsReconnectGoesOnAfterTheLastSegment()
    {
        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n");
        _http.Bytes(new Uri("https://lists.example/100.ts"), MpegTsWriter.Segment([100]));
        _player.Play(Station(Hls));
        _engine.Streams[0].Play();

        _player.NetworkChanged();

        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n#EXTINF:10,\n101.ts\n");
        _http.Bytes(new Uri("https://lists.example/101.ts"), MpegTsWriter.Segment([101]));
        Advance(5);

        Assert.Equal([101], _engine.Streams[1].Written);
        Assert.Single(_http.Requested, url => url.AbsolutePath == "/100.ts");
    }

    [Fact]
    public void HlsConnectionDroppedBeforeItPlays()
    {
        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n");
        _http.Bytes(new Uri("https://lists.example/100.ts"), MpegTsWriter.Segment([100]));
        _player.Play(Station(Hls));

        _player.NetworkChanged();

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.Equal(2, _engine.Streams.Count);
        Assert.Equal([100], _engine.Streams[1].Written);
    }

    // "Streams from a playlist" holds the rules of these four tests.
    [Fact]
    public void PlaylistCannotBeDownloaded()
    {
        _player.Play(Station(Pls));
        Advance(1);

        Assert.Equal([0, 1], RequestTimes(Pls));
        Assert.Equal(PlayerState.Reconnecting, _player.State);
    }

    [Fact]
    public void PlaylistServerDoesNotAnswer()
    {
        _http.Hang(Pls);
        _http.Stream(Alternate);
        _player.Play(Station(Pls, Alternate));

        Advance(9.9);
        Assert.Equal([Pls], _http.Requested);
        Advance(0.1);
        Plays(Alternate);

        Assert.Equal([0, 10], RequestTimes());
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void PlaylistWithoutUsableStreams()
    {
        _http.Text(Pls, "[playlist]\nFile1=ftp://a.example/live\nTitle1=Station\n", "audio/x-scpls");

        _player.Play(Station(Pls));
        Advance(1);

        Assert.Equal([0, 1], RequestTimes(Pls));
        Assert.Equal(PlayerState.Reconnecting, _player.State);
    }

    [Fact]
    public void LostConnectionOnAStreamFromAPlaylist()
    {
        _http.Text(Pls, "[playlist]\nFile1=https://a.example/live\nFile2=https://b.example/live\n", "audio/x-scpls");
        _http.Stream(Alternate);
        _player.Play(Station(Pls));
        Plays(Alternate);
        Listen(Alternate, 60);

        _http.LastBody(Alternate).End();
        Assert.Equal([Pls, Primary, Alternate, Alternate], _http.Requested);
        _http.LastBody(Alternate).End();

        Assert.Equal([Pls, Primary, Alternate, Alternate, Pls, Primary], _http.Requested);
    }

    [Fact]
    public void PlaylistOfUnsupportedStreams()
    {
        _http.Text(Pls, "[playlist]\nFile1=https://a.example/live\n", "audio/x-scpls");
        _http.Stream(Primary, "audio/flac");
        _player.Play(Station(Pls));

        _engine.Streams[0].RejectFormat();
        Advance(600);

        Assert.Equal(PlayerState.Unsupported, _player.State);
        Assert.Equal([Pls, Primary], _http.Requested);
    }

    // The download's answer is dropped unread, and the URL is asked again as a stream, for its titles.
    [Theory]
    [InlineData("station.pls", "audio/mpeg")]
    [InlineData("station.m3u", "audio/mpeg")]
    [InlineData("station.pls", "audio/aacp")]
    public void PlaylistUrlThatSendsAudio(string name, string contentType)
    {
        var playlist = new Uri(Pls, name);
        _http.Stream(playlist, contentType, metaInt: 4);

        _player.Play(Station(playlist));
        SendIcy("Artist A - Song 1", playlist);
        _engine.Streams[^1].Play();
        Decode();

        Assert.Equal([playlist, playlist], _http.Requested);
        var asksForTitles = _http.Requests
            .Select(request => request.Message.Headers.Contains("Icy-MetaData"))
            .ToArray();
        Assert.Equal([false, true], asksForTitles);
        var stream = Assert.Single(_engine.Streams);
        Assert.Equal(contentType, stream.ContentType);
        Assert.Equal("Artist A - Song 1", _player.Title);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Theory]
    [InlineData("station.pls", "audio/x-scpls", "[playlist]\nFile1=https://a.example/live\n")]
    [InlineData("station.pls", "audio/scpls", "[playlist]\nFile1=https://a.example/live\n")]
    [InlineData("station.m3u", "audio/x-mpegurl", "#EXTM3U\nhttps://a.example/live\n")]
    [InlineData("station.m3u", "audio/mpegurl", "#EXTM3U\nhttps://a.example/live\n")]
    [InlineData("station.m3u", "audio/x-mpegURL", "#EXTM3U\nhttps://a.example/live\n")]
    public void PlaylistTypeThatStartsWithAudio(string name, string contentType, string text)
    {
        var playlist = new Uri(Pls, name);
        _http.Text(playlist, text, contentType);
        _http.Stream(Primary);

        _player.Play(Station(playlist));
        Plays(Primary);

        Assert.Equal([playlist, Primary], _http.Requested);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void HlsServedAsAudioMpegurl()
    {
        var segment = new Uri("https://lists.example/100.ts");
        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n", "audio/mpegurl");
        _http.Bytes(segment, MpegTsWriter.Segment([1, 2, 3]));

        _player.Play(Station(Hls));
        _engine.Streams[0].Play();

        Assert.Equal([Hls, segment], _http.Requested);
        Assert.Equal("audio/aac", _engine.Streams[0].ContentType);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void HlsUrlThatSendsAudio()
    {
        _http.Stream(Hls);

        _player.Play(Station(Hls));
        Plays(Hls);

        Assert.Equal([Hls, Hls], _http.Requested);
        Assert.Equal("audio/mpeg", _engine.Streams[0].ContentType);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("text/plain")]
    public void PlaylistWithoutAContentType(string? contentType)
    {
        _http.Text(M3u, "#EXTM3U\nhttps://a.example/live\n", contentType);
        _http.Stream(Primary);

        _player.Play(Station(M3u));
        Plays(Primary);

        Assert.Equal([M3u, Primary], _http.Requested);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    // Only the first download of a round tells audio: HLS reads its refreshes as text whatever their type.
    [Fact]
    public void HlsRefreshThatAnswersWithAnAudioTypeIsStillAPlaylist()
    {
        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n");
        _http.Bytes(new Uri("https://lists.example/100.ts"), MpegTsWriter.Segment([100]));
        _player.Play(Station(Hls));
        _engine.Streams[0].Play();

        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n#EXTINF:10,\n101.ts\n", "audio/mpeg");
        _http.Bytes(new Uri("https://lists.example/101.ts"), MpegTsWriter.Segment([101]));
        Advance(10);

        var stream = Assert.Single(_engine.Streams);
        Assert.Equal([100, 101], stream.Written);
    }

    [Fact]
    public void StreamUrlAnsweringWithAPlaylistTypeStillPlays()
    {
        _http.Stream(Primary, "audio/x-mpegurl");

        _player.Play(Station(Primary));
        Plays(Primary);

        Assert.Equal([Primary], _http.Requested);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void LostConnectionOnAPlaylistUrlThatSendsAudio()
    {
        _http.Stream(Pls);
        _http.Stream(Alternate);
        _player.Play(Station(Pls, Alternate));
        Plays(Pls);
        Listen(Pls, 60);

        _http.LastBody(Pls).End();
        Plays(Pls);

        Assert.Equal([Pls, Pls, Pls, Pls], _http.Requested);
        Assert.Equal(2, _engine.Streams.Count);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    // Unsupported formats

    [Fact]
    public void PrimaryInAnUnsupportedFormat()
    {
        _http.Stream(Primary, "audio/flac");
        _http.Stream(Alternate);
        _player.Play(Station(Primary, Alternate));

        _engine.Streams[0].RejectFormat();
        Plays(Alternate);

        Assert.True(_engine.Streams[0].IsStopped);
        Assert.Equal([Primary, Alternate], _http.Requested);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void UnsupportedStreamIsSkippedUntilPlaybackStops()
    {
        _http.Stream(Primary, "audio/flac");
        _http.Stream(Alternate);
        var station = Station(Primary, Alternate);
        _player.Play(station);
        _engine.Streams[0].RejectFormat();
        Plays(Alternate);
        Listen(Alternate, 60);
        _http.Refuse(Alternate);

        _http.LastBody(Alternate).End();
        Advance(1);
        Assert.Equal([Primary, Alternate, Alternate, Alternate], _http.Requested);

        _player.Stop(StopKind.User);
        _player.Play(station);
        Assert.Equal(Primary, _http.Requested.Last());
    }

    [Fact]
    public void FormatRejectedAfterTheConnectionIsLost()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _http.LastBody(Primary).End();

        var error = Record.Exception(_engine.Streams[0].RejectFormat);
        Advance(1);

        Assert.Null(error);
        Assert.Equal([0, 1], RequestTimes());
    }

    [Fact]
    public void NoPlayableStream()
    {
        _http.Stream(Primary, "audio/flac");
        _http.Stream(Alternate, "audio/flac");
        _player.Play(Station(Primary, Alternate));

        _engine.Streams[0].RejectFormat();
        _engine.Streams[1].RejectFormat();
        Advance(600);

        Assert.Equal(PlayerState.Unsupported, _player.State);
        Assert.Equal([Primary, Alternate], _http.Requested);
    }

    [Fact]
    public void ServerAnswersWithAnError()
    {
        _http.Status(Primary, HttpStatusCode.NotFound);
        _player.Play(Station(Primary));
        Advance(1);
        Advance(2);

        _http.Stream(Primary);
        Advance(4);
        Plays(Primary);

        Assert.Equal([0, 1, 3, 7], RequestTimes());
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void WiFiLoginPage()
    {
        _http.Text(Primary, "<html><body>Log in to the Wi-Fi</body></html>", "text/html");
        _player.Play(Station(Primary));
        Advance(1);
        Advance(2);

        _http.Stream(Primary);
        Advance(4);
        Plays(Primary);

        Assert.Equal([0, 1, 3, 7], RequestTimes());
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    // Phone calls and other interruptions

    [Fact]
    public void IncomingCall()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.Stop(StopKind.Interruption);
        Assert.Equal(PlayerState.Interrupted, _player.State);
        Assert.True(_engine.Streams[0].IsStopped);
        Advance(120);
        Assert.Single(_http.Requests);
        _player.EndInterruption();
        Plays(Primary);

        Assert.Equal([0, 120], RequestTimes());
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void AfterAnInterruptionThePrimaryComesFirst()
    {
        _http.Stream(Alternate);
        _player.Play(Station(Primary, Alternate));
        Plays(Alternate);
        _player.Stop(StopKind.Interruption);

        _player.EndInterruption();

        Assert.Equal([Primary, Alternate, Primary, Alternate], _http.Requested);
    }

    [Fact]
    public void AfterAnInterruptionTheWaitsStartOver()
    {
        _player.Play(Station(Primary));
        foreach (var wait in new[] { 1, 2, 4, 8, 16, 30 })
            Advance(wait);
        _player.Stop(StopKind.Interruption);

        _player.EndInterruption();
        Advance(1);

        Assert.Equal([0, 1, 3, 7, 15, 31, 61, 61, 62], RequestTimes());
    }

    [Fact]
    public void SameTitleAfterAnInterruption()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        _player.Stop(StopKind.Interruption);

        _player.EndInterruption();
        SendIcy("Artist A - Song 1");
        _engine.Streams[^1].Play();
        Decode();

        Assert.Equal("Artist A - Song 1", _player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void InterruptionWhileConnecting()
    {
        _http.Hang(Primary);
        _player.Play(Station(Primary));

        _player.Stop(StopKind.Interruption);
        _http.Stream(Primary);
        _player.EndInterruption();
        Plays(Primary);

        Assert.Equal(2, _http.Requests.Count);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void StoppedDuringACall()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Stop(StopKind.Interruption);

        _player.Stop(StopKind.User);
        _player.EndInterruption();

        Assert.Single(_http.Requests);
        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    [Fact]
    public void HeadphonesUnpluggedDuringACall()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Stop(StopKind.Interruption);

        _player.Stop(StopKind.System);
        _player.EndInterruption();

        Assert.Single(_http.Requests);
        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    [Fact]
    public void InterruptionAfterAStop()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Stop(StopKind.User);

        _player.Stop(StopKind.Interruption);
        _player.EndInterruption();

        Assert.Single(_http.Requests);
        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    [Fact]
    public void SecondInterruptionDuringTheFirst()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Stop(StopKind.Interruption);

        _player.Stop(StopKind.Interruption);
        _player.EndInterruption();

        Assert.Equal(2, _http.Requests.Count);
    }

    [Fact]
    public void NetworkChangeDuringAnInterruption()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Stop(StopKind.Interruption);

        _player.NetworkChanged();

        Assert.Single(_http.Requests);
        Assert.Equal(PlayerState.Interrupted, _player.State);
    }

    // Short prompts from other apps

    [Fact]
    public void NavigationPrompt()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.Duck(true);
        Assert.Equal(0.2f, _engine.Volume);
        _player.Duck(false);

        Assert.Equal(1, _engine.Volume);
        Assert.Single(_http.Requests);
        Assert.False(_engine.Streams[0].IsStopped);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void LoweredToTheLevelChosen()
    {
        _settings.SetPromptVolume(0.5f);
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.Duck(true);
        Assert.Equal(0.5f, _engine.Volume);
        _player.Duck(false);

        Assert.Equal(1, _engine.Volume);
    }

    [Fact]
    public void SilentUnderPrompts()
    {
        _settings.SetPromptVolume(0);
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.Duck(true);
        Assert.Equal(0, _engine.Volume);
        Assert.False(_engine.Streams[0].IsStopped);
        Assert.Equal(PlayerState.Playing, _player.State);
        _player.Duck(false);

        Assert.Equal(1, _engine.Volume);
        Assert.Single(_http.Requests);
    }

    [Fact]
    public void NotLowered()
    {
        _settings.SetPromptVolume(1);
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.Duck(true);

        Assert.Equal(1, _engine.Volume);
    }

    [Fact]
    public void ChoiceDuringAPromptAppliesFromTheNextOne()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Duck(true);

        _settings.SetPromptVolume(0);
        Assert.Equal(0.2f, _engine.Volume);
        _player.Duck(false);
        _player.Duck(true);

        Assert.Equal(0, _engine.Volume);
    }

    [Fact]
    public void PlayingAfterAStopDuringAPrompt()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.Duck(true);
        _player.Stop(StopKind.User);

        _player.Play(Station(Primary));

        Assert.Equal(1, _engine.Volume);
    }

    // Track titles

    [Fact]
    public void NewTitle()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();

        SendIcy("Artist B - Song 2");
        Decode();

        Assert.Equal("Artist B - Song 2", _player.Title);
        Assert.Equal(["Artist A - Song 1", "Artist B - Song 2"], _titleChanges);
    }

    [Fact]
    public void TitleInAnOggStream()
    {
        _http.Stream(Primary, "audio/ogg");
        _player.Play(Station(Primary));
        Plays(Primary);

        _engine.Streams[0].ChangeTitle("Artist A - Song 1");

        Assert.Equal("Artist A - Song 1", _player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void OggTitleBeforeItsAudioPlays()
    {
        _http.Stream(Primary, "audio/ogg");
        _player.Play(Station(Primary));
        _http.LastBody(Primary).Send([1]);

        _engine.Streams[0].ChangeTitle("Artist A - Song 1");
        Assert.Null(_player.Title);
        _engine.Streams[0].Play();

        Assert.Equal("Artist A - Song 1", _player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyTitle(string empty)
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();

        SendIcy(empty);
        Decode();

        Assert.Null(_player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void StationWithoutTitles()
    {
        PlayIcy();

        SendIcy();
        SendIcy();
        Decode();

        Assert.Null(_player.Title);
        Assert.Empty(_titleChanges);
    }

    [Fact]
    public void TitleIsTrimmed()
    {
        PlayIcy();

        SendIcy(" Artist A - Song 1 ");
        Decode();

        Assert.Equal("Artist A - Song 1", _player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    // Repeated titles aren't changes

    [Fact]
    public void StreamRepeatsItsTitle()
    {
        PlayIcy();

        SendIcy("Artist A - Song 1");
        SendIcy("Artist A - Song 1");
        SendIcy("Artist A - Song 1");
        Decode();

        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void SameTitleAfterAnEmptyOne()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        SendIcy("");
        Decode();

        SendIcy("Artist A - Song 1");
        Decode();

        Assert.Equal("Artist A - Song 1", _player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    // The screens show the title, so they hear of every change to it, title change or not.

    [Fact]
    public void NewTitleRaisesStateChanged()
    {
        PlayIcy();
        var before = _stateChanges.Count;

        SendIcy("Artist A - Song 1");
        Decode();

        Assert.Equal(before + 1, _stateChanges.Count);
    }

    [Fact]
    public void EmptyTitleRaisesStateChanged()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        var before = _stateChanges.Count;

        SendIcy("");
        Decode();

        Assert.Equal(before + 1, _stateChanges.Count);
    }

    [Fact]
    public void SameTitleAfterAnEmptyOneRaisesStateChanged()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        SendIcy("");
        Decode();
        var before = _stateChanges.Count;

        SendIcy("Artist A - Song 1");
        Decode();

        Assert.Equal(before + 1, _stateChanges.Count);
    }

    [Fact]
    public void OggTitleRaisesStateChanged()
    {
        _http.Stream(Primary, "audio/ogg");
        _player.Play(Station(Primary));
        Plays(Primary);
        var before = _stateChanges.Count;

        _engine.Streams[0].ChangeTitle("Artist A - Song 1");

        Assert.Equal(before + 1, _stateChanges.Count);
    }

    [Fact]
    public void RepeatedTitleDoesNotRaiseStateChanged()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        var before = _stateChanges.Count;

        SendIcy("Artist A - Song 1");
        Decode();

        Assert.Equal(before, _stateChanges.Count);
    }

    [Fact]
    public void SameTitleAfterAReconnect()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        _http.LastBody(Primary).End();

        Advance(1);
        SendIcy("Artist A - Song 1");
        _engine.Streams[^1].Play();
        Decode();

        Assert.Equal(2, _engine.Streams.Count);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void SameTitleAfterTheUserPlaysTheStationAgain()
    {
        var station = PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        _player.Stop(StopKind.User);

        _player.Play(station);
        SendIcy();
        _engine.Streams[^1].Play();
        SendIcy("Artist A - Song 1");
        Decode();

        Assert.Equal(["Artist A - Song 1", "Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void StopClearsTheTitle()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();

        _player.Stop(StopKind.User);

        Assert.Null(_player.Title);
    }

    // Titles show with their audio

    [Fact]
    public void TitleArrivesAheadOfItsAudio()
    {
        PlayIcy();
        var stream = _engine.Streams[0];
        SendIcy("Artist A - Song 1");
        stream.Decoded = 4;

        for (var second = 0; second < 30; second += 5)
        {
            Advance(5);
            SendIcy();
        }
        Assert.Null(_player.Title);
        Assert.Empty(_titleChanges);
        stream.Decoded = 8;
        Advance(0.25);

        Assert.Equal("Artist A - Song 1", _player.Title);
        Assert.Equal(["Artist A - Song 1"], _titleChanges);
    }

    [Fact]
    public void NewConnectionsTitleWaitsForItsAudio()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        Decode();
        _http.LastBody(Primary).End();
        Advance(1);

        SendIcy("Artist B - Song 2");
        Advance(0.25);
        Assert.Equal("Artist A - Song 1", _player.Title);
        _engine.Streams[^1].Play();
        Decode();

        Assert.Equal("Artist B - Song 2", _player.Title);
        Assert.Equal(["Artist A - Song 1", "Artist B - Song 2"], _titleChanges);
    }

    [Fact]
    public void LostConnectionsLastTitleShowsBeforeTheNewConnectionPlays()
    {
        PlayIcy();
        SendIcy("Artist A - Song 1");
        _http.LastBody(Primary).End();
        Advance(1);
        SendIcy("Artist B - Song 2");

        _engine.Streams[^1].Play();
        Decode();

        Assert.Equal(["Artist A - Song 1", "Artist B - Song 2"], _titleChanges);
    }

    // Setting the sleep timer

    [Fact]
    public void SleepTimerRunsOut()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.SetSleepTimer(TimeSpan.FromMinutes(30));
        Listen(Primary, 30 * 60 - 1);
        Assert.Equal(PlayerState.Playing, _player.State);
        Advance(1);

        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.True(_engine.Streams[0].IsStopped);
        Assert.Null(_player.SleepTimeLeft);
    }

    [Fact]
    public void TimeLeftIsShown()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.SetSleepTimer(TimeSpan.FromMinutes(30));
        Listen(Primary, 10 * 60);

        Assert.Equal(TimeSpan.FromMinutes(20), _player.SleepTimeLeft);
    }

    [Fact]
    public void ClockSetBackWhileTheSleepTimerRuns()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _clock.Shift = TimeSpan.FromHours(-1);
        Listen(Primary, 10 * 60);
        Assert.Equal(TimeSpan.FromMinutes(20), _player.SleepTimeLeft);
        Listen(Primary, 20 * 60);

        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.True(_engine.Streams[0].IsStopped);
    }

    [Fact]
    public void SleepTimerRunsOutWhileReconnecting()
    {
        _player.Play(Station(Primary));
        _player.SetSleepTimer(TimeSpan.FromMinutes(1));

        Advance(60);
        var attempts = _http.Requests.Count;
        Advance(600);

        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.Equal(attempts, _http.Requests.Count);
    }

    [Fact]
    public void SleepTimerRunsOutDuringAnInterruption()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(1));
        _player.Stop(StopKind.Interruption);

        Advance(60);
        _player.EndInterruption();

        Assert.Equal(PlayerState.Stopped, _player.State);
        Assert.Single(_http.Requests);
    }

    [Fact]
    public void SleepTimerSetAgain()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));
        Listen(Primary, 10 * 60);

        _player.SetSleepTimer(TimeSpan.FromMinutes(5));
        Listen(Primary, 5 * 60);

        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    // The screens show the time left, so they hear of every timer set or cancelled.

    [Fact]
    public void SettingTheSleepTimerRaisesStateChanged()
    {
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        Assert.Single(_stateChanges);
    }

    [Fact]
    public void CancellingTheSleepTimerRaisesStateChanged()
    {
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _player.CancelSleepTimer();

        Assert.Equal(2, _stateChanges.Count);
    }

    [Fact]
    public void CancellingWithNoTimerDoesNotRaiseStateChanged()
    {
        _player.CancelSleepTimer();

        Assert.Empty(_stateChanges);
    }

    [Fact]
    public void TimerRunningOutWhileStoppedRaisesStateChanged()
    {
        _player.SetSleepTimer(TimeSpan.FromMinutes(1));
        _stateChanges.Clear();

        Advance(60);

        Assert.Equal([PlayerState.Stopped], _stateChanges);
        Assert.Null(_player.SleepTimeLeft);
    }

    [Fact]
    public void StopThatCancelsTheTimerRaisesStateChanged()
    {
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _player.Stop(StopKind.User);

        Assert.Equal(2, _stateChanges.Count);
        Assert.Null(_player.SleepTimeLeft);
    }

    // Cancelling the sleep timer

    [Fact]
    public void UserCancelsTheSleepTimer()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _player.CancelSleepTimer();
        Listen(Primary, 31 * 60);

        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Null(_player.SleepTimeLeft);
    }

    [Fact]
    public void UserStopsPlaybackWhileTheSleepTimerRuns()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _player.Stop(StopKind.User);
        _player.Play(station);
        Plays(Primary);
        Listen(Primary, 31 * 60);

        Assert.Null(_player.SleepTimeLeft);
        Assert.Equal(PlayerState.Playing, _player.State);
    }

    [Fact]
    public void AnotherStationWhileTheSleepTimerRuns()
    {
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));
        Listen(Primary, 10 * 60);

        _player.Play(Station(Other));
        Plays(Other);
        Assert.Equal(TimeSpan.FromMinutes(20), _player.SleepTimeLeft);
        Listen(Other, 20 * 60);

        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    [Fact]
    public void PhoneCallWhileTheSleepTimerRuns()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _player.Stop(StopKind.Interruption);
        Advance(5 * 60);
        _player.EndInterruption();
        Plays(Primary);

        Assert.Equal(PlayerState.Playing, _player.State);
        Assert.Equal(TimeSpan.FromMinutes(25), _player.SleepTimeLeft);
    }

    [Fact]
    public void AnotherAppTakesOverWhileTheSleepTimerRuns()
    {
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _player.Stop(StopKind.System);
        Advance(5 * 60);
        _player.Play(station);
        Plays(Primary);
        Assert.Equal(TimeSpan.FromMinutes(25), _player.SleepTimeLeft);
        Listen(Primary, 25 * 60);

        Assert.Equal(PlayerState.Stopped, _player.State);
    }

    [Fact]
    public void UnsupportedStationKeepsTheSleepTimer()
    {
        _http.Stream(Primary, "audio/flac");
        _player.Play(Station(Primary));
        _player.SetSleepTimer(TimeSpan.FromMinutes(30));

        _engine.Streams[0].RejectFormat();

        Assert.Equal(PlayerState.Unsupported, _player.State);
        Assert.Equal(TimeSpan.FromMinutes(30), _player.SleepTimeLeft);
    }

    // State changes, for the platform's media controls

    [Fact]
    public void StateChangesAsAStationPlaysAndReconnects()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _http.LastBody(Primary).End();
        Advance(1);
        Plays(Primary);
        _player.Stop(StopKind.User);

        PlayerState[] states = [PlayerState.Connecting, PlayerState.Playing, PlayerState.Reconnecting, PlayerState.Playing, PlayerState.Stopped];
        Assert.Equal(states, _stateChanges);
    }

    [Fact]
    public void FailedRoundsChangeTheStateOnce()
    {
        _player.Play(Station(Primary));
        Advance(1);
        Advance(2);

        Assert.Equal([PlayerState.Connecting, PlayerState.Reconnecting], _stateChanges);
    }

    [Fact]
    public void AnotherStationIsAChange()
    {
        _http.Hang(Primary);
        _http.Hang(Other);
        _player.Play(Station(Primary));
        var other = Station(Other);

        _player.Play(other);

        Assert.Equal([PlayerState.Connecting, PlayerState.Connecting], _stateChanges);
    }

    [Fact]
    public void StateChangesThroughAnInterruption()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.Stop(StopKind.Interruption);
        _player.EndInterruption();

        PlayerState[] states = [PlayerState.Connecting, PlayerState.Playing, PlayerState.Interrupted, PlayerState.Connecting];
        Assert.Equal(states, _stateChanges);
    }

    [Fact]
    public void StopsThatChangeNothingAreNotChanges()
    {
        _player.Stop(StopKind.Interruption);
        _player.Stop(StopKind.User);
        _player.NetworkChanged();

        Assert.Empty(_stateChanges);
    }

    [Fact]
    public void NetworkChangeWhileConnectingIsNotAChange()
    {
        _http.Hang(Primary);
        _player.Play(Station(Primary));

        _player.NetworkChanged();

        Assert.Equal([PlayerState.Connecting], _stateChanges);
    }

    [Fact]
    public void UnsupportedStationIsAChange()
    {
        _http.Stream(Primary, "audio/flac");
        _player.Play(Station(Primary));

        _engine.Streams[0].RejectFormat();

        Assert.Equal([PlayerState.Connecting, PlayerState.Unsupported], _stateChanges);
    }

    [Fact]
    public void SleepTimerRunningOutIsAChange()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.SetSleepTimer(TimeSpan.FromMinutes(1));
        _stateChanges.Clear();

        Listen(Primary, 60);

        Assert.Equal([PlayerState.Stopped], _stateChanges);
    }

    // The setting follows the station

    [Fact]
    public async Task StationOpensWithItsOwnSettingOrTheGlobalOne()
    {
        await _library.GetStationsAsync();
        _settings.SetEqualizer(Rock);
        var own = Station(Primary);
        _player.SetBands(own, Jazz);
        _http.Stream(Primary);
        _http.Stream(Other);

        _player.Play(own);
        _player.Play(Station(Other));

        Assert.Equal(Jazz, _engine.Streams[0].Bands);
        Assert.Equal(Rock, _engine.Streams[1].Bands);
    }

    [Fact]
    public async Task ReconnectOpensWithTheSameBands()
    {
        await _library.GetStationsAsync();
        var station = Station(Primary);
        _player.SetBands(station, Jazz);
        _http.Stream(Primary);
        _player.Play(station);
        Plays(Primary);

        _http.LastBody(Primary).End();
        Advance(1);

        Assert.Equal(2, _engine.Streams.Count);
        Assert.Equal(Jazz, _engine.Streams[1].Bands);
    }

    // An HLS station opens its stream once its first segment has downloaded.
    [Fact]
    public void GlobalChangeWhileConnectingReachesTheStreamItOpens()
    {
        var segment = new Uri("https://lists.example/100.ts");
        _http.Text(Hls, "#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXT-X-MEDIA-SEQUENCE:100\n#EXTINF:10,\n100.ts\n");
        _http.Stream(segment, "video/mp2t");
        _player.Play(Station(Hls));
        Assert.Empty(_engine.Streams);

        _player.SetBands(null, Rock);
        _http.LastBody(segment).Send(MpegTsWriter.Segment([100]));
        _http.LastBody(segment).End();

        Assert.Equal(Rock, _engine.Streams.Single().Bands);
    }

    [Fact]
    public async Task GlobalChangeDuringASwitchReachesTheLeavingStationAlone()
    {
        await _library.GetStationsAsync();
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var next = Station(Other);
        _player.SetBands(next, Treble);
        _player.Play(next);
        Ready(Other);

        _player.SetBands(null, Bass);

        Assert.True(_engine.Streams[0].IsLeaving);
        Assert.Equal(Bass, _engine.Streams[0].Bands);
        Assert.Equal(Treble, _engine.Streams[1].Bands);
    }

    // As while a slider moves on the station's Equalizer screen, before it has a setting of its own.
    [Fact]
    public async Task BandsHeardOnAStationDuringASwitchSpareTheLeavingOne()
    {
        await _library.GetStationsAsync();
        _http.Stream(Primary);
        _http.Stream(Other);
        _player.Play(Station(Primary));
        Plays(Primary);
        var next = Station(Other);
        _player.Play(next);
        Ready(Other);

        _player.HearBands(next, Bass);

        Assert.True(_engine.Streams[0].IsLeaving);
        Assert.Equal(Preset.Flat.Bands, _engine.Streams[0].Bands);
        Assert.Equal(Bass, _engine.Streams[1].Bands);
        Assert.Equal(Preset.Flat.Bands, _settings.Equalizer);
    }

    [Fact]
    public void GlobalChangeDuringACancelledSwitchReachesTheOldStation()
    {
        _http.Stream(Primary);
        _http.Hang(Other);
        var first = Station(Primary);
        _player.Play(first);
        Plays(Primary);
        _player.Play(Station(Other));

        _player.SetBands(null, Bass);
        Advance(10);

        Assert.Same(first, _player.Station);
        Assert.Equal(Bass, _engine.Streams[0].Bands);
    }

    // A station's own setting

    [Fact]
    public async Task AStationsChangeLeavesTheGlobalSetting()
    {
        await _library.GetStationsAsync();
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.Play(station);
        Plays(Primary);

        _player.SetBands(station, Jazz);

        Assert.Equal(Preset.Flat.Bands, _settings.Equalizer);
        Assert.Equal(Jazz, station.Equalizer);
        Assert.Equal(Jazz, _engine.Streams[0].Bands);
    }

    // "Global choice" holds this rule.
    [Fact]
    public async Task UseTheGlobalSettingGivesThePlayingStreamTheGlobalBands()
    {
        await _library.GetStationsAsync();
        _settings.SetEqualizer(Rock);
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.SetBands(station, Jazz);
        _player.Play(station);
        Plays(Primary);

        _player.UseGlobal(station);

        Assert.Null(station.Equalizer);
        Assert.Equal(Rock, _engine.Streams[0].Bands);
    }

    // As while a slider moves.
    [Fact]
    public void BandsAreHeardBeforeTheyreSaved()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);

        _player.HearBands(null, Bass);

        Assert.Equal(Bass, _engine.Streams[0].Bands);
        Assert.Equal(Preset.Flat.Bands, _settings.Equalizer);
        Assert.Equal(0, _folder.Writes);
    }

    [Fact]
    public void GlobalChangeThatCantBeSavedPutsTheStreamsBandsBack()
    {
        _http.Stream(Primary);
        _player.Play(Station(Primary));
        Plays(Primary);
        _player.HearBands(null, Bass);
        _folder.FailWritesTo = "settings.json";

        Assert.Throws<SaveFailedException>(() => _player.SetBands(null, Bass));

        Assert.Equal(Preset.Flat.Bands, _engine.Streams[0].Bands);
        Assert.Equal(Preset.Flat.Bands, _settings.Equalizer);
    }

    [Fact]
    public async Task StationsChangeThatCantBeSavedPutsTheStreamsBandsBack()
    {
        await _library.GetStationsAsync();
        _http.Stream(Primary);
        var station = Station(Primary);
        _player.SetBands(station, Jazz);
        _player.Play(station);
        Plays(Primary);
        _player.HearBands(station, Bass);
        _folder.FailWritesTo = "library.json";

        Assert.Throws<SaveFailedException>(() => _player.SetBands(station, Bass));

        Assert.Equal(Jazz, station.Equalizer);
        Assert.Equal(Jazz, _engine.Streams[0].Bands);
    }

    private static float[] Bass => Preset.BuiltIn[1].Bands;

    private static float[] Treble => Preset.BuiltIn[2].Bands;

    private static float[] Rock => Preset.BuiltIn[4].Bands;

    private static float[] Jazz => Preset.BuiltIn[6].Bands;

    private static Station Station(params Uri[] streams) =>
        new() { Name = "Station", PrimaryStream = streams[0], AlternateStreams = streams[1..] };

    // The newest connection to the stream sends audio, and its audio plays.
    private void Plays(Uri url)
    {
        _http.LastBody(url).Send([1]);
        _engine.Streams[^1].Play();
    }

    // The newest connection to the stream sends audio, and its audio is ready to play.
    private void Ready(Uri url)
    {
        _http.LastBody(url).Send([1]);
        _engine.Streams[^1].BeReady();
    }

    // Data keeps arriving on the newest connection to the stream.
    private void Listen(Uri url, int seconds)
    {
        for (var second = 0; second < seconds; second++)
        {
            Advance(1);
            _http.LastBody(url).Send([1]);
        }
    }

    // The newest stream stalls and plays on, that many times.
    private void StallTimes(int count)
    {
        var stream = _engine.Streams[^1];
        for (var stall = 0; stall < count; stall++)
        {
            stream.Stall();
            stream.Resume();
        }
    }

    // A stream with ICY metadata after every 4 bytes of audio, which plays.
    private Station PlayIcy()
    {
        _http.Stream(Primary, metaInt: 4);
        var station = Station(Primary);
        _player.Play(station);
        SendIcy();
        _engine.Streams[^1].Play();
        return station;
    }

    // 4 bytes of audio on the newest connection to the stream, Primary by default, then a metadata
    // block: a title, or no update.
    private void SendIcy(string? title = null, Uri? url = null)
    {
        byte[] block = [0];
        if (title is not null)
        {
            var text = Encoding.UTF8.GetBytes($"StreamTitle='{title}';");
            var length = (text.Length + 15) / 16;
            block = new byte[1 + length * 16];
            block[0] = (byte)length;
            text.CopyTo(block, 1);
        }
        _http.LastBody(url ?? Primary).Send([1, 1, 1, 1, .. block]);
    }

    // Decoding reaches all the newest stream's audio, and the player checks on it.
    private void Decode()
    {
        var stream = _engine.Streams[^1];
        stream.Decoded = stream.Written.Length;
        Advance(0.25);
    }

    private void Advance(double seconds)
    {
        var step = TimeSpan.FromSeconds(seconds);
        _time.Advance(step);
    }

    private double[] RequestTimes(Uri? url = null) =>
        _http.Requests
            .Where(request => url is null || request.Url == url)
            .Select(request => (request.At - _start).TotalSeconds)
            .ToArray();
}
