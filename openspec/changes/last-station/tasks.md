# Tasks

## 1. The recent stations in the library

- [ ] 1.1 `UserLibrary.Recent`, `AddRecent` and `ClearRecent`, and `"recent"` in `library.json`, read and
  written by `UserLibraryFile`: at most 20, the latest first, each once, undone when the write fails.
  Verify with Core tests: "Two stations", "Played again", "One station too many", "Restart",
  "Station's list removed", "Clear that can't be saved", a file without the array, and one with indexes
  that are no station.
- [ ] 1.2 A recent station keeps its list's own name when the user renamed it, and doesn't stay in Browse.
  Verify with Core tests: a renamed recent station read back and reset, and "Recent station of a removed
  list" through `GetShownAsync`.

## 2. The player and the start

- [ ] 2.1 `Player.Select`: only when no station is selected, with the state left `Stopped`, no connection,
  and `StateChanged` raised. Verify with Core tests: select then play, and a select after a play, which
  changes nothing.
- [ ] 2.2 `RecentStations`, started by `StartupUpdates` on the UI's thread once the library has loaded and
  before the catalog's check. Verify with Core tests: "One press after a restart", "No sound at start",
  "First run", "Station that can't be reached", "Disk full", "Clear while a station plays", a station
  played again after "Clear", a station that plays before the start-up work, and that a title, a
  rebuffer or a reconnect saves nothing.

## 3. The Groups screen

- [ ] 3.1 "Recently played" under the groups, with its rows and "Clear", through `Messages.Save`. Verify
  with bUnit tests: "Play a recent station", "Renamed station", "Nothing played yet", "Not offered as a
  group", "Clear", and "Clear that can't be saved".

## 4. Verification

- [ ] 4.1 App tests (`NERADIO_APP_TESTS=windows,phone`): play a station, restart, and the mini-player or
  the player bar shows it stopped, with no request to its stream until Play; the section fits both
  layouts; "Headset button after a start" and "No notification at start" on the phone; "Media key after a
  start" on Windows. The existing tests that restart the app pass, changed only where they expected
  nothing selected.
- [ ] 4.2 By hand on Windows: start neradio with a last station while another player plays, and check that
  the media key still pauses the other one.
- [ ] 4.3 `dotnet build Neradio.slnx`, the `dotnet format` check and the full suite.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
