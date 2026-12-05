# Spec Delta

## MODIFIED Requirements

### Requirement: Station list
Browse SHALL list every station the app knows, once each, in the order of the list they came from. Stations that are in no list any more, and are known only from the user's data, SHALL come after the list's stations. Each row SHALL show the station's logo, its name, and its genres and country where the station has them, the star (group-screens), and a button that plays the station, or stops it while it's the one playing, connecting, reconnecting or interrupted. Tapping the row outside its buttons SHALL open the station's page. Browse SHALL draw only the rows on screen and a few around them, so that a list of tens of thousands of stations opens and scrolls as a short one does.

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

#### Scenario: Long list
- **WHEN** the app knows 20,000 stations and the user opens Browse
- **THEN** the page holds rows only for the stations on screen and a few around them
- **AND** scrolling to the end shows the last station's row

### Requirement: Genre filter
Browse SHALL show a chip for each of the 30 genres that the most stations have, in alphabetical order, after a chip for all genres. Genres that differ only in letter case SHALL count as one. Choosing a genre's chip SHALL list only the stations with that genre, together with the search and the country filter. All SHALL be chosen when Browse first opens.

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

## ADDED Requirements

### Requirement: Country filter
Browse SHALL have a country filter, offering All countries and then each country that one of the stations has, by its English name, in alphabetical order. Choosing a country SHALL list only the stations of that country, together with the search and the genre filter. All countries SHALL be chosen when Browse first opens.

#### Scenario: Filter by country
- **WHEN** the user chooses Germany in the country filter
- **THEN** Browse lists only the stations whose country is `DE`

#### Scenario: Country, genre and search together
- **WHEN** the user chooses Germany, the `jazz` chip, and types `lounge`
- **THEN** Browse lists only the stations of `DE` that have the genre `jazz` and match `lounge`

#### Scenario: Countries the stations have
- **WHEN** the stations' countries are `DE` and `US` only
- **THEN** the country filter offers All countries, Germany and United States, in that order

#### Scenario: Back to all countries
- **WHEN** a country is chosen and the user chooses All countries
- **THEN** Browse lists the stations of every country that match the search and the genre
