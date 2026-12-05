# Spec Delta

## ADDED Requirements

### Requirement: Connecting in the system media controls
While the selected station connects or reconnects, the system media controls on Android and on Windows SHALL show it as playing, with the control that stops it, and a headset's or keyboard's play/pause button SHALL stop it. The app's own screens still show it connecting or reconnecting.

#### Scenario: Connecting on Android
- **WHEN** the user plays a station on Android and it's still connecting
- **THEN** the notification and the lock screen show it as playing, and their stop button stops the station

#### Scenario: Reconnecting on Android
- **WHEN** a station's connection is lost on Android and the app is reconnecting, between rounds or during one
- **THEN** the notification and the lock screen show it as playing, and their stop button stops the station and ends the reconnecting

#### Scenario: Headset button while connecting
- **WHEN** a station connects or reconnects on Android and the user presses the play/pause button of a Bluetooth or wired headset
- **THEN** playback stops and doesn't connect again, and pressing it again plays the station

#### Scenario: Connecting on Windows
- **WHEN** a station connects or reconnects on Windows
- **THEN** Windows' media controls show the station as playing, and the keyboard's play/pause media key stops it

#### Scenario: Status line while connecting
- **WHEN** a station connects or reconnects while the system media controls show it as playing
- **THEN** the app's status line still says it's connecting or reconnecting

## MODIFIED Requirements

### Requirement: Selected station during a crossfade
From the moment the user plays a station, the app SHALL show it as the selected station, with its own state and titles, in the app and in the system media controls. A title that the old station's remaining audio carries SHALL NOT be shown, and SHALL NOT count as a title change.

#### Scenario: Selected station while the old one plays out
- **WHEN** the user plays another station while one plays, and the new one is still connecting
- **THEN** the app shows the new station, connecting, and the system media controls show the new station as playing, while the old one is still heard

#### Scenario: Old station's title arrives during the overlap
- **WHEN** the old station's buffered audio reaches a new title while it plays out
- **THEN** the app shows no title from it, and that title doesn't count as a title change
