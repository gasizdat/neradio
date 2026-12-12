#if WINDOWS
using System.Runtime.InteropServices;
#endif

namespace Neradio.App;

// A picked file's stream, whose failures come as IOException, as the screens take them: a cloud file
// that can't be read offline, say.
internal sealed class ListFileStream(Stream inner) : Stream
{
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    // On Android, a document's provider throws its own runtime exceptions too, as a provider that
    // doesn't delete does.
    public static bool IsPlatformFailure(Exception e) =>
#if WINDOWS
        e is COMException or UnauthorizedAccessException;
#else
        e is Java.Lang.Exception;
#endif

    public override int Read(byte[] buffer, int offset, int count)
    {
        try
        {
            return inner.Read(buffer, offset, count);
        }
        catch (Exception e) when (IsPlatformFailure(e))
        {
            throw new IOException(e.Message, e);
        }
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        try
        {
            return await inner.ReadAsync(buffer, cancellationToken);
        }
        catch (Exception e) when (IsPlatformFailure(e))
        {
            throw new IOException(e.Message, e);
        }
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            inner.Dispose();
        base.Dispose(disposing);
    }
}
