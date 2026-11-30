using Android.Graphics;
using Android.Media;
using Neradio.UI;

namespace Neradio.App;

// The system's photo picker, which needs no storage permission. A camera photo can have tens of
// megapixels, so it's decoded at a reduced size: decoding it whole would run the phone out of memory.
internal sealed class PicturePicker : IPicturePicker
{
    public async Task<byte[]?> PickAsync()
    {
        // PickPhotosAsync, which replaces it, leaves the limit of one picture to each picker's own
        // screen, which may not keep to it.
#pragma warning disable CS0618
        var file = await MediaPicker.Default.PickPhotoAsync();
#pragma warning restore CS0618
        if (file is null)
            return null;
        try
        {
            // Read once, as the bounds, the pixels and the EXIF orientation are each read from the start.
            byte[] picture;
            await using (var stream = await file.OpenReadAsync())
            {
                using var copy = new MemoryStream();
                await stream.CopyToAsync(copy);
                picture = copy.ToArray();
            }
            return await Task.Run(() => Scale(picture));
        }
        catch (Exception e) when (e is IOException or Java.IO.IOException)
        {
            throw new InvalidDataException("The file can't be read.", e);
        }
    }

    // At the size worked out on the picture's sides, or null when it doesn't decode. The media
    // controls decode their logos with it too.
    public static Bitmap? Decode(byte[] picture, Func<int, int, (int Width, int Height)> size)
    {
        var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeByteArray(picture, 0, picture.Length, bounds);
        if (bounds.OutWidth <= 0 || bounds.OutHeight <= 0)
            return null;
        var (width, height) = size(bounds.OutWidth, bounds.OutHeight);

        // The largest power of two that keeps the longer side at the kept size or more.
        var longer = Math.Max(bounds.OutWidth, bounds.OutHeight);
        var kept = Math.Max(width, height);
        var sample = 1;
        while (longer / (sample * 2) >= kept)
            sample *= 2;
        var options = new BitmapFactory.Options { InSampleSize = sample };
        var decoded = BitmapFactory.DecodeByteArray(picture, 0, picture.Length, options);
        if (decoded is null)
            return null;
        // It returns its source when there's nothing to change, so the bitmaps go when collected.
        return Bitmap.CreateScaledBitmap(decoded, width, height, true);
    }

    // The size is worked out on the stored frame, before the turn, which swaps the sides.
    private static byte[] Scale(byte[] picture)
    {
        var scaled = Decode(picture, PictureSize.Scaled)
            ?? throw new InvalidDataException("The file isn't a picture Android can read.");
        var (degrees, isMirrored) = Turn(picture);
        using var matrix = new Matrix();
        matrix.PostRotate(degrees);
        if (isMirrored)
            matrix.PostScale(-1, 1);
        // It returns its source when there's nothing to change, so the bitmaps go when collected.
        var turned = Bitmap.CreateBitmap(scaled, 0, 0, scaled.Width, scaled.Height, matrix, true);
        using var png = new MemoryStream();
        turned.Compress(Bitmap.CompressFormat.Png!, 100, png);
        return png.ToArray();
    }

    // Camera photos are stored as the sensor saw them, with the turn that shows them upright in EXIF.
    // Some front cameras store them mirrored too: the mirror follows the turn.
    private static (float Degrees, bool IsMirrored) Turn(byte[] picture)
    {
        using var stream = new MemoryStream(picture);
        var exif = new ExifInterface(stream);
        var orientation = (Orientation)exif.GetAttributeInt(ExifInterface.TagOrientation, (int)Orientation.Normal);
        return orientation switch
        {
            Orientation.FlipHorizontal => (0, true),
            Orientation.Rotate180 => (180, false),
            Orientation.FlipVertical => (180, true),
            Orientation.Transpose => (90, true),
            Orientation.Rotate90 => (90, false),
            Orientation.Transverse => (270, true),
            Orientation.Rotate270 => (270, false),
            _ => (0, false),
        };
    }
}
