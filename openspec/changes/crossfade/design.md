# Design

## Context

`Player.Play` calls `End()`, which disposes the audible connection's audio, `_audible.Audio`, so the old station falls silent at once. That's where today's pause at a switch comes from. The new station's audio is opened later, by its first connection.

The engine already hands one stream over to the next:
- `BassEngine.Open` sets the new stream as `_next`.
- `TakeOver` plays it once it's ready, about 4 seconds buffered, *and* the current stream has run out.
- That's the handover a reconnect relies on: the new connection's audio follows the old one's buffer with no gap and no overlap.

A switch can't use that handover as it is. The old station has the first burst its server sent still buffered, so the new one would wait behind it.

How much that is varies by server. Q30 measured 11–35 seconds. A check for #61 on 2026-11-28 found less on most of the stations it read for a minute:

| Station | Buffered audio while it plays |
|---|---|
| Radio Swiss Jazz | 3.5–4.3 s |
| Radio SRF Virus | 5–6 s |
| Radio Record Deep | 6–11 s |
| SomaFM Groove Salad Classic | 17.5 s, growing to 32 s |

That check read the raw stream and used each station's stated bitrate, so it approximates the buffer rather than reading it. After the burst, audio arrives at about the speed it plays, so the level mostly stays where the burst left it.

A new station is usually ready 1–4 seconds after Play (Q30). So the old one often runs out just before the new one is ready, which leaves a short silence. The crossfade is seamless only when the old station's buffer outlasts the new one's start. Task 3.1 measures both cases.

A `Connection` doesn't own its audio: disposing it leaves the audio playing. Two places silence the old station at a switch today:
- `End()` disposes `session.Attempt.Audio` first, and while a station plays, its session's current attempt is the audible connection;
- when an attempt ends, `Player.AttemptAsync` disposes the audio of any connection that isn't `_audible`, so a cancelled old session would cut its own audio off.

For the motivation, see proposal.md. For the behavior, see `specs/playback/spec.md`.

## Goals / Non-Goals

**Goals:**
- A switch keeps the old station audible from its buffer, and fades it into the new one once the new one is ready.
- Every stop silences everything at once, as now.
- Reconnects keep today's handover with no fade, untouched.
- The player's part is unit-tested on the fake engine. The fade itself is checked by hand on both platforms.

**Non-Goals:**
- The setting that turns the crossfade off, and a choice of its length. They wait on the Settings screen and settings storage (#46 waits on the same). The 2 seconds is a constant until then.
- Crossfading playlist switches (#11).
- Fading a plain Play in, or a Stop out.

## Decisions

### The seam: a stream can leave
`IAudioStream` gets `Leave()`. A leaving stream:
- plays on from its buffer;
- is faded out by the engine when the next stream opened after it is ready, while that one fades in;
- is freed by the engine once the fade ends;
- falls silent when its buffer runs out first. Then the next stream starts as today, with no fade.

`Dispose` still silences a stream at once, leaving or not, so every stop works as now. `Dispose` after the engine has freed the stream does nothing.

`IAudioEngine.Open` keeps its meaning: a stream opened while another one plays waits for it. The only change is that the wait ends early, with a fade, when the other one is leaving. A reconnect never calls `Leave`, so its handover is the same as now.

*Alternative:* a separate `IAudioEngine.Crossfade(old, new)` call. The player would then have to know when the new stream is ready, which only the engine knows, at the exact mix where it's ready.

### The player: a leaving slot beside the audible connection
At `Play`, if a connection is audible, its audio isn't disposed:
- Before `End()`, the player calls `Leave()` on it and moves that connection to `_leaving`. `End()` then skips the audio of a connection that's `_leaving`, both as the session's attempt and as `_audible`.
- `_audible` is cleared, as now.
- The old session's run is cancelled, which closes its download (one download at a time).

The leaving connection is disposed at once:
- by `End()`, which covers every stop: the user's, an interruption, the system's, the sleep timer;
- by the next `Play`, which drops it, so a third station starts without a fade;
- when the new station turns out unsupported, which goes through `End()`.

`AttemptAsync` doesn't dispose a connection's audio when that connection is `_leaving`. `NetworkChanged` restarts only the selected station's session, so it doesn't touch `_leaving`, and the old station plays on from its buffer.

A switch back to the station that's playing out is a switch like any other. The leaving one is dropped at once, as nothing else is audible, and the station connects again from its live broadcast, after the usual pause.

"Audible" means `_audible` is set and the state is `Playing` or `Reconnecting`. While reconnecting, the buffered audio still plays. After a Stop, an interruption or an unsupported format, `End()` has already cleared `_audible`, so the next Play starts without a fade.

Titles need no new code. Titles are shown only from `_audible`, and `OnPlaying` takes the remaining titles of the connection in `_audible`, which is null after a switch. An Ogg title from the leaving connection is kept as that connection's `WaitingTitle`, which is never shown.

*Alternative:* keep the old session running until the new one plays, which is option B in #58. The owner chose one download at a time.

### The engine: fade at the take-over
`TakeOver` takes over in one more case: when the next stream is ready and the current one is leaving and hasn't run out. Then, in the same mix:
- the next stream starts at volume 0 and rises to 1 over 2 seconds;
- the leaving one falls from its volume to 0 over the same 2 seconds;
- when the fade ends, the leaving stream is freed through its own `Dispose`. That's queued off the mixer thread, as a stream can't be freed from its own sync. `Dispose` sets `_isDisposed` first, so the player's later `Dispose` of the same stream does nothing, and never frees a handle BASS may have given to another stream.

If the leaving stream runs out before the next one is ready, the existing condition, run out, applies, and the next stream starts without a fade.

The fade is per source channel, inside the mixer. The mixer's own volume stays the ducking control (`SetVolume`), so a navigation prompt during a crossfade still ducks both.

The fade is BASSmix's volume envelope on each source, `BassMix.ChannelSetEnvelope` with `MixEnvelope.Volume`. Task 2.1 proved it on Windows with a decoding mixer and two constant sources:
- the envelope starts in the mix where it's set, and is linear and sample-exact over the 2 seconds;
- its node positions count in the mixer's format, even for a 44.1 kHz source in the 48 kHz mixer, so the length is `ChannelSeconds2Bytes` of the mixer;
- its last value holds after the last node;
- a `MixerEnvelope` sync fires in the mix where it ends, which is when the leaving stream is freed.

A slide of the source's volume attribute wasn't tried: it runs in real time rather than in the mix.

The leaving stream fades from the level it has, which is below 1 when a third station takes over while the second still fades in.

The #57 flush stays as it is: it runs only when no stream is left, which a crossfade never reaches.

### Where the 2 seconds live
In the engine, as a constant beside the start buffer, until the setting exists. When the setting comes, it reaches the engine through the seam, for example as the fade length passed to `Leave`. That's for the settings change to decide.

## Risks / Trade-offs

- [BASSmix may not fade a source's volume the way the design assumes] → Task 2.1 proves the mechanism on Windows before the rest is built on it, and names the API it chose.
- [The leaving stream's buffer is up to 60 seconds of audio in memory while the new station connects] → It's the memory it already used, freed when the fade ends or at the next stop.
- [An overlap of two stations at full level could clip] → Each source is faded, so their sum stays near full level. A brief clip is possible only mid-fade. The hand check listens for it.
- [Ducking and a crossfade at once] → Both apply, as the duck is the mixer's volume and the fade each source's.

## Migration Plan

None: no stored data changes. The crossfade is on from the first build that has it.

## Open Questions

None. The owner settled the defaults and the old station's download in #58. The unsupported-format case uses the default proposed in proposal.md, which review can change without changing the design.
