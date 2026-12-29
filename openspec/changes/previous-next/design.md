# Design

## Context

`Player.Play` is the one way a station starts for the user: from a row, a page, the player bar and the media
controls. Under the player's lock it either starts a session, holding the old station's, or takes the held one
back when it's the station asked for. When the new station's first round fails, `TakeBack` selects the old one
again on any thread, and `SwitchCancelled` follows outside the lock.

`RecentStations.Start` selects the last recent station. "Recently played" is a list without repeats, whose order
changes as a station is heard, so it can't hold a position.

## Goals / Non-Goals

**Goals:** one quick way back, and forward again, that means the same everywhere.

**Non-Goals:** stepping through a group or a list; playlist items (#11); media keys, headset buttons and the
media notification; keeping the position over a restart.

## Decisions

### The player keeps the order

`PlayedStations`, a small class in Core with no lock of its own, holds an array of stations and a position.
`Player` owns it, and changes it only under its lock, in the same step as the selected station:

- `Play` adds the station after the position and drops what's ahead, unless it's the station at the position.
- `Hold` remembers the old station's place, and `TakeBack` returns to it, unless `PlayPrevious` or `PlayNext`
  took the station back: then the place is the one they moved to, as the old station can be at both.
- The first round's failure also drops the new station, when the taken-back state isn't `Reconnecting`.
- `Deselect` drops the station. When it was the selected one, the position is after the one before it, so the next
  station played comes there.
- `Select` takes the earlier stations too, and puts them in front also when a station is selected already.

`Player.Previous` and `Player.Next` read the neighbours under the lock, and `PlayPrevious` and `PlayNext` move
the position and play in one step. Every change raises `StateChanged`, which the screens follow already.
Clearing raises it as well.

*Alternative:* a class that follows the player's events, as `RecentStations` does. Those come on another thread,
after the change. Two quick presses, or a press just as a switch is cancelled, would start from an old position.

### A place that's gone

Dropping stations while one is held moves its place, so the place is moved with them. When "Clear" took it, the
old station comes back as the only one. The new station can't be the old one, so dropping it never drops the
place.

### No limit on the order

It holds references to stations the app knows anyway, one for each press.

### The buttons

One component draws both, with a parameter that leaves Next out. In the player bar, CSS hides Next in the phone
layout, as it does the star. `StationView` has them only for the selected station. A disabled button stays in
its place, so Play doesn't move. They need two icons that aren't the arrow of the disclosure rows, which is
named `next` already.

On a page at `stations/{index}`, a press also navigates to the selected station's index, replacing the entry in
the history. `Shell` follows the player's `StateChanged` for the title of Now playing.

The Equalizer screen needs no change: it keeps the station it was opened for. A test pins that, as these are the
first buttons beside it that select another station.

### Clear

The Groups screen clears the library's recent stations first, and then the player's. A save that fails throws
before the second.

## Risks / Trade-offs

- [A drop-out of the new station alone drops it, though it would work a minute later] → It's still under
  "Recently played" if it was heard before, and in its list.
- [Just after the device goes offline, the old station can still seem connected, so a station that isn't to
  blame is dropped] → Only while its buffer lasts, one for each press that fails.
- [After a restart the order is that of "Recently played", not that of the presses] → The issue decided so. It's
  the same unless the user went back or played a station twice.
- [Playing an unreachable station after going back drops the ones ahead for good] → The same as with any other
  station the user plays then.

## Migration Plan

None: nothing is stored.
