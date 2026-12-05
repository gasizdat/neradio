# Design

## Context

Both platforms' `MediaControls` update on every `Player.StateChanged` and on `UserLibrary.Changed`.
Each sets the title to `_player.Title ?? station.DisplayName` and the artist to the station's name:
Android's in the session's `MediaMetadata`, Windows' in `MusicProperties`. Since #87, both show every
state that `IsActive` counts as playing, and their states and buttons stay as they are.

Android has two places that show text:
- Android 13 and later draw the media notification, the lock screen and the shade's player from the
  session: the title, the artist, the art and the buttons. As far as known they don't draw the
  notification's subtext in the media player, which is still to be seen on the A73, and a custom
  action is an icon button only.
- Android 10 to 12, the app's minimum being 29, draw the notification itself: `Notice()` sets its
  content title to the station's name and its content text to `_player.Title`. A notification is
  posted again only when `_notified`, its station, name, title, state and logo, changes, so one the
  user swiped away doesn't come back.

The status line's words come from `PlayerStatus.Line` in `Neradio.UI`, which `Neradio.App` already
references. Its `Buffering… 5 / 8 s` is drawn again every second by a timer in `PlayerView`, not by
`StateChanged`.

## Goals / Non-Goals

**Goals:**
- One place for the words, so the status line and the media controls can't say different things.

**Non-Goals:**
- Any change to the session's state, its buttons or the headset's handling. See #87.
- The count while buffering, in the media controls.
- Any change to the app's own screens.

## Decisions

### The title, not the state or another field
The status replaces the title, and the station's name stays the artist. On Android 13 and later the
title is the only text field the player draws that the app controls apart from the artist, which
already names the station. A buffering playback state would bring back #73's spinner with no button,
and a custom action is only an icon. Windows' media controls show the title and the artist, and
nothing else.

Alternative considered: the artist, keeping the track title. The connecting and reconnecting states
have no track title, so the title would show the station's name twice, with the status under it, in
the smaller line.

### `PlayerStatus.Waiting`, one source for the words
`PlayerStatus` gets a `Waiting(PlayerState)` that returns `Connecting…`, `Reconnecting…`,
`Buffering…` or `Waiting for the call or alarm to end`, and null for the other states. `Line` takes
its connecting, reconnecting and interrupted words from it. Its buffering line keeps the count, and
the title while the level isn't known yet, so that arm stays its own.

Both `MediaControls` set the title to `PlayerStatus.Waiting(state) ?? _player.Title ??
station.DisplayName`.

Alternative considered: `Line` itself. It counts the buffered seconds and says
`No track titles from this station` when a station plays without titles, where the media controls
show the station's name. Each would need an exception.

### No count while buffering
The media controls take their text from `StateChanged`, and a rebuffer raises it when it starts and
when it ends. A count would need an update every second. On Android each update sends the session's
metadata, with its logo of up to 512 px, to the system in one binder call. The word alone changes
only with the state.

### Android 10 to 12: the notification's text and `_notified`
`Notice()` sets the content text to `PlayerStatus.Waiting(state) ?? _player.Title`, as the session's
title. `_notified` keeps the shown text in place of `_player.Title`. A station with no titles keeps a
null title from connecting to playing, and keeps `Active` too, so without it the notification
wouldn't be posted again, and would say `Connecting…` while the station plays.

## Risks / Trade-offs

- [Bluetooth displays, car head units and scrobblers show `Connecting…` or `Buffering…` as a track]
  → They read the same title, and no field reaches every one of them that they'd all leave out. The
  status shows only while nothing is heard. A reconnect that lasts minutes can be scrobbled as a
  track: #88 accepted that.
- [The title changes at each rebuffer: the track title, `Buffering…`, then the track title again] →
  A rebuffer waits at least 4 s, so the title changes at most twice in that time, as the status line
  does.
- [Android 13 and later draw the shade differently on other phones] → The title is the field every
  version draws. A look at the A73's shade and lock screen stays a hand check for #60's postponed row.
- [An interruption can't be made by the app tests] → `Waiting` is pinned by a UI unit test, and the
  title during a real call is a hand check for the postponed row.
