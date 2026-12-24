# Design

## Context

`Player.Station` is null until the first `Play`, and nothing stores it. The player bar, Now playing, the
pane on wide windows and both platforms' `MediaControls` already show a station that's selected and
stopped, as after a Stop.

`UserLibrary` keeps the user's groups, names, logos and equalizer settings in `library.json`: a copy of
each station they refer to, and the groups as indexes into those copies. Its changes come on the UI's
thread, are written atomically, and are undone when the write fails. `StartupUpdates.RunAsync` runs once
at start, off the UI's thread: it waits for the library to load, and then checks the catalog and the
lists, handing each change to `IUiThread`.

`Player.StateChanged` comes on any thread, and for each new title too.

## Goals / Non-Goals

**Goals:** the recent stations stored with the user's other data, and the last one selected at start,
through the paths that exist.

**Non-Goals:**

- Playing at startup, as a setting or otherwise.
- A headset's Play starting the app when it isn't running. Android can do that through a media button
  receiver, and its "resume" player in Quick Settings through a media browser service. Both start the
  app in the background, which needs tests of its own on the phone.
- When, or for how long, a station played. Track history is #12.

## Decisions

### In `library.json`, as indexes

`library.json` gets `"recent": [3, 0]`: indexes into its `stations`, the latest first, as a group's.
`UserLibraryFile.Write` adds the recent stations to the copies it writes. The array is optional: a file
without one has no recent stations, and an index that's no station is skipped, as a group's is. The
version stays 1. An older app ignores the array, and drops it at its next save.

So a station keeps its list's own name beside the user's, matches the lists by the same rules as a
group's, and a station that has left every list still plays.

*Alternative:* a file of its own, written with `StationListWriter`. It would keep the plays out of the
user's more precious file. But that writer stores the name the app shows, so a renamed station would
lose its own name, and it would need its own loading, matching and failure handling. A play writes
`library.json` about as often as a star does, and the write is atomic.

### `UserLibrary` owns the list, and `RecentStations` follows the player

`UserLibrary` gets `Recent`, `AddRecent(station)` and `ClearRecent()`, which save as its other changes
do. `AddRecent` does nothing for the station that's already first. `IsInUserData`, which decides what
Browse lists after the lists' stations, doesn't look at the recent ones.

A small `RecentStations` in `Neradio.Core` has one method, `Start`, which `StartupUpdates` calls through
`IUiThread` once the library has loaded, before the catalog's check, which can take minutes. It selects
the first recent station, and only then subscribes to `StateChanged`, so no play is saved over data that
hasn't been read. If a station plays already by then, it's recorded at once.

This is the first `IUiThread` call that can come before the app has a window: the library can load in a few
tens of milliseconds, while today's first call waits for a download. On Windows, MAUI's `MainThread`, which
`UiThread` uses, throws until there's a window. The exception would end the start-up work unseen, so a new user
would never get the catalog. `UiThread` therefore takes `Dispatcher.GetForCurrentThread()` in its constructor,
which runs on the UI's thread as `App` is created with `StartupUpdates`, and hands its actions to that.

On each `StateChanged` it hands the UI's thread a look at the player:

- `Playing`, and the station isn't the one noted: note it and call `AddRecent`. A
  `SaveFailedException` is dropped, as the user made no change.
- `Stopped` or `Unsupported`: forget the one noted, so that playing the same station again after "Clear"
  records it. Not on `Connecting`, which a cancelled switch and the end of a call go through as well: the
  station would be recent again though the user didn't play it.

A title, a rebuffer or a reconnect changes nothing, as the station is noted. A cancelled switch goes
from `Connecting` back to `Playing` with the old station, which is still the one noted.

*Alternative:* record in `Player.Play`. It would also record stations that can't be reached, so the next
start could select one that never plays.

### `Player.Select`

`Select(Station)` sets the station when none is selected yet, checked under the player's lock, and
raises `StateChanged`. The state stays `Stopped`. The check matters: the screens load at the same moment
as the start-up work, so the user can press Play first.

Both platforms' `MediaControls` are created before the start-up work runs, and follow the event. On
Android the session gets the station's name and a play button, and no notification is posted: a stopped
station's is posted only while one is shown. On Windows the controls are enabled with a stopped station.
The logo is loaded from the network then, as the screens load it too.

Both `MediaControls` load a station's logo once, and keep none when that fails. Until now a station was chosen
on the page, so the page was there. At start it may not be, to draw an SVG logo, and the device may be offline.
So they load the logo again when the state becomes `Connecting` and none is shown for a station that has one.

### Under the groups on the Groups screen

The section comes after the group cards: a heading with the "Clear" button, and at most 20
`StationRow`s, each with `Star` and `PlayButton`, as Browse's rows. So few rows need no `Virtualize`.
A row's link goes by the station's index as the page opened, as on a group's page: a station the user can
play is known before the page opens.

*Alternatives:*

- **A row of stations at the top of Browse.** The closest to hand, but Browse's head, its compact search
  bar and its restored scroll position depend on the head's height, which would then change with each
  play (#141, #143).
- **A screen of its own, opened from a card among the groups.** A tap more, and the card would look like a
  group that can't be renamed or exported.
- **On Now playing, under the station.** Track history (#12) goes there in the concept demo.

## Risks / Trade-offs

- [With many groups, the section is below the fold on the phone] → The last station is in the
  mini-player anyway. The section can move above the groups if that turns out to matter.
- [On Windows, a stopped neradio now shows in the media controls from the start, and can take the media
  key from another app] → A player that plays keeps the key. With that player paused, the key plays neradio
  once neradio has started, unless the other player's window is in front (task 4.2). The owner kept it so, as
  the user has just opened neradio. The alternative, no media controls until a station plays, would leave the
  key without effect after a start.
- [On Android, a headset's button may start another player] → It goes to the app that played last, also with
  neradio open in front. A reboot makes Android forget it, and the button then went to the other player the
  phone had, until neradio plays (task 4.2).
- [Each start loads the last station's logo, also on mobile data] → One picture, which the mini-player
  shows anyway.
- [App tests that restart the app expect nothing selected] → They're found by the full run (task 4.1).

## Migration Plan

None. An existing `library.json` has no recent stations, so the first start after the update selects
none.
