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
}
