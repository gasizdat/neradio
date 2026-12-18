## ADDED Requirements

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
