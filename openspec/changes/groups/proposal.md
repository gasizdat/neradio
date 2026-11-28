# Proposal

## Why

Today the app forgets everything at exit. The user can't keep the stations they like together, and can't give a station a name or logo of their own (UC3, UC4). The rest of the stage builds on this: the star, the Groups screen and the station page (#10), import and export (#5) and playlists (#11) all need the user's groups and names, kept across restarts and updates (Feature 2).

## What Changes

- **Favorites and the user's own groups.** Favorites always exists and always comes first. The user can create groups, rename them, give them a logo, and delete them. A station can be in any number of groups (UC 3.2). Adding a station puts it at the end of the group.
- **Favorites can't be deleted** (Q18, the default). It can be renamed and given a logo like any group (UC 3.4).
- **No other built-in groups** (Q17, proposed for review). Catalog categories, such as genre and country, aren't groups: Browse already filters by genre, and that's where categories stay. Q17 has no default, so this answer is the change's own, and the owner may prefer otherwise.
- **The groups that contain a station** can be asked for, in the order the groups are listed. The station page (UC 3.3) is built on that in #10.
- **Deleting a group leaves its stations in the app**, and leaves their names and logos as the user set them.
- **The user's name and logo for a station.** Any station can get the user's own name, and the user's own picture or the initials tile as its logo. Each resets on its own. The list's name and logo are kept, so the station page can show them (Q36).
- **Any station, not only a grouped one.** UC4 says "any radio station that they added to a group", but the concept demo (Q36, Resolved) offers "Name and logo" on every station's page. This change follows the demo, and UC4's wording changes to match. For review: the owner may prefer UC4 as written.
- **The user's name shows everywhere** (Q16, the default). That covers Browse, its search, Now playing, the player bar, and the system media controls on both platforms. The user's logo shows in the same places.
- **The user's changes are marked.** A station with the user's name or logo carries an `Edited` tag on its Browse row, and Now playing shows `Original name: <name>` under a renamed station's name, as the concept demo's Now playing does. The demo's label, "Station list name", becomes "Original name", in the demo too, as the user never sees a station list. The station page's "Renamed" and "Your logo" notes, with their reset buttons, are #10's, as the demo shows them.
- **The user's names and logos follow the station, not the list.** They're kept by the station's identity (station-lists), so a list update that renames the station, or gives it an ID, keeps them.
- **Everything is kept across restarts and app updates** (Feature 2). A grouped or renamed station that later leaves its list stays in the user's groups, with its name. Marking it as no longer in the catalog is for the catalog (#4) to decide (Q13).

This change builds the model, its rules and its storage, and switches the existing screens and media controls to the user's names and logos. The controls that change them wait on #10's screens proposal: the star, the Groups screen, "Add to group", and the station page with "Name and logo", "Reset name" and "Reset logo". Picking an image from the device comes with them. Until then nothing in the app changes a group or a name, and the hand checks set them by editing the stored file.

User story: UC3 (3.1–3.4) and UC4, and Feature 2's line that the user's groups and overrides survive an update. In `UserStory.md`:
- Q16, Q17 and Q18 are marked Resolved (#6), and the "(open: …)" markers on UC 3.1, 3.4 and 4 go.
- UC4 says "any radio station".

Q19 says groups also hold recorded tracks. Recording (#13) isn't specified yet, so groups hold stations only here, and #13 adds tracks to them.

## Capabilities

### New Capabilities
- `groups`: Favorites and the user's own groups, what they hold and in what order, what can be renamed and deleted, and the groups that contain a station.
- `station-overrides`: the user's own name and logo for a station, where they show, how they're marked, how they reset, and how they survive list updates.
- `user-library`: keeping the user's groups and overrides across restarts and updates, and the stations they refer to, even after those leave their lists.

### Modified Capabilities
- `browse`:
  - "Station list": stations known only from the user's data come after the list's.
  - "Search": for a renamed station, the search matches the user's name as well as the list's, as the concept demo's search does.
- `app-shell`: "Station logo" shows the user's picture or chosen initials tile before the list's logo.

## Impact

- **`Neradio.Core`:**
  - A user library service holds the groups and overrides, applies their rules, and saves them after each change.
  - `Station` carries the user's name and logo beside the list's.
  - The store sits behind a new interface, as the station list file does.
  - The stored stations are read with the station list format's entry rules, and matched through the same identity rules.
- **`Neradio.UI`:** Browse, its search, Now playing, the player bar and the logo tile show the user's name and logo. Browse reads its stations from the user library, which adds the stored ones to the list's.
- **`Neradio.App`:** implements the store over the app's data folder, and both platforms' media controls show the user's name and logo.
- **No change** to playback or the engine.
