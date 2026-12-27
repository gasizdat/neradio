using System.Globalization;

namespace Neradio.Core.Stations;

public enum SortKey
{
    Name,
    Country,
    Genre,
}

public static class StationOrder
{
    // By the device's language, without regard to letter case. Those without a country or genres come
    // last in either direction, ties are A–Z by name, and stations that can't be told apart keep their
    // order.
    public static Station[] Sort(IEnumerable<Station> stations, SortKey key, bool isDescending)
    {
        var comparer = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        Func<Station, string?> text = key switch
        {
            SortKey.Country => station => station.Country,
            SortKey.Genre => station => station.GenreText,
            _ => station => station.DisplayName,
        };
        var withKeyFirst = stations.OrderBy(station => text(station) is null or "");
        var byKey = isDescending ? withKeyFirst.ThenByDescending(text, comparer) : withKeyFirst.ThenBy(text, comparer);
        return byKey
            .ThenBy(station => station.DisplayName, comparer)
            .ToArray();
    }
}
