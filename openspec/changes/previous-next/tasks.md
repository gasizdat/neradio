# Tasks

## 1. The played stations in Core

- [ ] 1.1 `PlayedStations`, and `Player` adding to it, with `Previous`, `Next`, `PlayPrevious` and `PlayNext`.
  Verify with Core tests: each scenario of "Order of the played stations" and "Previous and Next", and that a
  station playing again after an interruption adds nothing.
- [ ] 1.2 Back to the old station of a switch, skipping, and another station that can't be reached. Verify with
  Core tests: each scenario of "Going back during a switch", "Skipping stations that can't be reached", "End of
  the skipping", "Nothing to go back to", "Another station that can't be reached" and "Old station whose place was
  dropped"; a station that's there twice and fails, tried once for each press; skipping that comes to the old
  station's own place; a deleted station passed over by a skip; and the network changing during a skip, after
  which a failed round ends the skipping.
- [ ] 1.3 The recent stations at start, clearing, and a deleted station. Verify with Core tests: each scenario
  of "Played stations after a restart" and "Clearing and deleting played stations", and one that deletes the
  selected station and then plays another.

## 2. The buttons

- [ ] 2.1 The two buttons with their icons, on `PlayerBar` and `StationView`. Verify with bUnit tests: "Nothing
  before", "Page of another station", "Label", no buttons before any station is selected, and "Clear that can't
  be saved" on Groups.
- [ ] 2.2 The page that follows, skips included, and the phone's top bar on Now playing. Verify with
  bUnit tests: each scenario of "The screen after Previous and Next", the Equalizer's included, of "Open sheet when
  the station changes" and of "Message about the skipped stations", and a skip that comes before the address has changed.

## 3. Verification

- [ ] 3.1 App tests on Windows and the phone: back and forward with sound, "Past a station that's gone", "Two
  quick presses", "Twice on the station's own page" with Android's Back, "Keyboard on the station's own page" on
  Windows, "Previous after a restart", "Mini-player" at 360 px, and screenshots of the buttons in both layouts and
  in the pane.
- [ ] 3.2 `dotnet build Neradio.slnx`, the `dotnet format` check, the full suite, and the app tests on both
  platforms.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
