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
- The rules of the waves stay in one place, station-page's "Waves around the play button while the
  station plays": app-shell's "Player bar" says that the bar's button shows them as the large one
  does, and adds one scenario for each layout. The pane of a wide window (#124) shows the station as
  Now playing does, so it inherits them already, as an app test pins; it needs no wording.
- Never two animations at once on one screen: once #124 lands, the bar isn't shown on Now playing,
  on the selected station's own page, or on a wide window while a station is selected, and the
  buttons that are show rings only for the selected station.
- `openspec/config.yaml` gains a rule for spec writing: each rule is stated in one requirement and
  referred to elsewhere by name, the way this change refers to the waves, so that two copies can't
  drift apart.

This change builds on #124 (the pane, and no bar on the selected station's page): its proposal can
merge before, but it is implemented after #124 merges, from `main`.

It covers the user story's Feature 6 (complete information about the playing station). It settles
no numbered open question.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `app-shell`: "Player bar" says that its button shows the waves of station-page, with a scenario for
  the bar and one for the mini-player.
- `station-page`: "Waves around the play button while the station plays" no longer lists the
  player bar among the buttons without waves, and its "Small buttons" scenario is for the rows only.
- `playback`: "Rebuffering counts as playing" calls them the waves around the play button, not the
  large one, so the bar's don't read as part of "counts as playing".

## Impact

- `src/Neradio.UI/PlayButton.razor`: the attribute is set for the player bar's button too.
- `src/Neradio.UI/PlayerBar.razor`: asks for the waves on its button.
- `src/Neradio.UI/wwwroot/neradio.css`: the rings are drawn on any `.play-btn[data-waves]`, not on
  `.play-btn--big` only.
- Tests: `PlayWavesTests` (bar carries the attribute, rows don't) and `WavesTests` (the bar's button
  runs the rings on Windows and the phone, the rows' don't).
- `openspec/config.yaml`: the `specs` rule above.
- No change to how the player plays, to the library or to the layouts.
