## 1. The specs

- [x] 1.1 In the implementation PR, `openspec archive spec-dedup` folds the deltas into `openspec/specs/`. Then move "Crossfade switch" (settings) and "Now playing is the selected station's page" (now-playing) from the end of their specs to where "Crossfade setting" and "Selected station's details" stood. Verify with `openspec validate --specs` that it passes, and with a search that no old name is left outside `openspec/changes/archive`: "Crossfade setting", "Selected station's details", "A removal that can't be saved".
- [x] 1.2 Check that each reference reads: "Crossfade between stations" (playback), "Saved at each change" (user-library), "What the station page shows" (station-page) and "The star" (group-screens) are the exact names of requirements that exist.

## 2. The tests' comments

- [x] 2.1 Rename the group comments that name a requirement that goes: `NowPlayingTests` ("Selected station's details" to "Now playing is the selected station's page"), `SettingsTests` and `SettingsPageTests` ("Crossfade setting" to "Crossfade switch"). Verify that no test changes except its comment, with a diff that shows comment lines only.
- [x] 2.2 For the tests of the dropped scenarios (`StationWithEveryDetail`, `StationWithOnlyAName`, `GroupsOfThePlayingStation`, `StarOnNowPlaying` and `NameAndLogoOnNowPlaying` in `NowPlayingTests`, and `TurnedOff` in `SettingsPageTests`), say in a comment which requirement now holds the rule, and keep them. Verify that every scenario left in the specs has a test, as before.
  - Done, with one difference: TurnedOff has no comment. The review gave "Crossfade switch" a scenario "Turned off", which TurnedOff pins, so the settings spec holds that scenario and the delta spec does not.

## 3. Verification

- [x] 3.1 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf` and `dotnet format whitespace --folder --include src/ tests/ --exclude **/bin/ **/obj/ --verify-no-changes`. The app tests don't depend on the comments, so they stay off. List the results in the PR.

## Workflow follow-up

- Archive in the implementation PR, so `openspec/specs/` describes what's built.
