## Context

A switch today (`Player.Play`) ends the old station's session at once:
- `End(_audible)` cancels the old run, so its download stops.
- It marks its stream as leaving (`IAudioStream.Leave`), and the engine plays the stream out from its buffer. As soon as the new stream is ready, the engine fades the leaving stream into it (`BassEngine.TakeOver`: a ready next stream takes over from one that has run out or leaves).
- `_audible` is cleared, so the old stream's titles are never shown.

With the crossfade off, `End()` disposes the old stream at once.

The new behavior needs the old station to keep downloading until the new one is ready, and to stay usable if the new one never is. The leaving mark can't be undone: once it's set, a later stream of the old station would fade into it, as a switch does, which a reconnect must not.

Today two parts decide when a new stream starts: the engine starts a ready next stream once the current one has run out, even while it rebuffers with its connection open, and the player decides when the old one leaves. Under a hold, only the player may decide, or the engine would start the new stream behind the player's back, and a cancel would bring back a stream the engine has already replaced.

## Goals / Non-Goals

**Goals:**
- The old station plays and downloads until the new one is ready, with the crossfade on or off.
- A first round of the new station that plays nothing cancels the switch. The old station is selected again, in the state it's in.
- Once the new station is ready, it reconnects as today.

**Non-Goals:**
- A plain Play of a station that can't be reached (#105).
- Keeping the old station connected for longer than the new one's first round.

## Decisions

### The player decides when a held stream gives way

`IAudioStream` gets:
- a `Ready` event, raised once, when the stream has buffered enough to start, which is the engine's `IsReady`. `CheckReady` claims readiness by compare-exchange, as it runs on both the opening thread and a writer's thread. `Ready` is raised whether or not the stream can play yet, and like the other events on the thread pool, so it can arrive after `Playing`;
- an `IsHeard` property: the stream is current and its audio plays, so it hasn't run out and doesn't rebuffer.

The engine no longer starts a ready next stream in place of a current one that rebuffers with its connection open. A next stream takes over from a current one that leaves, that has run out after `PlayOut`, or that is gone. Outside a hold, a next stream exists only after the current one's connection has ended, so nothing else changes.

`PlayOut` and `Leave` run the engine's takeover, as a ready next stream may be waiting for just that. Without a fade nothing else is needed: disposing the held stream removes it from the mix, and the takeover then starts the ready next stream at full volume, as when an old stream runs out.

### The old session is held, not ended

`Play` holds the old session when its connection is open (`_audible == session.Attempt`, playing or rebuffering) or its audio is still heard (`IsHeard`, after its connection was lost). Otherwise it ends it, as with the crossfade off today, and the new station starts as a plain Play. A station that reconnects in silence, with `_audible` still set to a stream that has run out, is not held.

Holding the session means:
- It moves to `_held`, with its connection as `_leaving`. It is no longer `_audible`, so no title of it is shown, and the title poll and `Buffered` see only the new station. The held session keeps the title shown and `_lastTitle` at the switch, for a cancel.
- Its run is not cancelled, so its current read goes on downloading. `ThrowIfEnded` compares the session with `_session` only when an attempt starts and after its read ends, so the read itself isn't cut short.
- Its loop ends at the next `ThrowIfEnded`, so a held station whose connection is lost plays out its buffer and doesn't reconnect. `AttemptAsync` clears `session.Attempt` when the read ends, so a held session whose `Attempt` is null has no run left. A held session that is between connections at the switch, reconnecting or waiting, has its run cancelled and its attempt disposed at once; only its play-out goes on.
- It rebuffers as the selected station would. `OnRebuffer` for the held connection doubles `session.Level` and the stream's `RebufferLevel`, but doesn't change `State`.

`AttemptAsync`, on a read that ends, calls `PlayOut` for the held connection (`_leaving`), as it does for the audible one, instead of leaving it as it is.

### The new stream's Ready ends the hold

The new connection's `Ready`, or its `Playing` if that comes first, while `_held` is set:
- if the held stream is heard and the crossfade is on, calls `Leave()` on it, and it stays `_leaving` while it fades;
- otherwise disposes it and clears `_leaving`: with the crossfade off, or when the held stream rebuffers or has run out. The new stream then starts at once at full volume;
- makes the new connection `_audible` at once;
- cancels the held run out of the lock, so its read ends and only the new station downloads;
- clears `_held`.

The new connection is `_audible` from this point, before its `Playing` arrives. So a third station, a stop or the end of its read treats it as the station that's heard. A round that then ends with nothing played no longer cancels, as the old station has already left. `OnPlaying` treats a connection that is already `_audible` as having nothing before it: it shows no carried titles and disposes nothing. From then on everything goes as today.

### The first round decides

In `RunAsync`, a round that returns null while `_held` is set cancels the switch. `_held` is set only during the new session's first round since the switch or since a network change. This covers a station whose every stream is skipped as unsupported, which today ends as `Unsupported`.

Under the lock, the cancel:
- ends the new session, disposing its attempt;
- makes the held session `_session` again, its connection `_audible`, and its station `Station`; it clears `_leaving` and `_held`;
- shows the title the held audio has reached without counting it as a title change. That is the last of `ReachedTitles(Decoded)`, or the connection's `WaitingTitle` for Ogg, or else the title kept at the switch. `_lastTitle` becomes that title, or the one kept at the switch. The discarded titles never count;
- sets `State` from the held session. If its run has ended (`Attempt` is null), the state is Reconnecting, and the cancel starts a new run with `Session.Renew()`, which replaces `Run` but keeps `Level` and `Rounds`, unlike `Restart()`. If its stream rebuffers, the state is Buffering with its `WaitingFor`. Otherwise it is Playing.

Out of the lock, it raises `StateChanged` and a new `SwitchCancelled(Station station)` event, which names the station that couldn't be reached.

### Third station, stop, network change

- **Play while `_held` is set, of the held station:** cancels the switch as above, without `SwitchCancelled`. The user went back to the station they hear, so no second connection to it is made.
- **Play while `_held` is set, of a third station:** the held session stays held for the third station, and the second session ends at once: it was never heard.
- **Play after the hold has ended,** with the second station audible and the first fading out: the fading stream (`_leaving`) is disposed. The audible second session becomes the held one, by the same rule as any switch, with its run going on and without `Leave()`.
- **Stop, an interruption and the sleep timer:** these end the held session too. `End` disposes `_leaving` and cancels both runs.
- **`NetworkChanged` while `_held` is set:** this drops the held connection: its `Attempt` is cleared and its session restarted with `Restart()`, as a network change starts the level over, and the old run is cancelled, so it plays out. It also restarts the new session's rounds, and that first round then decides.

### The screens

`Shell` subscribes to `Player.SwitchCancelled` and shows a short message (app-shell): "<station name> couldn't be reached." The player bar and Now playing need nothing new: they follow `StateChanged` and show the old station again.

## Risks / Trade-offs

- **The old station downloads during the new one's first round.** Each stream can take up to `Connection.Limit` before it fails. On the phone, that costs data for up to a round on every switch. → It's bounded by one round, and ends as soon as the new station is ready.
- **Two connections at once on a slow link** may slow the new station's start. → The old one ends as soon as the new one is ready. On a link that can't carry both, the old one stalls and rebuffers, which the spec allows.
- **A switch while the old station rebuffers drops what it has buffered** when the new one is ready first. Today it plays those seconds at once, as its connection ends at the switch. → The old station has a chance to rebuffer and play on, and the new one starts as soon as it's ready, with no silence after it.
- **The engine's `Ready` comes on the thread pool, maybe after `Playing`.** → Whichever of the two comes first ends the hold, under the player's lock. The handler checks that the session is current, as `OnPlaying` does, and does nothing once `_held` is cleared.
- **A cancel after the user's stop.** → The cancel runs under the lock and checks `ThrowIfEnded` first, as the round's end does today.

## Migration Plan

None: no stored data changes.

## Open Questions

None. The owner settled these in #104:
- the first round decides;
- it applies with the crossfade off;
- the new station shows as connecting until then.
