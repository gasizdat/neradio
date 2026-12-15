## 1. The engine

- [ ] 1.1 Fetch `bass_fx24` and `bass_fx24-android` with the other BASS archives, and add
  `ManagedBass.Fx` 4.0.2 to `Directory.Packages.props` and the engine project. Verify with a clean
  `dotnet build Neradio.slnx`, and check that both apps hold the library.
- [ ] 1.2 `IAudioEngine.Open` takes the stream's 10 gains, and `MixerSource` sets a 10-band peak EQ
  on its channel before it joins the mixer. This covers `FileSource` and Windows' `AacSource`.
  `IAudioStream.SetBands` changes the gains live. `FakeEngine` records each stream's gains. Verify
  with engine tests: a −12 dB cut at 125 Hz lowers a 125 Hz test tone's level and leaves a 4 kHz
  tone's level as it was; `SetBands` on a playing stream changes its level with no silence; Flat
  leaves a tone's level as it was.
- [ ] 1.3 Verify with an engine test that in a crossfade, the leaving stream keeps its gains while
  the next one has its own: a 125 Hz tone cut on the old stream and boosted on the new one.

## 2. Settings and the player

- [ ] 2.1 `Settings` reads and writes `equalizer`, `presets` and `stationEqualizer`, as design.md
  says, with one method for a setting's bands and methods for the user's presets. Each one rolls
  back and throws `SaveFailedException`. Verify with `SettingsTests`: Flat on a first run and on a
  damaged file; bands that aren't 10 numbers take Flat; a gain past ±12 is clamped; presets and
  stations' settings are kept across a reload; a failed save leaves each as it was; a name taken,
  ignoring case, a built-in one included, is refused.
- [ ] 2.2 The built-in presets, as design.md's table. Verify that Flat is all zeros, and that no
  built-in preset can be renamed, changed or deleted.
- [ ] 2.3 `Player` opens each stream with its station's bands, and passes a change to the selected
  station's streams, but not to a leaving one. Verify with `PlayerTests`: a station with its own
  setting opens with it, and one without opens with the global setting; a reconnect opens with the
  same bands; changing the global setting during a switch to a station with its own setting doesn't
  change either stream's bands; "For this station", then a change, leaves the global setting as it
  was; "Use the global setting" gives the playing stream the global bands.

## 3. Screens

- [ ] 3.1 The Equalizer screen at `/settings/equalizer`: 10 sliders with their gains, the presets
  with the chosen one marked, "Save as preset" with a name, rename and delete for the user's
  presets, and the selected station with "For this station" or "Use the global setting". A failed
  save says that the change couldn't be saved. Verify with bUnit tests for each scenario of the
  "Equalizer screen", "The user's presets" and "A station's own setting" requirements.
- [ ] 3.2 Settings' "Equalizer" row, saying the global setting's preset or "Custom", and Now
  playing's "Equalizer" button. Verify with bUnit tests: "Open the equalizer" and "Open the
  equalizer from Now playing".
- [ ] 3.3 Both layouts: the sliders fit the phone's width, and keyboard steps work on desktop.
  Check it in the running app on Windows and the A73.

## 4. Verification

- [ ] 4.1 App tests on Windows and the phone (`NERADIO_APP_TESTS=windows,phone`): choosing Bass
  from Now playing while a test tone plays changes its level, and the setting survives a restart.
- [ ] 4.2 By hand, on Windows and the A73: move bands while a station plays, and listen for clicks,
  dropouts and clipping, with presets and at ±12 dB. Switch between stations with different
  settings, and listen to each keep its sound through the fade. Tune the presets by ear if needed.
- [ ] 4.3 `dotnet format` check, the full suite, and archive the change into `openspec/specs/`.
