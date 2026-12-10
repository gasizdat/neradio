# Design

## Context

- **The app reads one list, once.**
  - `StationLibrary` reads `IStationListFile` lazily, and `Neradio.App` gives it the 14-station
    starter list from `Resources/Raw/stations.json`.
  - `UserLibrary` adds the list's stations to `KnownStations`, then reads the user's data.
  - `KnownStations` only appends. A station's page is keyed by its index in that order
    (groups-and-settings-screens), so nothing may remove a station or reorder the stations while
    the app runs.
- **One `HttpClient`.** `AddNeradioCore` registers a single client over `SocketsHttpHandler`, which
  allows plain http on Android. Player, playlists and both platforms' media controls use it.
- **Browse draws every row.**
  - `Browse.razor` renders a `StationRow` for each match, and a genre chip for every distinct genre.
  - `BrowseFilter` holds the query and the genre, and keeps them while the user moves between
    screens.
  - `neradio.restoreBrowseScroll` puts the scroll back.
- **IPRD, as measured on its 2026-12-02 data:**
  - **Catalog:** `docs/site_data/metadata/catalog.json` in `iprd-org/IPRD`, also served at
    `iprd-org.github.io/iprd/site_data/metadata/catalog.json`. 17.6 MB, 24,575 stations, one stream
    each.
  - **Checks:** each stream's `reliability` is set from `validation-results.json` (an 8 MB file in
    the same repository):
    - `0.95` passed: 15,743 stations;
    - `0.3` failed: 5,689;
    - `0.5` not checked: 3,143.
  - **IDs:** `scripts/generate_site_data.py`'s `_generate_id` builds them as
    `<country>-<name slug>-<md5(url)[:8]>`. 28 IDs appear twice, for the same station listed twice
    in one country file.
  - **Language:** guessed from the country code (`get_language_from_country`), and missing for
    11,443 stations.
  - **Bitrate:** guessed from the URL (`_extract_bitrate`).
  - **Format:** `Unknown` for 15,158 of the streams.
  - **Genres:** 1,123 different ones, mixing languages and letter case. 120 of them, ignoring
    case, have 50 stations or more.
  - **Provenance:** 86 stream URLs still carry Radio Browser's `ref=radiobrowser` parameter.
- **Conditional requests work on both GitHub routes.** As tested on 2026-12-05:
  - A release asset at `…/releases/latest/download/<name>` redirects to
    `release-assets.githubusercontent.com`, which sends an ETag. The same request with
    `If-None-Match` answers 304 through the redirect.
  - `raw.githubusercontent.com` answers 304 too.
- **Sizes.** The kept stations in the station-lists format come to about 6.4 MB, or 1.8 MB
  gzipped (measured on all 24,575).

## Goals / Non-Goals

**Goals:**
- A catalog under neradio's control, with IDs that outlive IPRD's.
- On a phone, a first download of under 2 MB, and nothing after that while the catalog is unchanged.
- The starter list on a first run, then the catalog at once once it's downloaded.
- Browse usable with tens of thousands of stations, on the A73 and on Windows.

**Non-Goals:**
- **Probing streams ourselves.** IPRD's check is used as it is.
- **Language and bitrate.** IPRD only guesses them.
- **A way to send stations to the catalog.** IPRD takes contributions; ours would only fork them.
- **Sorting by name and jumping to a letter.** Browse keeps the list's order. A name search that
  matches from a word's start covers finding stations by their first letter (#99, closed).
- **The user's own lists (#5)** and **logos bundled with the catalog** (Feature 1 rules them out).
- **Taking a later catalog in while the app runs.**

## Decisions

### The catalog repository

`gasizdat/neradio-catalog` holds:
- `LICENSE`: MIT, with neradio's copyright and IPRD's "Copyright (c) 2025 IPRD Contributors".
- `README.md`: where the data comes from, the update URL, and a note that stations are reported to
  IPRD.
- `ids.json`: the ID map.
- `build/build.cs`: the build, a C# file-based app (`dotnet run build/build.cs`), so the catalog
  needs nothing but the .NET SDK neradio already uses.
- `.github/workflows/build.yml`: weekly on Thursdays, the day after IPRD's own weekly build, and by
  hand.

The workflow:
1. Run the build.
2. If `stations.json` differs from the latest release's, commit `ids.json` and publish a release
   tagged with the date (`2026-12-10`), with `stations.json.gz` as its asset.
3. If it doesn't differ, publish nothing. A new asset gets a new ETag, so an unchanged catalog must
   not be republished.

The build pins its input: it reads IPRD's `catalog.json` from `raw.githubusercontent.com` at the
commit `main` points to when the build starts, and names that commit in the release notes.

*Alternative:* the app reads IPRD's file directly. Rejected:
- its IDs change with the URL;
- it's 17.6 MB;
- its format is IPRD's to change.
With our own repository, a change on IPRD's side fails our build, and the last good release stays
up.

### What the build keeps and writes

- **Which stations:** those whose `reliability` isn't `0.3`. If IPRD's file has no `stations`
  array, or a stream without `reliability`, the build fails and publishes nothing, and the last
  release stays up until `build.cs` is adapted.
- **Duplicates:** an entry whose normalized stream URL equals an earlier one's is dropped. The
  normalization is station-lists', written again in `build.cs`, as the build can't reference
  `Neradio.Core`.
- **Fields:**
  - `id` from the map;
  - `name` trimmed;
  - `streams` as IPRD's one URL;
  - `logo`, if absolute http or https;
  - `genres` as IPRD gives them;
  - `country` from `source` (`streams/de/de.m3u` → `DE`).
  The country name in IPRD's `country` is ignored. `language`, `bitrate`, `format`, `website` and
  `reliability` aren't written.
- **Order:** by country code, then IPRD's order within each file. That's IPRD's own order, so a
  release differs from the last only where IPRD changed.

### IDs from one release to the next

`ids.json` maps each normalized stream URL the catalog has ever held to its UUID. It also records
the station's name and country, and whether it was in the last release. For each station of a new
build:
1. **Same URL.** Its normalized URL is in the map: it keeps that UUID.
2. **Moved.** Otherwise, its name, ignoring case, and its country are compared with the
   last-release entries whose URL is gone from this build. The station takes an entry's UUID, and
   the entry moves to the new URL, only when both are true:
   - exactly one such entry matches;
   - no other station of this build that step 1 didn't match has the same name and country.
   Both conditions are computed over the whole build before any ID is given, so the result doesn't
   depend on order.
3. **New.** Otherwise, it gets a new random UUID.

Entries whose station has left IPRD stay in the map. If the station comes back, it gets its old ID.
That costs a few hundred bytes a week.

*Alternative:* a UUIDv5 of IPRD's ID. Rejected: it changes whenever IPRD's ID does, which is
whenever the URL does.

### Download and storage in the app

A new `CatalogUpdater` in `Neradio.Core`, built on `HttpClient`, `IUserDataFolder` and
`TimeProvider`. In the data folder it keeps:
- `catalog.json.gz`: the gzipped catalog, as downloaded;
- `catalog.state.json`: `{ "etag": "...", "checked": "<UTC time of the last successful check>" }`.

At startup, after `UserLibrary` has loaded, the app calls `CatalogUpdater` without waiting for it:
1. If `checked` is less than 24 hours ago, it stops.
2. It sends `GET` with `If-None-Match` set to the stored ETag, if there is one.
3. **304:** it saves the new `checked` time.
4. **200:** it reads the body, 1.8 MB, into memory, reads that through `GZipStream` with
   `StationListReader`, and only if the list is accepted:
   - writes it over `catalog.json.gz` with `IUserDataFolder.WriteAtomically`, which leaves the old
     file whole if the write is cut off;
   - saves the ETag and `checked`;
   - takes the catalog in, if it's the first.
5. **A 200 that arrives in full but that the reader rejects:** it drops the body and saves
   `checked`, keeping the old ETag. So a broken release isn't downloaded again until the
   next day, rather than at every start.
6. **Any other answer, an interrupted body, or an exception:** it changes nothing, so the next
   start tries again.
7. The download has a 60-second timeout and its own cancellation, apart from playback's.

`StationLibrary` reads `catalog.json.gz` through `GZipStream` when the file exists, and
`IStationListFile`'s starter list otherwise. A stored catalog that the reader rejects counts as
none, and the starter list is used. That shouldn't happen, as only accepted catalogs are stored.

*Why keep it gzipped:* it takes 1.8 MB of the phone's storage instead of 6.4, and unpacking it at
each start is cheap next to parsing it. Task 4.5 measures the start.

*Alternative:* `stations.json` served raw, uncompressed, as Feature 2 spells it. That's 6.4 MB per
download on a phone. A release asset is served as it's stored, without HTTP compression, hence the
`.gz` asset.

### Taking the first catalog in at once

- When the app was started from the starter list, `CatalogUpdater` returns the new list.
  - `App` hands it to `UserLibrary` on the main thread, through `MainThread.InvokeOnMainThreadAsync`.
    The updater itself runs on the thread pool. `KnownStations` isn't thread-safe, and the screens
    change and read the library on the main thread.
  - `UserLibrary` adds each station to `KnownStations` in order and raises `Changed`.
- `KnownStations.Add` merges a catalog entry with the starter station it matches by URL. That
  station takes the entry's ID and keeps its place.
- Every page re-renders on `Changed` through `PlayerView`, but Browse reads its stations, and
  works out its chips, only in `OnInitializedAsync`. Browse gets a new event,
  `UserLibrary.StationsAdded`, and reads both again when it's raised.

**Trade-off:** until the next start, Browse lists the starter list's stations first, then the rest
of the catalog. A starter station that isn't in the catalog stays listed until then. This keeps
`KnownStations` append-only, so a station's page index stays valid and nothing is removed under
the user. From the next start, the order is the catalog's, and a starter station in no group is
gone.

A later catalog takes effect only at the next start, for the same reason. Replacing the list
while the app runs would mean renumbering station pages.

### Browse at scale

- **Rows:** Blazor's `Virtualize` over the filtered stations, with the row's fixed height as
  `ItemSize` and an overscan of a few rows.
  - `restoreBrowseScroll` already restores a pixel offset, and that works because the rows are all
    the same height.
  - The filter result is computed once per change of query, search scope or genre, not once per
    render.
- **Genre chips:**
  - computed once when Browse loads: genres grouped ignoring case, ordered by how many stations
    have them, the top 30 kept, then sorted alphabetically;
  - the label is the spelling most stations use;
  - search still matches any of a station's genres.
- **Search scope:**
  - a segmented control under the search field, `All · Name · Genre · Country`, styled apart from
    the genre chips so the two rows don't read as one;
  - `BrowseFilter` gains `SearchIn` and keeps it like `Query` and `Genre`;
  - Name matches where the text starts a word: at the start of the name, or after a character
    that's neither a letter nor a digit (`Radio-Zeta`, `(Z)ero`). So `z` finds `Radio Zeta` and not
    `Jazz FM`, which is what sorting by name with a letter strip would have been for (#99, closed).
    All keeps matching anywhere, as search does today;
  - a country matches by its code and by `new RegionInfo(code).EnglishName`, looked up once per
    code when Browse loads. A code .NET doesn't know matches by the code only.
  With 225 countries, a chip row or a list to pick from would be long, and search already narrows
  to one country in a few letters. So there's no separate country filter.
- **Catalog notice:**
  - `StationLibrary` already exposes whether it read the starter list (task 2.1), and `UserLibrary`
    knows when it has taken a first catalog in.
  - `CatalogUpdater` exposes `IsChecking`, true from the start until the check ends without a
    catalog or isn't due, and raises `CheckingChanged` once when it turns false. A check that
    stores a catalog leaves it true, as the catalog is taken in next: Browse goes from "Getting…"
    straight to the catalog, never showing the second text for a moment in between.
  - Browse shows the notice while it lists the starter list: "Getting the full station catalog…"
    while `IsChecking`, and otherwise "Showing a few starter stations. neradio gets the full
    catalog at a later start." It re-renders on `CheckingChanged` and `StationsAdded`.
  - A check that isn't due, because a broken release was refused within the last 24 hours, shows
    the second text, which is still true.

### Station page note and the credit

- **The note:** `UserLibrary` keeps a set of the stations its lists gave: the list read at start,
  and a first catalog's. It exposes `IsListed(station)`, and the station page shows "No longer in
  the catalog" for a station that isn't listed. A set, rather than where the listed stations end,
  because a first catalog's stations are appended after those known only from the user's data. This uses the demo's wording, which
  groups-and-settings-screens left out for this change.
- **The credit:** a line at the end of Settings, "Stations from IPRD, the International Public
  Radio Directory, under the MIT license", with a link to `https://github.com/gasizdat/neradio-catalog`.
  BlazorWebView already opens links to other sites in the system's browser on both platforms, so it
  needs no code.

## Risks / Trade-offs

- **IPRD's own provenance** → Some of IPRD's entries came from Radio Browser (86 URLs still carry
  its `ref=radiobrowser`). Whether Radio Browser's data has a license is the same open question as
  for radio-playlists (#4's comments). The owner chose IPRD and its MIT. The README names IPRD as
  the source, so a takedown can go upstream.
- **IPRD is rebuilding** → Its README says its database is being rebuilt, and a `radio-database`
  repository is planned. A format change fails our build loudly, and the last release stays up
  until `build.cs` is adapted.
- **A one-maintainer source** → If IPRD stops, the catalog freezes at its last release, which still
  works. Reading another source is a change to `build.cs` only. GitHub turns a public repository's
  schedule off after 60 days without a commit, and the workflow commits only when the catalog
  changes, so after two quiet months the schedule needs turning back on by hand.
- **Start time on the A73** → Parsing a 6.4 MB list and indexing ~19,000 stations at each start.
  Task 4.5 measures it. If it's over half a second, the reader moves off the UI thread's path, or
  the stored catalog becomes a faster format. Neither changes the spec.
- **Stations that still don't play** → Those IPRD hasn't checked (3,143) or that died since its
  check. The reconnect rounds and #54's fix already handle a dead stream.
- **A large download on mobile data** → 1.8 MB, once, and again only when the catalog changes,
  usually weekly. Q14's default doesn't ask for a Wi-Fi-only switch, so there's none.
