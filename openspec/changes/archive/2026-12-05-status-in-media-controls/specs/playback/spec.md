# Spec Delta

## ADDED Requirements

### Requirement: Status in the system media controls
While the selected station connects, reconnects or rebuffers, the system media controls on Android and on Windows SHALL show what the app's status line says in place of the track title: `Connecting…`, `Reconnecting…` or `Buffering…`, with no count of seconds. While an interruption holds it on Android, they SHALL show `Waiting for the call or alarm to end`. The station's name SHALL stay shown with it. When the station plays again, its track title SHALL come back.

#### Scenario: Connecting on Android
- **WHEN** the user plays a station on Android and it's still connecting
- **THEN** the notification and the lock screen show `Connecting…` and the station's name, with the button that stops it

#### Scenario: Reconnecting on Android
- **WHEN** a station's connection is lost on Android and the app is reconnecting, between rounds or during one
- **THEN** the notification and the lock screen show `Reconnecting…` and the station's name

#### Scenario: Rebuffering on Android
- **WHEN** a station rebuffers on Android, and the app's status line says `Buffering… 5 / 8 s`
- **THEN** the notification and the lock screen show `Buffering…` and the station's name, with no count

#### Scenario: Call on Android
- **WHEN** a phone call stops playback on Android
- **THEN** the notification and the lock screen show `Waiting for the call or alarm to end` and the station's name, until the station plays again when the call ends

#### Scenario: Connecting, reconnecting and rebuffering on Windows
- **WHEN** a station connects, reconnects or rebuffers on Windows
- **THEN** Windows' media controls show `Connecting…`, `Reconnecting…` or `Buffering…` and the station's name

#### Scenario: Playing again
- **WHEN** a station that connected, reconnected or rebuffered plays again
- **THEN** the system media controls show its current track title, or the station's name when it reports none, and no longer the status

## MODIFIED Requirements

### Requirement: System media controls
The system media controls SHALL show the station's name and logo and the current track title, and SHALL let the user play and stop the station. While the station connects, reconnects, rebuffers or waits for an interruption to end, they SHALL show that in place of the title (see "Status in the system media controls"). On Android, these are the media notification, the lock screen, and Bluetooth and wired headset buttons. On Windows, these are the system media controls, which include the keyboard's media keys.

#### Scenario: Title on the lock screen
- **WHEN** the track title changes while an Android phone is locked
- **THEN** the lock screen shows the new title

#### Scenario: Headset button
- **WHEN** a station plays on Android and the user presses the play/pause button of a Bluetooth or wired headset
- **THEN** playback stops, and pressing it again plays the station

#### Scenario: Media key on Windows
- **WHEN** a station plays on Windows and the user presses the keyboard's play/pause media key
- **THEN** playback stops, and pressing it again plays the station

#### Scenario: Title in Windows' media controls
- **WHEN** the track title changes on Windows
- **THEN** Windows' media controls show the station's name and the new title
