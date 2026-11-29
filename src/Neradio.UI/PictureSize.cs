namespace Neradio.UI;

// The size a picked picture is kept at: at most 512 px on its longer side, never scaled up. That's
// the Android media controls' logo size, so the notification shows the picture as it's kept.
public static class PictureSize
{
    private const int Longest = 512;

    // Each side rounded to the nearest pixel, and at least 1.
    public static (int Width, int Height) Scaled(int width, int height)
    {
        var longer = Math.Max(width, height);
        if (longer <= Longest)
            return (width, height);
        var scale = (double)Longest / longer;
        var scaledWidth = Math.Max(1, (int)Math.Round(width * scale));
        var scaledHeight = Math.Max(1, (int)Math.Round(height * scale));
        return (scaledWidth, scaledHeight);
    }
}
