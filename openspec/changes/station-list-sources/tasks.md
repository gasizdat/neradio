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
  - unnamed copies are swept at start, only once the index was read (a missing one counts) and
    while none is set aside;
  - an unreadable index is set aside;
  - `PrepareFileAsync` reads the picked stream with the cap, writes the copy, and returns a
    prepared list or each failure of design.md's results. `ListSources` takes no `UserLibrary`.

  Verify with:
  - "Original file deleted" and "Offline start", across two instances over one `MemoryFolder`;
  - a test that a copy without an entry is deleted at start, also when `lists.json` doesn't exist;
  - a test that a damaged `lists.json` is set aside, the app starts with no lists of the user's,
    and every copy is kept; restoring the set-aside index brings the lists back;
  - a test that a list whose copy can't be saved isn't added;
  - "File that can't be read", with a stream whose read throws `IOException`;
  - "List without stations";
  - a test that a prepared list holds its parsed stations and its bytes' hash.
- [ ] 2.2 `PrepareUrlAsync`: http and https only, with a 60 s timeout, and the body capped at
  32 MB while it's read. `ConditionalDownload` gets the "too large" outcome. Verify with "List
  from a web address", "Address that isn't a web address" and "Offline", and tests that the
  timeout adds nothing and that a body over 32 MB stops at the cap and is reported as too large,
  not as couldn't be downloaded.
- [ ] 2.3 Name each list as list-sources' "Station lists screen" says. Verify with tests for a
  file's name, a URL's last path segment, and a URL with no path.

## 3. Core: lists in the library

- [ ] 3.1 `UserLibrary.LoadAsync` reads the catalog's stations, then each list's copy in index order,
  off the caller's thread. It records each source's stations in the source's order, and a station
  is listed while any source has it. Verify with:
  - "Two lists", through `UserLibrary.GetShownAsync()`'s order (design.md's "Browse's order isn't the
    index order");
  - "Station already in the catalog" and "Station the user renamed";
  - a test that a list whose copy can't be read is skipped for that start, and kept.
- [ ] 3.2 `UserLibrary.AddList(prepared)`, synchronous: it checks "already there" (same URL by
  `StreamUrl.Normalize`'s rules, or the same hash as a list's copy), has `ListSources` write the
  index, and only then appends the list's new stations. It returns the counts of new and known
  ones over the list's distinct stations, and raises `ListsChanged` (renamed from
  `StationsAdded`), then `Changed`. Verify with:
  - the scenarios of 3.1 for a list added at run time;
  - "List added before the first catalog", "Station a first catalog shares with an added list"
    and "List added while a removed list's station is shown";
  - "List removed and added again", "Same file twice" and "Same address twice";
  - a test that a list with two entries for one station counts it once;
  - a test that `AddList` reads no file from the data folder;
  - a test that an index write that fails deletes the new copy, adds no station to
    `KnownStations`, and gives no matched station an ID;
  - a test that every station's index from before still names the same station after.
- [ ] 3.3 `UserLibrary.RemoveList(entry)`, synchronous: it unmarks the stations no other source
  has, keeps every station in `KnownStations`, has the index written and then the copy deleted,
  and raises `ListsChanged`. Add `UserLibrary.IsShown(station)`: listed, or in the user's data.
  Verify with:
  - "Remove a list", "Station another list has", "Station two lists share" and "Removed for good";
  - "Removal that can't be saved": the list, its copy and its stations stay;
  - "Removal message", for a list with grouped and renamed stations and for one with neither;
  - a test that an index from before the removal still names the same station;
  - a test that a removed list's station, which the user renamed, is still shown.

- [ ] 3.4 `UserLibrary.CreateGroup` takes the group's stations, saved with the group in one write,
  and the list's group name drops `.json.gz` or `.json`. Verify with "Accept the offer", "Group
  with a known station", "Group after an update", "Group that can't be saved" and "List removed,
  group kept", and a test that the existing callers' single-station groups are unchanged.

## 4. Core and app: updates

- [ ] 4.1 Move `CatalogUpdater`'s request into `ConditionalDownload`, as design.md says, with no
  change in behavior. Verify that `CatalogUpdaterTests` pass unchanged.
- [ ] 4.2 `ListSources` checks each list from a web address by the catalog's rules: at most once a
  day, with the list's ETag only while its copy was read this start, replacing the copy only when
  the reader accepts the download. The check is split into a snapshot, the downloads, and applying
  the results. Verify with:
  - "List changed" and "Check fails";
  - a test that an unchanged list sends its ETag and keeps its copy on a 304;
  - a test that a list whose copy couldn't be read is downloaded without the ETag;
  - a test that a list that grew past 32 MB keeps its copy and records its check time, so it
    isn't downloaded again that day;
  - the two races in design.md's "Who writes `lists.json`": a list removed during a check that
    then answers stays removed, and its new copy is deleted; a list added during a check is still
    there once the check's result is applied.
- [ ] 4.3 Add `IUiThread` and `StartupUpdates` in Core, as design.md says, implement `IUiThread` in
  `Neradio.App` with `MainThread`, and make `App`'s `UpdateCatalogAsync` a call to
  `StartupUpdates`. Verify in Core.Tests, with a fake `IUiThread`:
  - that the snapshot, the take-in and the results are each applied through `IUiThread`;
  - that a list's check without an answer doesn't delay a first catalog's take-in;
  - that it doesn't delay `UserLibrary.GetStationsAsync` either.
- [ ] 4.4 Build both apps: `dotnet build Neradio.slnx`. Run `Neradio.Core.Tests`, then the full
  `dotnet test --solution Neradio.Tests.slnf`, and verify that everything passes.

## 5. Screens: Station lists

- [ ] 5.1 Add the "Station lists" row to Settings, with the count of the user's lists. Verify with
  "Open Settings" and "Open Station lists".
- [ ] 5.2 Add the Station lists page at `/settings/lists`, as design.md's "Screens" says, and its
  screen in `Shell`: `Parse`, `Title`, the Back button's test and the `section` that highlights a
  tab. Verify with:
  - "Catalog and one list" and "No lists of the user's";
  - a test that the starter list's count shows until the catalog comes;
  - a test that the page's top bar reads "Station lists", with Settings highlighted and a Back
    button that returns to Settings;
  - a test that the page offers no add or remove until the library has loaded.
- [ ] 5.3 Add the "Add a list" sheet, over `IListFilePicker` and the web address field, with a
  message for each result of `PrepareFileAsync`, `PrepareUrlAsync` and `AddList`. Verify with:
  - "Plain list", "File that isn't a list", "Picker cancelled", "File that can't be read",
    "List from a web address", "Address that isn't a web address", "Offline", "Same address
    twice" and "Huge file", at the screen's level;
  - a test that the sheet's field and buttons are disabled while a download runs.
- [ ] 5.4 The "added" message offers "Make a group '<name>'", as design.md's "A group from an
  added list" says. Verify with "Accept the offer", "Decline the offer" and "Group that can't be
  saved", at the screen's level.
- [ ] 5.5 Each list's remove button removes it, and says so. Verify with "Remove a list" and
  "Removal that can't be saved", at the screen's level, and a test that the catalog's row has no
  remove button.

## 6. Screens: Browse, the station page and export

- [ ] 6.1 Browse lists `GetShownAsync()`'s stations in its order, with each row's route still its index
  in `GetStationsAsync()`, and reads them again on `ListsChanged`. Verify with:
  - browse's "Stations of a list the user added" and "Station of a removed list";
  - "Station that left its list" and "Same order as the list", which pass unchanged.
- [ ] 6.2 The station page's note becomes the "no longer in a list" note. Verify with "Station left
  the catalog", "Station of a removed list", "Renamed station of a removed list, in no group",
  "Station in the catalog" and "Station in a list the user added".
- [ ] 6.3 The group page gets "Export", which writes to `IListFilePicker.ChooseTargetAsync`'s target,
  deletes the target on a failed write when it's new, and says whether it was saved. Verify with:
  - "Export on a group's page", "Export a group", "Dialog's file name" and "Dialog cancelled";
  - with a fake target, tests that a write that fails deletes a new target, keeps one that isn't
    new, and says so; and that a write that succeeds deletes nothing;
  - a test that the file's name replaces the characters Windows doesn't allow.
- [ ] 6.4 The group's page draws its rows with `Virtualize`, as Browse does. Verify with "Large
  group", and with group-screens' existing scenarios, which pass unchanged.

## 7. The platform pickers

- [ ] 7.1 Implement `IListFilePicker` on Windows: `FilePicker` to pick, with read errors wrapped as
  `IOException`, and `FileSavePicker` with the window's handle to save. Check whether the dialog
  creates the file, empty, on Save; `IsNew` compares the file's `DateCreated` with when the dialog
  opened. Verify with 8.1's app tests.
- [ ] 7.2 Implement `IListFilePicker` on Android: `ActionCreateDocument` to save, with `IsNew`
  always true and `DeleteAsync` through `DocumentsContract.DeleteDocument`. To pick, check whether
  MAUI's `FilePicker` copies the whole file into the cache before it returns; if it does, open the
  content URI through `ContentResolver.OpenInputStream` instead, as design.md says. Read errors
  are wrapped as `IOException`. Verify with 8.1's app tests.
- [ ] 7.3 Register both in `MauiProgram`, and build both apps with `dotnet build Neradio.slnx`.

## 8. The apps

- [ ] 8.1 App tests on Windows and the A73 (`NERADIO_APP_TESTS=windows,phone`) verify that:
  - a list added from the test server's web address shows its stations in Browse, and still does
    after a restart with the server stopped;
  - accepting the offer after adding a list creates its group, listed on Groups;
  - removing it takes its ungrouped stations out of Browse, and keeps a starred one in Favorites;
  - a list picked through the system's file picker is added: on Windows through window messages,
    and on the A73 from Downloads through `uiautomator`, as the photo picker is driven;
  - an export saved through the system's save dialog reads back as the group's stations, on both;
  - on Windows, an export to a new file that can't be written leaves no file behind;
  - on the A73, a target's `DeleteAsync` removes the document `ActionCreateDocument` created,
    which, with 6.3's tests of the shared write-and-delete, covers a failed export there. A write
    that fails can't be caused on demand through DocumentsUI.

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
