## MODIFIED Requirements

### Requirement: No longer in a list note
The page of a station that's in no list any more, and that the user didn't add by its address (own-stations), SHALL say that the station is in none of the station lists any more, and, when the station is in a group, that it stays in its groups. The station SHALL still play, and stay in its groups. The page of a station that is in a list, or that the user added by its address, SHALL NOT show the note.

#### Scenario: Station left the catalog
- **WHEN** a station in Favorites that the user didn't add by its address is no longer in the catalog, nor in another list, and the user opens its page
- **THEN** the page says that it's in none of the station lists any more, and its play button still plays it

#### Scenario: Station of a removed list
- **WHEN** the user removed a list, and opens the page of one of its stations that's in Favorites, in no other list, and not added by its address
- **THEN** the page says that it's in none of the station lists any more, and that it stays in its groups

#### Scenario: Renamed station of a removed list, in no group
- **WHEN** the user removed a list, and opens the page of one of its stations that they renamed, and that's in no other list, in no group, and not added by its address
- **THEN** the page says that it's in none of the station lists any more, and doesn't mention groups

#### Scenario: Station in the catalog
- **WHEN** the user opens the page of a station that's in the catalog
- **THEN** the page doesn't show the note

#### Scenario: Station in a list the user added
- **WHEN** the user opens the page of a station that's in a list they added, and not in the catalog
- **THEN** the page doesn't show the note

#### Scenario: Station the user added by its address
- **WHEN** the user opens the page of a station they added by its address, which no list has
- **THEN** the page doesn't show the note
