using System.IO.Compression;
using System.Text;

namespace Neradio.Core.Tests.Stations;

internal static class Gzip
{
    public static byte[] Pack(string text)
    {
        using var packed = new MemoryStream();
        using (var gzip = new GZipStream(packed, CompressionMode.Compress))
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            gzip.Write(bytes);
        }
        return packed.ToArray();
    }
}
