# track-history Specification

## Purpose

Keeps the track titles each station reported while the user listened, and lists them on the station's page.

## Requirements

### Requirement: Titles heard are noted
Each title change (playback) SHALL add the title to the history of the station that reported it, with the time it was shown. A title that's the newest in that station's history already, and was added less than an hour ago, SHALL NOT be added again. A title that was never shown SHALL NOT be added.

#### Scenario: Two songs
- **WHEN** a station plays, and reports `Artist A - Song 1`, then `Artist B - Song 2`
- **THEN** its history holds both, each with the time it was shown

#### Scenario: Stopped and played within a song
- **WHEN** the user stops a station during `Artist A - Song 1`, and plays it again while the song is still on
- **THEN** its history holds the song once, with the time it was first shown

#### Scenario: Played right after a start
- **WHEN** the user plays a station as soon as the app shows it after a start, and its title shows before the app has read the saved history
- **THEN** its history holds the title, above those from before

#### Scenario: Same title on another day
- **WHEN** the newest title in a station's history is `Song A` from Monday, and the user plays the station on Wednesday while `Song A` is on
- **THEN** its history holds `Song A` twice, with Monday's time and with Wednesday's

#### Scenario: Station that sends no titles
- **WHEN** a station plays and reports no title, or only empty ones
- **THEN** its history stays empty

#### Scenario: Cancelled switch
- **WHEN** the user plays another station, which can't be reached, and the first one plays on
- **THEN** the other station's history is as it was

### Requirement: How much is kept
The app SHALL keep the newest 100 titles of a station, and the histories of the 50 stations that reported a title last. They SHALL be the same after the app restarts and after it's updated to a newer version. When two stations become one, their histories SHALL become one, by time. The app SHALL send them nowhere.

#### Scenario: Restart
- **WHEN** a station's history holds `Artist A - Song 1`, and the app restarts
- **THEN** its page still lists the title, with its time

#### Scenario: Station that joins the catalog
- **WHEN** a station without an ID has a history, and a later catalog has it under an ID, with another of its streams first
- **THEN** its page still lists its history, and so do later starts

#### Scenario: Two stations become one
- **WHEN** two stations without IDs each have a history, and their list then has them as one station, with both addresses
- **THEN** its page lists the titles of both, by time

#### Scenario: The 101st title
- **WHEN** a station whose history holds 100 titles reports another one
- **THEN** its history holds the new title, and no longer the oldest

#### Scenario: The 51st station
- **WHEN** 50 stations have a history, and another one reports a title
- **THEN** the history of the station that reported a title longest ago is gone

### Requirement: History of a station that's gone
When the app starts, it SHALL delete the history of a station it no longer knows: one that's in no list, isn't one of the user's own (own-stations) or a recent one (recent-stations), and isn't in the user's data, as by a group, a name or an equalizer setting. It SHALL NOT do so at a start that lists the starter list, or at which the copy of one of the user's lists can't be read, nor while it keeps unreadable data of the user's aside, their groups' or their lists'.

#### Scenario: Station of a removed list
- **WHEN** a station has a history, is in one list only, isn't the user's own or a recent one and isn't in the user's data, the user removes the list, and the app restarts
- **THEN** its history is deleted, and stays so when the user adds the list again

#### Scenario: Recent station of a removed list
- **WHEN** a station under "Recently played" has a history, the user removes its list, and the app restarts
- **THEN** its page still lists the history

#### Scenario: Catalog that can't be read at one start
- **WHEN** the stored catalog can't be read at one start, so the app lists the starter list until it has downloaded the catalog again
- **THEN** the pages of the catalog's stations show their histories once it has

#### Scenario: List that can't be read at one start
- **WHEN** the copy of a list can't be read at one start, and can at the next
- **THEN** the pages of the list's stations still show their histories

#### Scenario: Lists' index damaged
- **WHEN** the index of the user's lists is damaged, the app starts without them and keeps it aside, and the user adds the lists again some starts later
- **THEN** the pages of the lists' stations still show their histories

### Requirement: History of a deleted station
Deleting a station that the user added by its address (own-stations) SHALL delete its history at once. While the saved history can't be opened, as "History that can't be saved or read" says, only the titles noted since the app started SHALL go: the saved ones stay in the file, and show again after a restart if the user has added the address again by then.

#### Scenario: Deleted and added again
- **WHEN** a station the user added by its address has a history, and the user deletes it and adds its address again
- **THEN** its page lists no history, also after a restart

#### Scenario: Deleted while the saved history can't be opened
- **WHEN** another program held the history file open as the app started, and the user deletes a station that they added and that has a saved history, adds its address again, and the app restarts
- **THEN** its page lists the saved titles again, and "Clear" deletes them

### Requirement: History that can't be saved or read
When a title can't be saved, the app SHALL go on noting titles, and SHALL say nothing, as the user changed nothing. When the app can't read the saved history, or it's from a newer version of the app, the app SHALL start with an empty one and keep the saved one aside. When the file can't be opened, the app SHALL NOT write over it until it restarts.

#### Scenario: Storage is full
- **WHEN** a station reports a title while the device's storage is full
- **THEN** its page lists the title, and the app shows no message

#### Scenario: Damaged file
- **WHEN** the app starts, and its saved history is damaged or from a newer version of the app
- **THEN** the app starts as usual, with no history, and the file is still kept, under another name

#### Scenario: File held by another program
- **WHEN** another program holds the history file open as the app starts, and a station then reports a title
- **THEN** the page lists the title, and the saved history is back at the next start

### Requirement: Heard on this station
A station's page, and Now playing for the selected station, SHALL list the station's history under "Heard on this station", newest first, each title with its time, and with its date when that isn't today. It SHALL show the newest 10, and a button that shows them all when there are more. Without a history, the section SHALL NOT be shown. A new title SHALL show at once.

#### Scenario: Heard today and yesterday
- **WHEN** a station's history holds one title from today and one from yesterday, and the user opens its page
- **THEN** the page lists today's title with its time, then yesterday's with its date and time

#### Scenario: Title changes while the page is shown
- **WHEN** Now playing is shown, and the station reports a new title
- **THEN** the title is at the top of the list

#### Scenario: More than ten
- **WHEN** a station's history holds 30 titles, and the user presses the button that shows them all
- **THEN** the page lists all 30

#### Scenario: Station never heard
- **WHEN** the user opens the page of a station that has no history
- **THEN** the page has no "Heard on this station"

### Requirement: Clearing a station's history
"Clear" by "Heard on this station" SHALL delete that station's history, and no other station's. The title that's on SHALL NOT come back until the station reports another one, or the user plays the station again. Clearing SHALL be a change that "Saved at each change" (user-library) covers, one that can't be saved included.

#### Scenario: Clear
- **WHEN** the user presses "Clear" on the page of a station
- **THEN** the section goes, and other stations keep their histories

#### Scenario: Clear that can't be saved
- **WHEN** the user presses "Clear" while the device's storage is full
- **THEN** the page still lists the history, and the app says that the change couldn't be saved

#### Scenario: Clear while the saved history can't be opened
- **WHEN** another program held the history file open as the app started, a station then reported a title, and the user presses "Clear" on its page
- **THEN** the page still lists the title, and the app says that the change couldn't be saved
