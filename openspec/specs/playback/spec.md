# playback Specification

## Purpose
Defines how the app plays a radio station: the stream formats it plays, the track titles it reads, how it keeps a station playing through lost connections, and how it plays in the background under the system's controls.

## Requirements

### Requirement: One station at a time
One station SHALL be selected at a time, and apart from a switch between stations only the selected station SHALL be heard. Playing a station SHALL make it the selected station at once. The station that was selected SHALL stop at once when nothing of it is heard, unless it rebuffers, and otherwise SHALL play on as in "Crossfade between stations": until the new one is ready, or until the switch is cancelled.

#### Scenario: Playing another station
- **WHEN** a station is playing and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one plays until the second is ready and stops once the crossfade ends, and the second one plays

#### Scenario: Playing another station with the crossfade off
- **WHEN** the crossfade setting is off, a station is playing, and the user plays another one
- **THEN** the second one becomes the selected station at once, the first one plays until the second one is ready and then falls silent at once, and the second one plays

#### Scenario: Playing a station while nothing is heard
- **WHEN** a station's connection is lost and its buffer runs out, and while it reconnects the user plays another one
- **THEN** the first one stops at once, and the second one starts as a plain Play does: if it can't be reached, it keeps reconnecting, and the first one doesn't come back

### Requirement: Stopping a live stream
Stopping SHALL disconnect from the stream and end any reconnecting. The station SHALL stay selected, and Play SHALL connect to its live broadcast again, not resume from where it stopped. The pause button of the system media controls SHALL stop playback.

#### Scenario: Stop and play again
- **WHEN** the user stops a station, waits a minute, and presses Play
- **THEN** the same station plays from its live broadcast, not from where it stopped

#### Scenario: Stopping while reconnecting
- **WHEN** the user stops playback while the app is reconnecting
- **THEN** the app makes no further connection attempts

### Requirement: Stream formats
The app SHALL play streams in these formats: MP3; AAC, including HE-AAC; Ogg Vorbis; Opus in Ogg; and HLS with AAC audio, in MPEG-TS or packed-audio segments. HLS with segments in fragmented MP4 SHALL count as a format the app can't play, as "Unsupported formats" says.

#### Scenario: MP3 stream
- **WHEN** the user plays a station whose stream is MP3
- **THEN** it plays

#### Scenario: AAC stream
- **WHEN** the user plays a station whose stream is AAC-LC
- **THEN** it plays

#### Scenario: HE-AAC stream
- **WHEN** the user plays a station whose stream is HE-AAC
- **THEN** it plays

#### Scenario: Ogg Vorbis stream
- **WHEN** the user plays a station whose stream is Ogg Vorbis
- **THEN** it plays

#### Scenario: Opus stream
- **WHEN** the user plays a station whose stream is Opus in Ogg
- **THEN** it plays

#### Scenario: HLS stream
- **WHEN** the user plays a station whose stream URL is an HLS playlist with AAC audio in MPEG-TS segments
- **THEN** it plays

### Requirement: Plain-http streams
The app SHALL play stream URLs and playlist URLs that use plain http, on Android as well as on Windows.

#### Scenario: http stream on Android
- **WHEN** the user plays, on Android, a station whose only stream URL starts with `http://`
- **THEN** it plays

### Requirement: Playlist URLs
A stream URL whose path ends in `.pls`, `.m3u` or `.m3u8` SHALL be read as a playlist, unless it's an HLS playlist, or its server answers it with an audio content type other than a playlist's, which SHALL play as a stream. An audio content type is one that starts with `audio/`, or `application/ogg`; a playlist's is one whose name contains `mpegurl`, `m3u`, `scpls` or `pls`, in any case. An answer with no content type, or any other, is read as a playlist.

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

### Requirement: Streams from a playlist
The app SHALL download a playlist each time a round reaches it, and SHALL try the stream URLs it lists, in their order, in place of the playlist URL. A playlist that can't be downloaded within 10 seconds, or that lists no usable stream URL, SHALL count as a stream that failed to connect.

#### Scenario: PLS playlist
- **WHEN** a station's stream URL is a `.pls` file listing two stream URLs, and the first doesn't connect
- **THEN** the second one plays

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

### Requirement: Unsupported formats
A stream that sends audio in a format the app can't play SHALL be skipped until playback stops. An HTTP error status, or a response that isn't audio, SHALL count as a failed connection instead, and SHALL NOT skip the stream. When every stream of the station has been skipped, playback SHALL stop, and the app SHALL tell the user that the station's format isn't supported. In a switch between stations, until the new station is ready, "The new station's first round decides a switch" applies instead.

#### Scenario: Primary in an unsupported format
- **WHEN** a station's primary stream is in a format the app can't play, and its alternate is MP3
- **THEN** the alternate plays

#### Scenario: No playable stream
- **WHEN** every stream of a station is in a format the app can't play
- **THEN** playback stops, the app tells the user the format isn't supported, and it doesn't retry

#### Scenario: Server answers with an error
- **WHEN** a station's only stream answers with an HTTP error, such as 404 while the station's server restarts
- **THEN** the app counts it as a failed connection and keeps retrying, and the station plays once the server sends audio again

#### Scenario: Wi-Fi login page
- **WHEN** the phone is on a Wi-Fi network that answers every request with its login page
- **THEN** the app counts each attempt as a failed connection and keeps retrying, and the station plays after the user logs in

### Requirement: Track titles
While a station plays, the app SHALL show the track title the stream reports: ICY metadata in MP3 and AAC streams, and comments in Ogg streams. A title that's empty after trimming SHALL count as no title: the app shows no title, and that isn't a title change. Any other title SHALL count as a title change when it differs from the last title that wasn't empty.

#### Scenario: New title
- **WHEN** an MP3 stream reports the title `Artist A - Song 1`, then `Artist B - Song 2`
- **THEN** the app shows `Artist B - Song 2`, and each of the two titles counts as a title change

#### Scenario: Title in an Ogg stream
- **WHEN** an Ogg Vorbis stream starts a new track whose comments carry a new title
- **THEN** the app shows the new title, and that counts as a title change

#### Scenario: Empty title
- **WHEN** a stream reports the title `Artist A - Song 1`, then an empty title
- **THEN** the app shows no title, and the empty title doesn't count as a title change

#### Scenario: Station without titles
- **WHEN** a stream never reports a title
- **THEN** the app shows no title and reports no title changes

### Requirement: Repeated titles aren't changes
A title equal to the last title that wasn't empty SHALL NOT count as a title change. That includes a title that follows an empty one, and the first title the stream reports after a reconnect or after an interruption. The app SHALL forget the last title when the user plays a station.

#### Scenario: Stream repeats its title
- **WHEN** a stream reports the same title several times in a row
- **THEN** that counts as one title change, not several

#### Scenario: Same title after an empty one
- **WHEN** a stream reports `Artist A - Song 1`, then an empty title, then `Artist A - Song 1` again
- **THEN** the app shows `Artist A - Song 1` again, and that doesn't count as a title change

#### Scenario: Same title after a reconnect
- **WHEN** the app reconnects to a station, and the stream reports the title it reported before the connection was lost
- **THEN** that doesn't count as a title change

#### Scenario: Same title after the user plays the station again
- **WHEN** the user stops a station whose last title was `Artist A - Song 1`, plays it again, and the stream reports `Artist A - Song 1`
- **THEN** that counts as a title change

### Requirement: Titles show with their audio
A title SHALL be shown, and SHALL count as a title change, when the audio that follows it in the stream starts to play, not when it's downloaded.

#### Scenario: Title arrives ahead of its audio
- **WHEN** a stream reports a new title while 30 seconds of audio are buffered ahead of it
- **THEN** the app shows the new title about 30 seconds later, when that audio plays, and the title change counts then

### Requirement: Lost connections
The app SHALL count a connection as lost when it fails, when the stream ends, or when no data has arrived for 10 seconds. An HLS stream receives its data a segment at a time, so its limit SHALL be 10 seconds plus its playlist's target duration. A connection attempt that gets no audio data within 10 seconds SHALL count as failed.

#### Scenario: Server closes the connection
- **WHEN** the server closes the connection while a station plays
- **THEN** the app counts the connection as lost and reconnects

#### Scenario: Stalled stream
- **WHEN** the connection stays open but no data arrives for 10 seconds
- **THEN** the app counts the connection as lost and reconnects

#### Scenario: Short pause in the data
- **WHEN** no data arrives for 9 seconds and then data arrives again
- **THEN** the app keeps the connection and doesn't reconnect

#### Scenario: HLS segments
- **WHEN** an HLS stream's playlist has a target duration of 10 seconds, and a new segment arrives every 10 seconds
- **THEN** the app keeps the connection and doesn't reconnect

#### Scenario: Stalled HLS stream
- **WHEN** an HLS stream's playlist has a target duration of 10 seconds, and no new segment arrives for 20 seconds
- **THEN** the app counts the connection as lost and reconnects

### Requirement: Connection rounds
The app SHALL connect in rounds. A round tries each stream of the station that hasn't been skipped, once and without waits, until one plays or all have failed. When the user plays a station, or it plays again after an interruption, the round starts with the primary stream. Later rounds start with the stream that played last, even one a playlist listed. The others follow in the station's order. While reconnecting, the app SHALL show that it's reconnecting.

#### Scenario: Dead primary when starting
- **WHEN** the user plays a station whose primary stream doesn't connect and whose alternate does
- **THEN** the alternate plays, without a wait between the two attempts

#### Scenario: Lost connection on an alternate
- **WHEN** a station plays from its alternate stream and that connection is lost
- **THEN** the next round tries the alternate first, then the primary

#### Scenario: Reconnecting is shown
- **WHEN** the app is reconnecting
- **THEN** it shows that it's reconnecting, and the station stays the one selected

### Requirement: Waits between rounds
The first round SHALL start at once, and each later one after a wait of 1, 2, 4, 8 and 16 seconds, in that order, then 30 seconds for every round after that. A lost connection SHALL NOT restart this sequence. It starts over only when the user plays a station, when a station plays again after an interruption, when the network changes, or once a connection has held for 60 seconds since its audio started, rebuffering included. The app SHALL keep reconnecting until playback stops.

#### Scenario: Every stream keeps failing
- **WHEN** a connection that has held for 60 seconds since its audio started is lost, and every round after it fails
- **THEN** the rounds start at once, then after waits of 1, 2, 4, 8, 16, 30, 30 seconds, and so on

#### Scenario: Long outage
- **WHEN** every round has failed for an hour
- **THEN** the app is still starting a round every 30 seconds

#### Scenario: Stream drops soon after reconnecting
- **WHEN** the second round reconnects, and the connection is lost again after 20 seconds of audio
- **THEN** the next round starts after a wait of 2 seconds

#### Scenario: Stream drops after playing a while
- **WHEN** a connection has held for 60 seconds since its audio started, and it's lost
- **THEN** the first round starts at once

#### Scenario: Rebuffering counts toward the 60 seconds
- **WHEN** a connection's audio plays for 10 seconds, the station rebuffers for 50 seconds, and the connection is then lost
- **THEN** the first round starts at once

### Requirement: Network changes
While a station connects, plays or reconnects, and the device switches to another network or connects to one after having none, the app SHALL start the sequence in "Waits between rounds" over, with its first round at once. It SHALL drop the old connection, even if audio still arrives on it; abandon a round under way; and skip any wait in progress.

#### Scenario: Wi-Fi to cellular
- **WHEN** a station plays over Wi-Fi on a phone, and the phone switches to cellular
- **THEN** the station keeps playing without the user doing anything, and any silence lasts at most 5 seconds

#### Scenario: Airplane mode on and off
- **WHEN** a station plays, airplane mode is turned on for a minute and then off
- **THEN** audio returns within 5 seconds of the phone reconnecting to a network, without the user doing anything

#### Scenario: First round on the new network fails
- **WHEN** the waits have reached 30 seconds, the phone connects to a network, and the round that starts at once fails
- **THEN** the next round starts after a wait of 1 second

### Requirement: Buffered audio while reconnecting
While it reconnects, the app SHALL keep playing the audio it has already buffered. When it reconnects before that audio runs out, the station SHALL play on without silence.

#### Scenario: Short drop
- **WHEN** the server closes the connection, and the app reconnects before the buffered audio runs out
- **THEN** the station plays on without silence

### Requirement: No repeated audio after an HLS reconnect
After an HLS stream reconnects, the station SHALL go on with the segment that follows the last one the app downloaded, so no audio plays twice. Segments of a connection whose audio never played SHALL NOT count. When no segment counts, or the playlist no longer lists the next one, the station SHALL go on from the live broadcast.

#### Scenario: HLS reconnect
- **WHEN** an HLS stream plays, and its connection is lost after the app downloaded its segment 100, and the playlist the app reconnects to lists segments 98 to 105
- **THEN** the station goes on with segment 101, and nothing from segments 98 to 100 plays again

#### Scenario: HLS reconnect after a long outage
- **WHEN** an HLS stream reconnects, and its playlist no longer lists the segment that follows the last one the app downloaded
- **THEN** the station goes on from the live broadcast

### Requirement: Background playback
A station SHALL keep playing on Android with the screen off or another app in front, and on Windows with the app minimized or behind other windows.

#### Scenario: Screen off on Android
- **WHEN** the user plays a station on an Android phone that's not charging, turns the screen off and leaves the phone for 30 minutes
- **THEN** audio plays the whole time, and the lock-screen controls still work at the end

#### Scenario: Another app in front on Android
- **WHEN** a station plays and the user switches to another app
- **THEN** the station keeps playing

#### Scenario: Minimized on Windows
- **WHEN** a station plays and the user minimizes the app on Windows
- **THEN** the station keeps playing

### Requirement: System media controls
The system media controls SHALL show the station's name, logo and current track title, and SHALL let the user play and stop the station. While the station connects, reconnects, rebuffers or waits for an interruption to end, they SHALL show that in place of the title (see "Status in the system media controls"). On Android they are the media notification, the lock screen, and the buttons of Bluetooth and wired headsets; on Windows, the system media controls, the keyboard's media keys included.

#### Scenario: Title on the lock screen
- **WHEN** the track title changes while an Android phone is locked
- **THEN** the lock screen shows the new title

#### Scenario: Headset button
- **WHEN** a station plays on Android and the user presses the play/pause button of a Bluetooth or wired headset
- **THEN** playback stops, and pressing it again plays the station

#### Scenario: Media key on Windows
- **WHEN** a station plays on Windows and the user presses the keyboard's play/pause media key
- **THEN** playback stops, and pressing it again plays the station

#### Scenario: Title in Windows' media controls
- **WHEN** the track title changes on Windows
- **THEN** Windows' media controls show the station's name and the new title

### Requirement: SVG logos in the system media controls
On Windows and Android, a logo from a station list that is an SVG picture SHALL show in the system media controls, as the lists' other logos do, also while the app is out of sight or the phone's screen is off. It SHALL be drawn sharp at the size they show it, however small the size the file gives. An SVG that can't be drawn, one larger than 4 MiB, and one that loads after Android has ended the app's page in the background and before the app shows again, SHALL leave them with no logo.

#### Scenario: SVG logo on Windows
- **WHEN** the user plays a station whose list gives it an SVG logo, on Windows
- **THEN** Windows' media controls show that logo

#### Scenario: SVG logo on Android
- **WHEN** the user plays a station whose list gives it an SVG logo, on Android
- **THEN** the media notification and the lock screen show that logo

#### Scenario: Screen off before the logo comes
- **WHEN** the user plays a station with an SVG logo on Android, and turns the screen off before the logo has loaded
- **THEN** the lock screen shows the logo once it has loaded

#### Scenario: Small SVG
- **WHEN** a station's SVG logo gives its size as 68 by 68 px
- **THEN** the system media controls show it as sharp as a logo of 512 by 512 px

#### Scenario: SVG that can't be drawn
- **WHEN** a station with a logo plays, and the user switches to one whose logo is a damaged SVG file
- **THEN** the system media controls show the new station's name and no logo, and the station plays

### Requirement: Phone calls and other interruptions
On Android, when a phone call, or anything else that takes the audio for a while, such as an alarm or a voice assistant, starts while a station plays or the app connects to it, the app SHALL stop. When the interruption ends, the app SHALL play the station again, unless the station was stopped in the meantime for any reason, such as by the user or by unplugged headphones. On Windows nothing is required: the system handles calls.

#### Scenario: Incoming call
- **WHEN** a phone call starts while a station plays on Android
- **THEN** playback stops, and the station plays again when the call ends

#### Scenario: Stopped during a call
- **WHEN** a phone call stops playback on Android, and the user stops playback before the call ends
- **THEN** the station doesn't play when the call ends

#### Scenario: Headphones unplugged during a call
- **WHEN** a phone call stops playback on Android, and the headphones are unplugged before the call ends
- **THEN** the station doesn't play when the call ends

### Requirement: Short prompts from other apps
On Android, while another app plays a short prompt, such as a navigation instruction, the app SHALL lower its volume to the level chosen under "Music under prompts" (settings), and restore it after the prompt, or once the user plays a station during it, unless that cancels a switch. A choice made during a prompt SHALL apply from the next one. On Windows nothing is required.

#### Scenario: Navigation prompt
- **WHEN** a navigation app speaks an instruction while a station plays on Android
- **THEN** the station's volume drops during the instruction and comes back after it

#### Scenario: Lowered to the level chosen
- **WHEN** "Music under prompts" is Half, and a navigation app speaks an instruction while a station plays on Android
- **THEN** the station plays at half its volume during the instruction, and at its full volume after it

#### Scenario: Silent under prompts
- **WHEN** "Music under prompts" is Silent, and a navigation app speaks an instruction while a station plays on Android
- **THEN** the station can't be heard during the instruction, keeps playing, and is heard again after it

#### Scenario: Not lowered
- **WHEN** "Music under prompts" is Not lowered, and a navigation app speaks an instruction while a station plays on Android
- **THEN** the station's volume stays as it was

### Requirement: Another app takes over
On Android, when another app starts playing audio for an indefinite time, such as music, the app SHALL stop and SHALL NOT start again on its own. On Windows nothing is required.

#### Scenario: Music app starts
- **WHEN** a station plays on Android and the user starts music in another app
- **THEN** the station stops, and it doesn't start again when the music ends

### Requirement: Audio output changes
On Android, when wired headphones are unplugged or a Bluetooth audio device disconnects, the app SHALL stop playback. On Windows, when the output device in use is removed, playback SHALL carry on through the new default output device.

#### Scenario: Headphones unplugged on Android
- **WHEN** a station plays through headphones on Android and the headphones are unplugged
- **THEN** playback stops, and nothing plays from the phone's speaker

#### Scenario: Headphones unplugged on Windows
- **WHEN** a station plays through USB or Bluetooth headphones on Windows and they're disconnected
- **THEN** the station keeps playing through the new default output device

### Requirement: Crossfade between stations
When the user plays a station while another is audible, the old one SHALL play on, and keep downloading, until the new one has buffered enough to start. Then, with the crossfade setting (settings) on, the old one's connection SHALL close, and over 2 seconds the old one SHALL fade out and the new one fade in. With the setting off, the old one SHALL fall silent at once as the new one starts. The setting SHALL be read when the new one is ready; a crossfade under way SHALL finish as it started.

#### Scenario: Switch with no pause
- **WHEN** a station plays and the user plays another one, which connects and buffers in 3 seconds
- **THEN** the first one plays on for those 3 seconds, then the two overlap for 2 seconds, the first fading out and the second fading in, and there's no silence

#### Scenario: New station slow to connect
- **WHEN** a station with 15 seconds of audio buffered plays, and the user plays another one, whose first stream connects and buffers in 40 seconds
- **THEN** the first one plays on for those 40 seconds, downloading as it plays, and then fades into the second one

#### Scenario: Old station's buffer runs out first
- **WHEN** the user plays another station, and the old one's buffer runs out while its connection is still open
- **THEN** the old one rebuffers as the selected station would, its level doubling at each stall, and when the new one is ready, it starts with a fade if the old one is heard, and at once at full volume otherwise

#### Scenario: Old station's connection lost during a switch
- **WHEN** the user plays another station, and the old one's connection is lost before the new one is ready
- **THEN** the old one plays out its buffer without reconnecting, and falls silent when it runs out

#### Scenario: New station never connects
- **WHEN** a station plays and the user plays another one, whose streams all fail to connect
- **THEN** after the new station's first round, the first one is the selected station again and plays on, the app says that the new station couldn't be reached, and it makes no more connections to the new one

#### Scenario: Network change while the old station plays out
- **WHEN** the user plays another station while one plays, and the network changes before the new one is ready
- **THEN** the old one's connection is dropped and it plays on from its buffer, and the new station's first round starts over and decides the switch

#### Scenario: One download at a time
- **WHEN** the user plays another station while one plays, and the new one is ready
- **THEN** the old one's connection is closed, and only the new one downloads

#### Scenario: Plain Play doesn't fade
- **WHEN** nothing is audible and the user plays a station
- **THEN** the station starts at full volume as soon as it's ready, with no fade

#### Scenario: Stop doesn't fade
- **WHEN** a station plays and the user stops it
- **THEN** it falls silent at once

#### Scenario: Crossfade off
- **WHEN** the crossfade setting is off, a station plays, and the user plays another one
- **THEN** the first one plays on until the second one is ready, then falls silent at once as the second one starts, with no fade

#### Scenario: Setting turned off during a crossfade
- **WHEN** two stations fade into each other, and the user turns the crossfade setting off
- **THEN** the fade finishes as it started

### Requirement: Selected station during a crossfade
From the moment the user plays a station, the app SHALL show it as the selected station, with its own state and titles, in the app and in the system media controls. A title that the old station's audio carries SHALL NOT be shown, and SHALL NOT count as a title change. When the switch is cancelled, the old station SHALL be shown again as the selected station, in the state it's in (playing, buffering or reconnecting), with the title its audio has reached, which SHALL NOT count as a title change.

#### Scenario: Selected station while the old one plays out
- **WHEN** the user plays another station while one plays, and the new one is still connecting
- **THEN** the app shows the new station, connecting, and the system media controls show the new station as playing, while the old one is still heard

#### Scenario: Old station's title arrives during the overlap
- **WHEN** the old station's audio reaches a new title while it plays on
- **THEN** the app shows no title from it, and that title doesn't count as a title change

#### Scenario: Old station shown again
- **WHEN** a station plays a title, its audio reaches two more titles while the user switches to another station, and the switch is cancelled
- **THEN** the app and the system media controls show the old station, playing, with the last title its audio has reached, and none of those titles counts as a title change

### Requirement: What ends a crossfade
Anything that stops playback during a switch SHALL silence both stations at once: the user's stop, a phone call or another interruption, another app taking over, unplugged headphones, and the sleep timer running out. Playing a third station SHALL silence at once a station that fades out; the station that is heard SHALL be the old station of the new switch, and a station not yet heard SHALL stop at once.

#### Scenario: Stop while the old station plays out
- **WHEN** the user plays another station while one plays, and stops playback before the new one is ready
- **THEN** nothing plays, at once

#### Scenario: Call during the crossfade
- **WHEN** a phone call starts on Android while two stations fade into each other
- **THEN** both fall silent at once, and when the call ends the new station plays again without a fade

#### Scenario: Third station
- **WHEN** the user plays a second station while one plays, and a third before the second is ready
- **THEN** the second one stops at once, the first one plays on until the third one is ready, and the third one's first round decides the new switch

#### Scenario: Third station during the fade
- **WHEN** two stations fade into each other, and the user plays a third
- **THEN** the station that fades out falls silent at once, and the one that fades in plays on until the third one is ready

#### Scenario: New station in an unsupported format
- **WHEN** the user plays another station while one plays, and no stream of the new one is in a format the app can play
- **THEN** the switch is cancelled, the old one plays on, and the app says that the new station couldn't be reached

### Requirement: Reconnects don't crossfade
The crossfade SHALL apply only between two different stations. When a station's connection is lost, or the network changes, the station's new connection SHALL take over as it does without a crossfade: once the old connection's buffered audio runs out, with no fade.

#### Scenario: Lost connection
- **WHEN** a station's connection is lost while it plays, and the app reconnects before its buffered audio runs out
- **THEN** the new connection's audio follows the old one's with no fade and no overlap

#### Scenario: Network change
- **WHEN** the network changes while a station plays
- **THEN** the station's new connection takes over with no fade

### Requirement: Rebuffering after a stall
When the selected station's buffered audio runs out while its connection is still open, the station SHALL fall silent, and SHALL play on only once the level in "Rebuffering level" is buffered again, not as each piece of audio arrives. It SHALL then fade in over a fraction of a second instead of starting at full volume.

#### Scenario: Link slower than the stream
- **WHEN** a station plays, its buffer runs out, and audio keeps arriving at 70% of the rate the stream plays it
- **THEN** the station stays silent until 4 seconds of audio are buffered, then plays on, and it doesn't play the audio that arrives before that

#### Scenario: Fade-in after rebuffering
- **WHEN** a station plays on after rebuffering
- **THEN** its volume rises from silence to full over a fraction of a second

### Requirement: Connection ends while rebuffering
When the station's connection ends while it rebuffers, because the connection is lost or the network changes, it SHALL play what it has buffered at once, fading in as after a rebuffer, without waiting for the level. A station whose connection has ended SHALL NOT rebuffer: when its buffer runs out, it falls silent. In a switch, an old station that still rebuffers when the new one is ready SHALL stop at once, and the new one SHALL start without a fade.

#### Scenario: Connection lost while rebuffering
- **WHEN** a station rebuffers with 3 seconds of audio buffered, and no data arrives for 10 seconds
- **THEN** the app counts the connection as lost and reconnects, the station plays its 3 seconds at once, and the new connection's audio plays once 4 seconds of it are buffered

#### Scenario: Switch while rebuffering
- **WHEN** a station rebuffers with 3 seconds of audio buffered, and the user plays another station, which is ready before the old one's level is buffered
- **THEN** the old station keeps downloading and waits for its level while the new one connects, and when the new one is ready, the old one stops and the new one starts at once at full volume

#### Scenario: Old station runs out during a crossfade
- **WHEN** the new station is ready in a switch, and the old one's buffer runs out before the fade ends
- **THEN** the old one falls silent and doesn't play again, and the new one plays on

### Requirement: Rebuffering counts as playing
While the selected station rebuffers, it SHALL count as playing for every other requirement: stopping it, the sleep timer, an interruption, a network change, a switch to another station, background playback, and the screens' play and stop buttons. The exceptions are the waves around the play button (station-page), which show only while the station's state is Playing, and the text that the status line (app-shell) and the system media controls show in place of the title.

#### Scenario: Stop while rebuffering
- **WHEN** a station rebuffers and the user presses its stop button in Browse
- **THEN** playback stops, as it does while the station plays

#### Scenario: Network change while rebuffering
- **WHEN** a station rebuffers and the network changes
- **THEN** the app shows that it's reconnecting, and the station plays what it has buffered

#### Scenario: Screen off while rebuffering
- **WHEN** a station rebuffers on Android with the screen off
- **THEN** the app keeps the audio focus and its background playback, and the station plays on once it has rebuffered

#### Scenario: Waves while rebuffering
- **WHEN** a station rebuffers and the user opens its page
- **THEN** its play button shows no waves, and still stops the station

### Requirement: Rebuffering level
The first stall SHALL wait for 4 seconds of audio, and each further one for twice the level of the one before, up to 16 seconds, however many times the station stalls. The level SHALL start over at 4 seconds when the user plays a station, when a station plays again after an interruption, and when the network changes, and at nothing else, a reconnect included. A new connection SHALL still start to play once 4 seconds of its audio are buffered.

#### Scenario: Repeated stalls
- **WHEN** a station's buffer runs out four times while it plays
- **THEN** the station waits for 4, 8, 16 and 16 seconds of audio, in that order

#### Scenario: Many stalls
- **WHEN** a station's buffer runs out 50 times while it plays
- **THEN** every stall after the second waits for 16 seconds of audio

#### Scenario: Level kept across a reconnect
- **WHEN** a station has stalled twice, its connection is lost, and the app reconnects
- **THEN** the new connection starts to play once 4 seconds are buffered, and its first stall waits for 16 seconds of audio

#### Scenario: Level kept after a long stretch without stalls
- **WHEN** a station has stalled twice, then plays for an hour without stalling, and stalls again
- **THEN** it waits for 16 seconds of audio

#### Scenario: Network change
- **WHEN** a station has stalled three times, the network changes, and the station stalls again
- **THEN** it waits for 4 seconds of audio

#### Scenario: Stall as the network changes
- **WHEN** a station has stalled three times, its buffer runs out again just as the network changes, and the new connection stalls
- **THEN** the new connection waits for 4 seconds of audio

#### Scenario: Playing the station again
- **WHEN** a station has stalled three times, the user stops it and plays it again, and it stalls
- **THEN** it waits for 4 seconds of audio

### Requirement: Rebuffering in the system media controls
While the selected station rebuffers, the system media controls on Android and on Windows SHALL show it as playing, with the control that stops it, and a headset's or keyboard's play/pause button SHALL stop it.

#### Scenario: Rebuffering on Android
- **WHEN** a station rebuffers on Android
- **THEN** the notification and the lock screen show it as playing, and their stop button stops the station

#### Scenario: Headset button while rebuffering
- **WHEN** a station rebuffers on Android and the user presses the play/pause button of a Bluetooth or wired headset
- **THEN** playback stops, and pressing it again plays the station

#### Scenario: Rebuffering on Windows
- **WHEN** a station rebuffers on Windows
- **THEN** Windows' media controls still show the station as playing

### Requirement: Connecting in the system media controls
While the selected station connects or reconnects, the system media controls on Android and on Windows SHALL show it as playing, with the control that stops it, and a headset's or keyboard's play/pause button SHALL stop it. The app's own screens still show it connecting or reconnecting.

#### Scenario: Connecting on Android
- **WHEN** the user plays a station on Android and it's still connecting
- **THEN** the notification and the lock screen show it as playing, and their stop button stops the station

#### Scenario: Reconnecting on Android
- **WHEN** a station's connection is lost on Android and the app is reconnecting, between rounds or during one
- **THEN** the notification and the lock screen show it as playing, and their stop button stops the station and ends the reconnecting

#### Scenario: Headset button while connecting
- **WHEN** a station connects or reconnects on Android and the user presses the play/pause button of a Bluetooth or wired headset
- **THEN** playback stops and doesn't connect again, and pressing it again plays the station

#### Scenario: Connecting on Windows
- **WHEN** a station connects or reconnects on Windows
- **THEN** Windows' media controls show the station as playing, and the keyboard's play/pause media key stops it

#### Scenario: Status line while connecting
- **WHEN** a station connects or reconnects while the system media controls show it as playing
- **THEN** the app's status line still says it's connecting or reconnecting

### Requirement: Status in the system media controls
While the selected station connects, reconnects or rebuffers, the system media controls on Android and on Windows SHALL show what the app's status line says in place of the track title: `Connecting…`, `Reconnecting…` or `Buffering…`, with no count of seconds. While an interruption holds it on Android, they SHALL show `Waiting for the call or alarm to end`. The station's name SHALL stay shown with it. When the station plays again, its track title SHALL come back.

#### Scenario: Connecting on Android
- **WHEN** the user plays a station on Android and it's still connecting
- **THEN** the notification and the lock screen show `Connecting…` and the station's name, with the button that stops it

#### Scenario: Reconnecting on Android
- **WHEN** a station's connection is lost on Android and the app is reconnecting, between rounds or during one
- **THEN** the notification and the lock screen show `Reconnecting…` and the station's name

#### Scenario: Rebuffering on Android
- **WHEN** a station rebuffers on Android, and the app's status line says `Buffering… 5 / 8 s`
- **THEN** the notification and the lock screen show `Buffering…` and the station's name, with no count

#### Scenario: Call on Android
- **WHEN** a phone call stops playback on Android
- **THEN** the notification and the lock screen show `Waiting for the call or alarm to end` and the station's name until the call ends, and then `Connecting…` until the station plays again

#### Scenario: Connecting, reconnecting and rebuffering on Windows
- **WHEN** a station connects, reconnects or rebuffers on Windows
- **THEN** Windows' media controls show `Connecting…`, `Reconnecting…` or `Buffering…` and the station's name

#### Scenario: Playing again
- **WHEN** a station that connected, reconnected or rebuffered plays again
- **THEN** the system media controls show its current track title, or the station's name when it reports none, and no longer the status

### Requirement: The new station's first round decides a switch
In a switch between stations, the new station's first round SHALL decide: the one started when the user plays it, or after a network change before it's ready. If no stream of it plays in that round, for any reason, the switch SHALL be cancelled: the new station stops, the old one is selected again and plays on, and the app SHALL say that the new one couldn't be reached. Playing the old one again before then SHALL cancel it too, with no message, and SHALL NOT count as the user playing a station.

#### Scenario: New station answers an HTTP error
- **WHEN** a station plays and the user plays another one, whose only stream answers 401
- **THEN** the switch is cancelled, and the first station plays on with no silence

#### Scenario: Second stream plays
- **WHEN** the user plays another station while one plays, the new one's primary stream fails, and its alternate stream plays
- **THEN** the switch goes on with the alternate stream, as when the primary plays

#### Scenario: Old station lost before the round ends
- **WHEN** the user plays another station, the old one's connection is lost and its buffer runs out, and then the new one's first round fails
- **THEN** the old station is selected again, shown as reconnecting, and reconnects as a station that plays does when its connection is lost, keeping its rebuffering level

#### Scenario: Back to the old station
- **WHEN** a station plays and the user plays another one, and plays the first one again while the second still connects
- **THEN** the second one stops, the first one plays on with no gap, no new connection is made to it, and the app shows no message

#### Scenario: Later losses reconnect
- **WHEN** the new station has played after a switch, and its connection is then lost and every stream fails
- **THEN** the app keeps reconnecting to it, as it does for a station that plays, and doesn't go back to the old station

#### Scenario: Plain Play of a station that can't be reached
- **WHEN** nothing plays, and the user plays a station whose streams all fail to connect
- **THEN** the app keeps reconnecting to it
