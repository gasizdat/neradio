# Spec Delta

## MODIFIED Requirements

### Requirement: One station at a time
One station SHALL be selected at a time, and apart from a crossfade only the selected station SHALL be heard. Playing a station SHALL make it the selected station at once, and stop the one that was selected: at once when nothing of it is audible, or with the crossfade in "Crossfade between stations" when it is.

#### Scenario: Playing another station
- **WHEN** a station is playing and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one stops once the crossfade ends, and the second one plays

## ADDED Requirements

### Requirement: Crossfade between stations
When the user plays a station while another one is audible, the old one SHALL play on from what it has buffered, without downloading more, until the new one has buffered enough to start. Then, over 2 seconds, the old one SHALL fade out and the new one fade in. If the old one's buffer runs out first, it SHALL fall silent, and the new one SHALL start without a fade once it's ready.

#### Scenario: Switch with no pause
- **WHEN** a station plays and the user plays another one, which connects and buffers in 3 seconds
- **THEN** the first one plays on for those 3 seconds, then the two overlap for 2 seconds, the first fading out and the second fading in, and there's no silence

#### Scenario: Old station's buffer runs out first
- **WHEN** a station with 15 seconds of audio buffered plays, and the user plays another one, which takes 40 seconds to connect
- **THEN** the first one plays out its 15 seconds and falls silent, and the second one starts without a fade when it's ready

#### Scenario: New station never connects
- **WHEN** a station plays and the user plays another one, whose streams all fail to connect
- **THEN** the first one plays out its buffer and falls silent, and the app keeps reconnecting to the second one, which stays the selected station

#### Scenario: Network change while the old station plays out
- **WHEN** the user plays another station while one plays, and the network changes before the new one is ready
- **THEN** the new station's rounds start over, and the old one plays on from its buffer

#### Scenario: One download at a time
- **WHEN** the user plays another station while one plays
- **THEN** the first one's connection is closed at once, and only the second one downloads

#### Scenario: Plain Play doesn't fade
- **WHEN** nothing is audible and the user plays a station
- **THEN** the station starts at full volume as soon as it's ready, with no fade

#### Scenario: Stop doesn't fade
- **WHEN** a station plays and the user stops it
- **THEN** it falls silent at once

### Requirement: Selected station during a crossfade
From the moment the user plays a station, the app SHALL show it as the selected station, with its own state and titles, in the app and in the system media controls. A title that the old station's remaining audio carries SHALL NOT be shown, and SHALL NOT count as a title change.

#### Scenario: Selected station while the old one plays out
- **WHEN** the user plays another station while one plays, and the new one is still connecting
- **THEN** the app and the system media controls show the new station, connecting, while the old one is still heard

#### Scenario: Old station's title arrives during the overlap
- **WHEN** the old station's buffered audio reaches a new title while it plays out
- **THEN** the app shows no title from it, and that title doesn't count as a title change

### Requirement: What ends a crossfade
Anything that stops playback during a crossfade, or while the old station plays out, SHALL silence both stations at once: the user's stop, a phone call or another interruption, another app taking over, unplugged headphones, and the sleep timer running out. Playing a third station SHALL silence the old one at once. When no stream of the new station can be played, the old one SHALL fall silent at once.

#### Scenario: Stop while the old station plays out
- **WHEN** the user plays another station while one plays, and stops playback before the new one is ready
- **THEN** nothing plays, at once

#### Scenario: Call during the crossfade
- **WHEN** a phone call starts on Android while two stations fade into each other
- **THEN** both fall silent at once, and when the call ends the new station plays again without a fade

#### Scenario: Third station
- **WHEN** the user plays a second station while one plays, and a third before the second is ready
- **THEN** the first falls silent at once, and the third starts without a fade when it's ready

#### Scenario: New station in an unsupported format
- **WHEN** the user plays another station while one plays, and no stream of the new one is in a format the app can play
- **THEN** the old one falls silent at once, playback stops, and the app says that the format isn't supported

### Requirement: Reconnects don't crossfade
The crossfade SHALL apply only between two different stations. When a station's connection is lost, or the network changes, the station's new connection SHALL take over as it does without a crossfade: once the old connection's buffered audio runs out, with no fade.

#### Scenario: Lost connection
- **WHEN** a station's connection is lost while it plays, and the app reconnects before its buffered audio runs out
- **THEN** the new connection's audio follows the old one's with no fade and no overlap

#### Scenario: Network change
- **WHEN** the network changes while a station plays
- **THEN** the station's new connection takes over with no fade
