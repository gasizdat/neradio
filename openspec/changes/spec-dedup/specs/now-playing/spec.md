# Spec Delta

## ADDED Requirements

### Requirement: Now playing is the selected station's page
Now playing SHALL be the selected station's page ("What the station page shows", station-page), with the station's name as its heading. Before any station is selected, it SHALL say that nothing is playing yet.

#### Scenario: Nothing selected
- **WHEN** Now playing opens before any station has been played
- **THEN** it says that nothing is playing yet

#### Scenario: Station's name as the heading
- **WHEN** the app uses the desktop layout and shows Now playing for `Jazz Lounge`
- **THEN** its heading is `Jazz Lounge`, and the side bar marks Now playing

## REMOVED Requirements

### Requirement: Selected station's details
**Reason**: It listed the station page's contents again, and five of its scenarios repeated station-page's, group-screens' star and "Name and logo sheet".
**Migration**: "Now playing is the selected station's page" replaces it, keeping the heading and "nothing playing yet". "What the station page shows", "Groups on the station page" and "Name and logo sheet" (station-page) and "The star" (group-screens) hold the rest.
