# settings Specification

## Purpose
Defines the Settings screen, the settings it holds, and how they're kept across restarts and updates of the app.

## Requirements

### Requirement: Settings screen
The app SHALL have a Settings screen. It SHALL have a switch for the crossfade between stations, which says that the station playing fades into the next one over 2 seconds. It SHALL have a "Station lists" row that opens the Station lists screen (list-sources), and says how many lists the user has added.

#### Scenario: Open Settings
- **WHEN** the user opens Settings
- **THEN** it shows the crossfade switch and what it does

#### Scenario: Open Station lists
- **WHEN** the user has added 2 lists, and presses "Station lists" in Settings
- **THEN** the Station lists screen opens, and the row said that 2 lists are added

### Requirement: Crossfade setting
The crossfade switch SHALL be on until the user turns it off. While it's off, playing a station while another is audible SHALL keep the old one playing until the new one is ready, and then stop it at once as the new one starts, with no crossfade (playback). A change SHALL apply from the next switch between stations; a crossfade under way SHALL finish as it started.

#### Scenario: On by default
- **WHEN** the app runs for the first time
- **THEN** the crossfade switch is on

#### Scenario: Turned off
- **WHEN** the user turns the crossfade switch off, and then plays another station while one plays
- **THEN** the first station plays until the second one is ready, then falls silent at once as the second one starts, with no fade

#### Scenario: Turned on again
- **WHEN** the user turns the crossfade switch off and on again, and then plays another station while one plays
- **THEN** the two crossfade

### Requirement: Settings are kept
The settings SHALL be kept as soon as they're changed, and SHALL be the same after the app restarts and after it's updated to a newer version. A setting that the stored settings lack SHALL take its default.

#### Scenario: Restart
- **WHEN** the user turns the crossfade off and the app restarts
- **THEN** the crossfade switch is off, and switching stations doesn't fade

#### Scenario: Update
- **WHEN** the app is updated to a newer build over the installed one
- **THEN** the settings are as they were

### Requirement: Unreadable settings
When the app can't read the stored settings, it SHALL use the default of each setting, and SHALL replace the stored settings at the user's next change. The user's groups, names and logos SHALL NOT be affected.

#### Scenario: Damaged settings
- **WHEN** the stored settings aren't something the app can read
- **THEN** the crossfade switch is on, and the user's groups are as they were

### Requirement: A setting that can't be saved
When a changed setting can't be saved, it SHALL go back to what it was, and the app SHALL say that the change couldn't be saved.

#### Scenario: Disk full
- **WHEN** the user turns the crossfade off while the device's storage is full
- **THEN** the switch is on again, the crossfade still applies, and the app says that the change couldn't be saved

### Requirement: Catalog credit
Settings SHALL say that the station catalog comes from IPRD, the International Public Radio Directory, under the MIT license, and SHALL link to the catalog repository, `https://github.com/gasizdat/neradio-catalog`. The link SHALL open in the system's browser.

#### Scenario: Credit shown
- **WHEN** the user opens Settings
- **THEN** it says that the stations come from IPRD under the MIT license, with a link to the catalog repository

#### Scenario: Link opens the browser
- **WHEN** the user taps the catalog repository's link
- **THEN** the system's browser opens `https://github.com/gasizdat/neradio-catalog`, and the app stays where it was

### Requirement: Equalizer row
Settings SHALL have an "Equalizer" row that opens the Equalizer screen (equalizer) on the global setting, and says the global setting's preset, or Custom, and, when any station has a setting of its own, how many do. The equalizer's global setting and the user's presets SHALL be settings under "Settings are kept", "Unreadable settings" and "A setting that can't be saved".

#### Scenario: Open the equalizer
- **WHEN** the global setting is Rock, and the user presses "Equalizer" in Settings
- **THEN** the Equalizer screen opens, and the row said Rock

#### Scenario: Stations with their own setting in the row
- **WHEN** the global setting is Flat, and one station has a setting of its own
- **THEN** the row says `Flat · 1 station has its own`

#### Scenario: Equalizer kept across a restart
- **WHEN** the user saves a preset, chooses Rock as the global setting, and the app restarts
- **THEN** the preset is listed, and the global setting is Rock

#### Scenario: Equalizer change that can't be saved
- **WHEN** the user chooses Bass while the device's storage is full
- **THEN** the equalizer goes back to what it was, and the app says that the change couldn't be saved

#### Scenario: Damaged equalizer settings
- **WHEN** the stored settings aren't something the app can read
- **THEN** the global setting is Flat, and the user's groups and stations' own equalizer settings are as they were

### Requirement: Music under prompts
On Android, Settings SHALL have "Music under prompts", which says how far the station is lowered while another app plays a short prompt (playback), with four choices, the chosen one marked: Not lowered, Half, A fifth and Silent. A fifth SHALL be chosen until the user chooses another. A choice SHALL apply from the next prompt. It SHALL be a setting under "Settings are kept", "Unreadable settings" and "A setting that can't be saved". On Windows, Settings SHALL NOT show it.

#### Scenario: A fifth by default
- **WHEN** the user opens Settings on Android for the first time
- **THEN** "Music under prompts" shows its four choices, and A fifth is marked

#### Scenario: Choose Half
- **WHEN** the user chooses Half, and a navigation app then speaks an instruction while a station plays
- **THEN** Half is marked, and the station plays at half its volume during the instruction

#### Scenario: Kept across a restart
- **WHEN** the user chooses Silent, and the app restarts
- **THEN** Silent is marked

#### Scenario: Choice that can't be saved
- **WHEN** the user chooses Silent while the device's storage is full
- **THEN** A fifth is marked again, a prompt still lowers the station to a fifth, and the app says that the change couldn't be saved

#### Scenario: Damaged settings
- **WHEN** the stored settings aren't something the app can read
- **THEN** A fifth is marked

#### Scenario: Not on Windows
- **WHEN** the user opens Settings on Windows
- **THEN** it doesn't show "Music under prompts"
