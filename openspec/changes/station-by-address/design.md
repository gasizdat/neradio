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
page's note asks for both.

The station has no ID. "A station without an ID takes the matching entry's ID" (station-lists) already
covers the day it joins the catalog.

*Alternative:* a list file of the user's own, under `lists/`. The lists' code never changes a list's
content, and Station lists would show a list that isn't from anywhere.

### Adding goes through `KnownStations`

`UserLibrary.AddStation(address, name)` first looks for a known station with that address. One that
Browse lists is returned as it is, and the sheet opens its page. One that's known but no longer listed,
as after a list's removal, is marked as added, under its own name with the typed one as the user's name.

### Deleting

`UserLibrary.DeleteStation` takes the station out of the added ones and out of every group, clears its
name, logo and equalizer, and saves once, undoing all of it when the write fails. The station stays in
`KnownStations` until the app exits, as a removed list's do, so indexes keep their meaning: its page
then says that it was deleted. Once the last stations (#144) and the track history (#12) are built, a deleted
station leaves both.

The player gives up a deleted station by a new `Player.Deselect(station)`, which stops it and sets
`Station` to null if it's the selected one. Both platforms' `MediaControls` return early without a
station today, so they need to take the session's metadata and the notification down.

*Alternative:* leave the deleted station selected and stopped, with no work in the media controls. But
the mini-player would then offer a station that's in the app nowhere else.

### One reader for playlist files, in `Stations`

`PlaylistFileReader.TryRead(bytes, out stations)` sits beside `StationListReader` and yields the same
`Station[]`. `ListContent.ReadAsync` tries the JSON reader when the text starts with `{`, and this one
otherwise. It strips a byte order mark, and decodes as strict UTF-8 first. When that fails, it takes the code
page of the device's culture, `TextInfo.ANSICodePage`: 1251 for Russian. Where a culture has none, it's 1252.

Stations with the same title are gathered by title before `KnownStations` sees them. The number of a
server is cut from a title by one pattern, `\s*\(#\d+[^)]*\)`: SomaFM writes `Groove Salad (#1): A
nicely…`, and Shoutcast's own playlists `(#1 - 41/500) Station`.

It isn't shared with the player's `Playlists.Entries`, which has other rules for good reason: it takes
relative addresses, goes by the URL's ending, and a title means nothing to it.

*Alternative:* a station for each entry. SomaFM's `.pls` would then add the same station four times.

## Risks / Trade-offs

- [Two different stations with the same title become one with two streams] → The app plays the first, and
  the second only when it fails. Rare, and a wrong guess loses nothing that can't be added by address.
- [A plain text file that starts with an address is taken for a list] → It gives stations named by their
  addresses, and the list can be removed.
- [The code pages need `CodePagesEncodingProvider` registered] → It's part of .NET, so no dependency. That
  Android gives the same code page for a culture as Windows is still to be checked (task 1.1).

## Migration Plan

None. An older app ignores `"added"`, and drops it at its next save.
