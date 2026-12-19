## ADDED Requirements

### Requirement: A logo shows its whole picture
Wherever a station's or a group's logo shows a picture, the whole picture SHALL show in the logo's square spot, as large as fits, centred. A picture that isn't square SHALL leave the spot's background on the two sides it doesn't reach, and SHALL NOT be cropped or stretched. A square picture SHALL fill the spot. This SHALL hold for the user's pictures and for the logos from station lists.

#### Scenario: Wide picture
- **WHEN** the user gives a station a picture 600 by 400 px
- **THEN** each of the station's logo spots shows the whole picture, across the spot's width, with the spot's background above and below it

#### Scenario: Tall picture
- **WHEN** the user gives a group a picture 400 by 600 px
- **THEN** each of the group's logo spots shows the whole picture, down the spot's height, with the spot's background on its left and right

#### Scenario: Square picture
- **WHEN** a station's logo from its station list is 256 by 256 px
- **THEN** it fills each of the station's logo spots, as before

#### Scenario: Every spot
- **WHEN** a station with a wide picture shows in Browse, in the player bar, on Now playing and on its station page, and a group with a tall picture shows on the Groups screen and its page, in both layouts, and in the desktop layout's side bar
- **THEN** each spot shows the whole picture
