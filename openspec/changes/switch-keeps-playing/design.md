## Context

A switch today (`Player.Play`) ends the old station's session at once:
- `End(_audible)` cancels the old run, so its download stops.
- It marks its stream as leaving (`IAudioStream.Leave`), and the engine plays the stream out from its buffer. As soon as the new stream is ready, the engine fades the leaving stream into it (`BassEngine.TakeOver`: a ready next stream takes over from one that has run out or leaves).
- `_audible` is cleared, so the old stream's titles are never shown.

With the crossfade off, `End()` disposes the old stream at once.

The new behavior needs the old station to keep downloading until the new one is ready, and to stay usable if the new one never is. The leaving mark can't be undone: once it's set, a later stream of the old station would fade into it, as a switch does, which a reconnect must not.

## Goals / Non-Goals

**Goals:**
- The old station plays and downloads until the new one is ready, with the crossfade on or off.
- A first round of the new station that plays nothing cancels the switch. The old station is selected again, with nothing in the engine to undo.
- Once the new station has played, it reconnects as today.

**Non-Goals:**
- A plain Play of a station that can't be reached (#105).
- Keeping the old station connected for longer than the new one's first round.

## Decisions

### The engine says when the next stream is ready

`IAudioStream` gets a `Ready` event, raised once, when the stream has buffered enough to start, which is the engine's `IsReady`. It is raised whether or not the stream can play yet. While the old stream neither runs out nor leaves, the new one waits, ready, in the engine as `_next`.

`Leave` runs the engine's takeover. Today it only plays the stream out, and a next stream takes over once it becomes ready. Under the hold, the next stream is already ready when `Leave` is called, so nothing else would start the fade.

Without a fade, nothing changes in the engine. Disposing the held stream removes it from the mix, and the engine's takeover then starts the ready next stream at full volume, as when an old stream runs out.
### The old session is held, not ended

`Play` no longer ends the old session when something of it is audible. Instead:
- The old session moves to `_held`, with its connection as `_leaving`. It is no longer `_audible`, so no title of it is shown, and the title poll and `Buffered` see only the new station.
- Its run is not cancelled, so its current read goes on downloading. `ThrowIfEnded` compares the session with `_session` only when an attempt starts and after its read ends, so the read itself isn't cut short.
- Its callbacks already return early, as `_session` is the new session. Its loop ends at the next `ThrowIfEnded`, so a held station whose connection is lost plays out its buffer and doesn't reconnect, as the spec asks. A held session that is between connections at the switch, reconnecting or waiting, has its run cancelled at once; only its play-out goes on.

`AttemptAsync`, on a read that ends, calls `PlayOut` for the held connection (`_leaving`), as it does for the audible one, instead of leaving it as it is.

### The new stream's Ready ends the hold

The new session's connection's `Ready`, while `_held` is set:
- with the crossfade on, calls `Leave()` on the held stream; with it off, disposes it;
- cancels the held run, so its read ends and only the new station downloads;
- clears `_held`.

If the held stream had run out, the engine starts the new one as soon as it's ready, and its `Playing` may come first. `OnPlaying` then ends the hold in the same way. From then on everything goes as today. The engine fades, or cuts, and the new stream's `Playing` arrives through `OnPlaying` as now.

### The first round decides

In `RunAsync`, a round that returns null while `_held` is set, and the round is the session's first since the switch or since a network change, cancels the switch. This covers a station whose every stream is skipped as unsupported, which today ends as `Unsupported`.

Under the lock, the cancel:
- ends the new session, disposing its attempt;
- makes the held session `_session` again, its connection `_audible`, and its station `Station`;
- sets `State` to Playing, or Buffering from the stream's `WaitingFor`;
- restarts the held session's run if it has ended, which is a reconnect.

Out of the lock, it raises `StateChanged` and a new `SwitchCancelled(Station station)` event, which names the station that couldn't be reached.

### Third station, stop, network change

- **Play while `_held` is set:** the held session stays held for the third station, and the second session ends at once: it was never heard. When the hold has already ended, so the second station is audible and the first fades out, the fading stream (`_leaving`) is disposed. The audible second session then becomes the held one, with its run going on and without `Leave()`.
- **Stop, an interruption and the sleep timer:** these end the held session too. `End` cancels both runs.
- **`NetworkChanged` while `_held` is set:** this drops the held connection by cancelling its run, so it plays out. It also restarts the new session's rounds, and that first round then decides.

### The screens

`Shell` subscribes to `Player.SwitchCancelled` and shows a short message (app-shell): "<station name> couldn't be reached." The player bar and Now playing need nothing new: they follow `StateChanged` and show the old station again.

## Risks / Trade-offs

- **The old station downloads during the new one's first round.** Each stream can take up to `Connection.Limit` before it fails. On the phone, that costs data for up to a round on every switch. → It's bounded by one round, and ends as soon as the new station is ready.
- **Two connections at once on a slow link** may slow the new station's start. → The old one ends as soon as the new one is ready. On a link that can't carry both, the old one stalls and rebuffers, which the spec allows.
- **The engine's `Ready` comes on the mixer's or a writer's thread.** → The handler takes the player's lock and checks that the session is current, as `OnPlaying` does.
- **A cancel after the user's stop.** → The cancel runs under the lock and checks `ThrowIfEnded` first, as the round's end does today.

## Migration Plan

None: no stored data changes.

## Open Questions

None. The owner settled these in #104:
- the first round decides;
- it applies with the crossfade off;
- the new station shows as connecting until then.
