# Spec Delta

## MODIFIED Requirements

### Requirement: One station at a time
One station SHALL be selected at a time, and apart from a crossfade only the selected station SHALL be heard. Playing a station SHALL make it the selected station at once, and stop the one that was selected: at once when nothing of it is audible or the crossfade setting (settings) is off, and otherwise with the crossfade in "Crossfade between stations".

#### Scenario: Playing another station
- **WHEN** a station is playing and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one stops once the crossfade ends, and the second one plays

#### Scenario: Playing another station with the crossfade off
- **WHEN** the crossfade setting is off, a station is playing, and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one falls silent at once, and the second one plays

### Requirement: Crossfade between stations
While the crossfade setting (settings) is on, when the user plays a station while another one is audible, the old one SHALL play on from what it has buffered, without downloading more, until the new one has buffered enough to start. Then, over 2 seconds, the old one SHALL fade out and the new one fade in. If the old one's buffer runs out first, it SHALL fall silent, and the new one SHALL start without a fade once it's ready.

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

#### Scenario: Crossfade off
- **WHEN** the crossfade setting is off, a station plays, and the user plays another one
- **THEN** the first one falls silent at once, without playing out its buffer, and the second one starts with no fade when it's ready

#### Scenario: Setting turned off during a crossfade
- **WHEN** two stations fade into each other, and the user turns the crossfade setting off
- **THEN** the fade finishes as it started
