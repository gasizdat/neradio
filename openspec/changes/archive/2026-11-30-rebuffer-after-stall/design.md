# Design

## Context

Every stream is a decoding channel in one BASS mixer (`BassEngine`). A stream joins the mixer
paused. `TakeOver` plays it once about 4 seconds are buffered (`MixerSource.StartSeconds`, Q30)
and the stream before it has run out or is leaving.

After that start, nothing holds a stream back. `MixerSource` sets a mixtime stall sync on each
channel. With `data == 0` the sync marks the stream run out (`HasRunOut`) and calls `TakeOver`, so
a reconnect's stream can follow it. With `data == 1`, when any audio arrives, it clears the flag,
and the mixer plays that audio at once. A link slower than the stream gives the stutter in
proposal.md.

How full the buffer is, `MixerSource.BufferedSeconds`, is known only inside the engine:
- for a stream BASS decodes (`FileSource`), the push buffer's fill as a share of its 60 seconds
  (see the BASS notes in #8: Opus reports no bitrate);
- for Windows' AAC (`AacSource`), the decoded audio queued in the push stream over its bytes per
  second.

The core sees neither the level nor the stall. Its `Player` knows what the engine doesn't: which
session a stream belongs to, whether its connection is still open (`session.Attempt`), when that
connection ends (`AttemptAsync`'s cleanup), and when the user plays a station, an interruption ends
or the network changes (`Session.Restart`).

There is no engine test project yet. `Neradio.Tests.slnf` holds the core and UI tests only, so the
engine's part is a hand check, as the crossfade's fade was.

## Goals / Non-Goals

**Goals:**
- The engine holds a stalled stream silent until its buffer reaches a level the core gives it, or
  until the core says its connection has ended.
- The level's rule (4, 8, 16, when it starts over) lives in the core, unit-tested on the fake
  engine.
- One code path for both of the engine's stream kinds, in `MixerSource`.

**Non-Goals:**
- A lower-bitrate fallback (Q41).
- Changing the 4-second start, the 10-second loss limit or the 60-second buffer.
- An engine test project (see "Testing the engine").

## Decisions

### The engine rebuffers; the core sets the level
The level must outlive a stream: a reconnect's new stream keeps it, and only the session's events
start it over. So the core keeps the level, and each stream is told the level to wait for at its
next stall.

`IAudioStream` gets:
- `TimeSpan Buffered { get; }`: the audio buffered ahead of what's heard. It's `BufferedSeconds`,
  made public through the seam.
- `TimeSpan RebufferLevel { get; set; }`: the level the stream will wait for at its *next* stall. It
  starts at 4 seconds, so a stream nobody sets behaves as the spec's first stall.
- `TimeSpan? WaitingFor { get; }`: the level the stream waits for *now*, taken from
  `RebufferLevel` at the stall; null while it isn't rebuffering. The player sets `RebufferLevel`
  one step ahead at each stall, so reading it would show 8 while the stream waits for 4.
- `void PlayOut()`: the stream's connection has ended. If it rebuffers, it plays what it has at
  once, and it never rebuffers again.
- `event Action? Stalled` and `event Action? Resumed`, raised off the mixer thread, as `Playing` is.
  `Playing` stays raised once, at the start, so its handler's work (the shown title, the reconnect
  waits' clock) isn't repeated at each resume.

*Alternative:* the engine counts stalls itself per stream. A reconnect would then start the level
over, against the spec's "Level kept across a reconnect", and the rule would sit where no test runs.

### Stalling, in `MixerSource`
In the stall sync, with `data == 0`, it marks the stream run out, counts the stall, and calls
`TakeOver` as now. If the stream is then still the current one, and its connection hasn't ended
(`PlayOut` or `Leave`), it:
- pauses the channel in the mixer (`MixerChanPause`);
- sets `WaitingFor` from `RebufferLevel`, read once, in that sync;
- raises `Stalled`;
- queues a resume check on the thread pool, as below. A write that arrived as the stream stalled
  may have run its check before `WaitingFor` was set, and a whole HLS segment comes in one write,
  so without this check the stream could sit on enough audio until the next segment, 6–10 seconds
  later. The pause comes before `WaitingFor`, so a check can never unpause a stream that the sync
  pauses after it.

A stream that a ready stream has just replaced skips this, as `TakeOver` has made that one current,
and falls silent as now. So does one whose connection has ended.

While it rebuffers, the stream stays run out. A paused channel gets no `data == 1` sync, so nothing
clears the flag early.

`WaitingFor` is read by the mixer thread, the write thread and the screens, so it's stored as a
`long` of ticks, 0 while the stream doesn't rebuffer, written with `Interlocked.Exchange` and read
with `Volatile.Read`. A `TimeSpan?` can't be exchanged atomically and could be read half-written.

### Resuming
The resume check runs after each write (`CheckReady`, outside the gate, in both sources), from the
queued check above, and from `PlayOut` and `Leave`. It resumes a rebuffering stream once
`BufferedSeconds` reaches `WaitingFor`, or at once when the connection has ended:
- it reads the stream's state, then `WaitingFor`, and goes on only if the stream has run out and
  waits;
- it takes the stream back from the state it read with a compare-exchange, and goes on only if
  that succeeds. The state counts the stream's stalls, so the claim fails if another check resumed
  this stall, if the stream stalled again since, or if `TakeOver` claimed it first (below);
- only then it clears `WaitingFor`. Cleared before the claim, the level would be lost when `TakeOver`
  hands the stream back, and the stream would stay paused;
- it sets a volume envelope from 0 to 1 over 0.1 seconds, unpauses the channel and raises
  `Resumed`.

Once the connection has ended, the stream may have nothing left to play. BASSmix raises no stall
sync for a channel unpaused while it's still empty, so a stream marked playing would block `TakeOver`
for good. So on that path the claim takes the stream to a fourth state, playing out, which `TakeOver`
can't claim. After the unpause the stream goes back to run out, unless the `data == 1` sync has
moved it to playing as its audio flowed, and calls `TakeOver`. That move counts as another stall, so
a check that read the state before the claim can't claim the stream again.

The 0.1 seconds are converted to bytes in the mixer's format, as the crossfade's 2 seconds are
(`_fadeBytes`): the engine works them out once with `ChannelSeconds2Bytes(_mixer, 0.1)` and the
stream reads them from it. The source's own format can differ from the mixer's, so converting on the
source's channel would give another length.

The stream starts silent, after a gap, so a 0.1-second rise is enough to avoid a click and too
short to hear as a fade. The channel joins the mixer with `MixerChanNoRampin`, so without the
envelope it would start at full level mid-wave.

*Alternative:* BASS's own `NET_PREBUF` rebuffering. It applies to BASS's own internet streams and
to its playing channels, not to a decoding push stream inside a mixer, which is what every stream
here is.

### `TakeOver` and the resume can't both win
`TakeOver` takes no lock, as it runs in the stall sync too. A check-then-act resume ("still current,
then unpause") could lose a race with it: `TakeOver` reads the stream as run out, the resume
unpauses it, `TakeOver` plays the next stream, and both are heard.

So the run-out flag becomes three states: playing, run out, and replaced. Before it swaps out a
current stream that has run out, `TakeOver` claims it with a compare-exchange from run out to
replaced, and returns if that fails. The resume claims it with a compare-exchange from run out to
playing. Exactly one of them succeeds.

The claim comes before `TakeOver`'s existing compare-exchange on `_next`. If that exchange then
fails, because `Open` has put another stream there, `TakeOver` sets the current stream back from
replaced to run out, so a later `TakeOver` or a resume can still claim it. The other order would
leave `next` in neither slot when the resume wins, and it would never play. For the guard at the
top of `TakeOver`, replaced counts as run out. A leaving stream that hasn't run out needs no claim: it fades
into the next one as now. The `data == 1` sync, for a channel that wasn't paused, moves only from
run out or playing out to playing, by the same compare-exchange.

### The connection's end
A stream that rebuffers when its connection ends would never write again, so it would never reach
its level. It would hold its audio silent, against "Buffered audio while reconnecting", and on HLS
that audio is gone for good, as the next connection goes on after the last segment downloaded.

So the core tells the stream when its connection ends:
- `AttemptAsync`'s cleanup calls `PlayOut` on a connection that's `_audible`, where it already keeps
  that connection's audio playing. Every lost connection passes through there, a network change's
  cancelled one included;
- `Leave`, at a switch with the crossfade on, ends the connection too, and resumes the stream the
  same way. The crossfade spec has the old station play on from its buffer, so a rebuffering one
  plays what it has, then fades into the new one or falls silent.

After either, the stream doesn't rebuffer: when its buffer runs out it falls silent, and a
reconnect's stream takes over as now.

### The player: the level, a Buffering state
`Session` gets `Level`, 4 seconds to start with. `Session.Restart`, which the network change calls,
sets it back to 4 seconds, and a new session (Play, an interruption's end) starts with it.

- In `OnPlaying`, the player sets the new audible stream's `RebufferLevel` to the session's `Level`.
  A reconnect's stream then waits for the level the old one reached.
- On `Stalled`, only from the connection that's both `_audible` and the session's `Attempt`, so
  its connection is open: `Level` doubles, up to 16 seconds, and the stream's `RebufferLevel`
  becomes it. The level is kept, not worked out from a count of stalls, so it can't overflow or wrap
  however long a slow link lasts.
- `NetworkChanged` clears `session.Attempt` along with its restart, under the lock. The dropped
  connection's read ends only once the run is cancelled, after the lock, and `AttemptAsync` clears
  `Attempt` later still. Until then a stall from that connection would count toward the restarted
  level.
- On `Stalled` and `Resumed` alike, from that connection, while the state is `Playing` or
  `Buffering`: the player reads the stream's `WaitingFor` once and takes both the state and its own
  copy of the level from it, `Buffering` when it's set and `Playing` when it isn't.
  - `Raise` queues both events on the thread pool, from different threads, so they can arrive in
    either order. An HLS segment often brings more than 4 seconds at once, so a resume can follow
    its stall within milliseconds. Taking the state from the stream, not from which event came,
    can't leave the player stuck in `Buffering`; only the level depends on the event, and each
    stall raises `Stalled` once.
- A lost connection ends the round as now, and `RunAsync` sets `Reconnecting` over `Buffering`.
  `NetworkChanged` sets `Reconnecting` from `Buffering` as it does from `Playing`.

`PlayerState` gets `Buffering`, between `Playing` and `Reconnecting`. The player exposes, both read
under its lock, as `SleepTimeLeft` is, so they never read a stream that a stop disposes:
- `Buffered`: the audible stream's buffered audio, null while nothing is audible;
- `WaitingFor`: the player's copy of the level while the state is `Buffering`, otherwise null.
  The stream's own `WaitingFor` is cleared by the resume before the player's state changes, so the
  screens never read it directly.

Everything else that lists the player's states treats `Buffering` as `Playing`: the play button
and `PlayerStatus.IsActive` (already true for any state but stopped and unsupported), `End()` and
the sleep timer (already state-blind), `NetworkChanged`, and the media controls below.

The crossfade needs no change beyond `Leave` resuming a rebuffering stream. `_audible` stays set
while `Buffering`, so a switch makes that stream leave, as `Play` does today.

The reconnect waits' 60-second clock (`Settled`) still counts from `Playing` at the connection's
start. A connection that spends part of a minute buffering counts as settled. It played, and its
connection held, which is what the clock is for, and a link that delivers audio for a minute at a
time has no reason to back off. The playback delta modifies "Waits between rounds" to say so.

### What the screens show
`PlayerStatus.Line` gets the buffered audio and the level, and returns `Buffering… 5 / 8 s` for
`Buffering`, in whole seconds rounded down, with the buffered seconds never shown above the level.
The screens read the state, and then the level, without one lock over both, so a render can see
`Buffering` just after the player has left it, with no level. `Line` then shows what it shows for
`Playing`, and the `StateChanged` that follows renders it again. The lamp gets a `buffering` status,
styled like `reconnecting`.

The status line and the indicator change while the player's state doesn't, so they need a tick.
The sleep timer button has one already (`SleepTimer.OnAfterRender`): a one-second timer that runs
only while there's something to count. That moves into `PlayerView` behind a protected
`virtual bool Ticks`:
- `SleepTimer` ticks while the sleep timer runs, as now;
- `PlayerBar` ticks while `Buffering`;
- `StationView` ticks while it shows the buffer.

Now playing shows `Buffer: 23 s` under the status line, on the selected station's page only,
whenever the player's `Buffered` isn't null. That's while it plays, buffers, or reconnects after
some of its audio has played; a first round that fails leaves nothing to count.

`StationView`'s tick runs for as long as a station plays while it's the screen last shown, hours
with the screen off. That's accepted: the mixer already wakes every few milliseconds while audio
plays, and a render a second adds little to it. Stopping it in the background would need the app
to tell the screens when its window hides, a seam of its own for a saving too small to measure.

### The system media controls
Both platforms show a rebuffering station as playing.

As far as we know from Android's system UI source, Android 13 and later draw a buffering session's
play/pause button as a spinner with no action; hand check 4.2 confirms it or rules it out. If so, a
rebuffer at the 16-second level, which can last half a minute, would leave no way to stop the
station from the notification or the lock screen for that long. A headset press on a buffering
session also calls `OnPlay`, as Android's default media button handling counts only `STATE_PLAYING`
as playing, and `OnPlay` plays the station again instead of stopping it. Mapped to playing, the stop
control stays and a headset press stops the station, whichever way the spinner turns out. The app's
own status line shows that it buffers.

*Alternative:* keep reporting buffering, and make `OnPlay` stop the station while the player is
active. That fixes the headset press, the older bug below included, but not the spinner, if it's
there.

Android's `MediaControls` lists the states three times, and `Buffering` joins each:
- `IsActive`, which keeps audio focus and the foreground service. Without it, a rebuffer would
  give up focus and could let Android stop the service with the screen off;
- the wake and Wi-Fi locks (`HoldLocks`), held while connecting, playing or reconnecting;
- `SessionState`, where it maps to `PlaybackStateCode.Playing`, with `Playing` and `Interrupted`.

Windows' `MediaControls` maps it to `Playing`, with `Connecting` and `Reconnecting`.

The headset press while connecting or reconnecting already plays the station again instead of
stopping it, for the reason above. That's a bug of its own, older than this change, and stays out
of it (#73).

### Testing the engine
The strategy (`doc/dev/principles/testing-strategy.md`) plans an engine tier,
`Neradio.Engine.Bass.Tests`, for what the adapter promises, the start level and the switch between
streams included, and rebuffering belongs there. It doesn't exist yet: it needs its test audio,
BASS on its "no sound" device in CI, and a harness that pulls the mixer, for every promise it lists,
not only this one. Building it is a change of its own.

Here the races above are closed by construction, by the compare-exchanges, not by timing a test
could catch: they happen between the mixer thread and a write, and a pull-driven test would seldom
reach them either. What the engine does, the pause, the level, the fade and the switch, is checked
by hand on both platforms through a throttling proxy (tasks), as the crossfade's fade was.

## Risks / Trade-offs

- [Pausing a channel from inside its own mixtime stall sync] → `TakeOver` already changes a
  channel's flags from the same sync (`Play`), and works on both platforms. The hand check confirms
  the pause holds.
- [`FileSource`'s level is BASS's estimate of 60 seconds, so its seconds are approximate for
  Opus] → The level is a threshold, not a clock. Being a second off changes the pause by a second.
- [A slow link with a burst every few seconds could reach the level from one burst, so a stall is
  shorter than the level suggests] → That's correct: the level counts audio, not time.
- [A switch while rebuffering brings the old station back for the seconds it has buffered] → That's
  the crossfade's old station playing on from its buffer, as its spec says.
- [The Android 13 spinner is unconfirmed here, and in any case how its system UI draws a buffering
  session, not a documented promise] → Mapping to playing doesn't depend on it. Hand check 4.2
  confirms the stop button and the headset press while rebuffering, and notes what Android draws
  while the station connects.
- [The fake engine can't prove the mixer's behavior] → The engine part is hand-checked on both
  platforms, on a stream throttled below its bitrate (tasks).

## Migration Plan

None: no stored data changes.
