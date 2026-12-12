namespace Neradio.UI;

// The system's file picker and save dialog, for a station list. The app implements it, as both are the
// platform's.
public interface IListFilePicker
{
    // The picked file's name and an open stream of it; null when the user cancels. It throws IOException
    // for a file that can't be opened, and the stream for a read that fails, as a cloud file's offline.
    Task<(string Name, Stream Content)?> PickAsync();

    // Where an export goes, with the suggested name offered; null when the user cancels.
    Task<IListTarget?> ChooseTargetAsync(string suggestedName);
}

// A file the save dialog chose.
public interface IListTarget
{
    // As the file was saved, which the user or the platform may have changed from the suggested one.
    string Name { get; }

    // Whether the file is new, made by the dialog, rather than one the user chose to replace. Only a new
    // one is deleted after a write that fails.
    bool IsNew { get; }

    // The file's whole content. One that can't be written throws IOException, and leaves a file the user
    // chose to replace as it was.
    Task WriteAsync(byte[] content);

    Task DeleteAsync();
}
