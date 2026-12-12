## 1. The engine

- [ ] 1.1 `IAudioStream` gets a `Ready` event, raised once when the stream has buffered enough to
  start, whether or not it can play yet; `FakeEngine` raises it. Verify with engine tests: a stream
  opened while another plays raises `Ready` and not `Playing`, and raises `Ready` once.
- [ ] 1.2 `Leave` runs the takeover, so a next stream that is already ready fades in at once.
  Verify with an engine test: a stream opened and ready while another plays starts only after
  `Leave`, with the fade; and disposing the playing one instead starts it at full volume.

## 2. The player

- [ ] 2.1 `Play` holds the old session while something of it is audible: its run goes on, its
  connection leaves `_audible`, and a held session between connections has its run cancelled. Verify
  with `PlayerTests`: "New station slow to connect" (the old one keeps downloading), "Playing a
  station while nothing is heard", and "Old station's title arrives during the overlap".
- [ ] 2.2 The new connection's `Ready`, or its `Playing` when the held stream had run out, ends
  the hold: `Leave()` with the crossfade on, dispose with it off, the held run cancelled. Verify with "Switch with no pause", "One download at a time" and "Crossfade off".
- [ ] 2.3 A first round that plays nothing, while a session is held, cancels the switch: the held
  session is selected again, restarted if its run has ended, and `SwitchCancelled` is raised. Verify
  with "New station never connects", "New station answers an HTTP error", "New station in an
  unsupported format", "Second stream plays", "Old station lost before the round ends", "Old station
  shown again" (with the media controls showing the old station, playing), "Later losses reconnect" and "Plain Play of a station that can't be reached".
- [ ] 2.4 A third station, a stop, an interruption, the sleep timer and a network change during a
  hold. Verify with "Third station", "Third station during the fade", "Stop while the old station
  plays out", "Network change while the old station plays out", "Old station's connection lost
  during a switch" and "Switch while rebuffering".

## 3. The screens

- [ ] 3.1 `Shell` shows "<station> couldn't be reached." on `SwitchCancelled`. Verify with a UI test,
  and that the player bar then shows the old station playing.

## 4. The apps

- [ ] 4.1 App tests on Windows and the A73 (`NERADIO_APP_TESTS=windows,phone`): a switch to a test
  station whose stream answers 401 keeps the first station heard, with no silence, and shows the
  message; a switch to "Late Tone" (8 s to connect) keeps the first one heard until it fades in. Run
  the full suite and list the results in the PR.
- [ ] 4.2 By hand, on the A73, and listed in the PR: the switch from "Radio Record Deep" to the
  catalog's "Deep House", which answers 401.

## Workflow follow-up

- The implementation PR archives the change and says `Fixes #104`.
