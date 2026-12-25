# playlist-lists Specification

## Purpose

Defines how a playlist file, `.m3u` or `.pls`, is read as a station list, and which of its entries are one station.

## Requirements

### Requirement: Playlist files are station lists
Where the app reads a list the user adds, and at each later update of it, it SHALL also read an M3U or a PLS playlist, plain or gzipped. The content SHALL tell the format, not the file's name. A PLS file starts with `[playlist]`. An M3U file starts with `#EXTM3U` or `#EXTINF`, or its first line that's neither blank nor a comment is an http or https URL. Letter case SHALL NOT matter. A file in none of the formats SHALL be rejected, as a file that isn't a station list is.

#### Scenario: M3U file
- **WHEN** the user picks a file with `#EXTM3U`, and then two titled http addresses
- **THEN** the list is added with two stations

#### Scenario: M3U file without its header
- **WHEN** the user picks a file that starts with a blank line and `#extinf:-1,Jazz Lounge`, and then has `https://a.example/live`
- **THEN** the list is added with the station `Jazz Lounge`

#### Scenario: PLS from a web address
- **WHEN** the user adds the web address of a `.pls` file as a list
- **THEN** the list is added with the stations it holds, and is checked once a day as other lists from a web address are

#### Scenario: Wrong ending
- **WHEN** the user picks a PLS playlist named `radio.txt`
- **THEN** the list is added

#### Scenario: Web page
- **WHEN** the user adds the web address of an HTML page
- **THEN** no list is added, and the app says that it isn't a station list

### Requirement: HLS playlists aren't lists
An HLS playlist SHALL be rejected, as a file that isn't a station list is: it's one station's stream, which "Add a station" (own-stations) takes.

#### Scenario: HLS address added as a list
- **WHEN** the user adds an HLS playlist's web address as a list
- **THEN** no list is added, and the app says that it isn't a station list

### Requirement: Stations of a playlist file
Each entry whose address is an absolute http or https URL SHALL give a station with that stream, in the file's order, named by the entry's title: in an M3U file, what follows the first comma outside quotes in the `#EXTINF` line before it. Any other entry, such as a music file's path, SHALL be skipped. An entry without a title SHALL be named by its address's host, port and path, as the rest can hold a key.

#### Scenario: Titles
- **WHEN** an M3U file has `#EXTINF:-1,Jazz Lounge` before `https://a.example/live`
- **THEN** it gives the station `Jazz Lounge` with that stream

#### Scenario: Commas in the line
- **WHEN** an M3U file has `#EXTINF:-1 group-title="Jazz, Blues",Jazz Lounge, Berlin` before an address
- **THEN** the station is named `Jazz Lounge, Berlin`

#### Scenario: Entry without a title
- **WHEN** an M3U file has `https://a.example/live` with no title before it
- **THEN** it gives a station named `a.example/live`

#### Scenario: Key in the address
- **WHEN** an M3U file has `https://a.example:8000/live?key=1234` with no title before it
- **THEN** it gives a station named `a.example:8000/live`, which plays the whole address

#### Scenario: Music files
- **WHEN** a playlist file holds only paths such as `D:\Music\song.mp3`, after `#EXTM3U`
- **THEN** no list is added, and the app says that the list holds no stations

### Requirement: Text of a playlist file
A playlist file SHALL be read as UTF-8. One that isn't valid UTF-8 SHALL be read in the Windows code page of the language the device had when the list was added, at later starts and updates too.

#### Scenario: Older encoding
- **WHEN** the device's language is German, and an M3U file in Windows-1252 has the title `Radio München`
- **THEN** the station is named `Radio München`

#### Scenario: Older encoding in Russian
- **WHEN** the device's language is Russian, and an M3U file in Windows-1251 has the title `Радио Джаз`
- **THEN** the station is named `Радио Джаз`

#### Scenario: Device's language changed since
- **WHEN** the user added a Windows-1251 list while the device's language was Russian, changes the language to English, and restarts the app
- **THEN** Browse lists `Радио Джаз` as before

### Requirement: Entries that are one station
Entries of a playlist file that follow one another with the same title SHALL be one station: the first one's address is its primary stream, and the others' are its alternates, in the file's order. Titles SHALL be compared without regard to letter case and to a server's number. Entries without a title SHALL each be a station. "Each station appears once per list" (station-lists) SHALL then apply, as to any list.

#### Scenario: One station on four servers
- **WHEN** a PLS file has four entries, titled `Groove Salad (#1): chilled beats` to `Groove Salad (#4): chilled beats`
- **THEN** it gives one station, `Groove Salad: chilled beats`, with the first address as its primary stream and three alternates

#### Scenario: Same title further down
- **WHEN** an M3U file has the titles `Jazz Lounge`, `Radio Bremen` and `Jazz Lounge` again, each with its own address
- **THEN** it gives three stations

### Requirement: A server's number in a title
A server's number in parentheses, such as `(#2)` or `(#2 - 41/500)`, SHALL NOT be part of the station's name. Any other text in parentheses SHALL stay. A title that's empty without the number SHALL count as no title.

#### Scenario: Listeners after the number
- **WHEN** a PLS file has the title `(#1 - 41/500) Jazz Lounge`
- **THEN** the station is named `Jazz Lounge`

#### Scenario: Other text in parentheses
- **WHEN** a playlist file has the title `Z100 (#1 Hit Music Station)`
- **THEN** the station is named `Z100 (#1 Hit Music Station)`

#### Scenario: Nothing but the number
- **WHEN** a PLS file has the titles `(#1 - 41/500)` and `(#2 - 12/500)`
- **THEN** it gives two stations, each named by its address
