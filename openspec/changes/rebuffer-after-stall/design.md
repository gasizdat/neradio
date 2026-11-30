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
session a stream belongs to, whether its connection is still open (`session.Attempt`), and when the
user plays a station, an interruption ends or the network changes (`Session.Restart`).

There is no engine test project yet. `Neradio.Tests.slnf` holds the core and UI tests only, so the
engine's part is a hand check, as the crossfade's fade was.

## Goals / Non-Goals

**Goals:**
- The engine holds a stalled stream silent until its buffer reaches a level the core gives it.
- The level's rule (4, 8, 16, when it starts over) lives in the core, unit-tested on the fake
  engine.
- One code path for both of the engine's stream kinds, in `MixerSource`.

**Non-Goals:**
- A lower-bitrate fallback (Q41).
- Changing the 4-second start, the 10-second loss limit or the 60-second buffer.
- An engine test project. It's worth having, but it's a change of its own.

## Decisions

### The engine rebuffers; the core sets the level
The level must outlive a stream: a reconnect's new stream keeps it, and only the session's events
start it over. So the core keeps the count of stalls, and each stream is told the level to wait for
at its next stall.

`IAudioStream` gets:
- `TimeSpan Buffered { get; }`: the audio buffered ahead of what's heard. It's `BufferedSeconds`,
  made public through the seam.
- `TimeSpan RebufferLevel { get; set; }`: the level the stream will wait for at its *next* stall. It
  starts at 4 seconds, so a stream nobody sets behaves as the spec's first stall.
- `TimeSpan? WaitingFor { get; }`: the level the stream waits for *now*, taken from
  `RebufferLevel` at the stall; null while it isn't rebuffering. The screens show this one. The
  player sets `RebufferLevel` one step ahead at each stall, so reading it would show 8 while the
  stream waits for 4.
- `event Action? Stalled` and `event Action? Resumed`, raised off the mixer thread, as `Playing` is.
  `Playing` stays raised once, at the start, so its handler's work (the shown title, the reconnect
  waits' clock) isn't repeated at each resume.

*Alternative:* the engine counts stalls itself per stream. A reconnect would then start the level
over, against the spec's "Level kept across a reconnect", and the rule would sit where no test runs.

### Stalling, in `MixerSource`
In the stall sync, with `data == 0`, it marks the stream run out and calls `TakeOver` as now. If
the stream is then still the current one and not leaving, it:
- pauses the channel in the mixer (`MixerChanPause`);
- sets `WaitingFor` from `RebufferLevel`, read once, in that sync;
- raises `Stalled`.

A leaving stream skips this and falls silent as now. So does one that a ready stream has just
replaced, as `TakeOver` has made that one current.

While it rebuffers, the stream stays run out. A paused channel gets no `data == 1` sync, so nothing
clears the flag early. A reconnect's stream that becomes ready then takes over as it does today,
and the core disposes the old one in `OnPlaying`.

### Resuming, from the write path
`CheckReady` already runs after each write, outside the gate, in both sources. It gets a second
case: if the stream rebuffers and `BufferedSeconds` has reached `WaitingFor`, it:
- clears the run-out flag and `WaitingFor`;
- sets a volume envelope from 0 to 1 over 0.1 seconds (`FadeIn`, the crossfade's `Fade`);
- unpauses the channel and raises `Resumed`.

The stall sync and the write run on different threads. `WaitingFor` is set only in the sync and
cleared with an `Interlocked` exchange in `CheckReady`, so one stall gets one resume.
`TakeOver` can make the stream not current while it rebuffers, and so can `Leave`. The resume
checks for both and doesn't happen then.

The stream starts silent, after a gap, so a 0.1-second rise is enough to avoid a click and too
short to hear as a fade. The channel joins the mixer with `MixerChanNoRampin`, so without the
envelope it would start at full level mid-wave.

*Alternative:* BASS's own `NET_PREBUF` rebuffering. It applies to BASS's own internet streams and
to its playing channels, not to a decoding push stream inside a mixer, which is what every stream
here is.

### The player: counting stalls, a Buffering state
`Session` gets `Stalls`, the count since the level last started over. `Session.Restart`, which the
network change calls, sets it to 0, and so does a new session (Play, an interruption's end). The
level is `min(4 s × 2^Stalls, 16 s)`.

- In `OnPlaying`, the player sets the new audible stream's `RebufferLevel` from the session's
  count. A reconnect's stream then waits for the level the old one reached.
- On `Stalled`, only from the connection that's both `_audible` and the session's `Attempt`, so
  its connection is open: `Stalls` goes up by 1, and the stream's `RebufferLevel` becomes the next
  level. A stall during `Reconnecting`, from a lost connection that plays out its buffer, is
  neither counted nor shown.
- On `Stalled` and `Resumed` alike, from that connection, while the state is `Playing` or
  `Buffering`: the state is taken from the stream, `Buffering` when its `WaitingFor` is set and
  `Playing` when it isn't.
  - `Raise` queues both events on the thread pool, from different threads, so they can arrive in
    either order. An HLS segment often brings more than 4 seconds at once, so a resume can follow
    its stall within milliseconds. Taking the state from the stream, not from which event came,
    can't leave the player stuck in `Buffering`; only the count depends on the event, and each
    stall raises `Stalled` once.
- A lost connection ends the round as now, and `RunAsync` sets `Reconnecting` over `Buffering`.

`PlayerState` gets `Buffering`, between `Playing` and `Reconnecting`. The player exposes:
- `Buffered`: the audible stream's buffered audio, null while nothing is audible;
- `WaitingFor`: the audible stream's `WaitingFor`, the level it waits for while it's `Buffering`.

Everything else that lists the player's states treats `Buffering` as `Playing`: the play button
and `PlayerStatus.IsActive` (already true for any state but stopped and unsupported), `End()` and
the sleep timer (already state-blind), and the media controls below.

The crossfade needs no change. `_audible` stays set while `Buffering`, so a switch makes that
stream leave, as `Play` does today. It's paused and run out, so the new station starts without a
fade once it's ready, as the crossfade spec says for a buffer that ran out. Being leaving, it
doesn't resume.

The reconnect waits' 60-second clock (`Settled`) still counts from `Playing` at the connection's
start. A connection that spends part of a minute buffering counts as settled. It played, and its
connection held, which is what the clock is for.

### What the screens show
`PlayerStatus.Line` gets the buffered audio and the level, and returns `Buffering… 5 / 8 s` for
`Buffering`, in whole seconds rounded down. The lamp gets a `buffering` status, styled like
`reconnecting`.

The status line and the indicator change while the player's state doesn't, so they need a tick.
The sleep timer button has one already (`SleepTimer.OnAfterRender`): a one-second timer that runs
only while there's something to count. That moves into `PlayerView` behind a protected
`virtual bool Ticks`:
- `SleepTimer` ticks while the sleep timer runs, as now;
- `PlayerBar` ticks while `Buffering`;
- `StationView` ticks while it shows the buffer.

Now playing shows `Buffer: 23 s` under the status line, on the selected station's page only, while
the state is `Playing`, `Buffering` or `Reconnecting`.

### Android's media session
Android's `MediaControls` lists the states three times, and `Buffering` joins each:
- `IsActive`, which keeps audio focus and the foreground service. Without it, a rebuffer would
  give up focus and could let Android stop the service with the screen off;
- the wake and Wi-Fi locks (`HoldLocks`), held while connecting, playing or reconnecting;
- `SessionState`, which maps `Connecting` and `Reconnecting` to `PlaybackStateCode.Buffering`.

Windows' `MediaControls` maps it to `Playing`, with `Connecting` and `Reconnecting`.

## Risks / Trade-offs

- [Pausing a channel from inside its own mixtime stall sync] → `TakeOver` already changes a
  channel's flags from the same sync (`Play`), and works on both platforms. The hand check confirms
  the pause holds.
- [`FileSource`'s level is BASS's estimate of 60 seconds, so its seconds are approximate for
  Opus] → The level is a threshold, not a clock. Being a second off changes the pause by a second.
- [A slow link with a burst every few seconds could reach the level from one burst, so a stall is
  shorter than the level suggests] → That's correct: the level counts audio, not time.
- [The fake engine can't prove the mixer's behavior] → The engine part is hand-checked on both
  platforms, on a stream throttled below its bitrate (tasks).

## Migration Plan

None: no stored data changes.
