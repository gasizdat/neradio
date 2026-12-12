# Design

## Context

- **One list is read, once, at start.**
  - `StationLibrary` reads the stored catalog, or the starter list while there's none.
  - `UserLibrary.LoadAsync` adds its stations to `KnownStations`, marks them listed, and then reads
    `library.json`. The stations that file names, and no list has, come last.
- **Stations are only appended while the app runs.** A station's page is `stations/{index}`, the
  index into `UserLibrary.GetStationsAsync()` (`Routes.OfStation`). So nothing may remove a station
  from `KnownStations`, or reorder them, until the app exits.
  - A first catalog is appended through `TakeInCatalog`, which raises `StationsAdded`. Shell and
    Browse read the stations again on it.
- **`KnownStations.Add` returns the station an entry matches**, by the station-lists rules. The match
  keeps its own values and only takes a missing ID. That is already UC2's "a station that already
  exists is skipped".
- **What's shown.** Browse lists every known station. `UserLibrary.IsListed` tells whether a list
  has the station, and the station page shows the "no longer in the catalog" note when none does.
- **`CatalogUpdater`** makes the conditional download: the ETag, 24 h between checks, a 60 s timeout,
  and the state in `catalog.state.json`. `App` starts it after the library is read, on the thread
  pool.
- **Pickers.** `IPicturePicker` (UI) is implemented per platform in `Neradio.App`. Android uses
  MAUI's `MediaPicker`. Windows uses WinRT's `FileOpenPicker`, which the app tests drive through
  window messages.
- **Data folder.** `IUserDataFolder` offers `OpenRead`, `WriteAtomically`, `List`, `Rename` and
  `Delete`. `UserLibrary` writes pictures before the file that names them, and sweeps the ones no
  file names at start.

## Goals / Non-Goals

**Goals:**
- Lists the user adds that behave like the catalog: read at start, from a copy in the data folder,
  and checked for updates by the same rules.
- Adding and removing at once, without breaking the stations' page addresses.
- No new dependency. The pickers and the save dialog are platform APIs.

**Non-Goals:**
- **Renaming a list, reordering lists, or refreshing one by hand.** The daily check covers updates.
- **A filter in Browse by list.** Search and genres work across all lists.
- **Other formats**, such as M3U or PLS files of several stations. Only the station-list format is
  read, as Q10 decided.
- **Exporting recordings**, which don't exist yet, or a whole-library backup (Q12).

## Decisions

### Stored lists: an index file and one copy per list

- **`lists.json`** holds `{"version": 1, "lists": [...]}`. Each entry has:
  - `id`, a UUID;
  - `name`, as list-sources' "Station lists screen" defines it;
  - `url`, for a list from a web address, with its `etag` and `checked` time.
  - `file`, the name of its copy. A new version gets a new copy (see "Who writes `lists.json`").
- **`lists/<file>`** is the copy, exactly as it was read: plain or gzipped.
  - The reader tells the two apart by gzip's first two bytes, `1f 8b`, not by the file's name.
  - The copy is written before the index that names it, as pictures are, so `lists.json` never
    names a missing copy.
  - A copy that no entry names, as after a crash between the two writes, is deleted at start. The
    sweep runs only once `lists.json` was read, a missing one counting as read with no lists, and
    only while no `lists.<time>.json` is set aside, as `UserLibrary` sweeps pictures. Restoring a
    set-aside index then finds its copies.
- **An index that can't be read** is set aside as `lists.<time>.json`, as `library.json` is, and the
  app starts with no lists of the user's. A copy that can't be read is skipped for that start, and
  kept.
- **Adding a list** writes, in this order: the copy, off the UI's thread, under a new name no
  entry has; the index, on the UI's thread; and only then takes the stations into the library.
  An index write that fails deletes the new copy and changes nothing else, since nothing can be
  taken back out of `KnownStations`, and `KnownStations.Add` gives a matched station a missing ID.
- **Removing a list** writes the index first and then deletes the copy, so the index never names a
  missing copy. A crash in between leaves an unnamed copy for the sweep. An index write that fails
  changes nothing: the list and its stations stay as they were.
- **A write that fails** makes the app say that the change couldn't be saved.
- **Why not inside `library.json`?** That file is rewritten at every star and rename. A list's
  update would then rewrite the user's data, and a large list would slow every save.
- **Why keep the bytes as read, rather than parsed?** It's what the catalog does, and a list comes
  back exactly as its author wrote it.

### `ListSources` stores and fetches; `UserLibrary` adds and removes

The dependency runs one way, `UserLibrary` → `ListSources`, so the two singletons can be built.
- **`ListSources`** (Core) owns `lists.json`, the copies, reading and fetching a list, and the
  daily check. It knows nothing of `UserLibrary`. It takes the app's `HttpClient`, the data folder
  and the clock.
- **At start, `UserLibrary.LoadAsync`** reads the catalog's stations, then each list's copy through
  `ListSources`, in index order, on the thread pool, as `StationLibrary` reads the catalog. Then it
  reads `library.json`.
- **For each source, `UserLibrary` keeps the stations it lists, in the source's order.** The
  built-in source is the starter list's or the stored catalog's stations, then a first catalog's.
  Each added list's are the distinct stations `KnownStations.Add` returned for its entries,
  whether appended or matched. A station is listed while any source has it.
- **Adding takes two steps:**
  - `ListSources.PrepareFileAsync(name, stream)` reads the picked file with the cap, and
    `PrepareUrlAsync(text)` checks that the text is an http or https URL and downloads it. Either
    parses the list once, hashes its bytes, writes its copy under a new name, and returns a
    prepared list or a failure.
    They run off the UI's thread and change no state anyone else reads.
  - `UserLibrary.AddList(prepared)` is synchronous, on the UI's thread, like every other change to
    the library. It checks "already there", has `ListSources` write the index, then takes the
    stations in and raises `ListsChanged`. A prepared list that isn't added has its copy deleted.
- **`UserLibrary.RemoveList(entry)`**, also on the UI's thread, has `ListSources` write the index
  without the entry, unmarks the list's stations and raises `ListsChanged`, then deletes the copy.
- **Changes wait for the load** as the library's other changes do: the Station lists page offers
  neither add nor remove until `UserLibrary.GetStationsAsync()` has returned, as Groups waits for
  the library. So no change can write an index that lacks the lists not yet read.
- **The results**, which the UI turns into a message:
  - added, with the counts of new and known stations;
  - not a list;
  - no stations;
  - too large;
  - already there, for the same URL, or for bytes equal to a list's copy;
  - not a web address;
  - couldn't be downloaded, for an error, no answer, or the 60 s timeout;
  - couldn't be read, for a picked file whose read fails, such as a cloud file while offline;
  - couldn't be saved.
- **The counts** are over the list's distinct stations, so two entries the matching rules make one
  count once. "Known" are those another source lists when it's added. "New" are the rest,
  including stations known only from the user's data, as after a list is removed and added again.

Alternative: a list could be a second `StationLibrary`. It reads a single file lazily, though, and
has no place for adding, removing or the index.

### Adding and removing while the app runs

- **Adding a list** appends its new stations to `KnownStations` and marks all of its stations
  listed. Indexes stay valid.
- **Removing a list** never removes a station from `KnownStations`. It only unmarks the list's
  stations that no other list has.
- **What Browse shows.** A station shows while it's listed or is in the user's data: in a group, or
  with the user's name or logo. So a removed list's ungrouped station drops out of Browse, while
  its page, reached through Back, still opens until the app exits. At the next start it isn't
  read at all.
- **Browse's order isn't the index order.** At run time, a first catalog, an added list and a
  removed list each append or hide stations. The order list-sources asks for has to come from the
  sources instead:
  - the sources' stations in turn, the built-in one first, then the added lists in `lists.json`'s
    order, each in its own order;
  - each station once, in the place of the first source that lists it now;
  - then the shown stations that no source lists, in index order.

  The order is computed again after each change to the sources, so a station two lists share
  moves to the second list's place when the first is removed. `UserLibrary.GetShownAsync()`
  returns that order. Browse already maps each row to its route
  through `_indexes[station]`, which stays the index into `GetStationsAsync()`. So routes don't
  change, and only the order rows are drawn in does.
- **One event.** `StationsAdded` becomes `ListsChanged`, raised for the first catalog, for an added
  list and for a removed one. Shell and Browse already read the stations again on it.
- **Alternative: routes by station ID.** Stations without an ID have no stable key, and the index
  rule already holds once removal only hides stations.

### A group from an added list

- **The offer** is part of the "added" message in the "Add a list" sheet: "Make a group
  '<name>'". Closing the sheet without it declines.
- **The name** is the list's name without a trailing `.json.gz` or `.json`. Groups may already
  share a name, so a clash isn't checked.
- **The stations** are the ones `UserLibrary` recorded for the list, appended and matched alike,
  in the list's order. The group is a copy: nothing ties it to the list afterwards, so updates
  and removal leave it alone, and `IsShown` keeps its stations in Browse.
- **One save.** `UserLibrary.CreateGroup(name, station)` becomes
  `CreateGroup(name, IEnumerable<Station> stations)`, so the group and its stations are written in
  one `library.json` save, undone together when it fails.
- **Two files, two saves.** The list is saved first, when it's added. The group is a later save
  of `library.json` only, so its failure leaves the list as it is, and the sheet says that the
  group couldn't be saved.
- **The group's page draws only the visible rows**, with `Virtualize` as Browse does, because a
  group made from a list can hold thousands of stations.
- **Alternative: a page of each list's stations**, opened from its row on Station lists. It would
  follow updates and removal, but the owner chose a group, which the user can edit and which
  outlasts the list.

### Updates share the catalog's conditional download

- `CatalogUpdater`'s request becomes a small `ConditionalDownload`:
  - `If-None-Match` from a stored ETag;
  - a 60 s timeout;
  - its outcomes: changed (200), unchanged (304), too large, or no answer.
  - Both the catalog and `ListSources` use it.
- **A list's download is capped while it's read.** `ListSources` asks for a 32 MB cap. The body is
  read with `ResponseHeadersRead` and counted as it arrives, so a larger body stops at the cap and
  ends as "too large", never as "no answer". `LoadIntoBufferAsync(max)` isn't used, since it throws
  the same `HttpRequestException` as being offline. The catalog passes no cap and keeps today's
  behavior.
- **"Too large" counts as a check** for a list's daily check: its check time is recorded and its
  copy kept, so a list that grew past the cap isn't downloaded again at every start.
- The 24 h gate and the state differ: the catalog keeps `catalog.state.json`, and a list keeps its
  entry in `lists.json`.
- **The rule that the ETag is sent only while the copy is in use** (#100's review) carries over. A
  list whose copy couldn't be read at this start is downloaded whole.
- **The lists are checked after the catalog's check and its take-in** (`TakeInCatalog`), one at a
  time, on the same thread-pool task. So a list's check that gets no answer for 60 s never holds
  up a first catalog. A list's update only replaces its copy, and the next start reads it.
- **`StartupUpdates` in Core runs that order**, so Core.Tests can drive it: await the library's
  stations, check the catalog, take it in on the UI's thread, then snapshot, check and apply the
  lists. `App`'s `UpdateCatalogAsync` becomes a call to it.
- **`IUiThread`** (Core), with `Task RunAsync(Action)`, is how Core code hands a step to the UI's
  thread. `Neradio.App` implements it with `MainThread.InvokeOnMainThreadAsync`; Core.Tests fake
  it with one that records what ran through it. Core keeps no reference to MAUI.

### Who writes `lists.json`

- **Only the UI's thread changes the index**, as only it changes `library.json`. That covers
  adding, removing, and a check's result.
- **The check works on a snapshot** of the entries to check. `StartupUpdates` takes it through
  `IUiThread`, so it never reads the entries while an add or a removal changes them. The downloads
  then run off the UI's thread.
- **Adding and removing change state only on the UI's thread.** The off-thread work, reading,
  downloading and writing a new copy, is in `ListSources`' prepare step and the check, which
  change nothing the UI reads. `UserLibrary.AddList` and `RemoveList` are synchronous and have no
  await, so nothing in them can resume on the thread pool.
- **A downloaded version goes to a new copy, `lists/<new id>`**, written off the UI's thread.
  Each entry names its copy in a `file` field. On the UI's thread, the check's result is then
  applied:
  - if the entry is still there, it gets the new `file`, ETag and check time, and its old copy
    is deleted;
  - if the user removed it meanwhile, the new copy is deleted. A crash in between leaves a copy
    that no entry names, which the next start sweeps.
- So a check that ends after the user removed its list can't bring the list back. A check that
  ends after the user added a list can't drop the new one, because the result changes only its own
  entry, in the index as it is then.

### Size and format checks

- **Reading is capped at 32 MB**, before and after unpacking. The read counts the bytes, so a
  gzip bomb stops at the cap; the `Content-Length` isn't trusted.
- The catalog is 6.4 MB unpacked, so 32 MB leaves room for a list five times its size.
- **A list is parsed once, in the prepare step**, off the UI's thread, into its stations. The
  prepared list carries them and a SHA-256 hash of its bytes, so `AddList` on the UI's thread
  reads no file and parses nothing: it compares the hash and the URL, writes the index, and runs
  `KnownStations.Add` over the parsed stations, as `TakeInCatalog` takes a parsed catalog.
- **Each stored list's hash is kept in memory**, computed when the load reads its copy and again
  when a check replaces it. It's what "already there" compares, for bytes equal to a list's copy.

### Web addresses

- **Accepted:** absolute http and https URLs, compared by `StreamUrl.Normalize`'s rules for "already
  there".
- **Plain http** goes through the app's one `HttpClient`, which already allows it on Android.
- **No credentials or headers.** A list that needs them is out of scope.

### Export writes the shared format

- **`StationListWriter`** in Core writes version 1 with `System.Text.Json`'s `Utf8JsonWriter`:
  - `name` is `Station.DisplayName`, the name the app shows: the user's name if they gave one,
    else the list's. It's the only way the user's own data leaves the device;
  - `logo` is the list's logo URL, never `UserLogo`;
  - `id`, `streams`, `genres`, `country`, `language` and `bitrate` are written where the station
    has them.
  - A test reads every export back through `StationListReader`, which pins "An export reads back".
- **The file's name** is the group's shown name plus `.json`, with the characters Windows doesn't
  allow in a file's name replaced by `_`.

### Platform pickers

- **`IListFilePicker`** (UI), implemented per platform in `Neradio.App`:
  - `PickAsync()`: MAUI's `FilePicker.Default.PickAsync` on both platforms, with no type filter,
    since Android doesn't know `.json.gz`. It returns the file's name and an open stream, or null
    when cancelled. `ListSources.PrepareFileAsync` reads the stream with the cap, so a file that's
    too large or whose read fails is reported as such, never as a cancel.
  - **The stream throws `IOException` for a read that fails.** Each platform wraps what its own
    stream throws, such as WinRT's `COMException` or `UnauthorizedAccessException`, as
    `PicturePicker` already catches them. `PrepareFileAsync` maps only `IOException` to
    "couldn't be read".
  - **To check in 7.2:** whether MAUI's `FilePicker` on Android copies the whole `content://` file
    into the app's cache before it returns. If it does, a huge or cloud file is copied before the
    cap applies, so Android's picker opens the content URI through `ContentResolver.OpenInputStream`
    instead, and a failed copy can't show as a cancel.
  - `ChooseTargetAsync(suggestedName)`: on Windows, WinRT's `FileSavePicker`, initialized with the
    window's handle as `FileOpenPicker` is. On Android, `Intent.ActionCreateDocument` with
    `application/json`, through `ActivityResult`. It returns null when cancelled, or a target
    with `OpenWriteAsync()`, `DeleteAsync()` and `IsNew`.
- Neither needs a storage permission on Android 13+. The A73 runs Android 16.
- **Alternative:** CommunityToolkit.Maui's `FileSaver` (MIT). It would add a package for one call
  per platform.
- **A save that fails partway** is handled once, in the UI's export code: it writes to the
  target, and on a failure deletes it when `IsNew`, then says the export couldn't be saved.
  Neradio.UI.Tests pin that with a fake target, for a write that fails and one that succeeds, on
  behalf of both platforms.
  - On Windows, `IsNew` is whether the picked file's `DateCreated` is after the dialog opened.
    `FileSavePicker` may create the file, empty, when the user presses Save; 7.1 checks it. A
    file the user chose to replace was created earlier, so a failed write never deletes it, even
    an empty one.
  - On Android, `ActionCreateDocument` always creates a new document, so `IsNew` is always true,
    and `DeleteAsync` is `DocumentsContract.DeleteDocument`.

### Screens

- **Settings** gets a "Station lists" row, with the count, that opens `/settings/lists`.
- **The app's frame knows the page.** Without these, the path falls through to Browse's frame:
  - `Shell.Parse` maps `["settings", "lists"]` to a `"lists"` screen;
  - `Title` gives it "Station lists";
  - the Back button's test takes it, beside `now`, `station` and `group`;
  - the `section` that highlights a tab maps it to `"settings"`.
- **The Station lists page** follows the concept's `listsView`. Its rows are:
  - the catalog, tagged "Built in", with its count; the starter list shows its own count until the
    catalog comes;
  - each of the user's lists: its name, then "From a file" or "From `host`", and its count, with
    a remove button.
- **"Add a list"** opens a sheet with "Choose a file" and a web address field with "Add". While a
  download runs, the field and buttons are disabled and the sheet says it's downloading.
- **The group page's "Export"** sits beside "Name and logo".
- **The note's text** becomes "Not in any station list now." Its second sentence, "It stays in your
  groups.", shows only when the station is in a group, since a removed list's station that the
  user only renamed is in none.

## Risks / Trade-offs

- **[A list of 32 MB takes seconds to read at every start on the phone]**
  - Lists are read after the catalog, on the thread pool, so Browse appears when they're read.
  - The catalog's 6.4 MB took about 1 s on the A73, so the cap is the worst case. Real lists are
    expected to be tiny.
- **[Removal hides rather than forgets until the app exits]** The station's page, reached through
  Back, still opens. The cost is one hidden entry per removed station until the next start.
- **[Copies stay while an index is set aside]** The sweep waits while any `lists.<time>.json`
  exists, so that restoring it finds its copies, and nothing deletes a set-aside file. Until the
  user deletes it, unnamed copies, up to 32 MB each, stay in the data folder. Atomic writes make
  a damaged index rare, so the lists' recovery is worth more than the space.
- **[A list from a web address can change at any time]** It takes effect only at the next start, as
  the catalog's update does.
- **[Android's file picker offers cloud files that aren't downloaded]** A read that fails is
  reported as a file that can't be read. Nothing is added.
- **[Driving Android's file picker and save dialog from the app tests]**
  - The harness already drives the system's photo picker through `uiautomator` (`PhoneApp`).
    DocumentsUI's picker and save screen are driven the same way: a test file is pushed to
    Downloads, and its name is tapped, or the save button. The A73 is in Russian, so the
    buttons are found by their place, as the photo picker's "Done" is.
  - A file from a cloud drive, such as Google Drive, is a hand check, listed in the PR.

## Migration Plan

- No existing data changes. A first start with this build finds no `lists.json`, and has no lists
  of the user's.
- Going back to an older build leaves `lists.json` and `lists/` unread. Its stations that the user
  grouped stay known from `library.json`.
