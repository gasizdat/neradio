Implement after #124 merges, on a branch from `main` then: it relies on the bar not showing on Now playing, on the selected station's own page and on a wide window, and on the pane that #124 adds.

## 1. The waves on every button of the playing station

- [x] 1.1 In `src/Neradio.UI/PlayButton.razor`, set `data-waves` when the station is the selected one and the state is Playing, whatever the size. Update the top comment.
- [x] 1.2 In `src/Neradio.UI/wwwroot/neradio.css`, select the rings, their `[data-hidden]` pause and the reduced-motion forms by `.play-btn[data-waves]`, not `.play-btn--big[data-waves]`, and fix the comment about the 16 px gap.

## 2. Tests

- [x] 2.1 `PlayWavesTests`: change `NoWavesOnTheSmallButtons` into tests: the player bar's button carries `data-waves` while its station plays, and not while it connects, reconnects, buffers, is interrupted or is stopped; the playing station's row button carries it in Browse and in a group, and the other rows' never do. bUnit can't see the CSS that hides the bar, so don't assert that the bar lacks the attribute on Now playing or on the station's own page.
- [x] 2.2 `WavesTests` on Windows and the phone: with the station playing and Browse shown at a width below 1280 px, the bar's button's and the playing row's `::before` and `::after` run (`getAnimations({subtree: true})` filtered on `effect.pseudoElement`), and the other rows' don't; they stop with the station and while it rebuffers; paused while the app is hidden; and one still ring under reduced motion. Assert that the bar is shown before checking its rings. On the selected station's own page and on Now playing the hidden bar's button runs no animation. Rewrite `RingsRunWhileTheStationPlaysAndOnTheBigButtonOnly` to say what it checks now (`RingsRunOnEveryButtonOfThePlayingStationAndNotOnTheOtherRows`), and add a screenshot test with the sleep timer showing its time left and a group page (`RingsBesideTheSleepTimersTimeLeftAndOnTheRowInAGroup`).
- [x] 2.3 The same on the phone in the phone layout, for the mini-player and the row, and the page doesn't scroll sideways.
- [x] 2.4 Screenshots of Browse with a station playing at 1000 px on Windows and in both layouts on the phone: check by eye that the rings stay clear of the star's and the timer's glyphs, aren't clipped at the screen's edge, the bar's top border or the list's edge, and fade out. Do it with the sleep timer showing its time left too. If not, use a smaller scale for the small buttons as the design says.
## 3. Verification

- [x] 3.1 Run `dotnet build Neradio.slnx`, `dotnet format whitespace --folder --include src/ tests/ --exclude **/bin/ **/obj/ --verify-no-changes`, the affected test classes, then `dotnet test --solution Neradio.Tests.slnf`, and the app tests with `NERADIO_APP_TESTS=windows,phone`. List the results in the PR.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built. The battery hand check of #123 (postponed to #97) is made with the bar's rings in too.
