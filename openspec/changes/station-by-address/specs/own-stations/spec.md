## Purpose
Lets the user add a station of their own by its stream address, find it beside the lists' stations, and delete it again.

## ADDED Requirements

### Requirement: Adding a station by its address
"Add a station" SHALL open a sheet with a field for the stream address and one for the name. Add SHALL add a station with that address as its only stream and open its page. The address SHALL be an absolute http or https URL, and can be a playlist's (playback). The app SHALL NOT connect to it before the user plays the station.

#### Scenario: Add a station
- **WHEN** the user types `https://a.example/live` and `Kitchen Radio`, and presses Add
- **THEN** the page of `Kitchen Radio` opens, and its play button plays `https://a.example/live`

#### Scenario: Playlist address
- **WHEN** the user adds a station whose address ends in `.pls`
- **THEN** the station plays the streams that the playlist lists

#### Scenario: Offline
- **WHEN** the user adds a station while the device has no connection
- **THEN** the station is added

### Requirement: What the sheet refuses
An address that isn't an absolute http or https URL SHALL add nothing, and the app SHALL say that it needs an http or https address. A name that's empty after trimming SHALL add nothing, and the app SHALL ask for a name. The sheet SHALL stay open with what the user typed.

#### Scenario: Not a web address
- **WHEN** the user types `a.example` or `ftp://a.example/live` as the address and presses Add
- **THEN** no station is added, the app says that it needs an http or https address, and the sheet keeps both fields

#### Scenario: No name
- **WHEN** the user types an address and no name, and presses Add
- **THEN** no station is added, and the app asks for a name

### Requirement: Address of a known station
When the address is a stream of a station the app already knows and lists, by the station-lists matching rules, Add SHALL add nothing. It SHALL open that station's page and say that the station is already there.

#### Scenario: Station in the catalog
- **WHEN** the catalog has `Jazz Lounge` with the stream `https://a.example/live`, and the user adds `http://a.example/live` under the name `Mine`
- **THEN** the page of `Jazz Lounge` opens, still under that name, and the app says that the station is already there

### Requirement: Where the user's own stations are
Browse SHALL list the stations the user added after the lists' stations, in the order they were added, together with those shown only for the user's data. They SHALL be found by search, starred, grouped, renamed and exported as any other station. Their page SHALL NOT say that they're in no list.

#### Scenario: Found by search
- **WHEN** the user added `Kitchen Radio` and types `kitchen` in Browse
- **THEN** Browse lists `Kitchen Radio`

#### Scenario: Page of an own station
- **WHEN** the user opens the page of a station they added, which is in no group
- **THEN** the page doesn't say that it's in none of the station lists

#### Scenario: Later in the catalog too
- **WHEN** a later catalog has a station with the address of one the user added
- **THEN** Browse lists it once, in the catalog's place, with the catalog's name, and it's still in the user's groups

### Requirement: Own stations are kept
The stations the user added SHALL be the same after the app restarts and after it's updated to a newer version. Adding and deleting one SHALL be changes that "Saved at each change" (user-library) covers, one that can't be saved included.

#### Scenario: Restart
- **WHEN** the user added `Kitchen Radio`, put it in no group, and the app restarts
- **THEN** Browse still lists it

#### Scenario: Add that can't be saved
- **WHEN** the user presses Add while the device's storage is full
- **THEN** no station is added, the app says that the change couldn't be saved, and the sheet stays open with what the user typed

### Requirement: Deleting an own station
The page of a station the user added SHALL have "Delete station" while no list has the station. It SHALL remove the station from the app, from its groups too, go back to the screen the user came from, and say that the station was deleted. When it's the selected station, playback SHALL stop, and the app SHALL be as it is before any station is selected. The page of a deleted station, reached through Back, SHALL say that it was deleted.

#### Scenario: Delete
- **WHEN** `Kitchen Radio` is in Favorites, and the user presses "Delete station" on its page
- **THEN** neither Browse nor Favorites lists it, and the app says that it was deleted

#### Scenario: Delete while it plays
- **WHEN** `Kitchen Radio` plays, and the user deletes it
- **THEN** playback stops, the player bar says that nothing is playing, and the system media controls no longer show the station

#### Scenario: Catalog's station
- **WHEN** the user opens the page of a station that a list has
- **THEN** it has no "Delete station"
