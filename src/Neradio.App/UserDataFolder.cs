using Neradio.Core.Stations;

namespace Neradio.App;

// Under %LOCALAPPDATA% on Windows, and in the app's internal files on Android. Both survive an
// update and go on uninstall.
internal sealed class UserDataFolder : IUserDataFolder
{
#if DEBUG
    private readonly string _root = DebugLaunch.Argument("--data") ?? FileSystem.AppDataDirectory;
#else
    private readonly string _root = FileSystem.AppDataDirectory;
#endif

    // Open to a delete, so the library can delete a picture that a media control is reading.
    public Stream? OpenRead(string name)
    {
        var path = PathOf(name);
        return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete) : null;
    }

    // A temporary file, flushed to the disk, then moved over the old one, which the platform does in
    // one step. The start-up sweep doesn't run on a first run or while a file is set aside, so a write
    // that fails deletes its temporary file itself.
    public void WriteAtomically(string name, byte[] content)
    {
        var path = PathOf(name);
        var folder = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(folder);
        var temporary = path + ".tmp";
        try
        {
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write))
            {
                file.Write(content);
                file.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }

    // Windows' File.Delete throws when the folder is missing, as for a picture named by hand.
    public void Delete(string name)
    {
        var path = PathOf(name);
        if (File.Exists(path))
            File.Delete(path);
    }

    public void Rename(string name, string newName)
    {
        var path = PathOf(name);
        var newPath = PathOf(newName);
        File.Move(path, newPath);
    }

    public string[] List(string folder)
    {
        var path = PathOf(folder);
        if (!Directory.Exists(path))
            return [];
        return Directory
            .GetFiles(path)
            .Select(Path.GetFileName)
            .OfType<string>()
            .ToArray();
    }

    private string PathOf(string name) => Path.Combine(_root, name);
}
