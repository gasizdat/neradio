using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using static Neradio.Core.Stations.StationListReader;

namespace Neradio.Core.Stations;

public sealed record HeardTitle(DateTimeOffset At, string Title);

// One station's titles, the newest first. IsKnown tells that the station is one the app knows, rather
// than one read from the file.
internal sealed record History(Station Station, HeardTitle[] Titles, bool IsKnown);

// history.json: each station with what finds it again, as a station list entry, and its titles.
// One bad station or title is skipped where it's read, as in a station list.
internal static class TrackHistoryFile
{
    private const int SupportedVersion = 1;

    // False when the file is rejected as a whole.
    public static bool TryRead(byte[] content, out History[] histories)
    {
        histories = [];
        // JsonDocument takes a string that isn't UTF-8, and GetString throws on it.
        if (!Utf8.IsValid(content))
            return false;

        // Parsed from a stream, as JsonDocument skips a byte order mark only there.
        using var stream = new MemoryStream(content);
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(stream);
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

            var entries = Property(root, "stations");
            if (entries.ValueKind != JsonValueKind.Array)
                return false;

            histories = entries
                .EnumerateArray()
                .Select(ReadHistory)
                .OfType<History>()
                .ToArray();
            return true;
        }
    }

    public static byte[] Write(History[] histories)
    {
        using var buffer = new MemoryStream();
        // Kept small, as it's written whole at each title: titles stay as text in any script, rather than
        // six bytes for each letter, and there's no indentation.
        var options = new JsonWriterOptions { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };
        using (var writer = new Utf8JsonWriter(buffer, options))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", SupportedVersion);
            writer.WriteStartArray("stations");
            foreach (var history in histories)
                WriteHistory(writer, history);
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        return buffer.ToArray();
    }

    private static History? ReadHistory(JsonElement entry)
    {
        var station = ReadEntry(entry);
        if (station is null)
            return null;
        var titleValues = Property(entry, "titles");
        var titles = ReadArray(titleValues)
            .Select(ReadTitle)
            .OfType<HeardTitle>()
            .ToArray();
        return titles.Length == 0 ? null : new History(station, titles, false);
    }

    private static HeardTitle? ReadTitle(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return null;
        var atValue = Property(element, "at");
        var titleValue = Property(element, "title");
        var title = ReadString(titleValue);
        if (atValue.ValueKind != JsonValueKind.String || !atValue.TryGetDateTimeOffset(out var at) || string.IsNullOrEmpty(title))
            return null;
        return new HeardTitle(at, title);
    }

    private static void WriteHistory(Utf8JsonWriter writer, History history)
    {
        var station = history.Station;
        writer.WriteStartObject();
        if (station.Id is { } id)
            writer.WriteString("id", id);
        writer.WriteString("name", station.Name);
        writer.WriteStartArray("streams");
        writer.WriteStringValue(station.PrimaryStream.AbsoluteUri);
        foreach (var stream in station.AlternateStreams)
            writer.WriteStringValue(stream.AbsoluteUri);
        writer.WriteEndArray();
        writer.WriteStartArray("titles");
        foreach (var heard in history.Titles)
        {
            writer.WriteStartObject();
            writer.WriteString("at", heard.At);
            writer.WriteString("title", heard.Title);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }
}
