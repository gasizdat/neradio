using Microsoft.Extensions.DependencyInjection;
using Neradio.Core.Playback;
using Neradio.Core.Playback.Abstractions;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Playback;
using Neradio.Core.Tests.Stations;

namespace Neradio.Core.Tests;

public sealed class ServiceCollectionExtensionsTests
{
    private readonly ServiceProvider _provider;

    public ServiceCollectionExtensionsTests()
    {
        var services = new ServiceCollection();
        services.AddNeradioCore();
        // The app registers the engine.
        services.AddSingleton<IAudioEngine, FakeEngine>();
        // And the starter list's file.
        services.AddSingleton<IStationListFile>(new ListFile("""{"version": 1, "stations": []}"""));
        // And its data folder.
        services.AddSingleton<IUserDataFolder>(new MemoryFolder());
        _provider = services.BuildServiceProvider();
    }

    [Fact]
    public void TimeIsTheSystemClock()
    {
        var time = _provider.GetRequiredService<TimeProvider>();

        Assert.Same(TimeProvider.System, time);
    }

    [Fact]
    public void OneHttpClientForTheWholeApp()
    {
        var first = _provider.GetRequiredService<HttpClient>();
        var second = _provider.GetRequiredService<HttpClient>();

        Assert.Same(first, second);
    }

    [Fact]
    public void HttpClientNamesTheApp()
    {
        var http = _provider.GetRequiredService<HttpClient>();

        var userAgent = http.DefaultRequestHeaders.UserAgent.ToString();
        Assert.Equal("neradio (https://github.com/gasizdat/neradio)", userAgent);
    }

    [Fact]
    public void OnePlayerForTheWholeApp()
    {
        var first = _provider.GetRequiredService<Player>();
        var second = _provider.GetRequiredService<Player>();

        Assert.Same(first, second);
    }

    [Fact]
    public void OneSettingsForTheWholeApp()
    {
        var first = _provider.GetRequiredService<Settings>();
        var second = _provider.GetRequiredService<Settings>();

        Assert.Same(first, second);
    }

    [Fact]
    public void OneStationLibraryForTheWholeApp()
    {
        var first = _provider.GetRequiredService<StationLibrary>();
        var second = _provider.GetRequiredService<StationLibrary>();

        Assert.Same(first, second);
    }

    [Fact]
    public void OneUserLibraryForTheWholeApp()
    {
        var first = _provider.GetRequiredService<UserLibrary>();
        var second = _provider.GetRequiredService<UserLibrary>();

        Assert.Same(first, second);
    }

    // Browse follows the one check that runs.
    [Fact]
    public void OneCatalogUpdaterForTheWholeApp()
    {
        var first = _provider.GetRequiredService<CatalogUpdater>();
        var second = _provider.GetRequiredService<CatalogUpdater>();

        Assert.Same(first, second);
    }
}
