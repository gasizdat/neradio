# Proposal

## Why

Some rules are stated in two specs, so a change to one copy can leave the other behind (#127). #125
found three, and added to `openspec/config.yaml` the rule that new specs state each rule once and
refer to it by name. This change cleans up the specs that were already there. It is spec only: no
behaviour changes, and it follows #124, which changed now-playing.

## What Changes

- settings' "Crossfade setting" says what the switch does with the crossfade off, and when a change
  applies, as playback's "Crossfade between stations" does. It becomes "Crossfade switch": the
  switch is on until turned off, and it sets the setting that playback describes. Its "Turned off"
  and "Turned on again" scenarios, which repeated playback's "Crossfade off" and "Switch with no
  pause", go. The one sentence playback lacked, that a
  change applies from the next switch and a crossfade under way finishes as it started, moves to
  "Crossfade between stations".
- now-playing's "Selected station's details" says that Now playing is the selected station's page,
  then lists the page's contents again. It becomes "Now playing is the selected station's page",
  which refers to the page (station-page) and keeps what only Now playing has:
  the station's name as its heading, and "nothing playing yet". Five scenarios that repeat
  station-page's or group-screens' go: with every detail, with only a name, the groups of the playing
  station, the star and "Name and logo".
- The rule of a change that is saved at once, and that one that can't be saved is undone with a
  message, is user-library's "Saved at each change". Three requirements restated it:
  - settings' "A setting that can't be saved" now refers to it, and keeps its scenario.
  - settings' "Settings are kept" drops the clause that settings are kept as soon as they're
    changed, and keeps what is its own: the same settings after a restart and an update, and the
    default of a setting the file lacks, with its scenarios.
  - list-sources' "A removal that can't be saved" goes, and "Removing a list" refers to "Saved at
    each change" and holds its scenario.

Left as they are, because each says something the owner doesn't: "The app keeps a copy of each
list" and "A group from an added list" (list-sources) have their own outcomes when a save fails. The
scenarios on the other screens that show a failed save, such as the sheets' in station-page and
group-screens, show where the rule appears, and stay.

It covers no user-story item and settles no numbered open question.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `settings`: "Crossfade setting" is replaced by "Crossfade switch"; "A setting that can't be saved"
  refers to user-library's "Saved at each change", and "Settings are kept" no longer says that
  settings are kept as soon as they're changed.
- `now-playing`: "Selected station's details" is replaced by "Now playing is the selected station's
  page".
- `playback`: "Crossfade between stations" says when a change of the setting applies.
- `list-sources`: "Removing a list" refers to "Saved at each change" and holds the scenario of
  "A removal that can't be saved", which is removed.

## Impact

- `openspec/specs/` only, through the archive of this change. The archive adds a replaced
  requirement at the end of its spec, so the implementation PR moves "Crossfade switch" and "Now
  playing is the selected station's page" back to where the removed ones stood.
- Tests: none change what they check. Their group comments name the old requirements, and the
  implementation PR renames them.
- No change to the app.
