# Tasks

## 1. One copy on Windows

- [x] 1.1 `OnLaunched` creates the event named after the data folder before anything reads the user's data. A copy
  that isn't the first sets it and exits; the first one brings its window to the front. Verify with Windows app
  tests: "Started again", with the ear hearing no gap and the first copy's screen unchanged, "Started again
  while minimized", "Started twice at once", "Started after it was closed", "Started after a crash", and two
  copies on different data that both run.
- [x] 1.2 "Started from another folder". Verify with a Windows app test that starts the build through a link to
  its folder, and by hand with a real copy in another folder.

## 2. Verification

- [x] 2.1 By hand with the release build, without `--data`: started twice, started from a second folder, and closed
  and started again at once.
- [x] 2.2 `dotnet build Neradio.slnx` for both platforms, the `dotnet format` check, the full suite, and the
  app tests on Windows and the phone.

## Workflow follow-up

- Archive the change in the implementation PR, so `openspec/specs/` describes what's built.
