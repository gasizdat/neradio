using System.Text.Json;
using System.Text.Json.Serialization;

namespace Neradio.App.Tests.Harness;

// The station list each run starts the app on: two stations to switch between, and enough more to
// scroll Browse, up to Station 30, then one on a link the test slows, two whose logos are a WebP and a
// missing picture, one that answers 8 s late, one on a port nothing listens on, which the app
// reconnects to for ever, one that answers 401, and four whose logos are an SVG, a damaged SVG, an SVG
// larger than the app draws and more than the app loads. The second holds its answer back, so a switch
// to it waits, and the WebP comes 4 s late.
internal static class TestStations
{
    public const string First = "Tone One";
    public const string Second = "Tone Two";
    public const string Slow = "Slow Tone";
    public const string WebpLogo = "WebP Tone";
    public const string MissingLogo = "Lost Logo Tone";
    // Connecting for 8 s, within the 10 s the app waits for data.
    public const string Late = "Late Tone";
    public const string Refused = "Refused Tone";
    public const string Locked = "Locked Tone";
    public const string SvgLogo = "SVG Tone";
    public const string BrokenSvgLogo = "Broken Logo Tone";
    public const string LargeSvgLogo = "Large Logo Tone";
    public const string HugeLogo = "Huge Logo Tone";
    // Before the slow one.
    public const int Count = 30;

    public static object Entry(string name, string stream, string? logo, string genre) =>
        new { name, streams = new[] { stream }, logo, genres = new[] { genre }, country = "DE", bitrate = 64 };

    // A library.json with the list's stations, a renamed one, and groups of the user's, each holding
    // stations by their index in the list.
    public static byte[] Library(TestStreams streams, string? renamed, params (string Name, int[] Stations)[] groups)
    {
        using var list = JsonDocument.Parse(List(streams));
        var stations = list.RootElement
            .GetProperty("stations")
            .EnumerateArray()
            .Select(station => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(station)!)
            .ToArray();
        if (renamed is not null)
            stations[0]["userName"] = JsonSerializer.SerializeToElement(renamed);
        var userGroups = groups.Select(group => new { id = Guid.NewGuid().ToString("D"), name = group.Name, stations = group.Stations });
        return JsonSerializer.SerializeToUtf8Bytes(new { version = 1, stations, favorites = new { stations = Array.Empty<int>() }, groups = userGroups });
    }

    // A library.json whose recent stations are these entries, the latest first. No list has them.
    public static byte[] Recent(params object[] stations)
    {
        var none = Array.Empty<int>();
        var recent = Enumerable.Range(0, stations.Length);
        return JsonSerializer.SerializeToUtf8Bytes(new { version = 1, stations, favorites = new { stations = none }, groups = none, recent });
    }

    public static byte[] List(TestStreams streams)
    {
        var logo = streams.Url("/logo.png");
        object[] stations =
        [
            Entry(First, streams.Url("/tone.mp3"), logo, "ambient"),
            Entry(Second, streams.Url("/high.mp3?delay=2000"), null, "jazz"),
            .. Enumerable
                .Range(3, Count - 2)
                .Select(number => Entry($"Station {number:00}", streams.Url($"/tone.mp3?station={number}"), null, number % 2 == 0 ? "ambient" : "news")),
            Entry(Slow, streams.Url("/slow.mp3"), null, "news"),
            Entry(WebpLogo, streams.Url("/tone.mp3?station=webp"), streams.Url("/logo.webp?delay=4000"), "ambient"),
            Entry(MissingLogo, streams.Url("/tone.mp3?station=missing"), streams.Url("/missing.png"), "news"),
            Entry(Late, streams.Url("/tone.mp3?station=late&delay=8000"), null, "ambient"),
            Entry(Refused, "http://localhost:1/tone.mp3", null, "news"),
            Entry(Locked, streams.Url("/locked.mp3"), null, "ambient"),
            Entry(SvgLogo, streams.Url("/tone.mp3?station=svg"), streams.Url("/logo.svg"), "ambient"),
            Entry(BrokenSvgLogo, streams.Url("/tone.mp3?station=broken"), streams.Url("/broken.svg"), "news"),
            Entry(LargeSvgLogo, streams.Url("/tone.mp3?station=large"), streams.Url("/large.svg"), "ambient"),
            Entry(HugeLogo, streams.Url("/tone.mp3?station=huge"), streams.Url("/huge.png"), "news"),
        ];
        var options = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        return JsonSerializer.SerializeToUtf8Bytes(new { version = 1, stations }, options);
    }
}
