# Tasks

Groups 1 to 4 each land with bUnit or unit tests for the scenarios they cover, named after the scenario and mirroring its WHEN/THEN. A real `Player` runs on Core.Tests' fake engine and fake HTTP, with a fake `TimeProvider`. Group 5 is checked by hand on the Galaxy A73 and on Windows 11, and the PR lists each scenario with its result.

## 1. Stations and test setup

- [x] 1.1 Add `IStationListFile` and `StationLibrary` to `Neradio.Core`, registered in `AddNeradioCore`, as design.md says. Verify with unit tests: a valid list yields its stations in list order, the file is read once however often the stations are asked for, and a rejected list yields none.
- [x] 1.2 Add the starter list as `Resources/Raw/stations.json` in `Neradio.App`, with the streams from the hand checks: one station per format in the playback spec (MP3, AAC, HE-AAC, Ogg Vorbis, Opus, HLS), a `.pls` station, a plain-http station, and one without a logo. Implement `IStationListFile` with `FileSystem.OpenAppPackageFileAsync`. Verify with a Core unit test that reads the file from the repo and gets every station, and by building both apps.
- [x] 1.3 Reference `Neradio.Core` from `Neradio.UI`, and link Core.Tests' `FakeEngine` and `FakeHttp` into `Neradio.UI.Tests`, with `Microsoft.Extensions.TimeProvider.Testing`. Verify with a bUnit test that renders a component given a `Player` playing a fake MP3 stream.

## 2. Shell, player bar and logos

- [x] 2.1 Bring the concept demo's CSS into `Neradio.UI` as a static asset, linked from `wwwroot/index.html`. Keep only the rules the components of this change use, with the demo's default backdrop, and switch the layout with `@media (min-width: 900px)`. Verify that the app's window on Windows switches layout when it's narrowed past 900 px, and that `dotnet build Neradio.slnx` passes.
- [x] 2.2 Replace `Main` with the router and the shell layout: the side bar, the top bar with Back on Now playing, no tab bar while Browse is the only tab screen, and the player area, hidden on Now playing in the phone layout. Verify that tests pin "Side bar", "Player bar on every screen", "Only one tab screen", "Mini-player opens Now playing" and "Back from Now playing".
- [x] 2.3 Add the logo component: an initials tile under an `<img>` that hides itself on error or under 48 px, and the tile's hue from the station's ID or primary stream URL. Verify that tests pin "No logo", "Same color everywhere" (the same hue across components and from a known ID's fixed value), and that the `<img>` carries the error and size handlers for "Logo fails to load" and "Logo too small".
- [x] 2.4 Add the player bar and mini-player, with the status line from one function of the player's state and title, and the button, which stops with `StopKind.User` from any state but Stopped and Unsupported. Verify that tests pin every scenario of "Player bar", "Status line" and "Screens follow the player", including that after the stop from "Interrupted by a call", ending the interruption doesn't play the station.

## 3. Browse

- [x] 3.1 Add Browse at `/`: the station rows from `StationLibrary`, with logo, name, genres and country, and a play/stop button; and the marked row. Verify that tests pin every scenario of "Station list" and "Playing from Browse", including that only the second row is marked after playing another station.
- [x] 3.2 Add the search field and the genre chips, with their state in a singleton service so it survives leaving Browse. Verify that tests pin every scenario of "Search" and "Genre filter", and that the filter is as the user left it after going to Now playing and back.

## 4. Now playing and the sleep timer

- [x] 4.1 Add Now playing at `/now`: the large logo, name, status, title, the details from the station list, the hint when stopped, and the large play/stop button. Verify that tests pin every scenario of "Selected station's details", "Now playing's status" and "Play and stop on Now playing".
- [x] 4.2 Make `Player.SetSleepTimer` and `CancelSleepTimer` raise `StateChanged`, outside the lock, and also raise it when the shown title changes, as design.md says. Verify with `PlayerTests` tests that each raises it once, that cancelling when no timer runs doesn't, that an empty title and the same title after one raise it, and that a repeat of the shown title doesn't.
- [x] 4.3 Add the sleep timer button and its sheet to the player bar, the mini-player and Now playing. Verify, on the fake `TimeProvider`, that tests pin every scenario of "Setting the sleep timer from the screens", "Time left on the sleep timer" and "Cancelling the sleep timer from the screens", and that the countdown's tick stops when no timer runs.

## 5. Renderer recovery and the hand checks

- [x] 5.1 Check whether MAUI 10's `BlazorWebView` on Android handles `OnRenderProcessGone`. If it doesn't, handle it as design.md says. Add the debug command that loads `chrome://kill` to `DebugPlayback`, and update its comment: the screens exist now, and it stays for `--url` hand checks and this command. Verify that both apps build, and on the phone that the command ends the renderer and not the app. If it doesn't, stop and ask the owner how to end the renderer.
- [x] 5.2 Check on the phone "Renderer killed while playing" and "State changed while the renderer was gone", and also the playback while the renderer is gone. Record how the renderer was ended. Passed on the Galaxy A73 on 2026-11-28, with `--ei killrenderer`, which loads `chrome://kill`: the renderer's process was replaced, the app's stayed, the station played on, and the reopened app showed it playing with its title, or stopped after a stop from the media controls.
- [x] 5.3 Check on the phone and on Windows: "Phone" and "Wide window", "Narrow window on Windows", a station from each format in the starter list played from Browse, a logo that fails to load, Android's Back from Now playing to Browse and from Browse out of the app with the station still playing, and that the media notification and the media keys show and change the same state as the screens. Verify by listing each check and its result in the PR. Passed on 2026-11-28: all 14 starter stations played from Browse on Windows 11 and the Galaxy A73. The checks found two bugs, both fixed: a failed logo showed a broken-image icon, and the navigation bar covered the mini-player.
- [x] 5.4 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf` and the `dotnet format whitespace` check, then `openspec validate browse-and-now-playing`. Verify that all pass.

## Workflow follow-up

- Archive this change in the PR that finishes these tasks, and tick #28's row for the screens once it lands.
