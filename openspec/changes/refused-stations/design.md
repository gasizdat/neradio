# Design

## Context

`Player.RunAsync` runs rounds until a stop. After each one it checks whether every stream is in
`session.Skipped`, which holds the unsupported ones, and if so ends with `PlayerState.Unsupported`. A
round's failures are otherwise all alike: `IcyStream.ReadAsync` returns when the answer isn't audio,
`Playlists` returns no text for an error status, and `HlsStream` throws.

`session.Rounds` counts the rounds since the waits started over, and `session.LastPlayed` is null until a
stream of the session has played. A play and an interruption's end start a new session; a network change
restarts the same one with `Rounds` at 0.

## Goals / Non-Goals

**Goals:** a clear end for a station that refuses every listener, without giving up on any that could
come back.

**Non-Goals:**

- Checking stations before they're played, and marking or hiding those that refused.
- Any other status. 404 and 5xx are what a restarting server answers, and #105 found only 401.
- The catalog's build.

## Decisions

### Refusals are collected per round

`session.Refused` holds the URLs refused in the round under way, and is cleared as a round starts. A
connection notes a 401 or 403 where the status is read, and `Player` adds the URL when the attempt ends,
as it adds an unsupported one to `Skipped`. A playlist whose streams were all refused or skipped, with one
refused, is added as well.

### Six rounds

After a round in which every stream was refused or skipped, and one was refused, `session.RefusedRounds`
goes up; after any other it's 0, as after a network change. At six, with `LastPlayed` null, the run ends as
it does for `Unsupported`. Six rounds use each of the waits up to 16 seconds once, 31 seconds in all.

*Alternative:* stop after the first refused round. A full Icecast server answers 403 too, and a listener
who leaves makes room.

### A state of its own

`PlayerState.Unavailable`, handled wherever `Unsupported` is. One state with a reason would touch more:
the screens and the media controls switch on the state.

## Risks / Trade-offs

- [A server that's full for longer than half a minute stops being retried] → The app says so, and Play
  tries again. Without a station that has played, nobody is listening yet.
- [A Wi-Fi login page that answers 403 looks like a refusal] → The user presses Play again after logging
  in. Login pages usually answer 200 or a redirect to one.
