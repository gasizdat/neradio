# Design

## Context

`ListContent.ReadAsync` takes the bytes of a list the user adds, unpacks them if they're gzipped, and
hands them to `StationListReader`. It's used when a list is prepared, at each daily check, and as the
stored copies are read at start, so a format it reads works in all three.

`Playlists`, in the player, already splits a `.pls` or `.m3u` into addresses. It works on a playlist a
station's address names, goes by the URL's ending, and drops the titles.

`UserLibrary` holds every station the app knows in `KnownStations`, which matches by ID and by stream
address and only ever grows while the app runs, as a station's index is its page's address.
`GetShownAsync` gives Browse the lists' stations and then those kept for the user's data. `library.json`
stores a copy of each station the user's data refers to.

## Goals / Non-Goals

**Goals:** a station of the user's as part of `library.json`, and playlist files read where JSON lists
are.

**Non-Goals:**

- Editing a station's address, and a logo field in the sheet: "Name and logo" on its page does the logo.
- Opening `.m3u` or `.pls` files with neradio from another app or the file manager.
- Exporting to those formats.
- Addresses relative to the playlist's own, which no station's playlist seen so far uses.

## Decisions

### Own stations as indexes in `library.json`

`library.json` gets `"added": [2, 5]`, indexes into its `stations`, read and written as a group's. The
array is optional, and the version stays 1. `IsInUserData` counts an added station, so it's kept and
listed after the lists' stations as a grouped one is, and `IsListed` stays about the lists: the station
page's note asks for both. `GetShownAsync` lists the added ones in the array's order, as the file's stations
start with the groups' members and so come back in another one.

A new station has no ID. "A station without an ID takes the matching entry's ID" (station-lists) already
covers the day it joins the catalog. But a load saves nothing today, so the file would go on without the ID, and
lose the station once the catalog gives it another address. So `UserLibrary` writes the file after a load, a
first catalog or an added list that gave a stored station an ID. A write that fails is tried again at the next
start.

*Alternative:* a list file of the user's own, under `lists/`. The lists' code never changes a list's
content, and Station lists would show a list that isn't from anywhere.

### Adding goes through `KnownStations`

`UserLibrary.AddStation(address, name)` first looks for a station with that address among those that Browse
lists. That one is returned as it is, and the sheet opens its page. If only the user's data keeps it there, it's
marked as added too.

Then it looks among the other known ones, which some list had before. "Recently played", the player and a page
opened earlier can still show such a station, so it's kept: it's marked as added, and the typed name becomes its
`UserName`. An address that matches neither kind adds a new station.

Both looks compare addresses as `StreamUrl.Normalize` gives them, and take the first station with that primary
stream, or else the first that has it at all. `KnownStations`' own matching finds none when several fit equally
well, as two stations with IDs of their own and the same stream do, and a third would then be added. And one
look among all the known stations could find one that Browse doesn't list, while it lists another with the
address.

*Alternative:* a new station in the place of a removed list's. The player and "Recently played" would go on with
the old one, and a change made there, such as a new name, would be lost.

Adding and deleting write the file first. Only once that has succeeded do they change `KnownStations`, as
`AddList` does, and raise `ListsChanged` and then `Changed`: the shell and Browse read their stations again
only on the first.

### Deleting

`UserLibrary.DeleteStation` takes the station out of the added ones, the recent ones and every group, clears
its name, logo and equalizer, saves once, undoing all of it when the write fails, and then forgets it.
`KnownStations` gets `Forget(station)` for that, which takes it out of the lookups by ID and by address, so its
address adds a new station. Its index still leads to it, and `IsDeleted(station)` tells its page to say so, and
nothing else. A removed list's station isn't deleted, and its page stays as it is. Once the track history is
built (#12), a deleted station leaves it too.

A deleted station must not reach `KnownStations.Add` again, which would list it twice, and Browse couldn't open
then. So nothing offers it any more: not its page, "Recently played", a group or the player.

`StationView` is also what Now playing and the pane show. The button goes back a screen, which only fits the
station's own page, so `StationPage` asks for it with a parameter.

The player gives up a deleted station by a new `Player.Deselect(station)`:

- The selected one stops, with one that's held for it, as by the user's Stop, so a sleep timer ends too.
  `Station` becomes null.
- One that's held while another connects, or that fades out, falls silent. The hold ends, so a first round
  that fails has nothing to take back, and the selected station goes on reconnecting. A sleep timer goes on.

### The media controls without a station

`Player.Station` has never gone back to null, and both platforms' `MediaControls` rely on that. On Windows,
`Update` disables the controls and clears what they show. On Android it returns before the code that lets go
of things, so without a station it has to give up the audio focus and both locks, end the foreground service,
and take down the notification and the session's metadata. `Leave` keeps the notification, for a stopped
station, so without one the service leaves with `StopForegroundFlags.Remove` instead, from `Started` too.

The state changes on any thread, so `Update` reads the station once and hands it to `Notice` and `Metadata`,
which read it again today. `Started` can find none, when the station was deleted as the service started. It
still has to enter the foreground, or Android ends the app: it does so with a notification that names only the
app, and leaves at once.

*Alternative:* leave the deleted station selected and stopped, with no work in the media controls. But
the mini-player would then offer a station that's in the app nowhere else.

### One reader for playlist files, in `Stations`

`PlaylistFileReader.TryRead(bytes, out stations)` sits beside `StationListReader` and yields the same
`Station[]`. `ListContent.ReadAsync` tries the JSON reader first, as today, and this one on what that rejects,
so every list that loads now still does. This one strips a byte order mark, and decodes as strict UTF-8 first.

When that fails, it takes a Windows code page. The app keeps a list's own bytes and reads them at each start,
so the page can't be the device's of the moment: `lists.json` notes the one of the device's culture,
`TextInfo.ANSICodePage`, as a list is added: 1251 for Russian, and 1252 where a culture has none. An entry from
before this change has none, and takes the device's.

Entries in a row with the same title are gathered before `KnownStations` sees them. A server's number is cut
from a title by one pattern, `\s*\(#\d+(\s*-\s*\d+/\d+)?\)`, and the rest is trimmed: SomaFM writes
`Groove Salad (#1): A nicely…`, and Shoutcast's own playlists `(#1 - 41/500) Station`.

It isn't shared with the player's `Playlists.Entries`, which has other rules for good reason: it takes
relative addresses, goes by the URL's ending, and a title means nothing to it.

*Alternative:* a station for each entry. SomaFM's `.pls` would then add the same station four times.

### An update without stations

`ListSources.CheckAsync` keeps the copy it has when an update holds no stations, in any format, as adding such
a list is refused: a server that restarts can answer with an empty playlist.

## Risks / Trade-offs

- [Two different stations in a row with the same title become one with two streams] → The app plays the
  first, and the second only when it fails. Adding the second by its address only opens the first one's page.
  The way out is another title in the file. Rare, as a list's stations have names to tell them apart.
- [One station's servers with other entries between them show as several stations with one name] → Each plays.
- [A removed list's station that's added again by its address keeps that list's streams and logo, and shows
  `Renamed`] → The typed address is one of its streams. Deleting it and adding it once more gives a station with
  that address alone.
- [A plain text file that starts with an address is taken for a list] → It gives stations named by their
  addresses, and the list can be removed.
- [The code pages need `CodePagesEncodingProvider` registered] → It's part of .NET, so no dependency. That
  Android gives the same code page for a culture as Windows is still to be checked (task 1.3).

## Migration Plan

None. An older app ignores `"added"`, and drops it at its next save.
