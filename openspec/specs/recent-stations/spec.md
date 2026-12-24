# recent-stations Specification

## Purpose

Remembers the stations that played most recently, selects the last one when the app starts, and lets the user find the others again and clear them.

## Requirements

### Requirement: Recently played stations
The app SHALL keep the stations that played most recently, the latest first, each once, and at most 20. A station SHALL count once its audio plays. When a 21st station plays, the one that played longest ago SHALL be dropped.

#### Scenario: Two stations
- **WHEN** the user plays `Jazz Lounge`, then `Radio Bremen`, and both are heard
- **THEN** the recent stations are `Radio Bremen`, then `Jazz Lounge`

#### Scenario: Played again
- **WHEN** the recent stations are `Radio Bremen`, then `Jazz Lounge`, and the user plays `Jazz Lounge` again
- **THEN** they are `Jazz Lounge`, then `Radio Bremen`

#### Scenario: Station that can't be reached
- **WHEN** `Jazz Lounge` plays, and the user plays a station that can't be reached
- **THEN** the switch is cancelled, and `Jazz Lounge` is still the first recent station, without the other one after it

#### Scenario: One station too many
- **WHEN** 20 stations are kept, and another one plays
- **THEN** the new one is first, and the one that played longest ago is no longer kept

### Requirement: Recent stations are kept
The recent stations and their order SHALL be the same after the app restarts and after it's updated to a newer version, also those that no list holds any more. A recent station that can't be saved, such as on a full disk, SHALL be left out without a message, and playback SHALL go on.

#### Scenario: Restart
- **WHEN** `Radio Bremen` played, then `Jazz Lounge`, and the app restarts
- **THEN** the recent stations are `Jazz Lounge`, then `Radio Bremen`

#### Scenario: Station's list removed
- **WHEN** a recent station came from a list the user added, the user removes that list, and the app restarts
- **THEN** the station is still a recent one, and it plays

#### Scenario: Disk full
- **WHEN** the user plays a station while the device's storage is full
- **THEN** the station plays, the recent stations are as they were, and the app shows no message

### Requirement: Being recent keeps no station in Browse
Browse SHALL NOT list a station only because it played recently. "Stations the user's data refers to" (user-library) SHALL NOT count recent stations among the ones Browse lists after the lists' stations.

#### Scenario: Recent station of a removed list
- **WHEN** the user removes a list whose station played recently, and the station is in no group and has no name or logo of the user's
- **THEN** Browse no longer lists the station, and "Recently played" still does

### Requirement: The last station is selected at start
When the app starts, the first recent station SHALL be the selected station, stopped, once the app has read the user's stored data. The app SHALL NOT connect to it or play it until the user does. A station the user plays before then SHALL stay selected. With no recent station, none SHALL be selected.

#### Scenario: One press after a restart
- **WHEN** `Jazz Lounge` played last, the app restarts, and the user presses the player bar's play button
- **THEN** the player bar showed `Jazz Lounge` as stopped, and it plays

#### Scenario: No sound at start
- **WHEN** a station was playing when the app was closed, and the app starts again
- **THEN** the station is selected and stopped, and the app makes no connection to its stream

#### Scenario: Headset button after a start
- **WHEN** neradio was the last app to play audio since the Android device was turned on, it has started again with `Jazz Lounge` selected, and the user presses a headset's play button
- **THEN** `Jazz Lounge` plays

#### Scenario: Media key after a start
- **WHEN** the app has started on Windows with `Jazz Lounge` selected, no other app has media controls, and the user presses the keyboard's play/pause media key
- **THEN** `Jazz Lounge` plays

#### Scenario: Logo that didn't load at start
- **WHEN** the app starts offline with a last station whose list gives it a logo, the device connects, and the user plays the station
- **THEN** the system media controls show the logo

#### Scenario: No notification at start
- **WHEN** the app starts on Android with a last station
- **THEN** no media notification is shown until the station plays

#### Scenario: First run
- **WHEN** the app starts and no station has ever played
- **THEN** no station is selected

### Requirement: Recently played on the Groups screen
Under the groups, the Groups screen SHALL list the recent stations in their order under the heading "Recently played", each with its logo, the name the app shows, its genres and country, a star and a play button. Choosing a station SHALL open its page. With no recent station, the screen SHALL show neither the heading nor the list. The list SHALL NOT be a group: it can't be renamed, exported or added to.

#### Scenario: Play a recent station
- **WHEN** the user opens Groups and presses the play button of `Radio Bremen` under "Recently played"
- **THEN** `Radio Bremen` plays, and moves to the top of the list once it's heard

#### Scenario: Renamed station
- **WHEN** the user has renamed a recent station `Glitch`
- **THEN** "Recently played" lists it as `Glitch`

#### Scenario: Nothing played yet
- **WHEN** the user opens Groups on the app's first run
- **THEN** it shows no "Recently played"

#### Scenario: Not offered as a group
- **WHEN** stations have played, and the user opens "Add to group" on a station's page
- **THEN** it doesn't offer "Recently played"

### Requirement: Clearing the recent stations
"Recently played" SHALL have a "Clear" button that empties it. The selected station SHALL stay selected, and play on if it plays. It SHALL be recent again the next time the user plays it. Clearing SHALL be a change that "Saved at each change" (user-library) covers, one that can't be saved included.

#### Scenario: Clear
- **WHEN** the user presses "Clear" while no station plays, and the app restarts
- **THEN** no station is selected, and Groups shows no "Recently played"

#### Scenario: Clear while a station plays
- **WHEN** `Jazz Lounge` plays, the user presses "Clear", and its track title then changes
- **THEN** `Jazz Lounge` plays on, and no station is listed as recent

#### Scenario: Clear, then a cancelled switch
- **WHEN** `Jazz Lounge` plays, the user presses "Clear", and then plays a station that can't be reached
- **THEN** `Jazz Lounge` plays on, and no station is listed as recent

#### Scenario: Clear, then a call
- **WHEN** `Jazz Lounge` plays on Android, the user presses "Clear", and a phone call comes and ends
- **THEN** `Jazz Lounge` plays again, and no station is listed as recent

#### Scenario: Clear that can't be saved
- **WHEN** the user presses "Clear" while the device's storage is full
- **THEN** the list is as it was, and the app says that the change couldn't be saved
