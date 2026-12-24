# Tasks

## 1. The player

- [ ] 1.1 Note a 401 or 403 on a stream, a playlist and an HLS playlist, and collect them per round. Verify
  with Core tests of a round with each kind: a stream, a `.pls`, a mixed `.pls`, an HLS playlist, variant and
  segment, with 401 and with 403.
- [ ] 1.2 Stop with `PlayerState.Unavailable` after six such rounds, and take it as `Unsupported` in
  `RecentStations`. Verify with a Core test for each scenario of the playback delta, and one of a network
  change after the fifth round.

## 2. The screens and the media controls

- [ ] 2.1 `PlayerStatus` says that the station isn't available, and its button plays it. Verify with UI
  tests beside those for `Unsupported`.
- [ ] 2.2 Both `MediaControls` handle the state as `Unsupported`. Verify in the app tests.

## 3. Verification

- [ ] 3.1 App test (`NERADIO_APP_TESTS=windows,phone`): a test stream that answers 401 stops after about
  half a minute with the message, and Play tries it again.
- [ ] 3.2 `dotnet build Neradio.slnx`, the `dotnet format` check and the full suite.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
