# Spec Delta

## MODIFIED Requirements

### Requirement: Desktop layout
The desktop layout SHALL have a side bar with a link to each screen, and a player bar along the bottom of the window that's shown on every screen. The side bar SHALL link to Browse, Now playing, Groups and Settings, and under them list the user's groups, in their order, each with its logo and linking to its page. The station page and a group's page SHALL have a Back link to the screen the user came from.

#### Scenario: Side bar
- **WHEN** the app uses the desktop layout
- **THEN** the side bar links to Browse, Now playing, Groups and Settings, and marks the screen that's shown

#### Scenario: Player bar on every screen
- **WHEN** the app uses the desktop layout and the user moves between Browse and Now playing
- **THEN** the player bar is shown on both

#### Scenario: Groups in the side bar
- **WHEN** the app uses the desktop layout and the user has Favorites and `Night drive`
- **THEN** the side bar lists Favorites, then `Night drive`, and choosing `Night drive` opens its page, marked in the side bar

#### Scenario: Back from a station page
- **WHEN** the app uses the desktop layout, and the user opened a station's page from a group's page and follows its Back link
- **THEN** the group's page is shown

## REMOVED Requirements

### Requirement: Phone layout
**Reason**: The tab bar was hidden while Browse was the only tab screen, and its "Only one tab screen" scenario pinned that. Groups and Settings are tab screens now, so the bar always shows, and the station page and a group's page need Back too.
**Migration**: Replaced by "Phone layout with tabs", which keeps the top bar, the mini-player and Back from Now playing, with their scenarios.

## ADDED Requirements

### Requirement: Phone layout with tabs
The phone layout SHALL have a top bar with the screen's title, and a mini-player above the bottom of the screen on every screen except Now playing, which has the player's controls itself. Tabs at the bottom SHALL link to Browse, Groups and Settings. Tapping the mini-player SHALL open Now playing. Now playing, the station page and a group's page SHALL have a Back button in the top bar, to the screen the user came from, and the station's or group's name as the top bar's title.

#### Scenario: Tab bar
- **WHEN** the app uses the phone layout and shows Browse
- **THEN** the tab bar links to Browse, Groups and Settings, and marks Browse

#### Scenario: Mini-player opens Now playing
- **WHEN** a station is selected and the user taps the mini-player
- **THEN** Now playing opens, without a mini-player, and with a Back button in the top bar

#### Scenario: Back from Now playing
- **WHEN** the user opened Now playing from Browse and taps Back
- **THEN** Browse is shown, with its search, filter and scroll position as the user left them

#### Scenario: Station page on the phone
- **WHEN** the app uses the phone layout and the user opens the page of `Jazz Lounge` from Browse
- **THEN** the top bar's title is `Jazz Lounge`, with a Back button, and the tab bar marks Browse

#### Scenario: Back from a station page
- **WHEN** the user opened a station's page from Browse and taps Back, in the top bar or with Android's Back button
- **THEN** Browse is shown, with its search, filter and scroll position as the user left them

### Requirement: Short messages
After a change the user made that needs a word, such as one that couldn't be saved or a deleted group, the app SHALL show a short message over the screen, without blocking it, for a few seconds.

#### Scenario: Change that couldn't be saved
- **WHEN** a change the user made can't be saved
- **THEN** the app shows a message that the change couldn't be saved, and the message goes after a few seconds
