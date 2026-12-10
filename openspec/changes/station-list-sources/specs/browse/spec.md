# Spec Delta

## MODIFIED Requirements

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
