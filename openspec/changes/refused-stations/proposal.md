# Proposal

## Why

Some stations can never play: their address needs a listener's key that has expired or was never the
user's, and the server answers 401 or 403 every time. The catalog's "Deep House" (CA) is one (#105). An
HTTP error counts as a failed connection, so the app shows "Reconnecting…" for ever, and the user can't
tell a station that's closed to them from a bad network.

## What Changes

- A station that has only been refused since the user played it stops after six rounds, about half a
  minute, and the app says that the station isn't available.
- Refused means that every stream answered 401 or 403. A 404, a timeout or a login page still counts as a
  failed connection, and the app goes on reconnecting.
- A station that has played is never stopped for this, so an evening's listening survives a server that
  refuses for a while.

It changes how Q28 (reconnecting) ends for these stations only, and settles no open question.

These choices are proposed here for the owner's review:

- **Six rounds rather than one.** Icecast servers also answer 403 when they have no room for another
  listener, which can pass within seconds.
- **The station isn't marked or hidden.** Pressing Play tries it again from the start.
- **The catalog's part of #105 isn't here.** Leaving out such addresses as the catalog is built belongs to
  `neradio-catalog`, so #105 stays open for it.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: a new requirement for stations that refuse every connection, which "Unsupported formats",
  "The new station's first round decides a switch", "One station at a time" and "Streams from a playlist" now
  leave room for.
- `app-shell`: "Status line" says that a station isn't available, and "Player bar" plays it again.
- `now-playing`: "Play and stop on Now playing" plays it again.

## Impact

- `Neradio.Core`: `IcyStream`, `Playlists` and `HlsStream` tell a refusal from other failures; `Player`
  counts the refused rounds; `PlayerState` gains `Unavailable`.
- `Neradio.UI`: `PlayerStatus`.
- `Neradio.App`: both `MediaControls` treat the new state as they treat `Unsupported`.
- Tests: Core, UI, and an app test on Windows and the phone.
