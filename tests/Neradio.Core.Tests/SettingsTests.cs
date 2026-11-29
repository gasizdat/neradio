using Neradio.Core.Tests.Stations;

namespace Neradio.Core.Tests;

public sealed class SettingsTests
{
    private readonly MemoryFolder _folder = new();

    // Crossfade setting

    [Fact]
    public void OnByDefault()
    {
        var settings = new Settings(_folder);

        Assert.True(settings.Crossfade);
        Assert.Equal(0, _folder.Writes);
    }

    // Settings are kept

    [Fact]
    public void Restart()
    {
        var settings = new Settings(_folder);
        settings.SetCrossfade(false);

        var restarted = new Settings(_folder);

        Assert.False(restarted.Crossfade);
    }

    [Fact]
    public void TurnedOnAgainAfterARestart()
    {
        new Settings(_folder).SetCrossfade(false);
        new Settings(_folder).SetCrossfade(true);

        var restarted = new Settings(_folder);

        Assert.True(restarted.Crossfade);
    }

    // As from a newer build, which a downgrade keeps until the next change.
    [Fact]
    public void UnknownKeyIsIgnored()
    {
        _folder.Put("settings.json", """{"crossfade": false, "promptVolume": 0.3}""");

        var settings = new Settings(_folder);

        Assert.False(settings.Crossfade);
    }

    // Unreadable settings

    [Theory]
    [InlineData("not json")]
    [InlineData("""[false]""")]
    [InlineData("""{"crossfade": "off"}""")]
    [InlineData("""{"crossfade": 0}""")]
    public void DamagedSettings(string content)
    {
        _folder.Put("settings.json", content);
        _folder.Put("library.json", "{}");

        var settings = new Settings(_folder);

        Assert.True(settings.Crossfade);
        Assert.Equal("{}", _folder.Text("library.json"));
        Assert.Equal(content, _folder.Text("settings.json"));
    }

    [Fact]
    public void SettingsThatCantBeOpened()
    {
        _folder.Put("settings.json", """{"crossfade": false}""");
        _folder.FailOpensWith = new IOException("The file is in use.");

        var settings = new Settings(_folder);

        Assert.True(settings.Crossfade);
    }

    [Fact]
    public void DamagedSettingsReplacedAtTheNextChange()
    {
        _folder.Put("settings.json", "not json");
        var settings = new Settings(_folder);

        settings.SetCrossfade(false);

        Assert.False(new Settings(_folder).Crossfade);
    }

    // A setting that can't be saved

    [Fact]
    public void DiskFull()
    {
        var settings = new Settings(_folder);
        _folder.FailWritesTo = "settings.json";

        var failure = Assert.Throws<SaveFailedException>(() => settings.SetCrossfade(false));

        Assert.IsType<IOException>(failure.InnerException);
        Assert.True(settings.Crossfade);
        Assert.False(_folder.Files.ContainsKey("settings.json"));
    }
}
