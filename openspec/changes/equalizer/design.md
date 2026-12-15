# Design

## Context

- The engine mixes every stream in one BASSmix mixer (`BassEngine`). Each connection is a decoding
  source in it (`FileSource`, or on Windows `AacSource`, which pushes Media Foundation's decoded
  audio). In a switch, the old and new sources play in the mixer at once, with volume envelopes.
- The playback design (2026-11-28) put the equalizer on the mixer so that it outlasts reconnects.
  A station's own setting makes that wrong for a crossfade: two stations with different settings
  play through the mixer at once.
- The engine test (#8) ran BASS_FX 2.4.12.6's peak EQ (`BASS_FX_BFX_PEAKEQ`), through
  ManagedBass.Fx 4.0.2, on the mixer, on Windows and Android. Cutting bands changed the spectrum at
  once, with no silence. Listening for glitches was left open (#7) and comes to this change.
- `Settings` keeps one JSON object in `settings.json`, read once at start-up. A missing or mistyped
  value takes its default, and a failed save rolls back and throws `SaveFailedException`.
- The concept demo has a Settings → Equalizer screen, with a link from Now playing.

## Goals / Non-Goals

**Goals:**
- Ten live bands on Windows and Android, with presets built in and the user's own.
- A global setting, and a setting of a station's own, saved on the fly.
- Each station keeps its own sound through a crossfade and across reconnects.

**Non-Goals:**
- A preamp, or lowering the output to avoid clipping. The mixer is float, and gains are limited to
  ±12 dB.
- An equalizer per group or per list, and import or export of presets.
- The visualizer (#95), even though it will read the same audio.

## Decisions

- **One EQ per stream, not one on the mixer.** Each source's decoding channel gets its own
  `BASS_FX_BFX_PEAKEQ` with 10 bands, set with `BASS_ChannelSetFX` before it's added to the mixer.
  The fade then mixes two stations that already sound as they should. A reconnect opens a new
  source with the same bands, so the setting outlasts it. *Alternative:* one EQ on the mixer, with
  the new setting taking over at the start of the fade. That's simpler, but the old station would
  change its sound while it fades out. The owner chose one per stream.
- **The seam.** `IAudioEngine.Open` takes the stream's band gains, and `IAudioStream` gets
  `SetBands`, which changes them live with `BASS_FXSetParameters` on each band. The core passes
  10 gains in dB as a `float[]`. Band centers, the bandwidth of one octave and the effect itself
  stay in the engine.
- **AAC on Windows.** `AacSource` is a BASS push stream of decoded audio, so its channel takes the
  same EQ as `FileSource`'s. The engine sets the EQ in `MixerSource`, which both share.
- **Bands:** 31, 62, 125, 250, 500 Hz, 1, 2, 4, 8 and 16 kHz, each one octave wide, from −12 dB
  to +12 dB in whole dB. The mixer runs at 48 kHz, so 16 kHz is below Nyquist.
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

- **Storage in `settings.json`**, under the existing rules:
  - `"equalizer"`: the global bands, an array of 10 numbers;
  - `"presets"`: the user's presets, an array of `{ "name", "bands" }`;
  - `"stationEqualizer"`: an object from a station's id to its bands.

  A setting stores bands, not a preset's name, so deleting or renaming a preset never changes how a
  station sounds. The screen marks a preset as chosen when the bands equal it. An array that isn't
  10 numbers takes Flat, and a gain outside ±12 is clamped. The station id is the one the library
  and overrides use. A station that no list holds any more keeps its entry, as its overrides do.
- **Saved on the fly, without writing on every pixel.** Moving a band slider changes the sound at
  each step. The setting is saved when the slider is released, or on a step by the keyboard. One
  `Settings` method sets bands for the global setting or a station, writes the file, and rolls back
  with `SaveFailedException` as `SetCrossfade` does. A failed save puts back the last bands that
  were saved, and the stream takes them again.
- **Player.** `Player` gives each stream it opens the bands of its station, read from `Settings`.
  When the bands that apply to the selected station change, it calls `SetBands` on the selected
  station's streams, the current one and one still connecting. A station that's leaving keeps its
  bands. A change to the global setting doesn't reach a leaving station whose own setting differs,
  because it was never applied to it.
- **Screens.** The Equalizer screen is a page under Settings, at the route `/settings/equalizer`.
  Now playing's button opens it. The screen follows the selected station: it names it, and offers
  "For this station" or "Use the global setting". The bands are 10 vertical sliders on desktop,
  and on the phone too, in one row that scrolls sideways if it must. Saving a preset asks for a
  name in a sheet, as "Name and logo" does.

## Risks / Trade-offs

- **Glitches while a band moves.** BASS_FX applies new parameters at the next block, which can
  click on a large step. The hand check listens on Windows and the A73. If it clicks, the slider
  steps through each dB, or the change is spread over a few blocks.
- **CPU on the phone.** Two 10-band EQs run during a crossfade, for 2 seconds. A peak EQ is cheap,
  but the hand check watches for underruns during a switch on the A73.
- **A new native library.** `bass_fx24` and `bass_fx24-android` are fetched at build time, as BASS
  is. A build that can't fetch them fails, as it does for BASS.
- **Clipping with boosts.** With +12 dB on several bands, loud stations can clip at the device.
  The presets stay within +6 dB, and a preamp is left for later if the hand check needs it.
