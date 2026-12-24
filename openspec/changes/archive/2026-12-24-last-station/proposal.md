# Proposal

## Why

The app forgets what was playing. After a restart nothing is selected, so the player bar says that
nothing is playing, and the user has to find their station again among the catalog's 18,000 or so
(#144). A station they liked but didn't star is as hard to find again. It's the first row of build
stage 4 (#148).

## What Changes

- The app keeps the 20 stations that played most recently, the latest first, each once.
- At start, the latest one is selected and stopped, so one press of Play in the app tunes in. A headset's
  button on Android does too, while neradio is the app that played last since the phone was turned on, and
  so does the media key on Windows, unless another player plays or has the window in front. The app never
  starts playing by itself.
- The Groups screen lists the recent stations under the groups, as "Recently played", each with its
  star and its play button. A "Clear" button empties the list.
- A station counts once its audio plays. One that couldn't be reached doesn't.

It covers a feature that the brief lacks, which this change adds to `UserStory.md` as Feature 14. It
settles no open question, and it leaves Q17 as it is: "Recently played" isn't a group, so Favorites
stays the only built-in one.

These choices are proposed here for the owner's review:

- **Where the list shows.** Groups is one tap from anywhere on the phone, and Browse's list, search bar
  and scrolling stay as they are. The alternatives are in the design.
- **20 stations.**
- **"Clear" also forgets the last station**, so the next start selects none, unless a station has
  played since.
- **No "play at startup" setting.** One press does it, and sound that starts by itself can surprise.

## Capabilities

### New Capabilities

- `recent-stations`: which stations the app remembers as recently played, the one it selects at start,
  and where the user sees and clears them.

### Modified Capabilities

None. What the player bar, Now playing and the system media controls show for a selected, stopped
station is already specified, and now applies from the start of the app.

## Impact

- `Neradio.Core`: `library.json` gains the recent stations; `Player` can select a station without
  playing it; the start-up work selects the last one and then follows the player.
- `Neradio.UI`: the "Recently played" section on the Groups screen.
- `Neradio.App`: `UiThread` works before the first window exists, and both `MediaControls` load a logo again
  that didn't load at start.
- Tests: Core, UI, and app tests on Windows and the phone.
- No new dependency.
