using System.Text.Json;
using Neradio.Core.Stations;
using static Neradio.Core.Stations.StationListReader;

namespace Neradio.Core;

// The user's settings, in settings.json beside library.json: an object of named values, without a
// version. A value that's missing or mistyped takes its default, and an unknown one is ignored. A file
// that can't be read gives every setting its default, until the next change replaces it.
public sealed class Settings
{
    private const string FileName = "settings.json";

    // Not lowered, Half, A fifth and Silent.
    public static readonly float[] PromptVolumes = [1, 0.5f, 0.2f, 0];

    private readonly IUserDataFolder _folder;

    // Read once, as the container builds Player at start-up, so playing never reads the disk.
    public Settings(IUserDataFolder folder)
    {
        _folder = folder;
        using var document = Read();
        var root = document?.RootElement ?? default;
        var crossfade = Value(root, "crossfade");
        Crossfade = crossfade.ValueKind != JsonValueKind.False;
        var equalizer = Value(root, "equalizer");
        Equalizer = Preset.ReadBands(equalizer) ?? Preset.Flat.Bands;
        var presets = Value(root, "presets");
        Presets = ReadPresets(presets);
        var promptVolume = Value(root, "promptVolume");
        PromptVolume = ReadPromptVolume(promptVolume);
    }

    // The station playing fades into the next one.
    public bool Crossfade { get; private set; }

    // The global setting's bands, for every station with no setting of its own.
    public float[] Equalizer { get; private set; }

    // The user's own presets, in the order they were saved.
    public Preset[] Presets { get; private set; }

    // The station's volume while another app's short prompt plays: one of PromptVolumes.
    public float PromptVolume { get; private set; }

    // When it can't be saved, the setting is as it was, and it throws SaveFailedException. So do the
    // other changes.
    public void SetCrossfade(bool on)
    {
        var old = Crossfade;
        Crossfade = on;
        Save(() => Crossfade = old);
    }

    public void SetEqualizer(float[] bands)
    {
        var old = Equalizer;
        Equalizer = bands;
        Save(() => Equalizer = old);
    }

    public void SetPromptVolume(float volume)
    {
        var old = PromptVolume;
        PromptVolume = volume;
        Save(() => PromptVolume = old);
    }

    // Null when the trimmed name is empty, or another preset's, built in or the user's, ignoring case.
    public Preset? AddPreset(string name, float[] bands)
    {
        var trimmed = name.Trim();
        if (!IsFree(trimmed, Presets, null))
            return null;
        var old = Presets;
        var preset = new Preset(trimmed, bands);
        Presets = [.. old, preset];
        Save(() => Presets = old);
        return preset;
    }

    // False, and the name kept, on a name AddPreset refuses. A built-in preset can't be renamed.
    public bool RenamePreset(Preset preset, string name)
    {
        var trimmed = name.Trim();
        if (!Presets.Contains(preset) || !IsFree(trimmed, Presets, preset))
            return false;
        var old = Presets;
        Presets = old
            .Select(kept => kept == preset ? preset with { Name = trimmed } : kept)
            .ToArray();
        Save(() => Presets = old);
        return true;
    }

    // A built-in preset can't be deleted.
    public void DeletePreset(Preset preset)
    {
        if (!Presets.Contains(preset))
            return;
        var old = Presets;
        Presets = old.Where(kept => kept != preset).ToArray();
        Save(() => Presets = old);
    }

    // The preset, built in or the user's, whose bands these are; null for Custom.
    public Preset? PresetOf(float[] bands) =>
        Preset.BuiltIn
            .Concat(Presets)
            .FirstOrDefault(preset => preset.Bands.SequenceEqual(bands));

    public string NameOf(float[] bands) => PresetOf(bands)?.Name ?? "Custom";

    // The preset itself, being renamed, doesn't take the name.
    private static bool IsFree(string name, Preset[] presets, Preset? renamed) =>
        name.Length > 0
        && !Preset.BuiltIn
            .Concat(presets)
            .Any(preset => preset != renamed && string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase));

    private static JsonElement Value(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object ? Property(root, name) : default;

    // One without a free name or with bands that can't be read is skipped.
    private static Preset[] ReadPresets(JsonElement value)
    {
        Preset[] presets = [];
        foreach (var entry in ReadArray(value))
        {
            if (entry.ValueKind != JsonValueKind.Object)
                continue;
            var nameValue = Property(entry, "name");
            var name = ReadString(nameValue)?.Trim() ?? "";
            var bandsValue = Property(entry, "bands");
            var bands = Preset.ReadBands(bandsValue);
            if (bands is not null && IsFree(name, presets, null))
                presets = [.. presets, new Preset(name, bands)];
        }
        return presets;
    }

    // A fifth, unless it's one of PromptVolumes.
    private static float ReadPromptVolume(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number
        && value.TryGetSingle(out var volume)
        && PromptVolumes.Contains(volume)
            ? volume
            : 0.2f;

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

    private void Save(Action undo)
    {
        var content = Write();
        try
        {
            _folder.WriteAtomically(FileName, content);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            undo();
            throw new SaveFailedException(e);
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
            Preset.WriteBands(writer, "equalizer", Equalizer);
            writer.WriteStartArray("presets");
            foreach (var preset in Presets)
            {
                writer.WriteStartObject();
                writer.WriteString("name", preset.Name);
                Preset.WriteBands(writer, "bands", preset.Bands);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteNumber("promptVolume", PromptVolume);
            writer.WriteEndObject();
        }
        return buffer.ToArray();
    }
}
