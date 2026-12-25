using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Unicode;

namespace Neradio.Core.Stations;

// Reads a .pls or .m3u file as a station list. Its content tells which it is. The player's own reading of
// a playlist (Playlists) is for a station's streams: there, a title means nothing.
public static partial class PlaylistFileReader
{
    private const int WesternCodePage = 1252;

    // The Windows code page of the device's language: 1251 for Russian. A culture that has none gives 0.
    public static int DeviceCodePage =>
        CultureInfo.CurrentCulture.TextInfo.ANSICodePage is > 0 and var codePage ? codePage : WesternCodePage;

    // False when it's neither, or HLS, which is one station's stream. The code page is for a file that
    // isn't UTF-8. The stations come in the file's order, each station once.
    public static bool TryRead(byte[] bytes, int codePage, out Station[] stations)
    {
        stations = [];
        var text = Decode(bytes, codePage);
        var lines = text
            .Split(['\r', '\n'])
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToArray();

        IEnumerable<Entry> entries;
        if (string.Equals(lines.FirstOrDefault(), "[playlist]", StringComparison.OrdinalIgnoreCase))
            entries = PlsEntries(lines);
        else if (IsM3u(lines))
            entries = M3uEntries(lines);
        else
            return false;

        var known = new KnownStations();
        foreach (var station in Gather(entries))
            known.Add(station);
        stations = known.Stations.ToArray();
        return true;
    }

    private static string Decode(byte[] bytes, int codePage)
    {
        var encoding = Utf8.IsValid(bytes)
            ? Encoding.UTF8
            : CodePagesEncodingProvider.Instance.GetEncoding(codePage) ?? CodePagesEncodingProvider.Instance.GetEncoding(WesternCodePage)!;
        var text = encoding.GetString(bytes);
        return text.TrimStart('\uFEFF');
    }

    private static bool IsM3u(string[] lines)
    {
        if (lines.Any(line => IsTag(line, "#EXT-X-")))
            return false;
        if (lines.FirstOrDefault() is { } first && (IsTag(first, "#EXTM3U") || IsTag(first, "#EXTINF")))
            return true;
        var address = lines.FirstOrDefault(line => !line.StartsWith('#'));
        return StreamUrl.Parse(address) is not null;
    }

    private static bool IsTag(string line, string tag) => line.StartsWith(tag, StringComparison.OrdinalIgnoreCase);

    // A title belongs to the next address, also to one that's skipped, such as a music file's path.
    private static IEnumerable<Entry> M3uEntries(string[] lines)
    {
        var title = "";
        foreach (var line in lines)
        {
            if (IsTag(line, "#EXTINF"))
                title = TitleOf(line);
            if (line.StartsWith('#'))
                continue;
            if (StreamUrl.Parse(line) is { } url)
                yield return new Entry(url, title);
            title = "";
        }
    }

    // What follows the first comma outside quotes: a quoted attribute can hold one.
    private static string TitleOf(string line)
    {
        var isQuoted = false;
        for (var at = 0; at < line.Length; at++)
        {
            switch (line[at])
            {
                case '"':
                    isQuoted = !isQuoted;
                    break;
                case ',' when !isQuoted:
                    return line[(at + 1)..];
            }
        }
        return "";
    }

    // TitleN goes with FileN, wherever it is.
    private static IEnumerable<Entry> PlsEntries(string[] lines)
    {
        var titles = new Dictionary<int, string>();
        foreach (var (number, title) in Values(lines, "Title"))
            titles.TryAdd(number, title);
        foreach (var (number, address) in Values(lines, "File"))
        {
            var title = titles.GetValueOrDefault(number, "");
            if (StreamUrl.Parse(address) is { } url)
                yield return new Entry(url, title);
        }
    }

    private static IEnumerable<(int Number, string Value)> Values(string[] lines, string key) =>
        lines
            .Select(line => PlsLine().Match(line))
            .Where(match => match.Success && match.Groups["key"].ValueSpan.Equals(key, StringComparison.OrdinalIgnoreCase))
            .Select(match => (int.Parse(match.Groups["number"].ValueSpan, CultureInfo.InvariantCulture), match.Groups["value"].Value));

    // Entries in a row with the same title are one station's servers.
    private static IEnumerable<Station> Gather(IEnumerable<Entry> entries)
    {
        var name = "";
        var streams = new List<Uri>();
        foreach (var (url, title) in entries)
        {
            var named = ServerNumber().Replace(title, "").Trim();
            if (streams.Count > 0 && (named.Length == 0 || !string.Equals(named, name, StringComparison.OrdinalIgnoreCase)))
            {
                yield return StationOf(name, streams);
                streams.Clear();
            }
            if (streams.Count == 0)
                name = named;
            streams.Add(url);
        }
        if (streams.Count > 0)
            yield return StationOf(name, streams);
    }

    // Without a title it's named by its address, less the user and the query, which can hold a key.
    private static Station StationOf(string name, List<Uri> streams) => new()
    {
        Name = name.Length > 0 ? name : streams[0].Authority + streams[0].AbsolutePath,
        PrimaryStream = streams[0],
        AlternateStreams = [.. streams.Skip(1)],
    };

    [GeneratedRegex("^(?<key>File|Title)(?<number>[0-9]{1,9})\\s*=\\s*(?<value>.*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PlsLine();

    // SomaFM's "(#2)", and Shoutcast's "(#2 - 41/500)" with its listeners.
    [GeneratedRegex(@"\s*\(#[0-9]+(\s*-\s*[0-9]+/[0-9]+)?\)")]
    private static partial Regex ServerNumber();

    private readonly record struct Entry(Uri Url, string Title);
}
