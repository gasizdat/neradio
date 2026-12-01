# Design

## Context

`Player.ConnectAsync` sends a URL whose path ends in `.pls`, `.m3u` or `.m3u8` to `PlaylistAsync`,
which downloads it with `Playlists.DownloadAsync` and reads the text as HLS or as a list of streams.
Every other URL goes to `StreamAsync`, whose `IcyStream.ReadAsync` sends its own request, asking for
ICY titles with `Icy-MetaData: 1`, and plays an answer whose content type is `audio/*` or
`application/ogg`. `DownloadAsync` never looks at the content type.

## Goals / Non-Goals

**Goals:**
- A playlist URL that answers with audio plays as `StreamAsync` would play it, titles included.
- Every playlist that plays today still plays.

**Non-Goals:**
- Sniffing the body. The content type decides; an audio stream sent as `text/plain` stays
  unplayable, as it is today.
- URLs that aren't a playlist's by their path. They're streams already.

## Decisions

**The playlist request decides, and an audio answer is asked for again as a stream.**
`DownloadAsync` reads the answer's headers before its body. On an audio type it stops there,
disposes of the answer, and reports it, and `PlaylistAsync` hands the URL to the stream path. That
connects again, through `AttemptAsync` with `IcyStream.ReadAsync`, as any stream URL does.
- Alternative: play the answer already open. It was asked for without `Icy-MetaData`, so the
  station's titles would be lost, and `IcyStream` would need a second entry point that takes a
  response. Asking with `Icy-MetaData` for every playlist instead would change what playlist servers
  get. One more request, to a server that just answered, costs a fraction of a second at a start
  that already waits for 4 seconds of audio.

**Audio means `IcyStream`'s own test, less a playlist's types.** An answer is audio when
`IcyStream` would play it, an `audio/` type or `application/ogg`, and it isn't one of the types
playlists are served as: `audio/x-scpls`, `audio/scpls`, `audio/x-mpegurl` and `audio/mpegurl`.
One shared check keeps the stream path and the playlist path in agreement about what audio is.
`application/vnd.apple.mpegurl`, `application/x-mpegurl`, `text/*`, `application/octet-stream` and
a missing type don't start with `audio/`, so they're read as playlists, as now.
- Alternative: list the audio types (`audio/mpeg`, `audio/aac`, `audio/aacp`, `audio/ogg`, …). A
  type the list missed would silently fail again, which is #54's bug.

**`.m3u8` follows the same rule.** A server that answers an `.m3u8` URL with audio is rare, but
there's nothing to gain from treating it differently, and HLS answers with a playlist type.

**The URL is the stream for the round's order.** Once it plays, it's the stream that played last,
so the next round starts with it, and asks it for a playlist again, which answers with audio again.
The skip-list (`Session.Skipped`) treats it as a stream: unsupported audio from it skips the URL, as
for any stream.

## Risks / Trade-offs

- [A server that answers a playlist URL with a playlist under an audio type the check doesn't know,
  such as `audio/x-pls`] → it would be tried as a stream, fail as unsupported, and be skipped.
  `audio/x-pls` isn't a registered type, and no such server is known; the unit tests pin the four
  that are used, and a new one is a one-word change.
- [Two requests where there was one] → only for URLs that failed before this change.
