## ADDED Requirements

### Requirement: Buffered audio
While the selected station plays, buffers or reconnects, Now playing SHALL show how many whole seconds of its audio are buffered ahead of what's heard, such as `Buffer: 23 s`, and SHALL update it at least once a second while it's on screen. It SHALL count the audio that's heard, which while reconnecting is the lost connection's. It SHALL NOT show it while the station connects, is stopped, is interrupted or isn't supported.

#### Scenario: Playing
- **WHEN** the selected station plays with 23 seconds of audio buffered
- **THEN** Now playing shows `Buffer: 23 s`

#### Scenario: Buffer drains
- **WHEN** Now playing shows `Buffer: 23 s`, and the station plays on for 3 seconds while no audio arrives
- **THEN** within a second Now playing shows `Buffer: 20 s`, without any other change to the player

#### Scenario: Reconnecting
- **WHEN** the selected station's connection is lost, and the app reconnects while 12 seconds of its audio are buffered
- **THEN** Now playing shows `Buffer: 12 s`, and the number falls as that audio plays

#### Scenario: Stopped
- **WHEN** the selected station is stopped
- **THEN** Now playing shows no buffer

#### Scenario: Connecting
- **WHEN** the user plays a station and it's still connecting
- **THEN** Now playing shows no buffer

#### Scenario: Another station's page
- **WHEN** a station plays and the user opens another station's page
- **THEN** that page shows no buffer
