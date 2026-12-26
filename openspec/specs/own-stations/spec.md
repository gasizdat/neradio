# own-stations Specification

## Purpose

Lets the user add a station of their own by its stream address, find it beside the lists' stations, and delete it again.

## Requirements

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
When the address is a stream of a station that Browse lists, compared as "Normalized stream URL" (station-lists) says, Add SHALL add no station. It SHALL open that station's page and say that the station is already there. If only the user's data keeps that station in Browse, it SHALL count as added by the user from then on. Of several stations with the address, here and in "Address of a station that's gone", Add SHALL take the first whose primary stream it is, or else the first.

#### Scenario: Station in the catalog
- **WHEN** the catalog has `Jazz Lounge` with the stream `https://a.example/live`, and the user adds `http://a.example/live` under the name `Mine`
- **THEN** the page of `Jazz Lounge` opens, still under that name, and the app says that the station is already there

#### Scenario: Address of two stations
- **WHEN** a list has `One` and then `Two`, with IDs of their own and both with the stream `https://a.example/live`, and the user adds that address
- **THEN** no station is added, and the page of `One` opens

#### Scenario: Station of a removed list, in Favorites
- **WHEN** the user removed a list whose station A is in Favorites, adds A's address, and then takes A out of Favorites
- **THEN** Browse still lists A

### Requirement: Address of a station that's gone
The address of a station that Browse no longer lists SHALL add it under the name that the user typed. One that the user deleted SHALL come back as a new station, with only the typed address and name. Any other that the app still knows, such as a recent station (recent-stations), SHALL come back as its list had it, with the typed name as the user's name for it (station-overrides).

#### Scenario: Added again after a delete
- **WHEN** the user deletes `Kichen`, which they had added as `http://a.example/live`, and adds `https://a.example/live` as `Kitchen`
- **THEN** the page of `Kitchen` opens, without a `Renamed` tag, and its play button plays `https://a.example/live`

#### Scenario: Recent station of a removed list
- **WHEN** the user removed the list that had `Radio One`, only "Recently played" still lists it, and the user adds its address as `Kitchen`
- **THEN** Browse lists `Kitchen`, "Recently played" lists it in the place of `Radio One`, and its page gives `Radio One` as the original name

#### Scenario: Selected station of a removed list
- **WHEN** `Radio One` plays, the user removes its list, adds its address as `Kitchen`, and stars the station on Now playing
- **THEN** it plays on, the player bar shows `Kitchen`, and Favorites still holds `Kitchen` after a restart

### Requirement: Where the user's own stations are
Browse SHALL list the stations the user added after the lists' stations, in the order they were added, and before those shown only for the user's data. They SHALL be found by search, starred, grouped, renamed and exported as any other station.

#### Scenario: Found by search
- **WHEN** the user added `Kitchen Radio` and types `kitchen` in Browse
- **THEN** Browse lists `Kitchen Radio`

#### Scenario: Order after a restart
- **WHEN** the user adds A, then B, puts B in Favorites, and the app restarts
- **THEN** Browse lists A, then B

#### Scenario: Later in the catalog too
- **WHEN** a later catalog has a station with the address of one the user added
- **THEN** Browse lists it once, in the catalog's place, with the catalog's name, and it's still in the user's groups

#### Scenario: Moved within the catalog
- **WHEN** the app has started with a catalog that has a station the user added, the user changes nothing, and a later catalog has that station at another address
- **THEN** Browse lists it once, and it's still in the user's groups

### Requirement: Own stations are kept
The stations the user added SHALL be the same after the app restarts and after it's updated to a newer version. When the app starts, one that a list has too SHALL take that list's values, its name included. Once the list is gone, it SHALL have the values that "Stations the user's data refers to" (user-library) gives it. Adding and deleting one SHALL be changes that "Saved at each change" (user-library) covers, one that can't be saved included.

#### Scenario: Restart
- **WHEN** the user added `Kitchen Radio`, put it in no group, and the app restarts
- **THEN** Browse still lists it

#### Scenario: Add that can't be saved
- **WHEN** the user presses Add while the device's storage is full
- **THEN** no station is added, the app says that the change couldn't be saved, and the sheet stays open with what the user typed

### Requirement: Deleting an own station
The page of a station the user added SHALL have "Delete station" while no list has the station. Now playing, and the pane beside other screens, SHALL NOT have it. It SHALL remove the station from the app, from its groups and the recent stations (recent-stations) too, go back to the screen the user came from, and say that the station was deleted.

#### Scenario: Delete
- **WHEN** `Kitchen Radio` is in Favorites, and the user presses "Delete station" on its page
- **THEN** neither Browse nor Favorites lists it, and the app says that it was deleted

#### Scenario: Delete the station that played last
- **WHEN** `Jazz Lounge` played, then `Kitchen Radio`, the user deletes `Kitchen Radio`, and the app restarts
- **THEN** `Jazz Lounge` is the selected station, and "Recently played" doesn't list `Kitchen Radio`

#### Scenario: Delete that can't be saved
- **WHEN** the user presses "Delete station" while the device's storage is full
- **THEN** the station stays, in its groups and among the recent stations too, with its page open, and the app says that the change couldn't be saved

#### Scenario: Catalog's station
- **WHEN** the user opens the page of a station that a list has
- **THEN** it has no "Delete station"

#### Scenario: Pane of a wide window
- **WHEN** the window is 1400 px wide, `Kitchen Radio` plays, and a group's page is open
- **THEN** the pane shows `Kitchen Radio` without "Delete station"

### Requirement: Deleting the selected station or a switch's old one
When the deleted station is the selected one, playback SHALL stop as by the user's own stop, and the app SHALL be as it is before any station is selected. When it's the old station of a switch, heard at that moment or not, it SHALL fall silent at once, and the switch SHALL end there: the deleted station SHALL NOT come back, and the other one SHALL go on as if it had been played from a stop.

#### Scenario: Delete while it plays
- **WHEN** `Kitchen Radio` plays, and the user deletes it
- **THEN** playback stops, the player bar says that nothing is playing, and the system media controls no longer show the station

#### Scenario: Delete while the sleep timer runs
- **WHEN** the sleep timer runs, the user deletes the station that plays, and then plays `Jazz Lounge`
- **THEN** no sleep timer runs

#### Scenario: Delete as another station connects
- **WHEN** `Kitchen Radio` plays, the user plays `Jazz Lounge`, deletes `Kitchen Radio` while `Jazz Lounge` still connects, and `Jazz Lounge` can't be reached
- **THEN** `Kitchen Radio` is silent from the delete on, and the app goes on reconnecting to `Jazz Lounge`

#### Scenario: Delete a silent old station
- **WHEN** `Kitchen Radio` rebuffers, the user plays `Jazz Lounge`, deletes `Kitchen Radio` while `Jazz Lounge` still connects, and `Jazz Lounge` can't be reached
- **THEN** `Kitchen Radio` isn't selected again, and the app goes on reconnecting to `Jazz Lounge`

#### Scenario: Phone may sleep again
- **WHEN** `Kitchen Radio` plays on Android, and the user deletes it
- **THEN** the app leaves the foreground, its notification goes, and it keeps neither the phone nor its Wi-Fi awake

### Requirement: Page of a deleted station
The page of a deleted station, reached through Back, SHALL say that the station was deleted, in place of everything else a station's page shows.

#### Scenario: Back to a deleted station's page
- **WHEN** the user deletes `Kitchen Radio`, and goes back to a page of it that they opened earlier
- **THEN** the page says that the station was deleted, and has no star and no play button
