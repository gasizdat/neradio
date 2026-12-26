using System.IO.Compression;
using System.Text;
using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

public sealed class ListContentTests
{
    private const string Kitchen = """
        {"version": 1, "stations": [
          {"name": "One", "streams": ["https://a.example/live"]},
          {"name": "Two", "streams": ["https://b.example/live"]},
          {"name": "Three", "streams": ["https://c.example/live"]}]}
        """;

    [Fact]
    public async Task PlainList()
    {
        var bytes = Encoding.UTF8.GetBytes(Kitchen);

        var (reading, stations) = await ListContent.ReadAsync(bytes, 1252);

        Assert.Equal(ListReading.Read, reading);
        Assert.Equal(["One", "Two", "Three"], stations.Select(station => station.Name));
    }

    [Fact]
    public async Task GzippedList()
    {
        var bytes = Gzip.Pack(Kitchen);

        var (reading, stations) = await ListContent.ReadAsync(bytes, 1252);

        Assert.Equal(ListReading.Read, reading);
        Assert.Equal(3, stations.Length);
    }

    // Both reach the JSON reader, not the playlist one.
    [Theory]
    [InlineData("\uFEFF")]
    [InlineData("\r\n\r\n")]
    public async Task JsonListAfterAByteOrderMarkOrABlankLine(string start)
    {
        var bytes = Encoding.UTF8.GetBytes(start + Kitchen);

        var (reading, stations) = await ListContent.ReadAsync(bytes, 1252);

        Assert.Equal(ListReading.Read, reading);
        Assert.Equal(["One", "Two", "Three"], stations.Select(station => station.Name));
    }

    [Fact]
    public async Task GzippedPlaylist()
    {
        var bytes = Gzip.Pack("#EXTM3U\n#EXTINF:-1,Jazz Lounge\nhttps://a.example/live");

        var (reading, stations) = await ListContent.ReadAsync(bytes, 1252);

        Assert.Equal(ListReading.Read, reading);
        Assert.Equal("Jazz Lounge", Assert.Single(stations).Name);
    }

    // A PNG's header, and gzip's first two bytes before data that isn't gzip.
    [Theory]
    [InlineData(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, 0, 0, 0, 0x0d })]
    [InlineData(new byte[] { 0x1f, 0x8b, 0xff, 0xff, 0xff, 0xff })]
    public async Task FileThatIsntAList(byte[] bytes)
    {
        var (reading, stations) = await ListContent.ReadAsync(bytes, 1252);

        Assert.Equal(ListReading.NotAList, reading);
        Assert.Empty(stations);
    }

    [Fact]
    public async Task HugeFile()
    {
        var file = new EndlessStream();

        var bytes = await ListContent.ReadCappedAsync(file, CancellationToken.None);

        Assert.Null(bytes);
        Assert.InRange(file.Served, ListContent.MaxSize, ListContent.MaxSize + 81920);
    }

    [Fact]
    public async Task FileOfExactlyTheCapIsRead()
    {
        var file = new EndlessStream(ListContent.MaxSize);

        var bytes = await ListContent.ReadCappedAsync(file, CancellationToken.None);

        Assert.Equal(ListContent.MaxSize, bytes!.Length);
    }

    // The start of a valid list, so only the cap can turn it away.
    [Fact]
    public async Task GzipThatUnpacksPastTheCapIsTooLarge()
    {
        var bytes = PackedList(ListContent.MaxSize + 1024 * 1024);

        var (reading, stations) = await ListContent.ReadAsync(bytes, 1252);

        Assert.Equal(ListReading.TooLarge, reading);
        Assert.Empty(stations);
    }

    private static byte[] PackedList(int spaces)
    {
        using var packed = new MemoryStream();
        using (var gzip = new GZipStream(packed, CompressionLevel.Fastest))
        {
            var start = Encoding.UTF8.GetBytes("""{"version": 1, "stations": [""");
            gzip.Write(start);
            var blanks = new byte[1024 * 1024];
            Array.Fill(blanks, (byte)' ');
            for (var written = 0; written < spaces; written += blanks.Length)
                gzip.Write(blanks);
            var end = Encoding.UTF8.GetBytes("]}");
            gzip.Write(end);
        }
        return packed.ToArray();
    }

    // Serves spaces up to its length, and counts what it served.
    private sealed class EndlessStream(long length = long.MaxValue) : Stream
    {
        public long Served { get; private set; }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var left = length - Served;
            var served = (int)Math.Min(count, left);
            Array.Fill(buffer, (byte)' ', offset, served);
            Served += served;
            return served;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
