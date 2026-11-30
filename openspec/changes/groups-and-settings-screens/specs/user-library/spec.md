# Spec Delta

## MODIFIED Requirements

### Requirement: Saved at each change
Each change the user makes SHALL be kept as soon as it's made. A save that's cut off, such as by the app being closed or the device losing power, SHALL leave either the state before the change or the state after it. A change that can't be saved, such as on a full disk, SHALL be undone, and the app SHALL say that it couldn't be saved. No change SHALL be offered before the stored data is read.

#### Scenario: App closed right after a change
- **WHEN** the user adds a station to Favorites and the app is closed at once
- **THEN** the station is in Favorites at the next start

#### Scenario: Save fails
- **WHEN** the user renames a station `Glitch` while the device's storage is full
- **THEN** the station keeps its name, the app says that the change couldn't be saved, and a later change that's saved doesn't name it `Glitch`

#### Scenario: Picture that can't be saved
- **WHEN** the user gives a station a picture while the device's storage is full
- **THEN** the station keeps its logo, and the app keeps no copy of the picture

#### Scenario: Change at start
- **WHEN** the user has stored groups, and stars a station as soon as the app shows it after a start
- **THEN** the stored groups are kept, and Favorites holds the station too

### Requirement: The user's pictures are copied
A picture the user gives a station or a group SHALL be picked from the device with the system's picker for pictures. It SHALL be copied into the app's own data, scaled down to at most 512 px on its longer side, and never scaled up. A picture at least 48 px on its shorter side SHALL keep 48 px on it, so that it still shows, even when its longer side then stays over 512 px. It SHALL still show after the original file is deleted or moved. A copy that nothing uses any more SHALL be deleted. A file that the app can't read as a picture SHALL change nothing, and the app SHALL say so.

#### Scenario: Original deleted
- **WHEN** the user gave a station a picture and then deleted the original file from the device
- **THEN** the station still shows the picture

#### Scenario: Picture replaced
- **WHEN** the user gives a station another picture, or resets its logo
- **THEN** the app no longer keeps the copy of the earlier picture

#### Scenario: Large picture
- **WHEN** the user picks a photo 4000 by 3000 px
- **THEN** the app keeps a copy 512 by 384 px

#### Scenario: Small picture
- **WHEN** the user picks a picture 200 by 100 px
- **THEN** the app keeps a copy 200 by 100 px

#### Scenario: Long, thin picture
- **WHEN** the user picks a picture 1600 by 120 px
- **THEN** the app keeps a copy 640 by 48 px, and shows it

#### Scenario: Picker cancelled
- **WHEN** the user opens the picker and closes it without picking
- **THEN** the sheet's logo is as it was

#### Scenario: Not a picture
- **WHEN** the user picks a file that the app can't read as a picture
- **THEN** the sheet's logo is as it was, and the app says it couldn't read the picture
