# Spec Delta

## ADDED Requirements

### Requirement: No longer in the catalog note
The page of a station that's in no list any more, and is known only from the user's data (user-library), SHALL say that the station is no longer in the catalog. The station SHALL still play, and stay in its groups. The page of a station that is in a list SHALL NOT show the note.

#### Scenario: Station left the catalog
- **WHEN** a station in Favorites is no longer in the catalog and the user opens its page
- **THEN** the page says that it's no longer in the catalog, and its play button still plays it

#### Scenario: Station in the catalog
- **WHEN** the user opens the page of a station that's in the catalog
- **THEN** the page doesn't show the note
