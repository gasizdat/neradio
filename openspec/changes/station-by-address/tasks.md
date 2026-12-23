# Tasks

## 1. Playlist files as lists

- [ ] 1.1 `PlaylistFileReader`: PLS and M3U told by their content, titles, the same title as one station,
  servers' numbers cut, other entries skipped, HLS and anything else rejected, UTF-8 and the culture's code page, which
  is checked on the phone too for Russian.
  Verify with Core tests: each scenario of playlist-lists, with the four-server shape of SomaFM's `.pls`
  and `.m3u`.
- [ ] 1.2 `ListContent.ReadAsync` hands it what isn't JSON, and `ListEntry.GroupName` drops the new endings.
  Verify with Core tests: "PLS from a web address" with its daily check, a stored `.m3u` read at the next
  start, and "Group from a playlist file".
- [ ] 1.3 The "Add a list" sheet's hint names the formats. Verify with a bUnit test.

## 2. The user's own stations in the library

- [ ] 2.1 `UserLibrary.AddStation` and `"added"` in `library.json`. Verify with Core tests: "Restart",
  "Station in the catalog", "Later in the catalog too", "Add that can't be saved", a station known only
  from a removed list, and a file without the array.
- [ ] 2.2 `UserLibrary.DeleteStation`, out of its groups too, in one save. Verify with Core tests: "Delete",
  and a delete that can't be saved, which leaves the groups, the name and the logo as they were.
- [ ] 2.3 `Player.Deselect`, and both `MediaControls` without a station. Verify with Core tests: "Delete
  while it plays", and one during a switch, from and to the deleted station.

## 3. The screens

- [ ] 3.1 The "Add a station" sheet, opened from Station lists and from an empty search in Browse. Verify
  with bUnit tests: "Add a station", "Not a web address", "No name", "Station in the catalog" and "Add a
  station from an empty search".
- [ ] 3.2 "Delete station" on the page of an own station, and the page of a deleted one. Verify with bUnit
  tests: "Page of an own station", "Delete" and "Catalog's station".

## 4. Verification

- [ ] 4.1 App tests (`NERADIO_APP_TESTS=windows,phone`): add a station by a test stream's address, play it,
  restart, find it by search, delete it while it plays, and see the media controls let go of it; add a
  `.pls` and an `.m3u` file through each platform's picker.
- [ ] 4.2 `dotnet build Neradio.slnx`, the `dotnet format` check and the full suite.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
