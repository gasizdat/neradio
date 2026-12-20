# Proposal

## Why

The waves around the big play button (#70) say at a glance that a station plays. They show only on
the station's page, on Now playing and, since #119, in the pane of a wide window. On a narrow window
the player bar, and on the phone the mini-player, is what stays on every screen while the user
browses, and its play button turned into a stop button is the only sign there. The owner asked for
the waves on the bar's button too, and then on the rows' buttons: the playing station's button
should look the same everywhere. #70's proposal kept them off the small buttons because they are
44 px, "too small for rings that read"; the owner overrules that.

## What Changes

- While the selected station's state is Playing, every play button of that station shows the same
  rings as the big one: they spread out from it and fade, one after another, and pause while the app
  is hidden. That is its row in Browse and in a group, and the player bar's button, which is the
  phone's mini-player too, beside the ones on its page, Now playing and the pane.
- With reduced motion asked for, it shows the one still ring.
- The other stations' buttons stay still, so a list has one row that moves, the playing one's.
- The rules of the waves stay in one place, station-page's "Waves around the play button while the
  station plays", which now covers every button of the playing station: app-shell's "Player bar"
  refers to it, and adds one scenario for each layout. The pane of a wide window (#124) shows the station as
  Now playing does, so it inherits them already, as an app test pins; it needs no wording.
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
- `station-page`: "Waves around the play button while the station plays" covers every button of the
  playing station, the player bar's and its row's included, and its "Small buttons" scenario says the
  playing row has the rings and the others none.
- `playback`: "Rebuffering counts as playing" calls them the waves around the play button, not the
  large one, so the bar's don't read as part of "counts as playing".

## Impact

- `src/Neradio.UI/PlayButton.razor`: the attribute is set for any button of the playing station, not
  the big one only.
- `src/Neradio.UI/wwwroot/neradio.css`: the rings are drawn on any `.play-btn[data-waves]`, not on
  `.play-btn--big` only.
- Tests: `PlayWavesTests` (the bar's and the playing row's buttons carry the attribute, the other
  rows' don't) and `WavesTests` (the bar's and the row's buttons run the rings on Windows and the
  phone).
- `openspec/config.yaml`: the `specs` rule above.
- No change to how the player plays, to the library or to the layouts.
