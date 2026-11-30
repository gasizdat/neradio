## ADDED Requirements

### Requirement: Buffered audio
While the selected station plays, buffers or reconnects, once some of its audio has played, Now playing SHALL show how many whole seconds of the audio that's heard are buffered ahead, such as `Buffer: 23 s`, updated at least once a second while it's on screen. While reconnecting, that's the lost connection's audio. It SHALL NOT show it at any other time.

#### Scenario: Playing
- **WHEN** the selected station plays with 23 seconds of audio buffered
- **THEN** Now playing shows `Buffer: 23 s`

#### Scenario: Buffer drains
- **WHEN** Now playing shows `Buffer: 23 s`, and the station plays on for 3 seconds while no audio arrives
- **THEN** within a second Now playing shows `Buffer: 20 s`, without any other change to the player

#### Scenario: Reconnecting
- **WHEN** the selected station's connection is lost, and the app reconnects while 12 seconds of its audio are buffered
- **THEN** Now playing shows `Buffer: 12 s`, and the number falls as that audio plays

#### Scenario: Reconnecting before any audio played
- **WHEN** the user plays a station, and its first round fails before any of its audio plays
- **THEN** Now playing shows no buffer while the app reconnects

#### Scenario: Stopped
- **WHEN** the selected station is stopped
- **THEN** Now playing shows no buffer

#### Scenario: Connecting
- **WHEN** the user plays a station and it's still connecting
- **THEN** Now playing shows no buffer

#### Scenario: Another station's page
- **WHEN** a station plays and the user opens another station's page
- **THEN** that page shows no buffer
