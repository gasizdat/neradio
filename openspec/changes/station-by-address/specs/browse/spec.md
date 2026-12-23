## MODIFIED Requirements

### Requirement: Search results
In a search, for a station the user renamed, both the user's name and its list's name SHALL count as its name. When no station matches, Browse SHALL say that no station matches the text, and offer "Add a station" (own-stations).

#### Scenario: Nothing matches
- **WHEN** the user types text that no station's name, genres or country contains
- **THEN** Browse lists no station and says that no station matches the text

#### Scenario: Add a station from an empty search
- **WHEN** no station matches the text, and the user presses "Add a station"
- **THEN** the "Add a station" sheet opens

#### Scenario: Search by the user's name
- **WHEN** a station is renamed `Glitch` and the user types `glitch`
- **THEN** Browse lists the station

#### Scenario: Renamed station's list name
- **WHEN** a station named `SomaFM n5MD` in its list is renamed `Glitch`, and the user types `n5md`
- **THEN** Browse lists the station, under the name `Glitch`

### Requirement: Station list
Browse SHALL list every station in the app's lists, once each: the catalog's, or the starter list's, then those of the lists the user added, in list-sources' order. Stations in no list SHALL come last: those in the user's data and those added by address (own-stations). Each row SHALL show the station's logo and name, its genres and country where it has them, the star (group-screens), and a button that plays the station, or stops it while it's playing, connecting, reconnecting or interrupted.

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
