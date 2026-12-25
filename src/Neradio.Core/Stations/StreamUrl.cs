namespace Neradio.Core.Stations;

public static class StreamUrl
{
    // Null unless it's an absolute http or https URL.
    public static Uri? Parse(string? text)
    {
        var isAbsolute = Uri.TryCreate(text, UriKind.Absolute, out var url);
        return isAbsolute && (url!.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps) ? url : null;
    }

    // Uri has already lowercased the host and dropped a port that is the default for its scheme.
    // Leaving the scheme out makes http and https compare equal.
    public static string Normalize(Uri url)
    {
        var path = url.AbsolutePath.TrimEnd('/');
        return url.Authority + path + url.Query;
    }
}
