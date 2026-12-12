## 1. The engine

- [x] 1.1 `IAudioStream` gets a `Ready` event, raised once when the stream has buffered enough to
  start, whether or not it can play yet: `CheckReady` claims readiness by compare-exchange, so
  `_isReady` becomes an `int`. `FakeEngine`'s stream gets `Ready` and `IsHeard` for the player tests
  to drive, as they drive `Playing` today. Verify with engine tests: a stream opened while another plays raises
  `Ready` and not `Playing`, and raises `Ready` once when written to from two threads.
- [x] 1.2 `IAudioStream` gets `IsHeard`: current, and neither run out nor rebuffering. Verify with
  engine tests: true while a stream plays, false while it rebuffers and once it has run out after
  `PlayOut`.
- [x] 1.3 A ready next stream doesn't replace a current one that rebuffers with its connection open,
  and `PlayOut` and `Leave` run the takeover. Verify with engine tests: a ready next stream waits
  while the current one rebuffers, and starts at full volume once the current one is disposed; one
  opened and ready while another plays starts only after `Leave`, with the fade; disposing the
  playing one instead starts it at full volume; after `PlayOut`, it starts once the current one has
  run out. `NextStreamPlaysOnceTheOldOnesAudioRunsOut` writes the old stream's audio without a
  `PlayOut`, so under the new rule its old stream would stall: it calls `PlayOut` first, as the
  player does when a connection ends. The other `BassEngineTests` still pass.

## 2. The player

- [x] 2.1 `Play` holds the old session while its connection is open or its audio is heard: its run
  goes on, its connection becomes `_leaving`, and its title and `_lastTitle` are kept. A held session
  between connections has its run cancelled. `OnRebuffer` doubles the held connection's level without
  changing the state. Verify with `PlayerTests`: "New station slow to connect" (the old one keeps
  downloading), "Playing a station while nothing is heard" (with a stream that has run out, while
  `_audible` is still set), "Old station's title arrives during the overlap", and "Old station's
  buffer runs out first" (its level doubles at each stall).
- [x] 2.2 The new connection's `Ready`, or its `Playing` if that comes first, ends the hold. A heard
  held stream gets `Leave()` with the crossfade on. Otherwise the held stream is disposed and
  `_leaving` cleared. The new connection becomes `_audible` at once, and the held run is cancelled.
  `OnPlaying` handles a connection that is already `_audible`. Verify with "Switch with no pause",
  "One download at a time", "Crossfade off", "Playing another station", "Playing another station
  with the crossfade off", "Switch while rebuffering", "Old station runs out during a crossfade", and
  a third station played between the new one's `Ready` and its `Playing` ("Third station during the
  fade").
- [x] 2.3 A first round that plays nothing, while a session is held, cancels the switch. The held
  session is selected again, with `_leaving` and `_held` cleared and its reached title shown without
  counting as a change. Its state comes from its run and stream; its run is renewed with
  `Session.Renew()`, keeping `Level` and `Rounds`, if it has ended. `SwitchCancelled` is raised.
  Verify with:
  - "New station never connects", "New station answers an HTTP error", "New station in an
    unsupported format" and "Second stream plays";
  - "Old station lost before the round ends" (shown as Reconnecting, its level kept);
  - "Old station shown again", with the media controls showing the old station, playing, and no
    title change raised;
  - "Later losses reconnect" and "Plain Play of a station that can't be reached";
  - and a second switch after a cancel, which keeps the old station heard until the third one is
    ready.
- [x] 2.4 A Play of the held station, a third station, a stop, an interruption, the sleep timer and
  a network change during a hold. Verify with "Back to the old station" (no new connection, no
  `SwitchCancelled`), "Third station", "Stop while the old station plays out", "Network change while
  the old station plays out" (the held level starts over) and "Old station's connection lost during
  a switch".

## 3. The screens

- [ ] 3.1 `Shell` shows "<station> couldn't be reached." on `SwitchCancelled`. Verify with a UI test,
  and that the player bar then shows the old station playing.

## 4. The apps

- [ ] 4.1 App tests on Windows and the A73 (`NERADIO_APP_TESTS=windows,phone`):
  - a switch to a test station whose stream answers 401 keeps the first station heard, with no
    silence, and shows the message;
  - a switch to "Late Tone" (8 s to connect) keeps the first one heard until it fades in;
  - `CrossfadeTests.SwitchFadesWithTheCrossfadeOnAndStopsAtOnceWithItOff` now expects the first
    station heard until the second is ready with the crossfade off, then a cut with no silence;
  - `RebufferTests.SwitchWhileRebufferingPlaysWhatArrivedThenTheNextStation` now expects the old
    station silent while it rebuffers, and the new one at full volume once it's ready.

  Run the full suite and list the results in the PR.
- [ ] 4.2 By hand, on the A73, and listed in the PR: the switch from "Radio Record Deep" to the
  catalog's "Deep House", which answers 401.

## Workflow follow-up

- The implementation PR archives the change and says `Fixes #104`.
