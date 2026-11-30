namespace Neradio.Core.Tests.Stations;

public sealed class MemoryFolderTests
{
    [Fact]
    public void FailedWriteLeavesTheOldContent()
    {
        var folder = new MemoryFolder();
        folder.Put("library.json", "old");
        folder.FailNextWrite = true;

        Assert.Throws<IOException>(() => folder.WriteAtomically("library.json", [1, 2, 3]));

        Assert.Equal("old", folder.Text("library.json"));
        Assert.Equal(0, folder.Writes);
    }

    [Fact]
    public void FailedWriteToAFileLeavesTheOthers()
    {
        var folder = new MemoryFolder { FailWritesTo = "library.json" };

        folder.WriteAtomically("logos/a.png", [1]);
        Assert.Throws<IOException>(() => folder.WriteAtomically("library.json", [1, 2, 3]));

        Assert.Equal(["logos/a.png"], folder.Files.Keys);
    }

    // As Directory.GetFiles, which doesn't look into folders.
    [Fact]
    public void ListLeavesOutTheFilesOfFolders()
    {
        var folder = new MemoryFolder();
        folder.Put("library.json", "{}");
        folder.Put("logos/a.png", "");
        folder.Put("logos/old/b.png", "");

        Assert.Equal(["library.json"], folder.List(""));
        Assert.Equal(["a.png"], folder.List("logos"));
    }
}
