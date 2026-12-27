# Design

## Context

A `Group` holds its stations in `Members`, a list that only `UserLibrary` changes, and `library.json` stores them
in that order. The group's page draws them with `Virtualize`, which keeps only the rows near the screen in the
page. `neradio.js` has no pointer handling, and `.main` is the one scroll area of every screen.

Dragging was tried on 2026-12-26 in the debug build, with a group of 500 stations and a script put into the
group's page: a copy of the row follows the pointer, the page's own rows stay where they are, and the list
scrolls near its edges.

| | Galaxy A73, touch | Windows, mouse down | Windows, mouse up |
|---|---|---|---|
| From, to | 2 → 79 | 1 → 32 | 124 → 55 |
| Scrolled | 4,976 px | 1,887 px | 4,595 px |
| The dragged row left the page | yes | yes | yes |
| Drag ended as the pointer was let go | yes | yes | yes |
| Slowest frame | 42 ms | 50 ms | 50 ms |
| Frames with no row in the middle of the list | 0 | 0 | 0 |

With the mouse held near an edge for the same 4 seconds, the list scrolled 2.4 times as far up as down. The cause
wasn't found. The built screen, which scrolls by the time passed, doesn't show it: on Windows it did 877 px a
second down and 871 up.

The touches came from `adb shell input motionevent`, and the mouse from the WebView's DevTools, so a real finger is
still to be checked by hand.

## Goals / Non-Goals

**Goals:** a group's order that the user sees before it's saved, in one write, for groups of thousands too.

**Non-Goals:**

- Groups that stay sorted, and the order of the groups themselves.
- Reordering for playlists (#11), whose proposal can reuse the dragging if it fits.
- Moving several stations at once.

## Decisions

### A screen with its own address

`groups/{key}/order`, a page of its own beside `GroupPage`. The new order lives in the page alone, so leaving it in
any way, Android's Back included, drops it, and that's what Cancel does. "Cancel" and "Done" go back with
`history.back`, as "Delete station" does, and a second press of either does nothing.

`Shell.Parse` splits an address in two, and so would take `favorites/order` for a group's key: it gets a case for
the new screen, in the Groups section, with a Back button and the title `<group's name> - Reorder`. The desktop layout has no
Back link on it, as "Cancel" is that.

*Alternative:* a mode of the group's page. Back would then leave the page, or need an entry in the history made by
hand.

### `UserLibrary.Reorder(group, stations)`

It takes the stations the group still has, in the given order, then the group's others in their own order, and
saves once. So a station added or removed meanwhile is right whatever the screen did. An order that's the same as
the group's writes nothing. The screen follows `UserLibrary.Changed` with the same rule, so what it shows is what
"Done" saves.

### The sort is in `Neradio.Core`

A `StationOrder` sorts stations by a key (name, country or genres) and a direction, with
`StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true)`, and LINQ's stable `OrderBy`. Tried on .NET
10: `Ràdio Valira` comes between `RADIO BETA` and `Radio Zulu`, where an ordinal comparison puts it after both. In
Swedish `Ätna` comes after `Zen`, and in Russian `Радио` comes before `Apex`, as those languages have it. On
Windows the current culture is the one of the regional format, which can differ from the display language: it's
the one that Windows sorts by. Only the PC's sorting was tried. Android's .NET uses the system's own ICU, so an
app test sorts on the phone too. The genres' text is the one `StationLook.Details` shows, so both take it from one
place.

Z–A turns round the key only: first the stations that have the key, A–Z or Z–A by it, then by name, A–Z. A sort by
name has no second key.

### Dragging: JavaScript draws, Blazor moves

`neradio.js` handles the drag from `pointerdown` on a handle to `pointerup`. It draws the copy that follows the
pointer and the line where the station would go, scrolls `.main` near its edges, and at the end tells the page
"from this place to that one". It never moves Blazor's rows, which would break its next render.

- `.main` captures the pointer, not the handle: the dragged row leaves the page as the list scrolls, and its
  capture with it.
- Each row carries its place in the list, and the row under the pointer gives the target. Rows aren't 65 px
  high with a larger system font, so a place isn't worked out from the scroll position.
- The handle has `touch-action: none`, so a touch on it drags, and one elsewhere on the row scrolls.
- `pointercancel` moves nothing. A second finger is ignored.
- The upper edge that scrolls the list starts under the bar with "Done", which covers the list's top.
- The speed grows to the edge. On the phone it was about 825 px a second near the bottom one, some 13 rows; a
  long group also has "Top" and "Bottom".
- As the user leaves the screen, a drag ends: the copy goes, and the page is told nothing.

*Alternative:* HTML's own drag and drop. It's made for a mouse, and how touch does with it in the WebView wasn't
tried.

*Alternative:* a library, such as SortableJS. It moves the rows itself, which fits neither `Virtualize` nor Blazor.

### Picking a station, then moving it

A row's second button picks its station, and the bar then shows its name, its place and the four moves. Four
buttons on each row don't fit the phone's 384 px, and a menu on each row would close after each step. The place is
a live region, so TalkBack reads it after a move. The rows carry no `Edited` tag:
"The user's changes are marked" (station-overrides) names the screens that have it.

After a move the list scrolls, if it must, so that the row shows. `Virtualize` may have taken that row out of the
page, so `.main` first goes to about its place, by the height of a row that's drawn, and then to the row itself
once it's there.

### The bar

"Sort", "Cancel" and "Done" are in a bar pinned to the top of `.main`, as Browse's search bar is. The scroll area
gets its height as `scroll-padding-top`, so a row that has the focus isn't left under it. "Sort" opens its six
choices under the button, as Browse's drop-down does.

## Risks / Trade-offs

- [A Back pressed by mistake drops the user's work] → Asking first would be the app's first such question, and
  a sort is one press to make again. The owner can choose otherwise.
- [Android's own edge gestures can take a drag that starts at the screen's side] → The handle is inside the
  page's margin. A real finger is checked by hand.
- [An order sorted on one device isn't sorted by another device's language] → It's only the group's order from then
  on, and there's no sync.
