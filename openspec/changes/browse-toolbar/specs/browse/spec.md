## ADDED Requirements

### Requirement: Compact search bar
At the top of the list, Browse SHALL show its head in full: the search field, the search-in choice, the catalog notice when there is one, and the genre chips. Once the search-in choice and the chips have scrolled out of view, the search field SHALL stay pinned above the list, with a drop-down button beside it, in both layouts. It SHALL be the same field, with the same text and search. Scrolling back to the top SHALL bring back the full head.

#### Scenario: Full head at the top
- **WHEN** the user opens Browse with the list at its top
- **THEN** Browse shows the search field, the search-in choice and the genre chips, and no drop-down button

#### Scenario: Search field pinned while scrolled
- **WHEN** the user has typed `jazz` and scrolls the list down past the genre chips
- **THEN** the search field stays above the list holding `jazz`, with the drop-down button beside it, and the search-in choice and the chips are out of view

#### Scenario: Search from the pinned field
- **WHEN** the list is scrolled down, and the user types `lounge` in the pinned field
- **THEN** Browse lists the stations that match `lounge`, as the full field would, from the first one, just under the bar

#### Scenario: Back to the top
- **WHEN** the list is scrolled down, and the user scrolls back to its top
- **THEN** Browse shows its full head again, and the drop-down button is gone

#### Scenario: Desktop layout
- **WHEN** the window is 850 px wide or wider, and the user scrolls the list down
- **THEN** the search field stays pinned above the list, with the drop-down button beside it

### Requirement: List from its first match
While the search bar is compact, a change of the search, the scope or the genre SHALL show the list from its first match, just under the bar. At the top of the list, such a change SHALL NOT scroll it.

#### Scenario: Typed while scrolled
- **WHEN** the list is scrolled far down, and the user types `lounge` in the pinned field
- **THEN** the first station that matches `lounge` shows just under the bar

#### Scenario: Typed at the top
- **WHEN** the list is at its top, and the user types `lounge`
- **THEN** Browse shows its full head, with the matching stations under it

### Requirement: Filters drop-down
Pressing the compact bar's drop-down button SHALL open the search-in choice and the genre chips under the search field, over the list, which SHALL keep its position. While it's open, the button SHALL show that it closes it. Pressing the button again, or scrolling the list, SHALL close it. Choosing a scope or a genre in it SHALL apply as in the full head and keep it open, unless the list gets too short to scroll past the head, which then shows in full.

#### Scenario: Open the filters
- **WHEN** the list is scrolled down, and the user presses the drop-down button
- **THEN** the search-in choice and the genre chips show under the search field, over the list, and the list stays where it was

#### Scenario: Choose a genre from the drop-down
- **WHEN** the drop-down is open, and the user chooses the `jazz` chip, which more stations have than fill the screen
- **THEN** Browse lists only the stations with the genre `jazz`, from the first one, just under the bar, and the drop-down stays open with `jazz` chosen

#### Scenario: Genre with few stations
- **WHEN** the drop-down is open, and the user chooses a genre whose stations fit on the screen
- **THEN** Browse lists them under its full head, with the genre's chip chosen, and the drop-down is gone

#### Scenario: Close with the button
- **WHEN** the drop-down is open, and the user presses its button again
- **THEN** the drop-down closes, and the search field stays pinned

#### Scenario: Close by scrolling
- **WHEN** the drop-down is open, and the user scrolls the list
- **THEN** the drop-down closes

### Requirement: Narrowed list marked
While the search bar is compact and a scope or a genre other than All is chosen, the drop-down button SHALL show a dot, so the user knows the list is narrowed by a filter that's out of view.

#### Scenario: Genre chosen
- **WHEN** the `jazz` chip is chosen, and the user scrolls the list down
- **THEN** the drop-down button shows a dot

#### Scenario: Scope chosen
- **WHEN** Name is chosen with All genres, and the user scrolls the list down
- **THEN** the drop-down button shows a dot

#### Scenario: Nothing narrowed
- **WHEN** All scopes and All genres are chosen, and the user scrolls the list down
- **THEN** the drop-down button shows no dot

## MODIFIED Requirements

### Requirement: Catalog notice
While Browse lists the starter list (station-catalog), it SHALL say so under the search field: while the app checks for the catalog, that it's getting the full catalog; otherwise, that it shows a few starter stations and gets the full catalog at a later start. Once the app lists a catalog, Browse SHALL NOT show the notice. The notice SHALL show only with Browse's full head, and SHALL NOT be in the compact search bar or its drop-down.

#### Scenario: Getting the catalog
- **WHEN** the app lists its starter list and checks for the catalog
- **THEN** Browse says that it's getting the full catalog

#### Scenario: Catalog not yet downloaded
- **WHEN** the app lists its starter list and its check has failed
- **THEN** Browse says that it shows a few starter stations and gets the full catalog at a later start

#### Scenario: Catalog listed
- **WHEN** the app lists a catalog
- **THEN** Browse shows no notice

#### Scenario: Notice with the full head only
- **WHEN** the app lists its starter list, and the user scrolls the list down and opens the drop-down
- **THEN** neither the compact bar nor the drop-down shows the notice, and it shows again under the search field at the top
