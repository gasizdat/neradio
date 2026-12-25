# list-export Specification

## Purpose
Lets the user save a group's stations as a station list in the shared format, to keep or to give to
someone else, who adds it as a list.

## Requirements

### Requirement: Exporting a group
"Export" on a group's page SHALL save the group's stations, in the group's order, as a station list of version 1 (station-lists). The system's save dialog SHALL pick where it goes, and SHALL offer the group's name, with `_` for each character Windows doesn't allow in a file's name, and `.json`, as the file's name. Cancelling the dialog SHALL change nothing. A file that can't be written SHALL leave no partial file, and the app SHALL say so.

#### Scenario: Export a group
- **WHEN** the user exports `Night drive`, which holds A, then B, and saves it
- **THEN** the file is a station list of A, then B, and the app says that it was saved

#### Scenario: Dialog's file name
- **WHEN** the user presses "Export" on the page of `Night drive`
- **THEN** the save dialog offers `Night drive.json`

#### Scenario: Dialog cancelled
- **WHEN** the user cancels the save dialog
- **THEN** no file is written

### Requirement: What an export holds
Each station SHALL be exported with the name the app shows it by, its ID if it has one, its streams in order, and its genres, country, language and bitrate where it has them. Its logo SHALL be the list's logo URL. The user's own picture SHALL NOT be exported, nor the user's groups.

#### Scenario: Renamed station
- **WHEN** the user renamed a station `Glitch` and exports a group that holds it
- **THEN** the export names it `Glitch`, with the station's own ID and streams

#### Scenario: Station with the user's picture
- **WHEN** a station has a picture the user gave it, and a logo URL from its list
- **THEN** the export has the list's logo URL

### Requirement: An export reads back
An export of a group that holds a station SHALL be a list that "Add a list" (list-sources) accepts. Added on another device, its stations SHALL match the same stations there, by the station-lists matching rules.

#### Scenario: Export added on another device
- **WHEN** an export holds a catalog station, and is added on a device with the same catalog
- **THEN** that station is known already there, and isn't listed twice
