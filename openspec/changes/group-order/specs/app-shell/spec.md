## MODIFIED Requirements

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
