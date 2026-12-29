namespace Neradio.Core.Stations;

// The work at start, off the UI's thread: the last station and the track history first, as the checks
// after them can take minutes. Then the catalog's check, and its take-in, before the lists', one list at
// a time, so a list that never answers can't hold up a first catalog. Each change runs on the UI's thread.
public sealed class StartupUpdates(
    UserLibrary library, RecentStations recent, TrackHistory history, CatalogUpdater updater, ListSources sources, IUiThread ui)
{
    public async Task RunAsync(CancellationToken cancellation)
    {
        await library.GetStationsAsync().ConfigureAwait(false);
        await ui.RunAsync(recent.Start).ConfigureAwait(false);
        await history.StartAsync().ConfigureAwait(false);
        var catalog = await updater.UpdateAsync(cancellation).ConfigureAwait(false);
        if (catalog is not null)
            await ui.RunAsync(() => library.TakeInCatalog(catalog)).ConfigureAwait(false);

        ListCheck[] due = [];
        await ui.RunAsync(() => due = sources.Due()).ConfigureAwait(false);
        var results = new List<ListChecked>();
        foreach (var check in due)
        {
            var result = await sources.CheckAsync(check, cancellation).ConfigureAwait(false);
            if (result is not null)
                results.Add(result);
        }
        if (results.Count > 0)
            await ui.RunAsync(() => sources.Apply(results)).ConfigureAwait(false);
    }
}
