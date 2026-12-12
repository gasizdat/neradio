using System.Text.RegularExpressions;
using Neradio.Core.Stations;
using Group = Neradio.Core.Stations.Group;

namespace Neradio.UI;

// How a station or a group looks on every screen: its initials tile and its line of details.
public static partial class StationLook
{
    // The concept demo's Favorites, from its hash of "group-favorites".
    private const int FavoritesHue = 81;

    public static int Hue(Station station)
    {
        var key = station.Id is { } id ? id.ToString("D") : station.PrimaryStream.AbsoluteUri;
        return Hue(key);
    }

    public static int Hue(Group group)
    {
        if (group.Id is not { } id)
            return FavoritesHue;
        var key = id.ToString("D");
        return Hue(key);
    }

    // The first letters of the first two words, skipping words such as FM or Radio when others remain,
    // and words that don't start with a letter or digit, such as an emoji, half of which would show.
    public static string Initials(string name)
    {
        var words = name
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => char.IsLetterOrDigit(word[0]))
            .ToArray();
        var meaningful = words.Where(word => !SkippedWord().IsMatch(word)).ToArray();
        var chosen = meaningful.Length > 0 ? meaningful : words;
        var letters = chosen
            .Take(2)
            .Select(word => char.ToUpperInvariant(word[0]));
        return string.Concat(letters);
    }

    // Its genres and country, where it has them.
    public static string Details(Station station)
    {
        var genres = string.Join(", ", station.Genres);
        string?[] parts = [genres, station.Country];
        var present = parts.Where(part => !string.IsNullOrEmpty(part));
        return string.Join(" · ", present);
    }

    // What the station list says about the station, only where it has it.
    public static (string Term, string Value)[] Facts(Station station)
    {
        var genres = string.Join(", ", station.Genres);
        var bitrate = station.Bitrate is { } kbps ? $"{kbps} kbps" : "";
        (string Term, string Value)[] facts =
        [
            ("Genre", genres),
            ("Country", station.Country ?? ""),
            ("Language", station.Language ?? ""),
            ("Bitrate", bitrate),
        ];
        return facts.Where(fact => fact.Value.Length > 0).ToArray();
    }

    public static string Count(Group group)
    {
        var count = group.Stations.Count();
        return Count(count);
    }

    public static string Count(int count) => count == 1 ? "1 station" : $"{count} stations";

    // The concept demo's hash, as string.GetHashCode changes with every process and the tile's
    // color has to survive a restart.
    private static int Hue(string key)
    {
        var hue = 0;
        foreach (var character in key)
            hue = (hue * 31 + character) % 360;
        return hue;
    }

    [GeneratedRegex("^(fm|am|radio|the|of|and|for)$", RegexOptions.IgnoreCase)]
    private static partial Regex SkippedWord();
}
