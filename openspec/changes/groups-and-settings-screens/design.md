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

*Alternatives:*
- **The normalized primary stream URL** as the station key. It survives a restart, but nothing needs that, and it's long and has to be escaped.
- **Group indexes.** After a delete, Back would open another group's page.

Every link to a station page takes its index from the full list, never from a position in a filtered one, so a Browse row under a search or a genre opens its own station.

`Shell` takes the title for the phone's top bar from the route: the station's name or the group's name. The side bar's "Your groups" reads `Library.Groups`. Both need the loaded library, and `Shell` isn't a `PlayerView`, so it awaits `GetStationsAsync()` itself and re-renders on `Changed`. A rename then shows in the top bar and the side bar at once. Without the await, the side bar would start empty and stay so until the user moved to another screen, as the load raises no `Changed`. Back goes back in the WebView's history, as from Now playing, and the desktop pages' Back link does the same.

### The controls appear once the library has loaded (note 1)

Every screen that offers a change awaits `GetStationsAsync()` before rendering, as Browse does now:
- the Groups screen and a group's page;
- the station page;
- the sheets, which only those screens and Now playing open.

Now playing and the player bar show the star only for `Player.Station`, which comes from a loaded library. So no changing method runs before the load. A test pins that the Groups screen renders no group and no "New group" before the load completes.

*Alternative:* the changing methods await the load. That makes every change asynchronous for a case the screens can rule out.

### A failed save is undone (note 2)

`UserLibrary`'s private `Save` takes the undo for its change. When `WriteAtomically` throws, it runs the undo, deletes a picture that the change stored, and rethrows, without raising `Changed`. Each method knows what it changed: the group's old name, the station's old `UserLogo`, the member it added, and so on.

`StorePicture` writes the picture before the save, so a failed picture write has changed nothing yet. A `.tmp` file that a failed write leaves in `logos/` is unnamed, and the start-up sweep deletes it.

The screens don't catch exceptions one by one. A small UI helper runs a library or settings call, catches `IOException` and `UnauthorizedAccessException`, and shows "The change couldn't be saved." Those are the failures a full or read-only disk gives.

*Alternative:* re-read `library.json` after a failure. That builds new `Group` objects, and the screens would hold the old ones.

### Short messages

A singleton `Messages` service in `Neradio.UI` holds one message at a time, and `Shell` shows it in a `role="status"` region over the screen for 4 seconds, timed with `TimeProvider`. A new message replaces the one shown. It says:
- that a change couldn't be saved;
- that a picture couldn't be read;
- that a deleted group's stations are still in the app;
- that a group needs a name.

### Settings: `settings.json`, through `IUserDataFolder`

A `Settings` service in `Neradio.Core` reads `settings.json` at its first use and writes it whole at each change, through `WriteAtomically`. The file is an object of named values: `{ "crossfade": false }`. There's no `version`:
- A missing or mistyped value takes its default, and an unknown key is ignored.
- A file that isn't a JSON object is ignored, so every setting takes its default, and the next change replaces it.
- A later setting, such as #46's, adds a key.

Settings are a single switch now, so keeping a damaged file aside, as `library.json` is kept, isn't worth its code. A failed write sets the value back and rethrows, as the library's saves do.

`Player` takes `Settings` in its constructor and reads `Crossfade` in `Play`. Off, it calls `End()`, which disposes the old audio at once, in place of `End(_audible)`. A crossfade already under way finishes, as its leaving stream is already handed to the engine. A test pins that `Leave()` isn't called while the setting is off.

*Alternatives:*
- **In `library.json`.** A file missing a key is set aside since `75838f5`, so every setting would join the library's versioning, and a damaged library would reset the settings with it.
- **MAUI `Preferences`.** It needs a new interface and two platform implementations, and the core tests would need another fake. `IUserDataFolder` and `MemoryFolder` already exist.

`IUserDataFolder` stays in `Neradio.Core.Stations`. Moving it would be a refactor of its own.

### Picking a picture

`IPicturePicker` in `Neradio.UI` has one method, `PickAsync()`. It returns PNG bytes, or null when the user cancels, and throws `InvalidDataException` for a file it can't decode. `Neradio.App` implements it:
- **Both platforms:** MAUI's `MediaPicker` picks a photo. On Android it's the system photo picker, which needs no storage permission.
- **Windows:** `Windows.Graphics.Imaging` decodes the picture with its EXIF orientation applied, scales it with `BitmapTransform`, and encodes PNG.
- **Android:** `BitmapFactory` decodes it, `ExifInterface` gives the rotation, and `Bitmap.Compress` encodes PNG.

The longer side is scaled to at most 512 px and never up. That matches the Android media controls' `LogoSize`, so the notification shows the picture as stored. The target size comes from a pure helper in `Neradio.UI`, shared by both platforms and unit-tested, as `Neradio.App` has no tests. It rounds each side to the nearest pixel, and to at least 1 px.

PNG keeps a logo's transparency. A 512 px photo is a few hundred kilobytes as PNG, and a user has a few such pictures at most.

A picked picture stays in the sheet until Save, so Cancel stores nothing. `UserLibrary.SetPicture` loses its `extension` parameter and always names the file `.png`.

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

The app now writes only `.png`, so the table matters for pictures named by hand in `library.json`.

A group's initials tile takes its hue from the group's ID, as a station's does, and Favorites has a fixed hue.

### Fixes from #65's review in the app (notes 3, 4 and 8)

- **Note 3, `Delete` with no `logos/`:** `UserDataFolder.Delete` deletes only a file that exists. `File.Delete` throws on Windows when the folder is missing.
- **Note 8, reading while the picture is replaced:** `UserDataFolder.OpenRead` opens with `FileShare.Read | FileShare.Delete`, so the library's delete doesn't fail while a media control reads the old picture. `UserLibrary.ReadPicture` returns null when the file goes between the check and the open (`FileNotFoundException`), as it does for a missing file. The `Changed` that follows the replacement carries the new `UserLogo`, so Windows' media controls read the new picture then.
- **Note 4, Android's notification:**
  - While the station isn't active, `Update` posts the notification only if `NotificationManager.GetActiveNotifications()` still lists it. A swiped one stays gone. The session's metadata still updates, for the lock screen.
  - The user's picture is a local file, so `Update` decodes it at once, and only a list's logo loads in the background. A picture change then posts once, with the picture.

### Note 5 is left for #5

`Add` with a station from another list adds a station that Browse, read when it opened, doesn't show. Every station the screens offer comes from `GetStationsAsync()` itself, so no screen here can do that. Import (#5) brings other lists, and Browse re-reading on `Changed` belongs with it.

### Screens and components

- **New pages:** `Groups.razor`, `GroupPage.razor`, `StationPage.razor` and `SettingsPage.razor`. A page named `Group` or `Settings` would generate a class of that name, and hide Core's `Group` and `Settings` from the components in its namespace.
- **New components:** `Star.razor`, `GroupChips.razor` (a station's groups with "Add to group", shared by the station page and Now playing) and `GroupLogo.razor`.
- **New sheets:** `AddToGroupSheet`, `NewGroupSheet`, `StationSheet` and `GroupSheet`. They follow `SleepTimer.razor`'s pattern: a sheet layer owned by the component that opens it.
- **The concept demo's CSS** for `.group-grid`, `.group-card`, `.station-head`, `.original`, `.chip--member`, `.chip--add`, `.check-row`, `.field`, `.switch`, `.tabs`, `.toast`, `.back` and `.nav-label` is copied into `neradio.css`, as the earlier screens' CSS was.
- **Browse's row:** `row-main` becomes a link to the station page, and the star goes before the play button.

The station sheet's Save makes up to two library calls, the name and then the logo, and each one saves. A name saved before a failed logo save stays. The message says the change couldn't be saved, and the sheet stays open with the logo still chosen.

## Risks / Trade-offs

- **[Two saves for one Save press]** → The name can be kept while the logo isn't. The message tells the user, and the sheet keeps their choice so they can press Save again.
- **[A photo picked on Android shows rotated]** → `ExifInterface` applies the rotation. The hand checks pick a portrait photo taken with the phone's camera.
- **[`MediaPicker` on unpackaged Windows]** → It needs the window's handle, which MAUI supplies. The hand checks pick a picture on Windows.
- **[Clearing the picture cache on every change]** → Each change re-reads the user's pictures that are on screen. That's a few small files, read only when a picture is shown.
- **[The A73's row width]** → A row has the logo, the name, the `Edited` tag, the star and the play button. The hand checks look at it, as #65's did for the tag.
- **[A settings file from a newer version]** → Its unknown keys are dropped at the next change. Downgrading isn't supported, and a setting is easy to set again.

## Migration Plan

None. `settings.json` doesn't exist until the first change of a setting. Until then the crossfade is on, as now. Pictures stored by #65's hand checks keep their extension, which the type table covers.
