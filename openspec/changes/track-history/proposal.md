# Proposal

## Why

A listener who hears a good song often looks at the title only after the next one has started, and then
it's gone. UC6 asks for a station's track list, built from the titles the stream reports while the user
listens (#12).

## What Changes

- The app notes each track title a station reports while it plays, with the time.
- A station's page, and so Now playing, lists them under "Heard on this station", newest first.
- The history survives a restart. "Clear" on the page deletes that station's.

It covers UC6 and settles two open questions:

- **Q22:** only the app's own history, the default. What Shoutcast v2, AzuraCast or a station's own feed
  publish is left for later.
- **Q23:** the last 100 titles of each of the 50 stations heard last, kept over restarts.

These choices are proposed here for the owner's review:

- **The numbers.** 100 titles are five to eight hours of music. At most 5,000 titles keep the file at a
  few hundred kB.
- **No setting to turn it off.** The app sends the history nowhere. Android's own backup of the app's files,
  when the user has it on, holds it as it holds the groups.
- **No list over all stations**, and no copy or search button by a title.
- **A station that's gone takes its history with it,** at the next start after it has left every list, the
  user's data and "Recently played". One that the catalog leaves out for a week loses its history too.
- **Every title is listed as the station sent it,** advertisements and show names included, as the app
  can't tell them from songs.

## Capabilities

### New Capabilities

- `track-history`: which titles are noted, how long they're kept, and how a station's page lists them.

### Modified Capabilities

None.

## Impact

- `Neradio.Core`: a `TrackHistory` that follows the player and keeps `history.json`; `Player.TitleChanged`
  also gives the station; `KnownStations` can look a station up without making it known.
- `Neradio.UI`: a section on the station's page.
- `Neradio.App`: `DebugPlayback`, which logs title changes, follows the event's new shape.
- `UserStory.md`: Q22 and Q23 marked as resolved.
- Tests: Core, UI, and an app test on Windows and the phone.
