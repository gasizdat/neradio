# Design

## Context

Android's `MediaControls` turns the player's state into the media session's in `SessionState`.
Before this change, it showed `Playing`, `Buffering` and `Interrupted` as `PlaybackStateCode.Playing`,
`Connecting` and `Reconnecting` as `PlaybackStateCode.Buffering`, and anything else as stopped. The
same class already has `IsActive`, which counts exactly those five states as the station being
active. The foreground service, the notification's ongoing flag and its stop button, and the audio
focus all follow `IsActive`. The locks follow it too, apart from `Interrupted`.

Windows' `MediaControls.Status` already shows `Connecting`, `Playing`, `Buffering` and
`Reconnecting` as `MediaPlaybackStatus.Playing`. See proposal.md for what Android does with a
buffering session.

## Goals / Non-Goals

**Goals:**
- The session shows a station as playing exactly when the rest of the media controls treat it as
  active, so the two can't drift apart again.

**Non-Goals:**
- Any change to `OnPlay`, `OnPause` or the notification's buttons. See "The session's state, not
  `OnPlay`".
- Any change on Windows, or in the app's own screens.

## Decisions

### `SessionState` follows `IsActive`
`SessionState` shows `PlaybackStateCode.Playing`, with `ActionPause | ActionStop`, for every state
`IsActive` counts, and stopped, with `ActionPlay`, for the rest. Both keep `ActionPlayPause`.

Alternative considered: adding `Connecting` and `Reconnecting` to the switch's first arm, as the
tasks first put it. The two are the same today, but a second list of the active states could fall
out of step with `IsActive` later. Then the session would show a station as stopped while the
notification shows its stop button, which is how #73 began.

### The session's state, not `OnPlay`
The fix is what the session reports, not what `OnPlay` does. With the session shown as playing,
Android draws the stop button and a headset sends pause. #73 first suggested making `OnPlay` stop
an active station. That would fix the headset, but the notification and the lock screen would still
draw a spinner with no button while the station connects.

## Risks / Trade-offs

- [The system media controls no longer show that a station is connecting] → The app's status line
  still does, and the session already showed a rebuffer the same way.
- [A future state that `IsActive` counts but shouldn't show as playing] → Each state `IsActive`
  counts is one whose stop button the notification already shows, so playing is the right state for
  each.
