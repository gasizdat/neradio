# Proposal

## Why

Feature 7 asks for a built-in 10-band equalizer, applied live while a station plays. The app processes
the audio itself, since Android's system equalizer has a different number of bands on each device.
The engine test (#8) showed that BASS_FX's peak EQ works on Windows and Android with no silence, so
the app can do it now. It's the next row of build stage 3 (#97).

## What Changes

- A 10-band equalizer, from 31 Hz to 16 kHz, each band from −12 dB to +12 dB, applied live to the
  station that plays.
- Built-in presets: Flat (the default), Bass, Treble, Vocal, Rock, Pop, Jazz, Classical and
  Electronic. The user can save the current bands as a preset of their own, and rename and delete
  their own presets. Built-in presets can't be changed.
- The equalizer is global: every station plays with it. A station can have its own setting: on
  the selected station's Equalizer screen, a preset chosen or a band moved goes into the station's
  own setting, and is saved on the fly, and Global gives it the global setting back. Its page shows
  the setting it has of its own, with a × that takes it off, and the global setting's screen lists
  the stations that have one.
- In a crossfade, each station keeps its own sound: the old station fades out with its setting,
  and the new one fades in with its own.
- Settings gets an Equalizer row that opens the Equalizer screen on the global setting, and counts
  the stations with their own. Now playing gets an Equalizer button that opens it for the station
  that's selected.
- Settles Q33. The default answer, "global, with presets", is overruled by the owner's answer in
  #14: presets, the user's own presets, a preset chosen for a station, and a station's settings
  changed and saved on the fly while it plays. `UserStory.md` marks Q33 resolved.

## Capabilities

### New Capabilities

- `equalizer`: the bands, the presets built in and the user's own, the global setting and a
  station's own setting, the Equalizer screen, and how the sound follows a switch between stations.

### Modified Capabilities

- `settings`: an Equalizer row on the Settings screen. The global setting and the user's presets are kept, read and
  saved under the existing requirements: "Settings are kept", "Unreadable settings" and "A setting
  that can't be saved".
- `now-playing`: an Equalizer button that opens the Equalizer screen for the selected station.
- `station-page`: a tag with the preset of a station's own setting, and a × that takes it off.

## Impact

- The engine (`IAudioStream`, `Neradio.Engine.Bass`): each stream gets a 10-band peak EQ on its own
  channel. This includes the Windows AAC source, whose decoded audio goes through the same chain.
  `ManagedBass.Fx` and the `bass_fx24` archive are fetched at build time, as BASS is. BASS_FX may
  be passed on as long as no fee is charged (Q5).
- `Neradio.Core`: `Settings` stores the global bands and the user's presets, and a station's own
  setting is kept in its `library.json` entry, beside its name and logo. `Player` owns every band
  change and gives each stream the bands of its station.
- `Neradio.UI`: the Equalizer screen, the Settings row, the Now playing button and the station
  page's note.
- Covers Feature 7 and part of Feature 4 (Settings holds the equalizer). Settles Q33
  (`doc/entrypoint/UserStory.md`).
- The hand check that #7 left, listening for equalizer glitches, is done on Windows and the A73.
