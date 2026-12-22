# Design

## Context

Spec only: no code changes. The specs and the tests are tied by requirement names: each test group
in a test class has a comment with the name of the requirement it pins, and a scenario is pinned by a
test of its own. See proposal.md for what moves.

OpenSpec 2.0.0 shapes the deltas. A MODIFIED block replaces the whole requirement and must keep
every scenario, so a requirement that drops a scenario can't be modified. A requirement can't be
REMOVED and ADDED under one name either. A rename that drops a scenario is therefore a REMOVED
requirement and an ADDED one under a new name. `openspec validate` refuses the other forms.

## Goals / Non-Goals

**Goals:**
- Each rule is stated in one requirement, in the capability that owns it, and referred to by name
  elsewhere, as `openspec/config.yaml` says since #125.

**Non-Goals:**
- Changing what the app does, or any test's assertions.
- Rewriting scenarios that show where a rule appears on a screen, such as a failed save on a sheet.
  They stay.

## Decisions

**The owner of each rule.**
- The crossfade with the switch off, and when a change applies: playback. Behaviour is the player's,
  and the switch only sets it. "Crossfade between stations" already has the scenarios "Crossfade
  off" and "Setting turned off during a crossfade"; it gains the sentence that settings had. This is
  a sentence moved, not a rule changed.
- The contents of a station's page: station-page. Now playing is that page, so it keeps only what the
  page doesn't say: the name as the heading on the desktop layout, and the empty state.
- A change that is saved at once, and one that can't be saved is undone with a message: user-library's
  "Saved at each change". Its first words, "Each change the user makes", cover the settings and a
  removal. Its Purpose line names the library only, but the requirement is not limited by it.

**The reference is true of the code, so no behaviour changes.** "Saved at each change" says a cut-off
save leaves the state before or after, and that no change is offered before the stored data is read.
Settings and the list index are both written with `IUserDataFolder.WriteAtomically`, as the library
is (a temporary file, then a move over the original). `Settings` reads its file in its constructor,
before anything can change a setting, and the Station lists screen shows no list before
`ListSources.LoadAsync` has filled its entries. A failed write undoes the change in both
(`Settings.Save`, `ListSources.Remove`). So settings and removal meet every clause they now refer to.

**"Turned on again" goes with "Turned off".** Both state the outcome of a crossfade, which playback
owns, and `PlayerTests.CrossfadeTurnedOnAgain` already pins it under "Crossfade between stations".
"On by default" stays: it is about the switch.

**"A setting that can't be saved" stays a requirement.** Other requirements of settings, the
equalizer row and "Music under prompts", name it, and its "Disk full" scenario shows the switch
returning. Only its text becomes a reference.

**"A removal that can't be saved" is removed, and not kept as a reference.** Its single scenario
moves into "Removing a list", where the removal is described, and the reference is a sentence there.
Alternatives: keep a one-line requirement that refers to the other. It would be a requirement made
of a reference and a scenario, and the config rule says to refer from where the thing is.

**Removed and added, and not renamed.** See Context. The change adds the new requirements at the
end of their specs, so the implementation PR, after archiving, moves each back to where the removed
one stood: the specs read in the order a reader expects.

## Risks / Trade-offs

- A reference needs the reader to follow it → the reference names the requirement and its
  capability, as group-screens does for groups, and the owner is short.
- A scenario removed from now-playing and settings is a scenario with a test that remains → each
  test keeps checking what it checked, now under the comment of the requirement that holds the
  rule; none is deleted.
- Another spec still named a requirement that goes → the tasks include a search for the old names
  outside the archive.
