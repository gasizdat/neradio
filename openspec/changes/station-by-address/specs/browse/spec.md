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
