# groups Specification

## Purpose
Lets the user keep stations together: Favorites, the groups they create, what each group holds and in what order, and the groups that contain a station.

## Requirements

### Requirement: Favorites
The app SHALL always have a group named Favorites until the user renames it. It SHALL be the first group, and it SHALL NOT be deletable. It's the only group the app provides; genres, countries and other catalog categories SHALL NOT be groups.

#### Scenario: First run
- **WHEN** the app runs for the first time
- **THEN** it has one group, Favorites, and it's empty

#### Scenario: Favorites can't be deleted
- **WHEN** the user asks to delete Favorites
- **THEN** Favorites stays, with its stations

#### Scenario: Genres aren't groups
- **WHEN** the known stations have the genres `jazz` and `ambient`
- **THEN** the only group is still Favorites

### Requirement: Creating a group
The user SHALL be able to create a group with a name that isn't empty after trimming. The name SHALL be kept trimmed. A new group SHALL be empty and come after every existing group. Two groups can have the same name.

#### Scenario: New group
- **WHEN** the user has Favorites and `Sunday mornings`, and creates a group named `  Night drive `
- **THEN** the groups are Favorites, `Sunday mornings` and `Night drive`, in that order
- **AND** `Night drive` is empty

#### Scenario: Name of spaces only
- **WHEN** the user tries to create a group named `   `
- **THEN** no group is created

### Requirement: Renaming a group
The user SHALL be able to rename any group, Favorites included. A name that's empty after trimming SHALL leave the group's name as it was.

#### Scenario: Rename Favorites
- **WHEN** the user renames Favorites to `Best`
- **THEN** the first group is named `Best` and still can't be deleted

#### Scenario: Empty name
- **WHEN** the user renames a group to an empty name
- **THEN** the group keeps its name

### Requirement: A group's logo
The user SHALL be able to give any group a picture of their own as its logo, and to take it away. A group without one, or with one that "Station logo" (app-shell) would replace with a tile, SHALL show the initials tile of its name.

#### Scenario: Picture for a group
- **WHEN** the user gives `Night drive` a picture
- **THEN** the group shows that picture as its logo

#### Scenario: Picture taken away
- **WHEN** the user takes away the picture of a group that has one
- **THEN** the group shows the initials tile of its name

### Requirement: Deleting a group
The user SHALL be able to delete any group except Favorites. Its stations SHALL stay in the lists and the other groups that have them, with the names and logos the user gave them. One that no list has any more SHALL stay in the app while "Stations the user's data refers to" (user-library) keeps it.

#### Scenario: Delete a group
- **WHEN** a renamed station is in `Night drive` and in Favorites, and the user deletes `Night drive`
- **THEN** the groups no longer include `Night drive`
- **AND** the station is still in Favorites, with the user's name

### Requirement: Stations in a group
The user SHALL be able to add any station the app knows to any group, and to remove it. A group SHALL hold each station once, in the order they were added. Adding a station that's already in the group SHALL change nothing. A station SHALL be able to be in any number of groups.

#### Scenario: Add to a group
- **WHEN** `Night drive` holds station A, and the user adds station B
- **THEN** `Night drive` holds A, then B

#### Scenario: Added twice
- **WHEN** the user adds station A to a group that holds A and B
- **THEN** the group still holds A, then B

#### Scenario: In several groups
- **WHEN** the user adds station A to Favorites and to `Night drive`
- **THEN** both groups hold A

#### Scenario: Remove from a group
- **WHEN** the user removes station A from Favorites, and A is also in `Night drive`
- **THEN** Favorites no longer holds A, and `Night drive` still does

### Requirement: One station, whatever list it came from
A group SHALL hold a station by its identity (station-lists). An entry from another list, or from an update of the same list, that's the same station SHALL count as that station in the group.

#### Scenario: Station gains an ID
- **WHEN** a station without an ID is in Favorites, and a list entry with an ID matches it by stream URL
- **THEN** Favorites still holds that one station, now with the ID

#### Scenario: Same station from another list
- **WHEN** station A is in Favorites, and the user adds a station from another list that has A's ID
- **THEN** Favorites holds A once

### Requirement: The groups that contain a station
The app SHALL tell which groups contain a station, in the order the groups are listed.

#### Scenario: Station in two groups
- **WHEN** station A is in `Night drive` and in Favorites
- **THEN** the groups that contain A are Favorites, then `Night drive`

#### Scenario: Station in no group
- **WHEN** station A is in no group
- **THEN** no group contains A
