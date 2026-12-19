# Design

## Context

`PlayButton` draws every play button: the big one on `StationView` (Now playing, the station page
and the pane of #119), and the small ones of the rows and the player bar. It is a plain component,
rendered again with its parent, which for the big one is `StationView`, a `PlayerView` that renders
again on each `StateChanged`. `PlayerStatus.IsActive` says whether the button stops the station, and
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
two rings half a cycle apart, each a bordered circle that scales from the button's size to about
twice it while its opacity goes from 0.5 to 0. A pseudo-element draws no extra node, and
`transform` and `opacity` are what the compositor animates, without layout or paint, which is the
Android cost question's answer in code. The rings are `pointer-events: none` and sit behind the
button's icon.

### Reduced motion

Under `prefers-reduced-motion: reduce` the `::before` ring is shown at its middle size with no
animation, and `::after` is hidden, next to the lamp's existing rule.

### Alternatives considered

- **Animate on `IsActive`.** It would pulse while connecting too, and the lamp already marks that.
- **Waves on the small buttons.** A list would show one moving row, and the player bar's button is
  44 px, too small for rings that read.
- **A `<canvas>` or an SVG.** More code and a draw loop for what two pseudo-elements do.

## Risks

- A CSS animation that runs for hours may cost battery on the A73. The tasks measure it by hand and
  by the app test's animation check, and the fallback is the still ring everywhere.
- The ring can reach past the button's box into the next control. The controls row has gaps of
  10 px or more, and the ring fades before it gets there; the screenshot check in the tasks looks
  at that.
