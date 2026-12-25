# Proposal

## Why

Some stations can never play: their address needs a listener's key that has expired or was never the
user's, and the server answers 401 or 403 every time. The catalog's "Deep House" (CA) is one (#105). An
HTTP error counts as a failed connection, so the app shows "Reconnecting…" for ever, and the user can't
tell a station that's closed to them from a bad network.

## What Changes

- A station that has only been refused since the user played it stops after six rounds, about half a
  minute, and the app says that the station isn't available.
- Refused means that every stream answered 401 or 403. A 404 or a timeout still counts as a failed
  connection, as does a 403 on an HLS file, and the app goes on reconnecting.
- A station that has played since the user pressed Play is never stopped for this, also after a call, so
  an evening's listening survives a server that refuses for a while.

It narrows Feature 5 (restoring lost connections) and changes how Q28 (reconnecting) ends for these
stations only. It settles no open question.

These choices are proposed here for the owner's review:

- **Six rounds rather than one.** Icecast servers also answer 403 when they have no room for another
  listener, which can pass within seconds.
- **403 counts as well as 401.** A sample of the catalog had 6 stations with 401 and 7 with 403.
- **A 403 on an HLS file doesn't count,** as storage servers answer it for a file that's missing for a while.
- **A Wi-Fi login page sent with 401 or 403** can end a play. The user presses Play again after logging in.
- **The station isn't marked or hidden.** Pressing Play tries it again from the start.
- **The catalog's part of #105 isn't here.** Leaving out such addresses as the catalog is built belongs to
  `neradio-catalog`, so #105 stays open for it.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: a new requirement for stations that refuse every connection, which "Unsupported formats",
  "The new station's first round decides a switch", "One station at a time", "Streams from a playlist" and
  "Waits between rounds" now leave room for.
- `app-shell`: "Status line" says that a station isn't available, and "Player bar" plays it again.
- `now-playing`: "Play and stop on Now playing" plays it again.

## Impact

- `Neradio.Core`: `IcyStream`, `Playlists` and `HlsStream` tell a refusal from other failures; `Player`
  counts the refused rounds; `PlayerState` gains `Unavailable`, which `RecentStations` takes as `Unsupported`.
- `Neradio.UI`: `PlayerStatus`.
- `Neradio.App`: both `MediaControls` treat the new state as they treat `Unsupported`.
- Tests: Core, UI, and an app test on Windows and the phone.
