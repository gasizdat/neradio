# Design

## Context

`PlayButton` draws every play button: the big one on `StationView` (Now playing and the station
page, and the pane of #119 once it lands, which reuses `StationView`), and the small ones of the
rows and the player bar. It is a plain component, rendered again with its parent, which for the big
one is `StationView`, a `PlayerView` that renders again on each `StateChanged`.
`PlayerStatus.IsActive` says whether the button stops the station, and
includes Connecting, Reconnecting, Buffering and Interrupted.

The only animation now is the lamp's blink, with its `prefers-reduced-motion` rule at the end of
`neradio.css`.

## Goals / Non-Goals

**Goals:** the rings on the big button while Playing; the still ring under reduced motion.

**Non-Goals:** waves on the small buttons; waves that follow the audio's level (that is the
visualizer, #95); a setting to turn the waves off.

## Decisions

### The state is in the markup, the motion in the CSS

`PlayButton` sets `data-waves` on the button when it's the big one, its station is the selected
one and the state is Playing. Not `IsActive`: the waves mean sound, and the other active states are
silent. The CSS draws the rings from `.play-btn--big[data-waves]` with `::before` and `::after`,
two rings half a cycle apart, each a bordered circle that scales from the button's size to 1.4
times it while its opacity goes from 0.5 to 0. `.play-btn` is an `inline-grid` with no
`position`, so the button gets `position: relative` and the pseudo-elements `position: absolute;
inset: 0`, or they would become grid items beside the icon. A pseudo-element draws no extra node, and
`transform` and `opacity` are what the compositor animates, without layout or paint, which is the
Android cost question's answer in code. The rings are `pointer-events: none`. They must sit behind the icon yet above the page,
so the button gets `isolation: isolate`, which makes it a stacking context without a `z-index` of
its own, and the pseudo-elements `z-index: -1`: they paint above the button's own background and
behind its icon, and in front of whatever is behind the button. The ring starts at the button's edge,
so its border shows only outside the button. A bare `z-index: -1` without the isolation
would send them behind the page's background, and without any `z-index` they would paint over the
icon.

The second ring starts half a cycle in with a negative `animation-delay` (-1.2 s of a 2.4 s cycle),
so it is already mid-flight when the button starts to show, rather than waiting as a solid ring at
rest.

The scale stops at 1.4 because the controls row (`.now-controls`) has a 16 px gap: a 72 px button
at 1.4 reaches 14 px beyond itself, still inside the gap, where the ring has faded out. At twice the
size, the ring would pass the neighbours while it was still about a third visible.

### While the app isn't in front

The check found that Windows' WebView2 reports a minimized window as hidden and draws no frame,
while the A73's page, sent home or with the screen off, reports hidden and still draws frames for as long as the page asks
for them (52 in a second, to a frame counter). Audio plays on in the foreground service, which may
be why the WebView isn't stopped. So the page pauses the rings itself: `neradio.js` sets
`data-hidden` on the document on `visibilitychange`, and the CSS sets the rings'
`animation-play-state` to paused under it. `PlayButton` doesn't need to know. It isn't shown that
the animation alone would keep drawing while hidden.

A window that is shown but has lost the focus keeps its rings, as the audio plays on and it still
says so: the choice of the owner, which stays unless review says otherwise. The tests pin it on
Windows (focus taken by the desktop) and on the phone (the notification shade pulled down).

### Reduced motion

Under `prefers-reduced-motion: reduce` the `::before` ring is shown at its middle size with no
animation, and `::after` is hidden, next to the lamp's existing rule.

### Alternatives considered

- **Animate on `IsActive`.** It would pulse while connecting too, and the lamp already marks that.
- **Waves on the small buttons.** A list would show one moving row, and the player bar's button is
  44 px, too small for rings that read.
- **A `<canvas>` or an SVG.** More code and a draw loop for what two pseudo-elements do.

## Risks

- A CSS animation that runs for hours may cost battery on the A73. The tasks measure it by hand,
  with the system's own figures rather than the battery percentage, and the fallback is the still
  ring everywhere. The app test only checks that an animation runs, not what it costs.
- A transform adds to the scrollable overflow of `.main`, which scrolls (`overflow-y: auto`, so
  `overflow-x` computes to `auto` too). At 1.4 times the ring reaches 14.4 px beyond the 72 px
  button, and `.page` has at least 16 px of padding on each side (`--gutter-l` and `--gutter-r`), so
  a button at the edge of a wrapped controls row still keeps the ring inside the page. The tasks
  check it on the phone at its narrowest width, with the controls wrapped.
