using System.Text;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Playback;

namespace Neradio.Core.Tests.Stations;

public sealed class RecentStationsTests
{
    private const string List = """
        {"version": 1, "stations": [
            {"name": "Jazz Lounge", "streams": ["https://lounge.example/live"]},
            {"name": "Radio Bremen", "streams": ["https://bremen.example/live"]},
            {"name": "Dead Air", "streams": ["https://dead.example/live"]}
        ]}
        """;

    private static readonly Uri LoungeStream = new("https://lounge.example/live");
    private static readonly Uri BremenStream = new("https://bremen.example/live");

    private readonly FakeTimeProvider _time = new();
    private readonly FakeEngine _engine = new();
    private readonly MemoryFolder _folder = new();
    private readonly FakeHttp _http;
    // The newest start's.
    private UserLibrary _library = null!;
    private Player? _running;
    private Player Player => _running!;
    private RecentStations _recent = null!;
    private Station _lounge = null!;
    private Station _bremen = null!;
    private Station _dead = null!;

    public RecentStationsTests()
    {
        _http = new FakeHttp(_time);
        // ICY metadata after every 4 bytes of audio.
        _http.Stream(LoungeStream, metaInt: 4);
        _http.Stream(BremenStream);
    }

    // The last station at start

    [Fact]
    public async Task OnePressAfterARestart()
    {
        await StartAsync();
        Hear(_lounge);

        await StartAsync();

        Assert.Same(_lounge, Player.Station);
        Assert.Equal(PlayerState.Stopped, Player.State);
        Player.Play(Player.Station!);
        Plays(_lounge);
        Assert.Equal(PlayerState.Playing, Player.State);
    }

    [Fact]
    public async Task NoSoundAtStart()
    {
        await StartAsync();
        Hear(_lounge);
        var requests = _http.Requests.Count;

        await StartAsync();
        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(PlayerState.Stopped, Player.State);
        Assert.Equal(requests, _http.Requests.Count);
    }

    [Fact]
    public async Task FirstRun()
    {
        await StartAsync();

        Assert.Null(Player.Station);
        Assert.Equal(0, _folder.Writes);
    }

    // The screens load at the same moment, so the user can be faster than the start-up work.
    [Fact]
    public async Task StationPlayedBeforeTheStart()
    {
        await StartAsync();
        Hear(_lounge);
        await CreateAsync();
        Hear(_bremen);

        _recent.Start();

        Assert.Same(_bremen, Player.Station);
        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Equal([_bremen, _lounge], _library.Recent);
    }

    // Kept once it plays

    [Fact]
    public async Task TwoStations()
    {
        await StartAsync();

        Hear(_lounge);
        Hear(_bremen);

        Assert.Equal([_bremen, _lounge], _library.Recent);
    }

    [Fact]
    public async Task StationThatIsConnectingIsNotKept()
    {
        await StartAsync();

        Player.Play(_lounge);

        Assert.Equal(PlayerState.Connecting, Player.State);
        Assert.Empty(_library.Recent);
    }

    [Fact]
    public async Task StationThatCantBeReached()
    {
        await StartAsync();
        Hear(_lounge);

        Player.Play(_dead);

        Assert.Same(_lounge, Player.Station);
        Assert.Equal([_lounge], _library.Recent);
    }

    [Fact]
    public async Task DiskFull()
    {
        await StartAsync();
        Hear(_lounge);
        _folder.FailWritesTo = "library.json";

        Hear(_bremen);

        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Same(_bremen, Player.Station);
        Assert.Equal([_lounge], _library.Recent);
    }

    // Nor is a station that couldn't be kept tried again at each of them.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TitlesRebuffersAndReconnectsSaveNothing(bool isDiskFull)
    {
        await StartAsync();
        _folder.FailNextWrite = isDiskFull;
        Hear(_lounge);
        var kept = _library.Recent.ToArray();
        var writes = _folder.Writes;

        ShowTitle("Blue in Green");
        _engine.Streams[^1].Stall();
        Assert.Equal(PlayerState.Buffering, Player.State);
        _engine.Streams[^1].Resume();
        _http.LastBody(LoungeStream).End();
        Assert.Equal(PlayerState.Reconnecting, Player.State);
        _time.Advance(TimeSpan.FromSeconds(1));
        Plays(_lounge);

        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Equal(writes, _folder.Writes);
        Assert.Equal(kept, _library.Recent);
    }

    // After "Clear"

    [Fact]
    public async Task ClearWhileAStationPlays()
    {
        await StartAsync();
        Hear(_lounge);

        _library.ClearRecent();
        ShowTitle("Blue in Green");

        Assert.Equal("Blue in Green", Player.Title);
        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Empty(_library.Recent);
    }

    [Theory]
    [InlineData(StopKind.User)]
    [InlineData(StopKind.System)]
    public async Task PlayedAgainAfterAClear(StopKind stop)
    {
        await StartAsync();
        Hear(_lounge);
        _library.ClearRecent();

        Player.Stop(stop);
        Assert.Empty(_library.Recent);
        Hear(_lounge);

        Assert.Equal([_lounge], _library.Recent);
    }

    [Fact]
    public async Task ClearThenACancelledSwitch()
    {
        await StartAsync();
        Hear(_lounge);
        _library.ClearRecent();

        Player.Play(_dead);

        Assert.Same(_lounge, Player.Station);
        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Empty(_library.Recent);
    }

    [Fact]
    public async Task ClearThenACall()
    {
        await StartAsync();
        Hear(_lounge);
        _library.ClearRecent();

        Player.Stop(StopKind.Interruption);
        Player.EndInterruption();
        Plays(_lounge);

        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Empty(_library.Recent);
    }

    [Fact]
    public async Task ClearThenACancelledSwitchAndACall()
    {
        await StartAsync();
        Hear(_lounge);
        _library.ClearRecent();

        Player.Play(_dead);
        Player.Stop(StopKind.Interruption);
        Player.EndInterruption();
        Plays(_lounge);

        Assert.Equal(PlayerState.Playing, Player.State);
        Assert.Empty(_library.Recent);
    }

    // Its connection was lost and nothing of it was heard, so no switch was cancelled. The other station
    // can't be reached, or hasn't answered yet.
    [Theory]
    [InlineData(false, PlayerState.Reconnecting)]
    [InlineData(true, PlayerState.Connecting)]
    public async Task PlayedAgainAfterAClearAndAnotherStation(bool hangs, PlayerState other)
    {
        await StartAsync();
        Hear(_lounge);
        _library.ClearRecent();
        _http.LastBody(LoungeStream).End();
        _engine.Streams[^1].HasRunOut = true;
        if (hangs)
            _http.Hang(_dead.PrimaryStream);

        Player.Play(_dead);
        Assert.Same(_dead, Player.Station);
        Assert.Equal(other, Player.State);
        Assert.Empty(_library.Recent);
        Hear(_lounge);

        Assert.Equal([_lounge], _library.Recent);
    }

    private async Task StartAsync()
    {
        await CreateAsync();
        _recent.Start();
    }

    // As at a start of the app, up to the start-up work. The one before it has ended, and its connection with it.
    private async Task CreateAsync()
    {
        _running?.Stop(StopKind.System);
        var client = new HttpClient(_http);
        var list = new StationLibrary(new ListFile(List), _folder);
        var sources = new ListSources(client, _folder, _time);
        _library = new UserLibrary(list, sources, _folder, _time);
        _running = new Player(client, _time, _engine, new Settings(_folder), _library);
        _recent = new RecentStations(Player, _library, new InlineUiThread());
        var stations = await _library.GetStationsAsync();
        (_lounge, _bremen, _dead) = (stations[0], stations[1], stations[2]);
    }

    private void Hear(Station station)
    {
        Player.Play(station);
        Plays(station);
    }

    // The newest connection sends audio, and its audio plays.
    private void Plays(Station station)
    {
        _http.LastBody(station.PrimaryStream).Send([1, 1, 1, 1, 0]);
        _engine.Streams[^1].Play();
    }

    // On Jazz Lounge, once decoding reaches its audio.
    private void ShowTitle(string title)
    {
        var text = Encoding.UTF8.GetBytes($"StreamTitle='{title}';");
        var block = new byte[1 + 16 * 2];
        block[0] = 2;
        text.CopyTo(block, 1);
        _http.LastBody(LoungeStream).Send([1, 1, 1, 1, .. block]);
        var stream = _engine.Streams[^1];
        stream.Decoded = stream.Written.Length;
        _time.Advance(TimeSpan.FromSeconds(0.25));
    }
}
