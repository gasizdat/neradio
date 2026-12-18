# Proposal

## Why

Browse's search field, its search-in choice and the genre chips scroll away with the station list, so
searching again or changing a filter means scrolling back to the top. On the phone there's no scroll
bar to drag, and with the catalog's thousands of stations that's a long swipe back (#108).

## What Changes

- At the top of the list, Browse looks as it does now: the search field, the search-in choice, the
  catalog notice when there is one, and the genre chips.
- Once the search-in choice and the chips have scrolled out of view, the search field stays pinned
  above the list as a compact bar, with a drop-down button (˅) beside it. It is the same field: the
  same text and the same search, and typing in it doesn't lose the focus.
- Pressing ˅ opens the search-in choice and the genre chips under the bar, over the list, which keeps
  its position; the button turns into ˄. Pressing ˄, or scrolling the list, closes them. Choosing a
  scope or a chip keeps them open.
- While the bar is compact, a change of the search or a filter that changes the matching stations
  shows the list from its first match, just under the bar. When the matches don't fill the screen,
  Browse goes back to its top with the full head, and the drop-down closes. A change that leaves the
  same stations keeps the user's place. #108 doesn't say this; it's proposed for the owner's review.
- While the bar is compact and a scope or a genre other than All is chosen, the drop-down button shows
  a dot, so the user knows the list is narrowed.
- Scrolling back to the top brings back the full head, in place.
- The catalog notice stays where it is, under the search field at the top. It isn't in the compact bar
  or the drop-down: it's about the list as a whole, and the user saw it at the top. This settles the
  question #108 left to the proposal.
- In both layouts, the phone's and the desktop's.

Covers Feature 9 (search and filter stations). It settles no open question in `UserStory.md`. The
owner's sketches aren't in the repository or #108, so the bar's look follows the issue's description
and the screens' style.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `browse`: the search field and the filters stay in reach while the list scrolls, with the compact
  bar, its drop-down and its dot; the catalog notice shows only with the full head.

## Impact

- UI: `Browse.razor`'s head: the search field and a drop-down button in a bar that pins, and the
  drop-down with the search-in choice and the genre chips. `neradio.css` for the pinned bar, the
  drop-down and the dot; `neradio.js` tells Browse when its head has scrolled away and when the user
  scrolls.
- Tests: bUnit for the drop-down, the dot and the filters inside it; app tests on Windows and the
  phone for the pinned bar, its drop-down over the list, and the head coming back at the top.
- No Core change and no new dependency.
