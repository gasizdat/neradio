# user-library Specification

## Purpose
Keeps what the user made, their groups and their names and logos for stations, across restarts and app updates, together with the stations those refer to.

## Requirements

### Requirement: Kept across restarts and updates
The app SHALL keep the user's groups, their order, names and logos, the stations in each group and their order, and the user's names and logos for stations. They SHALL be the same after the app restarts and after it's updated to a newer version.

#### Scenario: Restart
- **WHEN** the user has created `Night drive` with two stations, renamed one of them, and the app restarts
- **THEN** the groups are Favorites and `Night drive`, with the same stations in the same order
- **AND** the station has the user's name

#### Scenario: Update
- **WHEN** the app is updated to a newer build over the installed one
- **THEN** the user's groups, names and logos are as they were

### Requirement: Saved at each change
Each change the user makes SHALL be kept as soon as it's made. A save that's cut off, such as by the app being closed or the device losing power, SHALL leave either the state before the change or the state after it.

#### Scenario: App closed right after a change
- **WHEN** the user adds a station to Favorites and the app is closed at once
- **THEN** the station is in Favorites at the next start

### Requirement: The user's pictures are copied
A picture the user gives a station or a group SHALL be copied into the app's own data. It SHALL still show after the original file is deleted or moved. A copy that nothing uses any more SHALL be deleted.

#### Scenario: Original deleted
- **WHEN** the user gave a station a picture and then deleted the original file from the device
- **THEN** the station still shows the picture

#### Scenario: Picture replaced
- **WHEN** the user gives a station another picture, or resets its logo
- **THEN** the app no longer keeps the copy of the earlier picture

### Requirement: Stations the user's data refers to
The app SHALL keep its own copy of each station that's in a group or has the user's name or logo, with the values it last had in its list. When a list holds the same station (station-lists), the list's values SHALL be used, and the copy updated to them. A station that's in no list any more SHALL stay known to the app from its copy, and Browse SHALL list it after the list's stations.

#### Scenario: Station leaves its list
- **WHEN** a station in Favorites is no longer in the list the app ships with, after an update
- **THEN** Favorites still holds it, it still plays, and Browse lists it after the list's stations

#### Scenario: List changes the station
- **WHEN** a station in Favorites gets another logo in its list
- **THEN** Favorites shows the list's new logo

### Requirement: Unreadable data isn't overwritten
When the app can't read the user's stored data, or it's from a newer version of the app, the app SHALL start as on a first run, and SHALL keep the unreadable data aside rather than overwrite it.

#### Scenario: Damaged data
- **WHEN** the stored data isn't something the app can read
- **THEN** the app starts with Favorites only, and empty
- **AND** the stored data is still kept, under another name

#### Scenario: Data from a newer version
- **WHEN** the stored data is from a newer version of the app than the one running
- **THEN** the app starts with Favorites only, and the stored data is kept aside
