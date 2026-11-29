namespace Neradio.UI;

// The system's picker for pictures. The app implements it, as picking and scaling are the platform's.
public interface IPicturePicker
{
    // The picture as PNG, scaled down to PictureSize.Scaled; null when the user cancels. Throws
    // InvalidDataException for a file that can't be read, as a cloud photo while offline, or that
    // isn't a picture it can read.
    Task<byte[]?> PickAsync();
}
