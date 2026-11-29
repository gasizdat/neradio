# Spec Delta

## MODIFIED Requirements

### Requirement: Selected station's details
Now playing SHALL show the selected station's logo, large; its name; its state; and the track title while it plays and reports one. It SHALL also show what the station list says about the station: its genres, country, language and bitrate, each only where the station has it. It SHALL have the star (group-screens), list the groups that contain the station, as the station page does, with "Add to group", and link to the station's page. Before any station is selected, it SHALL say that nothing is playing yet.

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
