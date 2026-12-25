# list-sources Specification

## Purpose
Lets the user add station lists of their own, from a file or a web address, beside the catalog, and
keeps them, updates them and removes them.

## Requirements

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

### Requirement: Adding a list from a web address
"Add a list" SHALL also take a web address: an absolute http or https URL. The app SHALL download it and read it as a file is read. A download that fails, or takes over 60 seconds, SHALL add nothing, and the app SHALL say so. A web address that's already one of the user's lists SHALL add nothing, and the app SHALL say that the list is already there.

#### Scenario: List from a web address
- **WHEN** the user adds `https://example.org/stations.json`, which serves a station list
- **THEN** the list is added, and its stations show in Browse

#### Scenario: Address that isn't a web address
- **WHEN** the user enters `example` or `ftp://example.org/stations.json`
- **THEN** no list is added, and the app says that it needs an http or https address

#### Scenario: Offline
- **WHEN** the user adds a web address while the device has no connection
- **THEN** no list is added, and the app says that the list couldn't be downloaded

#### Scenario: Same address twice
- **WHEN** the user adds a web address that's already one of their lists
- **THEN** no list is added, and the app says that the list is already there

### Requirement: Size of a list
A file or download over 32 MB, or that unpacks to over 32 MB, SHALL add nothing, and the app SHALL say that the list is too large.

#### Scenario: Huge file
- **WHEN** the user picks a 100 MB file
- **THEN** no list is added, and the app says that the list is too large

### Requirement: Known stations are skipped
A station in an added list that the app already knows, by the station-lists matching rules, SHALL NOT be listed again. It SHALL keep its values until the next start, and then have those of the first list that has it. The user's own name and logo SHALL stay. Once a list is added, the app SHALL say how many of its stations are new and how many another list, the catalog or one the user added, already has. A station known only from the user's data counts as new.

#### Scenario: Station already in the catalog
- **WHEN** the user adds a list of 3 stations, and one of them has the ID of a catalog station
- **THEN** Browse shows that station once, with the catalog's name, and the app says that 2 stations are new and 1 was already known

#### Scenario: Station the user renamed
- **WHEN** the user renamed a catalog station `Glitch`, and adds a list that has the same station under another name
- **THEN** the station is still named `Glitch`

#### Scenario: List removed and added again
- **WHEN** the user removed `kitchen.json`, whose 3 stations no other list has and one of which is in Favorites, and adds it again
- **THEN** its 3 stations show in Browse in `kitchen.json`'s place, and the app says that 3 stations are new

### Requirement: The app keeps a copy of each list
The app SHALL keep a copy of each list the user adds, in its own data. A list SHALL still be there after the app restarts, after the original file is moved or deleted, and while the device is offline. A list whose copy can't be saved, such as on a full disk, SHALL NOT be added, and the app SHALL say that it couldn't be saved.

#### Scenario: Original file deleted
- **WHEN** the user added `kitchen.json`, then deleted the file, and the app restarts
- **THEN** the list's stations still show in Browse

#### Scenario: Offline start
- **WHEN** the user added a list from a web address, and the app starts with no connection
- **THEN** the list's stations show in Browse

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

### Requirement: Order of the lists' stations
The built-in list's stations SHALL come first: the catalog's, or the starter list's and then a first catalog's. Then each added list's stations SHALL follow, list by list in the order the lists were added, each list's in its own order. Each station SHALL show once, in the place of the first list that has it now. Adding or removing a list while the app runs SHALL take effect at once, in that order.

#### Scenario: Two lists
- **WHEN** the user added `kitchen.json`, then `club.json`
- **THEN** Browse lists the catalog's stations, then `kitchen.json`'s that the catalog doesn't have, then `club.json`'s that neither has

#### Scenario: List added before the first catalog
- **WHEN** the user adds `kitchen.json` while the starter list is listed, and then the first catalog arrives
- **THEN** Browse lists the starter list's stations, then the catalog's other ones, then `kitchen.json`'s that neither has

#### Scenario: Station a first catalog shares with an added list
- **WHEN** the user added `kitchen.json` with station K while the starter list is listed, and then the first catalog arrives with K
- **THEN** Browse shows K once, among the catalog's stations

#### Scenario: Station two lists share
- **WHEN** the user added `kitchen.json`, then `club.json`, both with station S, and removes `kitchen.json`
- **THEN** S stays in Browse, in `club.json`'s place

#### Scenario: List added while a removed list's station is shown
- **WHEN** the user removed a list whose station A is in Favorites and in no other list, and then adds `club.json`, which doesn't have A
- **THEN** Browse lists `club.json`'s new stations before A

### Requirement: Lists that add nothing
A file whose content is the same as one of the user's lists SHALL add nothing, and the app SHALL say that the list is already there. A list the reader accepts but that has no usable station SHALL add nothing, and the app SHALL say that it holds no stations.

#### Scenario: Same file twice
- **WHEN** the user picks `kitchen.json` again, unchanged since they added it
- **THEN** no list is added, and the app says that the list is already there

#### Scenario: List without stations
- **WHEN** the user picks `{"version": 1, "stations": []}`
- **THEN** no list is added, and the app says that the list holds no stations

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

### Requirement: Station lists screen
The Station lists screen SHALL list the catalog first, marked as built in, with how many stations the built-in list has. Then it SHALL list the user's lists in the order they were added, each with its name, where it comes from, how many stations it has, and its remove button. A list's name SHALL be its file's name, or the last part of its web address's path, or its host when the path has none. The screen SHALL have buttons for "Add a list" and "Add a station" (own-stations).

#### Scenario: Catalog and one list
- **WHEN** the user added `https://example.org/lists/club.json` with 12 stations, and opens Station lists
- **THEN** it shows the catalog, marked as built in, then `club.json`, from `example.org`, with 12 stations

#### Scenario: No lists of the user's
- **WHEN** the user has added no list and opens Station lists
- **THEN** it shows the catalog, and the buttons for "Add a list" and "Add a station" only
