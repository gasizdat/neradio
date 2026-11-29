# Spec Delta

## MODIFIED Requirements

### Requirement: Selected station's details
Now playing SHALL be the selected station's page (station-page), with the station's name as its heading: its logo, large; its notes; its status, and the track title while it plays and reports one; the star (group-screens), the play button, the sleep timer button and "Name and logo"; the groups that contain the station, with "Add to group"; and what the station list says about it. Before any station is selected, it SHALL say that nothing is playing yet.

#### Scenario: Station with every detail
- **WHEN** the selected station has genres, a country, a language and a bitrate in its list
- **THEN** Now playing shows each of them

#### Scenario: Station with only a name
- **WHEN** the selected station has no genres, country, language or bitrate
- **THEN** Now playing shows its logo, name and state, and no empty details

#### Scenario: Nothing selected
- **WHEN** Now playing opens before any station has been played
- **THEN** it says that nothing is playing yet

#### Scenario: Groups of the playing station
- **WHEN** the selected station is in Favorites and in `Night drive`
- **THEN** Now playing lists Favorites, then `Night drive`, each with a remove button, and offers "Add to group"

#### Scenario: Star on Now playing
- **WHEN** the selected station isn't in Favorites, and the user presses the star on Now playing
- **THEN** Favorites holds the station, and Now playing lists Favorites among its groups

#### Scenario: Name and logo on Now playing
- **WHEN** a station is selected, and the user presses "Name and logo" on Now playing
- **THEN** the station's "Name and logo" sheet opens

#### Scenario: Station's name as the heading
- **WHEN** the app uses the desktop layout and shows Now playing for `Jazz Lounge`
- **THEN** its heading is `Jazz Lounge`, and the side bar marks Now playing
