using Neradio.Core.Stations;

namespace Neradio.App;

// Under %LOCALAPPDATA% on Windows, and in the app's internal files on Android. Both survive an
// update and go on uninstall.
internal sealed class UserDataFolder : IUserDataFolder
{
    private readonly string _root = FileSystem.AppDataDirectory;

    public Stream? OpenRead(string name)
    {
        var path = PathOf(name);
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    // A temporary file, flushed to the disk, then moved over the old one, which the platform does in
    // one step.
    public void WriteAtomically(string name, byte[] content)
    {
        var path = PathOf(name);
        var folder = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(folder);
        var temporary = path + ".tmp";
        using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write))
        {
            file.Write(content);
            file.Flush(flushToDisk: true);
        }
        File.Move(temporary, path, overwrite: true);
    }

    public void Delete(string name)
    {
        var path = PathOf(name);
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
