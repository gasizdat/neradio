using System.Globalization;
using Neradio.Core.Stations;

namespace Neradio.UI;

public enum SearchIn
{
    All,
    Name,
    Genre,
    Country,
}

// Browse's search, what it searches in, and genre. A service, not the component's own state, so
// they're as the user left them on coming back to Browse.
public sealed class BrowseFilter
{
    // Null for a code .NET doesn't know.
    private readonly Dictionary<string, string?> _countryNames = new(StringComparer.Ordinal);

    public string Query { get; set; } = "";

    public SearchIn SearchIn { get; set; }

    // Null for all genres. Matched without regard to case, as stations from different lists may spell
    // one genre differently.
    public string? Genre { get; set; }

    public IEnumerable<Station> Apply(IEnumerable<Station> stations)
    {
        var query = Query.Trim();
        return stations.Where(station => HasGenre(station) && Matches(station, query));
    }

    private bool HasGenre(Station station) => Genre is null || station.Genres.Contains(Genre, StringComparer.OrdinalIgnoreCase);

    // A renamed station matches by the user's name and by its list's. A name search matches where a
    // word starts, so `z` finds `Radio Zeta` and not `Jazz FM`; All matches anywhere.
    private bool Matches(Station station, string query) =>
        query.Length == 0
        || SearchIn switch
        {
            SearchIn.Name => StartsAWord(station.DisplayName, query) || StartsAWord(station.Name, query),
            SearchIn.Genre => InGenres(station, query),
            SearchIn.Country => InCountry(station, query),
            _ => Contains(station.DisplayName, query)
                || Contains(station.Name, query)
                || InGenres(station, query)
                || InCountry(station, query),
        };

    private static bool InGenres(Station station, string query) => station.Genres.Any(genre => Contains(genre, query));

    private bool InCountry(Station station, string query) =>
        station.Country is { } code
        && (Contains(code, query) || CountryName(code) is { } name && Contains(name, query));

    private string? CountryName(string code)
    {
        if (!_countryNames.TryGetValue(code, out var name))
        {
            name = EnglishName(code);
            _countryNames.Add(code, name);
        }
        return name;
    }

    private static string? EnglishName(string code)
    {
        try
        {
            return new RegionInfo(code).EnglishName;
        }
        // What RegionInfo throws for a code it doesn't know.
        catch (ArgumentException)
        {
            return null;
        }
    }

    // At the start of the text, or after a character that's neither a letter nor a digit.
    private static bool StartsAWord(string text, string query)
    {
        for (var at = text.IndexOf(query, StringComparison.OrdinalIgnoreCase); at >= 0; at = text.IndexOf(query, at + 1, StringComparison.OrdinalIgnoreCase))
        {
            if (at == 0 || !char.IsLetterOrDigit(text[at - 1]))
                return true;
        }
        return false;
    }

    private static bool Contains(string text, string query) => text.Contains(query, StringComparison.OrdinalIgnoreCase);
}
