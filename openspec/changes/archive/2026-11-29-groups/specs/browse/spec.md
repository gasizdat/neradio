# Spec Delta

## MODIFIED Requirements

### Requirement: Station list
Browse SHALL list every station the app knows, once each, in the order of the list they came from. Stations that are in no list any more, and are known only from the user's data, SHALL come after the list's stations. Each row SHALL show the station's logo, its name, and its genres and country where the station has them, and a button that plays the station, or stops it while it's the one playing, connecting, reconnecting or interrupted.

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
