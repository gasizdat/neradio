# group-screens Specification

## Purpose
Defines the screens for the user's groups: the Groups screen, a group's page and its "Name and logo" sheet, and the star that puts a station in Favorites or takes it out.

## Requirements

### Requirement: The star
A star button SHALL be shown on each station's row in Browse, on the station page, on Now playing, and in the player bar in the desktop layout. It SHALL be pressed while Favorites holds the station. Pressing it SHALL add the station to the end of Favorites when it isn't there, and remove it otherwise. Its label SHALL name Favorites by the name the app shows for it.

#### Scenario: Star a station
- **WHEN** Favorites doesn't hold `Jazz Lounge`, and the user presses the star on its row in Browse
- **THEN** Favorites holds `Jazz Lounge`, at its end, and the star is pressed

#### Scenario: Unstar a station
- **WHEN** Favorites holds `Jazz Lounge`, and the user presses its star on Now playing
- **THEN** Favorites no longer holds it, and its star is no longer pressed in Browse, on its page, on Now playing and in the player bar

#### Scenario: Renamed Favorites
- **WHEN** the user renamed Favorites `Best`
- **THEN** the star's label names `Best`

#### Scenario: Mini-player on the phone
- **WHEN** the app uses the phone layout
- **THEN** the mini-player has no star

### Requirement: Groups screen
The Groups screen SHALL list every group, in their order, each with its logo, its name and how many stations it holds. Favorites SHALL carry a `Built in` tag. Choosing a group SHALL open its page.

#### Scenario: First run
- **WHEN** the user opens Groups on the app's first run
- **THEN** it lists Favorites only, with a `Built in` tag, holding 0 stations

#### Scenario: Groups in order
- **WHEN** the user has Favorites with 2 stations and `Night drive` with 1
- **THEN** Groups lists Favorites, then `Night drive`, with `2 stations` and `1 station`

#### Scenario: Open a group
- **WHEN** the user chooses `Night drive` on the Groups screen
- **THEN** the page of `Night drive` opens

### Requirement: New group from the Groups screen
The Groups screen SHALL have a "New group" button, which opens a sheet with a name field. Create SHALL create the group, as "Creating a group" (groups) says, and open its page. A name that's empty after trimming SHALL create nothing, and the app SHALL ask for a name.

#### Scenario: Create a group
- **WHEN** the user presses "New group", types `Night drive` and presses Create
- **THEN** the page of `Night drive` opens, and it holds no station

#### Scenario: No name typed
- **WHEN** the user presses Create with the name field empty
- **THEN** no group is created, the sheet stays open, and the app asks for a name

### Requirement: A group's page
A group's page SHALL show the group's logo, its name, how many stations it holds, a "Name and logo" button and an "Export" button (list-export). It SHALL list the group's stations, in the group's order, each with its logo, the name the app shows, its genres and country, a play button and a button that removes it from the group. Favorites' page SHALL say that it can be renamed and given a logo, but not deleted. An empty group's page SHALL say that stations are added from their page.

#### Scenario: Group with stations
- **WHEN** the user opens the page of `Night drive`, which holds A, then B
- **THEN** the page lists A, then B, each with a play and a remove button

#### Scenario: Remove from the group's page
- **WHEN** the user presses the remove button of A, which a list has, on the page of `Night drive`
- **THEN** `Night drive` no longer holds A, and A is still in the app

#### Scenario: Play from the group's page
- **WHEN** the user presses the play button of A on a group's page
- **THEN** A plays

#### Scenario: Favorites' page
- **WHEN** the user opens the page of Favorites
- **THEN** it says that Favorites can be renamed and given a logo, but not deleted

#### Scenario: Empty group
- **WHEN** the user opens the page of a group that holds no station
- **THEN** it says that stations are added from their page

#### Scenario: Export on a group's page
- **WHEN** the user opens the page of any group, Favorites included
- **THEN** it has an "Export" button

### Requirement: Large groups
A group's page SHALL draw its rows as "Long lists" (browse) says.

#### Scenario: Large group
- **WHEN** a group holds 5,000 stations and the user opens its page
- **THEN** the page holds rows only for the stations on screen and a few around them
- **AND** scrolling to the end shows the last station's row

### Requirement: A group's name and logo sheet
A group's "Name and logo" button SHALL open a sheet with the group's name, and its logo with "Choose image…" and, while it has a picture, "Initials", which takes the picture away. Save SHALL apply both, as "Renaming a group" and "A group's logo" (groups) say, or, when they can't be saved, neither. Cancel SHALL change nothing. For any group but Favorites, the sheet SHALL have "Delete group".

#### Scenario: Rename a group
- **WHEN** the user changes the name of `Night drive` to `Late drive` in its sheet and presses Save
- **THEN** the group is named `Late drive` on its page, on the Groups screen and in the side bar

#### Scenario: Picture for a group
- **WHEN** the user chooses a picture in a group's sheet and presses Save
- **THEN** the group shows that picture as its logo

#### Scenario: Take the picture away
- **WHEN** a group has a picture, and the user chooses Initials in its sheet and presses Save
- **THEN** the group shows the initials tile of its name

#### Scenario: Cancel
- **WHEN** the user changes a group's name and picture in its sheet, and presses Cancel
- **THEN** the group's name and logo are as before, and the picture isn't kept

#### Scenario: Save that can't be saved
- **WHEN** the user renames `Night drive` to `Late drive` and chooses a picture in its sheet, and presses Save while the device's storage is full
- **THEN** the group keeps both its name and its logo, the app says that the change couldn't be saved, and the sheet stays open with the user's choices

#### Scenario: Favorites can't be deleted from the sheet
- **WHEN** the user opens the sheet of Favorites
- **THEN** it has no "Delete group"

### Requirement: Deleting a group from its sheet
"Delete group" SHALL delete the group, as "Deleting a group" (groups) says, return to the Groups screen, and say that the group's stations are still in the app. A page of a deleted group, reached through Back, SHALL say that the group was deleted.

#### Scenario: Delete a group
- **WHEN** the user presses "Delete group" in the sheet of `Night drive`
- **THEN** the Groups screen is shown without `Night drive`, and the app says that its stations are still in the app

#### Scenario: Back to a deleted group's page
- **WHEN** the user deleted `Night drive` and goes back in the history to its page
- **THEN** the page says that the group was deleted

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
