# Design

## Context

`Platforms/Windows/App.xaml.cs` builds the services in `OnLaunched`, through `base.OnLaunched`. From then on the
app reads the user's files, and `StartupUpdates` may write them. The files are in `UserDataFolder`'s folder:
`FileSystem.AppDataDirectory`, the same for every copy the user starts, or the one a debug build gets with
`--data`, as each app test does. The app has no package, so Windows doesn't limit its copies.

Both ways below were tried in the debug build on Windows 11 on 2026-12-26. In the first two rows Explorer
started the second copy, as from a shortcut:

| | `AppInstance` | A named event |
|---|---|---|
| Window behind others, minimized, or maximized and minimized | comes to the front | comes to the front |
| Copy in another folder, same data | **both run** | the first one's window comes to the front |
| Another data folder | both run | both run |
| Two or three starts at once | one runs | one runs |
| Start after the first was closed or killed | opens | opens |

## Goals / Non-Goals

**Goals:** no two copies ever write the same files, with as little code as that takes.

**Non-Goals:**

- Two copies that share data and merge their changes.
- Handing over what the second start was given, such as a file to open. The app takes nothing now.
- Android, where the system keeps one process for the app.

## Decisions

### One named event, as the lock and as the call

At the top of `OnLaunched`, before `base.OnLaunched`, the app creates a named `EventWaitHandle`. If it's new, this
copy is the only one: it goes on, keeps the event for as long as it runs, and once its window exists, waits on
the event on the thread pool. If it exists already, the app sets it and exits. The first copy then restores its
window if it's minimized, and brings it to the front.

Windows creates the event in one step, so two starts at once can't both be first, and removes it with the
process, so a crash leaves nothing behind. An event set before the first copy waits on it stays set.

*Alternative:* the Windows App SDK's `AppInstance`, which #155 suggested. Without a package it doesn't find a copy
started from another folder, as the trial showed, and that copy would go on overwriting the data.

*Alternative:* a mutex, with a second event that answers. The second copy could then wait, and open if the first
one was closing. That guards only the moment described under Risks, and in the trial a third start was
left waiting, as two calls made before the first copy was ready got one answer.

### The name comes from the data folder

`neradio-` and a hash of the folder's full path in upper case, as Windows' paths ignore case, and an event's
name can't hold a `\`. The folder's path can be read this early, and is the same for a copy started from another
folder: both were tried without `--data`. The app tests, each with a folder of its own, thus run beside the user's own copy.

### The second copy lets the first one come to the front

Windows lets only the program the user is using take the front. That's the second copy, which the user has just
started, so it passes this on with `AllowSetForegroundWindow` before it sets the event. A copy started by a
program in the background can't, and then Windows should flash the first one's taskbar button instead, which
wasn't tried.

Windows' `ForegroundLockTimeout` sets how long after the user's last input it holds to this: 200 seconds by default,
and 0, which is never, on the PC the trial and the app tests ran on. So the app tests pass without the call too. With
200 seconds set for a check by hand, the first copy came to the front 3 times out of 3 with the call, and 0 out of 3
without it.

## Risks / Trade-offs

- [A second start that comes as the first copy is closing is lost, and nothing opens] → The app exits about
  160 ms after its window is told to close, also while it plays or connects, and a new start takes about 250 ms
  to reach the check. So in the trial only a start made before the window closed was lost, and the user starts the
  app again. These are the debug build's times. The release build opened 20 times out of 20 when it was started
  again right after closing.
- [A first copy that hangs keeps the app from opening until it's ended] → Its window says that it doesn't
  respond. Opening a second copy beside it would risk the data.
- [A first copy run as administrator may refuse its event to a second one that isn't] → Not tried. The second one
  would then end with an error, and the data is still safe.
