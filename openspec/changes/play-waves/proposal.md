# Proposal

## Why

A station's page has no sign that the station plays, apart from its play button turning into a
stop button (#70). Since #68 the status line and the track title show only on the selected
station's page, so a glance at another station's page says nothing about what plays. Rings that
spread out from the big play button, like radio waves, would say it at a glance, on the station's
page and on Now playing alike.

#70 left four questions open. This proposal settles them with defaults, for the owner to overrule
in review:

- **Which states animate:** only Playing. Connecting, Reconnecting, Buffering and Interrupted are
  silent, and the lamp already blinks for the first three. Waves that start with the sound and stop
  with it say "you hear this now". This is a deliberate exception to playback's rule that a
  rebuffering station counts as playing for every other requirement, including the screens' play and
  stop buttons: the button still stops it, but the waves stop while it rebuffers and start again when
  it plays on.
- **Which buttons:** only the big one, on the station's page and on Now playing. The pane of a wide window (#119) shows
  the same `StationView`, so it gets the waves once it lands. The player bar's and the rows'
  small buttons stay still, so a list never has a row that moves and at most one animation runs at
  a time.
- **Reduced motion:** with `prefers-reduced-motion: reduce`, a still ring shows in place of the
  moving ones, so the sign stays.
- **Cost on Android:** the rings animate only `transform` and `opacity`, on the two pseudo-elements of
  one button, which the compositor draws without layout or paint. The tasks check this on the A73.

## What Changes

- While the selected station's state is Playing, its big play button shows rings that spread out
  from it and fade, one after another, without end.
- In any other state, and on any other station's page, the button shows none.
- With reduced motion asked for, the button shows one still ring while Playing, and no animation.
- The player bar's and the rows' play buttons are as now.

It covers the user story's Feature 6 (complete information about the playing station). It settles
no numbered open question.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `station-page`: a new requirement, "Waves around the play button while the station plays".
- `playback`: "Rebuffering counts as playing" names the waves as its one exception, with a scenario.

## Impact

- `src/Neradio.UI/PlayButton.razor`: a `data-waves` attribute on the big button while its station
  is the selected one and the state is Playing.
- `src/Neradio.UI/wwwroot/neradio.css`: the rings, a `@keyframes` for them, and the reduced-motion
  form.
- Tests: `Neradio.UI.Tests` for when the button carries the attribute, and `Neradio.App.Tests` for
  the animation running or not on Windows and on the phone, and the still ring under reduced motion.
- No change to how the player plays, to the library or to the layouts.
