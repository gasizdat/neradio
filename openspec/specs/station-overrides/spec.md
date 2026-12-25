# station-overrides Specification

## Purpose
Lets the user give a station their own name and logo, shown wherever the station is, kept across list updates, and reset back to the list's.

## Requirements

### Requirement: The user's name for a station
The user SHALL be able to give any station the app knows a name of their own. The name SHALL be kept trimmed. A name that's empty after trimming SHALL reset the station's name, as "Resetting" says. The station's name from its list SHALL be kept beside the user's.

#### Scenario: Rename a station
- **WHEN** the user renames `SomaFM Groove Salad Classic` to ` Morning ambient `
- **THEN** the station's name is `Morning ambient`
- **AND** its name from the list is still `SomaFM Groove Salad Classic`

#### Scenario: Station in no group
- **WHEN** the user renames a station that's in none of their groups
- **THEN** the station takes the user's name

#### Scenario: Empty name
- **WHEN** the user renames a renamed station to an empty name
- **THEN** the station has its list's name again

### Requirement: The user's logo for a station
The user SHALL be able to give any station the app knows either a picture of their own or the initials tile as its logo, in place of the list's logo.

#### Scenario: Picture for a station
- **WHEN** the user gives a station a picture
- **THEN** the station shows that picture as its logo

#### Scenario: Initials tile in place of the list's logo
- **WHEN** a station's list gives it a logo, and the user chooses the initials tile
- **THEN** the station shows the initials tile, not the list's logo

### Requirement: The user's name and logo show everywhere
Where a station has the user's name or logo, the app SHALL show it in place of the list's: in Browse, Now playing, the player bar, and the system media controls on Windows and Android, which show no logo when it's the initials tile. A change SHALL show at once, also on the station that's playing. The initials tile SHALL take its letters from the name the app shows. On Android, a change to the selected station's name or logo SHALL NOT bring back a media notification that the user dismissed.

#### Scenario: Renamed station in Browse
- **WHEN** a station named `SomaFM n5MD` in its list is renamed `Glitch`
- **THEN** its row in Browse shows `Glitch`, and not `SomaFM n5MD`

#### Scenario: Renamed station playing
- **WHEN** the user plays a station they renamed `Glitch`
- **THEN** Now playing, the player bar and the system media controls name it `Glitch`

#### Scenario: User's picture in the media controls
- **WHEN** the user plays a station they gave a picture
- **THEN** the system media controls show that picture

#### Scenario: Renamed while playing
- **WHEN** a station plays, and the user renames it `Glitch`
- **THEN** Now playing, the player bar and the system media controls name it `Glitch` at once, without waiting for the next track title

#### Scenario: Initials of the user's name
- **WHEN** a station renamed `Night Owl` has no logo
- **THEN** its initials tile shows `NO`

#### Scenario: Dismissed notification stays dismissed
- **WHEN** the selected station is stopped on Android, the user swiped its notification away, and then renames the station or gives it a picture
- **THEN** no notification comes back

#### Scenario: Picture changed while playing
- **WHEN** a station plays on Android, and the user gives it another picture
- **THEN** the notification shows the new picture, and is posted once for the change

### Requirement: The user's changes are marked
The user SHALL be able to tell a station whose name or logo they changed. Its rows in Browse, on a group's page and under "Recently played" (recent-stations) SHALL carry an `Edited` tag. The station page, and so Now playing, SHALL show its `Renamed` and `Your logo` notes (station-page). Elsewhere, as on the player bar and in the system media controls, there's no mark.

#### Scenario: Renamed station's row
- **WHEN** the user renamed a station `Glitch`
- **THEN** its row in Browse shows `Glitch` with an `Edited` tag

#### Scenario: Station with the user's logo only
- **WHEN** the user gave a station the initials tile, and kept its name
- **THEN** its row in Browse carries an `Edited` tag

#### Scenario: Station the user didn't change
- **WHEN** a station has neither the user's name nor the user's logo
- **THEN** its row in Browse carries no `Edited` tag

#### Scenario: Renamed station on Now playing
- **WHEN** the user plays a station named `SomaFM n5MD` in its list, which they renamed `Glitch`
- **THEN** Now playing shows `Glitch`, a `Renamed` tag and `Original name: SomaFM n5MD`

#### Scenario: Renamed station on its page
- **WHEN** the user opens the page of a station they renamed `Glitch`
- **THEN** the page shows a `Renamed` tag, with the list's name

#### Scenario: Reset removes the mark
- **WHEN** the user resets both the name and the logo of an edited station
- **THEN** its row in Browse carries no `Edited` tag, and neither its page nor Now playing shows a note

### Requirement: Resetting
The user SHALL be able to reset a station's name and its logo, each on its own. A reset SHALL show the list's current value again.

#### Scenario: Reset the name only
- **WHEN** a station has the user's name and the user's picture, and the user resets its name
- **THEN** the station shows its list's name and still shows the user's picture

#### Scenario: Reset the logo
- **WHEN** the user resets the logo of a station whose list gives it a logo
- **THEN** the station shows the list's logo again

### Requirement: Overrides survive list updates
The user's name and logo SHALL be kept by the station's identity (station-lists). A list that changes the station's name, logo or streams, or gives it an ID, SHALL NOT change them.

#### Scenario: List renames the station
- **WHEN** the user renamed a station `Glitch`, and its list later names it `SomaFM n5MD (32k)`
- **THEN** the station is still shown as `Glitch`
- **AND** after a reset its name is `SomaFM n5MD (32k)`

#### Scenario: Station gains an ID
- **WHEN** a station without an ID is renamed, and a list entry with an ID matches it by stream URL
- **THEN** the station keeps the user's name
