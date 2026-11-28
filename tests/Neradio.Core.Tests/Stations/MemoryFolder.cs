using System.Text;
using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

internal sealed class MemoryFolder : IUserDataFolder
{
    public Dictionary<string, byte[]> Files { get; } = new(StringComparer.Ordinal);

    public int Writes { get; private set; }

    // The next write is cut off before the file is replaced.
    public bool FailNextWrite { get; set; }

    public string Text(string name) => Encoding.UTF8.GetString(Files[name]);

    public void Put(string name, string text) => Files[name] = Encoding.UTF8.GetBytes(text);

    public Stream? OpenRead(string name) => Files.TryGetValue(name, out var content) ? new MemoryStream(content) : null;

    public void WriteAtomically(string name, byte[] content)
    {
        if (FailNextWrite)
        {
            FailNextWrite = false;
            throw new IOException("The write was cut off.");
        }
        Writes++;
        Files[name] = content.ToArray();
    }

    public void Delete(string name) => Files.Remove(name);

    public void Rename(string name, string newName)
    {
        Files.Add(newName, Files[name]);
        Files.Remove(name);
    }

    public string[] List(string folder)
    {
        var prefix = folder.Length == 0 ? "" : folder + "/";
        return Files.Keys
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal))
            .Select(name => name[prefix.Length..])
            .Where(name => !name.Contains('/'))
            .ToArray();
    }
}
