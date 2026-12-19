# Design

## Context

`Shell.razor` holds both layouts in one tree, and the CSS picks one by the window's width: from
850 px the `.app` grid is `236px | 1fr` over a full-width player row, and below it the top bar,
the mini-player and the tabs. Every screen's `.page` is at most 880 px wide, at the left of the
main column, so it already narrows: at an 850 px window it's 614 px wide.

`StationView` is both Now playing and the station page. From 850 px it lays out in two columns, a
280 px logo beside the info, by a viewport media query. Its star, sleep timer and "Add to group"
open sheets, `.sheet-layer`, that are `position: fixed` over the whole window.

The shell follows the library and the route, but not the player's state: its only player event is
`SwitchCancelled`. `PlayerView` components render again on each `StateChanged`.

The phone layout hides the mini-player on Now playing with `.app[data-route="now"] .player`, inside
the phone's media query.

## Goals / Non-Goals

**Goals:** the pane and the player bar's rules in the app-shell delta, with one `StationView` for
the pane, Now playing and the station page.

**Non-Goals:** a slimmer side bar; a lower 850 px switch; a pane that shows a station other than
the selected one, such as the row last clicked in Browse; any change to the phone layout.

## Decisions

### The CSS decides the width; the shell decides whether there's a station to show

A new `NowPane` component, a `PlayerView`, renders `<aside class="pane">` with the selected
station's `StationView` while a station is selected and the screen doesn't show it: the route isn't
Now playing, and the station page's station isn't the selected one. The shell passes it the screen
and the page's station, which it already parses for the top bar's title, and renders it only once
the library has loaded, as `StationView` needs. As a `PlayerView`, the pane appears with the first
station played and follows a change of station without the shell listening to the player.

The CSS hides `.pane` below 1280 px, as it hides the side bar below 850 px.

*Alternative:* a `matchMedia` listener in `neradio.js` telling the shell when the window crosses
1280 px, so the pane isn't rendered at all below it. It saves the hidden pane's renders (see
Risks), but adds interop and a second way of choosing a layout, where the shell's rule is that the
CSS chooses.

### A third column only while there's a pane

From 1280 px, `.app:has(> .pane)` becomes `236px | minmax(0, 1fr) | 340px`, with the areas
`"side main pane" "player player player"`. Without a pane, before any station is selected or on Now
playing and the selected station's page, the grid stays two columns and the page has its full
width.

The pane is 340 px, so at 1280 px the main column is 704 px and the page 640 px inside its padding:
wide enough for Browse's rows and search bar, and wider than the 614 px a page already gets at
850 px. 1280 px is a 1920 px screen at 150% scaling, so a maximized window on the common 1080p
laptop gets the pane at 125% and 150%.

The `.page` keeps its 880 px cap: on a window wider than 1456 px, the space between the page and
the pane stays as backdrop.

### The player bar hides by what it holds

- `.app[data-route="now"] .player { display: none; }` moves out of the phone's media query, so it
  holds in both layouts. The grid's player row is `auto`, so it closes up.
- From 1280 px, `.player:has(.now-mini)` is hidden: the bar holds `.now-mini` only while a station
  is selected. This covers the selected station's page too, which has no pane and its own controls.
  Before any station is selected, the bar holds only the "Nothing is playing" hint and stays.

*Alternative:* a data attribute on `.app` set by the shell for each case. It needs the shell to
follow the player's state, which `:has` reads from the markup that's already there.

### The pane's one-column form by scoped rules, not container queries

`.pane .now` overrides the desktop two-column rules: one column, a 200 px logo centred, the
controls centred, as the phone shows them.

*Alternative:* container queries, with `container-type: inline-size` on `.pane` and `.main`, so
`StationView` lays itself out by its own width. Size containment makes the pane the containing
block of its `position: fixed` descendants, so the sheets of the pane's star, sleep timer and "Add
to group" would open inside the 340 px pane instead of over the window. That's the trap the player
bar's comment describes for `backdrop-filter`. For the same reason the pane's blur, like the
player's, goes on a `::before` layer behind it, not on the pane.

### The pane scrolls on its own

`.pane` has `overflow-y: auto`, apart from `.main`, so Browse's scroll position, which
`neradio.js` keeps for `.main`, isn't touched by the pane, and the station stays in view while the
list scrolls.

## Risks / Trade-offs

- [The hidden pane renders below 1280 px] On the phone and narrower desktop windows, the pane's
  `StationView` is in the tree while a station is selected, hidden, and renders once a second while
  it shows a buffer. → The diff is one number. The player bar is already hidden and rendered on the
  phone's Now playing. If it shows on Android's battery use, the `matchMedia` alternative replaces
  it.
- [Two `StationView`s in the tree] Below 1280 px, the hidden pane's elements, such as `.now-name`,
  are in the DOM beside a station page's. → The pane comes after `.main`, so a query finds the
  page's first. Tests that look for a station page's elements scope them to `.page`.
- [Two `h1`s on a wide screen] The pane's station name is `StationView`'s `h1`, beside the screen's
  own. → It's the station's heading in a labelled `aside`, which screen readers announce as its own
  region.
- [The toast floats where there's no bar] On the desktop the toast sits 96 px up, to clear the
  player bar. On Now playing and on wide windows it now has no bar beneath it. → It still clears
  the window's bottom, and the space below it is blank. No change.
- [Tablets] An Android tablet in landscape that's at least 1280 px wide gets the pane, as the specs
  go by width alone. A phone in landscape, about 850 px, never does.
