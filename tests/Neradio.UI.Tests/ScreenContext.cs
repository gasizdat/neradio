using System.Text;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Playback;
using Neradio.Core.Tests.Stations;

namespace Neradio.UI.Tests;

// The screens' services, with a real Player on a fake engine, fake HTTP and fake time. Each station
// streams MP3 with ICY metadata after every 4 bytes of audio.
public abstract class ScreenContext : BunitContext
{
    private const int MetaInt = 4;

    private static readonly Uri CatalogStream = new("https://catalog.example/live");

    protected ScreenContext()
    {
        Http = new FakeHttp(Time);
        var client = new HttpClient(Http);
        Settings = new Settings(Folder);
        Services.AddSingleton(services => new Player(client, Time, Engine, Settings, services.GetRequiredService<UserLibrary>()));
        Services.AddSingleton(Settings);
        Services.AddSingleton<TimeProvider>(Time);
        Services.AddSingleton<IStationListFile>(_ => new ListFile(StationList));
        Services.AddSingleton<StationLibrary>();
        Services.AddSingleton<IUserDataFolder>(Folder);
        Services.AddSingleton(_ => new ListSources(client, Folder, Time));
        Services.AddSingleton<UserLibrary>();
        Services.AddSingleton<IUiThread, InlineUiThread>();
        Services.AddSingleton<TrackHistory>();
        Services.AddSingleton(services =>
        {
            var list = services.GetRequiredService<StationLibrary>();
            return new CatalogUpdater(client, Folder, Time, list);
        });
        Services.AddNeradioUI();
        Services.AddSingleton<IPicturePicker>(Picker);
        Services.AddSingleton<IListFilePicker>(ListPicker);
        Services.AddSingleton(new DeviceAudio(LowersForPrompts: true));
        JSInterop.SetupVoid("history.back").SetVoidResult();
        // Answered: Browse watches its head once its scroll position is back.
        JSInterop.SetupVoid("neradio.restoreBrowseScroll").SetVoidResult();
        JSInterop.SetupVoid("neradio.scrollToTop").SetVoidResult();
        JSInterop.SetupVoid("neradio.watchBrowse", _ => true).SetVoidResult();
        JSInterop.SetupVoid("neradio.showFirstMatch").SetVoidResult();
        JSInterop.SetupVoid("neradio.watchOrder", _ => true).SetVoidResult();
        JSInterop.SetupVoid("neradio.showPlace", _ => true).SetVoidResult();
        JSInterop.SetupVoid("neradio.fitSort").SetVoidResult();
        // A window narrower than 1280 px; a test of the pane sets its answer, and calls the shell as the
        // script does when the width crosses it.
        WatchWide = JSInterop.Setup<bool>("neradio.watchWide", _ => true);
        WatchWide.SetResult(false);
    }

    private protected JSRuntimeInvocationHandler<bool> WatchWide { get; }

    // The stations Browse lists, as a station list document. Set before the first render.
    protected string StationList { get; set; } = """{"version": 1, "stations": []}""";

    protected FakeTimeProvider Time { get; } = new();
    protected Player Player => Services.GetRequiredService<Player>();
    protected Settings Settings { get; }
    protected UserLibrary Library => Services.GetRequiredService<UserLibrary>();
    // A first catalog, with a station no test's station list has.
    protected static Station[] OneStationCatalog => [Station("Catalog FM", CatalogStream)];
    private protected FakeEngine Engine { get; } = new();
    private protected FakeHttp Http { get; }
    private protected MemoryFolder Folder { get; } = new();
    private protected FakePicker Picker { get; } = new();
    private protected FakeListPicker ListPicker { get; } = new();
    private protected Messages Messages => Services.GetRequiredService<Messages>();

    protected static Station Station(string name, Uri stream) => new() { Name = name, PrimaryStream = stream };

    // The library's load waits for the station list until the returned source is set. Called before
    // anything uses the services.
    protected TaskCompletionSource HoldTheLoad()
    {
        var opened = new TaskCompletionSource();
        Services.AddSingleton<IStationListFile>(_ => new HeldListFile(StationList, opened.Task));
        return opened;
    }

    // Where the station list's station of that name is in the screens' list, as a station page's
    // address names it.
    protected int IndexOf(string name)
    {
        var stations = Library.GetStationsAsync().GetAwaiter().GetResult();
        return Array.FindIndex(stations, station => station.Name == name);
    }

    // As the app does once the library has loaded.
    protected void FollowTitles()
    {
        Load();
        var history = Services.GetRequiredService<TrackHistory>();
        history.StartAsync().GetAwaiter().GetResult();
    }

    // Before a test changes the library itself, as the screens wait for the load too.
    protected void Load() => Library.GetStationsAsync().GetAwaiter().GetResult();

    // The station list's station of that name, as the screens hold it.
    protected Station Known(string name)
    {
        var stations = Library.GetStationsAsync().GetAwaiter().GetResult();
        return stations.Single(station => station.Name == name);
    }

    // The station connects, and its audio plays.
    protected void Play(Station station)
    {
        Serve(station.PrimaryStream);
        Player.Play(station);
        Plays(station);
    }

    // The stream answers each connection, and waits for the test to send its data.
    protected void Serve(Uri stream) => Http.Stream(stream, metaInt: MetaInt);

    // The newest connection sends audio, and its audio plays.
    protected void Plays(Station station)
    {
        SendTitle(station, null);
        Engine.Streams[^1].Play();
    }

    // The server closes the newest connection.
    protected void Drops(Station station) => Http.LastBody(station.PrimaryStream).End();

    // The newest stream holds that many seconds of audio ahead of what's heard.
    protected void Buffers(double seconds) => Engine.Streams[^1].Buffered = TimeSpan.FromSeconds(seconds);

    // The newest stream's audio runs out, and it waits for its level.
    protected void Stalls() => Engine.Streams[^1].Stall();

    // The newest stream plays on after a stall.
    protected void Resumes() => Engine.Streams[^1].Resume();

    // Each stream the station has sends audio the app can't play.
    protected void Rejects() => Engine.Streams[^1].RejectFormat();

    // 4 bytes of audio, then a metadata block: a title, or no update. The title shows once decoding
    // reaches its audio.
    protected void SendTitle(Station station, string? title)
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
        var body = Http.LastBody(station.PrimaryStream);
        body.Send([1, 1, 1, 1, .. block]);
        var stream = Engine.Streams[^1];
        stream.Decoded = stream.Written.Length;
        Advance(0.25);
    }

    // The whole app, at the given screen.
    protected IRenderedComponent<Main> RenderApp(string path = "")
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(path);
        return Render<Main>();
    }

    protected void NavigateTo(string path)
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(path);
    }

    protected void Advance(double seconds)
    {
        var step = TimeSpan.FromSeconds(seconds);
        Time.Advance(step);
    }

    private sealed class HeldListFile(string json, Task opened) : IStationListFile
    {
        public async Task<Stream> OpenAsync()
        {
            await opened;
            var bytes = Encoding.UTF8.GetBytes(json);
            return new MemoryStream(bytes);
        }
    }
}
