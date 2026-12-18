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
        _folder.Put("settings.json", """{"crossfade": false, "replayGain": true}""");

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
        Assert.Equal(Preset.Flat.Bands, settings.Equalizer);
        Assert.Empty(settings.Presets);
        Assert.Equal(0.2f, settings.PromptVolume);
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

    [Fact]
    public void EqualizerChangesThatCantBeSaved()
    {
        var settings = new Settings(_folder);
        var preset = settings.AddPreset("Late night", Bass)!;
        settings.SetEqualizer(Rock);
        _folder.FailWritesTo = "settings.json";

        Assert.Throws<SaveFailedException>(() => settings.SetEqualizer(Bass));
        Assert.Throws<SaveFailedException>(() => settings.AddPreset("Morning", Rock));
        Assert.Throws<SaveFailedException>(() => settings.RenamePreset(preset, "Evening"));
        Assert.Throws<SaveFailedException>(() => settings.DeletePreset(preset));

        Assert.Equal(Rock, settings.Equalizer);
        Assert.Equal([preset], settings.Presets);
        var restarted = new Settings(_folder);
        Assert.Equal(Rock, restarted.Equalizer);
        Assert.Equal(["Late night"], restarted.Presets.Select(kept => kept.Name));
    }

    // Music under prompts

    [Fact]
    public void PromptVolumeAFifthByDefault()
    {
        var settings = new Settings(_folder);

        Assert.Equal(0.2f, settings.PromptVolume);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(0.5f)]
    [InlineData(0.2f)]
    [InlineData(0f)]
    public void PromptVolumeKeptAcrossARestart(float volume)
    {
        new Settings(_folder).SetPromptVolume(volume);

        var restarted = new Settings(_folder);

        Assert.Equal(volume, restarted.PromptVolume);
        Assert.True(restarted.Crossfade);
    }

    [Theory]
    [InlineData("""{"promptVolume": 0.3}""")]
    [InlineData("""{"promptVolume": -1}""")]
    [InlineData("""{"promptVolume": 1e300}""")]
    [InlineData("""{"promptVolume": "0.5"}""")]
    [InlineData("""{"promptVolume": null}""")]
    public void PromptVolumeTheFileCantHoldTakesAFifth(string content)
    {
        _folder.Put("settings.json", content);

        var settings = new Settings(_folder);

        Assert.Equal(0.2f, settings.PromptVolume);
    }

    [Fact]
    public void PromptVolumeThatCantBeSaved()
    {
        var settings = new Settings(_folder);
        _folder.FailWritesTo = "settings.json";

        Assert.Throws<SaveFailedException>(() => settings.SetPromptVolume(0));

        Assert.Equal(0.2f, settings.PromptVolume);
        Assert.Equal(0.2f, new Settings(_folder).PromptVolume);
    }

    // Global setting

    [Fact]
    public void EqualizerFlatOnAFirstRun()
    {
        var settings = new Settings(_folder);

        Assert.Equal(new float[10], settings.Equalizer);
        Assert.Empty(settings.Presets);
    }

    [Theory]
    [InlineData("""{"equalizer": [1, 2, 3, 4, 5, 6, 7, 8, 9]}""")]
    [InlineData("""{"equalizer": [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]}""")]
    [InlineData("""{"equalizer": [1, 2, 3, 4, 5, 6, 7, 8, 9, "10"]}""")]
    [InlineData("""{"equalizer": "Rock"}""")]
    public void BandsThatArentTenNumbersTakeFlat(string content)
    {
        _folder.Put("settings.json", content);

        var settings = new Settings(_folder);

        Assert.Equal(Preset.Flat.Bands, settings.Equalizer);
    }

    [Fact]
    public void GainPastTwelveIsClamped()
    {
        _folder.Put("settings.json", """{"equalizer": [20, -15, 12, -12, 0, 0, 0, 0, 0, 1e300]}""");

        var settings = new Settings(_folder);

        Assert.Equal([12, -12, 12, -12, 0, 0, 0, 0, 0, 12], settings.Equalizer);
    }

    // Equalizer kept across a restart
    [Fact]
    public void EqualizerKeptAcrossARestart()
    {
        var settings = new Settings(_folder);
        settings.AddPreset("Late night", Bass);
        settings.SetEqualizer(Rock);

        var restarted = new Settings(_folder);

        Assert.Equal(Rock, restarted.Equalizer);
        var preset = Assert.Single(restarted.Presets);
        Assert.Equal("Late night", preset.Name);
        Assert.Equal(Bass, preset.Bands);
        Assert.True(restarted.Crossfade);
    }

    // The user's presets

    [Fact]
    public void PresetNameIsTrimmed()
    {
        var settings = new Settings(_folder);

        var preset = settings.AddPreset(" Late night ", Bass);

        Assert.Equal("Late night", preset?.Name);
        Assert.Equal([preset], settings.Presets);
    }

    [Theory]
    [InlineData("rock")]
    [InlineData("FLAT")]
    [InlineData("late NIGHT")]
    [InlineData("  ")]
    public void NameTakenOrEmptyIsRefused(string name)
    {
        var settings = new Settings(_folder);
        settings.AddPreset("Late night", Bass);

        var preset = settings.AddPreset(name, Rock);

        Assert.Null(preset);
        Assert.Equal(["Late night"], settings.Presets.Select(kept => kept.Name));
    }

    [Fact]
    public void RenameAndDelete()
    {
        var settings = new Settings(_folder);
        var late = settings.AddPreset("Late night", Bass)!;
        var morning = settings.AddPreset("Morning", Rock)!;

        Assert.True(settings.RenamePreset(late, "Late NIGHT"));
        Assert.False(settings.RenamePreset(settings.Presets[0], "morning"));
        Assert.False(settings.RenamePreset(settings.Presets[0], "Jazz"));
        settings.DeletePreset(morning);

        var restarted = new Settings(_folder);
        var kept = Assert.Single(restarted.Presets);
        Assert.Equal("Late NIGHT", kept.Name);
        Assert.Equal(Bass, kept.Bands);
    }

    // A preset whose name a later one repeats, as in a file edited by hand, keeps it.
    [Fact]
    public void DamagedPresetsAreSkipped()
    {
        _folder.Put("settings.json", """
            {"presets": [
                {"name": "Late night", "bands": [6, 5, 4, 2, 0, 0, 0, 0, 0, 0]},
                {"name": "late night", "bands": [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]},
                {"name": "Rock", "bands": [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]},
                {"name": "", "bands": [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]},
                {"name": "Short", "bands": [0, 0]},
                "Morning",
                {"name": "Evening", "bands": [1, 1, 1, 1, 1, 1, 1, 1, 1, 1]}]}
            """);

        var settings = new Settings(_folder);

        Assert.Equal(["Late night", "Evening"], settings.Presets.Select(preset => preset.Name));
        Assert.Equal(Bass, settings.Presets[0].Bands);
    }

    // Built-in presets

    [Fact]
    public void BuiltInPresets()
    {
        string[] names = ["Flat", "Bass", "Treble", "Vocal", "Rock", "Pop", "Jazz", "Classical", "Electronic"];
        Assert.Equal(names, Preset.BuiltIn.Select(preset => preset.Name));
        Assert.Equal(new float[10], Preset.Flat.Bands);
        Assert.All(Preset.BuiltIn, preset => Assert.Equal(10, preset.Bands.Length));
        Assert.All(Preset.BuiltIn.SelectMany(preset => preset.Bands), gain => Assert.InRange(gain, -6, 6));
    }

    [Fact]
    public void BuiltInPresetsCantBeRenamedOrDeleted()
    {
        var settings = new Settings(_folder);
        var rock = Preset.BuiltIn[4];

        Assert.False(settings.RenamePreset(rock, "Loud"));
        settings.DeletePreset(rock);

        Assert.Equal("Rock", Preset.BuiltIn[4].Name);
        Assert.Equal(9, Preset.BuiltIn.Length);
        Assert.Empty(settings.Presets);
        Assert.Equal(0, _folder.Writes);
    }

    private static float[] Bass => Preset.BuiltIn[1].Bands;

    private static float[] Rock => Preset.BuiltIn[4].Bands;
}
