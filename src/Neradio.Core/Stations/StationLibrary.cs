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
        // On the thread pool: the catalog is read without an await, and the first caller may be the UI's
        // thread, which would wait it out on the Lazy's lock.
        var hasCatalog = _folder.List("").Contains(CatalogFileName);
        var catalog = hasCatalog ? await Task.Run(ReadCatalog).ConfigureAwait(false) : null;
        if (catalog is not null)
            return catalog;
        IsStarterList = true;
        await using var json = await _file.OpenAsync().ConfigureAwait(false);
        StationListReader.TryRead(json, out var stations);
        return stations;
    }

    // Null when there's none the reader accepts.
    private Station[]? ReadCatalog()
    {
        using var stored = _folder.OpenRead(CatalogFileName);
        if (stored is null)
            return null;
        using var json = new GZipStream(stored, CompressionMode.Decompress);
        try
        {
            return StationListReader.TryRead(json, out var stations) ? stations : null;
        }
        // What GZipStream throws for a file that isn't gzip.
        catch (InvalidDataException)
        {
            return null;
        }
    }
}
