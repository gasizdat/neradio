# Tasks

Group 1 is Android's media session, which has no unit test project. Group 2 pins the change with
app tests (`Neradio.App.Tests`, #76) on the Galaxy A73 and on Windows. A real Bluetooth headset's
press and a look at the notification stay hand checks, for #60's postponed row.

## 1. Android media session

- [ ] 1.1 In `MediaControls.SessionState`, map `Connecting` and `Reconnecting` to `PlaybackStateCode.Playing` with `ActionPause | ActionStop`, as `Buffering` and `Interrupted` are, and say so in its comment. `IsActive` and `HoldLocks` already cover both states. Verify that the Android app builds.

## 2. App tests

- [ ] 2.1 On the phone, for a station whose stream answers late (the test streams' `delay`) and for one whose only stream refuses connections, so the app reconnects: verify "Connecting on Android" and "Reconnecting on Android" by reading the media session's state, `PLAYING`, from `dumpsys media_session`, and "Status line while connecting" by reading the app's status line. Then send `cmd media_session dispatch pause` and verify that the debug log shows `Stopped` and no `Connecting` after it, for "Headset button while connecting"; and `dispatch play-pause` on a connecting station, which stops it too.
- [ ] 2.2 On Windows, for the same two stations: verify "Connecting on Windows" through the media controls' session, which shows `Playing`, and that the play/pause media key stops the station with no `Connecting` after it in the debug log.
- [ ] 2.3 Verify that "Selected station while the old one plays out" holds: with one station playing, play the late one, and the media controls show the new station as playing while the app's status line says it's connecting.

## 3. Checks

- [ ] 3.1 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, the app tests on both platforms, the `dotnet format whitespace` check, and `openspec validate connecting-in-media-controls`. Verify that all pass, and list in the PR the hand checks left for #60's postponed row: a Bluetooth headset's press while the station connects, and the notification's stop button while it connects, by eye.

## Workflow follow-up

- Archive this change in the PR that finishes these tasks. It says `Fixes #73` and `Related: #60`.
