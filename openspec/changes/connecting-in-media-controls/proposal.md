# Proposal

## Why

On Android, a station that connects or reconnects can't be stopped from outside the app (#73). The
media session reports it as buffering, so:
- Android 16 draws the notification's and the lock screen's play/pause slot as a spinner with no
  button, seen on the Galaxy A73 during #72's hand checks. With the reconnect waits, that can last
  minutes.
- A headset press on a buffering session plays the station again instead of stopping it. Android's
  default handling counts only a playing session as playing, and a Bluetooth headset sends
  `KEYCODE_MEDIA_PLAY` or `KEYCODE_MEDIA_PAUSE` picked from the session's state. Either way the app
  gets `OnPlay`, which starts a new session that connects from the start.

The rebuffer change (#72) avoided both for rebuffering by showing it as playing. Connecting and
reconnecting were left out of it, as the bug is older.

## What Changes

- **Connecting and reconnecting show as playing in the system media controls on Android**, as
  rebuffering does: the notification and the lock screen keep the button that stops the station, and
  a headset's play/pause button stops it.
- **Windows is unchanged.** Its media controls already show a station that connects or reconnects
  as playing, and the keyboard's play/pause key stops it. The new requirement states it for both.
- **The app's own screens are unchanged.** The status line still says the station is connecting or
  reconnecting. Only the system media controls lose that state, as they already have for
  rebuffering.
- "Selected station during a crossfade" said the system media controls show the new station
  connecting. They now show it as playing.

This replaces the fix #73 first suggested, making `OnPlay` stop an active station: with the session
shown as playing, a headset sends pause and the notification draws its stop button, so `OnPlay`
needs no change. A press of a headset that sends a toggle, `KEYCODE_MEDIA_PLAY_PAUSE`, works either
way: Android's handling turns it into pause on a playing session.

User story: Feature 11, control from the lock screen, the notification and headset buttons. No open
question is settled.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: a new requirement, "Connecting in the system media controls", and "Selected station
  during a crossfade"'s scenario says the controls show the new station as playing.

## Impact

- **`Neradio.App`, Android:** `MediaControls.SessionState` maps `Connecting` and `Reconnecting` to
  `PlaybackStateCode.Playing`. Focus, the foreground service and the locks already treat them as
  active.
- **App tests** (`Neradio.App.Tests`, #76): the media session's state while a station connects and
  reconnects, and a pause key sent through `cmd media_session dispatch`, which stops it. A real
  Bluetooth headset's press stays a hand check, in #60's postponed row.
- No new dependency.
