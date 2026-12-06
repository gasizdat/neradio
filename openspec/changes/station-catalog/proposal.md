# Proposal

## Why

The app ships 14 stations, a starter list that waits for the catalog (#53). Features 1 and 2 ask for
a catalog of stations kept in its own repository, which the app keeps up to date without an app
release. IPRD, the International Public Radio Directory (github.com/iprd-org/IPRD), is MIT-licensed
and lists 24,575 stations from 225 countries. 15,743 passed its last stream check. It can't be used
as it is:
- Its station IDs are a slug plus the first 8 hex digits of the stream URL's MD5. So an ID changes
  when the station's URL changes, which is when the user's groups need it most (Q13). They aren't
  UUIDs either, so the station-lists format ignores them.
- Its `catalog.json` is 17.6 MB, and its format can change as IPRD reworks its database (its README
  says it's being rebuilt).
- It guesses the language from the country and the bitrate from the URL.

With about 19,000 stations, Browse needs to change too. It renders every row, and IPRD has 1,123
different genres, each of which would get a chip.

## What Changes

- **neradio's own catalog repository, `gasizdat/neradio-catalog`** (Q15). It's MIT-licensed and
  carries IPRD's copyright notice. A weekly GitHub Action:
  - reads IPRD's catalog;
  - keeps the stations that passed IPRD's stream check or haven't been checked, and drops those
    that failed;
  - writes them in the station-lists format;
  - publishes them as a release asset.
  The owner creates the repository; this change writes what goes in it.
- **IDs that last.** The build gives each station a UUID and keeps it from one release to the next:
  - by the station's normalized stream URL;
  - failing that, by its name and country, when its old URL is gone from IPRD.
  It writes the IDs to a map that it commits to the catalog repository.
- **Only what IPRD knows.** Each station gets its name, stream, logo, genres and country. The
  country is read from the IPRD file the station is in. Language and bitrate are left out, as
  IPRD only guesses them. Duplicate entries are dropped.
- **The app downloads the catalog** from `…/releases/latest/download/stations.json.gz`:
  - at startup, at most once a day (Q14's default);
  - only when it has changed, using a conditional request with the ETag.
  It keeps the catalog in its data folder.
- **First run and offline.** Until the first download succeeds, the app uses the starter list it
  ships with. A catalog the app can't read is ignored, and the one it had stays.
- **When an update takes effect.** The first catalog takes effect as soon as it's downloaded. A
  later one takes effect at the next start, so the list never changes while the user is in it.
- **Stations that leave the catalog** stay in Favorites and the user's groups, and play from the
  stream URL they last had, as `user-library` already says. Their page now says the station is no longer in the catalog (Q13's default).
- **Browse at scale:**
  - only the rows on screen are drawn;
  - search gets a choice of what it searches: All, Name, Genre or Country. Name matches from the
    start of a word, so `z` finds `Radio Zeta` and not `Jazz FM`. A country now matches by its
    English name as well as its code, so `germ` finds German stations;
  - the genre chips are limited to the 30 genres the most stations have. Search still finds a
    station by any of its genres;
  - while Browse lists the starter list, a notice says so: that the full catalog is on its way, or
    that it comes at a later start.- **Credit.** Settings says that the stations come from IPRD, under the MIT license, and links to the
  catalog repository.

User story: Features 1 and 2. Settled:
- **Q13:** its default.
- **Q14:** its default.
- **Q15:** the owner's answers: the repository is `gasizdat/neradio-catalog`, its source is IPRD, and
  its license is MIT with IPRD's notice.

## Capabilities

### New Capabilities

- `station-catalog`: the catalog and what it contains, and how it gets to the app:
  - the source, which stations it keeps, and their fields;
  - IDs that last between releases;
  - the update URL;
  - when the app checks for an update, and the conditional download;
  - the stored catalog, and the starter list as the fallback;
  - when an update takes effect.

### Modified Capabilities

- `browse`:
  - "Station list" draws only the rows on screen, at any number of stations.
  - "Search" gets a choice of All, Name, Genre or Country. Name matches from a word's start, and a
    country matches by its English name.
  - "Genre filter" offers chips for the 30 most common genres.
  - A new "Catalog notice" requirement.
- `station-page`: a new "No longer in the catalog note" requirement.
- `settings`: a new "Catalog credit" requirement.

## Impact

- **New repository `gasizdat/neradio-catalog`:**
  - a build tool, a C# file-based app run with `dotnet run`, so it needs no other language;
  - the weekly workflow, the ID map, `LICENSE` with both copyright notices, and a README.
- **`Neradio.Core`:**
  - a catalog updater, using the `HttpClient` the app already has, `IUserDataFolder` and
    `TimeProvider`;
  - `StationLibrary` reads the stored catalog, falling back to the starter list;
  - the updater tells whether a check is running, for Browse's notice.
- **`Neradio.UI`:**
  - Browse renders through `Virtualize`, and gets the search scope, the limited genre chips and
    the catalog notice;
  - the station page gets its "no longer in the catalog" note;
  - Settings gets the credit.
- **`Neradio.App`:** `StationListFile` stays as the starter list's source. No platform-specific code.
- **Tests:**
  - `Neradio.Core.Tests` for the updater and the fallback, on fake HTTP and a fake time;
  - `Neradio.UI.Tests` for Browse, the station page and Settings;
  - app tests for a first run that downloads the catalog.
- **No new dependency.**
- **Download size:** the gzipped catalog is about 1.8 MB, and 6.4 MB unpacked, measured on
  IPRD's 2026-12-02 data. That's once on a first run, and again only when the catalog has changed.
