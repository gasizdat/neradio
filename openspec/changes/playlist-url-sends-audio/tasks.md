# Tasks

One group: the core, unit-tested in `Neradio.Core.Tests` on `FakeHttp` and the fake engine, as the
existing playlist tests are. No platform code changes.

## 1. Core

- [ ] 1.1 Move `IcyStream.IsAudio` where `Playlists` can share it, and add the playlist types from design.md as not audio. `DownloadAsync` reports an answer whose type is audio without reading its body, and `PlaylistAsync` then connects to the URL as `StreamAsync` does. Verify with `PlayerTests` named after the scenarios:
  - "Playlist URL that sends audio": a `.pls` URL and an `.m3u` URL each answering `audio/mpeg`, and one answering `audio/aacp`, play, and the requests are the URL twice, the second with `Icy-MetaData: 1`; an ICY title in that stream is shown;
  - "Playlist type that starts with audio": `.pls` with `audio/x-scpls` and `.m3u` with `audio/x-mpegurl` play the streams they list, and the URL isn't requested as a stream;
  - "Playlist without a content type": `.m3u` with no content type, and with `text/plain`, play the stream they list;
  - an `.m3u8` URL answering `audio/mpeg` plays as a stream;
  - a playlist URL whose audio stream is lost is tried again first in the next round, and plays again.

  The existing playlist and HLS tests pass unchanged.

## 2. Checks

- [ ] 2.1 Run `dotnet build Neradio.slnx`, `dotnet test --solution Neradio.Tests.slnf`, the `dotnet format whitespace` check, and `openspec validate playlist-url-sends-audio`. Verify that all pass. Then play the three URLs from #54 that answer with audio, and `http://classicrock109.com/tunein/cr109hi.pls`, which is a real playlist: by hand, or as real stations are, in #60's postponed row.

## Workflow follow-up

- Archive this change in the PR that finishes these tasks. It says `Fixes #54` and `Related: #60`.
