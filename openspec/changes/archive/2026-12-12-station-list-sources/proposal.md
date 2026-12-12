# Proposal

## Why

The app knows only the stations in the catalog, or in the starter list until the catalog arrives.
UC1 asks that the user can load more station lists, and UC2 that they can export and import them.
Some stations aren't in IPRD at all: a local station, one a friend runs, or a list someone keeps
for a club. The concept demo already shows where lists live: a Station lists screen in Settings,
with the built-in catalog and the user's own lists as rows, and one "Add a list from a file or a
web address" button.

## What Changes

- **Lists the user adds are lasting sources.** Loading (UC1) and importing (UC2) are one action:
  "Add a list". The owner chose this over a one-time import:
  - each added list stays as a row on Station lists, beside the catalog;
  - its stations show in Browse after the catalog's.
- **From a file or a web address** (Q9's default: both):
  - a file is picked with the system's file picker;
  - a web address is an http or https URL the user types or pastes.
  - Either can be the station-list JSON or the same gzipped, as the catalog is.
- **Known stations are skipped** (UC2). A station in an added list that the app already knows is
  matched by the station-lists rules (by ID, then by normalized stream URL), and it isn't listed a
  second time. It keeps the values of the list that had it first, and the user's own name and logo
  are never overwritten. When the list is added, the app says how many of its stations are new and
  how many it already knew.
- **A group from the list, if the user wants one.** Once a list is added, the app offers to make
  a group of its stations, named after the list ("kitchen" for `kitchen.json`). Accepting creates
  an ordinary group of all the list's stations in its order, known ones included; declining adds
  the stations to the common list only. The group is a snapshot: updates to the list don't change
  it, and removing the list leaves it, with its stations in Browse.
- **The app keeps a copy of each added list**, so it still works offline and after the original
  file is moved or deleted.
- **A list from a web address is kept up to date**, by the catalog's rules:
  - it's checked at startup, at most once a day, with the ETag;
  - an update takes effect at the next start, so Browse never changes under the user.
  - A check that fails keeps the copy the app has.
- **Removing a list.** The list's stations leave Browse at once, unless another list also has them.
  Stations the user's data refers to stay and still play, as Q13 decided for the catalog: those
  in the user's groups, and those with the user's name or logo. Their page's note now says that
  they're in no station list any more, rather than naming the catalog.
- **Export: stations only** (Q12, the owner's answer). A group's page gets an "Export" button. It
  saves the group's stations as a station list in the shared format:
  - with the names the app shows them by, so a station the user renamed is exported under the
    user's name;
  - with their list logos, but not the user's own pictures.
  - The system's save dialog picks where it goes.
  - Groups, the user's pictures, and the list's names of renamed stations stay on the device. The
    user's names leave it only as the exported stations' names. Moving the user's data to another
    device is left to a later backup feature, as Q2 keeps sync out of the first version.
  - The file doesn't carry the group. Added on another device, its file's name, the group's
    name, becomes the name the group offer suggests.

User story: UC1 and UC2, and the Station lists screen that Feature 4 puts in Settings ("list
sources"). Settled:
- **Q9:** its default, both a file and a web address.
- **Q12:** the owner's answer, stations only.

## Capabilities

### New Capabilities

- `list-sources`: the lists the user adds, and the screen that shows them:
  - adding a list from a file or a web address, what it accepts, and what it reports;
  - the copy the app keeps;
  - updates to a list from a web address;
  - removing a list;
  - the offer to make a group of an added list's stations;
  - the order of the lists' stations;
  - the Station lists screen.
- `list-export`: exporting a group's stations as a station list.

### Modified Capabilities

- `browse`: "Station list" lists the stations of every list in order (the catalog first, then the
  added lists, in the order they were added), and a station whose list was removed only while it's
  in a group or has the user's name or logo.
- `station-page`: "No longer in the catalog note" becomes a note that the station is in no station
  list any more.
- `group-screens`: "A group's page" gets the Export button, and draws only the rows on screen, as
  Browse does, since a group made from a list can be large.
- `settings`: "Settings screen" opens the Station lists screen.

## Impact

- **`Neradio.Core`:**
  - a store for the added lists: their copies and an index in the data folder, written as the
    catalog and the user's library are;
  - adding a list from bytes or from a URL, through the `HttpClient` the app already has;
  - the daily check of each list from a web address, beside the catalog's;
  - `UserLibrary` takes in an added list's stations at once, and unlists a removed list's;
  - a writer for the station-list format, for export.
- **`Neradio.UI`:** the Station lists screen, its "Add a list" sheet, the Export button, and the
  changed note.
- **`Neradio.App`:**
  - a file picker for a list, from MAUI's `FilePicker`;
  - a save dialog for an export: Windows' `FileSavePicker`, and Android's create-document
    intent.
  - Both are platform APIs, so there's **no new dependency**.
- **Tests:**
  - `Neradio.Core.Tests` for adding, matching, updating and removing lists, and for the writer;
  - `Neradio.UI.Tests` for the screens;
  - app tests on both platforms for a list from a web address, served by the test server, and
    for an export.
