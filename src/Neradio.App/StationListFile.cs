using Neradio.Core.Stations;

namespace Neradio.App;

// The starter list in Resources/Raw, until the catalog (#4) replaces it.
internal sealed class StationListFile : IStationListFile
{
#if DEBUG
    public Task<Stream> OpenAsync() =>
        DebugLaunch.Argument("--stations") is { } path
            ? Task.FromResult<Stream>(File.OpenRead(path))
            : FileSystem.OpenAppPackageFileAsync("stations.json");
#else
    public Task<Stream> OpenAsync() => FileSystem.OpenAppPackageFileAsync("stations.json");
#endif
}
