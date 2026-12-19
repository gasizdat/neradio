## MODIFIED Requirements

### Requirement: Rebuffering counts as playing
While the selected station rebuffers, it SHALL count as playing for every other requirement: stopping it, the sleep timer, an interruption, a network change, a switch to another station, background playback, and the screens' play and stop buttons. The one exception is the waves around the play button (station-page), which show only while the station's state is Playing.

#### Scenario: Stop while rebuffering
- **WHEN** a station rebuffers and the user presses its stop button in Browse
- **THEN** playback stops, as it does while the station plays

#### Scenario: Network change while rebuffering
- **WHEN** a station rebuffers and the network changes
- **THEN** the app shows that it's reconnecting, and the station plays what it has buffered

#### Scenario: Screen off while rebuffering
- **WHEN** a station rebuffers on Android with the screen off
- **THEN** the app keeps the audio focus and its background playback, and the station plays on once it has rebuffered

#### Scenario: Waves while rebuffering
- **WHEN** a station rebuffers and the user opens its page, and then Browse
- **THEN** its large play button, and then the player bar's, show no waves, and still stop the station

