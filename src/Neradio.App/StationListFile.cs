using Neradio.Core.Stations;

namespace Neradio.App;

// The starter list in Resources/Raw, until the catalog (#4) replaces it.
internal sealed class StationListFile : IStationListFile
{
#if DEBUG
    public Task<Stream> OpenAsync()
    {
        if (DebugLaunch.Argument("--stations") is not { } path)
            return FileSystem.OpenAppPackageFileAsync("stations.json");
        Stream list = File.OpenRead(path);
        return Task.FromResult(list);
    }
#else
    public Task<Stream> OpenAsync() => FileSystem.OpenAppPackageFileAsync("stations.json");
#endif
}
