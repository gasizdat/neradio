# station-catalog Specification

## Purpose
Defines the station catalog: the stations it holds and where they come from, how their IDs last from one release to the next, and how the app downloads it, keeps it and falls back when it has none.

## Requirements

### Requirement: Catalog source
The catalog SHALL be built from IPRD (International Public Radio Directory) and published from neradio's catalog repository, `gasizdat/neradio-catalog`, under the MIT license with IPRD's copyright notice. It SHALL be a station list in the station-lists format, gzipped, at `https://github.com/gasizdat/neradio-catalog/releases/latest/download/stations.json.gz`.

#### Scenario: Published catalog is a station list
- **WHEN** the catalog's build publishes a release
- **THEN** its `stations.json.gz` unpacks to a station list of version 1 that the app reads without rejecting it

### Requirement: Stations the catalog keeps
The catalog SHALL hold IPRD's stations that passed IPRD's last stream check or haven't been checked, and SHALL leave out those that failed it. An IPRD entry with the same normalized stream URL (station-lists) as an earlier one SHALL be left out.

#### Scenario: Failed stream check
- **WHEN** IPRD's validation results mark a station's stream as failing
- **THEN** the catalog doesn't hold it

#### Scenario: Unchecked station
- **WHEN** IPRD has no validation result for a station's stream
- **THEN** the catalog holds it

#### Scenario: Same stream twice in IPRD
- **WHEN** IPRD lists two entries whose stream URLs differ only in `http` and `https`
- **THEN** the catalog holds one station, from the first entry

### Requirement: Catalog fields
Each catalog station SHALL have an ID, its IPRD name and stream URL, and the logo and genres IPRD gives it. Its country SHALL be the country of the IPRD file that lists it. The catalog SHALL NOT give a language or a bitrate, as IPRD guesses them.

#### Scenario: Station from a country file
- **WHEN** IPRD lists a station with a logo and the genres `Hits` and `Pop` in `streams/ad/ad.m3u`
- **THEN** its catalog entry has an ID, its name, stream and logo, the genres `Hits` and `Pop`, the country `AD`, and no language or bitrate

### Requirement: Catalog IDs last
Each catalog station SHALL have a UUID that stays the same in later releases while the station is in IPRD. A station whose normalized stream URL (station-lists) is unchanged SHALL keep its ID. A station with a new URL SHALL take the ID of a last-release station whose URL is gone, when that's the only such station with its name (ignoring case) and country, and it's the only new-URL station with them. Any other station SHALL get a new UUID.

#### Scenario: Unchanged station
- **WHEN** a station is in two consecutive releases with the same stream URL
- **THEN** it has the same ID in both

#### Scenario: Station moves to another URL
- **WHEN** a station's stream URL changes from one release to the next, its old URL is gone from IPRD, and no other station of the last release whose URL is gone, and no other station with a new URL, has its name and country
- **THEN** it keeps its ID

#### Scenario: Two stations with one name
- **WHEN** a station's stream URL changes, and two stations of the last release whose URLs are gone have its name and country
- **THEN** it gets a new ID

#### Scenario: Two new stations with one name
- **WHEN** two stations with new URLs have the name and country of one station of the last release whose URL is gone
- **THEN** both get new IDs

#### Scenario: Name match ignores letter case
- **WHEN** a station's URL changes, its old URL is gone, its name changes from `Radio X` to `RADIO X`, and no other station has that name
- **THEN** it keeps its ID

#### Scenario: New station
- **WHEN** a station appears in IPRD for the first time
- **THEN** it gets a new UUID that no earlier release used

### Requirement: When the app checks for an update
The app SHALL check for a newer catalog at startup when it hasn't checked in the last 24 hours, and not otherwise. A check that gets no full answer, such as one made offline or one whose download is interrupted, SHALL count as no check, so the next start tries again. The check SHALL NOT delay the app's start or playback.

#### Scenario: Second start in a day
- **WHEN** the app checked for the catalog 3 hours ago and starts again
- **THEN** it doesn't check again

#### Scenario: Next day
- **WHEN** the app last checked 25 hours ago and starts
- **THEN** it checks for a newer catalog

#### Scenario: Offline start
- **WHEN** the app starts without a network connection and its check fails
- **THEN** the app starts with the stations it had, and checks again at its next start

### Requirement: Downloaded only when changed
The app SHALL ask for the catalog with the ETag of the catalog it holds, and SHALL download it only when the server says it has changed.

#### Scenario: Catalog unchanged
- **WHEN** the app checks and the server answers that the catalog hasn't changed
- **THEN** the app downloads nothing and keeps its catalog

#### Scenario: Catalog changed
- **WHEN** the app checks and the server sends a newer catalog
- **THEN** the app stores it together with its ETag

### Requirement: Stored catalog
The app SHALL keep the last catalog it downloaded and read in its data folder, and use it at each start. A download that the app can't read as a station list, or that's interrupted, SHALL be dropped, and the catalog it had SHALL stay.

#### Scenario: Start with a stored catalog
- **WHEN** the app has a stored catalog and starts offline
- **THEN** Browse lists the stored catalog's stations

#### Scenario: Unreadable download
- **WHEN** the server sends a catalog that isn't a station list
- **THEN** the app keeps the catalog it had and lists its stations
- **AND** it doesn't download again until 24 hours later

#### Scenario: Interrupted download
- **WHEN** the connection drops while the app downloads a newer catalog
- **THEN** the app keeps the catalog it had, and its next check tries again

### Requirement: Starter list until the first catalog
Until the app has a stored catalog, it SHALL list the starter list it ships with.

#### Scenario: First run offline
- **WHEN** the app runs for the first time without a network connection
- **THEN** Browse lists the starter list's stations

### Requirement: When a downloaded catalog takes effect
A catalog downloaded while the app lists its starter list SHALL take effect at once: Browse SHALL list its stations without a restart. A catalog downloaded while the app lists an earlier catalog SHALL take effect at the next start. The station playing SHALL keep playing either way.

#### Scenario: First catalog
- **WHEN** the app lists its starter list and downloads the catalog
- **THEN** Browse lists the catalog's stations, and a station that was playing still plays

#### Scenario: Later catalog
- **WHEN** the app lists a stored catalog and downloads a newer one
- **THEN** Browse keeps listing the stored one until the app restarts, and then lists the newer one

#### Scenario: User's data survives
- **WHEN** a station in Favorites, renamed by the user, is in the starter list and in the downloaded catalog
- **THEN** after the catalog takes effect, Favorites still holds the station, under the user's name

#### Scenario: Favorite leaves the catalog
- **WHEN** a station in Favorites and in the group `Night drive` isn't in a newer catalog, nor in another list, and the app restarts
- **THEN** Favorites and `Night drive` still hold it, it plays from the stream URL in the app's copy (user-library), and Browse lists it after the catalog's stations
