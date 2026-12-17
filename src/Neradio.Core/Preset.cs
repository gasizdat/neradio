using System.Text.Json;

namespace Neradio.Core;

// The equalizer's gains, in dB, for its 10 bands from 31 Hz up, from −12 to +12. Settings and stations
// hold them as arrays that are never changed, only replaced.
public sealed record Preset(string Name, float[] Bands)
{
    public const float MaxGain = 12;
    private const int BandCount = 10;

    public static Preset Flat { get; } = new("Flat", new float[BandCount]);

    public static Preset[] BuiltIn { get; } =
    [
        Flat,
        new("Bass", [6, 5, 4, 2, 0, 0, 0, 0, 0, 0]),
        new("Treble", [0, 0, 0, 0, 0, 0, 2, 4, 5, 6]),
        new("Vocal", [-2, -2, -1, 1, 3, 3, 2, 1, 0, -1]),
        new("Rock", [4, 3, 2, -1, -2, -1, 1, 3, 4, 4]),
        new("Pop", [-1, 1, 2, 3, 2, 0, -1, -1, 1, 1]),
        new("Jazz", [3, 2, 1, 2, -1, -1, 0, 1, 2, 3]),
        new("Classical", [4, 3, 2, 1, 0, 0, 0, 1, 2, 3]),
        new("Electronic", [5, 4, 1, 0, -2, 1, 0, 1, 4, 5]),
    ];

    // Null unless it's an array of 10 numbers. A gain past ±12 is clamped.
    internal static float[]? ReadBands(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != BandCount)
            return null;
        var bands = new float[BandCount];
        foreach (var (band, gain) in value.EnumerateArray().Index())
        {
            if (gain.ValueKind != JsonValueKind.Number || !gain.TryGetDouble(out var decibels))
                return null;
            bands[band] = (float)Math.Clamp(decibels, -MaxGain, MaxGain);
        }
        return bands;
    }

    internal static void WriteBands(Utf8JsonWriter writer, string name, float[] bands)
    {
        writer.WriteStartArray(name);
        foreach (var gain in bands)
            writer.WriteNumberValue(gain);
        writer.WriteEndArray();
    }
}
