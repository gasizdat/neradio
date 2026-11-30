namespace Neradio.UI;

// The size a picked picture is kept at: at most 512 px on its longer side, never scaled up. That's
// the Android media controls' logo size, so the notification shows the picture as it's kept. A
// picture shows only from 48 px on each side, so one that has them keeps them, and its longer side
// can then be more than 512 px.
public static class PictureSize
{
    private const int Longest = 512;
    private const int Shortest = 48;

    // Each side rounded to the nearest pixel, and at least 1.
    public static (int Width, int Height) Scaled(int width, int height)
    {
        var longer = Math.Max(width, height);
        if (longer <= Longest)
            return (width, height);
        var shorter = Math.Min(width, height);
        var shown = shorter >= Shortest ? (double)Shortest / shorter : 0;
        var scale = Math.Max((double)Longest / longer, shown);
        return (Side(width, scale), Side(height, scale));
    }

    private static int Side(int length, double scale)
    {
        var rounded = (int)Math.Round(length * scale);
        return Math.Max(1, rounded);
    }
}
