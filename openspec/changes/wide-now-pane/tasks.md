## 1. No player bar on Now playing

- [ ] 1.1 In `src/Neradio.UI/wwwroot/neradio.css`, move `.app[data-route="now"] .player { display: none; }` and its comment out of the phone's media query into the shell's rules, so it holds in both layouts.
- [ ] 1.2 In `tests/Neradio.UI.Tests/ShellTests.cs`, `PlayerBarOnEveryScreen` keeps checking that the shell renders the bar on both screens: bUnit can't see the CSS, so the app test in 1.3 checks what's shown. Say so in a comment by the test.
- [ ] 1.3 App test in `Neradio.App.Tests`, on Windows at 1000 px and the phone in landscape: with a station playing, the player bar shows on Browse and not on Now playing, and Now playing's own play button still stops the station. In the phone layout, the mini-player still doesn't show on Now playing.

## 2. The Now playing pane

- [ ] 2.1 Add `src/Neradio.UI/NowPane.razor`, a `PlayerView` with the screen and the page's station as parameters, that renders `<aside class="pane" aria-label="Now playing">` with `<StationView Station="…" />` while a station is selected, the screen isn't Now playing and the page's station isn't the selected one, and nothing otherwise.
- [ ] 2.2 In `src/Neradio.UI/Shell.razor`, render `<NowPane>` after `<main>`, once the library has loaded, with the parsed screen and `StationAt(key)` for a station page. Say in the shell's top comment that the CSS shows the pane from 1280 px.
- [ ] 2.3 In `neradio.css`: `.pane` hidden by default; from 1280 px, `.app:has(> .pane)` gets the columns `236px minmax(0, 1fr) 340px` and the areas `"side main pane" "player player player"`, and `.pane` shows with its own `overflow-y: auto`, a left border, the chrome background, and its blur on a `::before` layer as the player's, not on the pane itself.
- [ ] 2.4 In `neradio.css`, `.pane .now` rules for the one-column form inside the pane: one column, a 200 px logo centred, the controls centred.
- [ ] 2.5 bUnit tests in `Neradio.UI.Tests` for when the pane is rendered: beside Browse with the selected station's name and title; beside another station's page, showing the selected station; not on Now playing; not on the selected station's own page; not before any station is selected; it appears when the first station is played. Scope any existing test's look-up of a station page's elements, such as `.now-name`, to `.page` where a station is selected.

## 3. The player bar on wide windows

- [ ] 3.1 In `neradio.css`, from 1280 px, hide `.player:has(.now-mini)`, so the bar shows only its "Nothing is playing" hint before any station is selected.
- [ ] 3.2 App test in `Neradio.App.Tests`, on Windows: at 1400 px, before any station, no pane and the player bar's hint; play a station from Browse, then the pane shows its name and no player bar; on another station's page the pane shows the playing one; on Now playing and on the playing station's own page, neither pane nor bar; the pane's play button stops the station and the pane shows it stopped; the pane's sleep timer set to 30 minutes shows on Now playing; at 1279 px no pane and the bar; widened from 1200 to 1400 px, the pane shows and the station keeps playing. In the pane, check that Browse's page is at least 640 px wide at 1280 px, nothing scrolls sideways, and the sleep timer's sheet opened from the pane covers the window, not the pane.
- [ ] 3.3 On the phone in landscape, about 853 px, check in the same test's phone run that no pane shows while a station plays.

## 4. Verification

- [ ] 4.1 Run `dotnet build Neradio.slnx`, `dotnet format whitespace --folder --include src/ tests/ --exclude **/bin/ **/obj/ --verify-no-changes`, the affected test classes, then `dotnet test --solution Neradio.Tests.slnf`, and the app tests with `NERADIO_APP_TESTS=windows,phone`. List the results in the PR.
- [ ] 4.2 Take screenshots of Browse, a group's page and the equalizer at 1280 and 1920 px with a station playing, and of Now playing at 1000 px, and check them by eye.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
