# Design

## Context

`Player.Duck(bool)` sets the engine's volume to a constant, `DuckedVolume = 0.2f`, or back to 1.
Android's `MediaControls` calls it on `AudioFocus.LossTransientCanDuck` and on the gain that follows.
Windows never calls it. `Settings` reads `settings.json` once, at start-up, and writes the whole file
on each change, undoing the change in memory when the write fails. The Settings page binds the
crossfade switch through `Messages.Save`, which reports a change that can't be saved.

`Neradio.UI` runs on both platforms and in bUnit on plain `net10.0`, and nothing in it tells the
platforms apart yet.

## Goals / Non-Goals

**Goals:** the level as a setting, read by the player at each prompt, chosen on the Settings page on
Android only.

**Non-Goals:** lowering the station for prompts on Windows; a fade into or out of the lowered level;
changing the level of a prompt under way.

## Decisions

### The level is one of four volumes, stored as a number

`Settings.PromptVolume` is a `float`: 1, 0.5, 0.2 or 0. `settings.json` holds it as
`"promptVolume": 0.2`. A value that's missing, mistyped or not one of the four takes 0.2, as the
other settings take their default. The page names them Not lowered, Half, A fifth and Silent.

*Alternative:* a name (`"half"`) or an enum. The number is what the engine takes, needs no mapping in
the player, and the four allowed values keep a hand-edited file from setting any other.

*Alternative:* a slider from 0 to 100 %. Hard to judge without a prompt playing, and the issue asks
for "a choice of how much to lower it".

### The player reads the setting at the prompt's start

`Duck(true)` sets the engine's volume to `settings.PromptVolume` instead of the constant, which goes.
A choice made during a prompt applies from the next one, since only a prompt's start sets the volume;
the spec says so. Playing a station still sets the volume to 1, also during a prompt, as it does now:
a stop gives the audio up, so the prompt's end may never come. Not lowered sets the volume to 1,
which keeps `Duck`'s two branches as they are.

### Android-only, through a flag the app registers

`Neradio.UI` gets a record `DeviceAudio(bool LowersForPrompts)`, which `MauiProgram` registers with
`OperatingSystem.IsAndroid()`. The Settings page shows the choices when it's true. bUnit tests
register either value, so both pages are tested on Windows. Not `Device` or `Platform`:
MAUI's global usings in `Neradio.App` already import both names, so `MauiProgram` couldn't name it.

*Alternative:* `OperatingSystem.IsAndroid()` in the page. bUnit would then never render the choices,
and their tests would have to be app tests on the phone.

### Chips, as the equalizer's presets

The choices are four chips under a heading and a hint, `aria-pressed` on the chosen one, as the
Equalizer screen marks its preset. A choice goes through `Messages.Save`, so one that can't be saved
marks the old chip again and says so. A sheet or a row that opens a screen would add a step for a
choice of four.

## Risks / Trade-offs

- [Silent under a prompt reads as the station stopping] → The hint under the heading says the
  station keeps playing, and comes back after the prompt.
- [A fifth is still a guess of what most listeners want] → It's the default because it's what the
  app has done since #7, and nobody has asked otherwise.

## Migration Plan

None: a `settings.json` without `"promptVolume"` takes A fifth, the level the app used before.
