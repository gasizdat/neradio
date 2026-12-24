# Tasks

## 1. The tie-break

- [ ] 1.1 `KnownStations.Find` takes the station without an ID when several have the entry's primary stream, in
  place of its check for a station that's known already. Verify with Core tests: "One of several has no ID
  either", "All of several have IDs", a known station that finds itself beside another one without an ID whose
  primary stream is its alternate, and two entries without IDs after two with IDs in one list. The tests of #154
  for a known station still pass.
- [ ] 1.2 The user's data over restarts. Verify with Core tests: "Station of a list after a restart", playing it at
  each of four starts, a file that holds two copies, with the station's list and without, where the name of the
  first that has one is kept, and another list that has the station too, which counts as known.

## 2. Verification

- [ ] 2.1 `dotnet build Neradio.slnx`, the `dotnet format` check, the full suite, and the app tests on Windows and
  the phone.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
