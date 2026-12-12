# Proposal

## Why

A switch to a station that can't be reached leaves silence (#104). The station that played stops
downloading at once, plays out a few seconds of buffer and falls silent, while the new one keeps
reconnecting, as to a catalog address that answers 401. The user loses the station they had, for
one they can't get.

## What Changes

- On a switch, the old station keeps playing, and downloading, until the new station is ready.
  Then the switch goes on as now: the crossfade, or, with the crossfade off, a cut with no fade.
  This revises Q42's "the old station's download stops at the switch" (Feature 13), which
  `UserStory.md` records with this change.
- The new station's first round decides the switch. If none of its streams plays in that round,
  because each is refused, times out, answers an HTTP error, sends no audio, or sends a format the
  app can't play, the switch is cancelled. The old station is selected again and plays on, and the
  app says that the new station couldn't be reached.
- With the crossfade off, the old station likewise plays until the new one is ready, instead of
  falling silent at once.
- While the first round runs, the app shows the new station, connecting, as now. Once the new
  station has played, a lost connection reconnects as now, and an HTTP error still counts as a
  failed connection.
- Only a switch between stations changes. A plain Play of a station that can't be reached
  reconnects as now (#105 covers those stations).

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: a switch keeps the old station playing until the new one is ready, and the new one's
  first round decides the switch. The changed requirements are "Unsupported formats", "One station at a time", "Crossfade
  between stations", "Selected station during a crossfade", "What ends a crossfade" and "Connection
  ends while rebuffering"; "The new station's first round decides a switch" is new.

## Impact

- `Neradio.Core/Playback/Player.cs`: a switch no longer ends the old station's run. The old session
  stays running beside the new one until the new connection plays or the new session's first round
  ends with nothing played. A new event tells the screens the switch was cancelled.
- `Neradio.UI`: the screens show "couldn't be reached" for a cancelled switch, as a short message
  (app-shell).
- The engine (`IAudioStream`): a `Ready` event says when the next stream could start, and `Leave`
  starts it at once when it's already ready.
- Data: on each switch, the old station downloads for as long as the new one takes to be ready, at
  most one round.
- Covers Feature 13 and revises Q42 (`doc/entrypoint/UserStory.md`).
