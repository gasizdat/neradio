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
Once a list is added, the app SHALL offer to make a group of its stations, named as the list is without its `.json`, `.m3u`, `.m3u8`, `.pls` or `.gz` endings. Accepting SHALL create a group after the others, with every station of the list in its order, known ones included. Declining SHALL add nothing more. The group SHALL be an ordinary group: later updates to the list SHALL NOT change it. A group that can't be saved SHALL leave the list added, and the app SHALL say so.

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
- **WHEN** the user removes `kitchen.json`, whose station A is in Favorites and whose station B is in no group, unchanged and not added by its address, and no other list has them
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

### Requirement: Removal message
When a list is removed, the app SHALL say that it was removed and, when any of its stations stay for the user's data or because the user added them by their address (own-stations), how many.

#### Scenario: Removal message
- **WHEN** the user removes a list whose station A is in Favorites, whose station C they renamed, whose station D they had also added by its address, and whose station B is none of these, and no other list has them
- **THEN** the app says that the list was removed, and that 3 of its stations stay
- **AND** removing a list none of whose stations is grouped, changed or added by its address says only that the list was removed

### Requirement: Updates to a list from a web address
The app SHALL check each list from a web address at startup, at most once a day, and download it only when it has changed, as it does the catalog (station-catalog). A list the reader accepts SHALL replace the copy, and take effect at the next start. A check that fails, a list the reader rejects, or one that holds no stations SHALL keep the copy the app has.

#### Scenario: List changed
- **WHEN** a list from a web address has a new station since the last check, and the app checks it
- **THEN** Browse doesn't change until the next start, which lists the new station

#### Scenario: Check fails
- **WHEN** the list's web address answers with an error
- **THEN** the app keeps the copy it has, and lists its stations

#### Scenario: Update without stations
- **WHEN** the user added a `.pls` file's web address, and a later check gets a playlist with no entries
- **THEN** the app keeps the copy it has, and lists its stations at the next start too

### Requirement: Station lists screen
The Station lists screen SHALL list the catalog first, marked as built in, with how many stations the built-in list has. Then it SHALL list the user's lists in the order they were added, each with its name, where it comes from, how many stations it has, and its remove button. A list's name SHALL be its file's name, or the last part of its web address's path, or its host when the path has none. The screen SHALL have buttons for "Add a list" and "Add a station" (own-stations).

#### Scenario: Catalog and one list
- **WHEN** the user added `https://example.org/lists/club.json` with 12 stations, and opens Station lists
- **THEN** it shows the catalog, marked as built in, then `club.json`, from `example.org`, with 12 stations

#### Scenario: No lists of the user's
- **WHEN** the user has added no list and opens Station lists
- **THEN** it shows the catalog, and the buttons for "Add a list" and "Add a station" only
