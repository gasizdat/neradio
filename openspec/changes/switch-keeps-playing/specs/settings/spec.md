## MODIFIED Requirements

### Requirement: Crossfade setting
The crossfade switch SHALL be on until the user turns it off. While it's off, playing a station while another is audible SHALL keep the old one playing until the new one is ready, and then stop it at once as the new one starts, with no crossfade (playback). A change SHALL apply from the next switch between stations; a crossfade under way SHALL finish as it started.

#### Scenario: On by default
- **WHEN** the app runs for the first time
- **THEN** the crossfade switch is on

#### Scenario: Turned off
- **WHEN** the user turns the crossfade switch off, and then plays another station while one plays
- **THEN** the first station plays until the second one is ready, then falls silent at once as the second one starts, with no fade

#### Scenario: Turned on again
- **WHEN** the user turns the crossfade switch off and on again, and then plays another station while one plays
- **THEN** the two crossfade
