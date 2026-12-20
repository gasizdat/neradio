# Spec Delta

## ADDED Requirements

### Requirement: Crossfade switch
The crossfade switch SHALL be on until the user turns it off. It SHALL set the crossfade setting of "Crossfade between stations" (playback), which says what the setting does and when a change applies.

#### Scenario: On by default
- **WHEN** the app runs for the first time
- **THEN** the crossfade switch is on

## MODIFIED Requirements

### Requirement: Settings are kept
The settings SHALL be the same after the app restarts and after it's updated to a newer version. A setting that the stored settings lack SHALL take its default.

#### Scenario: Restart
- **WHEN** the user turns the crossfade off and the app restarts
- **THEN** the crossfade switch is off, and switching stations doesn't fade

#### Scenario: Update
- **WHEN** the app is updated to a newer build over the installed one
- **THEN** the settings are as they were

### Requirement: A setting that can't be saved
Each change to a setting SHALL be saved as "Saved at each change" (user-library) says, one that can't be saved included.

#### Scenario: Disk full
- **WHEN** the user turns the crossfade off while the device's storage is full
- **THEN** the switch is on again, the crossfade still applies, and the app says that the change couldn't be saved

## REMOVED Requirements

### Requirement: Crossfade setting
**Reason**: It stated what the switch does with the crossfade off, and when a change applies, as "Crossfade between stations" (playback) does, and its "Turned off" and "Turned on again" scenarios repeated that requirement's "Crossfade off" and "Switch with no pause".
**Migration**: "Crossfade switch" replaces it, keeping the default. "Crossfade between stations" says what the switch does and when a change applies.
