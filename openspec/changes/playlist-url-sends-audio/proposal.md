# Proposal

## Why

A station whose stream URL ends in `.pls` or `.m3u` never plays when its server answers that URL
with the audio itself (#54). The app reads any such URL as a playlist, by its path alone, as
"Playlist URLs" requires: it downloads the live stream as text until the 1 MiB limit, counts it as
a stream that failed to connect, and retries for ever.

It's common. Of the 16 `.pls` and `.m3u` URLs in a public list of stations that passed Radio
Browser's stream check, 15 answered with `audio/mpeg` or `audio/aacp`, as Shoutcast servers often do
for `listen.pls`. Real playlists exist too, such as `audio/x-scpls` ones, so both kinds have to work.

## What Changes

- **A playlist URL that answers with audio plays as a stream.** The app still asks such a URL for a
  playlist, and decides from the answer's content type: an audio type plays as a stream, as any
  other stream URL does, with its titles. A playlist's own types, including the ones that start
  with `audio/`, such as `audio/x-scpls` and `audio/x-mpegurl`, are read as a playlist, as now.
- **An answer with no content type, or a text or other type, is read as a playlist**, as now, so
  servers that send playlists as `text/plain` or `application/octet-stream` keep working.
- **Unchanged:** HLS, the 10-second limit for a playlist's download, the order a round tries a
  playlist's streams, and a URL that's not a playlist's.

User story: Feature 12, the formats the app must play, as stations give them. No open question is
settled.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `playback`: "Playlist URLs" says that a playlist URL answering with audio plays as a stream, with
  scenarios for it and for a playlist type that starts with `audio/`.

## Impact

- **`Neradio.Core`:** `Playlists.DownloadAsync` tells an audio answer from a playlist's, and
  `Player.PlaylistAsync` connects to the URL as a stream when it gets one.
- **Tests:** unit tests in `Neradio.Core.Tests` on `FakeHttp`, which already serves a content type of
  the test's choice.
- No new dependency, and no platform code.
