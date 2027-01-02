using Microsoft.Extensions.DependencyInjection;
using Neradio.Core.Playback;
using Neradio.Core.Stations;

namespace Neradio.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNeradioCore(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        // Created explicitly: .NET's default handler on Android is the platform's HTTP stack, whose
        // cleartext policy blocks plain-http streams.
        services.AddSingleton(_ =>
        {
            var handler = new SocketsHttpHandler();
            var http = new HttpClient(handler);
            // Zeno.fm's streams and Wikimedia's logos refuse a client with no name. Wikimedia's policy
            // asks for a contact too.
            http.DefaultRequestHeaders.UserAgent.ParseAdd("neradio (https://github.com/gasizdat/neradio)");
            return http;
        });
        services.AddSingleton<Player>();
        services.AddSingleton<Settings>();
        services.AddSingleton<StationLibrary>();
        services.AddSingleton<ListSources>();
        services.AddSingleton<UserLibrary>();
        services.AddSingleton<RecentStations>();
        services.AddSingleton<TrackHistory>();
        services.AddSingleton<CatalogUpdater>();
        services.AddSingleton<StartupUpdates>();
        return services;
    }
}
