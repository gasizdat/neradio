# Design

## Context

`PlayButton` draws every play button. It sets `data-waves` when it is the big one (`Big`), its
station is the selected one and the state is Playing, and `neradio.css` draws the rings from
`.play-btn--big[data-waves]::before` and `::after`, paused under `[data-hidden]` and still under
reduced motion (#123). The player bar (`PlayerBar`, a `PlayerView`) renders `<PlayButton Station=...>`
for the selected station, small, and the CSS lays the same markup out as the desktop's bar and as
the phone's mini-player. The bar isn't shown on Now playing and on the selected station's own page,
nor on a wide window while a station is selected (#124), so where it does show, nothing else shows
rings for the selected station.

## Goals / Non-Goals

**Goals:** the rings on the bar's button, the same as on the big one.

**Non-Goals:** waves on the rows' buttons; a different ring for the small size; a setting.

## Decisions

### A parameter says where, not the size

`PlayButton` gets `[Parameter] bool Waves`, and `var waves = (Big || Waves) && Player.Station ==
Station && Player.State == PlayerState.Playing;`. `PlayerBar` passes `Waves`. `Big` stays a size:
a big button that never shows waves would be a surprise, and a small one that does is the bar's.
The bar's button is always the selected station's, so the station test holds there too.

*Alternative:* drop the size from the test, so any button of the playing station shows rings. A
playing station's row in Browse would animate as well, which the owner didn't ask for.

### The CSS draws the rings on any button with the attribute

`.play-btn--big[data-waves]` becomes `.play-btn[data-waves]`, in the rings' rule, the `[data-hidden]`
pause and the reduced-motion rule: the attribute says where, so the selector needn't. The rings
scale with the button, from its size to 1.4 times it: 8.8 px beyond a 44 px button.

### The reach in the bar

The big button's rings had to stop short of the 16 px gap between the controls. In the bar the
controls are 4 px apart (`.player-controls`), but the star and the sleep timer are 44 px buttons
with 22 px icons, so their glyphs are 11 px inside their edges: a ring that reaches 8.8 px past the
play button, at 50% opacity at most, passes over a neighbour's empty padding, not its glyph. The
bar has room above and below it, and the phone's mini-player has padding to the screen's edge.
These are not measured; the tasks check them by eye on both platforms and on the phone at its
narrowest width, with the sleep timer showing its time left, which is the widest the controls get.
If a ring is clipped or crosses a glyph, the bar gets a smaller `scale` through a custom property
rather than a second keyframe.

### One requirement for the waves

The waves' rules, Playing only, the silent states, reduced motion and the pause while hidden, stay in
station-page's requirement, which the bar's button follows by reference from app-shell's "Player bar",
as playback's requirement and app-shell's pane do already. A MODIFIED block repeats the whole of its
requirement in the delta, but after the archive there is still one. The mini-player is covered too,
as "Player bar" names it. The "Small buttons" scenario keeps its name, which a modified requirement can't change, and now says the rows only.

The pane reuses `StationView`, so its big button has the rings already (`PaneTests` asserts it), and app-shell says the pane shows the station as Now playing does, so it needs no wording of its own.

## Risks

- One more animation runs while a station plays on Browse, on any narrow window and on the phone,
  where none did. It is the same two pseudo-elements, `transform` and `opacity` only, paused when
  the app is hidden. #123's battery hand check (its task 3.2, postponed to #97) measures the rings
  on Now playing; the bar's cost is the same kind, so that run is made with the rings on the bar
  too, and no second one.
- The phone's mini-player sits at the bottom edge, and a ring that reaches past it may be clipped
  by the screen or the tab bar's border. The tasks look at it.
