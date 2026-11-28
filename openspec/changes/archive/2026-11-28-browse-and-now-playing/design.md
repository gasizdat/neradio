# Design

## Context

`Neradio.UI` is a Razor class library holding one placeholder component, `Main`, which `Neradio.App` hosts in a `BlazorWebView`. `Neradio.UI.Tests` runs bUnit against it. The player is `Player` in `Neradio.Core`, registered in the DI container as a singleton service: it exposes `State`, `Station`, `Title` and `SleepTimeLeft`, and raises `StateChanged` and `TitleChanged` on any thread, outside its lock, so the state may have moved on by the time a handler runs. The station list reader (`StationListReader.TryRead`) reads neradio's own list format. The concept demo's look is in `doc/concept/concept.css`. Its structure is in `concept.js`: `shell()`, `player()`, `browseView()` and `nowView()` are the parts this change carries over.

For the motivation, see proposal.md. For the behavior, see the three specs in this change, and `openspec/specs/playback` and `openspec/specs/sleep-timer` for what the player does.

## Goals / Non-Goals

**Goals:**
- The screens hold no playback state of their own. Each render reads the player, so a screen can't fall behind it.
- Every scenario in this change's specs is pinned by a bUnit test, except the renderer and layout-on-device scenarios, which are checked by hand on the phone and on Windows.
- The concept demo's markup and CSS class names carry over, so the CSS carries over with few changes.

**Non-Goals:**
- Any screen or control that waits on another proposal, as listed in proposal.md.
- Reading the stream's actual format and bitrate from the engine (Q32).
- Persisting anything: the app keeps no settings yet, and the sleep timer doesn't survive a restart.

## Decisions

### The components read the player on every render
The components inject `Player` and render from its properties. They don't keep copies. A component that shows the player subscribes to `StateChanged`, and its handler only calls `InvokeAsync(StateHasChanged)`. `TitleChanged` isn't enough for the screens. An empty title clears the shown title, and the same title after an empty one shows it again, and neither is a title change. So the player also raises `StateChanged` whenever the shown title changes. That moves the render onto the renderer's thread and reads the state as it is then, which may be newer than the event. On dispose, the component unsubscribes.

This is also what makes "Screens recover after the renderer is killed" hold. A new renderer builds new components, and their first render shows the player as it is now.

*Alternative:* a view-model service in `Neradio.UI` that mirrors the player's state and raises one change event. It would be a second copy of the state to keep in step, for no gain while the player already has the properties the screens need.

### One function maps the player to the status line
The status line's text comes from one static function of the player's state and title, used by the player bar and by Now playing, so the two can't disagree. `Interrupted` gets its own text: the station waits for the interruption to end. Its button stops the station, as the media notification's does since #44. It calls `Stop(StopKind.User)`, so the station doesn't play again when the call ends.

### CSS picks the layout
The shell renders the side bar, the top bar and the player area in one tree, and `@media (min-width: 900px)` in the CSS shows the parts of one layout and hides the others. The concept demo chose the layout in script on resize. In Blazor that needs JavaScript interop and a resize listener, and a render after each crossing. With CSS, crossing 900 px re-lays the page without any C# running, and playback can't be touched by it.

The player area's content differs between the layouts: the desktop bar has a readout of the station's genres and bitrate, and the mini-player doesn't. The extra part is hidden in the phone layout by the same media query.

### Routing and the Back button
The shell is the router's layout. Browse is at `/` and Now playing at `/now`. Back in Now playing's top bar goes back in the WebView's history, through `NavigationManager` and a one-line `history.back()` call. Hardware Back on Android is expected to do the same, as the `BlazorWebView` goes back in its history. Task 5.3 checks that, and that Back from Browse leaves the app with the station still playing. The search text and the chosen genre live in a small singleton service in `Neradio.UI`, not in the Browse component. The component is disposed when the user leaves it, and "Back from Now playing" wants the filter as the user left it.

The phone tab bar isn't rendered while Browse is the only tab screen. The side bar lists Browse and Now playing, as the concept demo does.

### Where the stations come from
`Neradio.Core` gets:
- `IStationListFile`, with one method that opens the starter list's bytes as a `Stream`;
- `StationLibrary`, a singleton service that reads the list once, through `StationListReader.TryRead`, and holds its stations in list order.

`Neradio.App` implements `IStationListFile` with MAUI's `FileSystem.OpenAppPackageFileAsync("stations.json")`, which opens a `Resources/Raw` file on both platforms. Core can't call MAUI, so the interface is the seam. Browse awaits the library's stations on its first render.

A list the reader rejects leaves the library empty, and Browse says no station matches. That can only happen if the bundled file is broken, and a unit test reads the bundled file to rule that out.

When #4 and #5 arrive, the library gains the catalog and the user's lists and keeps them in `KnownStations`. The starter list goes away. The screens don't change.

*Alternative:* read the file in `MauiProgram` and register the stations' array as a singleton service. That blocks startup on file I/O, and the library would come back anyway with #4.

### The logo and its fallback
Each logo is an initials tile with an `<img>` over it. The `<img>` hides itself through inline `onerror` and `onload` handlers in its markup. `onload` hides it when its `naturalWidth` or `naturalHeight` is under 48. This keeps the check in the browser, with no interop round trip per logo, and the tile is already in place when the image goes.

The tile's color is a hue computed in C# from the station's ID in lower case, or from its primary stream URL when it has no ID. It uses the concept demo's hash (`h = (h * 31 + c) % 360` over the characters). `string.GetHashCode` isn't usable, as it changes with every process, and the spec wants the same color after a restart.

### The sleep timer's button and sheet
One `SleepTimer` component is used by the player bar and by Now playing. While a timer runs, the button shows `SleepTimeLeft` as `mm:ss`, from a one-second `PeriodicTimer` that runs only while the component is on screen and a timer runs. Pressing the button opens a sheet with the concept demo's choices, 15 to 90 minutes, which call `SetSleepTimer`, and a Cancel button while one runs, which calls `CancelSleepTimer`.

In the desktop layout the player bar and Now playing are on screen together, so a timer set from one has to show on the other at once. Today `SetSleepTimer` and `CancelSleepTimer` raise no event. They will raise `StateChanged`, outside the lock as the player's other changes do, and each `SleepTimer` component starts or stops its tick from that. When the timer runs out, the player already raises `StateChanged` as the station stops, and the button reads `SleepTimeLeft` as null from then on.

*Alternative:* every `SleepTimer` component ticks once a second whenever it's on screen. That needs no Core change, but it renders twice a second in the desktop layout while no timer runs, and a timer set from a debug launch shows up to a second late.

### The renderer on Android
When Android ends a WebView's renderer, the app process is killed too, unless the `WebViewClient`'s `OnRenderProcessGone` returns true. That would stop the station. On Android, the app subclasses the `BlazorWebView`'s client and handles it: it returns true, and replaces the page's `BlazorWebView` with a new one. The new one starts a new Blazor renderer, whose components read the player as it is.

Task 5.1 first checks whether MAUI 10's `BlazorWebView` already handles `OnRenderProcessGone`. If it does, this code isn't written, and the hand check runs anyway.

For the hand check, the first candidate trigger is a debug command, next to `DebugPlayback`'s `--url`, that loads `chrome://kill` in the WebView. Its renderer should end as it does when Android ends it. See Risks.

### Tests
`Neradio.UI.Tests` references `Neradio.Core` and links Core.Tests' `FakeEngine` and `FakeHttp`, so its tests drive a real `Player` against a fake stream, with `FakeTimeProvider` for the sleep timer and the countdown. Each scenario gets a test named after it in the screen's test class, such as `ShellTests`, `BrowseTests`, `NowPlayingTests` and `SleepTimerTests`. The layout is CSS, so bUnit sees both layouts' markup. Those tests check that the markup has the parts and classes the media query switches. The switch itself is checked by hand.

## Risks / Trade-offs

- [Both layouts are in the markup at once, so twice the elements are rendered] → The duplicated parts are the navigation and the player bar's readout, a few dozen elements. The station list isn't duplicated.
- [Ending the renderer on purpose is unverified. `chrome://kill` may be blocked in Android System WebView. The renderer is a sandboxed process of the WebView provider, not of neradio, so killing neradio's own processes from adb doesn't reach it] → Task 5.1 confirms a trigger first, one that ends the renderer and not the app, before 5.2 relies on it. If none works, the owner decides how the check runs.
- [A logo server that is slow but answers keeps the `<img>` loading, and the tile shows meanwhile] → That's the intended look: the tile until a usable logo arrives.
- [Recreating the `BlazorWebView` resets the route to Browse] → After a renderer kill the user comes back to Browse, with the station still in the player bar. That's acceptable for stage 1. The spec asks only for the player's state.

## Open Questions

- Which stations the starter list holds is the owner's choice. The tasks start with the streams from the hand checks, one per format the playback spec names, so the list also serves as a format check.
