# Design

## Context

`Player.RunAsync` runs rounds until a stop. After each one it checks whether every stream is in
`session.Skipped`, which holds the unsupported ones, and if so ends with `PlayerState.Unsupported`. A
round's failures are otherwise all alike, and a status is lost in three places:

- `IcyStream.ReadAsync` returns when the answer isn't audio.
- `Playlists.DownloadUnlessAudioAsync`, which `PlaylistAsync` calls before there's any `Connection`, returns
  the same for every error status. So does `Playlists.DownloadAsync`, for an HLS variant.
- An HLS segment's download throws.

`session.Rounds` counts the rounds since the waits started over. A play and an interruption's end each
start a new session; a network change restarts the same one with `Rounds` at 0.

On 2026-12-24, one request was sent to each of 1,012 of the catalog's 18,770 stations: a random sample,
cut to at most three from one host. 6 answered 401 and 7 answered 403, none of them an HLS address. 6 of the
7 were on `streamtheworld.com`. 497 gave no HTTP answer within 6 seconds, so this shows that both statuses
occur, and not how common they are.

## Goals / Non-Goals

**Goals:** a clear end for a station that refuses every listener, without giving up on any that could
come back.

**Non-Goals:**

- Checking stations before they're played, and marking or hiding those that refused.
- Any other status. 404 and 5xx are what a restarting server answers.
- The catalog's build.

## Decisions

### Refusals are collected per round

`session.Refused` holds the URLs refused in the round under way, and is cleared as a round starts. For a
stream, and an HLS variant or segment, the connection notes the refusal where the status is read, and
`Player` adds the URL when the attempt ends, as it adds an unsupported one to `Skipped`. A playlist's
download returns the refusal beside its text, and `PlaylistAsync` adds the URL itself. A playlist whose
streams were all refused or skipped, with one refused, is added as well.

### A 403 on HLS doesn't count

Amazon S3, and a CDN in front of it, answers 403 for a file that doesn't exist, unless the caller may list
the bucket. So an HLS station whose encoder restarts can look like one that refuses. A 401 has no such
second meaning. An HLS station that's closed with 403 is therefore still retried for ever, as today.

### Six rounds

After a round in which every stream was refused or skipped, and one was refused, `session.RefusedRounds`
goes up; after any other it's 0, as after a network change. It starts over after an interruption too, which
ends the session, and whose end starts another. At six the run ends as it does for `Unsupported`, unless the
station has played since the user's Play. `LastPlayed` can't tell that, as it goes with its session. So a
session gets a `HasPlayed`: `Stop` keeps it in `Player` when an interruption starts, and `EndInterruption`
gives it to the new session. Six rounds use each of the waits up to 16 seconds once, 31 seconds in all.

*Alternative:* stop after the first refused round. A full Icecast server answers 403 too, and a listener
who leaves makes room.

### A state of its own

`PlayerState.Unavailable`, handled wherever `Unsupported` is, `RecentStations` (#144) included. One state with
a reason would touch more: the screens and the media controls switch on the state.

## Risks / Trade-offs

- [A server that's full for longer than half a minute stops being retried] → The app says so, and Play
  tries again. Without a station that has played, nobody is listening yet.
- [A Wi-Fi login page that answers 401 or 403 looks like a refusal] → The user presses Play again after
  logging in. Login pages usually answer 200 or a redirect to one.
