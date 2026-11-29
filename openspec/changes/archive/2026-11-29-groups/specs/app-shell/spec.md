# Spec Delta

## MODIFIED Requirements

### Requirement: Station logo
Wherever a station's logo is shown, it SHALL be the user's picture for the station when it has one, the initials tile when the user chose it, and otherwise the logo from the station list. A tile with the station's initials SHALL replace a logo that's missing, that fails to load, or that is smaller than 48 px in width or height. The tile's color SHALL come from the station's ID, or its primary stream URL when it has no ID, so it's the same on every screen and after a restart.

#### Scenario: No logo
- **WHEN** a station named `Jazz Lounge` has no logo
- **THEN** a tile with `JL` is shown in its place

#### Scenario: Logo fails to load
- **WHEN** a station's logo URL answers with an error
- **THEN** the initials tile is shown in its place

#### Scenario: Logo too small
- **WHEN** a station's logo is 32 by 32 px
- **THEN** the initials tile is shown in its place

#### Scenario: Same color everywhere
- **WHEN** a station without a logo is shown in Browse, in the player bar and in Now playing, and again after the app restarts
- **THEN** its tile has the same color each time

#### Scenario: The user's picture
- **WHEN** the user gave a station a picture, and its list gives it a logo
- **THEN** Browse, the player bar and Now playing show the user's picture
