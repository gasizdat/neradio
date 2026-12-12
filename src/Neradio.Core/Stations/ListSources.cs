using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace Neradio.Core.Stations;

public enum ListResult
{
    Added,
    NotAList,
    NoStations,
    TooLarge,
    AlreadyThere,
    NotAWebAddress,
    NotDownloaded,
    NotRead,
    NotSaved,
}

// One of the user's lists in lists.json. File names its copy under lists/.
public sealed record ListEntry(Guid Id, string Name, Uri? Url, string File, string? ETag, DateTimeOffset? Checked)
{
    // The name a group made from the list gets.
    public string GroupName =>
        Name.EndsWith(".json.gz", StringComparison.OrdinalIgnoreCase) ? Name[..^".json.gz".Length]
        : Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? Name[..^".json".Length]
        : Name;
}

// A list read and copied, not yet added: UserLibrary adds it, or ListSources discards it.
public sealed record PreparedList(string Name, Uri? Url, string? ETag, string File, Station[] Stations, byte[] Hash);

// Either a prepared list, or why there's none.
public sealed record ListPreparation(ListResult Result, PreparedList? List);

// Added, with the entry and the counts of new and known stations, or already there.
public sealed record ListAdded(ListResult Result, ListEntry? Entry, int New, int Known);

// The lists the user added: lists.json, the copies under lists/, reading and fetching a list. The index
// changes only on the UI's thread; reading, downloading and writing a new copy run off it, and change
// nothing anyone else reads. It knows nothing of UserLibrary, which adds and removes the lists.
public sealed class ListSources
{
    private const string IndexName = "lists.json";
    // An index set aside is lists.<UTC time>.json.
    private const string SetAsidePrefix = "lists.";
    private const string SetAsideSuffix = ".json";
    private const string Copies = "lists";
    private const int SupportedVersion = 1;

    private readonly IUserDataFolder _folder;
    private readonly TimeProvider _time;
    private readonly ConditionalDownload _download;
    private readonly List<ListEntry> _entries = [];
    // Of each list whose copy was read this start, or added since: what "already there" compares.
    private readonly Dictionary<Guid, byte[]> _hashes = [];

    public ListSources(HttpClient http, IUserDataFolder folder, TimeProvider time)
    {
        _folder = folder;
        _time = time;
        _download = new ConditionalDownload(http, time);
    }

    // In the order they were added. None until LoadAsync has completed.
    public IEnumerable<ListEntry> Entries => _entries;

    // Once, at start: the lists whose copies the reader accepts, in index order, each with its
    // stations. A list whose copy can't be read is skipped for this start, and kept.
    public async Task<(ListEntry Entry, Station[] Stations)[]> LoadAsync()
    {
        var entries = ReadIndex();
        _entries.AddRange(entries);
        if (entries.Length == 0)
            return [];
        // On the thread pool: the copies are read and parsed without an await, and the first caller may
        // be the UI's thread.
        return await Task.Run(() => ReadCopiesAsync(entries)).ConfigureAwait(false);
    }

    // A stream whose read fails throws IOException, which is a file that can't be read.
    public async Task<ListPreparation> PrepareFileAsync(string fileName, Stream stream)
    {
        byte[]? bytes;
        try
        {
            bytes = await ListContent.ReadCappedAsync(stream, CancellationToken.None).ConfigureAwait(false);
        }
        catch (IOException)
        {
            return new ListPreparation(ListResult.NotRead, null);
        }
        if (bytes is null)
            return new ListPreparation(ListResult.TooLarge, null);
        var name = Path.GetFileName(fileName);
        return await PrepareAsync(name, null, null, bytes).ConfigureAwait(false);
    }

    public async Task<ListPreparation> PrepareUrlAsync(string text)
    {
        var trimmed = text.Trim();
        var isAbsolute = Uri.TryCreate(trimmed, UriKind.Absolute, out var url);
        if (!isAbsolute || url!.Scheme is not ("http" or "https"))
            return new ListPreparation(ListResult.NotAWebAddress, null);
        var (outcome, body, etag) = await _download.GetAsync(url, null, isCapped: true, CancellationToken.None).ConfigureAwait(false);
        switch (outcome)
        {
            case DownloadOutcome.Changed:
                var name = NameOf(url);
                return await PrepareAsync(name, url, etag, body).ConfigureAwait(false);
            case DownloadOutcome.TooLarge:
                return new ListPreparation(ListResult.TooLarge, null);
            default:
                return new ListPreparation(ListResult.NotDownloaded, null);
        }
    }

    // The same web address, by the stream URLs' rules, or bytes equal to a list's copy.
    public bool IsAlreadyThere(PreparedList list)
    {
        var url = list.Url is null ? null : StreamUrl.Normalize(list.Url);
        var isSameUrl = url is not null
            && _entries.Any(entry => entry.Url is not null && StreamUrl.Normalize(entry.Url) == url);
        return isSameUrl || _hashes.Values.Any(hash => hash.AsSpan().SequenceEqual(list.Hash));
    }

    // Writes the index with the list last. An index that can't be written deletes the copy, and
    // throws SaveFailedException.
    public ListEntry Add(PreparedList list)
    {
        DateTimeOffset? checkedAt = list.Url is null ? null : _time.GetUtcNow();
        var entry = new ListEntry(Guid.NewGuid(), list.Name, list.Url, list.File, list.ETag, checkedAt);
        _entries.Add(entry);
        try
        {
            WriteIndex();
        }
        catch (SaveFailedException)
        {
            _entries.Remove(entry);
            DeleteCopy(list.File);
            throw;
        }
        _hashes[entry.Id] = list.Hash;
        return entry;
    }

    public void Discard(PreparedList list) => DeleteCopy(list.File);

    // Writes the index without the list, then deletes its copy. An index that can't be written keeps
    // the list, and throws SaveFailedException.
    public void Remove(ListEntry entry)
    {
        var index = _entries.IndexOf(entry);
        _entries.RemoveAt(index);
        try
        {
            WriteIndex();
        }
        catch (SaveFailedException)
        {
            _entries.Insert(index, entry);
            throw;
        }
        _hashes.Remove(entry.Id);
        DeleteCopy(entry.File);
    }

    // A file's name, or the last part of a web address's path, or its host when the path has none.
    internal static string NameOf(Uri url)
    {
        var segment = url.AbsolutePath
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .LastOrDefault();
        return segment is null ? url.Host : Uri.UnescapeDataString(segment);
    }

    private async Task<(ListEntry Entry, Station[] Stations)[]> ReadCopiesAsync(ListEntry[] entries)
    {
        var read = new List<(ListEntry, Station[])>();
        foreach (var entry in entries)
        {
            var copy = ReadCopy(entry.File);
            if (copy is null)
                continue;
            var (reading, stations) = await ListContent.ReadAsync(copy).ConfigureAwait(false);
            if (reading != ListReading.Read)
                continue;
            _hashes[entry.Id] = SHA256.HashData(copy);
            read.Add((entry, stations));
        }
        return read.ToArray();
    }

    private async Task<ListPreparation> PrepareAsync(string name, Uri? url, string? etag, byte[] bytes)
    {
        var (reading, stations) = await ListContent.ReadAsync(bytes).ConfigureAwait(false);
        switch (reading)
        {
            case ListReading.NotAList:
                return new ListPreparation(ListResult.NotAList, null);
            case ListReading.TooLarge:
                return new ListPreparation(ListResult.TooLarge, null);
        }
        if (stations.Length == 0)
            return new ListPreparation(ListResult.NoStations, null);

        var file = StoreCopy(bytes);
        if (file is null)
            return new ListPreparation(ListResult.NotSaved, null);
        var hash = SHA256.HashData(bytes);
        var list = new PreparedList(name, url, etag, file, stations, hash);
        return new ListPreparation(ListResult.Added, list);
    }

    // Under a new name no entry has. Null when it can't be written.
    private string? StoreCopy(byte[] bytes)
    {
        var file = Guid.NewGuid().ToString("N");
        try
        {
            _folder.WriteAtomically($"{Copies}/{file}", bytes);
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
            return null;
        }
        return file;
    }

    // Null when it's gone or can't be read.
    private byte[]? ReadCopy(string file)
    {
        try
        {
            using var stream = _folder.OpenRead($"{Copies}/{file}");
            if (stream is null)
                return null;
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
            return null;
        }
    }

    // One that can't be deleted is left to the next start's sweep.
    private void DeleteCopy(string file)
    {
        try
        {
            _folder.Delete($"{Copies}/{file}");
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
        }
    }

    // None when there's no index, and when it's set aside.
    private ListEntry[] ReadIndex()
    {
        ListEntry[]? entries;
        using (var json = _folder.OpenRead(IndexName))
        {
            if (json is null)
            {
                Sweep([]);
                return [];
            }
            entries = TryReadIndex(json);
        }

        if (entries is null)
        {
            var stamp = _time.GetUtcNow().ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);
            _folder.Rename(IndexName, $"{SetAsidePrefix}{stamp}{SetAsideSuffix}");
            return [];
        }
        Sweep(entries);
        return entries;
    }

    // Copies left by a crash between a copy's write and the index's. Only while no index is set aside:
    // its copies stay, so restoring it brings its lists back.
    private void Sweep(ListEntry[] entries)
    {
        var isAnySetAside = _folder
            .List("")
            .Any(name => name != IndexName
                && name.StartsWith(SetAsidePrefix, StringComparison.Ordinal)
                && name.EndsWith(SetAsideSuffix, StringComparison.Ordinal));
        if (isAnySetAside)
            return;
        var named = entries
            .Select(entry => entry.File)
            .ToHashSet(StringComparer.Ordinal);
        var unnamed = _folder
            .List(Copies)
            .Where(file => !named.Contains(file));
        foreach (var file in unnamed)
            DeleteCopy(file);
    }

    // Null when the index is rejected as a whole. One bad entry is skipped.
    private static ListEntry[]? TryReadIndex(Stream json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;
            var version = StationListReader.Property(root, "version");
            if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) || number != SupportedVersion)
                return null;
            var lists = StationListReader.Property(root, "lists");
            if (lists.ValueKind != JsonValueKind.Array)
                return null;
            var ids = new HashSet<Guid>();
            return lists
                .EnumerateArray()
                .Select(ReadEntry)
                .OfType<ListEntry>()
                .Where(entry => ids.Add(entry.Id))
                .ToArray();
        }
    }

    private static ListEntry? ReadEntry(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return null;
        var idValue = StationListReader.Property(element, "id");
        var idText = StationListReader.ReadString(idValue);
        var nameValue = StationListReader.Property(element, "name");
        var name = StationListReader.ReadString(nameValue);
        var fileValue = StationListReader.Property(element, "file");
        var file = StationListReader.ReadString(fileValue);
        // A hand-edited file can't point outside lists/.
        if (!Guid.TryParseExact(idText, "D", out var id)
            || string.IsNullOrEmpty(name)
            || string.IsNullOrEmpty(file) || file is "." or ".." || Path.GetFileName(file) != file)
            return null;

        var urlValue = StationListReader.Property(element, "url");
        var urlText = StationListReader.ReadString(urlValue);
        var url = Uri.TryCreate(urlText, UriKind.Absolute, out var parsed) && parsed.Scheme is "http" or "https" ? parsed : null;
        var etagValue = StationListReader.Property(element, "etag");
        var etag = StationListReader.ReadString(etagValue);
        var checkedValue = StationListReader.Property(element, "checked");
        DateTimeOffset? checkedAt = checkedValue.ValueKind == JsonValueKind.String && checkedValue.TryGetDateTimeOffset(out var at) ? at : null;
        return new ListEntry(id, name, url, file, etag, checkedAt);
    }

    // Throws SaveFailedException when it can't be written.
    private void WriteIndex()
    {
        using var buffer = new MemoryStream();
        var options = new JsonWriterOptions { Indented = true };
        using (var writer = new Utf8JsonWriter(buffer, options))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", SupportedVersion);
            writer.WriteStartArray("lists");
            foreach (var entry in _entries)
            {
                writer.WriteStartObject();
                writer.WriteString("id", entry.Id);
                writer.WriteString("name", entry.Name);
                if (entry.Url is { } url)
                    writer.WriteString("url", url.AbsoluteUri);
                if (entry.ETag is { } etag)
                    writer.WriteString("etag", etag);
                if (entry.Checked is { } checkedAt)
                    writer.WriteString("checked", checkedAt);
                writer.WriteString("file", entry.File);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        var content = buffer.ToArray();
        try
        {
            _folder.WriteAtomically(IndexName, content);
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
            throw new SaveFailedException(e);
        }
    }

    // What a full or read-only disk throws, or a file another app holds.
    private static bool IsDiskFailure(Exception e) => e is IOException or UnauthorizedAccessException;
}
