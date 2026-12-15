## ADDED Requirements

### Requirement: Equalizer row
Settings SHALL have an "Equalizer" row that opens the Equalizer screen (equalizer), and says the global setting's preset, or that its bands are the user's own. The equalizer's global setting, the user's presets and the stations' own settings SHALL be settings under "Settings are kept", "Unreadable settings" and "A setting that can't be saved".

#### Scenario: Open the equalizer
- **WHEN** the global setting is Rock, and the user presses "Equalizer" in Settings
- **THEN** the Equalizer screen opens, and the row said Rock

#### Scenario: Equalizer kept across a restart
- **WHEN** the user saves a preset, gives a station its own setting, and the app restarts
- **THEN** the preset is listed, and the station plays with its own setting

#### Scenario: Equalizer change that can't be saved
- **WHEN** the user chooses Bass while the device's storage is full
- **THEN** the equalizer goes back to what it was, and the app says that the change couldn't be saved

#### Scenario: Damaged equalizer settings
- **WHEN** the stored settings aren't something the app can read
- **THEN** the equalizer is Flat, no station has its own setting, and the user's groups are as they were
