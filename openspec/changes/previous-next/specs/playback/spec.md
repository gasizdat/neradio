## MODIFIED Requirements

### Requirement: The new station's first round decides a switch
In a switch, the new station's first round SHALL decide: the one started when it's played, or after a network change before it's ready. If no stream plays in it, for any reason, the app SHALL stop that station and say that it couldn't be reached. The old one SHALL be selected again and play on, unless "Skipping stations that can't be reached" (played-stations) goes on to another. Playing the old one before then SHALL cancel the switch with no message, and SHALL NOT count as playing a station.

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
- **THEN** the app keeps reconnecting to it

#### Scenario: Previous skips a station
- **WHEN** a station plays, the user presses Previous, and the first round of the station it leads to fails, with another one before that
- **THEN** the switch goes on to that other one, whose first round decides it, and the old station plays on
