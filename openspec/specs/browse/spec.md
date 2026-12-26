# browse Specification

## Purpose
Lets the user find a station among those the app knows and play it: the Browse screen's list, its search and its genre filter.

## Requirements

### Requirement: Station list
Browse SHALL list every station in the app's lists, once each, in the order of "Order of the lists' stations" (list-sources). Stations in no list SHALL come last: those added by address (own-stations), then the user data's. Each row SHALL show the station's logo and name, its genres and country where it has them, the star (group-screens), and a button that plays the station, or stops it while it's the selected one and plays, connects, reconnects or is interrupted.

#### Scenario: Rows show what the list says
- **WHEN** the app knows a station named `Jazz Lounge` with the genre `jazz` and the country `US`
- **THEN** its row shows its logo, `Jazz Lounge`, `jazz` and `US`

#### Scenario: Station without genres or country
- **WHEN** a station has neither genres nor a country
- **THEN** its row shows its logo and name only

#### Scenario: Same order as the list
- **WHEN** the station list holds three stations
- **THEN** Browse shows them in the list's order

#### Scenario: Station that left its list
- **WHEN** a station in Favorites is in no list any more
- **THEN** Browse shows it after the lists' stations

#### Scenario: Stations of a list the user added
- **WHEN** the user added a list with a station the catalog doesn't have
- **THEN** Browse shows it after the catalog's stations

#### Scenario: Station of a removed list
- **WHEN** the user removed a list, and one of its stations is in no other list and in no group, has none of the user's changes and wasn't added by its address
- **THEN** Browse doesn't show it

#### Scenario: Star and play on each row
- **WHEN** Browse lists a station
- **THEN** its row has the star and a play button

### Requirement: Long lists
Browse SHALL draw only the rows on screen and a few around them, so that a list of tens of thousands of stations opens and scrolls as a short one does.

#### Scenario: Long list
- **WHEN** the app knows 20,000 stations and the user opens Browse
- **THEN** the page holds rows only for the stations on screen and a few around them
- **AND** scrolling to the end shows the last station's row

### Requirement: Playing from Browse
Pressing a row's play button SHALL play that station, as "One station at a time" (playback) says. The row of the selected station SHALL be marked while it plays, connects, reconnects or is interrupted.

#### Scenario: Play a station
- **WHEN** nothing plays and the user presses the play button of a station's row
- **THEN** the station plays, its row is marked, and its button now stops it

#### Scenario: Play another station
- **WHEN** a station plays and the user presses another row's play button
- **THEN** the second station becomes the selected one, and only its row is marked

#### Scenario: Stop from the row
- **WHEN** a station plays and the user presses its row's button
- **THEN** playback stops, and the row is no longer marked

### Requirement: Search
Browse SHALL have a search field, and a choice of what it searches: All, Name, Genre or Country. While the field holds text, Browse SHALL list only the stations that contain that text, ignoring letter case and the spaces around it:
- for Name, in their name, starting at the start of one of its words;
- for Genre, in one of their genres;
- for Country, in their country's code or its English name;
- for All, anywhere in any of these.

All SHALL be chosen when Browse first opens.

#### Scenario: Search by name
- **WHEN** the user types `lounge` and a station is named `Jazz Lounge`
- **THEN** `Jazz Lounge` is listed

#### Scenario: Search by country
- **WHEN** the user types `de`
- **THEN** every station whose country is `DE` is listed, along with any whose name, genre or country's English name contains `de`, such as those from Sweden

#### Scenario: Search by country name
- **WHEN** the user types `germ`
- **THEN** every station whose country is `DE` is listed, along with any whose name or genre contains `germ`

#### Scenario: Search in names only
- **WHEN** the user chooses Name and types `rock`
- **THEN** a station named `Rock Antenne` is listed, and a station with the genre `rock` whose name doesn't contain `rock` isn't

#### Scenario: Name search from a word's start
- **WHEN** the user chooses Name and types `z`
- **THEN** `Zen FM` and `Radio Zeta` are listed, and `Jazz FM` isn't
- **AND** with All chosen, `Jazz FM` is listed too

#### Scenario: Search in genres only
- **WHEN** the user chooses Genre and types `rock`
- **THEN** a station with the genre `rock` is listed, and a station named `Rock Antenne` without that genre isn't

#### Scenario: Search in countries only
- **WHEN** the user chooses Country and types `germany`
- **THEN** Browse lists only the stations whose country is `DE`

#### Scenario: Back to All
- **WHEN** Name is chosen with `rock` typed, and the user chooses All
- **THEN** Browse lists the stations whose name, genres or country contain `rock`

#### Scenario: Search cleared
- **WHEN** the user clears the search field
- **THEN** Browse lists every station again, or every one of the chosen genre

### Requirement: Search results
In a search, for a station the user renamed, both the user's name and its list's name SHALL count as its name. When no station matches, Browse SHALL say that no station matches the text, and offer "Add a station" (own-stations).

#### Scenario: Nothing matches
- **WHEN** the user types text that no station's name, genres or country contains
- **THEN** Browse lists no station and says that no station matches the text

#### Scenario: Add a station from an empty search
- **WHEN** no station matches the text, and the user presses "Add a station"
- **THEN** the "Add a station" sheet opens

#### Scenario: Search by the user's name
- **WHEN** a station is renamed `Glitch` and the user types `glitch`
- **THEN** Browse lists the station

#### Scenario: Renamed station's list name
- **WHEN** a station named `SomaFM n5MD` in its list is renamed `Glitch`, and the user types `n5md`
- **THEN** Browse lists the station, under the name `Glitch`

### Requirement: Genre filter
Browse SHALL show a chip for each of the 30 genres that the most stations have, in alphabetical order, after a chip for all genres. Genres that differ only in letter case SHALL count as one. Choosing a genre's chip SHALL list only the stations with that genre, together with the search. All SHALL be chosen when Browse first opens.

#### Scenario: Filter by genre
- **WHEN** the user chooses the `jazz` chip
- **THEN** Browse lists only the stations that have the genre `jazz`

#### Scenario: Genre and search together
- **WHEN** the user chooses the `jazz` chip and types `lounge`
- **THEN** Browse lists only the stations that have the genre `jazz` and match `lounge`

#### Scenario: Back to all genres
- **WHEN** a genre is chosen and the user chooses All
- **THEN** Browse lists the stations of every genre that match the search

#### Scenario: Only the most common genres
- **WHEN** the stations have 40 different genres
- **THEN** Browse shows chips for the 30 genres that the most stations have, and a station with one of the other 10 is still found by searching for that genre

#### Scenario: Genres in different case
- **WHEN** one station has the genre `Pop` and another has `pop`
- **THEN** Browse shows one chip for the genre, and choosing it lists both stations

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

### Requirement: Compact search bar
At the top of the list, Browse SHALL show its head in full: the search field, the search-in choice, the catalog notice when there is one, and the genre chips. Once the search-in choice and the chips have scrolled out of view, the search field SHALL stay pinned above the list, with a drop-down button beside it, in both layouts. It SHALL be the same field, with the same text and search. Scrolling back to the top SHALL bring back the full head.

#### Scenario: Full head at the top
- **WHEN** the user opens Browse with the list at its top, in a window tall enough for the whole head or not
- **THEN** Browse shows the search field, the search-in choice and the genre chips, and no drop-down button

#### Scenario: Search field pinned while scrolled
- **WHEN** the user has typed `jazz` and scrolls the list down past the genre chips
- **THEN** the search field stays above the list holding `jazz`, with the drop-down button beside it, and the search-in choice and the chips are out of view

#### Scenario: Search from the pinned field
- **WHEN** the list is scrolled down, and the user types `rock` in the pinned field, which more stations match than fill the screen
- **THEN** Browse lists the stations that match `rock`, as the full field would, from the first one, just under the bar

#### Scenario: Back to the top
- **WHEN** the list is scrolled down, and the user scrolls back to its top
- **THEN** Browse shows its full head again, and the drop-down button is gone

#### Scenario: Desktop layout
- **WHEN** the window is 850 px wide or wider, and the user scrolls the list down
- **THEN** the search field stays pinned above the list, with the drop-down button beside it

### Requirement: List from its first match
While the search bar is compact, a change of the search, the scope or the genre that changes the matching stations SHALL show the list from its first match, just under the bar; when the matches don't fill the screen under the bar, Browse SHALL go back to its top and show its head in full. A change that leaves the same stations SHALL NOT scroll the list. At the top of the list, no change SHALL scroll it.

#### Scenario: Typed while scrolled
- **WHEN** the list is scrolled far down, and the user types `rock` in the pinned field, which more stations match than fill the screen
- **THEN** the first station that matches `rock` shows just under the bar

#### Scenario: Few matches while scrolled
- **WHEN** the list is scrolled far down, and the user types `lounge` in the pinned field, which fewer stations match than fill the screen
- **THEN** Browse shows its full head, with the matching stations under it

#### Scenario: Same stations
- **WHEN** the list is scrolled far down with the search field empty, and the user chooses Name in the drop-down
- **THEN** the list stays where it was

#### Scenario: Typed at the top
- **WHEN** the list is at its top, and the user types `lounge`
- **THEN** Browse shows its full head, with the matching stations under it

### Requirement: Filters drop-down
Pressing the compact bar's drop-down button SHALL open the search-in choice and the genre chips under the search field, over the list, which SHALL keep its position. While it's open, the button SHALL show that it closes it. Pressing the button again, or scrolling the list, SHALL close it. Choosing a scope or a genre in it SHALL apply as in the full head and keep it open, unless the matches don't fill the screen under the bar, when the head shows in full instead.

#### Scenario: Open the filters
- **WHEN** the list is scrolled down, and the user presses the drop-down button
- **THEN** the search-in choice and the genre chips show under the search field, over the list, and the list stays where it was

#### Scenario: Choose a genre from the drop-down
- **WHEN** the drop-down is open, and the user chooses the `jazz` chip, which more stations have than fill the screen
- **THEN** Browse lists only the stations with the genre `jazz`, from the first one, just under the bar, and the drop-down stays open with `jazz` chosen

#### Scenario: Genre with few stations
- **WHEN** the drop-down is open, and the user chooses a genre whose stations don't fill the screen under the bar
- **THEN** Browse goes back to its top and lists them under its full head, with the genre's chip chosen, and the drop-down is gone

#### Scenario: Choose from a drop-down taller than the screen
- **WHEN** the window is too short for the whole drop-down, and the user opens it and scrolls it to its last genres
- **THEN** the drop-down stays open, its last genres show, and the list stays where it was

#### Scenario: Close with the button
- **WHEN** the drop-down is open, and the user presses its button again
- **THEN** the drop-down closes, and the search field stays pinned

#### Scenario: Close by scrolling
- **WHEN** the drop-down is open, and the user scrolls the list
- **THEN** the drop-down closes

#### Scenario: Swiping the drop-down's chips
- **WHEN** the drop-down is open, and the user swipes along its genre chips and chooses one
- **THEN** the drop-down stays open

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
