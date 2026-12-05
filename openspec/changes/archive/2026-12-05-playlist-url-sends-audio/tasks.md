# Tasks

One group: the core, unit-tested in `Neradio.Core.Tests` on `FakeHttp` and the fake engine, as the
existing playlist tests are, then checks on Windows 11 and the Galaxy A73. No platform code changes.

## 1. Core

- [x] 1.1 Let `FakeHttp`'s `Text` and `Stream` serve an answer with no content type. Verify that the existing tests pass unchanged.
- [x] 1.2 Add the playlist-type test from design.md to `Playlists`, with audio being `IcyStream`'s test less it. The download `PlaylistAsync` makes reports an audio answer without reading its body, and `PlaylistAsync` then calls `AttemptAsync` with `IcyStream.ReadAsync`. `IcyStream`'s own test and `HlsStream`'s downloads don't change. Verify with `PlayerTests` named after the scenarios:
  - "Playlist URL that sends audio": a `.pls` URL and an `.m3u` URL each answering `audio/mpeg`, and one answering `audio/aacp`, play, and the requests are the URL twice, the second with `Icy-MetaData: 1`; an ICY title in that stream is shown;
  - "Playlist type that starts with audio", as a theory over `audio/x-scpls`, `audio/scpls`, `audio/x-mpegurl`, `audio/mpegurl` and `audio/x-mpegURL`: the playlist's streams play, and the URL isn't requested again;
  - an `.m3u8` HLS playlist answering `audio/mpegurl` plays as HLS, and one answering `audio/mpeg` plays as a stream;
  - "Playlist without a content type": `.m3u` with no content type, and with `text/plain`, play the stream they list;
  - an HLS refresh answering an audio type is still read as a playlist;
  - a stream URL that isn't a playlist's, answering `audio/x-mpegurl` with MP3 audio, still plays;
  - a playlist URL whose audio stream is lost is tried again first in the next round, and plays again.

  The existing playlist and HLS tests pass unchanged.

## 2. Checks

- [x] 2.1 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, the `dotnet format whitespace` check, and `openspec validate playlist-url-sends-audio`. Verify that all pass.
- [x] 2.2 On Windows 11 and on the Galaxy A73, play the three URLs from #54 that answer with audio, among them the `audio/aacp` ones, which Windows decodes with its own decoder, and `http://classicrock109.com/tunein/cr109hi.pls`, which is a real playlist. These are real stations, so they go to #60's postponed row.

  All four played on both. By then none of #54's URLs sent `audio/aacp`: all three answered `audio/mpeg`, one after a redirect. A playlist URL that sends AAC is checked only by `PlayerTests`. Windows' own decoder played the AAC stations Radio Record Deep and Radio Swiss Jazz.

## Workflow follow-up

- Archive this change in the PR that finishes these tasks. It says `Fixes #54` and `Related: #60`.
