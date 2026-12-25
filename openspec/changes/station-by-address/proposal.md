# Proposal

## Why

"Add a list" takes only neradio's own JSON format. A user who has a station's stream address has to
write a JSON file by hand, and the `.m3u` and `.pls` files that stations' websites and other players
offer can't be added (#145). The player already plays a station whose address is such a playlist, so
only the way in is missing.

## What Changes

- **Add a station.** A new sheet takes a stream address and a name, adds the station and opens its
  page. "Station lists" has the button, and so does Browse when a search finds nothing.
- A station the user added is listed in Browse after the lists' stations. It's played, starred, grouped,
  renamed and exported as any other. Its page has "Delete station".
- The address of a station in Browse adds nothing: that station's page opens instead.
- **"Add a list" also takes `.m3u` and `.pls`**, from a file or a web address, with the daily update that
  lists from a web address have.
- In such a file, entries in a row with the same title are one station with several streams, as SomaFM's
  and other stations' playlists list their servers. A server's number in the title, such as `(#2)`, doesn't
  count.

It extends UC1 (loading station lists) and changes Q9's "Add a list" only by the formats it reads. It
settles no open question.

These choices are proposed here for the owner's review:

- **The address isn't tried before the station is saved**, as a station can be off the air, or the
  device offline, at that moment. Its page opens at once, so one press of Play shows whether it works.
- **Only the title and the address are read** from a playlist file. The logos and genres that some
  `.m3u` files carry (`tvg-logo`, `group-title`) are left out.
- **The address can't be edited.** The station is deleted and added again.
- **A station that Browse no longer lists comes back as its list had it**, under the typed name, while the app
  still knows it, as it does a recently played one.
- **An update that holds no stations is ignored**, for JSON lists too, as adding such a list is refused.
- **"Delete station" is only on the station's own page**, not on Now playing or in the wide window's pane.

## Capabilities

### New Capabilities

- `own-stations`: the stations the user adds one by one: adding, where they're listed, and deleting.
- `playlist-lists`: reading `.m3u` and `.pls` files as station lists.

### Modified Capabilities

- `list-sources`: "Adding a list from a file" reads the new formats too, the group made from a list is
  named without their endings, removing a list keeps a station that the user added by its address, and counts it
  in "Removal message", an update without stations is ignored, and the Station lists screen has "Add a station".
- `browse`: "Search results" offers to add a station when nothing matches, and the user's own stations
  come last in Browse.
- `station-lists`: "Station list document" leaves room for playlist files.
- `station-page`: the user's own stations don't get the "No longer in a list note".

## Impact

- `Neradio.Core`: a playlist reader beside `StationListReader`, used by `ListContent`; `UserLibrary` and
  `library.json` gain the user's own stations, and `lists.json` a code page; `Player` can give up a station.
- `Neradio.UI`: the "Add a station" sheet, its two buttons, the station page's "Delete station", and
  the "Add a list" sheet's hint.
- `Neradio.App`: both `MediaControls` learn to do without a station. Both pickers already offer every file.
- Tests: Core, UI, and app tests on Windows and the phone.
- No new dependency.
