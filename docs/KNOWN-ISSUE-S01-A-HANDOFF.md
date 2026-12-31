# Known issue S01-A: the creation test's firearm actions

31 December 2026, branch `codex/ki-s01a-creation-check`, draft PR #332. Disposition: `TEST_FIXED`.

Players were not affected. A new Gunslinger already gets every firearm action; the test still expected the three actions that
existed before the alchemical cartridges. Nothing a player sees changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222).
- Other open PRs at intake: #303 (`664ef57df`), #329 (`dd2989d62`), #331 (`f8c0bbc5a`), all drafts. None is needed here and
  nothing was taken from them. #331 reported the failure.
- Changed: test code compiled into the mod (`RuntimeTesting`), domain tests, one test session and these records. No blueprint,
  rule, setting or saved data changes.

## Results

| Route | Baseline | Change | Result |
|---|---|---|---|
| Gunslinger made by the game's own character creation | v0.0.222 failed with `actionFactsExact=False`: the grant names six actions, the test demanded exactly three | The expected actions are written down by permanent blueprint ID for each proficiency, with and without alchemical cartridges. The live actions are compared by ID, source and count, before and after creation | Pass: all six live once, each from full proficiency, none before creation |
| One-handed and two-handed proficiency on new units | Not tested | Same check | Pass |
| Old proficiency wrapper (`disposable-firearm-dependent-feats`) | Same three-action assumption | Same check | Pass |
| Can the check fail? | The old test compared the grant with itself | On the created unit: one action removed, another put in its place with the same total, the action restored from elsewhere, the action held twice | All four are reported by name |

`Test-Sprint100DisposableCreationCommit.ps1` did not contain the three-action assumption and is unchanged.

## Proof

- Native, on DATA, in the disposable game copy: session `firearm-action-grants`, run
  `20261231T142759Z-umm-0.31.1-firearm-action-grants`, Tabletop Expansion alone. Both launches pass (80 s and 82 s; 7 and 17
  assertions). The save list and the installed game were verified unchanged and the registry was restored.
- Candidate of that run: commit `6fa06f04c60ffe4f803e146a0adeebf68acd9007`, package SHA-256
  `8af735344f002f0519cf4d1f95f0ea30f355a2b97896921fc212dcb46eeaec47`, DLL
  `97e87bf5123c3affbab902cb678d356af7a400d5a35ba0383eac6174e8ad14d5`. Later commits change one domain test and documents,
  not the mod's code.
- Baseline: run `20261231T071401Z-umm-0.31.1-alone-two-released` on the released v0.0.222 package, made for #331.
- Domain tests: the focused gate selected 3,557 of 3,561 registered tests: 0 failures (156 s).
- A domain test, `firearm-proficiency.runtime-contract`, pinned the text of the removed check. My first gate was too narrow to
  include it; the wider one found it and it now pins the new check.

## Limits

- The expected set follows whether the alchemical cartridges registered. If their registration failed, the test would accept
  the original actions; the observation records which case applied.
- Creation was observed with no other mod. Playing the created character is S01-B's subject.
- Rollback: revert this branch. It leaves nothing in saves.
