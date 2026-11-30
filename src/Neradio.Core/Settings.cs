using System.Text.Json;
using Neradio.Core.Stations;

namespace Neradio.Core;

// The user's settings, in settings.json beside library.json: an object of named values, without a
// version. A value that's missing or mistyped takes its default, and an unknown one is ignored. A file
// that can't be read gives every setting its default, until the next change replaces it.
public sealed class Settings
{
    private const string FileName = "settings.json";

    private readonly IUserDataFolder _folder;

    // Read once, as the container builds Player at start-up, so playing never reads the disk.
    public Settings(IUserDataFolder folder)
    {
        _folder = folder;
        using var document = Read();
        var crossfade = document is null ? default : StationListReader.Property(document.RootElement, "crossfade");
        Crossfade = crossfade.ValueKind != JsonValueKind.False;
    }

    // The station playing fades into the next one.
    public bool Crossfade { get; private set; }

    // When it can't be saved, the setting is as it was, and it throws SaveFailedException.
    public void SetCrossfade(bool on)
    {
        var old = Crossfade;
        Crossfade = on;
        var content = Write();
        try
        {
            _folder.WriteAtomically(FileName, content);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Crossfade = old;
            throw new SaveFailedException(e);
        }
    }

    // Null when there's no file, or one that can't be opened or isn't a JSON object.
    private JsonDocument? Read()
    {
        try
        {
            using var json = _folder.OpenRead(FileName);
            if (json is null)
                return null;
            var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
                return document;
            document.Dispose();
            return null;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private byte[] Write()
    {
        using var buffer = new MemoryStream();
        var options = new JsonWriterOptions { Indented = true };
        using (var writer = new Utf8JsonWriter(buffer, options))
        {
            writer.WriteStartObject();
            writer.WriteBoolean("crossfade", Crossfade);
            writer.WriteEndObject();
        }
        return buffer.ToArray();
    }
}
