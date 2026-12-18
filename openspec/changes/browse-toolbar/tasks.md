## 1. The compact bar in Browse

- [ ] 1.1 `Browse.razor`: the search field and a drop-down button in one bar; a `[JSInvokable]`
  method for the head scrolling out of view and back, and one for the user's scroll; the drop-down
  button, its `aria-expanded`, its dot and "Filters, narrowed" drawn only while compact; the drop-down
  drawing the search-in choice and the genre chips from the head's markup, under labels of its own;
  a change of the search, the scope or the genre while compact asking the script to show the list
  from its first match; the catalog notice only in the head. Verify with bUnit tests in
  `BrowseTests` for "Full head at the top", "Open the filters", "Choose a genre from the drop-down"
  (the scroll asked for), "Close with the button", "Close by scrolling", "Back to the top", "Genre
  chosen", "Scope chosen", "Nothing narrowed", "Notice with the full head only", that a scroll while
  the drop-down is closed changes nothing, and that a change at the top asks for no scroll.
- [ ] 1.2 `neradio.js`: watch the end of Browse's head with an `IntersectionObserver` on `.main`,
  discounting the bar's height, and the user's scrolling (wheel, touch move, the scroll bar, scroll
  keys); scroll `.main` to where the head ends when Browse asks; started after Browse's first render
  with its list, stopped as it goes. `neradio.css`: the sticky bar on the page's background across
  the gutters, the drop-down panel over the list, the dot, and `.main`'s `scroll-padding-top` while
  Browse shows. Verify with app tests (`NERADIO_APP_TESTS=windows,phone`), in both layouts, with the
  drop-down's selectors scoped to its panel, as the head's copies keep their place off screen:
  scrolled down, the field stays pinned with its text and the button; typing in it searches and
  shows the first match under the bar; the drop-down opens over the list without moving it, a chip
  with many stations filters from the first one and keeps it open, a genre with few brings back the
  head; its button and a wheel or touch scroll close it; the dot shows for a genre and for a scope;
  back at the top the full head and the notice show again; a scroll position Browse restores from a
  station page comes back compact; screenshots of the three states.

## 2. Wrap-up

- [ ] 2.1 `dotnet format` check, the full suite, and archive the change into `openspec/specs/`.

## Workflow follow-up

- By hand, for #97's postponed hand checks: on the A73, the pinned field with the soft keyboard up
  while the list scrolls, and a look at the three states against the owner's sketches.
