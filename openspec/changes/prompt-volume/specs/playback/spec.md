## MODIFIED Requirements

### Requirement: Short prompts from other apps
On Android, while another app plays a short prompt, such as a navigation instruction, the app SHALL lower its volume to the level chosen under "Music under prompts" (settings), and restore it after the prompt. A prompt SHALL keep the level it started with until it ends. On Windows nothing is required.

#### Scenario: Navigation prompt
- **WHEN** a navigation app speaks an instruction while a station plays on Android
- **THEN** the station's volume drops during the instruction and comes back after it

#### Scenario: Lowered to the level chosen
- **WHEN** "Music under prompts" is Half, and a navigation app speaks an instruction while a station plays on Android
- **THEN** the station plays at half its volume during the instruction, and at its full volume after it

#### Scenario: Silent under prompts
- **WHEN** "Music under prompts" is Silent, and a navigation app speaks an instruction while a station plays on Android
- **THEN** the station can't be heard during the instruction, keeps playing, and is heard again after it

#### Scenario: Not lowered
- **WHEN** "Music under prompts" is Not lowered, and a navigation app speaks an instruction while a station plays on Android
- **THEN** the station's volume stays as it was
