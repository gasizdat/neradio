## ADDED Requirements

### Requirement: Stations that refuse every connection
A stream SHALL count as refused in a round when its URL, or its playlist's, answers 401 or 403, or when its playlist lists only refused streams. When six rounds in a row, with no network change between them, end with every stream refused or skipped, and at least one refused, playback SHALL stop, and the app SHALL tell the user that the station isn't available. It SHALL NOT stop so once the station has played since the user played it, or since an interruption ended.

#### Scenario: Expired key
- **WHEN** the user plays a station whose only stream answers 401 each time
- **THEN** the app shows that it's reconnecting for six rounds, then playback stops, the app says that the station isn't available, and it doesn't retry

#### Scenario: Refused for a moment
- **WHEN** a station's only stream answers 403 in two rounds, and sends audio in the third
- **THEN** the station plays

#### Scenario: One stream refused, one down
- **WHEN** a station's primary stream answers 403 each time, and its alternate answers 404
- **THEN** the app keeps reconnecting

#### Scenario: Refused after it played
- **WHEN** a station has played, its connection is lost, and its stream then answers 403 for an hour
- **THEN** the app is still starting a round every 30 seconds

#### Scenario: Refused playlist
- **WHEN** a station's only stream URL is a `.pls` file, or an HLS playlist, that answers 403 each time
- **THEN** playback stops after six rounds, and the app says that the station isn't available

#### Scenario: Play it again
- **WHEN** a station stopped because it isn't available, and the user presses Play
- **THEN** the app connects to it again, for up to six rounds

#### Scenario: Refused in a switch
- **WHEN** a station plays and the user plays another one, whose only stream answers 401
- **THEN** the new station's first round decides the switch, as it does for any failure, and the first station plays on

## MODIFIED Requirements

### Requirement: Unsupported formats
A stream that sends audio in a format the app can't play SHALL be skipped until playback stops. An HTTP error status, or a response that isn't audio, SHALL count as a failed connection instead, and SHALL NOT skip the stream. When every stream has been skipped, playback SHALL stop, and the app SHALL tell the user that the station's format isn't supported. In a switch, until the new station is ready, "The new station's first round decides a switch" applies instead.

#### Scenario: Primary in an unsupported format
- **WHEN** a station's primary stream is in a format the app can't play, and its alternate is MP3
- **THEN** the alternate plays

#### Scenario: No playable stream
- **WHEN** every stream of a station is in a format the app can't play
- **THEN** playback stops, the app tells the user the format isn't supported, and it doesn't retry

#### Scenario: Server answers with an error
- **WHEN** a station's only stream answers with an HTTP error other than 401 and 403, such as 404 while the station's server restarts
- **THEN** the app counts it as a failed connection and keeps retrying, and the station plays once the server sends audio again

#### Scenario: Wi-Fi login page
- **WHEN** the phone is on a Wi-Fi network that answers every request with its login page
- **THEN** the app counts each attempt as a failed connection and keeps retrying, and the station plays after the user logs in

### Requirement: The new station's first round decides a switch
In a switch between stations, the new station's first round SHALL decide: the one started when the user plays it, or after a network change before it's ready. If no stream of it plays in that round, for any reason, the switch SHALL be cancelled: the new station stops, the old one is selected again and plays on, and the app SHALL say that the new one couldn't be reached. Playing the old station again before then SHALL cancel the switch with no message and no new connection.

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
- **WHEN** nothing plays, and the user plays a station whose streams all fail to connect, and not all by refusing (401 or 403)
- **THEN** the app keeps reconnecting to it, as it does today
