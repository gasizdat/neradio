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
The user SHALL be able to add any station the app knows to any group, and to remove it. A group SHALL hold each station once, and a station added SHALL go to its end, so its stations are in the order they were added until the user changes it, as "Order of a group's stations" says. Adding a station that's already in the group SHALL change nothing. A station SHALL be able to be in any number of groups.

#### Scenario: Add to a group
- **WHEN** `Night drive` holds station A, and the user adds station B
- **THEN** `Night drive` holds A, then B

#### Scenario: Add to a group in the user's own order
- **WHEN** the user has put `Night drive` in the order B, A, and adds station C
- **THEN** `Night drive` holds B, A, then C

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

### Requirement: Order of a group's stations
The user SHALL be able to put the stations of any group, Favorites included, in an order of their own. The whole new order SHALL be one change, as "Saved at each change" (user-library) says. A station of the group that the new order leaves out SHALL come after the ones it has, and one that's no longer in the group SHALL NOT come back.

#### Scenario: New order
- **WHEN** `Night drive` holds A, B and C, and the user puts them in the order C, A, B
- **THEN** `Night drive` holds C, A, then B, also after a restart
- **AND** the other groups that hold them keep their own order

#### Scenario: Station added meanwhile
- **WHEN** the user is ordering Favorites, which holds A and B, as B, A, stars the playing station C in the player bar, and keeps the new order without moving C
- **THEN** Favorites holds B, A, then C

#### Scenario: Station removed meanwhile
- **WHEN** the user is ordering Favorites, which holds A, B and C, as C, B, A, takes the star off the playing station B in the player bar, and keeps the new order
- **THEN** Favorites holds C, then A

### Requirement: Sorting stations
A sort SHALL order stations by one of these, A–Z or Z–A:
- name: the name the app shows, the user's own (station-overrides) included;
- country: the station's country code;
- genre: all of its genres as one text, in the station's order, as its row shows them.

#### Scenario: By the user's name
- **WHEN** the user has renamed `Radio Zulu` to `Best of all`, and it's sorted by name, A–Z, with `Alfa FM` and `Coast`
- **THEN** they are `Alfa FM`, `Best of all`, `Coast`

#### Scenario: By country
- **WHEN** `Coast` is in `US`, `Bremen` is in `DE`, and they're sorted by country, A–Z
- **THEN** they are `Bremen`, `Coast`

#### Scenario: By genre
- **WHEN** `Coast` has the genres `pop, rock`, `Alfa FM` has `pop`, `Bremen` has `Jazz`, `Kitchen Radio` has none, and they're sorted by genre, A–Z
- **THEN** they are `Bremen`, `Alfa FM`, `Coast`, `Kitchen Radio`

### Requirement: Ties and gaps in a sort
Stations with the same country, or the same genres, SHALL be A–Z by name, also in a Z–A sort. A station without a country or without genres SHALL come after all that have one, A–Z and Z–A alike. Stations that a sort can't tell apart SHALL keep their order.

#### Scenario: By country, Z–A
- **WHEN** `Coast` and `Alfa FM` are in `US`, `Bremen` is in `DE`, `Kitchen Radio` has no country, and they're sorted by country, Z–A
- **THEN** they are `Alfa FM`, `Coast`, `Bremen`, `Kitchen Radio`

### Requirement: Letters in a sort
A sort SHALL compare names, countries and genres by the rules of the device's language, without regard to letter case. A letter with an accent SHALL sort beside the plain one where that language has them as one letter.

#### Scenario: Small letters and accents
- **WHEN** a group holds `Radio Zulu`, `radio beta`, `Ràdio Valira` and `Alfa FM`, and they're sorted by name, A–Z, on a device in English
- **THEN** they are `Alfa FM`, `radio beta`, `Ràdio Valira`, `Radio Zulu`

#### Scenario: Device in Russian
- **WHEN** a group holds `Alfa FM` and `Радио Вера`, and they're sorted by name, A–Z, on a device in Russian
- **THEN** they are `Радио Вера`, `Alfa FM`
