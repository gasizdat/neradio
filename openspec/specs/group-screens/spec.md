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
- **WHEN** the user presses the remove button of A on the page of `Night drive`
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
A group's page SHALL draw only the rows on screen and a few around them, as "Long lists" (browse) says, so a group made from a large list opens and scrolls as a short one does.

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
