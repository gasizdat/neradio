# Spec Delta

## ADDED Requirements

### Requirement: Catalog credit
Settings SHALL say that the station catalog comes from IPRD, the International Public Radio Directory, under the MIT license, and SHALL link to the catalog repository, `https://github.com/gasizdat/neradio-catalog`. The link SHALL open in the system's browser.

#### Scenario: Credit shown
- **WHEN** the user opens Settings
- **THEN** it says that the stations come from IPRD under the MIT license, with a link to the catalog repository

#### Scenario: Link opens the browser
- **WHEN** the user taps the catalog repository's link
- **THEN** the system's browser opens `https://github.com/gasizdat/neradio-catalog`, and the app stays where it was
