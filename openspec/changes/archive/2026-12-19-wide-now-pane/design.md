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
the selected one, such as the row last clicked in Browse; any other change to the phone layout. The owner
asked to hide the bar on Now playing, and in review on the selected station's own page too, in every
layout and at every width, since it repeats the page's own star, sleep timer and play button.

## Decisions

### The pane is rendered only on a wide window

A new `NowPane` component, a `PlayerView`, renders `<aside class="pane">` with the selected
station's `StationView` while a station is selected and the screen doesn't show it: the route isn't
Now playing, and the station page's station isn't the selected one. The shell passes it the screen
and the page's station, which it already parses for the top bar's title, and renders it only once
the library has loaded, as `StationView` needs. As a `PlayerView`, the pane appears with the first
station played and follows a change of station without the shell listening to the player.

The shell renders `NowPane` only while the window is at least 1280 px wide. `neradio.watchWide`, in
`neradio.js`, returns whether `matchMedia('(min-width: 1280px)')` matches and calls the shell's
`[JSInvokable]` method each time that changes. The shell calls it once, after its first render,
and sets `data-wide` on `.app` while it's wide, for the player bar's rule below. 1280 is written
only there: the CSS keys the grid and the bar on the pane and the attribute.

*Alternative:* render the pane whenever a station is selected and hide it with CSS below 1280 px,
as the side bar is hidden below 850 px, with no interop. But `StationView` ticks once a second for
as long as it shows a buffer, which is all the time a station plays. Hidden, that would re-render a
second `StationView` every second on every phone, in Browse and in the background, where the pane
never shows. Two `StationView`s in the DOM would also leave tests and screen readers' queries to
tell them apart.

### A third column only while there's a pane

`.app:has(> .pane)` becomes `236px | minmax(0, 880px) | minmax(340px, 1fr)`, with the areas
`"side main pane" "player player player"`. Without a pane, before any station is selected or on Now
playing and the selected station's page, the grid stays two columns and the page has its full
width.

The main column grows to 880 px, the page's cap, which holds its 32 px padding on each side as
every box is `border-box`, and the pane takes the rest, at least 340 px. So the page ends where the
pane starts, with no backdrop between them. Beside the pane the page's right padding is a plain
32 px, and the pane's right padding keeps a cutout clear instead, as the page's does without one:

| Window | Main column | Page inside its padding | Pane |
|--------|-------------|-------------------------|------|
| 1280   | 704         | 640                     | 340  |
| 1456   | 880         | 816                     | 340  |
| 1716   | 880         | 816                     | 600  |
| 1920   | 880         | 816                     | 804  |

At 1280 px the page is wide enough for Browse's rows and search bar, and wider than the 614 px a
page already gets at 850 px. 1280 px is a 1920 px screen at 150% scaling, so a maximized window on
the common 1080p laptop gets the pane at 125% and 150%.

The pane's `StationView` keeps the page's 880 px cap, so on a window wider than about 2050 px the
pane's own right side is backdrop, as a page's is today.

*Alternatives:* a fixed 340 px pane, which leaves about 460 px of backdrop between the page and the
pane on a 1920 px window, most of the space #119 is about; or a page that grows past 880 px beside
the pane, which stretches Browse's rows with nothing more to show in them.

### The player bar hides by what it holds

- `.app[data-route="now"] .player { display: none; }` moves out of the phone's media query, so it
  holds in both layouts. The grid's player row is `auto`, so it closes up.
- `.app[data-wide] .player:has(.now-mini)` is hidden: the bar holds `.now-mini` only while a
  station is selected. This covers the selected station's page too, which has no pane and its own controls.
  Before any station is selected, the bar holds only the "Nothing is playing" hint and stays.

*Alternative:* an attribute on `.app` set by the shell for each case. It needs the shell to follow
the player's state, which `:has` reads from the markup that's already there.

On the selected station's own page the bar is hidden at every width and in the phone layout too, which
the owner asked for in review. `PlayerBar` takes the station the screen is the page of, as `NowPane`
does, and marks its `.player-inner` with `data-own` when that is the selected station, so it follows
the player when the station changes from the media controls, and a stopped station still counts.
`.player:has([data-own])` is hidden next to the Now playing rule. The Equalizer screen keeps the bar:
it has no play button.

On the Equalizer screen for the selected station, the pane shows: the screen has no play button
of its own, and on a wide window the bar is hidden, so the pane is where playback is controlled.
Its equalizer tag and the screen edit the same setting, and both follow the library's changes.

### The pane's form by the window's width, not container queries

As the pane's width follows the window's, the window's width says which form fits. The pane is
padded 24 px on each side, or on the right as much as a cutout needs. Below 1716 px, where the
pane is under 600 px, `.pane .now` overrides the desktop two-column rules: one column, a 200 px
logo centred, the controls centred, as the phone shows them. From 1716 px the pane holds 552 px,
enough for Now playing's two-column form, the 280 px logo beside about 240 px of details, as Now
playing has at an 850 px window. There the desktop rules apply unchanged.

*Alternative:* container queries, with `container-type: inline-size` on `.pane` and `.main`, so
`StationView` lays itself out by its own width. Size containment makes the pane the containing
block of its `position: fixed` descendants, so the sheets of the pane's star, sleep timer and "Add
to group" would open inside the pane instead of over the window. That's the trap the player
bar's comment describes for `backdrop-filter`. For the same reason the pane's blur, like the
player's, goes on a `::before` layer behind it, not on the pane.

### The pane scrolls on its own

The pane scrolls apart from `.main`, so Browse's scroll position, which `neradio.js` keeps for
`.main`, isn't touched by the pane, and the station stays in view while the list scrolls. The
scrolling box is a child of `.pane`, not `.pane` itself: an absolute `::before` on a scroll
container scrolls with its content, so the blur behind the translucent chrome would scroll off and
leave the pane's lower part unblurred.

## Risks / Trade-offs

- [The first frame on a wide window has no pane] The shell learns the width after its first render,
  so a wide window that opens with a station selected shows the bar for a moment, then the pane.
  → At startup no station is selected, and after Android ends the renderer the phone is never
  wide. A tablet that restores its renderer with a station playing shows one frame of the bar.
- [Two `h1`s on a wide screen] The pane's station name is `StationView`'s `h1`, beside the screen's
  own. → It's the station's heading in a labelled `aside`, which screen readers announce as its own
  region.
- [The toast floats where there's no bar] On the desktop the toast sits 96 px up, to clear the
  player bar. On Now playing and on wide windows it now has no bar beneath it. → It still clears
  the window's bottom, and the space below it is blank. No change.
- [Tablets] An Android tablet in landscape that's at least 1280 px wide gets the pane, as the specs
  go by width alone. A phone in landscape, about 850 px, never does.
