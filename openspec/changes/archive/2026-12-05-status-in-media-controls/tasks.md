# Tasks

Group 1 is the words, with UI unit tests. Group 2 puts them in the media controls' title on both
platforms, pinned by app tests (`Neradio.App.Tests`, #76) on the Galaxy A73 and on Windows. Group 3
is the notification Android 10 to 12 draw, which the A73's `dumpsys notification` shows too. A real
call, and a look at the A73's shade and lock screen, stay hand checks for #60's postponed row.

## 1. The words

- [x] 1.1 Add `PlayerStatus.Waiting(PlayerState)` in `Neradio.UI`, as design.md says, and have `Line` take its connecting, reconnecting and interrupted words from it. Verify with `PlayerStatusTests` that `Waiting` gives `Connecting…`, `Reconnecting…`, `Buffering…` and `Waiting for the call or alarm to end` for the four states and null for `Playing`, `Stopped` and `Unsupported`, and that the existing `Line` tests pass unchanged.

## 2. The media controls' title

- [x] 2.1 In Android's `MediaControls.Metadata`, set the title to `PlayerStatus.Waiting(state) ?? _player.Title ?? station.DisplayName`, and keep the station's name as the artist. Verify that the Android app builds.
- [x] 2.2 In Windows' `MediaControls.Update`, set `MusicProperties.Title` the same way. Verify that the Windows app builds.
- [x] 2.3 Add app tests on both platforms, reading the title and artist through `MediaControlsAsync`: for "Connecting on Android" and the Windows scenario, Late Tone shows `Connecting…` and its name while it connects, then "Playing again", its name as the title once it plays; for "Reconnecting on Android" and Windows, Refused Tone shows `Reconnecting…`. In `RebufferTests`, verify "Rebuffering on Android" and Windows: `Buffering…` while the status line counts, with no digits in the title, and the station's name again once it plays on. Update `NewStationShowsAsPlayingWhileTheOldOnePlaysOut`, which expects the new station's name as the title while it connects: it now expects `Connecting…`. Verify each new check fails on `main` first.

## 3. The notification on Android 10 to 12

- [x] 3.1 In `Notice()`, set the content text to `PlayerStatus.Waiting(state) ?? _player.Title`, and keep that text in `_notified` in place of `_player.Title`. Verify with an app test on the phone that the posted notification's `android.text`, read from `dumpsys notification --noredact`, is `Connecting…` while Late Tone connects, and has no text once it plays, so the notification was posted again.

## 4. Checks

- [x] 4.1 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, the app tests on both platforms, the `dotnet format whitespace` check, and `openspec validate status-in-media-controls --strict`. Verify that all pass, and list in the PR the hand checks left for #60's postponed row: "Call on Android" with a real call, and the A73's shade and lock screen by eye while a station connects, reconnects and rebuffers, including whether they draw the notification's subtext.

## Workflow follow-up

- Archive this change in the PR that finishes these tasks. It says `Fixes #88` and `Related: #60`.
