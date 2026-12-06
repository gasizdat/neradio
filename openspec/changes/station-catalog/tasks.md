# Tasks

How this list is split:
- **Group 1** is the catalog repository, `gasizdat/neradio-catalog`. It's tested there, on fixture
  files cut from IPRD's data.
- **Groups 2 to 4** are the core, unit-tested in `Neradio.Core.Tests` on `MemoryFolder`, a fake
  `HttpMessageHandler` (as `FakeHttp`) and `FakeTimeProvider`.
- **Groups 5 and 6** are the screens, with bUnit tests in `Neradio.UI.Tests`.
- **Group 7** is the app tests and the hand checks, on Windows 11 and the Galaxy A73. The PR lists
  each one with its result.

Each spec scenario gets a test named after it that mirrors its WHEN/THEN, apart from those that only
the hand checks can see.

## 1. The catalog repository

- [ ] 1.1 The owner creates the public repository `gasizdat/neradio-catalog`. Add:
  - `LICENSE`: MIT, with neradio's copyright line and "Copyright (c) 2025 IPRD Contributors";
  - `README.md`: the source, the update URL, what's kept and dropped, and that stations are
    reported to IPRD.

  Verify that GitHub shows the license as MIT.
- [x] 1.2 Write `build/build.cs`, a file-based app run with `dotnet run build/build.cs`. Given IPRD's
  `catalog.json` and the last `ids.json`, it writes `stations.json` and the new `ids.json`, as
  design.md's "What the build keeps and writes" and "IDs from one release to the next" say. Verify
  with fixtures in `build/fixtures/`, run by `dotnet run build/build.cs -- --test`, for each of
  station-catalog's scenarios:
  - "Failed stream check", "Unchecked station" and "Same stream twice in IPRD";
  - "Station from a country file";
  - "Unchanged station", "Station moves to another URL", "Two stations with one name", "Two new
    stations with one name", "Name match ignores letter case" and "New station";
  - a test that the same input in a different order gives the same IDs.

  Also verify that:
  - an input without a `stations` array, or whose streams have no `reliability`, makes the build
    fail with a non-zero exit;
  - the output reads in `Neradio.Core`'s `StationListReader` with every station kept, checked with
    a one-off test run against a full build.
- [ ] 1.3 Add `.github/workflows/build.yml`. It runs weekly on Thursdays and by hand:
  - it reads IPRD at the commit `main` points to, and runs the build and its `--test`;
  - when `stations.json` differs from the latest release's, it commits `ids.json` and publishes a
    release tagged with the date, with `stations.json.gz` and IPRD's commit in its notes;
  - otherwise it publishes nothing.

  Verify by running it by hand twice. The first run publishes a release whose
  `…/releases/latest/download/stations.json.gz` unpacks to a list that `StationListReader` accepts
  ("Published catalog is a station list"). The second publishes nothing, and the asset's ETag is
  unchanged.

## 2. Core: the stored catalog

- [ ] 2.1 `StationLibrary` reads `catalog.json.gz` from `IUserDataFolder` through `GZipStream`
  when it exists and the reader accepts it, and the starter list from `IStationListFile` otherwise.
  It exposes which of the two it read. Verify with:
  - "Start with a stored catalog";
  - "First run offline";
  - a test that a stored file that isn't gzip, or isn't a station list, falls back to the starter
    list.

## 3. Core: checking and downloading

- [ ] 3.1 Add `CatalogUpdater`, with the catalog's URL as a constant, and its state in
  `catalog.state.json`. It checks only when the last successful check is 24 hours old or more, or
  missing. Verify with:
  - "Second start in a day", "Next day" and "Offline start";
  - a test that a damaged `catalog.state.json` counts as no check and no ETag.
- [ ] 3.2 Send `If-None-Match` with the stored ETag. On 304, save only the check time. On 200, write
  the body to a temporary file, read it, and keep it only if the reader accepts it, as design.md
  says. Verify with:
  - "Catalog unchanged" and "Catalog changed", where the request carries the stored ETag;
  - "Unreadable download", which keeps the old `catalog.json.gz` byte for byte and the old ETag,
    saves the check time, and doesn't download again 23 hours later;
  - "Interrupted download" (the fake handler's body throws partway through), which keeps the old
    `catalog.json.gz` byte for byte and the old state;
  - a test that a 500 leaves the state unchanged;
  - a test that the 60-second timeout counts as a failed check.

## 4. Core and app: taking the first catalog in

- [ ] 4.1 `UserLibrary` takes a newly downloaded list when the library was read from the starter
  list. It adds the list's stations to `KnownStations` in order and raises `StationsAdded`, then
  `Changed`. A catalog downloaded while a stored catalog was read isn't taken in. Verify with:
  - "First catalog", with a station playing on the fake engine that keeps playing;
  - "Later catalog";
  - "User's data survives", for a renamed starter station that the catalog lists with an ID;
  - "Favorite leaves the catalog", across two `UserLibrary` instances over one `MemoryFolder`;
  - a test that the station's page index from before is still the same station after.
- [ ] 4.2 Add `UserLibrary.IsListed(station)`, backed by a set: true for the stations a list gave,
  including those a first catalog added, and false for those known only from the user's data.
  Verify with a test for each case, including a station known only from the user's data that comes
  before a first catalog's stations in `GetStationsAsync`'s order.
- [ ] 4.3 Register `CatalogUpdater` in `AddNeradioCore`. Start it from `App` once the library has
  loaded, without waiting for it, with its own cancellation. Hand a first catalog to `UserLibrary`
  through `MainThread.InvokeOnMainThreadAsync`. Verify with:
  - a test that a check whose response never comes doesn't delay `UserLibrary.GetStationsAsync`;
  - 7.1's first-run app test, which fails if the take-in throws off the main thread.
- [ ] 4.4 Build both apps: `dotnet build Neradio.slnx`. Run `Neradio.Core.Tests`, then the full
  `dotnet test --solution Neradio.Tests.slnf`, and verify that everything passes.
- [ ] 4.5 Measure, on the A73's release build, the time from the app's start to Browse's first rows,
  with the stored catalog and with the starter list. Log `StationLibrary`'s read and
  `KnownStations`' indexing separately. Verify by recording both times in the PR. If the catalog
  adds more than 0.5 s, raise it in the PR before going on (design.md's risks).

## 5. Browse at scale

- [ ] 5.1 Render Browse's rows through `Virtualize`, with a fixed row height, over a filter result
  that's computed once per change of query, search scope or genre. Re-read the stations on
  `StationsAdded`. Verify with:
  - browse's "Long list" (bUnit with 20,000 stations: the row count rendered is well under 100, and
    the last station is reachable);
  - "Same order as the list", "Station that left its list", "Rows show what the list says" and the
    search tests, which pass unchanged;
  - a test that Browse lists a first catalog's stations after `StationsAdded`.
- [ ] 5.2 Make the genre chips the 30 most common genres, ignoring case, labelled with the most
  common spelling and sorted alphabetically. Verify with "Only the most common genres", "Genres in
  different case", "Filter by genre", "Genre and search together" and "Back to all genres".
- [ ] 5.3 Add the search scope: the `All · Name · Genre · Country` control under the search field,
  `BrowseFilter.SearchIn`, and country matching by code and by `RegionInfo.EnglishName` (the code
  only when .NET doesn't know it). Verify with:
  - "Search by country", "Search by country name", "Search in names only", "Name search from a
    word's start", "Search in genres only", "Search in countries only" and "Back to All";
  - a test that Name matches after a hyphen or a bracket, and a test that a renamed station is
    found by a word of its list name;
  - the other search scenarios, which pass unchanged;
  - a test that a code .NET doesn't know matches by the code;
  - a test that the chosen scope is kept when the user leaves Browse and comes back.
- [ ] 5.4 Add `CatalogUpdater.IsChecking` and `CheckingChanged`, and Browse's catalog notice.
  Verify with:
  - "Getting the catalog", "Catalog not yet downloaded" and "Catalog listed";
  - a test that the notice changes from the first text to the second when `CheckingChanged`
    reports the check has ended without a catalog;
  - a test that the notice goes away on `StationsAdded`.

## 6. Station page and Settings

- [ ] 6.1 The station page shows "No longer in the catalog" when `IsListed` is false. Verify with
  "Station left the catalog" and "Station in the catalog".
- [ ] 6.2 Settings ends with the credit line and the link to `https://github.com/gasizdat/neradio-catalog`.
  Verify with "Credit shown". "Link opens the browser" is checked by hand in 7.2.

## 7. The apps

- [ ] 7.1 App tests on Windows and the A73 (`NERADIO_APP_TESTS=windows,phone`), with a fresh data
  folder, verify that:
  - Browse first lists the starter list with the "getting" notice, then the catalog's stations
    without the notice, without a restart;
  - after a restart, Browse lists the catalog's stations in the catalog's order;
  - Country search for `germany` lists only `DE` stations, and one of them plays.

  Run the full suite and list the results in the PR.
- [ ] 7.2 By hand, on both platforms, and listed in the PR:
  - "Link opens the browser";
  - a first run in flight mode lists the starter list with the "later start" notice; turned back
    on, the catalog arrives at the next start;
  - scrolling Browse from top to end on the A73 is smooth, and the scroll position comes back
    after opening a station's page;
  - a station that plays from the catalog in a few countries;
  - a Favorite from the starter list is still in Favorites after the catalog arrives;
  - a Favorite that a later catalog drops, made by hand-editing the stored catalog, stays in
    Favorites after a restart and shows the page's note.

## Workflow follow-up

- `UserStory.md`: the proposal's PR marks Q13, Q14 and Q15 Resolved, with the owner's answers.
- Once the proposal's PR merges, #97's first catalog row is ticked with it, and **Now:** moves to
  the next row.
- The PR that finishes the tasks archives the change, and ticks #97's second catalog row.
