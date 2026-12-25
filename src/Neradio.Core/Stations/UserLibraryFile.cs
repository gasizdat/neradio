using System.Text.Json;
using System.Text.Unicode;
using static Neradio.Core.Stations.StationListReader;

namespace Neradio.Core.Stations;

// library.json: a copy of each station the user's data refers to, as station list entries with the
// user's name, logo and equalizer setting, and the groups, the recent stations and those the user added by
// their address, as indexes into those stations.
// One bad station, group or index is skipped where it's read, as in a station list.
internal static class UserLibraryFile
{
    private const int SupportedVersion = 1;

    // False when the file is rejected as a whole, and then nothing is added to known. Favorites
    // comes first. hasGainedId tells that a station stored without an ID has one now, from a list.
    public static bool TryRead(Stream json, KnownStations known, out Group[] groups, out Station[] recent, out Station[] added, out bool hasGainedId)
    {
        groups = [];
        recent = [];
        added = [];
        hasGainedId = false;
        using var content = new MemoryStream();
        json.CopyTo(content);
        // JsonDocument takes a string that isn't UTF-8, as from a file saved in another encoding, and
        // GetString throws on it only once earlier entries have changed known.
        var bytes = content.ToArray();
        if (!Utf8.IsValid(bytes))
            return false;

        // Parsed from the stream, as JsonDocument skips a byte order mark only there.
        content.Position = 0;
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(content);
        }
        catch (JsonException)
        {
            return false;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return false;

            var version = Property(root, "version");
            if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) || number != SupportedVersion)
                return false;

            // The app has always written all three. A file without one, read as empty, would have its pictures
            // swept at this start and itself overwritten at the next save.
            var entries = Property(root, "stations");
            var favoritesValue = Property(root, "favorites");
            var groupValues = Property(root, "groups");
            if (entries.ValueKind != JsonValueKind.Array
                || favoritesValue.ValueKind != JsonValueKind.Object
                || groupValues.ValueKind != JsonValueKind.Array)
                return false;

            // A skipped entry leaves its index empty, so the groups' indexes still point where they did.
            var stored = entries
                .EnumerateArray()
                .Select(entry => ReadStation(entry, known))
                .ToArray();
            hasGainedId = stored.Any(entry => entry is { HadId: false, Station.Id: not null });
            var stations = stored
                .Select(entry => entry.Station)
                .ToArray();
            var favorites = ReadFavorites(favoritesValue, stations);
            var ids = new HashSet<Guid>();
            var own = groupValues
                .EnumerateArray()
                .Select(group => ReadOwnGroup(group, stations, ids))
                .OfType<Group>();
            groups = own.Prepend(favorites).ToArray();
            // None in a file from before the app kept them.
            var recentIndexes = Property(root, "recent");
            recent = StationsAt(recentIndexes, stations).ToArray();
            var addedIndexes = Property(root, "added");
            added = StationsAt(addedIndexes, stations).ToArray();
            return true;
        }
    }

    // The stations are all those the rest refers to, and the ones with the user's name, logo or equalizer.
    public static byte[] Write(Station[] stations, Group[] groups, Station[] recent, IEnumerable<Station> added)
    {
        var indexes = stations
            .Index()
            .ToDictionary(pair => pair.Item, pair => pair.Index);

        using var buffer = new MemoryStream();
        var options = new JsonWriterOptions { Indented = true };
        using (var writer = new Utf8JsonWriter(buffer, options))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", SupportedVersion);
            writer.WriteStartArray("stations");
            foreach (var station in stations)
                WriteStation(writer, station);
            writer.WriteEndArray();
            writer.WriteStartObject("favorites");
            WriteGroup(writer, groups[0], indexes);
            writer.WriteEndObject();
            writer.WriteStartArray("groups");
            foreach (var group in groups.Skip(1))
            {
                writer.WriteStartObject();
                writer.WriteString("id", group.Id!.Value);
                WriteGroup(writer, group, indexes);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            WriteIndexes(writer, "recent", recent, indexes);
            WriteIndexes(writer, "added", added, indexes);
            writer.WriteEndObject();
        }
        return buffer.ToArray();
    }

    // The station the entry is, among the known ones, and whether the entry has an ID. Of two stored
    // entries that a list merges into one, the first one's override is kept.
    private static (Station? Station, bool HadId) ReadStation(JsonElement entry, KnownStations known)
    {
        var read = ReadEntry(entry);
        if (read is null)
            return (null, false);

        // Before Add, which can give it one.
        var hadId = read.Id is not null;
        var station = known.Add(read);
        if (!station.HasUserData)
        {
            var userName = Property(entry, "userName");
            station.UserName = ReadName(userName);
            var userLogo = Property(entry, "userLogo");
            station.UserLogo = ReadFileName(userLogo);
            var equalizer = Property(entry, "equalizer");
            station.Equalizer = Preset.ReadBands(equalizer);
        }
        return (station, hadId);
    }

    private static Group ReadFavorites(JsonElement element, Station?[] stations)
    {
        var nameValue = Property(element, "name");
        var name = ReadName(nameValue);
        var favorites = new Group(null, name);
        Fill(favorites, element, stations);
        return favorites;
    }

    // A group copied by hand repeats an earlier one's ID, which would make its page the other's, so it
    // gets a new one.
    private static Group? ReadOwnGroup(JsonElement element, Station?[] stations, HashSet<Guid> ids)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return null;
        var nameValue = Property(element, "name");
        var name = ReadName(nameValue);
        if (name is null)
            return null;

        var idValue = Property(element, "id");
        var idText = ReadString(idValue);
        var id = Guid.TryParseExact(idText, "D", out var parsed) && ids.Add(parsed) ? parsed : Guid.NewGuid();
        var group = new Group(id, name);
        Fill(group, element, stations);
        return group;
    }

    private static void Fill(Group group, JsonElement element, Station?[] stations)
    {
        var logo = Property(element, "logo");
        group.Picture = ReadFileName(logo);
        var indexes = Property(element, "stations");
        var members = StationsAt(indexes, stations);
        group.Members.AddRange(members);
    }

    private static IEnumerable<Station> StationsAt(JsonElement indexes, Station?[] stations) =>
        ReadArray(indexes)
            .Select(index => At(index, stations))
            .OfType<Station>()
            .Distinct();

    private static Station? At(JsonElement index, Station?[] stations) =>
        index.ValueKind == JsonValueKind.Number && index.TryGetInt32(out var i) && i >= 0 && i < stations.Length ? stations[i] : null;

    private static string? ReadName(JsonElement value)
    {
        var name = ReadString(value)?.Trim();
        return string.IsNullOrEmpty(name) ? null : name;
    }

    // A hand-edited file can't point at a file outside the folder, nor at the folder or the one above
    // it, which pass as file names.
    private static string? ReadFileName(JsonElement value)
    {
        var name = ReadString(value);
        return !string.IsNullOrEmpty(name) && name is not ("." or "..") && Path.GetFileName(name) == name ? name : null;
    }

    private static void WriteStation(Utf8JsonWriter writer, Station station)
    {
        writer.WriteStartObject();
        if (station.Id is { } id)
            writer.WriteString("id", id);
        writer.WriteString("name", station.Name);
        writer.WriteStartArray("streams");
        writer.WriteStringValue(station.PrimaryStream.AbsoluteUri);
        foreach (var stream in station.AlternateStreams)
            writer.WriteStringValue(stream.AbsoluteUri);
        writer.WriteEndArray();
        if (station.Logo is { } logo)
            writer.WriteString("logo", logo.AbsoluteUri);
        writer.WriteStartArray("genres");
        foreach (var genre in station.Genres)
            writer.WriteStringValue(genre);
        writer.WriteEndArray();
        if (station.Country is { } country)
            writer.WriteString("country", country);
        if (station.Language is { } language)
            writer.WriteString("language", language);
        if (station.Bitrate is { } bitrate)
            writer.WriteNumber("bitrate", bitrate);
        if (station.UserName is { } userName)
            writer.WriteString("userName", userName);
        if (station.UserLogo is { } userLogo)
            writer.WriteString("userLogo", userLogo);
        if (station.Equalizer is { } equalizer)
            Preset.WriteBands(writer, "equalizer", equalizer);
        writer.WriteEndObject();
    }

    private static void WriteGroup(Utf8JsonWriter writer, Group group, Dictionary<Station, int> indexes)
    {
        if (group.GivenName is { } name)
            writer.WriteString("name", name);
        if (group.Picture is { } picture)
            writer.WriteString("logo", picture);
        WriteIndexes(writer, "stations", group.Members, indexes);
    }

    private static void WriteIndexes(Utf8JsonWriter writer, string name, IEnumerable<Station> stations, Dictionary<Station, int> indexes)
    {
        writer.WriteStartArray(name);
        foreach (var station in stations)
            writer.WriteNumberValue(indexes[station]);
        writer.WriteEndArray();
    }
}
