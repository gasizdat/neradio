# Tasks

Groups 1 and 2 are the core, unit-tested in `Neradio.Core.Tests` on `MemoryFolder` and the fake engine. Groups 3 to 5 are the screens, with bUnit tests in `Neradio.UI.Tests` and a fake `IPicturePicker`. Group 6 is the app's platform code. Group 7 is checked by hand on Windows 11 and the Galaxy A73, and the PR lists each check with its result. Each spec scenario gets a test named after it that mirrors its WHEN/THEN, apart from those that only the hand checks can see.

## 1. Core: the library's saves

- [ ] 1.1 `UserLibrary`'s `Save` takes an undo. A failed `WriteAtomically` runs it, deletes a picture the change stored, and rethrows without raising `Changed`. Verify with user-library's "Save fails" and "Picture that can't be saved" for each changing method, using `MemoryFolder`'s failing write. Each test asserts that `Changed` isn't raised, and that the next successful save doesn't write the undone change.
- [ ] 1.2 `SetPicture` drops its `extension` parameter and names files `.png`. `ReadPicture` returns null for a file deleted between the check and the open. `Group.Id` becomes public. Verify with the existing picture tests, updated, and a test that `ReadPicture` returns null for a file that's gone.

## 2. Core: settings and the crossfade switch

- [ ] 2.1 Add `Settings`: `Crossfade`, on by default, and `SetCrossfade`, which writes `settings.json` through `IUserDataFolder`, and sets the value back and rethrows when the write fails. Register it in `AddNeradioCore`. Verify with settings' "On by default", "Restart", "Damaged settings" (not JSON, not an object, a mistyped value), "Disk full", and a test that an unknown key is ignored.
- [ ] 2.2 `Player` takes `Settings`, and `Play` calls `End()` in place of `End(_audible)` while the crossfade is off. Verify with playback's "Playing another station with the crossfade off", "Crossfade off" (the fake engine's `Leave()` isn't called, and the old audio is disposed at the switch), "Setting turned off during a crossfade", and "Turned on again". The existing crossfade tests pass unchanged.

## 3. Screens: the shell, routes and messages

- [ ] 3.1 Add the routes in design.md, the phone tab bar (Browse, Groups, Settings), the side bar's Groups, Settings and "Your groups", and Back and the top bar's title on the station page and a group's page. `Shell` awaits `GetStationsAsync()` and re-renders on `Changed`. Verify with bUnit tests for app-shell's "Side bar", "Groups in the side bar" (rendered while the library's load is still pending, which then completes, and the groups show; and again after a rename), "Back from a station page" (desktop), "Tab bar", "Station page on the phone", and "Back from a station page" (phone). The old "Only one tab screen" test goes, as its requirement is replaced.
- [ ] 3.2 Add `Messages` and its status region in `Shell`, gone after 4 seconds on `FakeTimeProvider`, and the helper that runs a library or settings call and shows "The change couldn't be saved." on `IOException` or `UnauthorizedAccessException`. Verify with "Change that couldn't be saved", and a test that a second message replaces the first.
- [ ] 3.3 Move the picture cache into `PictureUrls`, cleared on `Changed`, with the type table from design.md. Add `GroupLogo.razor`. Verify with tests that a replaced picture's URL is read again after `Changed`, that `PHOTO.JPG` gives `image/jpeg` and `logo.svg` gives `image/svg+xml`, and that a group without a picture shows its initials.

## 4. Screens: the star, the station page and its sheets

- [ ] 4.1 Add `Star.razor` to Browse's rows, the station page, Now playing and the desktop player bar, but not the phone's mini-player. Make the row's main part a link to the station page. Verify with group-screens' "Star a station", "Unstar a station", "Renamed Favorites" and "Mini-player on the phone", and browse's "Star and play on each row" and "Row opens the station page", plus station-page's "Buttons don't open the page". Also test that with a genre chosen and a search typed, a row opens its own station's page.
- [ ] 4.2 Add `StationPage.razor`: the head, the notes with "Reset name" and "Reset logo", the details, and `GroupChips.razor` with its remove buttons. It renders nothing until `GetStationsAsync` completes. Verify with each scenario of station-page's "What the station page shows", "Renamed and Your logo notes" and "Groups on the station page", with station-overrides' "Renamed station on its page" and "Reset removes the mark", and with a test that the page renders no control before the load completes.
- [ ] 4.3 Add `AddToGroupSheet`. Verify with each scenario of "Add to group sheet", including that a name of spaces creates nothing and shows the message.
- [ ] 4.4 Add `StationSheet` with the fake `IPicturePicker`. Verify with each scenario of "Name and logo sheet", and with user-library's "Picker cancelled" and "Not a picture". The Cancel test asserts that no picture is stored, and the failed-save test that the sheet stays open with its choice.
- [ ] 4.5 Now playing gets the star, `GroupChips` and the station page link. Verify with now-playing's "Groups of the playing station" and "Star on Now playing", station-page's "From Now playing", and the existing Now playing tests.

## 5. Screens: Groups, a group's page, and Settings

- [ ] 5.1 Add `Groups.razor` and `NewGroupSheet`. They render no group and no "New group" until the load completes. Verify with each scenario of "Groups screen" and "New group from the Groups screen", and user-library's "Change at start", as a test that no control renders before the load.
- [ ] 5.2 Add `GroupPage.razor` and `GroupSheet`. Verify with each scenario of "A group's page", "A group's name and logo sheet" and "Deleting a group from its sheet", including "Back to a deleted group's page".
- [ ] 5.3 Add `SettingsPage.razor` with the crossfade switch, through the helper in 3.2. Verify with "Open Settings", "Turned off", as a test that the switch calls `SetCrossfade(false)`, and "Disk full", as a test that the switch shows on again with the message.

## 6. App

- [ ] 6.1 Add the target-size helper to `Neradio.UI`. Verify with user-library's "Large picture" (4000 by 3000 gives 512 by 384) and "Small picture" (200 by 100 stays), a portrait picture (3000 by 4000 gives 384 by 512), and a 5000 by 1 picture, which gives 512 by 1.
- [ ] 6.2 Implement `IPicturePicker` on both platforms, as design.md describes: `MediaPicker`, scaled with that helper with the EXIF orientation applied, as PNG. Register it in `MauiProgram`. Verify by building both apps, and by hand in 7.1.
- [ ] 6.3 `UserDataFolder.Delete` deletes only a file that exists, and `OpenRead` opens with `FileShare.Delete`. Verify by building both apps, and by hand in 7.1 with a `library.json` that names a picture and no `logos/`.
- [ ] 6.4 On Android, `Update` posts a notification for an inactive station only while it's still shown, and decodes the user's picture at once. Verify by building the Android app, and by hand in 7.1.

## 7. Hand checks

- [ ] 7.1 On Windows 11 and the Galaxy A73, check:
  - star a station from Browse, Now playing and its page, and see it in Favorites;
  - create a group from Groups and from "Add to group", add and remove stations, rename it, give it a picture, take the picture away, and delete it;
  - rename a station, give it a picture, the initials tile and its own logo again, and reset each from its page;
  - pick a large photo, and find a 512 px copy in `logos/`;
  - pick a portrait photo from the A73's camera (it shows upright), and a small PNG with transparency;
  - pick a damaged file named `.png`, which the picker offers but the app can't decode;
  - the A73's Browse rows fit with the `Edited` tag, the star and the play button;
  - the tab bar on the A73, and Android's Back from a station page and a group's page;
  - turn the crossfade off and hear a switch stop the old station at once, then turn it on and hear the fade, and both after a restart;
  - the media controls show a renamed station's new name and picture while it plays. On the A73, a swiped-away notification stays gone after renaming the stopped station and changing its picture;
  - a `library.json` that names a picture with no `logos/` folder: resetting that logo works, with no error;
  - everything is the same after a restart, and after installing a newer build over the installed one.
- [ ] 7.2 The CI run: `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, and `dotnet format whitespace` with `--verify-no-changes`, all clean.

## Workflow follow-up

- The PR that ticks 7.2 archives the change into `openspec/specs/`. It says `Fixes #58`, as the setting is the last of #58, and `Related: #10` and `Related: #60`. #10 stays open for the Playlists and Recordings screens.
