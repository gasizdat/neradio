# Spec Delta

## MODIFIED Requirements

### Requirement: Crossfade between stations
When the user plays a station while another one is audible, the old one SHALL play on, and keep downloading, until the new one has buffered enough to start. Then, with the crossfade setting (settings) on, the old one's connection SHALL close, and over 2 seconds the old one SHALL fade out and the new one fade in. With the crossfade setting off, the old one SHALL fall silent at once as the new one starts, with no fade. A change of the setting SHALL apply from the next switch between stations; a crossfade under way SHALL finish as it started.

#### Scenario: Switch with no pause
- **WHEN** a station plays and the user plays another one, which connects and buffers in 3 seconds
- **THEN** the first one plays on for those 3 seconds, then the two overlap for 2 seconds, the first fading out and the second fading in, and there's no silence

#### Scenario: New station slow to connect
- **WHEN** a station with 15 seconds of audio buffered plays, and the user plays another one, whose first stream connects and buffers in 40 seconds
- **THEN** the first one plays on for those 40 seconds, downloading as it plays, and then fades into the second one

#### Scenario: Old station's buffer runs out first
- **WHEN** the user plays another station, and the old one's buffer runs out while its connection is still open
- **THEN** the old one rebuffers as the selected station would, its level doubling at each stall, and when the new one is ready, it starts with a fade if the old one is heard, and at once at full volume otherwise

#### Scenario: Old station's connection lost during a switch
- **WHEN** the user plays another station, and the old one's connection is lost before the new one is ready
- **THEN** the old one plays out its buffer without reconnecting, and falls silent when it runs out

#### Scenario: New station never connects
- **WHEN** a station plays and the user plays another one, whose streams all fail to connect
- **THEN** after the new station's first round, the first one is the selected station again and plays on, the app says that the new station couldn't be reached, and it makes no more connections to the new one

#### Scenario: Network change while the old station plays out
- **WHEN** the user plays another station while one plays, and the network changes before the new one is ready
- **THEN** the old one's connection is dropped and it plays on from its buffer, and the new station's first round starts over and decides the switch

#### Scenario: One download at a time
- **WHEN** the user plays another station while one plays, and the new one is ready
- **THEN** the old one's connection is closed, and only the new one downloads

#### Scenario: Plain Play doesn't fade
- **WHEN** nothing is audible and the user plays a station
- **THEN** the station starts at full volume as soon as it's ready, with no fade

#### Scenario: Stop doesn't fade
- **WHEN** a station plays and the user stops it
- **THEN** it falls silent at once

#### Scenario: Crossfade off
- **WHEN** the crossfade setting is off, a station plays, and the user plays another one
- **THEN** the first one plays on until the second one is ready, then falls silent at once as the second one starts, with no fade

#### Scenario: Setting turned off during a crossfade
- **WHEN** two stations fade into each other, and the user turns the crossfade setting off
- **THEN** the fade finishes as it started
