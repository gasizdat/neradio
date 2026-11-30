# Tasks

Group 1 is the core, unit-tested on the fake engine. Group 2 is the screens and the media controls,
with component tests. Group 3 is the engine, which has no test project, so group 4 checks it by
hand on Windows 11 and the Galaxy A73, and the PR lists each check with its result.

## 1. Seam and player

- [x] 1.1 Add `Buffered`, `RebufferLevel`, `WaitingFor`, `PlayOut`, `Stalled` and `Resumed` to `IAudioStream`, as in design.md, and to the fake engine's stream: methods that stall it (taking `WaitingFor` from `RebufferLevel`) and resume it, raising each event on its own so a test can deliver them in either order; a settable buffered level; and a record of `PlayOut` calls. In `MixerSource`, `Buffered` returns `BufferedSeconds`, `RebufferLevel` is stored, `WaitingFor` stays null and `PlayOut` does nothing until 3.1. Verify that the solution builds for every target and the tests pass.
- [x] 1.2 Add `PlayerState.Buffering`, `Session.Level`, and the player's `Buffered` and `WaitingFor`, read under its lock, with the handling in design.md: double the level up to 16 seconds on `Stalled`; on either event take the state and the player's copy of the level from one read of the stream's `WaitingFor`; set the audible stream's `RebufferLevel` in `OnPlaying`; start the level over in `Session.Restart` and in each new session; clear `session.Attempt` in `NetworkChanged`; switch to `Reconnecting` from `Buffering` there too; and call `PlayOut` on the audible connection's stream in `AttemptAsync`'s cleanup. Verify that tests pin, on the fake engine:
  - "Repeated stalls": at each stall in turn the stream's `WaitingFor`, and the player's, are 4, 8, 16 and 16 seconds;
  - "Many stalls": after 50 stalls the level is 16 seconds;
  - `Resumed` delivered before `Stalled`, for a stall and its resume: the state ends `Playing`, the player's `WaitingFor` is null, and the stall is counted;
  - the player's `WaitingFor` is null whenever the state isn't `Buffering`, even after the stream has cleared its own;
  - "Level kept across a reconnect": the new stream's level is 16 after two stalls and a lost connection;
  - "Level kept after a long stretch without stalls": an hour on the fake clock doesn't lower it;
  - "Network change" and "Playing the station again": the level is back to 4;
  - "Stall as the network changes": a `Stalled` from the old connection delivered after `NetworkChanged` isn't counted, and the next connection's level is 4;
  - a station playing again after an interruption: the level is back to 4;
  - "Connection lost while rebuffering": `PlayOut` is called on the stream, the state becomes `Reconnecting`, not `Buffering`, and the next connection's `Playing` makes it `Playing`;
  - "Network change while rebuffering": the state becomes `Reconnecting` and `StateChanged` is raised, and `PlayOut` is called on the stream;
  - `PlayOut` isn't called for a connection that never played;
  - a stall from a connection that's already lost, while `Reconnecting`, isn't counted and doesn't change the state;
  - a stall from the stream left at a switch isn't counted and doesn't change the state;
  - `Buffered` is null while connecting, after a stop, and while reconnecting before any audio played, and is the audible stream's while `Playing`, `Buffering` and `Reconnecting` after it played;
  - "Rebuffering counts toward the 60 seconds": a connection that plays 10 seconds, buffers 50 and is lost starts the next round at once;
  - "Stop while rebuffering": a user stop disposes the stream and the state is `Stopped`; and a switch to another station while `Buffering` leaves the old stream.

## 2. Screens and media controls

- [x] 2.1 Move the sleep timer button's one-second tick into `PlayerView` behind a `virtual bool Ticks`, as in design.md, and keep `SleepTimer` ticking while the timer runs. Verify that the existing `SleepTimerTests` pass unchanged.
- [x] 2.2 Show `Buffering… 5 / 8 s` in `PlayerStatus.Line` while `Buffering`, with a `buffering` lamp styled like `reconnecting`, and make `PlayerBar` tick while buffering. With no level, `Line` shows what it shows for `Playing`, and it never shows more seconds buffered than the level. Verify that bUnit tests pin "Buffering", "Buffering counts up" (on the fake clock, with no `StateChanged`), "Title after buffering", "Connection lost while buffering" and "Network change while buffering", on both the player bar and Now playing, and that unit tests pin `Line` for `Buffering` with no level and with more buffered than the level.
- [x] 2.3 Show `Buffer: 23 s` on the selected station's page whenever the player's `Buffered` isn't null, ticking while it shows. Verify that bUnit tests pin every scenario of "Buffered audio", including that it's absent while stopped, while connecting, while reconnecting before any audio played, and on another station's page.
- [x] 2.4 Map `Buffering` in both platforms' `MediaControls`: on Android, add it to `IsActive` (focus and the foreground service), to `HoldLocks`, and to `SessionState` as `PlaybackStateCode.Playing`; on Windows, map it to `Playing`. Verify that both apps build; the behavior is checked in 4.2 and 4.1.

## 3. Engine

- [x] 3.1 In `MixerSource` and `BassEngine`, as in design.md:
  - the run-out state's four values (playing, run out, replaced, playing out) with a count of stalls in the same field, with `TakeOver` claiming a run-out current stream by compare-exchange before its exchange on `_next`, and handing the claim back if that exchange fails; replaced and playing out count as run out in its guard; the `data == 1` sync moves only from run out or playing out to playing;
  - the stall: count it, pause a stream that stalls while it's current and its connection hasn't ended, set `WaitingFor` (as ticks, by `Interlocked.Exchange`) from its `RebufferLevel`, raise `Stalled`, and queue a resume check;
  - the resume check, from `CheckReady`, the queued check, `PlayOut` and `Leave`: once `BufferedSeconds` reaches `WaitingFor`, or at once when the connection has ended, claim the stall it read by compare-exchange, then clear `WaitingFor`, fade it in over 0.1 seconds in the mixer's bytes (worked out by the engine), unpause it and raise `Resumed`; once the connection has ended, claim it as playing out, and after the unpause set it back to run out unless its audio flowed, and call `TakeOver`;
  - `PlayOut` and `Leave` mark the connection ended, so the stream doesn't rebuffer again.

  Verify that both apps build and the tests pass.

## 4. Hand checks

- [x] 4.1 On Windows, play a station through a throttling proxy run from the scratchpad, not committed, that relays its stream at 70% and then 50% of its bitrate, with the app's `--url` hand-check launch. Verify:
  - "Link slower than the stream": no stutter; silences of about level ÷ rate, and the states in the console log `Playing`, `Buffering`, `Playing`;
  - "Repeated stalls": the silences grow with the levels 4, 8, 16, 16;
  - "Fade-in after rebuffering": no click at a resume, sampling the app's audio-session peak every 20 ms;
  - "Connection lost while rebuffering": stop the proxy's data during a rebuffer with some audio buffered, and the station plays that audio at once, then returns through a reconnect;
  - "Switch while rebuffering": play another station during a rebuffer, and the old one plays what it has, then fades into the new one or falls silent;
  - "Old station runs out during a crossfade", throttling the old station to 0 and switching;
  - the status line counts up and Now playing's buffer counts down, both on screen;
  - "Rebuffering on Windows": the system media controls still show the station as playing, and the keyboard's play/pause key stops it.
  Do it for an MP3 station and for an AAC one, which Windows decodes with its own decoder.
- [x] 4.2 On the phone, through the same proxy over Wi-Fi: "Link slower than the stream", "Repeated stalls", "Fade-in after rebuffering" by ear, "Connection lost while rebuffering"; "Rebuffering on Android": the notification and the lock screen show it as playing, and their stop button stops the station; "Headset button while rebuffering", with a Bluetooth headset; what the notification draws in the play/pause slot while the station connects, to confirm or rule out the spinner design.md assumes; and "Screen off while rebuffering": with the screen off and the phone unplugged, the station rebuffers several times over 10 minutes and plays on after each, and logcat shows no loss of audio focus. Do it for an MP3 station and an Opus one.
- [x] 4.3 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, the `dotnet format whitespace` check, and `openspec validate rebuffer-after-stall`. Verify that all pass.

## Workflow follow-up

- Archive this change in the PR that finishes these tasks.
