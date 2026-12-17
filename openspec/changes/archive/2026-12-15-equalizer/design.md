# Design

## Context

- The engine mixes every stream in one BASSmix mixer (`BassEngine`). Each connection is a decoding
  source in it (`FileSource`, or on Windows `AacSource`, which pushes Media Foundation's decoded
  audio). In a switch, the old and new sources play in the mixer at once, with volume envelopes.
  A source's channel runs at the stream's own sample rate, which can be as low as 7350 Hz for AAC,
  and is resampled to 48 kHz in the mixer.
- A source's channel doesn't exist when `Open` returns: `FileSource` creates it on its own thread,
  and `AacSource` once the first audio is decoded. `MixerSource.Attach` adds it to the mixer.
- `Player` doesn't open streams itself: `Connection.Open` calls `engine.Open` from inside
  `IcyStream` or `HlsStream`, outside `Player`'s lock, once the HTTP response or HLS playlist has
  arrived. During a switch, the new station is already the selected one while the old one is heard,
  and a cancelled switch (`TakeBack`) selects the old one again (#104).
- The playback design (2026-11-28) put the equalizer on the mixer so that it outlasts reconnects.
  A station's own setting makes that wrong for a crossfade: two stations with different settings
  play through the mixer at once.
- The engine test (#8) ran BASS_FX 2.4.12.6's peak EQ (`BASS_FX_BFX_PEAKEQ`), through
  ManagedBass.Fx 4.0.2, on the mixer, on Windows and Android. Cutting bands changed the spectrum at
  once, with no silence. Listening for glitches was left open (#7) and comes to this change.
- `Settings` keeps one JSON object in `settings.json`, read once at start-up and not locked: today
  it holds one bool. A failed save rolls back and throws `SaveFailedException`.
- A station's user data, its name and logo, is kept in its `library.json` entry, matched by the
  station's identity (`KnownStations`), not by `Station.Id`, which lists may leave out (Q10). Only a
  station that `IsEdited` or is in a group gets an entry.
- The concept demo has a Settings → Equalizer screen, with a link from Now playing.

## Goals / Non-Goals

**Goals:**
- Ten live bands on Windows and Android, with presets built in and the user's own.
- A global setting, and a setting of a station's own, saved on the fly.
- Each station keeps its own sound through a crossfade, across reconnects and after a cancelled
  switch.

**Non-Goals:**
- A preamp, or lowering the output to avoid clipping. Every channel the EQ runs on is float (see
  "Float in each source"), and gains are limited to ±12 dB.
- An equalizer per group or per list, and import or export of presets.
- The visualizer (#95), even though it will read the same audio.

## Decisions

- **One EQ per stream, not one on the mixer.** Each source's channel gets its own
  `BASS_FX_BFX_PEAKEQ` with 10 bands. The fade then mixes two stations that already sound as they
  should. A reconnect opens a new source with the same bands, so the setting outlasts it.
  *Alternative:* one EQ on the mixer, with the new setting taking over at the start of the fade.
  That's simpler, but the old station would change its sound while it fades out. The owner chose
  one per stream.
- **Loading BASS_FX.** BASS_FX's effect types work only once the library is loaded, which
  `BASS_FX_GetVersion` does. `BassEngine` calls `BassFx.Version` at start-up, beside loading
  `bassopus`, and fails start-up if it's 0, so an EQ that silently does nothing can't ship.
- **Bands at the stream's rate.** The EQ runs before the mixer's resampling, at the stream's own
  rate, and BASS_FX's peak EQ needs a band's center below half that rate. A band at or above it is
  left out of that stream's EQ: the stream holds nothing at that frequency for it to change. So on
  a 22.05 kHz stream the 16 kHz band does nothing, and on a 16 kHz stream neither does 8 kHz.
  *Alternative:* an EQ after resampling, as a DSP on each mixer channel. It gains nothing audible,
  for a second processing path.
- **Float in each source.** `FileSource` decodes to float. `AacSource` pushes float too: when the
  Windows decoder gives 16-bit PCM, `AacSource` converts it to float before the push stream, so a
  boost can't clip inside the source before the float mixer.
- **The seam, and the bands of a stream that has no channel yet.** `IAudioEngine.Open` takes the
  stream's 10 gains, in dB, as a `float[]`, and `IAudioStream.SetBands` changes them live. The
  source keeps the latest gains under its `Gate`. `SetBands` stores them, and applies them only if
  the effect exists. `Attach` creates the effect from the stored gains under the same `Gate`. So a
  change made before the channel exists is the one it starts with. Band centers, the bandwidth of
  one octave and the effect itself stay in the engine.
- **Bands:** 31, 62, 125, 250, 500 Hz, 1, 2, 4, 8 and 16 kHz, each one octave wide, from −12 dB
  to +12 dB in whole dB.
- **Built-in presets**, in dB from 31 Hz up. These are a starting point and may be tuned by ear
  during the hand check:

  | Preset | Gains |
  |---|---|
  | Flat | 0 0 0 0 0 0 0 0 0 0 |
  | Bass | 6 5 4 2 0 0 0 0 0 0 |
  | Treble | 0 0 0 0 0 0 2 4 5 6 |
  | Vocal | −2 −2 −1 1 3 3 2 1 0 −1 |
  | Rock | 4 3 2 −1 −2 −1 1 3 4 4 |
  | Pop | −1 1 2 3 2 0 −1 −1 1 1 |
  | Jazz | 3 2 1 2 −1 −1 0 1 2 3 |
  | Classical | 4 3 2 1 0 0 0 1 2 3 |
  | Electronic | 5 4 1 0 −2 1 0 1 4 5 |

- **A setting stores bands, not a preset.** Deleting or renaming a preset never changes how
  anything sounds. The screen marks a preset as chosen when the bands equal it, and says "Custom"
  otherwise.
- **The global setting and the user's presets in `settings.json`**, under its existing rules:
  `"equalizer"` holds the global bands, an array of 10 numbers, and `"presets"` holds the user's
  presets, an array of `{ "name", "bands" }`. An array that isn't 10 numbers takes Flat, and a gain
  outside ±12 is clamped.
- **A station's own setting in its `library.json` entry**, as `"equalizer"`, beside `userName` and
  `userLogo`. It follows the station by identity, as its name and logo do, so it works for
  stations without an id and survives a station gaining one. A station with its own setting gets an
  entry, and losing the setting, with nothing else kept for it, drops the entry as resetting its name
  and logo does. It doesn't count as edited (`IsEdited`): the Edited tag, and the removed list's
  stations that stay in Browse, are still for a name or a logo (station-overrides, list-sources). Saving goes through `UserLibrary`, which
  rolls back and reports a failed save as it does for a name.
- **One owner for band changes: `Player`.** The screens never write bands to `Settings` or
  `UserLibrary` directly. They call `Player.SetBands(station or null, gains)` and
  `Player.UseGlobal(station)`. `Player` saves the change (rolling back on failure), then under its
  lock gives every stream its station's bands. It saves outside its lock: `UserLibrary`'s `Changed`
  handlers take the media controls' lock, under which the controls stop the player. Settings and the library hold immutable `float[]`
  snapshots, swapped whole, so a reconnect that reads a station's bands outside the lock never sees
  a half-written value.
- **Which streams a change reaches.** A station's bands are its own setting, or else the global
  one. A change reaches each stream, the current and the held one alike, whose station's bands it
  changes: a global change reaches every stream of a station with no setting of its own, and a
  station's change reaches only that station's streams. So a station that's leaving with no
  setting of its own follows the global setting through the fade, and a station with its own keeps
  it. A held station's streams are among them, so after a cancelled switch the old station already
  plays with its current bands.
- **Bands for a stream not opened yet.** `Connection` holds its station's current bands, which
  `Player` updates under its lock, and passes the latest ones to `engine.Open`. So a change made
  while the station connects, before `IcyStream` or `HlsStream` opens the stream, isn't lost.
- **Screens: where a screen opens says whose setting it edits.** The Equalizer screen edits one
  setting, and never switches to another:
  - Settings' row opens it at `/settings/equalizer`, on the global setting. It lists the stations
    with a setting of their own, each with "Use global", and says when the selected station has
    one, as changes there don't reach it. The row counts those stations.
  - Now playing's button opens it at `/now/equalizer`, on the selected station's setting, marked
    as Now playing's in the side bar. The presets start with Global, marked while the station has
    no setting of its own. A preset chosen or a band moved gives the station a setting of its own,
    even one that equals the global setting, and never changes the global setting; Global removes
    it. A link opens the global setting's screen. The route is a page of its own,
    `NowEqualizerPage`, holding `EqualizerPage`: the router keeps a page across a link between two
    of its routes, so that link would still show the station's setting.
  - A station's page shows a tag with the equalizer's icon, the preset and a × that takes the
    setting off, as it does for the user's name and logo, for any station, playing or not. The
    Equalizer button stays on the selected station's page: a setting is chosen by ear, and a
    station that doesn't play can't be heard.
  *Alternative:* the first version, one screen that edited the global setting on a station too,
  until "For this station" gave the station its own. A preset chosen under the station's name then
  changed every station, and nothing outside the screen showed which stations had their own. The
  owner turned it down in review.
  The bands are 10 vertical sliders on both layouts, in one row that scrolls sideways on the phone
  if it must. Saving a preset asks for a name in a sheet, as "Name and logo" does.
- **Saved on the fly, without writing on every step.** Moving a slider changes the sound at each
  step, through `Player.HearBands`, unsaved. On a station's screen it's heard on that station alone,
  also before the station has a setting of its own. The setting is saved when the slider is
  released, or on each keyboard step. A failed save
  puts back the last bands saved, and the streams take them again.

## Risks / Trade-offs

- **Glitches while a band moves.** BASS_FX applies new parameters at the next block, which can
  click on a large step. The hand check listens on Windows and the A73. If it clicks, the slider
  steps through each dB, or the change is spread over a few blocks.
- **CPU on the phone.** Two 10-band EQs run during a crossfade, for 2 seconds. A peak EQ is cheap,
  but the hand check watches for underruns during a switch on the A73.
- **A new native library.** BASS_FX isn't served from the same un4seen address as the other BASS
  archives: it's `https://www.un4seen.com/files/z/0/bass_fx24$(BassSuffix).zip`. Its layout
  (`x64/bass_fx.dll`, `libs/<abi>/libbass_fx.so`) fits the existing globs. A build that can't
  fetch it fails, as it does for BASS.
- **Clipping with boosts.** With +12 dB on several bands, loud stations can clip at the device.
  The presets stay within +6 dB, and a preamp is left for later if the hand check needs it.
