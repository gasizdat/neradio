using Microsoft.Extensions.DependencyInjection;

namespace Neradio.UI;

public static class ServiceCollectionExtensions
{
    // The app registers the IPicturePicker.
    public static IServiceCollection AddNeradioUI(this IServiceCollection services) =>
        services
            .AddSingleton<BrowseFilter>()
            .AddSingleton<Messages>()
            .AddSingleton<PictureUrls>();
}
