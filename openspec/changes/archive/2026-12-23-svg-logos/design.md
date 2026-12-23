# Design

## Context

Both platforms' `MediaControls` download the list's logo themselves and decode it with the
platform's own decoder: `PicturePicker.ToPngAsync` (WIC) on Windows, which throws `COMException` for
a picture it can't read, and `PicturePicker.Decode` (`BitmapFactory`) on Android, which returns null.
Neither reads SVG. Both keep a key of the station and the user's logo, and drop a logo that arrives
after the key has changed.

`MediaControls` is a singleton that lives as long as the app. The page isn't: Android may end the
WebView's renderer in the background, and `App.Rebuild` then makes a new `BlazorWebView` once the app
shows again.

**What was measured for this proposal (2026-12-22).** The catalog's 148 `.svg` logos and BBC Radio 3's
have 106 different addresses. 65 of them answered with a real SVG, the largest 382 KB; the others
answered with errors, or with something else, such as a PNG. A temporary test drew those 65 in the
debug app's own page, through DevTools, on a 512 px canvas, and read them back as PNG:

| Where | Drawn | Time each, median / longest |
|---|---|---|
| Windows, window shown | 65 of 65 | 7 / 399 ms |
| Windows, minimized | 65 of 65 | 10 / 26 ms |
| Galaxy A73, app shown | 65 of 65 | 24 / 308 ms |
| Galaxy A73, home screen in front | 65 of 65 | 71 / 129 ms |
| Galaxy A73, screen off | 65 of 65 | 74 / 273 ms |

The largest PNG was 569 KB. By eye, the pictures from the phone with its screen off and from the
minimized window are the same.

## Goals / Non-Goals

**Goals:** SVG logos from station lists in both platforms' media controls, with no new dependency.

**Non-Goals:**
- The user's own pictures: the pickers keep only PNG.
- Formats other than SVG that the WebView shows and a platform's decoder doesn't.
- The logos on the app's screens, the initials tile in the media controls, or padding a logo that
  isn't square.

## Decisions

### The app's page draws the SVG

`neradio.drawSvg(url)` in `neradio.js` loads the SVG, given as a `data:` URL, into an `Image`, draws it
on a canvas whose longer side is 512 px, and returns the canvas as PNG in Base64, or null when the
image doesn't load or has no size. 512 px is what both platforms' logos are scaled to now. An SVG
scales without loss, so a smaller one is drawn larger, not left small.

- A `data:` URL, not a `blob:` one: it's what the measurement used, it's the page's own origin's, so
  the canvas can be read back, and two of the measured files hold a `foreignObject`.
- `toDataURL`, not `toBlob`: Chromium encodes a blob in the page's idle time, which a hidden page may
  not get. It's also what was measured with the screen off.
- `image.decode()`, not the `load` event: Android's WebView freezes a page that has been hidden for a
  while, 60 s on the A73, and a frozen page gets no events and no timers. Task 3.2 found it: the first
  version waited for `load`, and drew nothing after 10 minutes with the screen off. `decode()` still
  answers there.
- An SVG in an `Image` runs no scripts and loads nothing from the network, as in the app's screens
  now, so a list can't use its logo to reach the page.

*Alternatives:*
- **Svg.Skia on both platforms**, as #85 suggested. It draws without a page, so it would also work
  after Android has ended the renderer. It adds SkiaSharp and HarfBuzzSharp: about 15 MB on Windows
  x64, and 13 MB for each Android ABI, 6 MB of it compressed (measured in #85 for Svg.Skia 5.2.5;
  6.0.0 is out since). The release build on the A73 takes 44 MB, so it would grow by about a seventh,
  for under 1% of the logos. The licenses allow it: MIT, with MS-PL for `Svg.Custom`. It would also be
  a second SVG renderer, whose result can differ from the one on the app's screens. It's the way to
  go if the page turns out not to be reliable enough.
- **Each platform's own way:** Direct2D's SVG support on Windows, and a Java library such as AndroidSVG
  on Android. That's two renderers to bind and test, each with its own gaps.
- **PNG versions made by the catalog's build.** The lists the user adds and the starter list would
  still have SVG logos, and the catalog holds no logos, only their addresses.

### The platform's decoder first, then the page

A logo goes to the page only once the platform's own decoder has failed on it. Every other format
stays on the path it has now, and no code has to tell an SVG from its address or its content type,
which are unreliable: one of the measured `.svg` addresses answers with a PNG, and 3,317 of the
catalog's logos have no extension. Anything that isn't an SVG either, such as an error page,
fails to load as an image, and the controls show no logo, as now.

### A singleton that knows the current page

A new `PageDrawing` in `Neradio.App`, a singleton, holds the current `BlazorWebView`, and has
`Task<byte[]?> SvgToPngAsync(byte[] svg)`. `App.NewWebView` gives it each web view it makes, so after
a rebuild it has the new one. `MediaControls` takes it in its constructor, and it depends on neither
`App` nor `MediaControls`.

It reaches the page's `IJSRuntime` with `BlazorWebView.TryDispatchAsync`, which hands over the page's
own services on its thread, and returns false when no page runs. It returns null when there's no
page, when the page is gone before it answers, or after 10 seconds, which .NET counts, as a page
that's gone never answers.

It also returns null, without asking the page, for more than 4 MiB, the limit `App` sets on the http
logos it loads for the screens. `MediaControls` downloads whatever a logo's address answers with, and
any file the platform's decoder can't read comes here: a large one would cross to the page as a Base64
string several times its size, and could run the phone out of memory while a station plays.

*Alternative:* `Shell` registers its `IJSRuntime` with the singleton. That's a second place that has
to follow the page's life, for what MAUI already offers.

### Never under the media controls' lock

The drawing is awaited where the download is now, in `LoadLogoAsync`, outside `_gate`. The key is
checked under the lock after it, as it is after the download, so a logo drawn for a station the user
has since left is dropped.

## Risks / Trade-offs

- [No page to draw on] After Android ends the renderer in the background, there's no page until the
  app shows again. A station is chosen on the page, so its logo is nearly always drawn while there is
  one. What's left is a switch cancelled in that time, which goes back to a station with an SVG logo.
  → The controls show that station's name and no logo until another station plays. Drawing it once
  there's a page again would take a retry in both `MediaControls`; it isn't planned unless the owner
  asks for it.
- [The measurement didn't go through .NET] It drew through DevTools, not through
  `TryDispatchAsync` and `IJSRuntime`. → Tasks 1.3 and 2.1 to 2.3 check the real path, the phone's with its
  screen off included.
- [Servers that refuse the app's download] The measurement's files were downloaded outside the app. The
  app's own client sent no User-Agent then, and didn't get 9 of the 65: 7 are on
  `upload.wikimedia.org`, which answers 403 and asks for one. → Fixed by #137 before this change was
  built: the client names the app now. A server that still refuses it leaves the controls with no logo.
- [A phone that has slept for long] The screen was off for a few seconds in the measurement. While a
  station plays, the foreground service and the wake lock keep the app running, but not its page, which
  is frozen by then. → The drawing needs no event of the page's. Task 2.5 pins it on a page frozen
  through DevTools, and task 3.2 checks it after 10 minutes with the screen off.
- [Large logos] The SVG crosses to the page, and the PNG back, as Base64. → The largest measured were
  382 KB and 569 KB, and nothing over 4 MiB goes to the page.
