# station-page Specification

## Purpose
Defines a station's own page: how it's opened, what it shows about the station, how the user renames the station and changes its logo, and how they put it in their groups and take it out.

## Requirements

### Requirement: Opening a station's page
Tapping a station's row in Browse or on a group's page, outside its buttons, SHALL open the station's page.

#### Scenario: From Browse
- **WHEN** the user taps the row of `Jazz Lounge` in Browse, away from its star and play buttons
- **THEN** the page of `Jazz Lounge` opens

#### Scenario: Logo opens the page
- **WHEN** the user taps the logo on the row of `Jazz Lounge`, in Browse or on a group's page
- **THEN** the page of `Jazz Lounge` opens

#### Scenario: Buttons don't open the page
- **WHEN** the user presses the play button on a station's row
- **THEN** the station plays, and its page doesn't open

### Requirement: What the station page shows
The station page SHALL show the station's logo, large; the name the app shows; the star, a large play button, the sleep timer button (now-playing) and a "Name and logo" button; and the genres, country, language and bitrate its list gives it, each only where it has them. While the station is the selected one, the page SHALL also show its status, track title, buffered audio and "Equalizer" button, as Now playing does (now-playing). For any other station it SHALL show none of these four.

#### Scenario: Station with every detail
- **WHEN** the user opens the page of a station with genres, a country, a language and a bitrate in its list
- **THEN** the page shows its logo, name, star, play button, sleep timer button and "Name and logo", and each of those details

#### Scenario: Station with only a name
- **WHEN** the user opens the page of a station that has no genres, country, language or bitrate
- **THEN** the page shows no empty details

#### Scenario: Play from the page
- **WHEN** nothing plays and the user presses the play button on a station's page
- **THEN** the station plays, and the button now stops it

#### Scenario: Page of a station that isn't playing
- **WHEN** `Jazz Lounge` plays with the title `Song A`, and the user opens the page of `Night Radio`
- **THEN** the page shows no status and no track title, and its play button plays `Night Radio`

#### Scenario: Page of the playing station
- **WHEN** `Jazz Lounge` plays with the title `Song A`, and the user opens its page
- **THEN** the page shows that it plays, and `Song A`

### Requirement: Renamed and Your logo notes
For a station with the user's name, the page SHALL show a `Renamed` tag, `Original name: <name>` with the name from its list, and a "Reset name" button. For a station with the user's logo, it SHALL show a `Your logo` tag and a "Reset logo" button. Each reset SHALL work as "Resetting" (station-overrides) says, and its note SHALL go.

#### Scenario: Renamed station
- **WHEN** the user opens the page of a station named `SomaFM n5MD` in its list, which they renamed `Glitch`
- **THEN** the page shows `Glitch`, a `Renamed` tag, `Original name: SomaFM n5MD` and "Reset name"

#### Scenario: Reset name from the page
- **WHEN** the user presses "Reset name" on the page of a station renamed `Glitch`
- **THEN** the page shows the list's name, `SomaFM n5MD`, and no `Renamed` note

#### Scenario: Reset logo from the page
- **WHEN** a station has the user's picture, and the user presses "Reset logo" on its page
- **THEN** the page shows the list's logo, and no `Your logo` note

#### Scenario: Station the user didn't change
- **WHEN** the user opens the page of a station with neither the user's name nor the user's logo
- **THEN** the page shows neither note

### Requirement: Own equalizer tag
For a station with a setting of its own on the equalizer (equalizer), the page SHALL show a tag with the equalizer's icon, the setting's preset or Custom, and a × button, whether or not the station is the selected one. The × SHALL remove the station's own setting, so that it plays with the global setting, and the tag SHALL go. A station with no setting of its own SHALL show no such tag.

#### Scenario: Station with its own equalizer
- **WHEN** `SomaFM n5MD` has its own Jazz setting and isn't playing, and the user opens its page
- **THEN** the page shows a tag that says Jazz, with the equalizer's icon and a × button

#### Scenario: Remove the equalizer from the page
- **WHEN** `SomaFM n5MD` plays with its own Jazz setting, the global setting is Rock, and the user presses the × on its equalizer tag
- **THEN** it plays with Rock, has no setting of its own, and the page shows no equalizer tag

### Requirement: Name and logo sheet
"Name and logo" SHALL open a sheet with the station's name field, empty unless the user named it, with the list's name as its placeholder. It SHALL let the user choose a picture, the initials tile, or, when the list gives the station a logo, the station's own logo, and preview the result. Save SHALL apply both or, when they can't be saved, neither. Cancel SHALL change nothing. "Reset to the original" SHALL clear both choices, and is shown once one of them differs from the list's.

#### Scenario: Rename from the sheet
- **WHEN** the user types `Glitch` in the sheet of `SomaFM n5MD` and presses Save
- **THEN** the station is named `Glitch` everywhere the app shows it

#### Scenario: Empty name resets
- **WHEN** the user clears the name field of a renamed station and presses Save
- **THEN** the station has its list's name again

#### Scenario: Picture from the sheet
- **WHEN** the user chooses a picture in the sheet and presses Save
- **THEN** the station shows that picture as its logo

#### Scenario: Initials from the sheet
- **WHEN** a station's list gives it a logo, and the user chooses Initials in the sheet and presses Save
- **THEN** the station shows the initials tile

#### Scenario: Cancel
- **WHEN** the user types a name and chooses a picture in the sheet, and presses Cancel
- **THEN** the station's name and logo are as before, and the picture isn't kept

#### Scenario: Reset to the original
- **WHEN** a station has the user's name and picture, and the user presses "Reset to the original" in its sheet and then Save
- **THEN** the station shows its list's name and logo

#### Scenario: Save that can't be saved
- **WHEN** the user types `Glitch` and chooses a picture in the sheet, and presses Save while the device's storage is full
- **THEN** the station keeps both its name and its logo, the app says that the change couldn't be saved, and the sheet stays open with `Glitch` and the picture

### Requirement: Groups on the station page
The station page SHALL list the groups that contain the station, as "The groups that contain a station" (groups) says, each with a button that removes the station from that group. An "Add to group" button SHALL open the "Add to group" sheet for the station. With no group containing it, the button SHALL read "Add to a group".

#### Scenario: Station in two groups
- **WHEN** the user opens the page of a station that's in Favorites and in `Night drive`
- **THEN** the page lists Favorites, then `Night drive`, each with a remove button

#### Scenario: Remove from a group
- **WHEN** the user presses the remove button by `Night drive` on a station's page
- **THEN** `Night drive` no longer holds the station, and the page no longer lists it

#### Scenario: Station in no group
- **WHEN** the user opens the page of a station that's in no group
- **THEN** the page lists no group, and offers "Add to a group"

### Requirement: Add to group sheet
The "Add to group" sheet SHALL list every group, in their order, each with its logo, its name, how many stations it holds, and a checkbox that's ticked while the group holds the station. Ticking a box SHALL add the station to that group, at its end; clearing it SHALL remove the station. A field and a "Create and add" button SHALL create a group with the typed name and add the station to it.

#### Scenario: Tick a group
- **WHEN** the user ticks `Night drive` in the sheet for station A
- **THEN** `Night drive` holds A, at its end

#### Scenario: Clear a group
- **WHEN** the user clears Favorites in the sheet for station A, which Favorites holds
- **THEN** Favorites no longer holds A

#### Scenario: Create and add
- **WHEN** the user types `Night drive` in the sheet for station A and presses "Create and add"
- **THEN** a group `Night drive` comes after the other groups, holds A, and is listed ticked in the sheet

#### Scenario: No name typed
- **WHEN** the user presses "Create and add" with the field empty or holding only spaces
- **THEN** no group is created, and the app asks for a name

#### Scenario: Create and add that can't be saved
- **WHEN** the user presses "Create and add" for `Night drive` while the device's storage is full
- **THEN** no group is created, and the app says that the change couldn't be saved

### Requirement: No longer in a list note
The page of a station that's in no list any more, and that the user didn't add by its address (own-stations), SHALL say that the station is in none of the station lists any more, and, when the station is in a group, that it stays in its groups. The station SHALL still play, and stay in its groups. The page of a station that is in a list, or that the user added by its address, SHALL NOT show the note.

#### Scenario: Station left the catalog
- **WHEN** a station in Favorites that the user didn't add by its address is no longer in the catalog, nor in another list, and the user opens its page
- **THEN** the page says that it's in none of the station lists any more, and its play button still plays it

#### Scenario: Station of a removed list
- **WHEN** the user removed a list, and opens the page of one of its stations that's in Favorites, in no other list, and not added by its address
- **THEN** the page says that it's in none of the station lists any more, and that it stays in its groups

#### Scenario: Renamed station of a removed list, in no group
- **WHEN** the user removed a list, and opens the page of one of its stations that they renamed, and that's in no other list, in no group, and not added by its address
- **THEN** the page says that it's in none of the station lists any more, and doesn't mention groups

#### Scenario: Station in the catalog
- **WHEN** the user opens the page of a station that's in the catalog
- **THEN** the page doesn't show the note

#### Scenario: Station in a list the user added
- **WHEN** the user opens the page of a station that's in a list they added, and not in the catalog
- **THEN** the page doesn't show the note

#### Scenario: Station the user added by its address
- **WHEN** the user opens the page of a station they added by its address, which no list has
- **THEN** the page doesn't show the note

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
