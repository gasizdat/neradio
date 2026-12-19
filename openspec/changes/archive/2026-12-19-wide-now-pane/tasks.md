## 1. No player bar on Now playing

- [x] 1.1 In `src/Neradio.UI/wwwroot/neradio.css`, move `.app[data-route="now"] .player { display: none; }` and its comment out of the phone's media query into the shell's rules, so it holds in both layouts.
- [x] 1.2 In `tests/Neradio.UI.Tests/ShellTests.cs`, `PlayerBarOnEveryScreen` keeps checking that the shell renders the bar on both screens: bUnit can't see the CSS, so the app test in 1.3 checks what's shown. Say so in a comment by the test.
- [x] 1.3 App test in `Neradio.App.Tests`, on Windows at 1000 px and the phone in landscape: with a station playing, the player bar shows on Browse and not on Now playing, and Now playing's own play button still stops the station. In the phone layout, the mini-player still doesn't show on Now playing.

## 2. The Now playing pane

- [x] 2.1 Add `src/Neradio.UI/NowPane.razor`, a `PlayerView` with the screen and the page's station as parameters, that renders `<aside class="pane" aria-label="Now playing">` with `<StationView Station="…" />` while a station is selected, the screen isn't Now playing and the page's station isn't the selected one, and nothing otherwise.
- [x] 2.2 In `src/Neradio.UI/wwwroot/neradio.js`, add `watchWide(shell)`: it returns whether `matchMedia('(min-width: 1280px)')` matches, and calls the shell's `WideChanged(bool)` on each change.
- [x] 2.3 In `src/Neradio.UI/Shell.razor`, call `neradio.watchWide` after the first render with a `DotNetObjectReference` (disposed in `Dispose`), keep the answer, and while it's wide set `data-wide` on `.app` and render `<NowPane>` after `<main>`, once the library has loaded, with the parsed screen and `StationAt(key)` for a station page. Say in the shell's top comment that the pane shows from 1280 px. In `tests/Neradio.UI.Tests/ScreenContext.cs`, set up `neradio.watchWide` to answer `false`, as bUnit's strict JS interop would otherwise fail every existing test that renders the shell.
- [x] 2.4 In `neradio.css`: `.app:has(> .pane)` gets the columns `236px minmax(0, 880px) minmax(340px, 1fr)` and the areas `"side main pane" "player player player"`, and its `.page` a plain 32 px right padding; `.pane` has `grid-area: pane` and holds a child with its own `overflow-y: auto`, so the blur layer below doesn't scroll away, and 24 px padding, on the right `max(24px, env(safe-area-inset-right, 0px))`, a left border, the chrome background, and its blur on a `::before` layer as the player's, not on the pane itself; its `.now` keeps the page's 880 px cap.
- [x] 2.5 In `neradio.css`, below 1716 px, `.pane .now` rules for the one-column form: one column, a 200 px logo centred, the controls centred. From 1716 px the desktop two-column rules apply.
- [x] 2.6 bUnit tests in `Neradio.UI.Tests`, with `neradio.watchWide` set up to answer: while wide, the pane is rendered beside Browse with the selected station's name and title; beside another station's page, showing the selected station; beside the Equalizer screen; not on Now playing; not on the selected station's own page; not before any station is selected; it appears when the first station is played, and goes when `WideChanged(false)` is called. While not wide, no pane and no `data-wide`, with a station playing.

## 3. The player bar on wide windows

- [x] 3.1 In `neradio.css`, hide `.app[data-wide] .player:has(.now-mini)`, so on a wide window the bar shows only its "Nothing is playing" hint before any station is selected.
- [x] 3.2 App test in `Neradio.App.Tests`, on Windows: at 1400 px, before any station, no pane and the player bar's hint; play a station from Browse, then the pane shows its name and no player bar; on another station's page and on the Equalizer screen the pane shows the playing one; on Now playing and on the playing station's own page, neither pane nor bar; the pane's play button stops the station and the pane shows it stopped; the pane's sleep timer set to 30 minutes shows on Now playing; at 1279 px no pane and the bar; widened from 1200 to 1400 px, the pane shows and the station keeps playing. Check that Browse's page is at least 640 px wide at 1280 px; that at 1600 px the page is 880 px wide and the pane starts where the main column ends, with the pane in one column; that at 1800 px the pane shows the logo beside the details; that nothing scrolls sideways; and the sleep timer's sheet opened from the pane covers the window, not the pane. The test PC's screen is 1920 by 1080 at 100%, so these widths fit.
- [x] 3.3 The Windows app tests that don't size the window, such as `CatalogTests`, `FavoritesTests`, `CrossfadeTests`, `RebufferTests` and `MediaControlsTests`, click `a.now-mini` or read `.now-mini-name`, which a hidden bar no longer shows. Check the app's first window width on the test PC, and if it's 1280 px or more, have `WindowsApp` size the window below 1280 px at start, so they keep the bar.
- [x] 3.4 On the phone in landscape, about 853 px, check in the same test's phone run that no pane shows while a station plays.

## 4. Verification

- [x] 4.1 Run `dotnet build Neradio.slnx`, `dotnet format whitespace --folder --include src/ tests/ --exclude **/bin/ **/obj/ --verify-no-changes`, the affected test classes, then `dotnet test --solution Neradio.Tests.slnf`, and the app tests with `NERADIO_APP_TESTS=windows,phone`. List the results in the PR.
- [x] 4.2 Take screenshots of Browse, a group's page and the equalizer at 1280 px and in a maximized window with a station playing, and of Now playing at 1000 px, and check them by eye.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.

## 5. No player bar on the selected station's own page

Added in review: the owner wants no bar or mini-player on the selected station's page, at any width.

- [x] 5.1 `PlayerBar` takes the page's station and marks `.player-inner` with `data-own` for the selected one; the shell passes it; `.player:has([data-own])` is hidden in `neradio.css`.
- [x] 5.2 bUnit tests in `ShellTests`: the mark on the selected station's page, not on another's or on Browse, and following a change of station.
- [x] 5.3 App test, on Windows at 1000 px and the phone in landscape and in the phone layout: no bar on the selected station's page, playing or stopped, and the bar on another station's page.
