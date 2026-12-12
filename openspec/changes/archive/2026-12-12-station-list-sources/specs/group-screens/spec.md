# Spec Delta

## MODIFIED Requirements

### Requirement: A group's page
A group's page SHALL show the group's logo, its name, how many stations it holds, a "Name and logo" button and an "Export" button (list-export). It SHALL list the group's stations, in the group's order, each with its logo, the name the app shows, its genres and country, a play button and a button that removes it from the group. Favorites' page SHALL say that it can be renamed and given a logo, but not deleted. An empty group's page SHALL say that stations are added from their page. The page SHALL draw only the rows on screen and a few around them, as Browse does, so a group made from a large list opens and scrolls as a short one does.

#### Scenario: Group with stations
- **WHEN** the user opens the page of `Night drive`, which holds A, then B
- **THEN** the page lists A, then B, each with a play and a remove button

#### Scenario: Remove from the group's page
- **WHEN** the user presses the remove button of A on the page of `Night drive`
- **THEN** `Night drive` no longer holds A, and A is still in the app

#### Scenario: Play from the group's page
- **WHEN** the user presses the play button of A on a group's page
- **THEN** A plays

#### Scenario: Favorites' page
- **WHEN** the user opens the page of Favorites
- **THEN** it says that Favorites can be renamed and given a logo, but not deleted

#### Scenario: Empty group
- **WHEN** the user opens the page of a group that holds no station
- **THEN** it says that stations are added from their page

#### Scenario: Large group
- **WHEN** a group holds 5,000 stations and the user opens its page
- **THEN** the page holds rows only for the stations on screen and a few around them
- **AND** scrolling to the end shows the last station's row

#### Scenario: Export on a group's page
- **WHEN** the user opens the page of any group, Favorites included
- **THEN** it has an "Export" button
