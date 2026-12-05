# Design

## Context

`Player.ConnectAsync` sends a URL whose path ends in `.pls`, `.m3u` or `.m3u8` to `PlaylistAsync`,
which downloads it with `Playlists.DownloadAsync`, within `Connection.Limit` (10 seconds), and reads
the text as HLS or as a list of streams. Every other URL goes to `StreamAsync`, whose
`IcyStream.ReadAsync` sends its own request, asking for ICY titles with `Icy-MetaData: 1`, and plays
an answer whose content type is `audio/*` or `application/ogg`. `HlsStream.ReadAsync` calls
`DownloadAsync` too, for the variant and for each refresh of the media playlist. `DownloadAsync`
never looks at the content type.

## Goals / Non-Goals

**Goals:**
- A playlist URL that answers with audio plays as `StreamAsync` would play it, titles included.
- Every playlist that plays today still plays.

**Non-Goals:**
- Sniffing the body. The content type decides; an audio stream sent as `text/plain` stays
  unplayable, as it is today.
- URLs that aren't a playlist's by their path, and `IcyStream`'s own test for audio. A stream URL's
  answer is judged as now.
- HLS's own downloads. Once a URL is read as HLS, its variant and its refreshes are read as text
  whatever their type, as now.

## Decisions

**Only the first download of a round decides, and an audio answer is asked for again as a stream.**
The download `PlaylistAsync` makes reads the answer's headers before its body. On an audio type it
stops there, disposes of the answer, and reports it. `PlaylistAsync` has already added the URL to
the round's `tried` set, so it doesn't go through `StreamAsync`, whose guard would refuse it: it calls
`AttemptAsync` with `IcyStream.ReadAsync` itself, as `StreamAsync` does. `HlsStream`'s downloads
don't check the type.
- Alternative: play the answer already open. It was asked for without `Icy-MetaData`, so the
  station's titles would be lost, and `IcyStream` would need a second entry point that takes a
  response. Asking with `Icy-MetaData` for every playlist instead would change what playlist servers
  get.

**Audio is an `audio/` type, or `application/ogg`, that isn't a playlist's.** A playlist's type is an
`audio/` type whose subtype contains `mpegurl`, `m3u`, `scpls` or `pls`: `audio/x-mpegurl`,
`audio/mpegurl`, `audio/x-scpls`, `audio/scpls`, `audio/x-pls` and the like. The media type is
compared ignoring case, as `IcyStream` compares `audio/`, since servers send spellings such as
`audio/x-mpegURL`. `application/vnd.apple.mpegurl`, `application/x-mpegurl`, `text/*`,
`application/octet-stream` and a missing type don't start with `audio/`, so they're read as
playlists, as now.
- Alternative: an exact list of the four registered playlist types. A type it missed would send a
  real playlist to the stream path, where it never plays and is retried for ever (see Risks).
- Alternative: list the audio types (`audio/mpeg`, `audio/aac`, `audio/aacp`, `audio/ogg`, …). A
  type the list missed would fail as #54 does.

**`.m3u8` follows the same rule.** HLS is served as `application/vnd.apple.mpegurl` or
`audio/mpegurl`, both read as playlists; a server that answers an `.m3u8` URL with audio plays.

**The URL is the stream for the round's order.** Once it plays, it's the stream that played last,
so the next round starts with it, and asks it for a playlist again, which answers with audio again.
The skip-list (`Session.Skipped`) treats it as a stream: unsupported audio from it skips the URL, as
for any stream.

## Risks / Trade-offs

- [A real playlist served under an `audio/` type whose name says neither M3U nor PLS] → it's tried
  as a stream. Its text ends without playing, so the attempt counts as a failed connection, not as
  unsupported audio, and the URL is retried every round for ever, where today it plays. No such
  server is known; the subtype match covers every spelling of the registered types.
- [The extra request costs more than a round trip when the stream is sent chunked], as behind some
  proxies → .NET's handler drains an unread chunked body for reuse, up to 1 MiB or 2 seconds, so the
  server's connect burst is downloaded twice and a listener slot is held twice for that long.
  Icecast and Shoutcast answers carry neither a length nor chunking, so their connection just closes.
  Accepted, as only URLs that never played before pay it.
- [Up to 20 seconds before the next stream is tried] → the download has its 10-second limit, and the
  stream attempt that follows has its own, as any connection does. A server that answers with audio
  near the first limit and then sends nothing holds the round for both.
