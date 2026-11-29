# Spec Delta

## MODIFIED Requirements

### Requirement: The user's name and logo show everywhere
Where a station has the user's name or logo, the app SHALL show it in place of the list's: in Browse, Now playing, the player bar, and the system media controls on Windows and Android. A change SHALL show at once, also on the station that's playing. The initials tile SHALL take its letters from the name the app shows. On Android, a change to the selected station's name or logo SHALL NOT bring back a media notification that the user dismissed.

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
Where the app shows a station with the user's name or logo, the user SHALL be able to tell that they changed it. Its row in Browse SHALL carry an `Edited` tag. Now playing SHALL show a renamed station's name from its list under the user's name, as `Original name: <name>`. The station page SHALL show its `Renamed` and `Your logo` notes (station-page). The system media controls carry no mark.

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
- **THEN** Now playing shows `Glitch`, and under it `Original name: SomaFM n5MD`

#### Scenario: Renamed station on its page
- **WHEN** the user opens the page of a station they renamed `Glitch`
- **THEN** the page shows a `Renamed` tag, with the list's name

#### Scenario: Reset removes the mark
- **WHEN** the user resets both the name and the logo of an edited station
- **THEN** its row in Browse carries no `Edited` tag, Now playing shows no original name, and its page shows neither note
