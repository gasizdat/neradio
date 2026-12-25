## MODIFIED Requirements

### Requirement: Status line
The player bar's status line SHALL show the track title while the station plays and reports one. Otherwise it SHALL say which of these applies:
- the station is connecting;
- it's reconnecting;
- it's buffering after its audio ran out, with the whole seconds buffered and needed, such as `Buffering… 5 / 8 s`;
- it's stopped;
- it plays but sends no track titles;
- it waits for a call or another interruption to end;
- the station's format isn't supported;
- the station isn't available.

#### Scenario: Title while playing
- **WHEN** a station plays and its stream reports the title `Artist A - Song 1`
- **THEN** the status line shows `Artist A - Song 1`

#### Scenario: Empty title
- **WHEN** a station plays, its stream reported `Artist A - Song 1`, and then reports an empty title
- **THEN** the status line says that the station sends no track titles, not `Artist A - Song 1`

#### Scenario: Reconnecting
- **WHEN** the connection is lost and the app reconnects
- **THEN** the status line says it's reconnecting, and the player bar still shows the same station

#### Scenario: Buffering
- **WHEN** a station that shows the title `Artist A - Song 1` runs out of audio, waits for 8 seconds of it, and has 5 seconds buffered
- **THEN** the status line shows `Buffering… 5 / 8 s`, not the title

#### Scenario: Buffering counts up
- **WHEN** the status line shows `Buffering… 5 / 8 s` and another 2 seconds of audio arrive
- **THEN** within a second it shows `Buffering… 7 / 8 s`, without any other change to the player

#### Scenario: Title after buffering
- **WHEN** a station that showed `Artist A - Song 1` plays on after buffering
- **THEN** the status line shows `Artist A - Song 1` again

#### Scenario: Connection lost while buffering
- **WHEN** a station is buffering and its connection is lost
- **THEN** the status line says it's reconnecting, not buffering

#### Scenario: Network change while buffering
- **WHEN** a station is buffering and the network changes
- **THEN** the status line says it's reconnecting, not buffering

#### Scenario: Unsupported format
- **WHEN** playback stops because no stream of the station is in a format the app can play
- **THEN** the status line says that the station's format isn't supported

#### Scenario: Interrupted by a call
- **WHEN** a phone call stops playback on Android
- **THEN** the status line says playback waits for the call to end, and the button stops the station, so it doesn't play when the call ends

#### Scenario: Station that refuses
- **WHEN** playback stops because the station's streams refused every connection
- **THEN** the status line says that the station isn't available, and the button plays it

### Requirement: Player bar
The player bar, and the mini-player in the phone layout, SHALL show the selected station's logo and name, a line of status, and a button that plays it when it's stopped, also when its format isn't supported or it isn't available, and stops it otherwise. While the station plays, the button SHALL show the waves of "Waves around the play button while the station plays" (station-page). Before any station is selected, it SHALL say that nothing is playing and that a station can be picked in Browse.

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
