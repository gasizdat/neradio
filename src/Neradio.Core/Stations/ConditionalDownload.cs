using System.Net;

namespace Neradio.Core.Stations;

internal enum DownloadOutcome
{
    Changed,
    Unchanged,
    TooLarge,
    NoAnswer,
}

// One GET, asking with an ETag when there is one, ended after 60 seconds.
internal sealed class ConditionalDownload(HttpClient http, TimeProvider time)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    // The body when it changed, with its ETag. A capped body is counted as it arrives, so a larger
    // one stops at ListContent's cap and ends as too large, never as no answer.
    public async Task<(DownloadOutcome Outcome, byte[] Body, string? ETag)> GetAsync(Uri url, string? etag, bool isCapped, CancellationToken cancellation)
    {
        using var timeout = new CancellationTokenSource(Timeout, time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation, timeout.Token);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (etag is not null)
            request.Headers.TryAddWithoutValidation("If-None-Match", etag);
        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token).ConfigureAwait(false);
            switch (response.StatusCode)
            {
                case HttpStatusCode.NotModified:
                    return (DownloadOutcome.Unchanged, [], etag);
                case HttpStatusCode.OK:
                    var body = await ReadAsync(response.Content, isCapped, linked.Token).ConfigureAwait(false);
                    if (body is null)
                        return (DownloadOutcome.TooLarge, [], null);
                    var newTag = response.Headers.ETag?.ToString();
                    return (DownloadOutcome.Changed, body, newTag);
                default:
                    return (DownloadOutcome.NoAnswer, [], null);
            }
        }
        // Offline, a dropped connection, the timeout, or the app's own cancellation.
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException)
        {
            return (DownloadOutcome.NoAnswer, [], null);
        }
    }

    private static async Task<byte[]?> ReadAsync(HttpContent content, bool isCapped, CancellationToken cancellation)
    {
        if (!isCapped)
            return await content.ReadAsByteArrayAsync(cancellation).ConfigureAwait(false);
        await using var body = await content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
        return await ListContent.ReadCappedAsync(body, cancellation).ConfigureAwait(false);
    }
}
