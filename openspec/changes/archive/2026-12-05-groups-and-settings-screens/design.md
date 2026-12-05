# Design

## Context

- **The model is built** (#65). `UserLibrary` holds the groups and the user's names and logos, saves `library.json` after each change, and raises `Changed`. Nothing calls its changing methods yet.
- **Two routes today.** Browse is at `/` and Now playing at `/now`. `Shell.razor` works out the title and Back from the route. The tab bar isn't rendered, as Browse is the only tab screen.
- **Stations have no stable address.** The starter list has no IDs, so `Station.Id` is often null. `Group.Id` is internal, and null for Favorites.
- **The crossfade is always on.** `Player.Play` calls `End(_audible)`, which keeps the old connection as the leaving one and calls `Leave()` on its audio.
- **No settings are kept.** `IUserDataFolder` is the only store, and `Neradio.App` implements it over `FileSystem.AppDataDirectory`.
- **#65's review left eight notes for this change** ([#10's comment](https://github.com/gasizdat/neradio/issues/10#issuecomment-7247077330)). Each is decided below, under its own heading or in "Fixes from #65's review".
- **The concept demo** (Q36) has every screen here: the star, the station page, Groups, a group's page, and the sheets. Its Settings lists Background, Equalizer and Station lists, which other changes bring. It has no crossfade switch, and no message for a failed save.

## Goals / Non-Goals

**Goals:**
- The screens call `UserLibrary` and the new settings service, and nothing else changes the user's data.
- Every screen works the same in both layouts, apart from what app-shell says about the bars.
- The core stays free of MAUI. Picking and scaling a picture are the app's, behind an interface in `Neradio.UI`.

**Non-Goals:**
- Reordering groups or a group's stations. The demo has no control for it.
- An animation on the play button while its station plays, which could show on other stations' pages what their missing status line doesn't.
- The demo's station page sections that need other changes: history (UC6), "No longer in the catalog" (#4), "From your own list" (#5), and the live stream readout.
- Settings' other rows: Background (Q34), Equalizer (#14), Station lists (#5).
- Confirming a delete. The demo deletes a group at once, and says that its stations stay in the app.
- Recorded tracks in groups (#13).

## Decisions

### Routes, and what they're keyed by

| Screen | Route | Tab or side bar item marked |
|---|---|---|
| Groups | `/groups` | Groups |
| A group's page | `/groups/{id}`, `favorites` for Favorites | Groups, and the group in the side bar |
| Station page | `/stations/{index}` | Browse |
| Settings | `/settings` | Settings |

**A station's page is keyed by its index** in `UserLibrary.GetStationsAsync()`'s order:
- `KnownStations` only appends, and nothing removes a station while the app runs, so an index keeps naming the same station for the process's lifetime.
- After a renderer kill the route goes back to Browse, as the browse-and-now-playing design accepts, so a stale index can't come back from a restart.

**A group's page is keyed by its ID.** `Group.Id` becomes public. A deleted group's ID matches nothing, so going Back to its page shows "This group was deleted", as the demo does. An index would point at the next group instead.

The app gives each group a new UUID, but `library.json` can be edited by hand, and a copied group block would repeat an ID. The first group would then take every link, and the second couldn't be opened. So reading the file gives a group whose ID repeats an earlier one a new ID, which the next save writes.

*Alternatives:*
- **The normalized primary stream URL** as the station key. It survives a restart, but nothing needs that, and it's long and has to be escaped.
- **Group indexes.** After a delete, Back would open another group's page.

Every link to a station page takes its index from the full list, never from a position in a filtered one, so a Browse row under a search or a genre opens its own station.

`Shell` takes the title for the phone's top bar from the route: the station's name or the group's name. The side bar's "Your groups" reads `Library.Groups`. Both need the loaded library, and `Shell` isn't a `PlayerView`, so it awaits `GetStationsAsync()` itself and re-renders on `Changed`. A rename then shows in the top bar and the side bar at once. Without the await, the side bar would start empty and stay so until the user moved to another screen, as the load raises no `Changed`. Back goes back in the WebView's history, as from Now playing, and the desktop pages' Back link does the same.

### One view for Now playing and the station page

`StationView.razor` is the page for one station: the large logo, the name, the notes with their resets, the controls with "Name and logo" and its sheet, the groups and the details. It shows the status and track title only for `Player.Station`, or the page of station B would show station A's title. `StationPage` finds its station by index and adds the desktop's Back link. `NowPlaying` passes `Player.Station`, or says that nothing is playing yet.

`Shell` takes Now playing's title in the phone's top bar from `Player.Station`. It needs no player event for it: Now playing on the phone has no list and no mini-player, so the selected station can't change while it's shown, and a rename raises `Changed`, which `Shell` follows already.

*Alternatives:*
- **Two pages, as the concept demo has.** Each lacked what the other had, and later changes would add to both.
- **`/now` redirecting to `/stations/{index}`.** A station from no list, such as a hand check's (`DebugPlayback`), has no index, and in the demo Now playing plays recordings too (#13).

### The controls appear once the library has loaded (note 1)

Every screen that offers a change awaits `GetStationsAsync()` before rendering, as Browse does now:
- the Groups screen and a group's page;
- the station page;
- the sheets, which only those screens and Now playing open.

Now playing and the player bar show the star only for `Player.Station`, which comes from a loaded library. So no changing method runs before the load. A test pins that the Groups screen renders no group and no "New group" before the load completes.

*Alternative:* the changing methods await the load. That makes every change asynchronous for a case the screens can rule out.

### A failed save is undone (note 2)

`UserLibrary`'s private `Save` takes the undo for its change. Only its writes are guarded: storing a picture, and `WriteAtomically` of `library.json`. When one of those throws `IOException` or `UnauthorizedAccessException`, `Save` runs the undo and deletes a picture the change stored. It then throws a `SaveFailedException` in `Neradio.Core`, which wraps the original, and doesn't raise `Changed`. Those two are the failures a full or read-only disk gives. Each method knows what it changed: the group's old name, the station's old `UserLogo`, the member it added, and so on.

Once `library.json` is written, the change counts as saved, whatever follows:
- `Changed` is raised. Its handlers don't throw for a picture they can't read ("Fixes from #65's review").
- The old picture is deleted. A delete that fails leaves the file to the next start's sweep, rather than reporting a saved change as failed.

The screens don't catch exceptions one by one. A small UI helper runs a library or settings call, catches `SaveFailedException` only, and shows "The change couldn't be saved." An error in a `Changed` handler is then never mistaken for a failed save.

*Alternative:* re-read `library.json` after a failure. That builds new `Group` objects, and the screens would hold the old ones.

### One save for each Save press

A sheet's Save, "Create and add", and each single control make one library call, which saves once and undoes all of its change on a failure:
- **`Edit(Station, name, logo)`**, for the station sheet. The logo is a choice: unchanged, the list's logo, the initials tile, or a picture's bytes. A name that's empty after trimming resets the name, as now.
- **`Edit(Group, name, logo)`**, for the group sheet. The logo is unchanged, the initials tile, which takes the picture away, or a picture's bytes. A name equal to the one the group shows, after trimming, leaves the group's own name as it is. Saving Favorites' sheet without renaming it then stores no name, and a later translation can still name it ("Favorites" in `Group.cs`).
- **`CreateGroup(name, station)`**, for "Create and add". It creates the group with the station in it. The Groups screen's "New group" passes no station.
- **`ResetName`, `ResetLogo`, `Add`, `Remove` and `Delete`** stay, for the station page's resets, the star, the checkboxes, the remove buttons and "Delete group".

`Rename`, `SetPicture`, `ShowInitials` and `RemovePicture` go, as no screen calls them, and their tests move to the two `Edit` methods. A failed Save leaves the sheet open with the user's choices, so pressing Save again retries all of it.

### Short messages

A singleton `Messages` service in `Neradio.UI` holds one message at a time, and `Shell` shows it in a `role="status"` region over the screen for 4 seconds, timed with `TimeProvider`. A new message replaces the one shown, and disposes the earlier one's timer, so each message gets its full 4 seconds. A message says:
- that a change couldn't be saved;
- that a picture couldn't be read;
- that a deleted group's stations are still in the app;
- that a group needs a name.

### Settings: `settings.json`, through `IUserDataFolder`

A `Settings` service in `Neradio.Core` reads `settings.json` once, in its constructor, which runs at start-up when the container builds `Player`. It writes the file whole at each change, through `WriteAtomically`. The file is an object of named values: `{ "crossfade": false }`. There's no `version`:
- A missing or mistyped value takes its default, and an unknown key is ignored.
- A file that isn't a JSON object, or that can't be opened (`IOException`, `UnauthorizedAccessException`), is ignored. Every setting then takes its default, and the next change replaces the file.
- A later setting, such as #46's, adds a key.

Settings are a single switch now, so keeping a damaged file aside, as `library.json` is kept, isn't worth its code. A failed write sets the value back and throws `SaveFailedException`, as the library's saves do.

`Player` takes `Settings` in its constructor and reads `Crossfade`, a plain field by then, in `Play`. So `Play` never touches the disk. Off, it calls `End()`, which disposes the old audio at once, in place of `End(_audible)`. A crossfade already under way finishes, as its leaving stream is already handed to the engine. A test pins that `Leave()` isn't called while the setting is off.

*Alternatives:*
- **In `library.json`.** A file missing a key is set aside since `75838f5`, so every setting would join the library's versioning, and a damaged library would reset the settings with it.
- **MAUI `Preferences`.** It needs a new interface and two platform implementations, and the core tests would need another fake. `IUserDataFolder` and `MemoryFolder` already exist.

`IUserDataFolder` stays in `Neradio.Core.Stations`. Moving it would be a refactor of its own.

### Picking a picture

`IPicturePicker` in `Neradio.UI` has one method, `PickAsync()`. It returns PNG bytes, or null when the user cancels, and throws `InvalidDataException` for a file it can't read, such as a cloud photo while offline, or can't decode. `Neradio.App` implements it:
- **Both platforms:** MAUI's `MediaPicker` picks a photo. On Android it's the system photo picker, which needs no storage permission.
- **Windows:** `Windows.Graphics.Imaging` decodes the picture. `BitmapTransform` scales before it applies the EXIF orientation, so its `ScaledWidth` and `ScaledHeight` are the helper's result for the stored frame's `PixelWidth` and `PixelHeight`, not the oriented size. `GetPixelDataAsync` with `ExifOrientationMode.RespectExifOrientation` then turns the scaled frame upright, and `BitmapEncoder` encodes PNG.
- **Android:** `BitmapFactory` first reads only the bounds (`InJustDecodeBounds`). It then decodes with the largest power-of-two `InSampleSize` that keeps the longer side at the helper's size or more. A 48-megapixel photo then takes tens of megabytes to decode, not hundreds, which would run a phone out of memory. `Bitmap.CreateScaledBitmap` scales the decoded frame to the helper's size, a `Matrix` turns it, and mirrors it where needed, by `ExifInterface`'s orientation, as Windows does for all eight orientations, and `Bitmap.Compress` encodes PNG.

On both platforms the size is worked out on the stored frame, before the turn. A turn by 90° swaps the sides, and the longer one is still at most 512 px.

The longer side is scaled to at most 512 px and never up. That matches the Android media controls' `LogoSize`, so the notification shows the picture as stored. A logo under 48 px on a side shows as the initials tile, so a picture with 48 px or more on its shorter side keeps 48 px there, and its longer side then stays over 512 px: 1600 by 120 px gives 640 by 48. The media controls scale such a picture to their 512 px themselves. The target size comes from a pure helper in `Neradio.UI`, shared by both platforms and unit-tested, as `Neradio.App` has no tests. It rounds each side to the nearest pixel, and to at least 1 px.

PNG keeps a logo's transparency. A 512 px photo is a few hundred kilobytes as PNG, and a user has a few such pictures at most.

A picked picture stays in the sheet until Save, so Cancel stores nothing. The library takes a picture as PNG bytes, with no extension, and always names its file `.png`.

*Alternatives:*
- **`<input type="file">` in the WebView.** Android's `BlazorWebView` needs a file-chooser callback for it, and the WebView can't scale or re-encode a picture without a canvas round trip through JavaScript.
- **JPEG.** Smaller, but it drops transparency.

### The picture cache (notes 6 and 7)

`Logo.razor`'s static dictionary moves into a singleton `PictureUrls` service in `Neradio.UI`, which a new `GroupLogo.razor` shares. The service clears itself on `UserLibrary.Changed`. After a change, the few pictures the screens show are read again, and a replaced picture is no longer held.

The `data:` URL's type comes from a fixed table, case-insensitive:

| Extension | Type |
|---|---|
| `png` | `image/png` |
| `jpg`, `jpeg` | `image/jpeg` |
| `gif` | `image/gif` |
| `webp` | `image/webp` |
| `svg` | `image/svg+xml` |

Another extension gives `image/` and the extension in lower case, so a `bmp` or `avif` picture named by hand shows as it does today. A file name without an extension gets no `<img>`, and shows the initials tile. The app now writes only `.png`, so the table matters for pictures named by hand in `library.json`.

A group's initials tile takes its hue from the group's ID, as a station's does, and Favorites has a fixed hue.

### Fixes from #65's review in the app (notes 3, 4 and 8)

- **Note 3, `Delete` with no `logos/`:** `UserDataFolder.Delete` deletes only a file that exists. `File.Delete` throws on Windows when the folder is missing.
- **A failed write leaves no partial file:** `UserDataFolder.WriteAtomically` deletes its `.tmp` file when the write or the move throws, then rethrows. The start-up sweep can't be counted on for it: it doesn't run on a first run, or while a file is set aside. `IUserDataFolder`'s contract says so, and `MemoryFolder` keeps nothing from a failed write, as now.
- **Note 8, reading while the picture is replaced:**
  - `UserDataFolder.OpenRead` opens with `FileShare.Read | FileShare.Delete`, so the library's delete doesn't fail while a media control reads the old picture.
  - `UserLibrary.ReadPicture` returns null for any picture it can't read: one gone between the check and the open, or any other `IOException` or `UnauthorizedAccessException`. Its three callers, `PictureUrls` and the two media controls, then show no picture, and nothing throws into `Changed` or `Player.StateChanged`, which can be raised on any thread.
  - The `Changed` that follows the replacement carries the new `UserLogo`, so the media controls read the new picture then.
- **Note 4, Android's notification:**
  - While the station isn't active, `Update` posts the notification only if `NotificationManager.GetActiveNotifications()` still lists it. A swiped one stays gone. The session's metadata still updates, for the lock screen.
  - The user's picture is a local file, so `Update` decodes it at once, and only a list's logo loads in the background. A picture change then posts once, with the picture. A picture that doesn't decode (`BitmapFactory` returns null) shows no logo.

### Note 5 is left for #5

`Add` with a station from another list adds a station that Browse, read when it opened, doesn't show. Every station the screens offer comes from `GetStationsAsync()` itself, so no screen here can do that. Import (#5) brings other lists, and Browse re-reading on `Changed` belongs with it.

### Screens and components

- **New pages:** `Groups.razor`, `GroupPage.razor`, `StationPage.razor` and `SettingsPage.razor`. A page named `Group` or `Settings` would generate a class of that name, and hide Core's `Group` and `Settings` from the components in its namespace.
- **New components:** `StationView.razor`, `Star.razor`, `GroupChips.razor` (a station's groups with "Add to group") and `GroupLogo.razor`.
- **New sheets:** `AddToGroupSheet`, `NewGroupSheet`, `StationSheet` and `GroupSheet`. They follow `SleepTimer.razor`'s pattern: a sheet layer owned by the component that opens it.
- **The concept demo's CSS** is copied into `neradio.css`, as the earlier screens' CSS was:
  - The classes: `.group-grid`, `.group-card`, `.station-head`, `.station-head-text`, `.original`, `.section-head`, `.inline`, `.chip--member`, `.chip--add`, `.check-row`, `.field`, `.switch`, `.btn--quiet`, `.tabs`, `.tab`, `.toast`, `.back` and `.nav-label`.
  - The demo picks a layout with `.app[data-layout=…]`, and the app with its media queries, so those selectors are rewritten as the app's media queries, `.toast`'s desktop offset among them.
  - The media queries switch at 850 px, not 900 px. The A73 in landscape is 853 px wide, so a phone turned sideways gets the side bar and its groups.
  - In the phone layout, `.app`'s grid gains a `tabs` row under the player, as the demo's has. `.tabs` gets three columns, not the demo's five.
  - The bottom safe-area inset moves from the mini-player's padding to the tab bar's, so a gesture bar isn't padded twice.
- **Rows that open a station page,** in Browse and on a group's page: the link wraps the logo with the name and details, so only the buttons are outside it. The star goes before the play button.
- **The scroll position:** every screen shares `.main`'s scroll, as Now playing's comment says. Each new page calls `neradio.scrollToTop` on its first render, as Now playing does, so it doesn't open at Browse's scroll offset.

## Risks / Trade-offs

- **[A photo picked on Android shows rotated]** → `ExifInterface` applies the rotation. The hand checks pick a portrait photo taken with the phone's camera.
- **[A rotated photo comes out squashed on Windows]** → The size comes from the stored frame, as above. The hand checks pick, on Windows, a portrait photo whose EXIF orientation turns it, such as one copied from the A73.
- **[A very large photo on Android]** → The sampled decode keeps its memory to tens of megabytes. The hand checks pick the A73's largest camera photo.
- **[`MediaPicker` on unpackaged Windows]** → It needs the window's handle, which MAUI supplies. The hand checks pick a picture on Windows.
- **[Clearing the picture cache on every change]** → Each change re-reads the user's pictures that are on screen. That's a few small files, read only when a picture is shown.
- **[The A73's row width]** → A row has the logo, the name, the `Edited` tag, the star and the play button. The hand checks look at it, as #65's did for the tag.
- **[A settings file from a newer version]** → Its unknown keys are dropped at the next change. Downgrading isn't supported, and a setting is easy to set again.

## Migration Plan

None. `settings.json` doesn't exist until the first change of a setting. Until then the crossfade is on, as now. Pictures stored by #65's hand checks keep their extension, which the type table covers.
