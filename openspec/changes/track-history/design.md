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
`StartupUpdates` starts it right after `RecentStations`, once the library has loaded. It reads the file first,
and only then, on the UI's thread, subscribes and notes the title that shows already. So a title can't be
written over a file that hasn't been read, and one that came before isn't missed.

It keeps `history.json` beside `library.json`:

```json
{"version": 1, "stations": [
  {"id": "…", "name": "Jazz Lounge", "streams": ["https://a.example/live"],
   "titles": [{"at": "2026-12-23T19:04:00Z", "title": "Artist A - Song 1"}]}
]}
```

The newest station comes first, each written as `library.json` writes its copies, with the ID and the
streams it has now. Each stored station is looked up among the known ones by `KnownStations`' own matching,
which gives a station without an ID the stored one, but a station that matches none isn't made known. So a
history follows its station by the same rules as a group. While playing, histories are kept by the `Station`
itself. Two stored ones that match the same station become one, by time, with the newest 100 titles.

A stored station that matches none is dropped, unless the app lists the starter list, a list's copy couldn't be
read at this start, or a `library.json` or `lists.json` that was set aside is still there, as the sweeps of
pictures and of lists' copies check. Then it's kept as it was read, and looked up again on `ListsChanged`.

After each such look, the file is written if it would differ from what was read. A dropped history would
otherwise be back once its list is added again, and a later list may share neither the ID nor an address with
what's stored.

A recent station (#144) matches too: `library.json` keeps it when its list is gone, and "Recently played" still
leads to its page. So will the user's own stations (#145), which `library.json` keeps as well, and deleting one
will delete its history at once.

A file that can't be parsed, or has another `version`, is renamed, as `library.json` is. One that can't be
opened stays, and every write in that run counts as one that can't be saved.

*Alternative:* in `library.json`. It would then be rewritten every few minutes while a station plays, with
the user's groups in it, and a failed write would have to be told apart from one the user should know of.

### One write for each title

A title comes every few minutes, and the file stays at a few hundred kB, so it's written at once and
whole, on the UI's thread, as `library.json` is. Nothing is lost when Android ends the app. A write that fails
throws `SaveFailedException`: "Clear" undoes its change and leaves the message to `Messages.Save`, and a title
drops it.

*Alternative:* writes on another thread, one after another. "Clear" would need a way of its own to report a
failure, and a title's write that's still waiting could bring back what was cleared.

### The page

`StationView` shows the section last, under "About". The times are in the device's own zone and format.

## Risks / Trade-offs

- [A station that alternates its name with the title fills its history with it] → Only the newest title is
  compared, so a repeat after another title is listed. It's what the station reported.
- [A station that always sends the same title gets one entry for each play more than an hour apart] → That's
  when it was heard.
- [A song that starts on the old station during a switch that's then cancelled isn't listed] → The player
  shows its title when the station comes back, but doesn't count it as a change (playback).
- [Each title's write holds the UI's thread for a moment] → It's timed on the phone with a full history
  (task 1.2).
- [A station that the catalog leaves out for a while loses its history] → The catalog leaves out a station that
  failed IPRD's last stream check, and has it back under the same ID once it passes. A station in a group, or
  among the 20 recent ones, keeps its history.
- [The history shows what the user listens to] → The app sends it nowhere, it can be cleared by station, and
  it goes with its station. Android's own backup, when the user has it on, copies the app's files to their
  Google account, this one with the groups. Leaving it out would lose it on a new phone.

## Migration Plan

None: without a file, the history is empty.
