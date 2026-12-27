# app-shell Specification

## Purpose
Defines the frame around the app's screens: the phone and desktop layouts, moving between screens, the player bar that's always at hand, how a station's or a group's logo is shown, and how the screens come back after Android drops them.

## Requirements

### Requirement: Layout follows the window's width
The app SHALL use the phone layout when its window is less than 850 px wide, and the desktop layout otherwise, on Android and on Windows alike. The layout SHALL change when the width crosses 850 px, without restarting playback.

#### Scenario: Phone
- **WHEN** the app runs on a phone 400 px wide
- **THEN** it uses the phone layout

#### Scenario: Narrow window on Windows
- **WHEN** the user narrows the app's window on Windows to 800 px
- **THEN** the app switches to the phone layout, and a station that plays keeps playing

#### Scenario: Wide window
- **WHEN** the app's window is 1200 px wide
- **THEN** it uses the desktop layout

#### Scenario: Phone in landscape
- **WHEN** the app runs on a phone turned to landscape, 853 px wide
- **THEN** it uses the desktop layout, with the side bar and the user's groups

### Requirement: Desktop layout
The desktop layout SHALL have a side bar, and a player bar along the bottom of the window that's shown on every screen except Now playing and the selected station's own page, which have the player's controls themselves. From 1280 px of window width, the player bar SHALL show only as "Player bar on wide windows" says. The side bar SHALL link to Browse, Now playing, Groups and Settings, and under them list the user's groups, in their order, each with its logo and linking to its page.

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

### Requirement: Back link on the desktop
On the desktop layout, the station page, a group's page, Station lists and the Equalizer SHALL have a Back link to the screen the user came from.

#### Scenario: Back from a station page
- **WHEN** the app uses the desktop layout, and the user opened a station's page from a group's page and follows its Back link
- **THEN** the group's page is shown

### Requirement: Player bar
The player bar, and the mini-player in the phone layout, SHALL show the selected station's logo and name, one line of status, and a button that plays the station when it's stopped, also when it stopped for an unsupported format, and stops it otherwise. While the station plays, that button SHALL show the waves of "Waves around the play button while the station plays" (station-page). Before any station is selected, it SHALL say that nothing is playing and that a station can be picked in Browse.

#### Scenario: Nothing selected
- **WHEN** the app starts and no station has been played
- **THEN** the player bar says that nothing is playing and that a station can be picked in Browse, and has no play button

#### Scenario: Stop from the player bar
- **WHEN** a station plays and the user presses the player bar's button
- **THEN** playback stops, the station stays in the player bar, and the button now plays it

#### Scenario: Play from the player bar
- **WHEN** a station is stopped and the user presses the player bar's button
- **THEN** the station plays

#### Scenario: Waves on the player bar
- **WHEN** a station plays, the app's window is 1000 px wide, and Browse is shown
- **THEN** the rings spread out from the player bar's play button

#### Scenario: Waves on the mini-player
- **WHEN** a station plays, the app uses the phone layout, and Browse is shown
- **THEN** the rings spread out from the mini-player's play button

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
- **THEN** the player bar, or on a wide window the Now playing pane, and Now playing show it as stopped

#### Scenario: Title changes while Now playing is shown
- **WHEN** Now playing is shown and the track title changes, and the user then opens Browse
- **THEN** Now playing shows the new title, and then Browse's player bar, or on a wide window the Now playing pane, shows it

### Requirement: Station logo
On the app's screens, a station's logo SHALL be the user's picture for the station when it has one, the initials tile when the user chose it, and otherwise the logo from the station list. A tile with the station's initials SHALL replace a logo that's missing, that fails to load, or that is smaller than 48 px in width or height. The tile's color SHALL come from the station's ID, or its primary stream URL when it has no ID, so it's the same on every screen and after a restart.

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

### Requirement: A logo shows its whole picture
Wherever a station's or a group's logo shows a picture on the app's screens, the whole picture SHALL show in the logo's square spot, as large as fits, centred. A picture that isn't square SHALL leave the spot's background on the two sides it doesn't reach, and SHALL NOT be cropped or stretched. A square picture SHALL fill the spot. This SHALL hold for the user's pictures and for the logos from station lists.

#### Scenario: Wide picture
- **WHEN** the user gives a station a picture 600 by 400 px
- **THEN** each of the station's logo spots shows the whole picture, across the spot's width, with the spot's background above and below it

#### Scenario: Tall picture
- **WHEN** the user gives a group a picture 400 by 600 px
- **THEN** each of the group's logo spots shows the whole picture, down the spot's height, with the spot's background on its left and right

#### Scenario: Square picture
- **WHEN** a station's logo from its station list is 256 by 256 px
- **THEN** it fills each of the station's logo spots

#### Scenario: Every spot
- **WHEN** a station with a wide picture shows in Browse, in the player bar, on Now playing and on its station page, and a group with a tall picture shows on the Groups screen and its page, in both layouts, and in the desktop layout's side bar
- **THEN** each spot shows the whole picture

### Requirement: Screens recover after the renderer is killed
On Android, when the system ends the screens' renderer while the app is in the background, the station SHALL keep playing. When the user brings the app back, its screens SHALL show the player's current station, state and title.

#### Scenario: Renderer killed while playing
- **WHEN** a station plays, the app is in the background, and Android ends its renderer
- **THEN** the station keeps playing, and when the user opens the app it shows the station as playing, with its current title

#### Scenario: State changed while the renderer was gone
- **WHEN** Android ends the renderer while a station plays, and the user stops it from the lock screen before opening the app
- **THEN** the app shows the station as stopped

### Requirement: Phone layout with tabs
The phone layout SHALL have a top bar with the screen's title, and a mini-player above the bottom of the screen on every screen except Now playing and the selected station's own page, which have the player's controls themselves. Tabs at the bottom SHALL link to Browse, Groups and Settings. Tapping the mini-player SHALL open Now playing. A screen without a tab of its own SHALL have a Back button in the top bar, to the screen the user came from.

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

### Requirement: Top bar's title
In the phone layout, the top bar's title SHALL be the screen's name: `Browse`, `Groups`, `Settings`, `Station lists` or `Equalizer`. On the station page and on Now playing it SHALL be the name the app shows for the station, on a group's page the group's name, and on its Reorder screen that name followed by ` - Reorder`, and each SHALL follow a rename at once. Before any station is selected, Now playing's title SHALL be `Now playing`.

#### Scenario: Station page on the phone
- **WHEN** the app uses the phone layout and the user opens the page of `Jazz Lounge` from Browse
- **THEN** the top bar's title is `Jazz Lounge`, with a Back button, and the tab bar marks Browse

#### Scenario: Now playing's title
- **WHEN** the app uses the phone layout and shows Now playing for `Jazz Lounge`
- **THEN** the top bar's title is `Jazz Lounge`, with a Back button

#### Scenario: Now playing before any station
- **WHEN** the app uses the phone layout and shows Now playing before any station has been played
- **THEN** the top bar's title is `Now playing`

#### Scenario: Renamed while its page is shown
- **WHEN** the app uses the phone layout, shows the page of `Night drive`, and the user renames the group `Late drive`
- **THEN** the top bar's title is `Late drive`

#### Scenario: Reorder screen's title
- **WHEN** the app uses the phone layout and the user presses "Reorder" on the page of `Night drive`
- **THEN** the top bar's title is `Night drive - Reorder`, with a Back button, and the tab bar marks Groups

### Requirement: Short messages
After a change the user made that needs a word, such as one that couldn't be saved or a deleted group, the app SHALL show a short message over the screen, without blocking it, for a few seconds.

#### Scenario: Change that couldn't be saved
- **WHEN** a change the user made can't be saved
- **THEN** the app shows a message that the change couldn't be saved, and the message goes after a few seconds

### Requirement: Now playing pane on wide windows
From 1280 px of window width, while a station is selected, the desktop layout SHALL show the selected station's page (station-page), as Now playing does (now-playing), in a pane at the right of the window, beside the screen. It SHALL show no pane on Now playing and on the selected station's own page, below 1280 px, and before any station is selected. The pane SHALL come and go as the width crosses 1280 px, without restarting playback.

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

### Requirement: One copy on Windows
On Windows, one copy of the app SHALL run at a time on the same user data, whichever folder each was started from. When the user starts the app while it runs, the copy that runs SHALL bring its window to the front, restored if it was minimized, and SHALL otherwise go on as it was. The new one SHALL end without a window, and without reading or changing the user's data.

#### Scenario: Started again
- **WHEN** the app's window is behind another one, a station plays, and the user starts the app again
- **THEN** the app's window comes to the front on the screen it showed, the station plays on with no gap, and no second window opens

#### Scenario: Started again while minimized
- **WHEN** the app's window was maximized and then minimized, and the user starts the app again
- **THEN** the window comes to the front, maximized

#### Scenario: Started from another folder
- **WHEN** the app runs, and the user starts another copy of it from a different folder
- **THEN** the window of the first one comes to the front, and the other copy ends

#### Scenario: Started twice at once
- **WHEN** the user starts the app twice before its window opens
- **THEN** one window opens

#### Scenario: Started after it was closed
- **WHEN** the user closes the app's window, and then starts the app again at once
- **THEN** the app opens

#### Scenario: Started after a crash
- **WHEN** the app was ended in Task Manager, and the user starts it again
- **THEN** the app opens
