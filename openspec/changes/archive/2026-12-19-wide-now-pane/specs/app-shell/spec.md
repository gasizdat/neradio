## MODIFIED Requirements

### Requirement: Desktop layout
The desktop layout SHALL have a side bar with a link to each screen, and a player bar along the bottom of the window that's shown on every screen except Now playing and the selected station's own page, which have the player's controls themselves. From 1280 px of window width, the player bar SHALL show only as "Player bar on wide windows" says. The side bar SHALL link to Browse, Now playing, Groups and Settings, and under them list the user's groups, in their order, each with its logo and linking to its page. The station page and a group's page SHALL have a Back link to the screen the user came from.

#### Scenario: Side bar
- **WHEN** the app uses the desktop layout
- **THEN** the side bar links to Browse, Now playing, Groups and Settings, and marks the screen that's shown

#### Scenario: Player bar on every screen
- **WHEN** the app's window is 1000 px wide, a station is selected, and the user moves from Browse to Now playing and back
- **THEN** the player bar is shown on Browse, and not on Now playing

#### Scenario: No player bar on the selected station's page
- **WHEN** the app's window is 1000 px wide and `Jazz Lounge` is selected, playing or stopped, and the user opens the page of `Jazz Lounge`, and then that of `Radio Bremen`
- **THEN** the player bar is not shown on the page of `Jazz Lounge`, and is shown on that of `Radio Bremen`

#### Scenario: Groups in the side bar
- **WHEN** the app uses the desktop layout and the user has Favorites and `Night drive`
- **THEN** the side bar lists Favorites, then `Night drive`, and choosing `Night drive` opens its page, marked in the side bar

#### Scenario: Back from a station page
- **WHEN** the app uses the desktop layout, and the user opened a station's page from a group's page and follows its Back link
- **THEN** the group's page is shown

### Requirement: Screens follow the player
Every screen SHALL show the player's current station, state, title and sleep timer, whichever way they changed: from the app, from the system media controls, from a call or a lost connection, or from the sleep timer.

#### Scenario: Stopped from the system media controls
- **WHEN** a station plays and the user stops it from the media notification on Android, or the media key on Windows
- **THEN** the player bar, or on a wide window the Now playing pane, and Now playing show it as stopped

#### Scenario: Title changes while Now playing is shown
- **WHEN** Now playing is shown and the track title changes, and the user then opens Browse
- **THEN** Now playing shows the new title, and then Browse's player bar, or on a wide window the Now playing pane, shows it

### Requirement: Phone layout with tabs
The phone layout SHALL have a top bar with the screen's title, and a mini-player above the bottom of the screen on every screen except Now playing and the selected station's own page, which have the player's controls themselves. Tabs at the bottom SHALL link to Browse, Groups and Settings. Tapping the mini-player SHALL open Now playing. Now playing, the station page and a group's page SHALL have a Back button in the top bar, to the screen the user came from.

#### Scenario: Tab bar
- **WHEN** the app uses the phone layout and shows Browse
- **THEN** the tab bar links to Browse, Groups and Settings, and marks Browse

#### Scenario: Mini-player opens Now playing
- **WHEN** a station is selected and the user taps the mini-player
- **THEN** Now playing opens, without a mini-player, with the station's name as the top bar's title and a Back button in it

#### Scenario: No mini-player on the selected station's page
- **WHEN** the app uses the phone layout and `Jazz Lounge` is selected, playing or stopped, and the user opens the page of `Jazz Lounge`, and then that of `Radio Bremen`
- **THEN** the mini-player is not shown on the page of `Jazz Lounge`, and is shown on that of `Radio Bremen`

#### Scenario: Back from Now playing
- **WHEN** the user opened Now playing from Browse and taps Back
- **THEN** Browse is shown, with its search, filter and scroll position as the user left them

#### Scenario: Back from a station page
- **WHEN** the user opened a station's page from Browse and taps Back, in the top bar or with Android's Back button
- **THEN** Browse is shown, with its search, filter and scroll position as the user left them

## ADDED Requirements

### Requirement: Now playing pane on wide windows
From 1280 px of window width, while a station is selected, the desktop layout SHALL show the selected station's details, as Now playing shows them (now-playing), in a pane at the right of the window, beside the screen. It SHALL show no pane on Now playing and on the selected station's own page, below 1280 px, and before any station is selected. The pane SHALL come and go as the width crosses 1280 px, without restarting playback.

#### Scenario: Pane beside Browse
- **WHEN** the app's window is 1400 px wide, `Jazz Lounge` plays with the title `Song A`, and Browse is shown
- **THEN** a pane at the right shows the logo of `Jazz Lounge`, its name, `Song A`, its play button and its groups, beside Browse

#### Scenario: Pane beside another station's page
- **WHEN** the app's window is 1400 px wide, `Jazz Lounge` plays, and the user opens the page of `Night Radio`
- **THEN** the page of `Night Radio` is shown, and beside it the pane shows `Jazz Lounge`

#### Scenario: Pane beside the Equalizer
- **WHEN** the app's window is 1400 px wide, `Jazz Lounge` plays, and the user opens "Equalizer" from Now playing
- **THEN** the Equalizer screen for `Jazz Lounge` is shown, and beside it the pane shows `Jazz Lounge` with its play button

#### Scenario: No pane on Now playing
- **WHEN** the app's window is 1400 px wide, `Jazz Lounge` plays, and the user opens Now playing
- **THEN** Now playing shows `Jazz Lounge`, and no pane is shown

#### Scenario: No pane on the selected station's page
- **WHEN** the app's window is 1400 px wide, `Jazz Lounge` plays, and the user opens its page
- **THEN** the page of `Jazz Lounge` is shown, and no pane is shown

#### Scenario: Nothing selected
- **WHEN** the app's window is 1400 px wide and no station has been played
- **THEN** no pane is shown

#### Scenario: Narrower window
- **WHEN** the app's window is 1279 px wide and a station plays
- **THEN** no pane is shown, and Browse shows the player bar

#### Scenario: Window widened
- **WHEN** a station plays in a window 1200 px wide, and the user widens the window to 1400 px
- **THEN** the pane shows the station, and the station keeps playing

#### Scenario: Stop from the pane
- **WHEN** the pane shows `Jazz Lounge` playing, and the user presses the pane's play button
- **THEN** playback stops, and the pane shows `Jazz Lounge` as stopped

### Requirement: Player bar on wide windows
From 1280 px of window width, the desktop layout SHALL NOT show the player bar while a station is selected, on any screen. Before any station is selected, it SHALL show the player bar on every screen except Now playing, saying that nothing is playing and that a station can be picked in Browse.

#### Scenario: No player bar with a station
- **WHEN** the app's window is 1400 px wide and a station plays, and the user moves between Browse, Groups, the station's own page and Now playing
- **THEN** no player bar is shown on any of them

#### Scenario: Nothing selected
- **WHEN** the app's window is 1400 px wide, no station has been played, and Browse is shown
- **THEN** the player bar says that nothing is playing and that a station can be picked in Browse

#### Scenario: First station played
- **WHEN** the app's window is 1400 px wide, no station has been played, and the user plays `Jazz Lounge` from its row in Browse
- **THEN** the player bar goes, and the pane shows `Jazz Lounge`
