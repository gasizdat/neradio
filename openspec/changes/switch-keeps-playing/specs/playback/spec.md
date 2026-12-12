## MODIFIED Requirements

### Requirement: Unsupported formats
A stream whose server sends audio in a format the app can't play SHALL be skipped until playback stops. An HTTP error status, or a response that isn't audio, such as a web page, SHALL count as a failed connection instead, and SHALL NOT make the stream skipped. When every stream of the station has been skipped, playback SHALL stop, and the app SHALL tell the user that the station's format isn't supported. In a switch between stations, until the new station is ready, "The new station's first round decides a switch" applies instead.

#### Scenario: Primary in an unsupported format
- **WHEN** a station's primary stream is in a format the app can't play, and its alternate is MP3
- **THEN** the alternate plays

#### Scenario: No playable stream
- **WHEN** every stream of a station is in a format the app can't play
- **THEN** playback stops, the app tells the user the format isn't supported, and it doesn't retry

#### Scenario: Server answers with an error
- **WHEN** a station's only stream answers with an HTTP error, such as 404 while the station's server restarts
- **THEN** the app counts it as a failed connection and keeps retrying, and the station plays once the server sends audio again

#### Scenario: Wi-Fi login page
- **WHEN** the phone is on a Wi-Fi network that answers every request with its login page
- **THEN** the app counts each attempt as a failed connection and keeps retrying, and the station plays after the user logs in
### Requirement: One station at a time
One station SHALL be selected at a time, and apart from a switch between stations only the selected station SHALL be heard. Playing a station SHALL make it the selected station at once. The station that was selected SHALL stop at once when its connection has ended and nothing of it is heard, and otherwise SHALL play on as in "Crossfade between stations": until the new one is ready, or until the switch is cancelled.

#### Scenario: Playing another station
- **WHEN** a station is playing and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one plays until the second is ready and stops once the crossfade ends, and the second one plays

#### Scenario: Playing another station with the crossfade off
- **WHEN** the crossfade setting is off, a station is playing, and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one plays until the second one is ready and then falls silent at once, and the second one plays

#### Scenario: Playing a station while nothing is heard
- **WHEN** a station's connection is lost and its buffer runs out, and while it reconnects the user plays another one
- **THEN** the first one stops at once, and the second one starts as a plain Play does: if it can't be reached, it keeps reconnecting, and the first one doesn't come back

### Requirement: Crossfade between stations
When the user plays a station while another one is audible, the old one SHALL play on, and keep downloading, until the new one has buffered enough to start. Then, with the crossfade setting (settings) on, the old one's connection SHALL close, and over 2 seconds the old one SHALL fade out and the new one fade in. With the crossfade setting off, the old one SHALL fall silent at once as the new one starts, with no fade.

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

### Requirement: Selected station during a crossfade
From the moment the user plays a station, the app SHALL show it as the selected station, with its own state and titles, in the app and in the system media controls. A title that the old station's audio carries SHALL NOT be shown, and SHALL NOT count as a title change. When the switch is cancelled, the old station SHALL be shown again as the selected station, in the state it's in (playing, buffering or reconnecting), with the title its audio has reached, which SHALL NOT count as a title change.

#### Scenario: Selected station while the old one plays out
- **WHEN** the user plays another station while one plays, and the new one is still connecting
- **THEN** the app shows the new station, connecting, and the system media controls show the new station as playing, while the old one is still heard

#### Scenario: Old station's title arrives during the overlap
- **WHEN** the old station's audio reaches a new title while it plays on
- **THEN** the app shows no title from it, and that title doesn't count as a title change

#### Scenario: Old station shown again
- **WHEN** a station plays a title, its audio reaches two more titles while the user switches to another station, and the switch is cancelled
- **THEN** the app and the system media controls show the old station, playing, with the last title its audio has reached, and none of those titles counts as a title change

### Requirement: What ends a crossfade
Anything that stops playback during a switch SHALL silence both stations at once: the user's stop, a phone call or another interruption, another app taking over, unplugged headphones, and the sleep timer running out. Playing a third station SHALL silence at once a station that fades out; the station that is heard SHALL be the old station of the new switch, and a station not yet heard SHALL stop at once.

#### Scenario: Stop while the old station plays out
- **WHEN** the user plays another station while one plays, and stops playback before the new one is ready
- **THEN** nothing plays, at once

#### Scenario: Call during the crossfade
- **WHEN** a phone call starts on Android while two stations fade into each other
- **THEN** both fall silent at once, and when the call ends the new station plays again without a fade

#### Scenario: Third station
- **WHEN** the user plays a second station while one plays, and a third before the second is ready
- **THEN** the second one stops at once, the first one plays on until the third one is ready, and the third one's first round decides the new switch

#### Scenario: Third station during the fade
- **WHEN** two stations fade into each other, and the user plays a third
- **THEN** the station that fades out falls silent at once, and the one that fades in plays on until the third one is ready

#### Scenario: New station in an unsupported format
- **WHEN** the user plays another station while one plays, and no stream of the new one is in a format the app can play
- **THEN** the switch is cancelled, the old one plays on, and the app says that the new station couldn't be reached

### Requirement: Connection ends while rebuffering
When the station's connection ends while it rebuffers, because the connection is lost or the network changes, it SHALL play what it has buffered at once, fading in as after a rebuffer, without waiting for the level. A station whose connection has ended SHALL NOT rebuffer: when its buffer runs out, it falls silent. In a switch, an old station that still rebuffers when the new one is ready SHALL stop at once, and the new one SHALL start without a fade.

#### Scenario: Connection lost while rebuffering
- **WHEN** a station rebuffers with 3 seconds of audio buffered, and no data arrives for 10 seconds
- **THEN** the app counts the connection as lost and reconnects, the station plays its 3 seconds at once, and the new connection's audio plays once 4 seconds of it are buffered

#### Scenario: Switch while rebuffering
- **WHEN** a station rebuffers with 3 seconds of audio buffered, and the user plays another station, which is ready before the old one's level is buffered
- **THEN** the old station keeps downloading and waits for its level while the new one connects, and when the new one is ready, the old one stops and the new one starts at once at full volume

#### Scenario: Old station runs out during a crossfade
- **WHEN** the new station is ready in a switch, and the old one's buffer runs out before the fade ends
- **THEN** the old one falls silent and doesn't play again, and the new one plays on

## ADDED Requirements

### Requirement: The new station's first round decides a switch
In a switch between stations, the new station's first round SHALL decide the switch: the round started when the user plays it, or after a network change before it's ready. If no stream of it plays in that round, for any reason, the switch SHALL be cancelled: the new station stops, the old one is selected again and plays on, and the app SHALL say that the new station couldn't be reached. Playing the old station again before then SHALL cancel the switch with no message and no new connection.

#### Scenario: New station answers an HTTP error
- **WHEN** a station plays and the user plays another one, whose only stream answers 401
- **THEN** the switch is cancelled, and the first station plays on with no silence


#### Scenario: Second stream plays
- **WHEN** the user plays another station while one plays, the new one's primary stream fails, and its alternate stream plays
- **THEN** the switch goes on with the alternate stream, as when the primary plays

#### Scenario: Old station lost before the round ends
- **WHEN** the user plays another station, the old one's connection is lost and its buffer runs out, and then the new one's first round fails
- **THEN** the old station is selected again, shown as reconnecting, and reconnects as a station that plays does when its connection is lost, keeping its rebuffering level

#### Scenario: Back to the old station
- **WHEN** a station plays and the user plays another one, and plays the first one again while the second still connects
- **THEN** the second one stops, the first one plays on with no gap, no new connection is made to it, and the app shows no message

#### Scenario: Later losses reconnect
- **WHEN** the new station has played after a switch, and its connection is then lost and every stream fails
- **THEN** the app keeps reconnecting to it, as it does for a station that plays, and doesn't go back to the old station

#### Scenario: Plain Play of a station that can't be reached
- **WHEN** nothing plays, and the user plays a station whose streams all fail to connect
- **THEN** the app keeps reconnecting to it, as it does today
