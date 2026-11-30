# app-shell Specification

## Purpose
Defines the frame around the app's screens: the phone and desktop layouts, moving between screens, the player bar that's always at hand, how a station's logo is shown, and how the screens come back after Android drops them.

## Requirements

### Requirement: Layout follows the window's width
The app SHALL use the phone layout when its window is less than 900 px wide, and the desktop layout otherwise, on Android and on Windows alike. The layout SHALL change when the width crosses 900 px, without restarting playback.

#### Scenario: Phone
- **WHEN** the app runs on a phone 400 px wide
- **THEN** it uses the phone layout

#### Scenario: Narrow window on Windows
- **WHEN** the user narrows the app's window on Windows to 800 px
- **THEN** the app switches to the phone layout, and a station that plays keeps playing

#### Scenario: Wide window
- **WHEN** the app's window is 1200 px wide
- **THEN** it uses the desktop layout

### Requirement: Desktop layout
The desktop layout SHALL have a side bar with a link to each screen, and a player bar along the bottom of the window that's shown on every screen.

#### Scenario: Side bar
- **WHEN** the app uses the desktop layout
- **THEN** the side bar links to Browse and to Now playing, and marks the screen that's shown

#### Scenario: Player bar on every screen
- **WHEN** the app uses the desktop layout and the user moves between Browse and Now playing
- **THEN** the player bar is shown on both

### Requirement: Phone layout
The phone layout SHALL have a top bar with the screen's title, and a mini-player above the bottom of the screen on every screen except Now playing, which has the player's controls itself. Tabs at the bottom SHALL be shown only when there are at least two tab screens. Tapping the mini-player SHALL open Now playing, and Now playing's top bar SHALL have a Back button to the screen the user came from.

#### Scenario: Only one tab screen
- **WHEN** the app uses the phone layout and Browse is its only tab screen
- **THEN** no tab bar is shown

#### Scenario: Mini-player opens Now playing
- **WHEN** a station is selected and the user taps the mini-player
- **THEN** Now playing opens, without a mini-player, and with a Back button in the top bar

#### Scenario: Back from Now playing
- **WHEN** the user opened Now playing from Browse and taps Back
- **THEN** Browse is shown, with its search, filter and scroll position as the user left them

### Requirement: Player bar
The player bar, and the mini-player in the phone layout, SHALL show the selected station's logo and name, and one line of status, and a button that plays the station when it's stopped, also when it stopped because its format isn't supported, and stops it otherwise. Before any station is selected, it SHALL say that nothing is playing and that a station can be picked in Browse.

#### Scenario: Nothing selected
- **WHEN** the app starts and no station has been played
- **THEN** the player bar says that nothing is playing and that a station can be picked in Browse, and has no play button

#### Scenario: Stop from the player bar
- **WHEN** a station plays and the user presses the player bar's button
- **THEN** playback stops, the station stays in the player bar, and the button now plays it

#### Scenario: Play from the player bar
- **WHEN** a station is stopped and the user presses the player bar's button
- **THEN** the station plays

### Requirement: Status line
The player bar's status line SHALL show the track title while the station plays and reports one. Otherwise it SHALL say which of these applies:
- the station is connecting;
- it's reconnecting;
- it's buffering after its audio ran out, with the whole seconds buffered out of those it waits for, such as `Buffering… 5 / 8 s`;
- it's stopped;
- it plays but sends no track titles;
- playback waits for a call or another interruption to end;
- the station's format isn't supported.

#### Scenario: Title while playing
- **WHEN** a station plays and its stream reports the title `Artist A - Song 1`
- **THEN** the status line shows `Artist A - Song 1`

#### Scenario: Empty title
- **WHEN** a station plays, its stream reported `Artist A - Song 1`, and then reports an empty title
- **THEN** the status line says that the station sends no track titles, not `Artist A - Song 1`

#### Scenario: Reconnecting
- **WHEN** the connection is lost and the app reconnects
- **THEN** the status line says it's reconnecting, and the player bar still shows the same station

#### Scenario: Buffering
- **WHEN** a station that shows the title `Artist A - Song 1` runs out of audio, waits for 8 seconds of it, and has 5 seconds buffered
- **THEN** the status line shows `Buffering… 5 / 8 s`, not the title

#### Scenario: Buffering counts up
- **WHEN** the status line shows `Buffering… 5 / 8 s` and another 2 seconds of audio arrive
- **THEN** within a second it shows `Buffering… 7 / 8 s`, without any other change to the player

#### Scenario: Title after buffering
- **WHEN** a station that showed `Artist A - Song 1` plays on after buffering
- **THEN** the status line shows `Artist A - Song 1` again

#### Scenario: Connection lost while buffering
- **WHEN** a station is buffering and its connection is lost
- **THEN** the status line says it's reconnecting, not buffering

#### Scenario: Network change while buffering
- **WHEN** a station is buffering and the network changes
- **THEN** the status line says it's reconnecting, not buffering

#### Scenario: Unsupported format
- **WHEN** playback stops because no stream of the station is in a format the app can play
- **THEN** the status line says that the station's format isn't supported

#### Scenario: Interrupted by a call
- **WHEN** a phone call stops playback on Android
- **THEN** the status line says playback waits for the call to end, and the button stops the station, so it doesn't play when the call ends

### Requirement: Screens follow the player
Every screen SHALL show the player's current station, state, title and sleep timer, whichever way they changed: from the app, from the system media controls, from a call or a lost connection, or from the sleep timer.

#### Scenario: Stopped from the system media controls
- **WHEN** a station plays and the user stops it from the media notification on Android, or the media key on Windows
- **THEN** the player bar and Now playing show it as stopped

#### Scenario: Title changes while Now playing is shown
- **WHEN** Now playing is shown and the track title changes
- **THEN** Now playing and the player bar show the new title

### Requirement: Station logo
Wherever a station's logo is shown, it SHALL be the user's picture for the station when it has one, the initials tile when the user chose it, and otherwise the logo from the station list. A tile with the station's initials SHALL replace a logo that's missing, that fails to load, or that is smaller than 48 px in width or height. The tile's color SHALL come from the station's ID, or its primary stream URL when it has no ID, so it's the same on every screen and after a restart.

#### Scenario: No logo
- **WHEN** a station named `Jazz Lounge` has no logo
- **THEN** a tile with `JL` is shown in its place

#### Scenario: Logo fails to load
- **WHEN** a station's logo URL answers with an error
- **THEN** the initials tile is shown in its place

#### Scenario: Logo too small
- **WHEN** a station's logo is 32 by 32 px
- **THEN** the initials tile is shown in its place

#### Scenario: Same color everywhere
- **WHEN** a station without a logo is shown in Browse, in the player bar and in Now playing, and again after the app restarts
- **THEN** its tile has the same color each time

#### Scenario: The user's picture
- **WHEN** the user gave a station a picture, and its list gives it a logo
- **THEN** Browse, the player bar and Now playing show the user's picture

### Requirement: Screens recover after the renderer is killed
On Android, when the system ends the screens' renderer while the app is in the background, the station SHALL keep playing. When the user brings the app back, its screens SHALL show the player's current station, state and title.

#### Scenario: Renderer killed while playing
- **WHEN** a station plays, the app is in the background, and Android ends its renderer
- **THEN** the station keeps playing, and when the user opens the app it shows the station as playing, with its current title

#### Scenario: State changed while the renderer was gone
- **WHEN** Android ends the renderer while a station plays, and the user stops it from the lock screen before opening the app
- **THEN** the app shows the station as stopped
