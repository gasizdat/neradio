## ADDED Requirements

### Requirement: Own equalizer tag
For a station with a setting of its own on the equalizer (equalizer), the page SHALL show a tag with the equalizer's icon, the setting's preset or Custom, and a × button, whether or not the station is the selected one. The × SHALL remove the station's own setting, so that it plays with the global setting, and the tag SHALL go. A station with no setting of its own SHALL show no such tag.

#### Scenario: Station with its own equalizer
- **WHEN** `SomaFM n5MD` has its own Jazz setting and isn't playing, and the user opens its page
- **THEN** the page shows a tag that says Jazz, with the equalizer's icon and a × button

#### Scenario: Remove the equalizer from the page
- **WHEN** `SomaFM n5MD` plays with its own Jazz setting, the global setting is Rock, and the user presses the × on its equalizer tag
- **THEN** it plays with Rock, has no setting of its own, and the page shows no equalizer tag
