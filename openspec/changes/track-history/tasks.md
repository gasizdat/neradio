# Tasks

## 1. Core

- [ ] 1.1 `Player.TitleChanged` gives the station with the title. Verify with Core tests: titles around a
  switch, and around a cancelled one, each with its own station.
- [ ] 1.2 `TrackHistory` with `history.json`. Verify with a Core test for each scenario of "Titles heard are
  noted", "How much is kept", "History of a station that's gone" and "History that can't be saved or read", for a
  station whose list changes its addresses in two steps, and for one that only an equalizer setting keeps known.
  Once own stations (#145) are built, also for one in no group that isn't recent, which keeps its history, and for
  "Deleted and added again". On the phone, time the write of 50 full histories.
- [ ] 1.3 Clearing one station's, undone when the write fails. Verify with Core tests: the song that's on not
  coming back, "Clear that can't be saved" and "Clear while the saved history can't be opened".

## 2. The page

- [ ] 2.1 "Heard on this station" on `StationView`. Verify with a bUnit test for each scenario of the last
  two requirements.

## 3. Verification

- [ ] 3.1 App test (`NERADIO_APP_TESTS=windows,phone`): a test stream with two titles lists both on its
  page, and still after a restart.
- [ ] 3.2 `dotnet build Neradio.slnx`, the `dotnet format` check and the full suite.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built. It goes after
  `station-by-address`, as its spec refers to own-stations.
