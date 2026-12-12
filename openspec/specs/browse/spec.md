# browse Specification

## Purpose
Lets the user find a station among those the app knows and play it: the Browse screen's list, its search and its genre filter.

## Requirements

### Requirement: Station list
Browse SHALL list every station in the app's lists, once each: the catalog's, or the starter list's, then those of the lists the user added, in the order list-sources gives. Stations that are in no list any more, and are known only from the user's data, SHALL come after the lists' stations. Each row SHALL show the station's logo, its name, and its genres and country where the station has them, the star (group-screens), and a button that plays the station, or stops it while it's the one playing, connecting, reconnecting or interrupted. Tapping the row outside its buttons SHALL open the station's page. Browse SHALL draw only the rows on screen and a few around them, so that a list of tens of thousands of stations opens and scrolls as a short one does.

#### Scenario: Rows show what the list says
- **WHEN** the app knows a station named `Jazz Lounge` with the genre `jazz` and the country `US`
- **THEN** its row shows its logo, `Jazz Lounge`, `jazz` and `US`

#### Scenario: Station without genres or country
- **WHEN** a station has neither genres nor a country
- **THEN** its row shows its logo and name only

#### Scenario: Same order as the list
- **WHEN** the station list holds three stations
- **THEN** Browse shows them in the list's order

#### Scenario: Station that left its list
- **WHEN** a station in Favorites is no longer in its list
- **THEN** Browse shows it after the lists' stations

#### Scenario: Stations of a list the user added
- **WHEN** the user added a list with a station the catalog doesn't have
- **THEN** Browse shows it after the catalog's stations

#### Scenario: Station of a removed list
- **WHEN** the user removed a list, and one of its stations is in no group and has none of the user's changes
- **THEN** Browse doesn't show it

#### Scenario: Star and play on each row
- **WHEN** Browse lists a station
- **THEN** its row has the star and a play button

#### Scenario: Row opens the station page
- **WHEN** the user taps the row of `Jazz Lounge`, away from its buttons
- **THEN** the page of `Jazz Lounge` opens

#### Scenario: Long list
- **WHEN** the app knows 20,000 stations and the user opens Browse
- **THEN** the page holds rows only for the stations on screen and a few around them
- **AND** scrolling to the end shows the last station's row

### Requirement: Playing from Browse
Pressing a row's play button SHALL play that station, and stop the one that was playing. The row of the selected station SHALL be marked while it plays, connects, reconnects or is interrupted.

#### Scenario: Play a station
- **WHEN** nothing plays and the user presses the play button of a station's row
- **THEN** the station plays, its row is marked, and its button now stops it

#### Scenario: Play another station
- **WHEN** a station plays and the user presses another row's play button
- **THEN** the first station stops, the second plays, and only the second row is marked

#### Scenario: Stop from the row
- **WHEN** a station plays and the user presses its row's button
- **THEN** playback stops, and the row is no longer marked

### Requirement: Search
Browse SHALL have a search field, and a choice of what it searches: All, Name, Genre or Country. While the field holds text, Browse SHALL list only the stations that contain that text, ignoring letter case and the spaces around it:
- for Name, in their name, starting at the start of one of its words;
- for Genre, in one of their genres;
- for Country, in their country's code or its English name;
- for All, in any of these.

For a station the user renamed, both the user's name and its list's name count as its name. All SHALL be chosen when Browse first opens. When no station matches, Browse SHALL say that no station matches the text.

#### Scenario: Search by name
- **WHEN** the user types `lounge` and a station is named `Jazz Lounge`
- **THEN** `Jazz Lounge` is listed

#### Scenario: Search by country
- **WHEN** the user types `de`
- **THEN** every station whose country is `DE` is listed, along with any whose name or genre contains `de`

#### Scenario: Search by country name
- **WHEN** the user types `germ`
- **THEN** every station whose country is `DE` is listed, along with any whose name or genre contains `germ`

#### Scenario: Search in names only
- **WHEN** the user chooses Name and types `rock`
- **THEN** a station named `Rock Antenne` is listed, and a station with the genre `rock` whose name doesn't contain `rock` isn't

#### Scenario: Name search from a word's start
- **WHEN** the user chooses Name and types `z`
- **THEN** `Zen FM` and `Radio Zeta` are listed, and `Jazz FM` isn't
- **AND** with All chosen, `Jazz FM` is listed too

#### Scenario: Search in genres only
- **WHEN** the user chooses Genre and types `rock`
- **THEN** a station with the genre `rock` is listed, and a station named `Rock Antenne` without that genre isn't

#### Scenario: Search in countries only
- **WHEN** the user chooses Country and types `germany`
- **THEN** Browse lists only the stations whose country is `DE`

#### Scenario: Back to All
- **WHEN** Name is chosen with `rock` typed, and the user chooses All
- **THEN** Browse lists the stations whose name, genres or country contain `rock`

#### Scenario: Nothing matches
- **WHEN** the user types text that no station's name, genres or country contains
- **THEN** Browse lists no station and says that no station matches the text

#### Scenario: Search cleared
- **WHEN** the user clears the search field
- **THEN** Browse lists every station again, or every one of the chosen genre

#### Scenario: Search by the user's name
- **WHEN** a station is renamed `Glitch` and the user types `glitch`
- **THEN** Browse lists the station

#### Scenario: Renamed station's list name
- **WHEN** a station named `SomaFM n5MD` in its list is renamed `Glitch`, and the user types `n5md`
- **THEN** Browse lists the station, under the name `Glitch`

### Requirement: Genre filter
Browse SHALL show a chip for each of the 30 genres that the most stations have, in alphabetical order, after a chip for all genres. Genres that differ only in letter case SHALL count as one. Choosing a genre's chip SHALL list only the stations with that genre, together with the search. All SHALL be chosen when Browse first opens.

#### Scenario: Filter by genre
- **WHEN** the user chooses the `jazz` chip
- **THEN** Browse lists only the stations that have the genre `jazz`

#### Scenario: Genre and search together
- **WHEN** the user chooses the `jazz` chip and types `lounge`
- **THEN** Browse lists only the stations that have the genre `jazz` and match `lounge`

#### Scenario: Back to all genres
- **WHEN** a genre is chosen and the user chooses All
- **THEN** Browse lists the stations of every genre that match the search

#### Scenario: Only the most common genres
- **WHEN** the stations have 40 different genres
- **THEN** Browse shows chips for the 30 genres that the most stations have, and a station with one of the other 10 is still found by searching for that genre

#### Scenario: Genres in different case
- **WHEN** one station has the genre `Pop` and another has `pop`
- **THEN** Browse shows one chip for the genre, and choosing it lists both stations

### Requirement: Catalog notice
While Browse lists the starter list (station-catalog), it SHALL say so under the search field: while the app checks for the catalog, that it's getting the full catalog; otherwise, that it shows a few starter stations and gets the full catalog at a later start. Once the app lists a catalog, Browse SHALL NOT show the notice.

#### Scenario: Getting the catalog
- **WHEN** the app lists its starter list and checks for the catalog
- **THEN** Browse says that it's getting the full catalog

#### Scenario: Catalog not yet downloaded
- **WHEN** the app lists its starter list and its check has failed
- **THEN** Browse says that it shows a few starter stations and gets the full catalog at a later start

#### Scenario: Catalog listed
- **WHEN** the app lists a catalog
- **THEN** Browse shows no notice
