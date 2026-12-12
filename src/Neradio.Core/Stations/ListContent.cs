using System.IO.Compression;

namespace Neradio.Core.Stations;

public enum ListReading
{
    Read,
    NotAList,
    TooLarge,
}

// A list the user adds: station-list JSON, plain or gzipped, capped before and after unpacking. The
// catalog has no cap.
public static class ListContent
{
    public const int MaxSize = 32 * 1024 * 1024;

    private const int ChunkSize = 81920;

    // Null when the stream holds more than MaxSize bytes. The bytes are counted as they're read, so a
    // longer stream is read only a chunk past the cap.
    public static async Task<byte[]?> ReadCappedAsync(Stream stream, CancellationToken cancellation)
    {
        using var copy = new MemoryStream();
        var chunk = new byte[ChunkSize];
        while (true)
        {
            var read = await stream.ReadAsync(chunk, cancellation).ConfigureAwait(false);
            if (read == 0)
                return copy.ToArray();
            if (copy.Length + read > MaxSize)
                return null;
            copy.Write(chunk, 0, read);
        }
    }

    // Gzip is told by its first two bytes, not by a file's name.
    public static async Task<(ListReading Reading, Station[] Stations)> ReadAsync(byte[] bytes)
    {
        var json = bytes;
        if (bytes is [0x1f, 0x8b, ..])
        {
            using var packed = new MemoryStream(bytes);
            using var gzip = new GZipStream(packed, CompressionMode.Decompress);
            try
            {
                json = await ReadCappedAsync(gzip, CancellationToken.None).ConfigureAwait(false);
            }
            // What GZipStream throws for data that isn't gzip after all.
            catch (InvalidDataException)
            {
                return (ListReading.NotAList, []);
            }
            if (json is null)
                return (ListReading.TooLarge, []);
        }

        using var stream = new MemoryStream(json);
        return StationListReader.TryRead(stream, out var stations) ? (ListReading.Read, stations) : (ListReading.NotAList, []);
    }
}
