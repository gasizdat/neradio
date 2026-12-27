## MODIFIED Requirements

### Requirement: Stations in a group
The user SHALL be able to add any station the app knows to any group, and to remove it. A group SHALL hold each station once, and a station added SHALL go to its end, so its stations are in the order they were added until the user changes it, as "Order of a group's stations" says. Adding a station that's already in the group SHALL change nothing. A station SHALL be able to be in any number of groups.

#### Scenario: Add to a group
- **WHEN** `Night drive` holds station A, and the user adds station B
- **THEN** `Night drive` holds A, then B

#### Scenario: Add to a group in the user's own order
- **WHEN** the user has put `Night drive` in the order B, A, and adds station C
- **THEN** `Night drive` holds B, A, then C

#### Scenario: Added twice
- **WHEN** the user adds station A to a group that holds A and B
- **THEN** the group still holds A, then B

#### Scenario: In several groups
- **WHEN** the user adds station A to Favorites and to `Night drive`
- **THEN** both groups hold A

#### Scenario: Remove from a group
- **WHEN** the user removes station A from Favorites, and A is also in `Night drive`
- **THEN** Favorites no longer holds A, and `Night drive` still does

## ADDED Requirements

### Requirement: Order of a group's stations
The user SHALL be able to put the stations of any group, Favorites included, in an order of their own. The whole new order SHALL be one change, as "Saved at each change" (user-library) says. A station of the group that the new order leaves out SHALL come after the ones it has, and one that's no longer in the group SHALL NOT come back.

#### Scenario: New order
- **WHEN** `Night drive` holds A, B and C, and the user puts them in the order C, A, B
- **THEN** `Night drive` holds C, A, then B, also after a restart
- **AND** the other groups that hold them keep their own order

#### Scenario: Station added meanwhile
- **WHEN** the user is ordering Favorites, which holds A and B, as B, A, stars the playing station C in the player bar, and keeps the new order without moving C
- **THEN** Favorites holds B, A, then C

#### Scenario: Station removed meanwhile
- **WHEN** the user is ordering Favorites, which holds A, B and C, as C, B, A, takes the star off the playing station B in the player bar, and keeps the new order
- **THEN** Favorites holds C, then A

### Requirement: Sorting stations
A sort SHALL order stations by one of these, A–Z or Z–A:
- name: the name the app shows, the user's own (station-overrides) included;
- country: the station's country code;
- genre: all of its genres as one text, in the station's order, as its row shows them.

#### Scenario: By the user's name
- **WHEN** the user has renamed `Radio Zulu` to `Best of all`, and it's sorted by name, A–Z, with `Alfa FM` and `Coast`
- **THEN** they are `Alfa FM`, `Best of all`, `Coast`

#### Scenario: By country
- **WHEN** `Coast` is in `US`, `Bremen` is in `DE`, and they're sorted by country, A–Z
- **THEN** they are `Bremen`, `Coast`

#### Scenario: By genre
- **WHEN** `Coast` has the genres `pop, rock`, `Alfa FM` has `pop`, `Bremen` has `Jazz`, `Kitchen Radio` has none, and they're sorted by genre, A–Z
- **THEN** they are `Bremen`, `Alfa FM`, `Coast`, `Kitchen Radio`

### Requirement: Ties and gaps in a sort
Stations with the same country, or the same genres, SHALL be A–Z by name, also in a Z–A sort. A station without a country or without genres SHALL come after all that have one, A–Z and Z–A alike. Stations that a sort can't tell apart SHALL keep their order.

#### Scenario: By country, Z–A
- **WHEN** `Coast` and `Alfa FM` are in `US`, `Bremen` is in `DE`, `Kitchen Radio` has no country, and they're sorted by country, Z–A
- **THEN** they are `Alfa FM`, `Coast`, `Bremen`, `Kitchen Radio`

### Requirement: Letters in a sort
A sort SHALL compare names, countries and genres by the rules of the device's language, without regard to letter case. A letter with an accent SHALL sort beside the plain one where that language has them as one letter.

#### Scenario: Small letters and accents
- **WHEN** a group holds `Radio Zulu`, `radio beta`, `Ràdio Valira` and `Alfa FM`, and they're sorted by name, A–Z, on a device in English
- **THEN** they are `Alfa FM`, `radio beta`, `Ràdio Valira`, `Radio Zulu`

#### Scenario: Device in Russian
- **WHEN** a group holds `Alfa FM` and `Радио Вера`, and they're sorted by name, A–Z, on a device in Russian
- **THEN** they are `Радио Вера`, `Alfa FM`
