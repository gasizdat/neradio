## MODIFIED Requirements

### Requirement: Ambiguous matches make a new station
When an entry matches several known stations by stream URL, the one whose primary stream equals the entry's primary stream SHALL be the match, if there's exactly one. If there are several, and the entry has no ID, the one of them that has no ID either SHALL be the match. Otherwise the entry SHALL match none of them.

#### Scenario: One candidate shares the primary stream
- **WHEN** an entry matches two known stations by stream URL, and only one of them has the entry's primary stream as its primary
- **THEN** the entry is that one station

#### Scenario: One of several has no ID either
- **WHEN** an entry without an ID matches three known stations that all have its primary stream, two with IDs of their own and one without
- **THEN** the entry is the one without an ID

#### Scenario: Station of a list after a restart
- **WHEN** a list has `One` and `Two`, each with an ID, and then `Mine` without one, all with the same stream, the user stars and plays `Mine`, the app restarts, and the user plays it from Browse again
- **THEN** Browse lists `Mine` once, with its star, and "Recently played" lists it once

#### Scenario: All of several have IDs
- **WHEN** an entry without an ID matches two known stations that both have its primary stream, each with an ID of its own
- **THEN** the entry matches neither and counts as a new station

#### Scenario: No single candidate shares the primary stream
- **WHEN** an entry matches two known stations, each by an alternate stream only
- **THEN** the entry matches neither and counts as a new station
