## MODIFIED Requirements

### Requirement: Time left on the sleep timer
While the sleep timer runs, the sleep timer button on Now playing and on the player bar SHALL show the time left, in minutes and seconds, and it SHALL count down at least once a second while it's on screen.

#### Scenario: Time left
- **WHEN** the user set the sleep timer to 30 minutes 10 minutes ago
- **THEN** the button shows `20:00`

#### Scenario: Set on one screen, shown on the other
- **WHEN** the app's window is 1000 px wide, and the user sets the sleep timer from Now playing and opens Browse
- **THEN** the player bar's sleep timer button shows the time left at once

#### Scenario: Set in the pane, shown on Now playing
- **WHEN** the app's window is 1400 px wide, and the user sets the sleep timer from the Now playing pane (app-shell) and opens Now playing
- **THEN** Now playing's sleep timer button shows the time left

#### Scenario: Mini-player on the phone
- **WHEN** the sleep timer runs and the app uses the phone layout
- **THEN** the mini-player shows the time left too
