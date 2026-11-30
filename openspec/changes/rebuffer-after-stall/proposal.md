# Proposal

## Why

On a connection that delivers audio slower than the stream plays it, the station stutters: a
fraction of a second of sound, a fraction of silence, over and over. Playback starts only once 4
seconds are buffered (Q30), but after the buffer runs out it resumes as soon as any audio arrives,
plays it, and runs out again. Tested in the wild, this is far worse to listen to than a few longer
pauses, and the app gives no sign of why it happens (#72).

## What Changes

- **Rebuffering after a stall.** When the playing station's buffer runs out while its connection is
  still open, the station falls silent and waits until enough audio is buffered again, then plays on
  with a short fade-in instead of a click.
- **The level it waits for rises on a bad link.** The first stall waits for 4 seconds of audio, the
  same as the start (Q30). Each further stall doubles it, up to 16 seconds: 4, 8, 16, 16, … It
  starts over at 4 seconds when the user plays a station, when the station plays again after an
  interruption, and when the network changes. It doesn't come down while the station plays: once
  the link is good again, nothing stalls, so a raised level costs nothing, and it only matters if the
  link turns bad again.
  - Why this shape: when the link brings audio at a fraction *r* of the stream's rate, the share of
    time the station is heard is *r* whatever the level. The level only decides the rhythm: a pause
    of about level ÷ *r*, then level ÷ (1 − *r*) of audio. At *r* = 0.7, 4 seconds gives 6-second
    pauses every 13 seconds; 16 seconds gives 23-second pauses every 53 seconds. No fixed level
    suits both a slightly slow link and a badly slow one, so it rises with each stall instead.
  - The 16-second cap keeps the longest pause near half a minute on a link at half the stream's
    rate, the owner's limit.
- **A Buffering state.** While the station waits to play on, the status line says it's buffering,
  with how much audio it has out of what it waits for, such as `Buffering… 5 / 8 s`. Android's media
  session reports it as buffering, as it does for connecting.
- **A buffer indicator.** Now playing shows how many seconds of audio are buffered ahead, while the
  station plays, buffers or reconnects. It shows seconds, not a share of the buffer: live servers
  rarely fill the 60-second buffer (Q30), so a percentage would always look low. This is #61's
  "detail in Now playing", and like #61 it stays out of the system media controls.
- **Unchanged:** a connection still counts as lost after 10 seconds with no data, and its
  replacement still starts at 4 seconds. A station that plays out while another one takes over
  (the crossfade) doesn't rebuffer: it downloads nothing more, so it falls silent as now.

Where the indicator shows is this proposal's own choice, for review: Now playing, which holds the
station's details, and not the player bar or the mini-player, which show only the Buffering status
line. The owner may want it in the player bar's readout too.

A link that dies outright also raises the level: the buffer usually runs out before the 10-second
limit counts the connection as lost, so that stall counts too. After a few tunnels on cellular,
with no network change between them, the station waits for 16 seconds at each stall until the user
plays it again. That follows from "nothing else lowers it", but the 16-second cap was chosen with
slow links in mind, so it's noted here for review.

A link slower than the stream can only be heard in full on a lower-bitrate stream. That's Q41,
which stays open, with its default of not in the first version.

User story: Feature 5, "A buffer rides out short drops". No open question is settled; Q30's start
level of 4 seconds now applies after a stall too, and Q41 is unchanged.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: new requirements for the wait and its fade-in ("Rebuffering after a stall"), for
  a rebuffering station counting as playing everywhere else, for the rising level ("Rebuffering
  level"), and for buffering in the system media controls.
- `app-shell`: "Status line" gains the Buffering state, with its progress.
- `now-playing`: a new requirement, "Buffered audio", for the indicator.

## Impact

- **`Neradio.Core`:** the engine seam reports a stream's buffered audio, its stall and its return,
  and takes the level to wait for at the next stall. The player keeps the level per session, raises
  it at each stall, starts it over where the reconnect waits start over, and adds a Buffering state.
- **`Neradio.Engine.Bass`:** a stream that stalls while it's the current one pauses in the mixer
  and stays run out, so a reconnect's stream can still take over, until its buffer reaches the
  level; then it fades in and plays on. Both the BASS-decoded streams and Windows' AAC get it.
- **`Neradio.UI`:** the status line's Buffering text and the Now playing indicator, refreshed at
  least once a second while on screen.
- **`Neradio.App`:** Android's media session maps Buffering to its buffering state; Windows' media
  controls keep showing it as playing.
- No new dependency.
