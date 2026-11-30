# Tasks

Group 1 is the core, unit-tested on the fake engine. Group 2 is the screens and the media controls,
with component tests. Group 3 is the engine, which has no test project, so group 4 checks it by
hand on Windows 11 and the Galaxy A73, and the PR lists each check with its result.

## 1. Seam and player

- [ ] 1.1 Add `Buffered`, `RebufferLevel`, `WaitingFor`, `Stalled` and `Resumed` to `IAudioStream`, as in design.md, and to the fake engine's stream, with methods that stall it (taking `WaitingFor` from `RebufferLevel`) and resume it, raising each event on its own so a test can deliver them in either order, and a settable buffered level. In `MixerSource`, `Buffered` returns `BufferedSeconds`, `RebufferLevel` is stored, and `WaitingFor` stays null until 3.1. Verify that the solution builds for every target and the tests pass.
- [ ] 1.2 Add `PlayerState.Buffering`, `Session.Stalls`, and the player's `Buffered` and `WaitingFor`, with the handling in design.md: count the stall on `Stalled`; on either event take the state from the stream's `WaitingFor`; set the audible stream's `RebufferLevel` in `OnPlaying`; and start the count over in `Session.Restart` and in each new session. Verify that tests pin, on the fake engine:
  - "Repeated stalls": at each stall in turn the stream's `WaitingFor`, and the player's, are 4, 8, 16 and 16 seconds;
  - `Resumed` delivered before `Stalled`, for a stall and its resume: the state ends `Playing`, and the stall is counted;
  - "Level kept across a reconnect": the new stream's level is 16 after two stalls and a lost connection;
  - "Level kept after a long stretch without stalls": an hour on the fake clock doesn't lower it;
  - "Network change" and "Playing the station again": the level is back to 4;
  - a station playing again after an interruption: the level is back to 4;
  - "Connection lost while rebuffering": the state becomes `Reconnecting`, not `Buffering`, and the next connection's `Playing` makes it `Playing`;
  - a stall from a connection that's already lost, while `Reconnecting`, isn't counted and doesn't change the state;
  - a stall from the stream left at a switch isn't counted and doesn't change the state;
  - `Buffered` is null while connecting and after a stop, and is the audible stream's while `Playing`, `Buffering` and `Reconnecting`;
  - "Stop while rebuffering": a user stop disposes the stream and the state is `Stopped`; and a switch to another station while `Buffering` leaves the old stream.

## 2. Screens and media controls

- [ ] 2.1 Move the sleep timer button's one-second tick into `PlayerView` behind a `virtual bool Ticks`, as in design.md, and keep `SleepTimer` ticking while the timer runs. Verify that the existing `SleepTimerTests` pass unchanged.
- [ ] 2.2 Show `Buffering… 5 / 8 s` in `PlayerStatus.Line` while `Buffering`, with a `buffering` lamp styled like `reconnecting`, and make `PlayerBar` tick while buffering. Verify that bUnit tests pin "Buffering", "Buffering counts up" (on the fake clock, with no `StateChanged`), "Title after buffering" and "Connection lost while buffering", on both the player bar and Now playing.
- [ ] 2.3 Show `Buffer: 23 s` on the selected station's page while `Playing`, `Buffering` or `Reconnecting`, ticking while it shows. Verify that bUnit tests pin every scenario of "Buffered audio", including that it's absent while stopped, while connecting and on another station's page.
- [ ] 2.4 Map `Buffering` in both platforms' `MediaControls`: on Android, add it to `IsActive` (focus and the foreground service), to `HoldLocks`, and to `SessionState` as `PlaybackStateCode.Buffering`; on Windows, map it to `Playing`. Verify that both apps build; the behavior is checked in 4.2 and 4.1.

## 3. Engine

- [ ] 3.1 In `MixerSource`: pause a stream that stalls while it's current and not leaving, set `WaitingFor` from its `RebufferLevel`, and raise `Stalled`; in `CheckReady`, resume it once `BufferedSeconds` reaches `WaitingFor`, clearing it, with the 0.1-second fade-in, and raise `Resumed`; never resume a stream that's leaving or no longer current. Verify that both apps build and the tests pass.

## 4. Hand checks

- [ ] 4.1 On Windows, play a station through a throttling proxy run from the scratchpad, not committed, that relays its stream at 70% and then 50% of its bitrate, with the app's `--url` hand-check launch. Verify:
  - "Link slower than the stream": no stutter; silences of about level ÷ rate, and the states in the console log `Playing`, `Buffering`, `Playing`;
  - "Repeated stalls": the silences grow with the levels 4, 8, 16, 16;
  - "Fade-in after rebuffering": no click at a resume, sampling the app's audio-session peak every 20 ms;
  - "Connection lost while rebuffering": stop the proxy's data during a rebuffer, and the station returns through a reconnect;
  - "Old station runs out during a crossfade", throttling the old station to 0 and switching;
  - the status line counts up and Now playing's buffer counts down, both on screen;
  - "Rebuffering on Windows": the system media controls still show the station as playing.
  Do it for an MP3 station and for an AAC one, which Windows decodes with its own decoder.
- [ ] 4.2 On the phone, through the same proxy over Wi-Fi: "Link slower than the stream", "Repeated stalls", "Fade-in after rebuffering" by ear, "Rebuffering on Android": the notification shows buffering, and its stop button stops the station; and "Screen off while rebuffering": with the screen off and the phone unplugged, the station rebuffers several times over 10 minutes and plays on after each, and logcat shows no loss of audio focus. Do it for an MP3 station and an Opus one.
- [ ] 4.3 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, the `dotnet format whitespace` check, and `openspec validate rebuffer-after-stall`. Verify that all pass.

## Workflow follow-up

- Archive this change in the PR that finishes these tasks.
