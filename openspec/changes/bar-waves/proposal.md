# Proposal

## Why

The waves around the big play button (#70) say at a glance that a station plays. They show only on
the station's page, on Now playing and, since #119, in the pane of a wide window. On a narrow window
the player bar, and on the phone the mini-player, is what stays on every screen while the user
browses, and its play button turned into a stop button is the only sign there. The owner asked for
the waves on the bar's button too. #70's proposal kept them off it because the button is 44 px,
"too small for rings that read"; the owner overrules that.

## What Changes

- While the selected station's state is Playing, the play button of the player bar, which is the
  phone's mini-player too, shows the same rings as the big one: they spread out from it and fade,
  one after another, and pause while the app is hidden.
- With reduced motion asked for, it shows the one still ring.
- The rows' play buttons stay still, so a list never has a row that moves.
- The requirement names the pane of a wide window (app-shell) among the places of the big button's
  waves. The pane reuses `StationView` and shows them already, as an app test pins; the text didn't
  name it, as the pane came after it.
- Never two animations at once on one screen: once #124 lands, the bar isn't shown on Now playing,
  on the selected station's own page, or on a wide window while a station is selected, and the
  buttons that are show rings only for the selected station.

This change builds on #124 (the pane, and no bar on the selected station's page): its proposal can
merge before, but it is implemented after #124 merges, from `main`.

It covers the user story's Feature 6 (complete information about the playing station). It settles
no numbered open question.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `station-page`: "Waves around the play button while the station plays" names the player bar's
  button and the pane, and the "Small buttons" scenario is for the rows only.
- `playback`: "Rebuffering counts as playing" calls them the waves around the play button, not the
  large one, and the "Waves while rebuffering" scenario covers the bar.

## Impact

- `src/Neradio.UI/PlayButton.razor`: the attribute is set for the player bar's button too.
- `src/Neradio.UI/PlayerBar.razor`: asks for the waves on its button.
- `src/Neradio.UI/wwwroot/neradio.css`: the rings are drawn on any `.play-btn[data-waves]`, not on
  `.play-btn--big` only.
- Tests: `PlayWavesTests` (bar carries the attribute, rows don't) and `WavesTests` (the bar's button
  runs the rings on Windows and the phone, the rows' don't).
- No change to how the player plays, to the library or to the layouts.
