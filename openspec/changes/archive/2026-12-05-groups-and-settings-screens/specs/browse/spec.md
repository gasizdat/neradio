# Spec Delta

## MODIFIED Requirements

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
