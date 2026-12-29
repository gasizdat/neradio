# Proposal

## Why

After a switch to another station there's no quick way back. A user who pressed the wrong station, or tried one
and didn't like it, has to find the last one again (#176).

## What Changes

- **"Previous" and "Next" beside the play button.** Previous plays the station played before this one. Next goes
  forward again after a Previous. After A, B and C, Previous plays B, then A, and Next plays B, then C.
- **They follow what was played,** not the list on screen. Playing another station after going back drops the
  ones ahead, as a browser's history does.
- **Going back while a new station still connects** cancels the switch, and the old one plays on with no gap.
- **After a restart** the played stations come from "Recently played", with the last one selected.

It extends no use case of the user story: it's a user's request. It settles no open question. Playlists (UC5,
#11) will use the same two buttons, and this change leaves how to #11.

The issue has these decided: one pair of buttons, the order in memory only, and "Recently played" as it is.
These choices are proposed here for the owner's review:

- **A station counts as played once it's pressed,** not once it's heard. Otherwise two quick presses of Previous
  from C would never get to A.
- **A station that can't be reached is dropped** when the switch to it is cancelled, so the next Previous goes
  past it. It isn't dropped when the old station has lost its own connection too: the device is probably
  offline, and the stations aren't to blame.
- **Without an old station to go back to, nothing is dropped.** The app reconnects to the one that was pressed,
  as now, and Previous and Next still work.
- **While playback is stopped, a press plays the station,** rather than only selecting it.
- **The phone's mini-player has only Previous.** Now playing, one tap away, has both.
- **On the selected station's own page, the page follows** to the station that Previous or Next plays. If it
  stayed, the buttons would go from under the user's finger, and a quick second press would hit Play. When that
  station then can't be reached, its page stays open while the old one plays on.
- **Playing another station after going back drops the ones ahead for good,** also when it can't be reached.
- **"Clear" under "Recently played" clears these too,** all but the selected station. A deleted station goes
  from them.
- **The system media controls, media keys and headset buttons are left out** at first.

## Capabilities

### New Capabilities

- `played-stations`: the order in which stations were played, going back and forward in it, and the two buttons.

### Modified Capabilities

None. The buttons add to the player bar, the station page and Now playing, and change no requirement of theirs.

## Impact

- `Neradio.Core`: `Player` keeps the played stations, and `RecentStations` gives it those of the last run.
- `Neradio.UI`: the two buttons, on `PlayerBar` and `StationView`; "Clear" on Groups; the phone's top bar, whose
  title on Now playing must now follow the selected station.
- Tests: Core, UI, and app tests on Windows and the phone.
- Nothing new is stored, and there's no new dependency.
- `refused-stations`, still to be implemented, changes some of the same screens' requirements, and none of those
  here.
