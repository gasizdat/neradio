## ADDED Requirements

### Requirement: Rebuffering after a stall
When the selected station's buffered audio runs out while its connection is still open, the station SHALL fall silent, and SHALL play on only once the level in "Rebuffering level" is buffered again, not as each piece of audio arrives. It SHALL then fade in over a fraction of a second instead of starting at full volume. A station that plays out from its buffer while another one takes over SHALL NOT rebuffer.

#### Scenario: Link slower than the stream
- **WHEN** a station plays, its buffer runs out, and audio keeps arriving at 70% of the rate the stream plays it
- **THEN** the station stays silent until 4 seconds of audio are buffered, then plays on, and it doesn't play the audio that arrives before that

#### Scenario: Fade-in after rebuffering
- **WHEN** a station plays on after rebuffering
- **THEN** its volume rises from silence to full over a fraction of a second

#### Scenario: Connection lost while rebuffering
- **WHEN** a station rebuffers and no data arrives for 10 seconds
- **THEN** the app counts the connection as lost and reconnects, and the new connection's audio plays once 4 seconds of it are buffered

#### Scenario: Old station runs out during a crossfade
- **WHEN** the user plays another station, and the old one's buffer runs out before the new one is ready
- **THEN** the old one falls silent and doesn't play again, and the new one starts without a fade once it's ready

### Requirement: Rebuffering counts as playing
While the selected station rebuffers, it SHALL count as playing for every other requirement: stopping it, the sleep timer, an interruption, a switch to another station, background playback, and the screens' play and stop buttons.

#### Scenario: Stop while rebuffering
- **WHEN** a station rebuffers and the user presses its stop button in Browse
- **THEN** playback stops, as it does while the station plays

#### Scenario: Screen off while rebuffering
- **WHEN** a station rebuffers on Android with the screen off
- **THEN** the app keeps the audio focus and its background playback, and the station plays on once it has rebuffered

### Requirement: Rebuffering level
The first stall SHALL wait for 4 seconds of audio. Each further stall SHALL wait for twice the level of the one before, up to 16 seconds. The level SHALL start over at 4 seconds when the user plays a station, when a station plays again after an interruption, and when the network changes. Nothing else SHALL lower it, a reconnect included. A new connection SHALL still start to play once 4 seconds of its audio are buffered, whatever the level.

#### Scenario: Repeated stalls
- **WHEN** a station's buffer runs out four times while it plays
- **THEN** the station waits for 4, 8, 16 and 16 seconds of audio, in that order

#### Scenario: Level kept across a reconnect
- **WHEN** a station has stalled twice, its connection is lost, and the app reconnects
- **THEN** the new connection starts to play once 4 seconds are buffered, and its first stall waits for 16 seconds of audio

#### Scenario: Level kept after a long stretch without stalls
- **WHEN** a station has stalled twice, then plays for an hour without stalling, and stalls again
- **THEN** it waits for 16 seconds of audio

#### Scenario: Network change
- **WHEN** a station has stalled three times, the network changes, and the station stalls again
- **THEN** it waits for 4 seconds of audio

#### Scenario: Playing the station again
- **WHEN** a station has stalled three times, the user stops it and plays it again, and it stalls
- **THEN** it waits for 4 seconds of audio

### Requirement: Buffering in the system media controls
While the selected station rebuffers, Android's media session SHALL report that it's buffering, as it does while the app connects, and SHALL keep offering to stop it. On Windows, the system media controls SHALL keep showing the station as playing.

#### Scenario: Rebuffering on Android
- **WHEN** a station rebuffers on Android
- **THEN** the media session reports that it's buffering, and its stop button stops the station

#### Scenario: Rebuffering on Windows
- **WHEN** a station rebuffers on Windows
- **THEN** Windows' media controls still show the station as playing
