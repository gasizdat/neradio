## ADDED Requirements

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
