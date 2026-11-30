namespace Neradio.Core.Stations;

// The app's own data folder, which survives an update. Names are relative to it, with '/' between
// folders. The app's host implements it, as the folder is the platform's.
public interface IUserDataFolder
{
    // Null when there's no such file.
    Stream? OpenRead(string name);

    // The file has either its old content or the new one, even if the write is cut off. A write that
    // fails leaves no partial file.
    void WriteAtomically(string name, byte[] content);

    void Delete(string name);

    void Rename(string name, string newName);

    // The names of the files in the folder, "" for the data folder itself, without the folder's name
    // and without its folders' files; none when there's no folder.
    string[] List(string folder);
}
