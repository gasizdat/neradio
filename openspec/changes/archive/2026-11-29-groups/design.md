# Design

## Context

- **Nothing is stored yet.** `StationLibrary` reads the starter list from the app package at each start and yields fresh `Station` objects. Station identity (2026-11-23) left "where stations are stored" to this change.
- **The starter list has no IDs**, so a stored station can't be found again by ID alone. `KnownStations` already decides identity by ID or by normalized stream URL, and lets a station without an ID take one later.
- **Every screen and both media controls read `Station.Name` and `Station.Logo` directly.** There are eight places: Browse, its search, Now playing, the player bar, the play button's label, the logo tile, and the two `MediaControls`. The media controls refresh on the player's events only. The player's selected station is the same `Station` object the screens hold.
- **The logo tile** (`Logo.razor`) puts the logo URL in an `<img>` over the initials tile. The WebView can load http and https URLs and the app's own `wwwroot`, but not a file in the app's data folder.
- **The concept demo** (Q36) settled the controls: a star, "Add to group" with a field for a new group, and "Name and logo", "Reset name" and "Reset logo" on the station page. A station's logo can be the user's picture or the initials tile. Those controls are #10's.

## Goals / Non-Goals

**Goals:**
- One core service holds the user's groups and overrides, applies the specs' rules, and saves after each change. #10's screens call it, and nothing else writes the data.
- Stored stations are matched to the list's through the existing identity rules, with no second set of rules.
- The core stays free of MAUI. The data folder is behind an interface that `Neradio.App` implements.

**Non-Goals:**
- Any control that changes a group or an override, and picking an image from the device: #10.
- A station's groups on its Browse row, and finding stations by group in Browse, by search or by a filter beside the genres: #10, with the row's design.
- Recorded tracks in groups: #13.
- Marking a station that left the catalog (Q13), and catalog updates: #4.
- Export of the user's data (Q12): #5.
- Reordering a group's stations or the groups themselves. The demo has no control for it.
- Sync between devices (Q2).

## Decisions

### One JSON file, `library.json`, in the app's data folder

It's a JSON object with an integer `version` (1), as the station list document has. It holds:
- **`stations`:** an array of station entries in the station list format (`id`, `name`, `streams`, `logo`, and the rest). It's the app's copy of each station the user's data refers to. Each entry can also have:
  - `userName`;
  - `userLogo`, which is `"initials"` or the file name of a copied picture.
- **`favorites`:** an object with an optional `name`, an optional `logo` and `stations`.
- **`groups`:** an array of objects, in the user's order. Each has an `id` (a UUID), a `name`, an optional `logo` and `stations`.

A group's `stations` holds indexes into the top-level `stations` array, in the group's order. A station in three groups is stored once, so its copy and its override can't disagree.

Favorites has no `name` until the user renames it. The app then shows "Favorites", which a later localization can translate, and a renamed Favorites isn't translated.

The file is small, a few hundred stations at most, so it's rewritten whole at each change. The write goes to `library.json.tmp`, which then replaces `library.json`, so a cut-off save leaves the old file or the new one ("Saved at each change").

*Alternatives:*
- **SQLite:** a native dependency and a schema to migrate, for data that fits in memory and is written whole.
- **MAUI `Preferences`:** a key-value store, meant for settings, with platform size limits on Android.
- **One file per group:** a rename or a station in several groups would touch several files, and one save would no longer be all or nothing.

### Stored stations go through `StationListReader`'s entry rules and `KnownStations`

The user library owns the merged set of stations, so there's one owner and no cycle:
- `StationLibrary` stays the reader of the list the app ships with, and yields its stations as now.
- At its first use, the user library awaits those stations and puts them in a `KnownStations` of its own, in list order.
- It then reads `library.json` and adds each stored entry to that same `KnownStations`.

Browse, and anything else that lists the stations, then reads the merged set from the user library instead of `StationLibrary`. That way it can't see the list's stations without the stored ones.

`TryRead` keeps building its own `KnownStations` within one list, for "Each station appears once per list". Adding the list's already-distinct stations to a second `KnownStations` gives each one back unchanged.

For each stored entry:
- An entry that matches a list station resolves to that list's `Station`. The list's values win, and the copy is rewritten from them at the next save ("Stations the user's data refers to").
- An entry that matches nothing is known from its copy, and comes after the list's stations, which is where Browse lists it.

The entry reader becomes reachable from the library: `ReadEntry` is made internal. Unknown fields are already ignored, so `userName` and `userLogo` don't disturb it. An entry the reader skips leaves a hole at its index, so the group references stay aligned. The app only writes usable entries, so that hole is never expected.

The user library and Browse therefore see the same `Station` objects.

### `Station` carries the override beside the list's values

`Station` gets `UserName` and `UserLogo` (internal set, as `Id` is), and two read-only properties:
- `DisplayName`: `UserName ?? Name`.
- `DisplayLogo`, the list's URL unless the user chose a logo, and `UserPicture`, the file name of the user's picture.

The eight consumers switch from `Name` and `Logo` to them. `Name` and `Logo` stay the list's values, for the "Original name" on Now playing and the station page, and for the stored copy.

*Alternative:* overwrite `Name` and `Logo` with the user's values, so the consumers wouldn't change. Rejected: the list's values are needed for Reset and for the copy, and a picture isn't an http URL, which `Logo` is by the station list spec.

### Pictures are files in the data folder, loaded as bytes

- A picture the user gives is copied into `logos/<uuid>.<ext>` in the data folder, and the override names the file.
- Replacing, resetting or deleting it removes the file once the save that drops it has succeeded.
- After `library.json` has been read successfully, files in `logos/` that nothing names are removed, which covers a crash between the save and the delete. The sweep never runs on a first run or after a file was set aside, as it would otherwise delete the pictures the set-aside file names, and repairing that file would bring back groups with broken logos.

The logo tile can't point an `<img>` at that file. So the UI asks the library for the picture's bytes and shows them as a `data:` URL, cached per file name for the session. The media controls take the bytes directly:
- **Windows:** `RandomAccessStreamReference.CreateFromStream`.
- **Android:** a decoded `Bitmap`, as for a downloaded logo.

The library takes a picture as bytes that are already sized. Picking a file and scaling it down to a logo's size (say 512 px on its longer side) is #10's, beside the picker, because only the app layer can decode images.

*Alternatives:*
- **Serve the folder to the WebView,** through `BlazorWebView`'s request interception. That's platform code on both sides for a few small images.
- **Keep the picture inside `library.json` as base64.** That rewrites every picture at every change.

### The store is one small interface

`IUserDataFolder` in `Neradio.Core.Stations` has `OpenRead`, `WriteAtomically`, `Delete`, `Rename` and `List`, over names relative to the folder. `Neradio.App` implements it over `FileSystem.AppDataDirectory`:
- **Windows, unpackaged:** under `%LOCALAPPDATA%`.
- **Android:** the app's internal files.

Both survive an update and go on uninstall. Core tests use an in-memory fake, as they use a fake engine for playback.

### Unreadable data is renamed, not overwritten

When `library.json` doesn't parse, has no supported `version`, or isn't an object, the library renames it `library.<timestamp>.json`. It then starts as on a first run, so the next save can't destroy it. A rejected file is rare, and keeping it lets it be repaired by hand.

### Changes are announced with one event

The library raises `Changed` after each change it saves. The screens re-render on it, as they do on the player's events, and both `MediaControls` refresh on it too, so a rename of the playing station shows at once ("Renamed while playing"). Every change happens on the UI's thread, through the screens, so the library takes no lock.

## Risks / Trade-offs

- **[A list update merges two stored stations into one]** → Each group then holds it once. Two overrides could meet: the first stored entry's override wins, as the first entry's values win within a list.
- **[A stored entry and a list entry both lack IDs, and the list changes the station's stream URL]** → They no longer match, and the station appears twice: once from the list, and once from the copy, with the user's name. That's the cost of lists without IDs, which station identity accepted. The catalog (#4) gives every station an ID.
- **[Large pictures]** → The library stores what it's given. #10 scales pictures down before they get here.
- **[A `data:` URL per render]** → It's cached per file name. A logo is tens of kilobytes after scaling.
- **[Index references break if the file is edited by hand]** → An index that's out of range is dropped from its group. The hand checks edit the file, so a test pins that case.

## Migration Plan

None: there's no stored data to migrate. The first start after this change writes nothing until the user's first change.
