# Spec Delta

## MODIFIED Requirements

### Requirement: Removing a list
Each of the user's lists SHALL have a button that removes it. Its stations SHALL leave Browse at once, except those another list also has, and those the user's data refers to: in a group, or with the user's name or logo (user-library). Those SHALL stay, and still play. The app SHALL say that the list was removed and, when any of its stations stay for the user's data, how many. The catalog SHALL NOT be removable. A removal SHALL be a change that "Saved at each change" (user-library) covers, one that can't be saved included.

#### Scenario: Remove a list
- **WHEN** the user removes `kitchen.json`, whose station A is in Favorites and whose station B is in no group
- **THEN** B leaves Browse, and A stays in Favorites, still plays, and stays in Browse after the lists' stations

#### Scenario: Removal message
- **WHEN** the user removes a list whose station A is in Favorites, whose station C they renamed, and whose station B is in no group and unchanged
- **THEN** the app says that the list was removed, and that 2 of its stations stay
- **AND** removing a list none of whose stations is grouped or changed says only that the list was removed

#### Scenario: Station another list has
- **WHEN** the user removes a list, and one of its stations is also in the catalog
- **THEN** that station stays in Browse, in the catalog's place

#### Scenario: Removed for good
- **WHEN** the user removed a list from a web address, and the app restarts
- **THEN** the app doesn't download it again

#### Scenario: Removal that can't be saved
- **WHEN** the user removes `kitchen.json` while the app's data can't be written
- **THEN** `kitchen.json` stays, with its stations in Browse, and the app says that the change couldn't be saved

## REMOVED Requirements

### Requirement: A removal that can't be saved
**Reason**: It stated "Saved at each change" (user-library) again for a removal.
**Migration**: "Removing a list" refers to that requirement, and holds the scenario.
