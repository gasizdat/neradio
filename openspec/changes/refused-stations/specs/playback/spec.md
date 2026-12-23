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
