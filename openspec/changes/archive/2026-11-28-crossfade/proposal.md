# Proposal

## Why

When the user plays another station, the one that was playing stops at once, and the new one starts a few seconds later, once it has connected and buffered about 4 seconds of audio (Q30). The owner asked for the two stations to fade into each other instead, so a switch has no pause (#58).

## What Changes

- **A switch crossfades.** When the user plays another station while one is audible, the old station plays on from its buffer while the new one connects. Once the new one has buffered enough to start, the old one fades out and the new one fades in, over 2 seconds.
- **Only a switch fades.** A plain Play starts a station at once, and Stop silences it at once, as now. After a Stop or an interruption, the next station starts without a fade.
- **One download at a time.** The old station's download stops at the moment of the switch, and it plays on only from what it has buffered. That's 11–35 seconds on some servers but only 4–6 seconds on others (design.md). If the new station isn't ready by then, the old one runs out and there's silence until the new one plays, as now, but shorter. The old station fades only once the new one is ready.
- **The new station is the selected one from the moment of Play.** The screens and the system media controls show it, connecting, while the old one still plays out. The old station's titles are never shown as the new one's.
- **Anything that ends playback ends the overlap.** That covers Stop, a call or another interruption, another app taking over, unplugged headphones, and the sleep timer running out. Each silences both stations at once, as Stop silences one today.
- **A third station during the overlap** drops the old station at once. Nothing is audible then, so the third one starts as a plain Play does.
- **The new station's format can't be played:** the old station stops at once, as playback stops, and the app says why, as it does now. This is a default the issue left open, proposed here for review.
- **Switching back** to the station that's playing out is a switch like any other: it's dropped at once, and connects again from its live broadcast, after the usual pause. For review: the owner may prefer otherwise.
- **A reconnect isn't a switch.** A lost connection or a network change keeps today's handover within a station, with no fade, so no audio of the broadcast plays twice or is skipped.

The crossfade is on by default and lasts 2 seconds, as the owner settled in #58. Turning it off is a setting, which waits on the Settings screen (#10) and a place to store settings, as #46 does. Until then it's always on. This change builds the behavior only.

User story: this is a new feature, not in the original brief. It's added to `UserStory.md` as Feature 13. The owner's answers in #58 are recorded there as Q42, Resolved:
- the crossfade is on by default and lasts 2 seconds;
- only a switch fades;
- the old station's download stops at the switch.

Playlists (#11, UC 5) will switch stations at title changes too. Whether those switches crossfade is for #11 to decide.

## Capabilities

### New Capabilities
None.

### Modified Capabilities
- `playback`:
  - "One station at a time" changes: playing a station no longer silences the one that was playing at once.
  - A new requirement, "Crossfade between stations", says when and how the two overlap, and what ends the overlap.

## Impact

- **`Neradio.Core`:**
  - `Player` keeps the old station's audio as a leaving stream at a switch, ends it on any stop, and never shows its titles.
  - The engine seam (`IAudioEngine`, `IAudioStream`) gets a way to hand a stream over with a fade, beside today's handover, which waits for the old stream to run out.
  - The core's fake engine and the player tests follow the seam.
- **`Neradio.Engine.Bass`:** the mixer fades the leaving stream out and the new one in once the new one is ready, then frees the leaving one. That covers every source, Windows' AAC decoder included.
- **No change** to the screens, the media controls, or `Neradio.App`'s platform code: they already follow the player's selected station and state.
