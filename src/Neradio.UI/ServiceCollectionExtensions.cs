using Microsoft.Extensions.DependencyInjection;

namespace Neradio.UI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNeradioUI(this IServiceCollection services) =>
        services.AddSingleton<BrowseFilter>();
}
