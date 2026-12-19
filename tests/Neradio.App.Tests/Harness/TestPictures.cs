using System.Buffers.Binary;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Neradio.App.Tests.Harness;

// Pictures for the pickers and the logos, made by Windows' own codecs. As shown, each is red in its
// top half and blue in the bottom one, so a picture stored on its side shows. The WebP and the framed
// one are neither.
internal static class TestPictures
{
    public static byte[] Png(int width, int height, bool transparent = false) =>
        Encode(BitmapEncoder.PngEncoderId, width, height, transparent, orientation: 1);

    // A camera's portrait photo: stored landscape, with the EXIF orientation that turns it upright.
    public static byte[] PortraitJpeg(int width, int height) =>
        Encode(BitmapEncoder.JpegEncoderId, height, width, transparent: false, orientation: 6);

    public static byte[] Jpeg(int width, int height) =>
        Encode(BitmapEncoder.JpegEncoderId, width, height, transparent: false, orientation: 1);

    // Red along the edges, as wide as a quarter of the shorter side, and blue inside, so a picture
    // cropped on any side shows no red there.
    public static byte[] Framed(int width, int height)
    {
        var band = Math.Min(width, height) / 4;
        var pixels = new byte[width * height * 4];
        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var isBand = column < band || column >= width - band || row < band || row >= height - band;
                var at = (row * width + column) * 4;
                pixels[at] = isBand ? (byte)0 : (byte)255;
                pixels[at + 2] = isBand ? (byte)255 : (byte)0;
                pixels[at + 3] = 255;
            }
        }
        return Write(BitmapEncoder.PngEncoderId, width, height, pixels, orientation: 1);
    }

    // A lossless WebP, all red, written here as Windows has no WebP encoder. Each of its prefix codes
    // has a single symbol, so its pixels take no bits.
    public static byte[] Webp(int width, int height)
    {
        var fields = new List<(int Value, int Bits)>
        {
            (width - 1, 14),
            (height - 1, 14),
            // No alpha, version 0, no transform, no colour cache, one group of prefix codes.
            (0, 1),
            (0, 3),
            (0, 1),
            (0, 1),
            (0, 1),
        };
        // Green, red, blue and alpha, each a symbol of 8 bits, then the distance's, of 1 bit.
        foreach (var symbol in new[] { 0, 255, 0, 255 })
            fields.AddRange([(1, 1), (0, 1), (1, 1), (symbol, 8)]);
        fields.AddRange([(1, 1), (0, 1), (0, 1), (0, 1)]);
        var bits = fields.SelectMany(field => Enumerable.Range(0, field.Bits).Select(at => (field.Value >> at) & 1)).ToArray();
        var image = new byte[1 + (bits.Length + 7) / 8];
        image[0] = 0x2f;
        for (var at = 0; at < bits.Length; at++)
            image[1 + at / 8] |= (byte)(bits[at] << (at % 8));
        var padded = image.Length + image.Length % 2;
        var file = new byte[20 + padded];
        Encoding.ASCII.GetBytes("RIFF").CopyTo(file, 0);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(4), 12 + padded);
        Encoding.ASCII.GetBytes("WEBPVP8L").CopyTo(file, 8);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(16), image.Length);
        image.CopyTo(file, 20);
        return file;
    }

    public static (int Width, int Height) SizeOf(byte[] picture)
    {
        var decoder = Decoder(picture);
        return ((int)decoder.OrientedPixelWidth, (int)decoder.OrientedPixelHeight);
    }

    // The colour at a share of the width and height, as BGRA.
    public static byte[] PixelAt(byte[] picture, double x, double y)
    {
        var decoder = Decoder(picture);
        var data = Wait(decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, new BitmapTransform(), ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage));
        var pixels = data.DetachPixelData();
        var width = (int)decoder.OrientedPixelWidth;
        var height = (int)decoder.OrientedPixelHeight;
        var column = (int)(x * (width - 1));
        var row = (int)(y * (height - 1));
        var at = (row * width + column) * 4;
        return pixels[at..(at + 4)];
    }

    private static BitmapDecoder Decoder(byte[] picture)
    {
        var stream = new InMemoryRandomAccessStream();
        Wait(stream.WriteAsync(picture.AsBuffer()));
        stream.Seek(0);
        return Wait(BitmapDecoder.CreateAsync(stream));
    }

    // The pixels as stored: for orientation 6, Windows turns them a quarter clockwise to show them,
    // so the top half as shown is the left half as stored.
    private static byte[] Encode(Guid encoderId, int width, int height, bool transparent, ushort orientation)
    {
        var pixels = new byte[width * height * 4];
        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var isTop = orientation == 6 ? column < width / 2 : row < height / 2;
                var at = (row * width + column) * 4;
                pixels[at] = isTop ? (byte)0 : (byte)255;
                pixels[at + 1] = 0;
                pixels[at + 2] = isTop ? (byte)255 : (byte)0;
                pixels[at + 3] = transparent && column < width / 4 ? (byte)0 : (byte)255;
            }
        }
        return Write(encoderId, width, height, pixels, orientation);
    }

    private static byte[] Write(Guid encoderId, int width, int height, byte[] pixels, ushort orientation)
    {
        var stream = new InMemoryRandomAccessStream();
        var encoder = Wait(BitmapEncoder.CreateAsync(encoderId, stream));
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, (uint)width, (uint)height, 96, 96, pixels);
        if (orientation != 1)
        {
            var value = new BitmapTypedValue(orientation, PropertyType.UInt16);
            KeyValuePair<string, BitmapTypedValue>[] properties = [new("System.Photo.Orientation", value)];
            Wait(encoder.BitmapProperties.SetPropertiesAsync(properties));
        }
        Wait(encoder.FlushAsync());
        var bytes = new byte[stream.Size];
        stream.Seek(0);
        Wait(stream.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None));
        return bytes;
    }

    private static T Wait<T>(IAsyncOperation<T> operation) => operation.AsTask().GetAwaiter().GetResult();

    private static void Wait(IAsyncAction action) => action.AsTask().GetAwaiter().GetResult();

    private static void Wait<T>(IAsyncOperationWithProgress<T, uint> operation) => operation.AsTask().GetAwaiter().GetResult();
}
