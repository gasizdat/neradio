# Tasks

## 1. Playlist files as lists

- [ ] 1.1 `PlaylistFileReader`: PLS and M3U told by their content, titles, entries in a row with the same title
  as one station, servers' numbers cut, other entries skipped, HLS and anything else rejected, UTF-8 and a code
  page. Verify with Core tests: each scenario of playlist-lists, with the four-server shape of SomaFM's `.pls`
  and `.m3u`.
- [ ] 1.2 `ListContent.ReadAsync` hands it what the JSON reader rejects, and `ListEntry.GroupName` drops the new
  endings. Verify with Core tests: "PLS from a web address" with its daily check, a stored `.m3u` read at the
  next start, "Group from a playlist file", and JSON lists that start with a byte order mark or a blank line.
- [ ] 1.3 The code page in `lists.json`. Verify with Core tests: "Device's language changed since", at a start and
  at a daily check, and an index without one; and on the phone that Russian gives 1251.
- [ ] 1.4 An update without stations keeps the copy. Verify with Core tests: "Update without stations", and the
  same for a JSON list.
- [ ] 1.5 The "Add a list" sheet's hint names the formats. Verify with a bUnit test.

## 2. The user's own stations in the library

- [ ] 2.1 `UserLibrary.AddStation` and `"added"` in `library.json`. Verify with Core tests: "Restart", "Order after a
  restart", "Station in the catalog", "Address of two stations", "Station of a removed list, in Favorites", "Recent
  station of a removed list", "Selected station of a removed list", "Later in the catalog too", "Add that can't be
  saved" and then an add that can, an address that's an alternate stream of a station in Browse and the primary one
  of a removed list's, the address of a recent station that has left the catalog, a file without the array, and
  `ListsChanged` before `Changed`.
- [ ] 2.2 The file is written once a stored station has gained an ID. Verify with Core tests: "Moved within the
  catalog", for an own station and a grouped one, an ID gained from a list added in the same run, and that a load
  which gives none writes nothing.
- [ ] 2.3 `UserLibrary.DeleteStation`, out of its groups and the recent stations too, in one save, and
  `KnownStations.Forget`. Verify with Core tests: "Delete", "Delete the station that played last", "Added again
  after a delete", and "Delete that can't be saved", which leaves the groups, the recent stations, the name and
  the logo as they were.
- [ ] 2.4 `Player.Deselect`. Verify with Core tests: "Delete while it plays", "Delete while the sleep timer runs",
  "Delete as another station connects", where a sleep timer runs on, "Delete a silent old station", one of the
  station that connects while another is held, and one during a crossfade.
- [ ] 2.5 Both `MediaControls` without a station. Verify with the app tests of 4.1.

## 3. The screens

- [ ] 3.1 The "Add a station" sheet, opened from Station lists and from an empty search in Browse. Verify
  with bUnit tests: "Add a station", "Not a web address", "No name", "Station in the catalog" and "Add a
  station from an empty search".
- [ ] 3.2 "Delete station" on the page of an own station, and the page of a deleted one. Verify with bUnit
  tests: "Station the user added by its address", "Delete", "Catalog's station", "Pane of a wide window", Now
  playing without the button, "Back to a deleted station's page", and the shell's title on the page of a station
  just added.
- [ ] 3.3 The removal message counts the stations the user added by their address, for which "for your groups and
  names" no longer fits. Verify with a bUnit test of "Removal message", and the app test that reads the message.

## 4. Verification

- [ ] 4.1 App tests (`NERADIO_APP_TESTS=windows,phone`): add a station by a test stream's address, play it,
  restart, find it by search, delete it while it plays, and see the media controls let go of it, on the phone
  with no foreground service, notification or lock left; delete one right after Play, before the service has
  started, and the app still runs, with no notification left; add a
  `.pls` and an `.m3u` file through each platform's picker.
- [ ] 4.2 `dotnet build Neradio.slnx`, the `dotnet format` check and the full suite.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
