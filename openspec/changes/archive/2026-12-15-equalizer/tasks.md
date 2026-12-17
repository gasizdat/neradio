## 1. The engine

- [x] 1.1 Fetch BASS_FX from its own address, `https://www.un4seen.com/files/z/0/bass_fx24$(BassSuffix).zip`,
  beside the other BASS archives, and add `ManagedBass.Fx` 4.0.2 to `Directory.Packages.props` and
  the engine project. `BassEngine` loads it at start-up with `BassFx.Version`, and fails if that's 0.
  Verify with a clean `dotnet build Neradio.slnx`, check that both apps hold the library, and add an
  engine test that the version is not 0.
- [x] 1.2 `IAudioEngine.Open` takes the stream's 10 gains. `MixerSource` keeps the latest gains under
  its `Gate`: `IAudioStream.SetBands` stores them and applies them if the effect exists, and
  `Attach` creates the 10-band peak EQ from them, leaving out bands at or above half the channel's
  rate. This covers `FileSource` and Windows' `AacSource`. `FakeEngine` records each stream's gains.
  Verify with engine tests: a −12 dB cut at 125 Hz lowers a 125 Hz test tone's level and leaves a
  4 kHz tone's as it was; `SetBands` on a playing stream changes its level with no silence; Flat
  leaves a tone's level as it was; `SetBands` before the channel exists is the gains it starts
  with; on a 22.05 kHz stream, +12 dB at 16 kHz is accepted and the 125 Hz band still applies.
- [x] 1.3 `AacSource` pushes float, converting the decoder's 16-bit output when it gives that.
  Verify with an engine test that a 16-bit source boosted +12 dB keeps samples above 1.0 in the
  mixer, rather than clipping at the source.
- [x] 1.4 Verify with an engine test that in a crossfade, the leaving stream keeps its gains while
  the next one has its own: a 125 Hz tone cut on the old stream and boosted on the new one.

## 2. Settings, the library and the player

- [x] 2.1 `Settings` reads and writes `equalizer` and `presets`, as design.md says, as immutable
  snapshots swapped whole. Each change rolls back and throws `SaveFailedException`. Verify with
  `SettingsTests`: Flat on a first run and on a damaged file; bands that aren't 10 numbers take
  Flat; a gain past ±12 is clamped; presets are kept across a reload; a failed save leaves each as
  it was; a name taken, ignoring case, a built-in one included, is refused.
- [x] 2.2 A station's own setting is `equalizer` in its `library.json` entry, which it keeps,
  without counting toward `IsEdited`. Verify with `UserLibraryTests`: kept across a reload for a station without an id; kept
  when the station gains an id; a station whose only edit is its setting gets an entry, and loses it
  when the setting goes; a damaged value takes no setting of its own.
- [x] 2.3 The built-in presets, as design.md's table. Verify that Flat is all zeros, and that no
  built-in preset can be renamed, changed or deleted.
- [x] 2.4 `Player.SetBands` and `Player.UseGlobal` save the change, then under `Player`'s lock update the
  streams it affects; `Connection` holds its station's current bands and passes the latest to
  `engine.Open` (`IcyStream`, `HlsStream`); a held station's streams are among those a change
  reaches. Verify with `PlayerTests`: a station with its own setting opens with it, and one without
  with the global setting; a reconnect opens with the same bands; a global change while a station
  connects reaches the stream it opens; during a switch, a global change reaches a leaving station
  with no setting of its own and not a new one with its own; a global change during a switch that's
  then cancelled reaches the old station; a station's change leaves the global setting as it was;
  bands heard on a station during a switch spare the leaving one; "Use global" gives the playing
  stream the global bands; a failed save puts the streams' bands back.

## 3. Screens

- [x] 3.1 The Equalizer screen: at `/settings/equalizer` on the global setting, with the stations that
  have their own, each with "Use global", and a note when the selected one has its own; at
  `/now/equalizer` (`NowEqualizerPage`) on the selected station's, with Global first among the
  presets and a link to the global setting. Both: 10 sliders with their gains, the presets with the
  chosen one marked or Custom, "Save as preset" with a name, and rename and delete for the user's
  presets. A failed
  save says that the change couldn't be saved. Verify with bUnit tests for each scenario of the
  "Built-in presets", "Global setting", "Equalizer screen", "The user's presets" and "A station's
  own setting" requirements.
- [x] 3.2 Settings' "Equalizer" row, saying the global setting's preset or Custom and how many
  stations have their own, and opening the global setting; Now playing's "Equalizer" button; the
  station page's "Own equalizer" note with "Use global". Verify with bUnit tests: "Open the
  equalizer", "Stations with their own setting in the row", "Open the equalizer from Now playing",
  "Station with its own equalizer" and "Use global from the page".
- [x] 3.3 Both layouts: the sliders fit the phone's width, a station's long name fits beside the
  link to the global setting, and keyboard steps work on desktop.
  Check it in the running app on Windows and the A73, where app tests pin both.

## 4. Verification

- [x] 4.1 App tests on Windows and the phone (`NERADIO_APP_TESTS=windows,phone`): choosing Vocal
  from Now playing while a test tone plays changes its level, and the setting survives a restart,
  as the station's own: the global one is still Flat.
  Vocal, as the tones are 440 Hz: its 500 Hz band raises them about 3 dB, and Bass's bands are too
  far below them to be heard there.
- [x] 4.2 By hand, on Windows and the A73, and listed in the PR for #97's postponed hand checks: move bands while a station plays, and listen for clicks,
  dropouts and clipping, with presets and at ±12 dB, also on an AAC station on Windows. Switch
  between stations with different settings, and listen to each keep its sound through the fade.
  Tune the presets by ear if needed.
- [x] 4.3 `dotnet format` check, the full suite, and archive the change into `openspec/specs/`.
