# Spec Delta

## MODIFIED Requirements

### Requirement: Playlist URLs
A stream URL whose path ends in `.pls`, `.m3u` or `.m3u8` SHALL be read as a playlist, unless it's an HLS playlist, or its server answers it with an audio content type other than a playlist's, which SHALL play as a stream. An audio content type is one that starts with `audio/`, or `application/ogg`; a playlist's is one whose name contains `mpegurl`, `m3u`, `scpls` or `pls`, in any case. An answer with no content type, or any other, is read as a playlist. The app SHALL download the playlist each time a round reaches it, and SHALL try the stream URLs it lists, in their order, in place of the playlist URL. A playlist that can't be downloaded within 10 seconds, or that lists no usable stream URL, SHALL count as a stream that failed to connect.

#### Scenario: PLS playlist
- **WHEN** a station's stream URL is a `.pls` file listing two stream URLs, and the first doesn't connect
- **THEN** the second one plays

#### Scenario: M3U playlist
- **WHEN** a station's stream URL is an `.m3u` file listing a stream URL
- **THEN** that stream plays

#### Scenario: HLS playlist isn't a list of streams
- **WHEN** a station's stream URL ends in `.m3u8` and is an HLS playlist
- **THEN** the app plays it as an HLS stream

#### Scenario: Playlist URL that sends audio
- **WHEN** a station's stream URL ends in `.pls` or `.m3u`, and its server answers it with `audio/mpeg` or another audio content type
- **THEN** the app plays that answer's stream as it plays any stream URL, with its titles, and doesn't count it as a failed connection

#### Scenario: Playlist type that starts with audio
- **WHEN** a station's `.pls` URL answers with `audio/x-scpls` or `audio/scpls`, or its `.m3u` URL with `audio/x-mpegurl`, `audio/mpegurl` or `audio/x-mpegURL`
- **THEN** the app reads it as a playlist and plays the streams it lists

#### Scenario: HLS served as audio/mpegurl
- **WHEN** a station's `.m3u8` URL answers with an HLS playlist as `audio/mpegurl`
- **THEN** the app plays it as an HLS stream

#### Scenario: Playlist without a content type
- **WHEN** a station's `.m3u` URL answers with no content type, or with `text/plain`, and lists a stream URL
- **THEN** the app reads it as a playlist and plays that stream

#### Scenario: Playlist can't be downloaded
- **WHEN** a station's only stream URL is a playlist, and downloading it fails
- **THEN** the app treats it as a stream that failed to connect and keeps retrying

#### Scenario: Playlist server doesn't answer
- **WHEN** a station's primary stream URL is a playlist whose server accepts the connection but sends nothing, and its alternate is an MP3 stream
- **THEN** the app gives up on the playlist after 10 seconds, and the alternate plays

#### Scenario: Playlist without usable streams
- **WHEN** a station's only stream URL is a playlist that lists no usable stream URL
- **THEN** the app treats it as a stream that failed to connect and keeps retrying

#### Scenario: Lost connection on a stream from a playlist
- **WHEN** a station plays the second stream its `.pls` playlist lists, and that connection is lost
- **THEN** the next round tries that stream first, and downloads the playlist only if that stream fails
