using System.IO.Compression;
using System.Net;
using System.Text.Json;

namespace Neradio.Core.Stations;

// Checks for a newer catalog at most once a day, asking with the ETag of the one it lists. A catalog
// the reader accepts replaces the stored one; one it rejects is dropped, and not asked for again until
// the next day. A check without a full answer changes nothing, so the next start tries again.
public sealed class CatalogUpdater(HttpClient http, IUserDataFolder folder, TimeProvider time, StationLibrary list)
{
    internal static readonly Uri CatalogUrl = new("https://github.com/gasizdat/neradio-catalog/releases/latest/download/stations.json.gz");

    private const string StateFileName = "catalog.state.json";
    private static readonly TimeSpan CheckEvery = TimeSpan.FromHours(24);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    // From the start until this start's check has ended without a new catalog, or found it wasn't due.
    // A check that stored one leaves it on: the catalog is taken in next, so Browse goes from getting
    // the catalog to listing it, without showing that it failed in between.
    public bool IsChecking { get; private set; } = true;

    // Once, when IsChecking turns false, on any thread.
    public event Action? CheckingChanged;

    // The stations of a catalog this check stored, or null. Once per start.
    public async Task<Station[]?> UpdateAsync(CancellationToken cancellation)
    {
        Station[]? stored = null;
        try
        {
            stored = await CheckAsync(cancellation).ConfigureAwait(false);
            return stored;
        }
        finally
        {
            if (stored is null)
            {
                IsChecking = false;
                CheckingChanged?.Invoke();
            }
        }
    }

    private async Task<Station[]?> CheckAsync(CancellationToken cancellation)
    {
        var (etag, checkedAt) = ReadState();
        var now = time.GetUtcNow();
        // A check time ahead of now, as after the clock was set back, counts as no check.
        var age = now - checkedAt;
        if (age >= TimeSpan.Zero && age < CheckEvery)
            return null;

        using var timeout = new CancellationTokenSource(Timeout, time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation, timeout.Token);
        // Without a stored catalog the list accepts, as when the file was deleted, a 304 would keep the
        // starter list until the next release.
        await list.GetStationsAsync().ConfigureAwait(false);
        using var request = new HttpRequestMessage(HttpMethod.Get, CatalogUrl);
        if (etag is not null && !list.IsStarterList)
            request.Headers.TryAddWithoutValidation("If-None-Match", etag);
        try
        {
            using var response = await http.SendAsync(request, linked.Token).ConfigureAwait(false);
            switch (response.StatusCode)
            {
                case HttpStatusCode.NotModified:
                    WriteState(etag, now);
                    return null;
                case HttpStatusCode.OK:
                    var body = await response.Content.ReadAsByteArrayAsync(linked.Token).ConfigureAwait(false);
                    if (!TryRead(body, out var stations))
                    {
                        WriteState(etag, now);
                        return null;
                    }
                    folder.WriteAtomically(StationLibrary.CatalogFileName, body);
                    var newTag = response.Headers.ETag?.ToString();
                    WriteState(newTag, now);
                    return stations;
                default:
                    return null;
            }
        }
        // Offline, a dropped connection, the timeout, the app's own cancellation, or a full disk.
        catch (Exception e) when (e is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            return null;
        }
    }

    private static bool TryRead(byte[] body, out Station[] stations)
    {
        using var packed = new MemoryStream(body);
        using var json = new GZipStream(packed, CompressionMode.Decompress);
        try
        {
            return StationListReader.TryRead(json, out stations);
        }
        // InvalidDataException: what GZipStream throws for a body that isn't gzip. InvalidOperationException:
        // what the reader throws for a string that isn't UTF-8.
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException)
        {
            stations = [];
            return false;
        }
    }

    // No ETag and no check when there's no file, or one that can't be read.
    private (string? ETag, DateTimeOffset Checked) ReadState()
    {
        try
        {
            using var json = folder.OpenRead(StateFileName);
            if (json is null)
                return (null, DateTimeOffset.MinValue);
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var etag = StationListReader.Property(root, "etag");
            var checkedAt = StationListReader.Property(root, "checked");
            if (!checkedAt.TryGetDateTimeOffset(out var at))
                return (null, DateTimeOffset.MinValue);
            return (StationListReader.ReadString(etag), at);
        }
        // InvalidOperationException: a value of another kind than the one read, as a root that isn't an
        // object or a time that isn't a string.
        catch (Exception e) when (e is JsonException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            return (null, DateTimeOffset.MinValue);
        }
    }

    private void WriteState(string? etag, DateTimeOffset checkedAt)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("etag", etag);
            writer.WriteString("checked", checkedAt);
            writer.WriteEndObject();
        }
        var content = buffer.ToArray();
        folder.WriteAtomically(StateFileName, content);
    }
}
