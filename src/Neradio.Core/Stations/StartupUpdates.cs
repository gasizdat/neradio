namespace Neradio.Core.Stations;

// The checks at start, off the UI's thread: the catalog's, and its take-in, before the lists', one list
// at a time, so a list that never answers can't hold up a first catalog. Each change runs on the UI's
// thread.
public sealed class StartupUpdates(UserLibrary library, CatalogUpdater updater, ListSources sources, IUiThread ui)
{
    public async Task RunAsync(CancellationToken cancellation)
    {
        await library.GetStationsAsync().ConfigureAwait(false);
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
