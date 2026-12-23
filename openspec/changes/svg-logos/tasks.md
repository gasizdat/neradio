# Tasks

## 1. The page draws an SVG

- [ ] 1.1 In `src/Neradio.UI/wwwroot/neradio.js`, add `drawSvg(url)`: it loads the `data:` URL into an `Image`, draws it on a canvas whose longer side is 512 px, keeping its shape, and returns the PNG in Base64 from `toDataURL`, or null when the image doesn't load or has no size. The tests of 2.1 to 2.4 verify it.
- [x] 1.2 In `src/Neradio.App`, add the singleton `PageDrawing` with the current `BlazorWebView` and `SvgToPngAsync(byte[] svg)`, through `TryDispatchAsync` and the page's `IJSRuntime`: null when no page runs, when the page goes before it answers, or after 10 seconds, and, without asking the page, for more than 4 MiB. Register it in `MauiProgram.cs`, and have `App.NewWebView` give it each web view it makes. Verify that both apps build with no new warning.
- [ ] 1.3 In both platforms' `MediaControls.LoadLogoAsync`, hand a logo that the platform's decoder can't read to `PageDrawing`, outside `_gate`, and check the key after it, as after the download. Null shows no logo. Verify with the tests of 2.1 to 2.4, and that `WebpLogoShows` and `NoOtherStationsLogoShows` still pass.

## 2. App tests, in `MediaControlsTests`

Run each on the code without task 1.3 first: 2.1, 2.2 and 2.3 must fail there.

- [ ] 2.1 `SvgLogoShows`, on Windows and the phone: play `SVG Tone`, and the media controls show its name with a picture.
- [ ] 2.2 On the phone: with a station playing and the screen off, play `SVG Tone` through DevTools, and the media session shows its name with a picture. On Windows, the same with the window minimized.
- [ ] 2.3 On the phone: after the app's renderer has been ended and the app shown again, `SVG Tone`'s logo shows, so the drawing uses the new page.
- [ ] 2.4 Add a test station whose logo is a damaged SVG, before `Huge Logo Tone`, which `LayoutTests` expects last. On both platforms: with `Tone One`'s logo shown, switch to it, and the media controls show its name and no picture, and the station plays. The same for a test station whose logo is a good SVG with a 5 MiB comment in it.
- [ ] 2.5 On the phone: with the screen off and the page frozen through DevTools, as Android freezes it after about a minute, `SVG Tone`'s logo shows. It must fail while `drawSvg` waits for the image's `load` event.

## 3. Verification

- [ ] 3.1 Run `dotnet build Neradio.slnx`, the affected test classes, `dotnet test --solution Neradio.Tests.slnf`, the format check, and the app tests on Windows and the phone. List the results in the PR.
- [ ] 3.2 By hand or through adb on the A73: after 10 minutes with the screen off and a station playing, switch to a station with an SVG logo, and its logo shows on the lock screen.
- [ ] 3.3 Check by eye that BBC Radio 3's logo is sharp and in its own colors in Windows' media flyout and in the A73's notification and lock screen.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
- The implementation PR says `Fixes #85`.
