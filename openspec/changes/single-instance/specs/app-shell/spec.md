## ADDED Requirements

### Requirement: One copy on Windows
On Windows, one copy of the app SHALL run at a time on the same user data, whichever folder each was started from. When the user starts the app while it runs, the copy that runs SHALL bring its window to the front, restored if it was minimized, and SHALL otherwise go on as it was. The new one SHALL end without a window, and without reading or changing the user's data.

#### Scenario: Started again
- **WHEN** the app's window is behind another one, a station plays, and the user starts the app again
- **THEN** the app's window comes to the front on the screen it showed, the station plays on with no gap, and no second window opens

#### Scenario: Started again while minimized
- **WHEN** the app's window was maximized and then minimized, and the user starts the app again
- **THEN** the window comes to the front, maximized

#### Scenario: Started from another folder
- **WHEN** the app runs, and the user starts another copy of it from a different folder
- **THEN** the window of the first one comes to the front, and the other copy ends

#### Scenario: Started twice at once
- **WHEN** the user starts the app twice before its window opens
- **THEN** one window opens

#### Scenario: Started after it was closed
- **WHEN** the user closes the app's window, and then starts the app again at once
- **THEN** the app opens

#### Scenario: Started after a crash
- **WHEN** the app was ended in Task Manager, and the user starts it again
- **THEN** the app opens
