## Purpose
Remembers the order in which stations were played, and lets the user go back and forward in it with one pair of buttons.

## ADDED Requirements

### Requirement: Order of the played stations
The app SHALL keep the stations in the order the user played them while it runs, from the moment each is played, heard or not. A station played again later SHALL be there again. Playing the selected station again, as after a stop, SHALL add nothing, and neither SHALL a station that plays again after an interruption. Playing another station after going back SHALL drop the stations ahead.

#### Scenario: Played twice
- **WHEN** the user plays A, then B, then A, and presses Previous twice
- **THEN** B plays, and then A

#### Scenario: Stopped and played again
- **WHEN** the user plays A, then B, stops B and plays it again, and presses Previous
- **THEN** A plays

#### Scenario: Another station after going back
- **WHEN** the user plays A, B and C, presses Previous, so B plays, and then plays D
- **THEN** Next is disabled, and Previous plays B

### Requirement: Previous and Next
Previous SHALL play the station played before the selected one, and Next the one after it. Neither SHALL add to the played stations or change their order. Each SHALL be disabled when there's no station to go to. They SHALL play the station also while playback is stopped or interrupted, and otherwise do as playing it from its row does: the switch, the sleep timer and "Recently played" (recent-stations) follow their own requirements.

#### Scenario: Back and forward
- **WHEN** the user plays A, B and C, and presses Previous twice and then Next twice
- **THEN** B, A, B and C are selected in turn, and at C Next is disabled

#### Scenario: Two quick presses
- **WHEN** C plays after A and B, and the user presses Previous, and again while B still connects
- **THEN** A is selected, and C plays on until A is ready

#### Scenario: While stopped
- **WHEN** the user plays A, then B, stops playback and presses Previous
- **THEN** A plays

#### Scenario: Nothing before
- **WHEN** the first station ever is played
- **THEN** both buttons are shown disabled

#### Scenario: Recently played
- **WHEN** the user plays A, B and C, presses Previous, and B is heard
- **THEN** "Recently played" lists B, C and A, and another Previous still plays A

### Requirement: Going back during a switch
When the user goes back to the old station of a switch before the new one is ready, by Previous, by Next or by playing it from anywhere else, the switch SHALL be cancelled as "The new station's first round decides a switch" (playback) says. After Previous or Next, the user SHALL be at the place they lead to. Otherwise the old station SHALL be at its own place among the played stations again, with those played after it ahead of it.

#### Scenario: Wrong station pressed
- **WHEN** A plays, the user plays B, and presses Previous while B still connects
- **THEN** A plays on with no gap and no message, and Next plays B

#### Scenario: Old station's own row
- **WHEN** A plays, the user plays B, and presses the play button on A's row while B still connects
- **THEN** A plays on, Previous goes to what it went to before, and Next plays B

#### Scenario: Past the old station's own place
- **WHEN** D, A, B and A have played, and the user presses Previous three times, the second time while B still connects
- **THEN** A plays on after the second press, and D is selected after the third

### Requirement: Skipping stations that can't be reached
When the station that Previous or Next leads to can't be reached in the first round of a switch, the app SHALL go on to the one after it in the same direction, without another press, while the old station plays on. It SHALL pass over the stations that have failed since the press, and the old station at any place but its own. The skipped stations SHALL stay among the played ones.

#### Scenario: Past a station that's gone
- **WHEN** the user plays A, B and C, and presses Previous, and B can't be reached
- **THEN** the app says that B couldn't be reached and goes on to A without another press, and C plays on until A is ready

#### Scenario: Skipped station stays
- **WHEN** the user plays A, B and C, and presses Previous, B is skipped, and A plays
- **THEN** Next leads to B

#### Scenario: Skipping forward
- **WHEN** the user plays A, B and C, goes back to A, and presses Next, and B can't be reached
- **THEN** the app goes on to C, and A plays on until C is ready

#### Scenario: Old station at another place
- **WHEN** D, A, B and A have played, and the user presses Previous, and B can't be reached
- **THEN** the app goes on to D, and A plays on until D is ready

#### Scenario: Press during a skip
- **WHEN** the user plays D, A, B and C, and presses Previous, B is skipped, and the user presses Previous while A still connects
- **THEN** D is selected, and C plays on until D is ready

#### Scenario: Skip during a prompt
- **WHEN** C plays on Android after A and B, the user presses Previous, a navigation app starts to speak an instruction, and B is skipped meanwhile
- **THEN** C stays at the lowered volume until the instruction ends

### Requirement: Message about the skipped stations
Each time a station that Previous or Next led to, or a skip after it, can't be reached in a switch, the app SHALL say so in one message, in place of the one before. It SHALL name that station, and count the others that have failed since the press.

#### Scenario: One station
- **WHEN** the user plays A, B and C, and presses Previous, and B can't be reached
- **THEN** the message is `B couldn't be reached.`

#### Scenario: Several in a row
- **WHEN** the user plays D, A, B and C, and presses Previous, and B, then A, and then D can't be reached
- **THEN** the message is `B couldn't be reached.`, then `A and 1 other station couldn't be reached.`, and then `D and 2 other stations couldn't be reached.`

#### Scenario: Counted from the last press
- **WHEN** the user plays D, A, B and C, and presses Previous, B is skipped, the user presses Previous while A still connects, and D can't be reached
- **THEN** the message is `D couldn't be reached.`

### Requirement: End of the skipping
The skipping SHALL end when no station is left in that direction, when it comes to the old station's own place, or when a station fails after the old one has lost its connection. The switch SHALL then be cancelled, with the old station selected at its own place again. The skipping SHALL NOT change the played stations or their order.

#### Scenario: None can be reached
- **WHEN** the user plays A, B and C, and presses Previous, and neither B nor A can be reached
- **THEN** C is selected again and plays on with no gap, and Previous leads to B, as before the press

#### Scenario: Offline
- **WHEN** C plays after A and B, the device goes offline, and the user presses Previous while C still plays from its buffer, so that C's connection is lost and B's first round fails
- **THEN** A isn't tried, C is selected again, reconnecting, and Previous leads to B

### Requirement: Nothing to go back to
When no old station plays on, as after a stop, the app SHALL skip nothing: it SHALL go on reconnecting to the station that Previous or Next leads to, as after a plain Play (playback).

#### Scenario: Previous while stopped
- **WHEN** the user plays A, B and C, stops playback, and presses Previous, and B can't be reached
- **THEN** the app keeps reconnecting to B, Previous leads to A, and Next leads to C

### Requirement: Another station that can't be reached
When the user plays a station in any other way than by Previous or Next, and the switch is cancelled because it couldn't be reached, nothing SHALL be skipped. The old station SHALL be at its own place again, and the place added for the new one SHALL be dropped. Its earlier places SHALL stay.

#### Scenario: New station that can't be reached
- **WHEN** the user plays A, then B, then D, which can't be reached
- **THEN** B plays on, Previous leads to A, and Next is disabled

#### Scenario: Played before
- **WHEN** the user plays A, then B, then plays A from its row, and A can't be reached
- **THEN** B plays on, Previous leads to A, and Next is disabled
### Requirement: Old station whose place was dropped
When the old station of a switch is selected again, and its own place was dropped since the switch began, it SHALL be put at the end of the played stations. After "Clear" it SHALL be the only one.

#### Scenario: Third station that can't be reached
- **WHEN** the user plays A, B and C, presses Previous, plays D from its row while B still connects, and D can't be reached
- **THEN** C plays on, Previous leads to B, and Next is disabled

#### Scenario: Old station's row after a third station
- **WHEN** the user plays A, B and C, presses Previous, plays D from its row while B still connects, and then plays C from its row while D still connects
- **THEN** C plays on, Previous leads to D, and Next is disabled

### Requirement: Played stations after a restart
When the app starts, the played stations SHALL be the recent ones (recent-stations), the one played longest ago first, with the last one selected and none ahead. A station the user plays before then SHALL come after them, or, when it's the last one itself, SHALL NOT be there twice in a row.

#### Scenario: Previous after a restart
- **WHEN** `Radio Bremen` played, then `Jazz Lounge`, the app restarts, and the user presses Previous
- **THEN** `Radio Bremen` plays, and Next then plays `Jazz Lounge`

#### Scenario: Played as the app starts
- **WHEN** the user plays `Night Radio` before the app has selected the last station, `Jazz Lounge`
- **THEN** Previous plays `Jazz Lounge`

#### Scenario: Last station played as the app starts
- **WHEN** `Radio Bremen` played, then `Jazz Lounge`, the app restarts, and the user plays `Jazz Lounge` from its row before the app has selected it
- **THEN** Previous plays `Radio Bremen`

### Requirement: Clearing and deleting played stations
"Clear" under "Recently played" (recent-stations) SHALL drop all the played stations but the selected one, unless the clearing can't be saved. Deleting a station that the user added (own-stations) SHALL drop it everywhere it is, and two places of one station that this brings side by side SHALL become one. When the selected station is deleted, playing the one before it SHALL NOT add that one again.

#### Scenario: Clear
- **WHEN** A and B have played, B is selected, and the user presses "Clear" under "Recently played"
- **THEN** B stays selected, and both buttons are disabled

#### Scenario: Clear that can't be saved
- **WHEN** A and B have played, and the user presses "Clear" while the device's storage is full
- **THEN** Previous still plays A

#### Scenario: Clear during a switch
- **WHEN** A plays, the user plays B, presses "Clear" while B still connects, and B can't be reached
- **THEN** A plays on, and both buttons are disabled

#### Scenario: Clear during a skip
- **WHEN** the user plays A, B and C, and presses Previous, B is skipped, and the user presses "Clear" while A still connects, and A can't be reached
- **THEN** C plays on, and both buttons are disabled

#### Scenario: Deleted station
- **WHEN** the user plays A, `Kitchen Radio` and B, and deletes `Kitchen Radio`
- **THEN** Previous plays A

#### Scenario: Selected station deleted
- **WHEN** the user plays A, B, `Kitchen Radio` and C, presses Previous, deletes `Kitchen Radio`, and plays D
- **THEN** Previous plays B, and Next is disabled

#### Scenario: Station before the deleted one
- **WHEN** the user plays A, B and `Kitchen Radio`, deletes `Kitchen Radio`, and plays B
- **THEN** Previous plays A, and Next is disabled

#### Scenario: Earlier station deleted during a switch
- **WHEN** the user plays `Kitchen Radio`, A, B and then D, deletes `Kitchen Radio` while D still connects, and D can't be reached
- **THEN** B plays on, Previous leads to A, and Next is disabled

### Requirement: Where the two buttons are
While a station is selected, Previous and Next SHALL be on either side of the play button on Now playing, on the selected station's own page, in the pane beside other screens (app-shell), and in the desktop layout's player bar. The phone layout's mini-player SHALL have only Previous. The page of a station that isn't selected SHALL have neither. No other screen, a group's page included, SHALL have a pair of its own.

#### Scenario: Page of another station
- **WHEN** `Jazz Lounge` plays, and the user opens the page of `Night Radio`
- **THEN** that page has neither button, and the player bar, the mini-player or the pane has them for `Jazz Lounge`

#### Scenario: Mini-player
- **WHEN** the app uses the phone layout, a station plays with the sleep timer running, and Browse is shown on a phone 360 px wide
- **THEN** the mini-player shows Previous, the time left and the play button, with the station's name beside them, and no Next

### Requirement: Labels of the two buttons
Each button's label SHALL name the station it leads to, by the name the app shows, also for a screen reader.

#### Scenario: Label
- **WHEN** the user has renamed A to `Glitch`, and plays A, then B
- **THEN** the label of Previous names `Glitch`, and that of Next, which is disabled, names no station

### Requirement: The screen after Previous and Next
On Now playing, the station that Previous or Next plays SHALL be shown at once, its name in the phone's top bar included. On the selected station's own page, pressing either SHALL replace the page with that station's own. That page SHALL follow each skip too, and the return to the old station, until the user opens another screen. Back SHALL go to the screen the user came from. Any other screen SHALL stay as it is.

#### Scenario: On Now playing on the phone
- **WHEN** the phone shows Now playing for B, and the user presses Previous
- **THEN** the page and the top bar name A

#### Scenario: Twice on the station's own page
- **WHEN** the user plays A, B and C, opens the page of C from Browse, and presses Previous twice, then Back
- **THEN** the page of B is shown, then that of A, and then Browse

#### Scenario: Keyboard on the station's own page
- **WHEN** the user plays D, A, B and C, opens the page of C, moves the keyboard's focus to Previous, and presses Enter twice
- **THEN** the page of B is shown, then that of A, and the focus is still on Previous

#### Scenario: Station's page during a skip
- **WHEN** the user plays A, B and C, opens the page of C from Browse, and presses Previous, and B can't be reached
- **THEN** the page of B is shown, then that of A, and Back goes to Browse

#### Scenario: Station's page when none can be reached
- **WHEN** the user plays A, B and C, and presses Previous on the page of C, and neither B nor A can be reached
- **THEN** the page of C is shown again, with the two buttons

#### Scenario: Another page opened meanwhile
- **WHEN** the user presses Previous on the page of C, and opens the page of `Night Radio` before B is skipped
- **THEN** the page of `Night Radio` stays

#### Scenario: Page opened before the press
- **WHEN** C plays after A and B, the user opens the page of B, and presses Previous in the player bar, and B can't be reached
- **THEN** the page of B stays

#### Scenario: Beside a station's Equalizer screen
- **WHEN** the Equalizer screen for B is open, the user presses Previous in the player bar, so A plays, and then moves a band
- **THEN** the screen still names B, as "Equalizer screen" (equalizer) says, B's own setting has the change, and A's setting is as it was

### Requirement: Open sheet when the station changes
A sheet that's open for a station, on its page, on Now playing or in the pane, SHALL close when another station takes that station's place there. What wasn't saved yet SHALL NOT be saved, for either station.

#### Scenario: Sheet open during a skip
- **WHEN** the user presses Previous on the page of C, opens "Name and logo" on that of B and types a name, and B is skipped
- **THEN** the page of A is shown without the sheet, and neither A nor B has the name
