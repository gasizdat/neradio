# Proposal

## Why

On Windows, starting neradio while it's open starts a second copy on the same data. Each copy saves whole
files from its own memory, so the one that saves last wins, and the other's groups, stars and settings are
gone without a message (#155). Playing another station is enough to cause it.

## What Changes

- On Windows, one copy of neradio runs on the user's data. Starting it again brings the open window to the
  front, also from minimized, and what plays goes on.
- Android doesn't change: it runs an app as one process already.

It protects what the user keeps under UC3 and UC4, and Feature 2's rule that groups and overrides survive an
update. It settles no open question.

These choices are proposed here for the owner's review:

- **The user's data decides, not the program's folder.** So a new version unpacked beside the old one also
  hands over to the one that's open, rather than sharing its data. The user closes the old one first.
- **No message.** The open window coming to the front says enough.
- **What a second copy has overwritten already isn't restored.** Nothing records it.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `app-shell`: a new requirement, "One copy on Windows".

## Impact

- `Neradio.App`: the start on Windows, and `UserDataFolder`, whose path says which copies share data.
- Tests: Windows app tests. No package is added, and no data or format changes.
