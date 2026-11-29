using System.Collections.Concurrent;
using Neradio.Core.Stations;

namespace Neradio.UI;

// The user's pictures as data: URLs, as the WebView can't load a file from the app's data folder.
// Kept until the next change, which may have replaced or deleted one.
public sealed class PictureUrls
{
    // The app writes only PNG; the others are for pictures named by hand in library.json.
    private static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        ["png"] = "image/png",
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg",
        ["gif"] = "image/gif",
        ["webp"] = "image/webp",
        ["svg"] = "image/svg+xml",
    };

    private readonly UserLibrary _library;
    private readonly ConcurrentDictionary<string, string?> _urls = new(StringComparer.Ordinal);

    public PictureUrls(UserLibrary library)
    {
        _library = library;
        library.Changed += _urls.Clear;
    }

    // A picture the user picked, before it's saved.
    public static string Png(byte[] picture) => DataUrl("image/png", picture);

    // Null for a picture that can't be read, or whose name has no extension to tell its type, which
    // leaves the initials tile showing.
    public string? Of(string picture) => _urls.GetOrAdd(picture, Read);

    private string? Read(string picture)
    {
        var extension = Path.GetExtension(picture).TrimStart('.');
        if (extension.Length == 0)
            return null;
        var bytes = _library.ReadPicture(picture);
        if (bytes is null)
            return null;
        var type = Types.GetValueOrDefault(extension) ?? $"image/{extension.ToLowerInvariant()}";
        return DataUrl(type, bytes);
    }

    private static string DataUrl(string type, byte[] bytes)
    {
        var base64 = Convert.ToBase64String(bytes);
        return $"data:{type};base64,{base64}";
    }
}
