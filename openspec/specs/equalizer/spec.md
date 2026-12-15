# equalizer Specification

## Purpose

A built-in 10-band equalizer that the app applies to the station that plays, with presets built in
and the user's own, a global setting and a setting of a station's own.

## Requirements

### Requirement: Ten bands
The equalizer SHALL have 10 bands, centered at 31, 62, 125, 250, 500 Hz and 1, 2, 4, 8, 16 kHz. Each band's gain SHALL go from −12 dB to +12 dB in steps of 1 dB. A change SHALL be heard while the station plays, within a second, with no silence and no restart of the station. A band at or above half the stream's sample rate SHALL have no effect on that stream.

#### Scenario: Cut the low bands while playing
- **WHEN** a station plays, and the user sets the 31, 62 and 125 Hz bands to −12 dB
- **THEN** the low frequencies are cut within a second, and the station plays on without silence

#### Scenario: Low sample rate
- **WHEN** a station whose stream runs at 22.05 kHz plays, and the user sets the 16 kHz band to +12 dB
- **THEN** the station plays on as before, and the other bands still apply

#### Scenario: Range
- **WHEN** the user moves a band past +12 dB or −12 dB
- **THEN** the band stays at +12 dB or −12 dB

### Requirement: Built-in presets
The equalizer SHALL offer the built-in presets Flat, Bass, Treble, Vocal, Rock, Pop, Jazz, Classical and Electronic. Flat SHALL set every band to 0 dB. Choosing a preset SHALL set the bands to it. The screen SHALL mark a preset as chosen while the bands equal it, and SHALL show Custom otherwise. Built-in presets SHALL NOT be changed, renamed or deleted.

#### Scenario: Choose a preset
- **WHEN** the user chooses Bass
- **THEN** the bands take Bass's gains, and the screen shows Bass as chosen

#### Scenario: Moving a band after a preset
- **WHEN** the user chooses Rock and then moves one band
- **THEN** the screen shows Custom, not Rock, as chosen, and Rock's own gains are as they were

### Requirement: The user's presets
The user SHALL be able to save the current bands as a preset of their own, with a name. A name SHALL be kept trimmed, SHALL NOT be empty, and SHALL NOT be the name of another preset, built in or the user's, ignoring case. The user SHALL be able to rename and delete their own presets. Their presets SHALL be listed after the built-in ones.

#### Scenario: Save a preset
- **WHEN** the user sets the bands and saves them as ` Late night `
- **THEN** a preset named `Late night` is listed after the built-in ones, with those bands

#### Scenario: Name taken
- **WHEN** the user saves the bands as `rock`
- **THEN** the app says that the name is taken, and no preset is added

#### Scenario: Delete a preset in use
- **WHEN** the user deletes their preset that a station's own setting was made from
- **THEN** the preset is gone, and the station still plays with the same bands

### Requirement: Global setting
The equalizer SHALL have a global setting, Flat until the user changes it. A station with no setting of its own SHALL play with the global setting. A change made while no station is selected, or while the selected station has no setting of its own, SHALL change the global setting.

#### Scenario: First run
- **WHEN** the app runs for the first time
- **THEN** the equalizer is Flat, and stations play with it

#### Scenario: Change while a station plays
- **WHEN** a station with no setting of its own plays, and the user chooses Bass
- **THEN** the global setting is Bass, and every station with no setting of its own plays with it

### Requirement: A station's own setting
On the selected station, the user SHALL be able to choose "For this station", which gives the station a setting of its own, starting from the bands it plays with. While that station is selected, a change SHALL go into its own setting, and SHALL be kept at once, with no separate save. "Use the global setting" SHALL remove the station's own setting, and the station SHALL play with the global setting again.

#### Scenario: Give a station its own setting
- **WHEN** the global setting is Flat, the user chooses "For this station" on a station, and then chooses Jazz
- **THEN** that station plays with Jazz, and the global setting is still Flat

#### Scenario: Saved on the fly
- **WHEN** a station with its own setting plays, the user moves a band, and the app restarts
- **THEN** the station plays with the band as the user moved it

#### Scenario: Back to the global setting
- **WHEN** the user chooses "Use the global setting" on a station with its own setting
- **THEN** the station plays with the global setting, and has no setting of its own

#### Scenario: Other stations unchanged
- **WHEN** a station has its own setting, and the user plays another station with none
- **THEN** the other station plays with the global setting

### Requirement: The setting follows the station
Each station SHALL play with its own setting, or the global one, from its first audio, also after a reconnect. In a switch between stations, each SHALL keep its setting through the crossfade: the old station fades out with its setting and the new one fades in with its own.

#### Scenario: Switch between settings
- **WHEN** a station with Bass plays, and the user plays a station with its own Treble setting
- **THEN** the old station fades out with Bass, and the new station fades in with Treble

#### Scenario: Reconnect
- **WHEN** a station with its own setting loses its connection and reconnects
- **THEN** it plays on with its own setting

#### Scenario: Change while connecting
- **WHEN** the user plays a station that takes seconds to connect, and chooses Rock as the global setting before it plays
- **THEN** the station's first audio plays with Rock

#### Scenario: Global change during a cancelled switch
- **WHEN** a station with no setting of its own plays with a Flat global setting, the user plays another station, chooses Bass as the global setting while it connects, and the new station can't be reached
- **THEN** the first station is selected again and plays on with Bass

### Requirement: Equalizer screen
The Equalizer screen SHALL edit one setting at a time: the global setting, or the selected station's own. It SHALL show the 10 bands with their gains, the presets with the chosen one marked, and saving the bands as a preset. Opened from Settings, it SHALL show the global setting. Opened for the selected station, it SHALL name it and show the bands it plays with, with "For this station" or "Use the global setting".

#### Scenario: No station selected
- **WHEN** the user opens the Equalizer screen before any station is selected
- **THEN** it shows the global setting, and doesn't offer "For this station"

#### Scenario: Station with its own setting
- **WHEN** the user opens the Equalizer screen from Now playing while a station with its own setting is selected
- **THEN** it names the station, says that it has its own setting, and shows that setting's bands

#### Scenario: Global setting while a station has its own
- **WHEN** a station with its own Jazz setting is selected, the global setting is Rock, and the user opens the Equalizer screen from Settings and chooses Pop
- **THEN** the global setting is Pop, and the station's own setting is still Jazz
