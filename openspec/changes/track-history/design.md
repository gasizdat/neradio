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
  {"id": "…", "stream": "https://a.example/live",
   "titles": [{"at": "2026-12-23T19:04:00Z", "title": "Artist A - Song 1"}]}
]}
```

The newest station comes first. A station is found by its ID when both have one, and otherwise by its
normalized primary stream (`StreamUrl`).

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
- [A song that starts on the old station during a switch that's then cancelled isn't listed] → The player
  shows its title when the station comes back, but doesn't count it as a change (playback).
- [The history shows what the user listens to] → It stays on the device, and can be cleared by station.

## Migration Plan

None: without a file, the history is empty.
