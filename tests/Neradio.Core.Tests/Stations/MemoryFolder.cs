using System.Text;
using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

internal sealed class MemoryFolder : IUserDataFolder
{
    public Dictionary<string, byte[]> Files { get; } = new(StringComparer.Ordinal);

    public int Writes { get; private set; }

    // The next write is cut off before the file is replaced.
    public bool FailNextWrite { get; set; }

    // Each write to this file is cut off, as on a full disk.
    public string? FailWritesTo { get; set; }

    // Each delete throws, as for a file another app holds open.
    public bool FailDeletes { get; set; }

    // Each open of a file that's there throws it, as for one deleted or locked as it's opened.
    public Exception? FailOpensWith { get; set; }

    // Each open of a file that's there waits until it's set, as a slow read does.
    public ManualResetEventSlim? HoldOpens { get; set; }

    public string Text(string name) => Encoding.UTF8.GetString(Files[name]);

    public void Put(string name, string text) => Files[name] = Encoding.UTF8.GetBytes(text);

    public Stream? OpenRead(string name)
    {
        if (!Files.TryGetValue(name, out var content))
            return null;
        if (FailOpensWith is { } failure)
            throw failure;
        HoldOpens?.Wait();
        return new MemoryStream(content);
    }

    public void WriteAtomically(string name, byte[] content)
    {
        if (FailNextWrite || name == FailWritesTo)
        {
            FailNextWrite = false;
            throw new IOException("The write was cut off.");
        }
        Writes++;
        Files[name] = content.ToArray();
    }

    public void Delete(string name)
    {
        if (FailDeletes)
            throw new IOException("The file is in use.");
        Files.Remove(name);
    }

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
