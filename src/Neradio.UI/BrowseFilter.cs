using Neradio.Core.Stations;

namespace Neradio.UI;

// Browse's search and genre. A service, not the component's own state, so they're as the user left
// them on coming back to Browse.
public sealed class BrowseFilter
{
    public string Query { get; set; } = "";

    // Null for all genres. Matched without regard to case, as stations from different lists may spell
    // one genre differently.
    public string? Genre { get; set; }

    public IEnumerable<Station> Apply(IEnumerable<Station> stations)
    {
        var query = Query.Trim();
        return stations.Where(station => HasGenre(station) && Matches(station, query));
    }

    private bool HasGenre(Station station) => Genre is null || station.Genres.Contains(Genre, StringComparer.OrdinalIgnoreCase);

    // A renamed station matches by the user's name and by its list's.
    private static bool Matches(Station station, string query) =>
        query.Length == 0
        || Contains(station.DisplayName, query)
        || Contains(station.Name, query)
        || station.Genres.Any(genre => Contains(genre, query))
        || (station.Country is { } country && Contains(country, query));

    private static bool Contains(string text, string query) => text.Contains(query, StringComparison.OrdinalIgnoreCase);
}
