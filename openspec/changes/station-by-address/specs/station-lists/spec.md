## MODIFIED Requirements

### Requirement: Station list document
A station list SHALL be a UTF-8 JSON object with an integer `version` and a `stations` array of station entries. A string in the object that isn't valid UTF-8 SHALL count as a missing value. A file that isn't such an object SHALL be rejected as a whole, and none of its stations loaded, unless it's a playlist file that the app reads as a list the user adds (playlist-lists).

#### Scenario: Valid list loads its stations
- **WHEN** the app reads `{"version": 1, "stations": [...]}` holding three valid entries
- **THEN** it yields three stations, in list order

#### Scenario: File without a stations array is rejected
- **WHEN** the app reads a file that's neither JSON nor a playlist file, or a JSON object without a `stations` array
- **THEN** the list is rejected and no stations are loaded
