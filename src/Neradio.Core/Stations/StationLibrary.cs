namespace Neradio.Core.Stations;

// The stations the app knows, in list order. A list the reader rejects leaves none.
public sealed class StationLibrary(IStationListFile file)
{
    private readonly Lazy<Task<Station[]>> _stations = new(() => ReadAsync(file));

    public Task<Station[]> GetStationsAsync() => _stations.Value;

    private static async Task<Station[]> ReadAsync(IStationListFile file)
    {
        await using var json = await file.OpenAsync().ConfigureAwait(false);
        StationListReader.TryRead(json, out var stations);
        return stations;
    }
}
