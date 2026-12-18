## 1. The compact bar in Browse

- [ ] 1.1 `Browse.razor`: the search field and a drop-down button in one bar; a `[JSInvokable]`
  method for the head scrolling out of view and back, and one for the user's scroll; the drop-down
  button, its `aria-expanded`, its dot and "Filters, narrowed" drawn only while compact; the drop-down
  drawing the search-in choice and the genre chips from the head's markup, under labels of its own;
  a change that changes the matching stations while compact asking the script, after the render,
  to show the list from its first match; the catalog notice only in the head. Verify with bUnit
  tests in `BrowseTests` for "Full head at the top", "Open the filters", "Choose a genre from the
  drop-down" (the scroll asked for), "Same stations" (no scroll asked for), "Close with the button",
  "Close by scrolling", "Back to the top", "Genre chosen", "Scope chosen", "Nothing narrowed",
  "Notice with the full head only", and that a change at the top asks for no scroll.
- [ ] 1.2 `neradio.js`: watch the end of Browse's head with an `IntersectionObserver` on `.main`
  whose top edge sits a pixel below the bar, counting the head away only when its end is above
  that edge; while the drop-down is open, the user's scrolling outside the bar (wheel, touch move,
  the scroll bar, scroll keys), reported once, its mark cleared at the touch's end and the scroll's
  end; scroll `.main` to where the head ends when Browse asks, or to its top when the list can't
  scroll that far; started after Browse's first render with its list, stopped as it goes.
  `neradio.css`: the sticky bar with `z-index: 1` on the page's background across the gutters, the
  drop-down panel over the list, at most the height left under the bar and scrolling on its own, the
  dot, and `.main`'s `scroll-padding-top` while Browse shows. Verify with app tests
  (`NERADIO_APP_TESTS=windows,phone`), in both layouts, with the drop-down's selectors scoped to its
  panel, as the head's copies keep their place off screen: at the top of a window too short for the
  head, no drop-down button; scrolled down, the field stays pinned with its text and the button, and
  the rows' logos pass under it; typing in it searches and shows the first match under the bar, and
  a search with few matches brings back the head; the drop-down opens over the list without moving
  it, a chip with many stations filters from the first one and keeps it open, a genre with few
  brings back the head; a swipe along its chips, Space on a chip and scrolling a drop-down taller
  than the window keep it open; its button and a wheel or touch scroll of the list close it; the dot
  shows for a genre and for a scope; back at the top the full head and the notice show again; a
  scroll position Browse restores from a station page comes back compact; screenshots of the three
  states.

## 2. Wrap-up

- [ ] 2.1 `dotnet format` check, the full suite, and archive the change into `openspec/specs/`.

## Workflow follow-up

- By hand, for #97's postponed hand checks: on the A73, the pinned field with the soft keyboard up
  while the list scrolls, and a look at the three states against the owner's sketches.
