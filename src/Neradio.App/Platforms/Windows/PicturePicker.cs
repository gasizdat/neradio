using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Neradio.UI;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Neradio.App;

// Windows' own decoder reads the picture and scales it as it does. It scales the stored frame before
// it turns it upright by its EXIF orientation, so the size is worked out on the stored frame's sides:
// worked out on the upright ones, a portrait photo would come out squashed.
internal sealed class PicturePicker : IPicturePicker
{
    public async Task<byte[]?> PickAsync()
    {
        // PickPhotosAsync, which replaces it, can't limit the user to one picture on Windows.
#pragma warning disable CS0618
        var file = await MediaPicker.Default.PickPhotoAsync();
#pragma warning restore CS0618
        if (file is null)
            return null;
        try
        {
            var picture = await ReadAsync(file);
            return await ToPngAsync(picture);
        }
        // A file that can't be read, as a cloud file while offline, throws IOException.
        catch (Exception e) when (e is COMException or IOException)
        {
            throw new InvalidDataException("The file isn't a picture Windows can read.", e);
        }
    }

    // At the size a picked picture is kept at. The media controls turn their logos into PNG with it
    // too, as Windows shows no WebP in them.
    public static async Task<byte[]> ToPngAsync(byte[] picture)
    {
        // Windows' decoder reads a stream of its own, which a wrapped .NET stream isn't.
        using var stream = new InMemoryRandomAccessStream();
        var buffer = picture.AsBuffer();
        await stream.WriteAsync(buffer);
        stream.Seek(0);
        var decoder = await BitmapDecoder.CreateAsync(stream);
        var (width, height) = PictureSize.Scaled((int)decoder.PixelWidth, (int)decoder.PixelHeight);
        var transform = new BitmapTransform
        {
            ScaledWidth = (uint)width,
            ScaledHeight = (uint)height,
            InterpolationMode = BitmapInterpolationMode.Fant,
        };
        var pixels = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Straight,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb);
        // A turn by 90° or 270° swaps the sides.
        var isTurned = decoder.OrientedPixelWidth != decoder.PixelWidth;
        var (shownWidth, shownHeight) = isTurned ? (height, width) : (width, height);
        var bytes = pixels.DetachPixelData();
        return await EncodeAsync(bytes, shownWidth, shownHeight);
    }

    private static async Task<byte[]> ReadAsync(FileResult file)
    {
        await using var stream = await file.OpenReadAsync();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    private static async Task<byte[]> EncodeAsync(byte[] pixels, int width, int height)
    {
        using var png = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, png);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, (uint)width, (uint)height, 96, 96, pixels);
        await encoder.FlushAsync();
        png.Seek(0);
        using var encoded = png.AsStreamForRead();
        using var copy = new MemoryStream();
        await encoded.CopyToAsync(copy);
        return copy.ToArray();
    }
}
