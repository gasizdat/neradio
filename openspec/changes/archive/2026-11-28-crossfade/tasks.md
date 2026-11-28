# Tasks

Group 1 is the core, unit-tested on the fake engine, with one test per scenario of the spec delta that doesn't need real audio. Group 2 is the engine, checked by hand. Group 3 is the hand checks on Windows 11 and the Galaxy A73, which the PR lists with their results.

## 1. Player and seam

- [x] 1.1 Add `Leave()` to `IAudioStream`, with the contract in design.md, and to the fake engine's stream, which records it. Update the comments on `IAudioEngine.Open` and on `IAudioStream`'s `Dispose` to match. `BassEngine`'s sources implement `Leave()` as `Dispose()` until 2.2, so a switch silences the old station at once as now, rather than waiting behind its whole buffer. Verify that the solution builds for every target.
- [x] 1.2 In `Player`:
  - at a Play while a connection is audible, leave its audio and keep it as the leaving connection, instead of disposing it;
  - dispose the leaving connection in `End()` and at the next Play;
  - keep `AttemptAsync` from disposing it.

  Verify that tests pin, on the fake engine:
  - "Playing another station": the old stream is left, not disposed, through the normal path where the session's attempt is the audible connection, and the new one is the selected station at once;
  - "One download at a time": the old connection is closed at once;
  - "Plain Play doesn't fade": nothing is left when nothing is audible;
  - "Stop doesn't fade" and every scenario of "What ends a crossfade": the left stream is disposed;
  - "Old station's title arrives during the overlap": no title is shown and none counts as a change;
  - "Selected station while the old one plays out";
  - "Lost connection" and "Network change": no stream is left;
  - "Network change while the old station plays out": the left stream isn't disposed, and the new station's rounds start over.

## 2. Engine

- [x] 2.1 Find how BASSmix fades a source's volume inside the mixer: an envelope or an attribute slide. Prove it on Windows with a scratch check, measuring a source fading out over 2 seconds. Record the API chosen in design.md.
- [x] 2.2 Implement `Leave()` in `MixerSource`, and the fade in `BassEngine.TakeOver`:
  - the next stream fades in and the leaving one fades out over 2 seconds, in the same mix;
  - the leaving one is freed once the fade ends, off the mixer thread;
  - a leaving stream that runs out first hands over as today.

  Verify that both apps build, and that the tests pass.

## 3. Hand checks

- [x] 3.1 On Windows, sample the app's audio-session peak every 20 ms across a switch from Browse. Verify:
  - "Switch with no pause": continuous sound, switching from a station with a large burst, such as SomaFM Groove Salad Classic;
  - a switch from a station with a small burst, such as Radio Swiss Jazz: how long the silence lasts, if there is one;
  - "Stop doesn't fade" and "Plain Play doesn't fade";
  - "Third station";
  - "Lost connection": no fade and no overlap at a reconnect;
  - "Old station's buffer runs out first", with a station that answers slowly.
- [ ] 3.2 On the phone, by ear and in logcat: "Switch with no pause", "Call during the crossfade", and that a navigation prompt during a crossfade still lowers the volume. List each check and its result in the PR.
- [x] 3.3 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, the `dotnet format whitespace` check, and `openspec validate crossfade`. Verify that all pass.

## Workflow follow-up

- Archive this change in the PR that finishes these tasks.
- Keep #58 open until then, for the setting that turns the crossfade off, or file that setting as its own issue once the Settings screen exists.
