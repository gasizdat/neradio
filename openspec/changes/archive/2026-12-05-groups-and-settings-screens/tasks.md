# Tasks

Groups 1 and 2 are the core, unit-tested in `Neradio.Core.Tests` on `MemoryFolder` and the fake engine. Groups 3 to 5 are the screens, with bUnit tests in `Neradio.UI.Tests` and a fake `IPicturePicker`. Group 6 is the app's platform code. Group 7 is checked by hand on Windows 11 and the Galaxy A73, and the PR lists each check with its result. Each spec scenario gets a test named after it that mirrors its WHEN/THEN, apart from those that only the hand checks can see.

Every new page in groups 4 and 5 calls `neradio.scrollToTop` on its first render, as Now playing does, since all screens share `.main`'s scroll. Each page's task includes a bUnit test that it does, as `NowPlayingTests` has.

## 1. Core: the library's saves

- [x] 1.1 Add `SaveFailedException`. `UserLibrary`'s `Save` takes an undo. A picture write or a `library.json` write that throws `IOException` or `UnauthorizedAccessException` runs the undo, deletes a picture the change stored, and throws `SaveFailedException`, without raising `Changed`. Once `library.json` is written, `Changed` is raised, and a failed delete of the old picture is left to the sweep. Verify with user-library's "Save fails" and "Picture that can't be saved" for each changing method, using `MemoryFolder`'s failing write. Each test asserts that `Changed` isn't raised, and that the next successful save doesn't write the undone change. Also verify that a `Changed` handler that throws, and a delete that fails, don't make a saved change throw `SaveFailedException`.
- [x] 1.2 Replace `Rename`, `SetPicture`, `ShowInitials` and `RemovePicture` with `Edit(Station, name, logo)` and `Edit(Group, name, logo)`, and give `CreateGroup` a station to add, each saving once, as design.md describes. Pictures are PNG bytes, named `.png`. Verify with #65's rename, picture and initials tests moved to the `Edit` methods, and with tests that:
  - a failed save undoes both the name and the logo;
  - `CreateGroup` with a station whose save fails leaves no group;
  - `Edit(Favorites, "Favorites", …)`, or the same name with spaces around it, stores no name.
- [x] 1.3 `ReadPicture` returns null for a picture it can't read: one gone between the check and the open, or one whose read throws `IOException` or `UnauthorizedAccessException`. `Group.Id` becomes public. Reading `library.json` gives a group whose ID repeats an earlier one a new ID. Verify with a test for each of `ReadPicture`'s failures on `MemoryFolder`, and with a file holding two groups with one ID, which reads as two groups with two IDs, each written back as read.

## 2. Core: settings and the crossfade switch

- [x] 2.1 Add `Settings`: `Crossfade`, on by default, read from `settings.json` in its constructor, and `SetCrossfade`, which writes the file through `IUserDataFolder`, and sets the value back and throws `SaveFailedException` when the write fails. Register it in `AddNeradioCore`. Verify with settings' "On by default", "Restart", "Damaged settings" (not JSON, not an object, a mistyped value, and a file whose open throws `IOException`), "Disk full", and a test that an unknown key is ignored.
- [x] 2.2 `Player` takes `Settings`, and `Play` calls `End()` in place of `End(_audible)` while the crossfade is off. Verify with playback's "Playing another station with the crossfade off", "Crossfade off" (the fake engine's `Leave()` isn't called, and the old audio is disposed at the switch), "Setting turned off during a crossfade", and "Turned on again". The existing crossfade tests pass unchanged.

## 3. Screens: the shell, routes and messages

- [x] 3.1 Add the routes in design.md, the phone tab bar (Browse, Groups, Settings), the side bar's Groups, Settings and "Your groups", and Back and the top bar's title on the station page and a group's page. `Shell` awaits `GetStationsAsync()` and re-renders on `Changed`. Verify with bUnit tests for app-shell's "Side bar", "Groups in the side bar" (rendered while the library's load is still pending, which then completes, and the groups show; and again after a rename), "Back from a station page" (desktop), "Tab bar", "Station page on the phone", "Now playing keeps its title", "Renamed while its page is shown", "Mini-player opens Now playing", and "Back from a station page" (phone). The old "Only one tab screen" test goes, as its requirement is replaced. Port the CSS listed in design.md, with the phone grid's `tabs` row, three tab columns and the safe-area inset on the tab bar. Check the CSS by hand in 7.1, as bUnit doesn't lay out.
- [x] 3.2 Add `Messages` and its status region in `Shell`, gone after 4 seconds on `FakeTimeProvider`, and the helper that runs a library or settings call and shows "The change couldn't be saved." on `SaveFailedException` only. Verify with "Change that couldn't be saved". Also verify that a second message shown 3 seconds after the first replaces it, and is still shown 2 seconds after that, past the first one's deadline, and gone 4 seconds after it was shown.
- [x] 3.3 Move the picture cache into `PictureUrls`, cleared on `Changed`, with the type table and fallback from design.md. Add `GroupLogo.razor`. Verify with tests that:
  - a replaced picture's URL is read again after `Changed`;
  - `PHOTO.JPG` gives `image/jpeg`, `logo.svg` gives `image/svg+xml`, and `cover.BMP` gives `image/bmp`;
  - a picture named without an extension shows the initials tile and no `<img>`;
  - a picture that `ReadPicture` can't read shows the initials tile;
  - a group without a picture shows its initials.
## 4. Screens: the star, the station page and its sheets

- [x] 4.1 Add `Star.razor` to Browse's rows, the station page, Now playing and the desktop player bar, but not the phone's mini-player. Make the row's logo, name and details one link to the station page. Verify with group-screens' "Star a station", "Unstar a station", "Renamed Favorites" and "Mini-player on the phone", and browse's "Star and play on each row" and "Row opens the station page", plus station-page's "Logo opens the page" and "Buttons don't open the page". Also test that with a genre chosen and a search typed, a row opens its own station's page.
- [x] 4.2 Add `StationPage.razor`: the head, the notes with "Reset name" and "Reset logo", the details, and `GroupChips.razor` with its remove buttons. It renders nothing until `GetStationsAsync` completes. Verify with each scenario of station-page's "What the station page shows", "Renamed and Your logo notes" and "Groups on the station page", with station-overrides' "Renamed station on its page" and "Reset removes the mark", with a test that the page renders no control before the load completes, and with the scroll test.
- [x] 4.3 Add `AddToGroupSheet`. "Create and add" makes one `CreateGroup` call with the station. Verify with each scenario of "Add to group sheet", including that a name of spaces creates nothing and shows the message, and that "Create and add that can't be saved" leaves no group.
- [x] 4.4 Add `StationSheet` with the fake `IPicturePicker`. Save makes one `Edit` call. Verify with each scenario of "Name and logo sheet", and with user-library's "Picker cancelled" and "Not a picture". The Cancel test asserts that no picture is stored. "Save that can't be saved" asserts that neither the name nor the logo changed, and that the sheet stays open with both choices.
- [x] 4.5 Now playing gets the star, `GroupChips` and the station page link. Verify with now-playing's "Groups of the playing station" and "Star on Now playing", station-page's "From Now playing", and the existing Now playing tests.
- [x] 4.6 Move the station page's and Now playing's bodies into `StationView.razor`, as design.md describes, with Now playing's large logo and the station page's notes, and drop the station page link and Now playing's heading. `Shell` titles Now playing by the selected station. Verify with station-page's "What the station page shows", including "Page of a station that isn't playing" and "Page of the playing station", now-playing's "Name and logo on Now playing" and "Station's name as the heading", app-shell's "Now playing's title", "Now playing before any station" and "Mini-player opens Now playing", station-overrides' "Renamed station on Now playing" and "Reset removes the mark", and the existing station page and Now playing tests, without "From Now playing".

## 5. Screens: Groups, a group's page, and Settings

- [x] 5.1 Add `Groups.razor` and `NewGroupSheet`. They render no group and no "New group" until the load completes. Verify with each scenario of "Groups screen" and "New group from the Groups screen", and user-library's "Change at start", as a test that no control renders before the load, and with the scroll test.
- [x] 5.2 Add `GroupPage.razor` and `GroupSheet`. Save makes one `Edit` call. Verify with each scenario of "A group's page", "A group's name and logo sheet" and "Deleting a group from its sheet", including "Back to a deleted group's page" and "Save that can't be saved". Also verify that saving Favorites' sheet with only a new picture leaves Favorites with no name of the user's, that a row's logo opens the station page, and with the scroll test.
- [x] 5.3 Add `SettingsPage.razor` with the crossfade switch, through the helper in 3.2. Verify with "Open Settings", "Turned off", as a test that the switch calls `SetCrossfade(false)`, "Disk full", as a test that the switch shows on again with the message, and the scroll test.

## 6. App

- [x] 6.1 Add the target-size helper to `Neradio.UI`. Verify with user-library's "Large picture" (4000 by 3000 gives 512 by 384) and "Small picture" (200 by 100 stays), a portrait picture (3000 by 4000 gives 384 by 512), and a 5000 by 1 picture, which gives 512 by 1.
- [x] 6.2 Implement `IPicturePicker` on both platforms, as design.md describes: `MediaPicker`, then PNG.
  - On Windows, the helper's size for the stored frame goes into `BitmapTransform`, and the EXIF orientation is applied after it.
  - On Android, the decode is sampled from the bounds, then scaled and turned.

  Register it in `MauiProgram`. Verify by building both apps, and by hand in 7.1.
- [x] 6.3 `UserDataFolder.Delete` deletes only a file that exists, `OpenRead` opens with `FileShare.Delete`, and `WriteAtomically` deletes its `.tmp` file when it fails. Update `IUserDataFolder`'s contract comment to say a failed write leaves no partial file. Verify by building both apps, and by hand in 7.1 with a `library.json` that names a picture and no `logos/`.
- [x] 6.4 On Android, `Update` posts a notification for an inactive station only while it's still shown, and decodes the user's picture at once. A picture that doesn't decode shows no logo. Verify by building the Android app, and by hand in 7.1.
## 7. Hand checks

- [x] 7.1 On Windows 11 and the Galaxy A73, check:
  - star a station from Browse, Now playing and its page, and see it in Favorites;
  - create a group from Groups and from "Add to group", add and remove stations, rename it, give it a picture, take the picture away, and delete it;
  - rename a station, give it a picture, the initials tile and its own logo again, and reset each from its page;
  - pick a large photo, and find a 512 px copy in `logos/`. On the A73, pick its largest camera photo, and the app doesn't run out of memory;
  - pick a portrait photo from the A73's camera, on the A73 and, copied over, on Windows: it shows upright and not squashed. Pick a small PNG with transparency too;
  - pick a damaged file named `.png`, which the picker offers but the app can't decode;
  - the A73's Browse rows fit with the `Edited` tag, the star and the play button;
  - the tab bar on the A73, three tabs across, with the gesture bar's inset once, and Android's Back from a station page and a group's page;
  - the station page, a group's page, the sheets, the side bar's groups and the message lay out as in the concept demo, in both layouts, except that Now playing and a station's page look the same, with Now playing's large logo;
  - the A73 uses the phone layout in portrait and the desktop layout in landscape, and a Windows window switches at 850 px. With a group's sheet open, choosing another group in the side bar opens that group's page at its top, with no sheet;
  - scroll Browse down and open a station's page: it opens at its top;
  - turn the crossfade off and hear a switch stop the old station at once, then turn it on and hear the fade, and both after a restart;
  - the media controls show a renamed station's new name and picture while it plays. On the A73, a swiped-away notification stays gone after renaming the stopped station and changing its picture;
  - a `library.json` that names a picture with no `logos/` folder: resetting that logo works, with no error;
  - everything is the same after a restart, and after installing a newer build over the installed one.

  The app tests (#79) check all but three of these. The other three were checked by hand in #60's row: the screenshots against the concept demo, and the sound from each device's own output, both passed. The swiped-away notification can't happen on the A73: its shade shows no card for a stopped station, so there's none to swipe. After a rename and a new logo, the shade still showed none.
- [x] 7.2 The CI run: `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, and `dotnet format whitespace` with `--verify-no-changes`, all clean.

## Workflow follow-up

- The PR that ticks 7.2 archives the change into `openspec/specs/`. It says `Fixes #58`, as the setting is the last of #58, and `Related: #10` and `Related: #60`. #10 stays open for the Playlists and Recordings screens.
