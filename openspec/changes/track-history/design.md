# Design

## Context

`Player.TitleChanged` is raised for each title that counts as a change, as it's heard, on any thread and
outside the player's lock. It carries only the title, and its one subscriber is the debug log. The last
title is forgotten when the user plays a station, so a stop and a play within a song raise it again.

`UserLibrary` writes `library.json` whole at each change, and tells the user when it can't.

The concept demo has a "Heard on this station" section on the station's page.

## Goals / Non-Goals

**Goals:** the titles the user heard, on the page where they'd look for them.

**Non-Goals:**

- Histories that stations publish, which each need their own protocol (Q22).
- Playing earlier tracks (UC7, deferred by Q21).
- A list over all stations, searching, exporting, and links to music services.

## Decisions

### The event carries the station

`TitleChanged` becomes `Action<Station, string>`, with the station taken under the player's lock beside the
title. A handler that read `Player.Station` could see the next station already, and note a title under the
wrong one.

### `TrackHistory` in Core, with its own file

It subscribes to the player, takes each title to the UI's thread through `IUiThread`, and raises `Changed`.
It's started where `StartupUpdates` is.

It keeps `history.json` beside `library.json`:

```json
{"version": 1, "stations": [
  {"id": "…", "name": "Jazz Lounge", "streams": ["https://a.example/live"],
   "titles": [{"at": "2026-12-23T19:04:00Z", "title": "Artist A - Song 1"}]}
]}
```

The newest station comes first, each written as `library.json` writes its copies, with the ID and the
streams it has now. Once the library has loaded, each stored station is looked up among the known ones by
`KnownStations`' own matching, without making it known, so a history follows its station by the same rules
as a group. While playing, histories are kept by the `Station` itself. A stored station that matches none
is dropped, unless the app lists the starter list, or a list's copy couldn't be read at this start: then
it's kept as it was read, and looked up again on `ListsChanged`. When a stored station has gained an ID, the
file is written at once, as a later catalog may no longer share an address with it.

A recent station (#144) matches too: `library.json` keeps it when its list is gone, and "Recently played" still
leads to its page. Once own stations (#145) are built, deleting one deletes its history at once.

A file that can't be parsed, or has another `version`, is renamed, as `library.json` is. One that can't be
opened stays, and nothing is written in that run.

*Alternative:* in `library.json`. It would then be rewritten every few minutes while a station plays, with
the user's groups in it, and a failed write would have to be told apart from one the user should know of.

### One write for each title

A title comes every few minutes, and the file stays at a few hundred kB, so it's written at once and
whole. Nothing is lost when Android ends the app. The write runs off the UI's thread, one at a time.

### The page

`StationView` shows the section last, under "About". The times are in the device's own zone and format.

## Risks / Trade-offs

- [A station that alternates its name with the title fills its history with it] → Only the newest title is
  compared, so a repeat after another title is listed. It's what the station reported.
- [A station that always sends the same title gets one entry for each play more than an hour apart] → That's
  when it was heard.
- [A song that starts on the old station during a switch that's then cancelled isn't listed] → The player
  shows its title when the station comes back, but doesn't count it as a change (playback).
- [The history shows what the user listens to] → The app sends it nowhere, it can be cleared by station, and
  it goes with its station. Android's own backup, when the user has it on, copies the app's files to their
  Google account, this one with the groups. Leaving it out would lose it on a new phone.

## Migration Plan

None: without a file, the history is empty.
