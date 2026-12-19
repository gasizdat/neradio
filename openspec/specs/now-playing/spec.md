# now-playing Specification

## Purpose
Defines the Now playing screen: everything the app can show about the selected station while it plays, and the controls for it, including the sleep timer.

## Requirements

### Requirement: Selected station's details
Now playing SHALL be the selected station's page (station-page), with the station's name as its heading: its logo, large; its notes; its status, and the track title while it plays and reports one; the star (group-screens), the play button, the sleep timer button and "Name and logo"; the groups that contain the station, with "Add to group"; and what the station list says about it. Before any station is selected, it SHALL say that nothing is playing yet.

#### Scenario: Station with every detail
- **WHEN** the selected station has genres, a country, a language and a bitrate in its list
- **THEN** Now playing shows each of them

#### Scenario: Station with only a name
- **WHEN** the selected station has no genres, country, language or bitrate
- **THEN** Now playing shows its logo, name and state, and no empty details

#### Scenario: Nothing selected
- **WHEN** Now playing opens before any station has been played
- **THEN** it says that nothing is playing yet

#### Scenario: Groups of the playing station
- **WHEN** the selected station is in Favorites and in `Night drive`
- **THEN** Now playing lists Favorites, then `Night drive`, each with a remove button, and offers "Add to group"

#### Scenario: Star on Now playing
- **WHEN** the selected station isn't in Favorites, and the user presses the star on Now playing
- **THEN** Favorites holds the station, and Now playing lists Favorites among its groups

#### Scenario: Name and logo on Now playing
- **WHEN** a station is selected, and the user presses "Name and logo" on Now playing
- **THEN** the station's "Name and logo" sheet opens

#### Scenario: Station's name as the heading
- **WHEN** the app uses the desktop layout and shows Now playing for `Jazz Lounge`
- **THEN** its heading is `Jazz Lounge`, and the side bar marks Now playing

### Requirement: Now playing's status
Now playing SHALL show the same status as the player bar's status line. When the station is stopped, it SHALL say that Play tunes in to the live broadcast.

#### Scenario: Stopped
- **WHEN** the selected station is stopped
- **THEN** Now playing says it's stopped, and that Play tunes in to the live broadcast

#### Scenario: Unsupported format
- **WHEN** playback stopped because no stream of the station can be played
- **THEN** Now playing says that the station's format isn't supported

### Requirement: Play and stop on Now playing
Now playing SHALL have a large button that plays the selected station when it's stopped, also when it stopped because its format isn't supported, and stops it otherwise.

#### Scenario: Stop and play again
- **WHEN** the selected station plays and the user presses the button twice
- **THEN** playback stops, and then the station plays from its live broadcast

### Requirement: Setting the sleep timer from the screens
Now playing and the player bar SHALL have a sleep timer button. It SHALL offer a choice of 15, 30, 45, 60 and 90 minutes. Choosing one SHALL set the sleep timer, also while no station plays.

#### Scenario: Set the timer
- **WHEN** a station plays and the user chooses 30 minutes from the sleep timer button
- **THEN** the sleep timer runs, and playback stops 30 minutes later

### Requirement: Time left on the sleep timer
While the sleep timer runs, the sleep timer button on Now playing and on the player bar SHALL show the time left, in minutes and seconds, and it SHALL count down at least once a second while it's on screen.

#### Scenario: Time left
- **WHEN** the user set the sleep timer to 30 minutes 10 minutes ago
- **THEN** the button shows `20:00`

#### Scenario: Set on one screen, shown on the other
- **WHEN** the app's window is 1000 px wide, and the user sets the sleep timer from Now playing and opens Browse
- **THEN** the player bar's sleep timer button shows the time left at once

#### Scenario: Set in the pane, shown on Now playing
- **WHEN** the app's window is 1400 px wide, and the user sets the sleep timer from the Now playing pane (app-shell) and opens Now playing
- **THEN** Now playing's sleep timer button shows the time left

#### Scenario: Mini-player on the phone
- **WHEN** the sleep timer runs and the app uses the phone layout
- **THEN** the mini-player shows the time left too

### Requirement: Cancelling the sleep timer from the screens
While the sleep timer runs, the sleep timer button SHALL offer to cancel it, and to set it again to another time.

#### Scenario: Cancel
- **WHEN** the sleep timer runs and the user cancels it from the button
- **THEN** no sleep timer runs, and the button no longer shows a time

#### Scenario: Set it again
- **WHEN** the sleep timer has 5 minutes left and the user chooses 30 minutes
- **THEN** the sleep timer runs for 30 minutes from then

### Requirement: Buffered audio
While the selected station plays, buffers or reconnects, once some of its audio has played, Now playing SHALL show how many whole seconds of the audio that's heard are buffered ahead, such as `Buffer: 23 s`, updated at least once a second while it's on screen. While reconnecting, that's the lost connection's audio. It SHALL NOT show it at any other time.

#### Scenario: Playing
- **WHEN** the selected station plays with 23 seconds of audio buffered
- **THEN** Now playing shows `Buffer: 23 s`

#### Scenario: Buffer drains
- **WHEN** Now playing shows `Buffer: 23 s`, and the station plays on for 3 seconds while no audio arrives
- **THEN** within a second Now playing shows `Buffer: 20 s`, without any other change to the player

#### Scenario: Reconnecting
- **WHEN** the selected station's connection is lost, and the app reconnects while 12 seconds of its audio are buffered
- **THEN** Now playing shows `Buffer: 12 s`, and the number falls as that audio plays

#### Scenario: Reconnecting before any audio played
- **WHEN** the user plays a station, and its first round fails before any of its audio plays
- **THEN** Now playing shows no buffer while the app reconnects

#### Scenario: Stopped
- **WHEN** the selected station is stopped
- **THEN** Now playing shows no buffer

#### Scenario: Connecting
- **WHEN** the user plays a station and it's still connecting
- **THEN** Now playing shows no buffer

#### Scenario: Another station's page
- **WHEN** a station plays and the user opens another station's page
- **THEN** that page shows no buffer

### Requirement: Equalizer button
While a station is selected, Now playing SHALL have an "Equalizer" button that opens the Equalizer screen (equalizer) for that station.

#### Scenario: Open the equalizer from Now playing
- **WHEN** a station is selected, and the user presses "Equalizer" on Now playing
- **THEN** the Equalizer screen opens and names that station
