## MODIFIED Requirements

### Requirement: Player bar
The player bar, and the mini-player in the phone layout, SHALL show the selected station's logo and name, and one line of status, and a button that plays the station when it's stopped, also when it stopped because its format isn't supported, and stops it otherwise. While the station plays, that button SHALL show the waves that the requirement "Waves around the play button while the station plays" (station-page) describes, as the large one does. Before any station is selected, it SHALL say that nothing is playing and that a station can be picked in Browse.

#### Scenario: Nothing selected
- **WHEN** the app starts and no station has been played
- **THEN** the player bar says that nothing is playing and that a station can be picked in Browse, and has no play button

#### Scenario: Stop from the player bar
- **WHEN** a station plays and the user presses the player bar's button
- **THEN** playback stops, the station stays in the player bar, and the button now plays it

#### Scenario: Play from the player bar
- **WHEN** a station is stopped and the user presses the player bar's button
- **THEN** the station plays

#### Scenario: Waves on the player bar
- **WHEN** a station plays, the app's window is 1000 px wide, and Browse is shown
- **THEN** the rings spread out from the player bar's play button

#### Scenario: Waves on the mini-player
- **WHEN** a station plays, the app uses the phone layout, and Browse is shown
- **THEN** the rings spread out from the mini-player's play button

