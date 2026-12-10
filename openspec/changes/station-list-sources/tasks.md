# Tasks

How this list is split:
- **Groups 1 to 4** are the core, unit-tested in `Neradio.Core.Tests` on `MemoryFolder`,
  `FakeHttp` and `FakeTimeProvider`.
- **Groups 5 and 6** are the screens, with bUnit tests in `Neradio.UI.Tests`.
- **Group 7** is the platform pickers.
- **Group 8** is the app tests and the hand checks, on Windows 11 and the Galaxy A73. The PR lists
  each one with its result.

Each spec scenario gets a test named after it that mirrors its WHEN/THEN, apart from those only a
hand check can see.

## 1. Core: reading and writing lists

- [ ] 1.1 Read a list from bytes, plain or gzipped by its first two bytes, with a 32 MB cap before
  and after unpacking that counts the bytes read. Verify with:
  - "Plain list", "Gzipped list" and "File that isn't a list", at the reader's level;
  - "Huge file";
  - a test that a gzip stream unpacking past 32 MB stops at the cap, without reading on.
- [ ] 1.2 Add `StationListWriter`, as design.md's "Export writes the shared format" says. Verify
  with:
  - "Renamed station" and "Station with the user's picture";
  - a test that every field the reader knows comes back through `StationListReader`;
  - a test that a station without an ID, genres or country is written without them.

## 2. Core: the stored lists

- [ ] 2.1 Add `ListSources`, with `lists.json` and the copies under `lists/`, as design.md's
  "Stored lists" says:
  - each entry names its copy in `file`, and the copy is written before the index;
  - unnamed copies are swept at start;
  - an unreadable index is set aside.

  Verify with:
  - "Original file deleted" and "Offline start", across two instances over one `MemoryFolder`;
  - a test that a copy without an entry is deleted at start;
  - a test that a damaged `lists.json` is set aside, and the app starts with no lists of the
    user's;
  - a test that a list whose copy can't be saved isn't added;
  - "Same file twice" and "List without stations".
- [ ] 2.2 Add from a URL: http and https only, compared by `StreamUrl.Normalize`'s rules, with a
  60 s timeout. Verify with "List from a web address", "Address that isn't a web address",
  "Offline" and "Same address twice", and a test that the timeout adds nothing.
- [ ] 2.3 Name each list as list-sources' "Station lists screen" says. Verify with tests for a
  file's name, a URL's last path segment, and a URL with no path.

## 3. Core: lists in the library

- [ ] 3.1 `UserLibrary.LoadAsync` reads the catalog's stations, then each list's copy in index order,
  off the caller's thread. It records each list's stations, and a station is listed while any list
  has it. Verify with:
  - "Two lists", through `UserLibrary.GetShownAsync()`'s order (design.md's "Browse's order isn't the
    index order");
  - "Station already in the catalog" and "Station the user renamed";
  - a test that a list whose copy can't be read is skipped for that start, and kept.
- [ ] 3.2 Adding a list while the app runs appends its new stations, returns the counts of new and
  known ones, and raises `ListsChanged` (renamed from `StationsAdded`), then `Changed`. Verify
  with:
  - the scenarios of 3.1 for a list added at run time;
  - "List added before the first catalog" and "List added while a removed list's station is shown";
  - a test that every station's index from before still names the same station after.
- [ ] 3.3 Removing a list unmarks the stations no other list has, keeps every station in
  `KnownStations`, deletes the copy and the entry, and raises `ListsChanged`. Add
  `UserLibrary.IsShown(station)`: listed, or in the user's data. Verify with:
  - "Remove a list", "Station another list has" and "Removed for good";
  - a test that an index from before the removal still names the same station;
  - a test that a removed list's station, which the user renamed, is still shown.

## 4. Core and app: updates

- [ ] 4.1 Move `CatalogUpdater`'s request into `ConditionalDownload`, as design.md says, with no
  change in behavior. Verify that `CatalogUpdaterTests` pass unchanged.
- [ ] 4.2 `ListSources` checks each list from a web address by the catalog's rules: at most once a
  day, with the list's ETag only while its copy was read this start, replacing the copy only when
  the reader accepts the download. Verify with:
  - "List changed" and "Check fails";
  - a test that an unchanged list sends its ETag and keeps its copy on a 304;
  - a test that a list whose copy couldn't be read is downloaded without the ETag;
  - the two races in design.md's "Who writes `lists.json`": a list removed during a check that
    then answers stays removed, and its new copy is deleted; a list added during a check is still
    there once the check's result is applied.
- [ ] 4.3 `App` checks the lists after the catalog, on the same thread-pool task. Verify with a test
  that a list's check without an answer doesn't delay `UserLibrary.GetStationsAsync`.
- [ ] 4.4 Build both apps: `dotnet build Neradio.slnx`. Run `Neradio.Core.Tests`, then the full
  `dotnet test --solution Neradio.Tests.slnf`, and verify that everything passes.

## 5. Screens: Station lists

- [ ] 5.1 Add the "Station lists" row to Settings, with the count of the user's lists. Verify with
  "Open Settings" and "Open Station lists".
- [ ] 5.2 Add the Station lists page at `/settings/lists`, as design.md's "Screens" says. Verify with
  "Catalog and one list" and "No lists of the user's", and a test that the starter list's count
  shows until the catalog comes.
- [ ] 5.3 Add the "Add a list" sheet, over `IListFilePicker` and the web address field, with a
  message for each result of `AddListAsync`. Verify with:
  - "Plain list", "File that isn't a list", "Picker cancelled", "List from a web address",
    "Address that isn't a web address", "Offline", "Same address twice" and "Huge file", at the
    screen's level;
  - a test that the sheet's field and buttons are disabled while a download runs.
- [ ] 5.4 Each list's remove button removes it, and says so. Verify with "Remove a list", at the
  screen's level, and a test that the catalog's row has no remove button.

## 6. Screens: Browse, the station page and export

- [ ] 6.1 Browse lists `GetShownAsync()`'s stations in its order, with each row's route still its index
  in `GetStationsAsync()`, and reads them again on `ListsChanged`. Verify with:
  - browse's "Stations of a list the user added" and "Station of a removed list";
  - "Station that left its list" and "Same order as the list", which pass unchanged.
- [ ] 6.2 The station page's note becomes the "no longer in a list" note. Verify with "Station left
  the catalog", "Station of a removed list", "Station in the catalog" and "Station in a list the
  user added".
- [ ] 6.3 The group page gets "Export", which writes through `IListFilePicker.SaveAsync`, and says
  whether it was saved. Verify with:
  - "Export on a group's page", "Export a group", "Dialog's file name" and "Dialog cancelled";
  - a test that a save that fails says so;
  - a test that the file's name replaces the characters Windows doesn't allow.

## 7. The platform pickers

- [ ] 7.1 Implement `IListFilePicker` on Windows: `FilePicker` to pick, and `FileSavePicker` with the
  window's handle to save. Verify with 8.1's app tests.
- [ ] 7.2 Implement `IListFilePicker` on Android: `FilePicker` to pick, and `ActionCreateDocument`
  to save, deleting the document when the write fails. Verify with 8.1's app tests.
- [ ] 7.3 Register both in `MauiProgram`, and build both apps with `dotnet build Neradio.slnx`.

## 8. The apps

- [ ] 8.1 App tests on Windows and the A73 (`NERADIO_APP_TESTS=windows,phone`) verify that:
  - a list added from the test server's web address shows its stations in Browse, and still does
    after a restart with the server stopped;
  - removing it takes its ungrouped stations out of Browse, and keeps a starred one in Favorites;
  - a list picked through the system's file picker is added: on Windows through window messages,
    and on the A73 from Downloads through `uiautomator`, as the photo picker is driven;
  - an export saved through the system's save dialog reads back as the group's stations, on both.

  Run the full suite and list the results in the PR.
- [ ] 8.2 By hand, on the A73, and listed in the PR:
  - adding a list from Google Drive;
  - "Export added on another device": an export from Windows, added on the A73.

## Workflow follow-up

- `UserStory.md`: the proposal's PR marks Q9 and Q12 Resolved, with the owner's answers.
- Once the proposal's PR merges, #97's station lists proposal row is ticked with it, and **Now:**
  moves to the next row.
- The PR that finishes the tasks archives the change, and ticks #97's station lists
  implementation row.
