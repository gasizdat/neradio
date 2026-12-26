## ADDED Requirements

### Requirement: Reorder on a group's page
The page of a group that holds two or more stations, Favorites included, SHALL have a "Reorder" button, which opens the group's Reorder screen.

#### Scenario: Two stations, then one
- **WHEN** the user opens the page of a group that holds two stations, and then of one that holds one
- **THEN** the first has a "Reorder" button, and the second has none

### Requirement: Reorder screen
The Reorder screen SHALL show the group's name and list its stations, in the group's order as it opens, each with its logo, the name the app shows, its genres and country, a handle to drag it by and a button that picks it. A row SHALL NOT link to the station's page, and SHALL have neither a play nor a remove button. The rows SHALL be drawn as "Long lists" (browse) says.

#### Scenario: Open it
- **WHEN** the user presses "Reorder" on the page of `Night drive`, which holds A, then B
- **THEN** the Reorder screen shows `Night drive` and lists A, then B, each with a handle

#### Scenario: Group deleted
- **WHEN** the user goes back in the history to the Reorder screen of a group they've deleted
- **THEN** it says that the group was deleted

### Requirement: Controls stay in view
"Sort", "Cancel" and "Done" SHALL stay in view above the Reorder screen's list, however far it's scrolled, and so SHALL the picked station's name, its place and the buttons that move it.

#### Scenario: Controls of a long group
- **WHEN** a group holds 500 stations, and the user picks the first one and scrolls its Reorder screen to the end
- **THEN** "Sort", "Cancel" and "Done" are still in view, and so are the picked station's name, its place and its four buttons

### Requirement: Group changed while it's reordered
A station that the group gains while its Reorder screen is shown SHALL join the end of the list, and one that it loses SHALL leave the list, at once.

#### Scenario: Starred meanwhile
- **WHEN** the Reorder screen shows Favorites in the desktop layout, and the user stars the playing station in the player bar
- **THEN** the station is at the end of the list

### Requirement: Moving a station without dragging
While a station is picked on the Reorder screen, the screen SHALL name it and its place, such as `3 of 20`, and SHALL have "Top", "Up", "Down" and "Bottom", which move it there or by one place. It SHALL stay picked after a move, and the list SHALL scroll to its row. It SHALL be picked until the user presses its button again or picks another one, or it leaves the group. A button that wouldn't move it SHALL be disabled. A screen reader SHALL be told the new place.

#### Scenario: Down by one
- **WHEN** the list is A, B, C, and the user picks A and presses "Down"
- **THEN** the list is B, A, C, A is still picked, and the screen shows `2 of 3`

#### Scenario: To the bottom of a long group
- **WHEN** the user picks the first of 500 stations and presses "Bottom"
- **THEN** it's the last one, its row is in view, and "Down" and "Bottom" are disabled

#### Scenario: Picked station out of view
- **WHEN** the user picks the first of 500 stations, scrolls to the end, and presses "Down"
- **THEN** it's the second one, and its row is in view

#### Scenario: Pick another one
- **WHEN** A is picked, and the user picks B, and then presses B's button again
- **THEN** B is picked in place of A, and then none is, and the four buttons are gone

### Requirement: Dragging a station
The user SHALL be able to drag a station by its handle, by touch or with a mouse, to any place in the list. While it's dragged, the screen SHALL show where it would go, and SHALL scroll the list while the finger or pointer is near its top or bottom edge. A drag that the system cuts off, or that's under way as the user leaves the screen, SHALL move nothing. Touching a row anywhere but on its handle and its button SHALL scroll the list as elsewhere.

#### Scenario: Drag down
- **WHEN** the list is A, B, C, and the user drags A by its handle to below B
- **THEN** the list is B, A, C

#### Scenario: Drag past the edge of the screen
- **WHEN** a group holds 500 stations, and the user drags the third one to the bottom edge, holds it there while the list scrolls, and drops it between two stations that weren't on screen before
- **THEN** it's between those two

#### Scenario: Swipe on a row
- **WHEN** the user swipes up over the stations' names on the phone
- **THEN** the list scrolls, and its order is as it was

### Requirement: Sort on the Reorder screen
"Sort" SHALL offer name, country and genre, each A–Z and Z–A. Choosing one SHALL put the list in that order at once, as "Sorting stations" (groups) says, and show it from its top. The user SHALL be able to sort again, and to move stations, afterwards.

#### Scenario: Sort, then move
- **WHEN** the list is B, C, A, and the user sorts it by name, A–Z, and then drags C to the top
- **THEN** the list is C, A, B

### Requirement: Done and Cancel
"Done" SHALL save the list's order as the group's, as "Order of a group's stations" (groups) says, and go back to the group's page. When it can't be saved, the screen SHALL stay open with the list as the user left it, and the app SHALL say that the change couldn't be saved. "Cancel" SHALL go back to the group's page and leave the group's order as it was before the screen opened. Leaving the screen any other way SHALL do as "Cancel" does.

#### Scenario: Done
- **WHEN** the user sorts `Night drive` by name, A–Z, and presses "Done"
- **THEN** its page lists its stations in that order

#### Scenario: Cancel after a sort
- **WHEN** the user drags a station of `Night drive`, sorts the list, and presses "Cancel"
- **THEN** its page lists its stations in the order they had before

#### Scenario: Android's Back
- **WHEN** the user sorts `Night drive` on the phone, and presses Android's Back button
- **THEN** its page is shown, with its stations in the order they had before

#### Scenario: Order that can't be saved
- **WHEN** the user sorts `Night drive` and presses "Done" while the device's storage is full
- **THEN** the screen still shows the sorted list, the app says that the change couldn't be saved, and the group's order is as it was
