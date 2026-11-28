# Tasks

Groups 1 to 3 are the core, unit-tested in `Neradio.Core.Tests` on an in-memory `IUserDataFolder`. Each spec scenario gets a test named after it that mirrors its WHEN/THEN. Group 4 is the UI, with bUnit tests in `Neradio.UI.Tests`. Group 5 is the app's store and media controls. Group 6 is checked by hand on Windows 11 and the Galaxy A73, by editing `library.json`, as no control changes the data yet. The PR lists each check with its result.

## 1. Storage

- [ ] 1.1 Add `IUserDataFolder` (`OpenRead`, `WriteAtomically`, `Delete`, `Rename`, `List`) to `Neradio.Core.Stations`, and an in-memory fake in Core.Tests whose `WriteAtomically` can fail partway. Verify: the fake's own test, that a failed write leaves the old content.
- [ ] 1.2 Make `StationListReader.ReadEntry` internal and read `userName` and `userLogo` alongside it for stored entries. Write `library.json` as design.md describes. Verify with round-trip tests: one write, then one read, gives the same groups, order, stations and overrides; an out-of-range index is dropped from its group.
- [ ] 1.3 Unreadable data is renamed: not JSON, not an object, a missing or newer `version`. Verify with the "Unreadable data isn't overwritten" scenarios, that a first-run state results and the old file is kept under another name. Also verify that a picture in `logos/` that the set-aside file names is still on disk after the next start.

## 2. Groups

- [ ] 2.1 Add the user library service: Favorites first and never deleted, create, rename, delete, add and remove, the groups that contain a station, and the `Changed` event. It saves after each change. Register it in `AddNeradioCore`. Verify with a test for each `groups` scenario, including that deleting Favorites changes nothing and is not saved.
- [ ] 2.2 The user library builds one `KnownStations`: the list's stations from `StationLibrary` first, then the stored entries. A stored entry resolves to the list's `Station` when they match, and stored-only stations come after the list's. Browse reads its stations from the user library. Verify with:
  - the identity scenarios "Station gains an ID" and "Same station from another list";
  - the `user-library` scenarios "Station leaves its list" and "List changes the station";
  - browse's "Station that left its list".
- [ ] 2.3 Group pictures: copy the bytes into `logos/`, delete a replaced or removed one after the save, and on load delete files no group or station names. Verify with "Picture replaced" for a group, a deleted group's picture, and an orphan file present at a start whose `library.json` reads.

## 3. Station overrides

- [ ] 3.1 Add `UserName`, `UserLogo` and the shown name and logo to `Station`. Add rename, set the logo (a picture or the initials tile), reset the name and reset the logo to the library, with pictures handled as in 2.3. Verify with a test for each `station-overrides` scenario, apart from those of "show everywhere", which 4.1 and 5.2 cover, and with "Restart" and "App closed right after a change" from `user-library`.
- [ ] 3.2 Pin the identity cases: an override survives a list rename and a gained ID, and two stored entries merged by a list keep the first one's override. Verify with those three tests.

## 4. Screens

- [ ] 4.1 Switch Browse's rows, its search (`BrowseFilter`), Now playing, the player bar, the play button's label and `Logo.razor` to the shown name and logo. Show a picture as a cached `data:` URL, and re-render on `Changed`. Verify with bUnit tests:
  - "Renamed station in Browse";
  - "Renamed station playing" and "Renamed while playing", for Now playing and the player bar;
  - browse's "Search by the user's name" and "Renamed station's list name";
  - "Initials of the user's name";
  - app-shell's "The user's picture";
  - the initials tile in place of a list's logo;
  - each scenario of "The user's changes are marked": the `Edited` tag on Browse's rows, and the station list name on Now playing.

## 5. App

- [ ] 5.1 Implement `IUserDataFolder` over `FileSystem.AppDataDirectory`, with `WriteAtomically` writing a temporary file and moving it over the old one. Register it in `MauiProgram`. Verify by building both apps.
- [ ] 5.2 Both `MediaControls` show the name the app shows, and a picture from its bytes: `CreateFromStream` on Windows, a decoded `Bitmap` on Android. They refresh on the library's `Changed` as well as the player's events. Verify by building both apps, and by hand in 6.1.

## 6. Hand checks

- [ ] 6.1 On Windows 11 and the Galaxy A73, with a `library.json` written by hand, with two groups, a renamed station, one with a picture, and one with the initials tile, check:
  - Browse, search, Now playing, the player bar and the media controls show the user's names and logos;
  - Browse's rows mark the changed stations as `Edited`, and fit the A73's width with the tag;
  - the data is the same after a restart;
  - the data is the same after installing a newer build over the installed one;
  - a damaged file is set aside and the app starts with Favorites only.
- [ ] 6.2 The CI run: `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, and `dotnet format whitespace` with `--verify-no-changes`, all clean.

## Workflow follow-up

- The PR that ticks 6.2 archives the change into `openspec/specs/`, says `Fixes #6`, and mentions #60.
