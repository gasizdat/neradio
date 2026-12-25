## ADDED Requirements

### Requirement: Refused streams
A stream SHALL count as refused in a round when its URL, or its playlist's, answers 401 or 403, or when its playlist lists only streams that were refused or skipped, at least one of them refused. Of an HLS stream, a playlist or a segment that answers 401 SHALL count, and one that answers 403 SHALL NOT, as storage servers answer that for a file that's missing for a while. A URL whose path ends in `.m3u8` counts as HLS.

#### Scenario: Playlist with an unsupported and a refused stream
- **WHEN** a station's only stream URL is a `.pls` file that lists a stream in a format the app can't play, and one that answers 401
- **THEN** the station's stream counts as refused

#### Scenario: HLS variant that needs a login
- **WHEN** an HLS stream's master playlist is sent, and the playlist of its variant answers 401 each time
- **THEN** the stream counts as refused

#### Scenario: HLS playlist missing for a while
- **WHEN** a station's only stream is an HLS playlist that answers 403 for an hour, and is then sent again
- **THEN** the app keeps reconnecting, and the station plays

### Requirement: Stations that refuse every connection
When six rounds in a row, with no network change or interruption between them, end with every stream refused or skipped, and at least one refused, playback SHALL stop, and the app SHALL tell the user that the station isn't available. It SHALL NOT stop so once the station has played since the user played it, also when an interruption has come and ended since.

#### Scenario: Expired key
- **WHEN** the user plays a station whose only stream answers 401 each time
- **THEN** the app shows that it's connecting, and after the first round that it's reconnecting; after six rounds playback stops, the app says that the station isn't available, and it doesn't retry

#### Scenario: Refused for a moment
- **WHEN** a station's only stream answers 403 in two rounds, and sends audio in the third
- **THEN** the station plays

#### Scenario: One stream refused, one down
- **WHEN** a station's primary stream answers 403 each time, and its alternate answers 404
- **THEN** the app keeps reconnecting

#### Scenario: Refused after it played
- **WHEN** a station has played, its connection is lost, and its stream then answers 403 for an hour
- **THEN** the app is still starting a round every 30 seconds

#### Scenario: Refused after a call
- **WHEN** a station has played on Android, a phone call comes and ends, and its stream then answers 403 for an hour
- **THEN** the app is still starting a round every 30 seconds

#### Scenario: Call before it played
- **WHEN** the user plays a station on Android whose only stream answers 403 each time, and a phone call comes after the fourth round, and ends
- **THEN** playback stops six rounds after the call, and the app says that the station isn't available

#### Scenario: Refused playlist
- **WHEN** a station's only stream URL is a `.pls` file that answers 403 each time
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
- **WHEN** the phone is on a Wi-Fi network that answers every request with its login page, with a status other than 401 and 403
- **THEN** the app counts each attempt as a failed connection and keeps retrying, and the station plays after the user logs in

### Requirement: The new station's first round decides a switch
In a switch between stations, the new station's first round SHALL decide: the one started when the user plays it, or after a network change before it's ready. If no stream of it plays in that round, for any reason, the switch SHALL be cancelled: the new station stops, the old one is selected again and plays on, and the app SHALL say that the new one couldn't be reached. Playing the old one again before then SHALL cancel it too, with no message, and SHALL NOT count as the user playing a station.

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
- **THEN** the app keeps reconnecting to it

### Requirement: One station at a time
One station SHALL be selected at a time, and apart from a switch between stations only the selected station SHALL be heard. Playing a station SHALL make it the selected station at once. The station that was selected SHALL stop at once when nothing of it is heard, unless it rebuffers, and otherwise SHALL play on as in "Crossfade between stations": until the new one is ready, or until the switch is cancelled.

#### Scenario: Playing another station
- **WHEN** a station is playing and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one plays until the second is ready and stops once the crossfade ends, and the second one plays

#### Scenario: Playing another station with the crossfade off
- **WHEN** the crossfade setting is off, a station is playing, and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one plays until the second one is ready and then falls silent at once, and the second one plays

#### Scenario: Playing a station while nothing is heard
- **WHEN** a station's connection is lost and its buffer runs out, and while it reconnects the user plays another one
- **THEN** the first one stops at once, and the second one starts as a plain Play does: if it can't be reached, it keeps reconnecting, unless it refuses every connection, and the first one doesn't come back

### Requirement: Streams from a playlist
The app SHALL download a playlist each time a round reaches it, and SHALL try the stream URLs it lists, in their order, in place of the playlist URL. A playlist that can't be downloaded within 10 seconds, or that lists no usable stream URL, SHALL count as a stream that failed to connect.

#### Scenario: PLS playlist
- **WHEN** a station's stream URL is a `.pls` file listing two stream URLs, and the first doesn't connect
- **THEN** the second one plays

#### Scenario: Playlist can't be downloaded
- **WHEN** a station's only stream URL is a playlist, and downloading it fails, other than with a 401 or 403
- **THEN** the app treats it as a stream that failed to connect and keeps retrying

#### Scenario: Playlist server doesn't answer
- **WHEN** a station's primary stream URL is a playlist whose server accepts the connection but sends nothing, and its alternate is an MP3 stream
- **THEN** the app gives up on the playlist after 10 seconds, and the alternate plays

#### Scenario: Playlist without usable streams
- **WHEN** a station's only stream URL is a playlist that lists no usable stream URL
- **THEN** the app treats it as a stream that failed to connect and keeps retrying

#### Scenario: Lost connection on a stream from a playlist
- **WHEN** a station plays the second stream its `.pls` playlist lists, and that connection is lost
- **THEN** the next round tries that stream first, and downloads the playlist only if that stream fails

### Requirement: Waits between rounds
The first round SHALL start at once, and each later one after a wait of 1, 2, 4, 8 and 16 seconds, in that order, then 30 seconds for every round after that. A lost connection SHALL NOT restart this sequence. It starts over only when the user plays a station, when a station plays again after an interruption, when the network changes, or once a connection has held for 60 seconds since its audio started, rebuffering included. The app SHALL keep reconnecting until playback stops.

#### Scenario: Every stream keeps failing
- **WHEN** a connection that has held for 60 seconds since its audio started is lost, and every round after it fails
- **THEN** the rounds start at once, then after waits of 1, 2, 4, 8, 16, 30, 30 seconds, and so on

#### Scenario: Long outage
- **WHEN** every round has failed for an hour, as no server answers
- **THEN** the app is still starting a round every 30 seconds

#### Scenario: Stream drops soon after reconnecting
- **WHEN** the second round reconnects, and the connection is lost again after 20 seconds of audio
- **THEN** the next round starts after a wait of 2 seconds

#### Scenario: Stream drops after playing a while
- **WHEN** a connection has held for 60 seconds since its audio started, and it's lost
- **THEN** the first round starts at once

#### Scenario: Rebuffering counts toward the 60 seconds
- **WHEN** a connection's audio plays for 10 seconds, the station rebuffers for 50 seconds, and the connection is then lost
- **THEN** the first round starts at once
