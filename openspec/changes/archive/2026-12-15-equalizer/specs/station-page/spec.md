## ADDED Requirements

### Requirement: Own equalizer note
For a station with a setting of its own on the equalizer (equalizer), the page SHALL show an `Own equalizer` tag, the setting's preset or Custom, and a "Use global" button, whether or not the station is the selected one. "Use global" SHALL remove the station's own setting, so that it plays with the global setting, and the note SHALL go. A station with no setting of its own SHALL show no such note.

#### Scenario: Station with its own equalizer
- **WHEN** `SomaFM n5MD` has its own Jazz setting and isn't playing, and the user opens its page
- **THEN** the page shows an `Own equalizer` tag, Jazz and "Use global"

#### Scenario: Use global from the page
- **WHEN** `SomaFM n5MD` plays with its own Jazz setting, the global setting is Rock, and the user presses "Use global" on its page
- **THEN** it plays with Rock, has no setting of its own, and the page shows no `Own equalizer` note
