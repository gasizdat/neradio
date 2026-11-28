# Proposal

## Why

The player is built and hand-checked (#7), but the app's window still shows only its name: a station plays only from a debug launch with a URL. Build stage 1 (#28) ends when a user can pick a station from a list and play it, so this change gives the app its first screens, taken from the concept demo (#10): Browse, Now playing, and the player bar.

It's the first of #10's screens changes. Groups, overrides, playlists, recordings and settings each wait on their own proposals (#6, #11, #13, #14), and later screens changes add their screens. Those include the station page, since its main purpose is to show and change the station's groups (UC 3.3), which #6 hasn't specified yet.

## What Changes

- **Both layouts from the start (Feature 4):** the window's width chooses the layout, as in the concept demo. Under 900 px the phone layout has a top bar, a mini-player, and tabs at the bottom. Wider windows get the desktop layout: a side bar and a permanent player bar. The width decides it, not the platform, so a narrow window on Windows gets the phone layout.
- **Only the screens that exist are shown.** The side bar lists Browse and Now playing. The phone layout has no tab bar until a second tab exists: Browse is the only tab, and the mini-player opens Now playing. The tabs for Groups, Playlists, Recordings and Settings come with those screens.
- **Browse:** the stations the app knows, each with its logo, name, genres and country, and a button that plays or stops it. A search field and genre chips filter the list (Feature 9). Search matches the name, the genres and the country.
- **Player bar and mini-player:** the station that's selected, its logo, and a line that shows the track title or the player's state. The line says Connecting, Reconnecting or Stopped; it says when the station sends no titles; and it says when the station's format can't be played, as the playback spec requires. A play/stop button and the sleep timer come with it.
- **Now playing (Feature 6):** a large logo, the station's name, its state, the track title, and what the station list says about it: genres, country, language and bitrate. Play/stop and the sleep timer are here too.
- **Sleep timer (Feature 10):** the playback change built it, but only a debug launch could set it. The user picks a number of minutes, sees the time left while it runs, and can cancel it, as the sleep-timer spec already requires.
- **Logo fallback, as Q36 settled:** a tile with the station's initials, in a color from the station's identity, replaces a logo that's missing, fails to load, or is smaller than 48 px on either side.
- **The screens recover when Android kills the WebView's renderer in the background.** The station keeps playing, since playback is native. When the app comes back, the screens show the player's current state, not the state from before.
- **A starter station list ships with the app, until the catalog exists.** Browse needs stations, and the catalog (#4) and loading lists (#5) come later. A small station list in neradio's own format is bundled with the app, read by the station list reader. It doesn't settle Q15: #4 replaces it with the catalog.

Choices that go beyond the brief and the defaults, for review:

- **Not in this change:**
  - the station page;
  - Favorites stars and groups on Now playing;
  - renaming;
  - "not in the catalog" tags;
  - recording;
  - the equalizer and visualizer;
  - backgrounds;
  - track history.
  Each waits on the proposal that specifies it.
- **What Now playing shows of Q32's default.** Q32 asks for the stream's format and the groups that contain the station. Both are left out here. Groups wait on #6. The stream's actual format and bitrate would need a new engine query, and the bitrate in the station list stands in for now. So Q32 stays open.
- **One background, the concept demo's default.** The screens use the demo's default backdrop, "dial", with no choice of background yet. Q34 (backgrounds) stays open.

This change settles no open question. Q32 and Q34 stay open, as above, and `UserStory.md` doesn't change.

## Capabilities

### New Capabilities
- `app-shell`: the two layouts and how the width picks one; navigation between the screens that exist; the player bar and mini-player; the station logo and its fallback; and recovering the screens after the renderer is killed.
- `browse`: the list of stations the app knows, and searching and filtering it.
- `now-playing`: the screen with the selected station's details, its state and track title, and its controls, including the sleep timer.

### Modified Capabilities
None. The playback and sleep-timer specs already say what the app shows and lets the user do. The new specs say where on the screen that happens.

## Impact

- `Neradio.UI`: its first real components, the shell, Browse, Now playing and the player, and the concept demo's CSS. It gains a reference to `Neradio.Core` for `Player` and `Station`.
- `Neradio.Core`: an interface through which the app's host provides the starter list's bytes, and a service that reads the stations once and holds them. `Player` raises `StateChanged` when the sleep timer is set or cancelled, so every screen shows it at once.
- `Neradio.App`: the bundled starter list, and the implementation of that interface. `DebugPlayback` stays, since the open hand checks (#49, #50) launch with `--url`.
- `Neradio.UI.Tests`: bUnit tests for each screen's scenarios, with a fake audio engine behind a real `Player`.
- No new package dependency.
