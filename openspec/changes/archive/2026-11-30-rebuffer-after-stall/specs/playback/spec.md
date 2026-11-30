## ADDED Requirements

### Requirement: Rebuffering after a stall
When the selected station's buffered audio runs out while its connection is still open, the station SHALL fall silent, and SHALL play on only once the level in "Rebuffering level" is buffered again, not as each piece of audio arrives. It SHALL then fade in over a fraction of a second instead of starting at full volume.

#### Scenario: Link slower than the stream
- **WHEN** a station plays, its buffer runs out, and audio keeps arriving at 70% of the rate the stream plays it
- **THEN** the station stays silent until 4 seconds of audio are buffered, then plays on, and it doesn't play the audio that arrives before that

#### Scenario: Fade-in after rebuffering
- **WHEN** a station plays on after rebuffering
- **THEN** its volume rises from silence to full over a fraction of a second

### Requirement: Connection ends while rebuffering
When the station's connection ends while it rebuffers, because the connection is lost, the network changes or the user plays another station with the crossfade on, it SHALL play what it has buffered at once, fading in as after a rebuffer, without waiting for the level. A station whose connection has ended SHALL NOT rebuffer: when its buffer runs out, it falls silent.

#### Scenario: Connection lost while rebuffering
- **WHEN** a station rebuffers with 3 seconds of audio buffered, and no data arrives for 10 seconds
- **THEN** the app counts the connection as lost and reconnects, the station plays its 3 seconds at once, and the new connection's audio plays once 4 seconds of it are buffered

#### Scenario: Switch while rebuffering
- **WHEN** a station rebuffers with 3 seconds of audio buffered, and the user plays another station with the crossfade on
- **THEN** the old station plays its 3 seconds as the crossfade's old station does, and falls silent when they run out

#### Scenario: Old station runs out during a crossfade
- **WHEN** the user plays another station, and the old one's buffer runs out before the new one is ready
- **THEN** the old one falls silent and doesn't play again, and the new one starts without a fade once it's ready

### Requirement: Rebuffering counts as playing
While the selected station rebuffers, it SHALL count as playing for every other requirement: stopping it, the sleep timer, an interruption, a network change, a switch to another station, background playback, and the screens' play and stop buttons.

#### Scenario: Stop while rebuffering
- **WHEN** a station rebuffers and the user presses its stop button in Browse
- **THEN** playback stops, as it does while the station plays

#### Scenario: Network change while rebuffering
- **WHEN** a station rebuffers and the network changes
- **THEN** the app shows that it's reconnecting, and the station plays what it has buffered

#### Scenario: Screen off while rebuffering
- **WHEN** a station rebuffers on Android with the screen off
- **THEN** the app keeps the audio focus and its background playback, and the station plays on once it has rebuffered

### Requirement: Rebuffering level
The first stall SHALL wait for 4 seconds of audio, and each further one for twice the level of the one before, up to 16 seconds, however many times the station stalls. The level SHALL start over at 4 seconds when the user plays a station, when a station plays again after an interruption, and when the network changes, and at nothing else, a reconnect included. A new connection SHALL still start to play once 4 seconds of its audio are buffered.

#### Scenario: Repeated stalls
- **WHEN** a station's buffer runs out four times while it plays
- **THEN** the station waits for 4, 8, 16 and 16 seconds of audio, in that order

#### Scenario: Many stalls
- **WHEN** a station's buffer runs out 50 times while it plays
- **THEN** every stall after the second waits for 16 seconds of audio

#### Scenario: Level kept across a reconnect
- **WHEN** a station has stalled twice, its connection is lost, and the app reconnects
- **THEN** the new connection starts to play once 4 seconds are buffered, and its first stall waits for 16 seconds of audio

#### Scenario: Level kept after a long stretch without stalls
- **WHEN** a station has stalled twice, then plays for an hour without stalling, and stalls again
- **THEN** it waits for 16 seconds of audio

#### Scenario: Network change
- **WHEN** a station has stalled three times, the network changes, and the station stalls again
- **THEN** it waits for 4 seconds of audio

#### Scenario: Stall as the network changes
- **WHEN** a station has stalled three times, its buffer runs out again just as the network changes, and the new connection stalls
- **THEN** the new connection waits for 4 seconds of audio

#### Scenario: Playing the station again
- **WHEN** a station has stalled three times, the user stops it and plays it again, and it stalls
- **THEN** it waits for 4 seconds of audio

### Requirement: Rebuffering in the system media controls
While the selected station rebuffers, the system media controls on Android and on Windows SHALL show it as playing, with the control that stops it, and a headset's or keyboard's play/pause button SHALL stop it.

#### Scenario: Rebuffering on Android
- **WHEN** a station rebuffers on Android
- **THEN** the notification and the lock screen show it as playing, and their stop button stops the station

#### Scenario: Headset button while rebuffering
- **WHEN** a station rebuffers on Android and the user presses the play/pause button of a Bluetooth or wired headset
- **THEN** playback stops, and pressing it again plays the station

#### Scenario: Rebuffering on Windows
- **WHEN** a station rebuffers on Windows
- **THEN** Windows' media controls still show the station as playing

## MODIFIED Requirements

### Requirement: Waits between rounds
The first round SHALL start at once. Each later round SHALL start after a wait of 1, 2, 4, 8 and 16 seconds, in that order, then 30 seconds for every round after that. A lost connection SHALL NOT restart this sequence. It starts over only when the user plays a station, when a station plays again after an interruption, when the network changes, or once a connection has held for 60 seconds since its audio started to play, time spent rebuffering included. The app SHALL keep reconnecting until playback stops.

#### Scenario: Every stream keeps failing
- **WHEN** a connection is lost and every round fails
- **THEN** the rounds start at once, then after waits of 1, 2, 4, 8, 16, 30, 30 seconds, and so on

#### Scenario: Long outage
- **WHEN** every round has failed for an hour
- **THEN** the app is still starting a round every 30 seconds

#### Scenario: Stream drops soon after reconnecting
- **WHEN** the second round reconnects, and the connection is lost again after 20 seconds of audio
- **THEN** the next round starts after a wait of 2 seconds

#### Scenario: Stream drops after playing a while
- **WHEN** a station has played for 60 seconds since its last reconnect, and the connection is lost
- **THEN** the first round starts at once

#### Scenario: Rebuffering counts toward the 60 seconds
- **WHEN** a connection's audio plays for 10 seconds, the station rebuffers for 50 seconds, and the connection is then lost
- **THEN** the first round starts at once
