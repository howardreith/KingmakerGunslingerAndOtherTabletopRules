# Known issue S01-A: the creation test's firearm actions

31 December 2026, branch `codex/ki-s01a-creation-check`, draft PR #332. Disposition: `TEST_FIXED`.

Players were not affected. A new Gunslinger already gets every firearm action; the test still expected the three actions that
existed before the alchemical cartridges. Nothing a player sees changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222).
- Other open PRs at intake: #303 (`664ef57df`), #329 (`dd2989d62`), #331 (`f8c0bbc5a`), all drafts. None is needed here and
  nothing was taken from them. #331 reported the failure.
- Checked again before handoff (31 December 2026, 12:04): `master` is unchanged. Open, all drafts: #303 (`664ef57df`), #329 (`dd2989d62`),
  #331 (`f562201c1`), #333 (`3080939da`). #329 and #331 add lines to the same two project files and to `Program.cs`; #303 and #333
  change none of these files. No open PR changes the creation check.
- Changed: test code compiled into the mod (`RuntimeTesting`), domain tests, one test session and these records. No blueprint,
  rule, setting or saved data changes.

## Results

| Route | Baseline | Change | Result |
|---|---|---|---|
| Gunslinger made by the game's own character creation | v0.0.222 failed with `actionFactsExact=False`: the grant names six actions, the test demanded exactly three | The expected actions are written down by permanent blueprint ID for each proficiency, with and without alchemical cartridges. The live actions are compared by ID, source and count, before and after creation | Pass: all six live once, each from full proficiency, none before creation |
| One-handed and two-handed proficiency on new units | Not tested | Same check | Pass |
| Old proficiency wrapper (`disposable-firearm-dependent-feats`) | Same three-action assumption | Same check | Pass |
| Can the check fail? Changes to the created character | The old test compared the grant with itself | One action removed; another put in its place with the same total; the action restored from elsewhere; the action held twice | All four are reported by name |
| Can the check fail? Altered copies of the recorded data | Not tested | The recorded grant split into two parts; the recorded grant and actions reduced to the three original ones, with the cartridges marked as not registered. The character and the mod are not touched | Both are reported by name |

`Test-Sprint100DisposableCreationCommit.ps1` did not contain the three-action assumption and is unchanged.

## Proof

- Native, on the old laptop, in the disposable game copy: session `firearm-action-grants`, run
  `20261231T165840Z-umm-0.32.4-firearm-action-grants`, Tabletop Expansion alone, on commit `5ae9fbc0a`. Both launches passed: 8 of 8 and 17
  of 17 assertions. The saves and the installed game were verified unchanged, and the registry was restored.
  [Sanitized record](../evidence/known-issues/s01-a-firearm-action-grants.json), with package, DLL and harness hashes.
- **The runner itself reports `unknown` for this run** (job 52995475824). The test finished, but GitHub refused the upload because the
  account's artifact storage was full. `kmtest` recovered the verdict `pass` from the laptop, and the record above was copied from there. The
  job was not repeated.
- The record shows the same character at four moments: at the start and before creation it holds none of the six actions; after creation and
  after the starting items are repeated it holds each once, from full proficiency.
- Earlier run on DATA, `20261231T142759Z-umm-0.31.1-firearm-action-grants`, commit `6fa06f04c`: both launches passed, with the check as it was
  before the first review round.
- Baseline: run `20261231T071401Z-umm-0.31.1-alone-two-released` on the released v0.0.222 package, made for #331.
- Domain tests: the wide gate (`-Filter .`) ran 3,559 of 3,563 registered tests: 0 failures.
- A domain test, `firearm-proficiency.runtime-contract`, pinned the text of the removed check. My first gate was too narrow to
  include it; the wider one found it and it now pins the new check.

## Limits

- The session states which actions it expects, the alchemical ones included. If the cartridges had failed to register, the check fails with
  `cartridges-not-registered`; it no longer falls back to the smaller set.
- Creation was observed with no other mod. Playing the created character is S01-B's subject.
- Rollback: revert this branch. It leaves nothing in saves.
