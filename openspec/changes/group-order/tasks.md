# Tasks

## 1. The order in the library

- [ ] 1.1 `UserLibrary.Reorder`, in one save. Verify with Core tests: "New order" with a restart, "Station added
  meanwhile", "Station removed meanwhile", "Add to a group in the user's own order", an order that can't be saved,
  which leaves the group's, the same order, which writes nothing, and an export that follows the new order.
- [ ] 1.2 `StationOrder`. Verify with Core tests, with the culture set: each scenario of "Sorting stations", "Ties
  and gaps in a sort" and "Letters in a sort", Z–A by name and by genre with a station that has none, and two
  stations with one name, which keep their order.

## 2. The Reorder screen

- [ ] 2.1 The page and its route, its title and Back button in the shell, and "Reorder" on the group's page. Verify
  with bUnit tests: "Two stations, then one", "Open it", "Starred meanwhile", "Group deleted" and "Reorder
  screen's title".
- [ ] 2.2 Picking and the four moves. Verify with bUnit tests: "Down by one", "Pick another one", a picked station
  that leaves the group, the disabled buttons at both ends, and the place that a screen reader is told.
- [ ] 2.3 "Sort", "Done" and "Cancel". Verify with bUnit tests: all six choices, "Sort, then move" with the four
  moves, "Done", "Cancel after a sort", "Order that can't be saved", and a second press of "Done".
- [ ] 2.4 Dragging in `neradio.js`. Verify with app tests on Windows and the phone: "Drag down", "Drag past the
  edge of the screen" and one upwards, "Swipe on a row", a drag that's cut off, one under way as the screen is
  left, and that holding at either edge scrolls about as fast.

## 3. Verification

- [ ] 3.1 App tests on Windows and the phone: "Controls of a long group", "To the bottom of a long group", "Picked
  station out of view", "Android's Back", a sort by name with accents and mixed case, kept over a restart, and
  screenshots of the screen in both layouts and with a larger system font.
- [ ] 3.2 By hand on the phone: dragging with a real finger, with Android's gestures on, and the four moves with
  TalkBack.
- [ ] 3.3 `dotnet build Neradio.slnx`, the `dotnet format` check, the full suite, and the app tests on both
  platforms.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
