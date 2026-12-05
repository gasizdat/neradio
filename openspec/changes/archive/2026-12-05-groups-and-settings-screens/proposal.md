# Proposal

## Why

The groups change (#65) built Favorites, the user's own groups and the user's own names and logos for stations, but nothing in the app changes them yet. The only way is to edit `library.json` by hand. The crossfade (#62) can't be turned off, because there's no Settings screen and no place to keep a setting. Build stage 2's exit (#60) needs all of these: on Windows and Android, the user can star a station into Favorites, make their own groups, rename a station, and turn the crossfade off.

## What Changes

- **The star.** A star on a station's row in Browse, on its page, in Now playing, and in the desktop player bar adds it to Favorites, or removes it (Q36). It's pressed while the station is in Favorites.
- **The station page.** Tapping a station's row opens its page. The page shows:
  - the station's logo, large, its name and details, with the star, play and the sleep timer, and its status and track title while it's the selected station;
  - the "Renamed" and "Your logo" notes, with "Reset name" and "Reset logo" (Q36);
  - the groups that contain the station, each with a button that removes the station from it (UC 3.3);
  - "Add to group", which lists every group with a checkbox, and has a field to create a new group and add the station to it (UC 3.3, Q36);
  - "Name and logo", where the user types a name and picks a picture, the initials tile, or the station's own logo (UC4).
- **The Groups screen and a group's page** (UC3). Groups lists Favorites and the user's groups, and creates a new one. A group's page lists its stations, plays them, and removes them. Its "Name and logo" sheet renames the group, gives it a picture or takes it away, and deletes it, except Favorites (UC 3.1, 3.4). The desktop side bar lists the groups under Groups, as the concept demo does.
- **Now playing is the selected station's page.** Two near-identical pages each lacked what the other had: the station page the sleep timer, and Now playing "Name and logo". So one view shows both, with the station's name as its heading, also in the phone's top bar. This departs from the concept demo, which has two pages. The demo's stream readout, visualizer, equalizer link and history wait for their own changes.
- **Picking a picture.** "Choose image…" opens the system's picker for pictures, on both platforms. The app scales the picture down to at most 512 px on its longer side, but not under the 48 px a logo needs to show, and keeps it as PNG. A file it can't read as a picture changes nothing, and the app says so.
- **Settings**, with one switch: the crossfade between stations, on by default (Feature 13, Q42). When it's off, playing another station stops the old one at once, as before #62. Settings are kept across restarts and updates, in a file of their own. Where the switch goes is for review: the concept demo's Settings has no crossfade, as the demo came before it.
- **The phone layout gets its tab bar.** Browse, Groups and Settings are tab screens now. The station page and a group's page have Back, in both layouts.
- **The desktop layout starts at 850 px, not 900 px.** The Galaxy A73 in landscape is 853 px wide, and gets the side bar with the user's groups.
- **A change that can't be saved is undone**, as when the disk is full, and the app says so in a short message. Today it would stay in memory, unsaved, until the next change saved it without the user knowing.
- **Fixes from #65's review**, which were left for this change, as only these controls can reach them ([a comment on #10](https://github.com/gasizdat/neradio/issues/10#issuecomment-7247077330)):
  - The controls appear only once the user's data has loaded, so a change can't overwrite `library.json` before it's read.
  - On Windows, deleting a picture no longer fails when `logos/` is missing, and reading one no longer fails while the picture is being replaced.
  - On Android, renaming the stopped station, or changing its logo, no longer brings back a notification the user swiped away, and a logo change posts the notification once.
  - A picture's type in the screens comes from a fixed table, so an `svg` or `JPG` picture named by hand shows too.
  - The screens no longer keep a replaced picture in memory until the app exits.

  Two notes are left out. A station that `Add` takes from another list shows in Browse only after it's opened again, but only import (#5) brings other lists. A lone surrogate escape in `library.json` or a station list fails the read; that isn't the controls' to fix.

User story: UC3 (3.1–3.4), UC4, Feature 4's Groups and Settings screens, and Feature 13's setting. Q36's design for groups on the station page and renamed stations is built as the concept demo shows it. No open question is settled:
- Q32 stays open: Now playing gains the groups, but not the stream format.
- Q34 (backgrounds) and the other Settings rows (the equalizer, station lists) come with their own changes.

Recorded tracks in groups (Q19) wait on recording (#13), and the prompt volume setting (#46) can use the same settings file later.

## Capabilities

### New Capabilities
- `station-page`: a station's page, how it's opened, what it shows, its notes and resets, its "Name and logo" sheet, and the groups that contain the station, with "Add to group".
- `group-screens`: the Groups screen, a group's page and its "Name and logo" sheet, creating and deleting groups from the screens, and the star.
- `settings`: the Settings screen, the crossfade switch, and keeping settings across restarts and updates.

### Modified Capabilities
- `app-shell`:
  - "Layout follows the window's width": the layouts switch at 850 px, not 900 px.
  - "Desktop layout": the side bar links to Groups and Settings too, and lists the user's groups.
  - "Phone layout" is replaced by "Phone layout with tabs": the tab bar always shows Browse, Groups and Settings, and the station page and a group's page have Back. The old requirement's "Only one tab screen" scenario no longer applies, and OpenSpec can't drop a scenario from a modified requirement.
  - A new requirement, "Top bar's title": the station's name on its page and on Now playing, the group's name on its page, and the screen's name elsewhere.
  - A new requirement, "Short messages", for what the app says after a change, such as one that couldn't be saved.
- `browse`: "Station list": each row has the star, and tapping it opens the station's page.
- `now-playing`: "Selected station's details": Now playing is the selected station's page, with its star, groups, notes and "Name and logo".
- `station-overrides`: "The user's changes are marked" adds the station page's "Renamed" and "Your logo" notes, which Now playing shows in place of its original name line.
- `user-library`:
  - "Saved at each change": a change that can't be saved is undone, and the app says so.
  - "The user's pictures are copied": a picture is picked from the device, scaled down and kept as PNG.
- `playback`: "One station at a time" and "Crossfade between stations" apply the crossfade only while the setting is on.

## Impact

- **`Neradio.Core`:**
  - `UserLibrary` undoes a change whose save fails, and saves each sheet's Save in one call, so it's kept whole or not at all.
  - It keeps pictures as PNG, treats a picture it can't read as missing, and gives a group whose stored ID repeats another's a new one.
  - A new settings service keeps `settings.json` in the data folder, through `IUserDataFolder`.
  - `Player` reads the crossfade setting at each switch.
  - `Group`'s ID becomes public, so a group's page has an address.
- **`Neradio.UI`:**
  - New screens: Groups, a group's page, the station page, which Now playing shares, and Settings.
  - New sheets: "Add to group", "New group" and the two "Name and logo" sheets.
  - The star, short messages, the tab bar, and a picture cache that's cleared on each change.
  - A picture-picker interface, which the app implements.
- **`Neradio.App`:**
  - The picker and the scaling on both platforms.
  - `UserDataFolder`'s fixes for a missing `logos/`, for a delete during a read, and for the temporary file a failed write leaves.
  - The notification's fixes on Android.
- **No change** to the engine.
