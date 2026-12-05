using System.Collections.Concurrent;
using Neradio.Core.Stations;

namespace Neradio.UI;

// The user's pictures as data: URLs, as the WebView can't load a file from the app's data folder.
// Kept until the next change, which may have replaced or deleted one.
public sealed class PictureUrls
{
    // On the app's own origin, as BlazorWebView serves the page on Windows and Android. The app answers
    // it with a list's logo on http, which the WebView won't load on the app's https page: Android
    // blocks it, and Windows asks for it over https.
    private const string ListLogoAddress = "https://0.0.0.1/list-logo";

    // The app writes only PNG; the others are for pictures named by hand in library.json, and for a
    // list's logos on http.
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

    public static string? ListLogo(Uri? logo)
    {
        if (logo is not { Scheme: "http" })
            return logo?.ToString();
        var escaped = Uri.EscapeDataString(logo.AbsoluteUri);
        return $"{ListLogoAddress}?{escaped}";
    }

    // The list's logo that a request from the page asks the app for, or null for any other request. A
    // list can name this address itself, as an https logo, with anything after it.
    public static Uri? ListLogoAskedFor(Uri request)
    {
        if (request.GetLeftPart(UriPartial.Path) != ListLogoAddress)
            return null;
        var query = request.Query.TrimStart('?');
        var address = Uri.UnescapeDataString(query);
        return Uri.TryCreate(address, UriKind.Absolute, out var logo) && logo.Scheme == Uri.UriSchemeHttp ? logo : null;
    }

    // From its name, as the app answers the page before the logo's server does: the WebView tells a
    // picture's type from its bytes, but not an SVG's.
    public static string? ListLogoType(Uri logo)
    {
        var extension = Path.GetExtension(logo.AbsolutePath).TrimStart('.');
        return Types.GetValueOrDefault(extension);
    }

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
