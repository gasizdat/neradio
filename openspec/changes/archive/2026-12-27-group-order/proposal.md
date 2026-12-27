# Proposal

## Why

A group lists its stations in the order they were added, and nothing in the app can change it, so a long
group looks unsorted. A user asked for a way to put a group's stations in order (#174).

## What Changes

- **"Reorder" on a group's page** opens a screen with the group's stations, where the user moves them: by
  dragging a station by its handle, or by picking it and pressing "Top", "Up", "Down" or "Bottom".
- **"Sort" on that screen** puts all of them in order by name, country or genre, A–Z or Z–A. The user can then
  go on moving stations by hand.
- **The new order shows at once, and nothing is saved until "Done".** "Cancel" leaves the group as it was.
- It covers Favorites and the user's own groups. A station added later goes to the end, as now.

It extends UC3, custom groups. It settles no open question.

These choices are proposed here for the owner's review:

- **A sort is a one-time command.** The group doesn't stay sorted as stations are added or renamed.
- **Country sorts by the code the row shows**, such as `DE`, and **genre by all of a station's genres as the
  row shows them**, so `Latino, News` and `News, Latino` sort far apart. A station that has none goes last, A–Z
  and Z–A alike.
- **Names sort by the device's language**, so on a Russian device names in Cyrillic come before Latin ones.
- **Leaving the screen another way, as with Android's Back, is a Cancel**, and the app doesn't ask first.
- **The screen has no play buttons.** What plays goes on, and the player bar stays.
- **Browse and the order of the groups themselves stay as they are.**

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `groups`: a group's stations are in the order they were added until the user changes it, and how a sort orders
  them.
- `group-screens`: "Reorder" on a group's page, and the Reorder screen.
- `app-shell`: the Reorder screen's title in the phone layout. Its Back button comes from a rule for every screen
  without a tab of its own, in place of the list of such screens.

## Impact

- `Neradio.Core`: `UserLibrary` can set a group's order, and a sort of stations by name, country or genre.
- `Neradio.UI`: the Reorder screen and its route, a button on the group's page, and the dragging in
  `neradio.js`.
- Tests: Core, UI, and app tests on Windows and the phone.
- `library.json` holds each group's stations in order already, so its format doesn't change. An export (list-export)
  follows the group's order already.
- No new dependency.
