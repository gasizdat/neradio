## 1. The waves

- [x] 1.1 In `src/Neradio.UI/PlayButton.razor`, set `data-waves` on the button when `Big` is set, `Player.Station == Station` and `Player.State == PlayerState.Playing`. Say in the top comment that it shows for Playing only, as the other active states are silent.
- [x] 1.2 In `src/Neradio.UI/wwwroot/neradio.css`, draw the rings on `.play-btn--big[data-waves]` with `::before` and `::after`: a bordered circle in `--accent`, `pointer-events: none`, behind the icon, scaling from the button's size to 1.4 times it as its opacity goes from 0.5 to 0, 2.4 s a cycle, `::after` half a cycle late. Give `.play-btn` `position: relative; isolation: isolate`, and the pseudo-elements `position: absolute; inset: 0; z-index: -1`. Start `::after` with `animation-delay: -1.2s`, so it is mid-flight from the first frame. Only `transform` and `opacity` animate.
- [x] 1.3 In the `prefers-reduced-motion` block, give `.play-btn--big[data-waves]::before` no animation at its middle size, and hide `::after`.

## 2. Tests

- [x] 2.1 `Neradio.UI.Tests`, next to the other `PlayButton` tests: the big button carries `data-waves` while its station plays; not while it connects, reconnects, buffers, is interrupted or is stopped; not on another station's page; the small buttons of a row and of the player bar never carry it; and the attribute goes when the station is stopped.
- [x] 2.2 `Neradio.App.Tests`, on Windows and the phone: play a station and open its page; the big button's `::before` has a running animation (`button.getAnimations({subtree: true})`, filtered on `effect.pseudoElement`, or its `getComputedStyle(button, '::before').animationName` not `none`); stop it and it has none; the row's and the player bar's buttons have none while it plays; the same on Now playing; and while the station rebuffers the big button has none, and has them again once it plays on.
- [x] 2.3 In the same test class, with reduced motion emulated through DevTools (`Emulation.setEmulatedMedia`): the playing station's big button shows its ring, with no animation.
- [x] 2.4 Take screenshots of the station's page and Now playing while a station plays, on Windows and the phone, and check by eye that the rings stay clear of the neighbouring buttons and fade out. On the phone, at its narrowest width and with the controls row wrapped, check that the page doesn't scroll sideways while the rings run, and that the rings show behind the icon, not over it.

- [x] 2.5 Check what the rings do while the app isn't in front, with a station playing and its page open, through DevTools: `document.visibilityState`, `document.hasFocus()` and the rings' play state, and a count of animation frames. Run: on Windows, focus moved to the desktop while the window stays shown, and the window minimized; on the A73, the home button, the screen turned off, and the notification shade pulled down. The page paused the rings when hidden on both platforms (the phone's page went on drawing frames while hidden, so `neradio.js` pauses them by `data-hidden`), and kept them while shown without the focus. The results are in the PR.
- [ ] 2.6 Hand check, postponed to #97's hand-check row: the Windows window fully covered by another window, and the A73 in split-screen with another app in front, each with a station playing and its page open: the rings should run while the app is shown and pause once the page is hidden.

## 3. Verification

- [x] 3.1 Run `dotnet build Neradio.slnx`, `dotnet format whitespace --folder --include src/ tests/ --exclude **/bin/ **/obj/ --verify-no-changes`, the affected test classes, then `dotnet test --solution Neradio.Tests.slnf`, and the app tests with `NERADIO_APP_TESTS=windows,phone`. List the results in the PR.
- [ ] 3.2 Hand check on the A73: with the screen on Now playing, play a station for 30 minutes with the waves, and for 30 minutes with `animation: none` on the rings (the still ring), after `adb shell dumpsys batterystats --reset`, and compare each run's `dumpsys batterystats` figures for the app and `dumpsys gfxinfo` frame counts, not the battery percentage. If the waves cost visibly more, show the still ring on Android instead and say so in the PR.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
