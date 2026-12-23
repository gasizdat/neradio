# Spec Delta

## ADDED Requirements

### Requirement: SVG logos in the system media controls
On Windows and Android, a logo from a station list that is an SVG picture SHALL show in the system media controls, as the lists' other logos do, also while the app is out of sight or the phone's screen is off. It SHALL be drawn sharp at the size they show it, however small the size the file gives. An SVG that can't be drawn, one larger than 4 MiB, and one that loads after Android has ended the app's page in the background and before the app shows again, SHALL leave them with no logo.

#### Scenario: SVG logo on Windows
- **WHEN** the user plays a station whose list gives it an SVG logo, on Windows
- **THEN** Windows' media controls show that logo

#### Scenario: SVG logo on Android
- **WHEN** the user plays a station whose list gives it an SVG logo, on Android
- **THEN** the media notification and the lock screen show that logo

#### Scenario: Screen off before the logo comes
- **WHEN** the user plays a station with an SVG logo on Android, and turns the screen off before the logo has loaded
- **THEN** the lock screen shows the logo once it has loaded

#### Scenario: Small SVG
- **WHEN** a station's SVG logo gives its size as 68 by 68 px
- **THEN** the system media controls show it as sharp as a logo of 512 by 512 px

#### Scenario: SVG that can't be drawn
- **WHEN** a station with a logo plays, and the user switches to one whose logo is a damaged SVG file
- **THEN** the system media controls show the new station's name and no logo, and the station plays
