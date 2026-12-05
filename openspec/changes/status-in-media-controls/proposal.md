# Proposal

## Why

Since #87, the system media controls show a station that connects, reconnects or rebuffers as
playing, with the button that stops it. That fixed #73, but now the notification, the lock screen and
Windows' media controls show a stop button while nothing is heard, and nothing else says why (#88).
Only the app's own status line says the station is connecting, reconnecting or buffering. With the
reconnect waits that can last minutes, and the user sees only the shade or the lock screen.

## What Changes

- **The system media controls say what the station is waiting for, in place of the track title**,
  on Android and Windows. They use the app's own words: `Connecting…`, `Reconnecting…` and
  `Buffering…`, and, on Android, `Waiting for the call or alarm to end` during a call or an alarm.
  The station's name stays under it, as the artist. Once the station plays again, the track title
  comes back, or the station's name when there's none.
- **`Buffering…` comes without the count.** The status line's `Buffering… 5 / 8 s` counts up every
  second. The media controls show the word only.
- **The playback state is unchanged.** The station still shows as playing, with the button that
  stops it, and a headset's or keyboard's play/pause stops it, as #87 left it. Android draws a
  buffering state as a spinner with no button, which was #73.
- **Android 10 to 12 get it too.** They draw the notification's own text, which shows the same
  words.
- **Bluetooth displays, car head units and scrobblers** read the same title, so they show
  `Connecting…` as a track while the station connects. That's the cost of the title being the one
  place every version of Android and Windows shows.

User story: Feature 11, control from the lock screen, the notification and headset buttons on
Android, and the system media controls on Windows. No open question is settled. The two questions
#88 left open were answered by the owner: Windows gets the same words, and so does an interruption.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: a new requirement, "Status in the system media controls". "System media controls"
  says the title gives way to the station's status while it waits.

## Impact

- **`Neradio.UI`:** `PlayerStatus` gives the words for each state, once, for the status line and
  both platforms' media controls.
- **`Neradio.App`, Android:** `MediaControls` puts the words in the session's title and the
  notification's text, and posts the notification again when they change.
- **`Neradio.App`, Windows:** `MediaControls` puts them in the media controls' title.
- **Tests:** UI unit tests for the words. App tests (`Neradio.App.Tests`, #76) read the media
  controls' title while a station connects, reconnects and rebuffers on both platforms, and after it
  plays again. A real call, and a look at the shade on Android 13 and later, stay hand checks for
  #60's postponed row.
- No new dependency.
