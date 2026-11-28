using Neradio.Core.Stations;

namespace Neradio.App;

// The starter list in Resources/Raw, until the catalog (#4) replaces it.
internal sealed class StationListFile : IStationListFile
{
    public Task<Stream> OpenAsync() => FileSystem.OpenAppPackageFileAsync("stations.json");
}
