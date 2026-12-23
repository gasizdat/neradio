## MODIFIED Requirements

### Requirement: Adding a list from a file
"Add a list" SHALL let the user pick a file with the system's file picker. The app SHALL read it as a station list (station-lists) or a playlist file (playlist-lists), plain or gzipped. A list the reader accepts SHALL be added. A file the reader rejects, or that can't be read, SHALL add nothing, and the app SHALL say so. Cancelling the picker SHALL change nothing.

#### Scenario: Plain list
- **WHEN** the user picks `kitchen.json`, a station list of 3 stations the app doesn't know
- **THEN** the list is added, and its 3 stations show in Browse

#### Scenario: Gzipped list
- **WHEN** the user picks `club.json.gz`, a gzipped station list
- **THEN** the list is added

#### Scenario: Playlist file
- **WHEN** the user picks `kitchen.m3u`, a playlist of 3 titled stations the app doesn't know
- **THEN** the list is added, and its 3 stations show in Browse

#### Scenario: File that isn't a list
- **WHEN** the user picks a photo
- **THEN** no list is added, and the app says that the file isn't a station list

#### Scenario: Picker cancelled
- **WHEN** the user opens the file picker and cancels it
- **THEN** nothing changes

#### Scenario: File that can't be read
- **WHEN** the user picks a cloud file while the device has no connection, and it can't be read
- **THEN** no list is added, and the app says that the file couldn't be read

### Requirement: A group from an added list
Once a list is added, the app SHALL offer to make a group of its stations, named as the list is without its `.json`, `.m3u`, `.pls` or `.gz` endings. Accepting SHALL create a group after the others, with every station of the list in its order, known ones included. Declining SHALL add nothing more. The group SHALL be an ordinary group: later updates to the list SHALL NOT change it. A group that can't be saved SHALL leave the list added, and the app SHALL say that the group couldn't be saved.

#### Scenario: Accept the offer
- **WHEN** the user adds `kitchen.json`, which holds A, then B, and accepts the offer
- **THEN** a group `kitchen` comes after the other groups and holds A, then B

#### Scenario: Group from a playlist file
- **WHEN** the user adds `kitchen.pls` and accepts the offer
- **THEN** the group is named `kitchen`

#### Scenario: Decline the offer
- **WHEN** the user adds `kitchen.json` and declines the offer
- **THEN** the list is added, and no group is created

#### Scenario: Group with a known station
- **WHEN** the user adds a list of 3 stations, one of them already in the catalog, and accepts the offer
- **THEN** the group holds all 3 stations

#### Scenario: Group after an update
- **WHEN** the user made a group from a list from a web address, and an update adds a station to the list
- **THEN** the group doesn't hold the new station

#### Scenario: Group that can't be saved
- **WHEN** the user accepts the offer while the app's data can't be written
- **THEN** the list stays added, no group is created, and the app says that the group couldn't be saved

#### Scenario: List removed, group kept
- **WHEN** the user made a group `kitchen` from `kitchen.json`, and removes the list
- **THEN** `kitchen` still holds its stations, and they stay in Browse

### Requirement: Removing a list
Each of the user's lists SHALL have a button that removes it. Its stations SHALL leave Browse at once, except those another list has, those in a group or with the user's name or logo (user-library), and those the user added by their address (own-stations). Those SHALL stay, and still play. The catalog SHALL NOT be removable. A removal SHALL be a change that "Saved at each change" (user-library) covers, one that can't be saved included.

#### Scenario: Remove a list
- **WHEN** the user removes `kitchen.json`, whose station A is in Favorites and whose station B is in no group
- **THEN** B leaves Browse, and A stays in Favorites, still plays, and stays in Browse after the lists' stations

#### Scenario: Station another list has
- **WHEN** the user removes a list, and one of its stations is also in the catalog
- **THEN** that station stays in Browse, in the catalog's place

#### Scenario: Removed for good
- **WHEN** the user removed a list from a web address, and the app restarts
- **THEN** the app doesn't download it again

#### Scenario: Removal that can't be saved
- **WHEN** the user removes `kitchen.json` while the app's data can't be written
- **THEN** `kitchen.json` stays, with its stations in Browse, and the app says that the change couldn't be saved

#### Scenario: Station the user also added by its address
- **WHEN** a list has a station that the user had added by its address, and the user removes the list
- **THEN** Browse still lists the station
