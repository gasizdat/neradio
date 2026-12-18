## 1. The setting and the player

- [x] 1.1 `Settings.PromptVolume`: 1, 0.5, 0.2 or 0, read from and written to `settings.json` as
  `"promptVolume"`, 0.2 when missing, mistyped or another number, and `SetPromptVolume`, undone
  when the write fails. Verify with Core tests: the default, a kept value, each value the file can't
  hold, a damaged file, and a save that fails.
- [x] 1.2 `Player.Duck(true)` sets the engine's volume to `Settings.PromptVolume`, and the constant
  goes. Verify with Core tests: "Lowered to the level chosen", "Silent under prompts" (the stream
  keeps playing), "Not lowered", and a choice made during a prompt that applies from the next one.

## 2. The Settings page

- [x] 2.1 The `DeviceAudio(bool LowersForPrompts)` record in `Neradio.UI`, registered in `MauiProgram`
  with `OperatingSystem.IsAndroid()`, and in the UI tests' setup. Verify by the build of both apps.
- [x] 2.2 "Music under prompts" on the Settings page, with its hint and four chips, the chosen one
  marked, a choice through `Messages.Save`, shown only when `LowersForPrompts`. Verify with bUnit
  tests: "A fifth by default", "Choose Half" (the chip and the setting), "Choice that can't be
  saved", "Damaged settings" and "Not on Windows".

## 3. Verification

- [x] 3.1 App tests (`NERADIO_APP_TESTS=windows,phone`): on the phone the four chips fit the width,
  and a choice is kept across a restart; on Windows Settings doesn't show them.
- [ ] 3.2 By hand on the A73, listed in the PR for #97's postponed hand checks: a navigation
  prompt over a station with each of the four choices.
- [ ] 3.3 `dotnet format` check, the full suite, and archive the change into `openspec/specs/`.
