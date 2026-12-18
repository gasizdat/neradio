# Design

## Context

Browse's head, the search field, the search-in choice (`.segmented`), the catalog notice and the
genre chips, sits at the top of the page, which scrolls in `.main`, the scroll area all screens
share. On the phone the top bar with the screen's title is outside `.main`; on the desktop the
page's own `h1` scrolls with it. The list is a `Virtualize` inside `.main`, and `neradio.js` keeps
Browse's scroll position and puts it back when Browse shows again. The search and the filters live
in `BrowseFilter`, a service, so any control bound to it applies to the list.

## Goals / Non-Goals

**Goals:** the search field and the filters in reach at any scroll position, with the full head
unchanged at the top.

**Non-Goals:** a pinned bar on other screens; changing the search or the filters themselves; hiding
the bar while scrolling down and showing it on the way up.

## Decisions

### The search field itself pins

The search field and the drop-down button sit in one bar, `position: sticky; top: 0` in `.main`. At
the top it's in its usual place; once scrolled, it stays above the list. Being the same element, the
field keeps its text, the focus and the caret, and the keyboard stays up on the phone. The bar takes
the page's background, across the gutters, so the rows pass under it unseen, and a `z-index` of 1:
each row's logo is positioned, and without it later rows would paint over the bar and its drop-down.
`.main` gets a `scroll-padding-top` of the bar's height, so a row focused with Tab isn't hidden under
it.

*Alternative:* a second, compact field shown while scrolled. It would need its text kept in step
with the full field, and the focus would jump between them as the head scrolls in or out.

### The page knows when its head has scrolled away

`neradio.js` watches the end of the head, the bottom of the genre chips, against the bottom of the
bar, at each scroll of `.main` and as the bar, `.main` or Browse changes size: the catalog notice
going or the chips wrapping anew moves the end with no scroll. It tells Browse through a
`[JSInvokable]` method only when the head goes from in view to scrolled away or back. The head counts
as scrolled away only once its end is at or above the bar's bottom: on a short window, a phone in
landscape say, the end can be below the bottom edge at the top of the list, and that's still the
full head. The first-match scroll leaves the end the page's gap above the bar's bottom, so rounding
can't bring it back. Browse then draws the drop-down button and its dot, and closes the drop-down
when the head is back. Browse starts the watch after its first render with its list, once its scroll
position is back, and the watch stops when the head is gone from the page.

*Alternative:* an `IntersectionObserver`. It tells only when its target starts or stops crossing
the area, so a jump from below the area's bottom to above its top, at the top of a short window,
goes untold. The checks cost one layout read per scroll event, and a call to Browse only on a change.

*Alternative:* CSS alone, with an attribute set by the script. The dot and the button's
`aria-expanded` depend on the filter's state, which only Browse has, and bUnit couldn't test the
compact state without a browser. With the method, bUnit calls it as the script would.

### The drop-down draws the same controls again

While it's open, the bar draws the search-in choice and the genre chips under the field, from the
same markup as the head's, as a panel positioned over the list. The panel is at most as tall as the
space left under the bar, and scrolls on its own beyond that, so a short window or the soft
keyboard doesn't cut off its last genres; at its end, a scroll doesn't run on into the list. Both
copies are bound to
`BrowseFilter`, so a choice in one shows in the other, and the head's copy is out of view meanwhile.
The list keeps its position, as nothing in it moves. The panel's groups get labels of their own, so
a screen reader doesn't hear two "Genre" groups.

*Alternative:* moving the head's controls into the panel. Their place in the head would collapse and
shift the list, which the spec forbids.

### A change while compact shows the list from its first match

Kept where it was, the scroll position would land somewhere in the middle of the new matches, or be
cut back without notice when they're fewer. So when a change of the search, the scope or the genre
changes the matching stations while the bar is compact, Browse asks the script, after rendering the
new list, to scroll `.main` to where the head ends, which puts the first match just under the bar
and keeps the bar compact. A change that leaves the same stations, a scope with an empty field or a
trailing space, keeps the user's place. When the matches are too few to scroll that far, the script
scrolls `.main` to its top instead: stopping short would leave the head half under the bar, with no
drop-down button to reach the rest. The full head is then back, and the drop-down closes with the
compact state. At the top nothing scrolls, as now. #108 doesn't say this; it's proposed for the
owner's review.

*Alternative:* keeping the position. It's what the page does today at the top, where the list starts
under the head anyway, but scrolled down it hides the first matches above the bar.

### Only the user's scrolling closes it

A choice in the drop-down scrolls the list to its first match, and a shorter list makes the browser
move the scroll position to fit; both fire scroll events of their own. So the script closes the
drop-down only on a scroll the user made: one of `.main` within 300 ms of a wheel, a touch move, a
press on the scroll bar or a scroll key. Either may come first, as the listeners are passive and the
phone's WebView scrolls before it tells them. Input on the bar counts too, as a wheel or a swipe over
the field scrolls the list; a sideways swipe along the panel's chips and the panel's own scrolling
scroll something else, which doesn't pair. Keys typed in the field and Space on a button, which
presses it, don't count; other scroll keys on a row's button do. The first-match scroll forgets the
input before it, so the tap that chose doesn't pair with it. A time, not a mark cleared at the
scroll's end, as a wheel turned at the list's end scrolls nothing and would leave a mark for the
script's next scroll. The script watches only while the drop-down is open, read
from the button's `aria-expanded`, and tells Browse once, through a second `[JSInvokable]` method;
flinging the closed list sends nothing across the WebView's bridge. When the list gets so short
that the head is back in view, the head's own controls are there, and the drop-down closes with the
compact state.

*Alternative:* closing on any scroll event. Choosing a genre that narrows the list would close the
drop-down, against "Choose a genre from the drop-down".

### The catalog notice stays in the head

It's about the whole list, and a starter list is short, so the user sees it at the top. Neither the
bar nor the drop-down shows it.

### The dot and the button

The button is an icon button with the chevron icon, labelled "Filters", with `aria-expanded`. The
dot is a small accent circle on its corner, drawn while a scope or a genre other than All is chosen,
and the label then says "Filters, narrowed", so a screen reader hears it too.

## Risks / Trade-offs

- [The pinned bar covers the first row under it] → It's the height of the search field, and the row
  passes under it as the list scrolls; `scroll-padding-top` keeps Tab's focus out from under it.
- [`Virtualize` resizes its spacers as the list scrolls] → The watched element is above the list,
  which the spacers don't move; the app tests check both platforms.
- [The user scrolls the list and, within 300 ms, a choice in the drop-down scrolls it again] → The
  drop-down closes; no one opens it and chooses as fast.
- [A scroll key or a scroll-bar drag is missed, and the drop-down stays open] → It still closes with
  its button or when the head comes back; the app tests scroll with the wheel and touch.

## Migration Plan

None: no stored data changes.
