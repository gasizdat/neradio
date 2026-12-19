# Proposal

## Why

On a wide window the desktop layout leaves the right part of every screen empty (#119): a page is
at most 880 px wide, left-aligned, so a 1920 px window shows about 800 px of backdrop beside
Browse. The selected station's page, with its large logo, status, buffer, groups and list facts,
is a click away on Now playing, while the player bar shows only its name and one line. The owner
chose to show the station's page in that space, in place of the player bar, and to keep the
850 px switch between the layouts.

The owner also chose to hide the player bar on Now playing in the desktop layout, as the phone
layout hides its mini-player there: the screen has the player's controls itself.

## What Changes

- From 1280 px of window width, while a station is selected, the desktop layout shows the
  selected station's page, as Now playing shows it, in a pane at the right of every screen, and
  no player bar. The pane takes all the width the page leaves, so no backdrop stays between them.
  The page narrows to make room, down to about 640 px at 1280 px. A wide enough pane shows the
  logo beside the details, as Now playing does.
- The pane isn't shown on Now playing, nor on the selected station's own page, which show the
  station themselves. Those show no player bar either, on a wide window.
- Before any station is selected, a wide window has no pane, and the player bar says that nothing
  is playing, as now.
- Below 1280 px, the desktop layout is as now, except that Now playing has no player bar.
- **BREAKING** (spec): the desktop layout's player bar is no longer on every screen. The user
  story's "Desktop layout: a side bar and a permanent player bar" (Feature 4) holds below 1280 px,
  apart from Now playing.

It covers the user story's Feature 4 (the desktop layout), Feature 6 (complete information about
the playing station) and UC 3.3 (the selected station's groups, shown and changed from where it's
shown). It settles no open question. The pane shows what Now playing shows, which follows Q32's
default for "complete information".

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `app-shell`: the Desktop layout's player bar is not shown on Now playing, and a new requirement
  for the Now playing pane on wide windows.
- `now-playing`: the sleep timer's "Set on one screen, shown on the other" scenario, which set the
  timer on Now playing and read it on the player bar beside it.

## Impact

- `src/Neradio.UI/Shell.razor`: renders the pane, a new component, beside the main area, while
  `src/Neradio.UI/wwwroot/neradio.js` reports the window at least 1280 px wide.
- A new `src/Neradio.UI/NowPane.razor`: the selected station's `StationView`, when the screen
  doesn't show that station itself.
- `src/Neradio.UI/wwwroot/neradio.css`: a third column from 1280 px, the pane's one-column form of
  the station's page, the player bar hidden on Now playing in every layout and on wide windows while
  a station is selected.
- Tests: `Neradio.UI.Tests` for when the pane is rendered, and `Neradio.App.Tests` for the layout at
  1279 and 1280 px and the player bar on Now playing, on Windows and on a phone in landscape.
- No change to playback, the library or the phone layout.
