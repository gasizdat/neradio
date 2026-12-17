# Proposal

## Why

On Android, while another app speaks a short prompt, such as a navigation instruction, the app
lowers the station to a fifth of its volume and restores it after the prompt (Q31, #7). The level is
fixed in the player. Some listeners want the music lower or louder under a prompt: silent, to hear
every word, or not lowered at all (#46). It waited for a place for settings, which Settings now is.
It's the next row of build stage 3 (#97).

## What Changes

- Settings gets "Music under prompts", on Android only: four choices in a row, with the chosen one
  marked: Not lowered, Half, A fifth (the default, as now) and Silent.
- The station drops to the chosen level while another app's short prompt plays, from the next
  prompt on. A choice made during a prompt applies from the next one.
- The level is a setting under "Settings are kept", "Unreadable settings" and "A setting that can't
  be saved": stored in `settings.json`, and a setting the file lacks takes A fifth.
- On Windows the choices don't show: Windows doesn't lower the station for other apps, and the
  playback spec requires nothing there.
- Covers Feature 11, playing in the background on Android, alongside other apps' audio as Q31
  settled it. No open question is settled: the choices, and that they're on Android only, are
  proposed here for the owner's review, since the owner didn't answer when asked.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: "Short prompts from other apps" lowers the station to the level chosen in Settings,
  rather than a fixed one.
- `settings`: a new "Music under prompts" requirement: its choices, the default, and that it shows on
  Android only.

## Impact

- `Neradio.Core`: `Settings` gains the level, read and written in `settings.json`; `Player.Duck`
  takes it from there instead of its constant.
- `Neradio.UI`: the Settings page's choices.
- `Neradio.App`: tells the UI that the platform lowers the station for prompts (Android).
- Tests: Core (Settings, Player), UI (Settings page), and an app test that the choices fit
  on the phone and are absent on Windows.
- No new dependency.
