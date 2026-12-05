# browse Specification

## Purpose
Lets the user find a station among those the app knows and play it: the Browse screen's list, its search and its genre filter.

## Requirements

### Requirement: Station list
Browse SHALL list every station the app knows, once each, in the order of the list they came from. Stations that are in no list any more, and are known only from the user's data, SHALL come after the list's stations. Each row SHALL show the station's logo, its name, and its genres and country where the station has them, the star (group-screens), and a button that plays the station, or stops it while it's the one playing, connecting, reconnecting or interrupted. Tapping the row outside its buttons SHALL open the station's page.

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
- **THEN** Browse shows it after the list's stations

#### Scenario: Star and play on each row
- **WHEN** Browse lists a station
- **THEN** its row has the star and a play button

#### Scenario: Row opens the station page
- **WHEN** the user taps the row of `Jazz Lounge`, away from its buttons
- **THEN** the page of `Jazz Lounge` opens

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
Browse SHALL have a search field. While it holds text, Browse SHALL list only the stations whose name, one of whose genres, or whose country contains that text, ignoring letter case and the spaces around it. For a station the user renamed, both the user's name and its list's name count as its name. When no station matches, Browse SHALL say that no station matches the text.

#### Scenario: Search by name
- **WHEN** the user types `lounge` and a station is named `Jazz Lounge`
- **THEN** `Jazz Lounge` is listed

#### Scenario: Search by country
- **WHEN** the user types `de`
- **THEN** every station whose country is `DE` is listed, along with any whose name or genre contains `de`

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
Browse SHALL show a chip for each genre that one of the stations has, in alphabetical order, after a chip for all genres. Choosing a genre's chip SHALL list only the stations with that genre, together with the search. All SHALL be chosen when Browse first opens.

#### Scenario: Filter by genre
- **WHEN** the user chooses the `jazz` chip
- **THEN** Browse lists only the stations that have the genre `jazz`

#### Scenario: Genre and search together
- **WHEN** the user chooses the `jazz` chip and types `lounge`
- **THEN** Browse lists only the stations that have the genre `jazz` and match `lounge`

#### Scenario: Back to all genres
- **WHEN** a genre is chosen and the user chooses All
- **THEN** Browse lists the stations of every genre that match the search
