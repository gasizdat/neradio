using System.IO.Compression;

namespace Neradio.Core.Stations;

// The stations the app knows, in list order: the stored catalog's, or the starter list's while
// there's none the reader accepts. A starter list the reader rejects leaves none.
public sealed class StationLibrary
{
    internal const string CatalogFileName = "catalog.json.gz";

    private readonly IStationListFile _file;
    private readonly IUserDataFolder _folder;
    private readonly Lazy<Task<Station[]>> _stations;

    public StationLibrary(IStationListFile file, IUserDataFolder folder)
    {
        _file = file;
        _folder = folder;
        _stations = new Lazy<Task<Station[]>>(ReadAsync);
    }

    // Known once GetStationsAsync has completed.
    public bool IsStarterList { get; private set; }

    public Task<Station[]> GetStationsAsync() => _stations.Value;

    private async Task<Station[]> ReadAsync()
    {
        if (TryReadCatalog(out var catalog))
            return catalog;
        IsStarterList = true;
        await using var json = await _file.OpenAsync().ConfigureAwait(false);
        StationListReader.TryRead(json, out var stations);
        return stations;
    }

    private bool TryReadCatalog(out Station[] stations)
    {
        stations = [];
        using var stored = _folder.OpenRead(CatalogFileName);
        if (stored is null)
            return false;
        using var json = new GZipStream(stored, CompressionMode.Decompress);
        try
        {
            return StationListReader.TryRead(json, out stations);
        }
        // What GZipStream throws for a file that isn't gzip.
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
