# Spec Delta

## MODIFIED Requirements

### Requirement: Settings screen
The app SHALL have a Settings screen. It SHALL have a switch for the crossfade between stations, which says that the station playing fades into the next one over 2 seconds. It SHALL have a "Station lists" row that opens the Station lists screen (list-sources), and says how many lists the user has added.

#### Scenario: Open Settings
- **WHEN** the user opens Settings
- **THEN** it shows the crossfade switch and what it does

#### Scenario: Open Station lists
- **WHEN** the user has added 2 lists, and presses "Station lists" in Settings
- **THEN** the Station lists screen opens, and the row said that 2 lists are added
