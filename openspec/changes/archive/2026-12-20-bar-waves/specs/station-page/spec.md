## MODIFIED Requirements

### Requirement: Waves around the play button while the station plays
While the selected station's state is Playing, each of its play buttons, wherever one shows (on its page, on Now playing and in the pane, in its row in Browse and in a group, on the player bar and the mini-player), SHALL show rings that spread out from it and fade, one after another. In every other state, Buffering included, and on the play buttons of other stations, there SHALL be none. When the system asks for reduced motion, the button SHALL show one still ring while Playing.

#### Scenario: Playing
- **WHEN** `Jazz Lounge` plays, and the user opens its page
- **THEN** the rings spread out from its play button

#### Scenario: Silent states
- **WHEN** `Jazz Lounge` is connecting, reconnecting, buffering or interrupted, and the user opens its page
- **THEN** its play button shows no rings

#### Scenario: On Now playing
- **WHEN** `Jazz Lounge` plays, and the user opens Now playing
- **THEN** the rings spread out from its play button

#### Scenario: Waves come back after a rebuffer
- **WHEN** `Jazz Lounge` rebuffers with its page open, and then plays on
- **THEN** its play button shows no rings while it rebuffers, and shows them again once it plays

#### Scenario: App not in front
- **WHEN** `Jazz Lounge` plays and the app's window is minimized on Windows, or the app is sent to the background or the screen is turned off on Android
- **THEN** the rings are paused, and they run again when the app is back in front

#### Scenario: App shown without the focus
- **WHEN** `Jazz Lounge` plays and the app's window is still shown but another window has the focus, or the notification shade covers the app on Android
- **THEN** the rings go on running

#### Scenario: Waves start and stop with the sound
- **WHEN** the user presses the play button on the page of a station and, once it plays, presses it again to stop it
- **THEN** the rings show once the state is Playing, and are gone once it's stopped

#### Scenario: Another station's page
- **WHEN** `Jazz Lounge` plays, and the user opens the page of `Night Radio`
- **THEN** the play button of `Night Radio` shows no rings

#### Scenario: Small buttons
- **WHEN** `Jazz Lounge` plays, and the user looks at Browse
- **THEN** the rings spread out from the play button of its row, and the rows of the other stations show none

#### Scenario: Rows in a group
- **WHEN** `Jazz Lounge` plays, and the user opens a group that holds it
- **THEN** the rings spread out from the play button of its row, and the rows of the other stations show none

#### Scenario: Reduced motion
- **WHEN** the system asks for reduced motion, and `Jazz Lounge` plays
- **THEN** its page's play button shows one ring that doesn't move or change

