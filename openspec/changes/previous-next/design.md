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
- After a first round that failed, `CancelSwitch` either skips or takes the old station back, as below.
- `Deselect` drops the station. When it was the selected one, the position is that of the one before it, so the next
  station played comes after that one, and playing that one itself adds nothing.
- `Select` takes the earlier stations too, and puts them in front also when a station is selected already.

`Player.Previous` and `Player.Next` read the neighbours under the lock, and `PlayPrevious` and `PlayNext` move
the position and play in one step. Every change raises `StateChanged`, which the screens follow already.
Clearing raises it as well.

*Alternative:* a class that follows the player's events, as `RecentStations` does. Those come on another thread,
after the change. Two quick presses, or a press just as a switch is cancelled, would start from an old position.

### Skipping in `CancelSwitch`

`PlayPrevious` and `PlayNext` leave their direction, and the stations that have failed since the press, with the
switch. `Play` leaves none, but notes the place it added. Playing the selected station again changes neither, and
neither does a network change. That one drops the held station's connection, though, so if the round it starts over
fails too, the old station is taken back and nothing more is skipped.

When a first round fails with a direction, `CancelSwitch` moves to the next place to try and starts it, under the
lock that checked that the run hasn't ended. The old station stays held, as it does when the user plays a third
one. `CancelSwitch` takes it back instead when no place is left, when the next one is its own, or when its
session has no `Attempt`. A held station doesn't reconnect, so skipping on without a connection would end in
silence, and the device is probably offline. Without a direction it's taken back, and the place `Play` added is
dropped.

A skip isn't the user's press, so it leaves the volume as it is: `Start` restores it, and a prompt from another
app can be playing. It passes over a deleted station, as `Play` does nothing for one: a skip can come on another
thread between the library's delete and `Deselect`, which would then stop the old station too.

`SwitchCancelled` is raised for each skipped station too, with the number of others that have failed since the
press, and its comment has to say so. `Messages` shows one text at a time, so a message for each alone would be
replaced before it's read when several fail at once. A queue would lag behind what plays, at 4 seconds each.

*Alternative:* dropping each station that fails, so that the next press gets past it. It needs that other press,
and together with skipping, one press while offline could empty the whole order.

### A place that's gone

Deleting a station while one is held moves its place, and so does `Select` with the earlier stations, so the place
is moved with them. The place that `Play` added moves too, also when "Clear" drops those before it. Playing a third
station after Previous drops what's ahead, and the held station's place can be there: then it comes back at the
end. When "Clear" took the place, it comes back as the only one.

### No limit on the order

It holds references to stations the app knows anyway, one for each press.

### The buttons

One component draws both, with a parameter that leaves Next out. In the player bar, CSS hides Next in the phone
layout, as it does the star. `StationView` has them only for the selected station. A disabled button stays in
its place, so Play doesn't move. They need two icons that aren't the arrow of the disclosure rows, which is
named `next` already.

The player raises an event with the two stations, and whether it was a press, whenever Previous, Next, a skip or
the return after one selects another station. On a press on the page of the first, `Shell` navigates to the index
of the second, replacing the entry in the history, and follows from then on. It follows a skip or a return only
then, until the user opens another screen: a page of the second that the user opened themselves stays. The press
alone isn't enough, as a skip comes later. `StateChanged` isn't either: the page of a station played from there
stays when its switch is cancelled. `Shell` follows `StateChanged` for the title of Now playing.

While it follows, `Shell` compares the event's first station with the one it navigated to last, not with the
address: the WebView reports a new address only after the navigation, and a station can fail before that. It then
goes to the station selected by now, as the events of a press and of a skip on another thread can come in either
order.

Until the address has changed, the page that `Shell` leaves keeps its two buttons, though its station is no longer
the selected one. Otherwise they would go and come back at each press, and the keyboard's focus and a quick second
press would be lost. So the player raises this event before `StateChanged`, which draws the page again.

`StationView` and `GroupChips` close an open sheet when their station changes, as `StationSheet` would save what
was typed for the one before to the new one. A `@key` would close it too, but it also replaces the buttons, and the
keyboard's focus would go with them.

The Equalizer screen needs no change: it keeps the station it was opened for. A test pins that, as these are the
first buttons beside it that select another station.

### Clear

The Groups screen clears the library's recent stations first, and then the player's. A save that fails throws
before the second.

## Risks / Trade-offs

- [A station that never answers is skipped only once its attempt times out, and several in a row add up] → The
  old station plays meanwhile, and a press goes on at once.
- [A press just after a skip goes one station further than the user meant] → Next goes back to it.
- [Just after the device goes offline, the old station can still seem connected, so stations that aren't to
  blame are skipped] → They stay in the order, and the old station comes back.
- [`refused-stations` modifies the same requirement of playback] → The change archived second keeps both edits.
- [After a restart the order is that of "Recently played", not that of the presses] → The issue decided so. It's
  the same unless the user went back or played a station twice.
- [Playing an unreachable station after going back drops the ones ahead for good] → The same as with any other
  station the user plays then.

## Migration Plan

None: nothing is stored.
