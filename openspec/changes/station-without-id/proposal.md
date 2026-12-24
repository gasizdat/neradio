# Proposal

## Why

A station without an ID can be listed twice after a restart (#156). The app keeps a copy of each station
that the user groups, plays or renames, and finds the station again by that copy at the next start. When two
other stations with IDs of their own have the same primary stream, the copy matches none of the three, and
becomes a station of its own:

- Browse lists the starred station without its star, and a second one with it.
- "Recently played" gets one more copy each time the app restarts and the user plays the station from
  Browse. It should list each station once.

Today that takes a list the user added, as no two of the catalog's 18,770 stations have the same primary
stream. Stations without an ID become common with #145, which adds them by their address and from `.m3u` and
`.pls` files. The track history (#12) will find its stations by the same rule, so such a station would lose
its history at the next start.

## What Changes

- An entry without an ID that has the same primary stream as several known stations is the one of them that has
  no ID either. When all of them have IDs, it's a new station, as now.
- Copies that earlier starts have left become one station again at the next start.

It follows UC2, by which an entry without an ID matches another when their stream addresses do. It settles no
open question.

These choices are proposed here for the owner's review:

- **Only this tie is settled.** An entry that fits several stations is merged with none of them, as a wrong
  merge would give the user's groups and names to another station. That stays for every other tie. Here it
  can't happen: two stations without an ID and with the same primary stream are one station already when no
  others have that stream.
- **It holds in every list, not only for the app's own copies.** So when a list has two entries without an ID
  and with the same primary stream, it gives one station from them, also after two entries with IDs that have
  the stream.
- **Of the copies left by earlier starts, one gives the user's name, logo and equalizer setting:** the first that
  has any of them, as when a list makes two stations one today. The station stays in the groups of them all.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `station-lists`: "Ambiguous matches make a new station" gives an entry without an ID the one of several
  stations that has none either.

## Impact

- `Neradio.Core`: one step of the tie-break in `KnownStations`. It also covers a station that's known already,
  so the check that #154 added for one goes.
- Tests: Core.
- No change to `library.json`, the lists' format, the UI or the apps.
