using System.Text.Json;

namespace Neradio.Core.Stations;

// A station list of version 1, as StationListReader reads it. Each station goes by the name the app
// shows, so a renamed one leaves under the user's name; the user's own picture stays on the device.
public static class StationListWriter
{
    private const int Version = 1;

    public static byte[] Write(IEnumerable<Station> stations)
    {
        using var buffer = new MemoryStream();
        var options = new JsonWriterOptions { Indented = true };
        using (var writer = new Utf8JsonWriter(buffer, options))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", Version);
            writer.WriteStartArray("stations");
            foreach (var station in stations)
                WriteStation(writer, station);
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        return buffer.ToArray();
    }

    private static void WriteStation(Utf8JsonWriter writer, Station station)
    {
        writer.WriteStartObject();
        if (station.Id is { } id)
            writer.WriteString("id", id);
        writer.WriteString("name", station.DisplayName);
        writer.WriteStartArray("streams");
        writer.WriteStringValue(station.PrimaryStream.AbsoluteUri);
        foreach (var stream in station.AlternateStreams)
            writer.WriteStringValue(stream.AbsoluteUri);
        writer.WriteEndArray();
        if (station.Logo is { } logo)
            writer.WriteString("logo", logo.AbsoluteUri);
        if (station.Genres.Length > 0)
        {
            writer.WriteStartArray("genres");
            foreach (var genre in station.Genres)
                writer.WriteStringValue(genre);
            writer.WriteEndArray();
        }
        if (station.Country is { } country)
            writer.WriteString("country", country);
        if (station.Language is { } language)
            writer.WriteString("language", language);
        if (station.Bitrate is { } bitrate)
            writer.WriteNumber("bitrate", bitrate);
        writer.WriteEndObject();
    }
}
