# Proposal

## Why

A logo's spot is square, and a picture that isn't square loses its edges there (#69): a 3:2 photo
the user gives a station or a group shows without its left and right sides, though the app keeps
it whole. The rule that crops it, `object-fit: cover`, came from the concept demo, whose logos were
the stations' own, mostly square, icons. No spec says how a logo fits its spot. The owner chose to
show the whole picture, over keeping the crop or letting the user choose it.

## What Changes

- A logo whose picture isn't square shows whole in its square spot, at the spot's width or height,
  with the spot's background on the two sides it doesn't fill. A square picture fills the spot as
  now.
- This holds in every logo spot: Browse's rows, the player bar, Now playing, the station page, the
  group screens, the side bar and the sheets. It holds for the user's pictures and for the logos
  from the station lists alike.
- The system's media controls, which show the logo outside the app's screens, are unchanged.

It covers the user story's items 3.4 and 4 (a logo of the user's own for a group or a station) and
the logo fallback in the catalog feature. It settles no open question.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `app-shell`: a new requirement that a logo shows its whole picture, for stations and groups alike,
  next to the existing Station logo requirement.

## Impact

- `src/Neradio.UI/wwwroot/neradio.css`: the `.logo img` rule. Every logo is drawn by `LogoTile`, so
  this one rule reaches every spot.
- `tests/Neradio.App.Tests`: a test that gives a station and a group a 3:2 picture and checks the
  spots in both layouts, on Windows and the phone.
- No change to how pictures are stored, to the initials tile, or to the 48 px check.
