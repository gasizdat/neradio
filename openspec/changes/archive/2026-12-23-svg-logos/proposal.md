# Proposal

## Why

A station whose logo is an SVG shows no logo in the system media controls (#85): neither Windows nor
Android has a decoder that turns an SVG into the picture the controls take. The app's own screens
show it, as the WebView draws them. In the catalog of 2026-12-22, 148 of the 18,761 logos have a
`.svg` address, and BBC Radio 3 in the starter list has one too.

## What Changes

- An SVG logo from a station list shows in Windows' media controls, and in Android's media
  notification and lock screen, also with the app out of sight or the screen off.
- The app's own WebView draws it, so there's **no new dependency** and the app doesn't grow. #85
  expected a decoder library, about 6 MB of it compressed for each Android ABI: see design.md.
- An SVG that can't be drawn leaves the controls with no logo, as a damaged picture does now. So does
  one larger than 4 MiB, and one that loads after Android has ended the app's page in the background,
  before the app shows again: see design.md.
- Nothing changes for the other formats, on the app's screens, or in how a logo that isn't square
  is shown.

It covers the user story's Feature 11 (the lock screen, the notification and Windows' media
controls) and Feature 1 (logos loaded from their URLs at runtime). It settles no open question.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: a new requirement, "SVG logos in the system media controls".

## Impact

- `src/Neradio.UI/wwwroot/neradio.js`: a function that draws an SVG as a PNG.
- `src/Neradio.App`: a new class that asks the app's current page for that drawing. `App.cs` tells
  it which page is the current one.
- `src/Neradio.App/Platforms/Windows/MediaControls.cs` and
  `src/Neradio.App/Platforms/Android/MediaControls.cs`: a logo the platform can't decode goes to the
  page.
- Tests: `Neradio.App.Tests`, on Windows and the phone.
- No change to packages, licenses, the catalog or stored data.
