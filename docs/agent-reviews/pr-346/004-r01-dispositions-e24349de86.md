<!-- agent-review:v1 enrollment=kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a key=r01-dispositions-e24349de86 part=1/1 sha256=e24349de86d7b27854250f9106ea250f657e94c0725e63d00e3591a31114cf8c -->
### Claude — finding dispositions — round 1

Candidate after corrections: `38d2fffc85e25a1b5d492618c405384dac85a276`

- **R1-F1** — `fixed` — commits: `38d2fffc85`
  Accepted; the statement that everything agreed was wrong. tools/LoaderCompatHarness/SavedFormProbe.cs:347-359 records what was missing; features, abilities and toggles are now named, toggles with their state. evidence/known-issues/s02-a-saved-form-weapon.json:18282-18310: of 108 readings, 44 are equal and 64 differ in the same two entries, a feature and a switched-off toggle for the alignment of summoned creatures, which the mod gives to every character, the unchanged one included. Modifiers, buffs, abilities, slots and all 12 attacks are equal. What only this mod can lose is stated apart in the handoff and was run again as a control.
- **R1-F2** — `fixed` — commits: `38d2fffc85`
  evidence/known-issues/s02-a-saved-form-weapon.json:8491-8513. Both sessions ran one after the other on DATA on 1 January 2027, with the same package, test mod, starting save and loader. The older runs are kept as history.
- **R1-F3** — `fixed` — commits: `38d2fffc85`
  scripts/compatibility/loader-compat/sessions/saved-form-longsword-alone.json:68, tools/LoaderCompatHarness/SavedFormProbe.cs:270-294. In a game that never saved, all four characters attack with their own sword. Dispel and removal are read in the same frame and three frames later, expiry in the frame in which it was seen. The handoff discloses that the dispel has a bonus of 100.
- **R1-F4** — `fixed` — commits: `38d2fffc85`
  tools/LoaderCompatHarness/SavedFormProbe.cs:359-369. The mark is the time at which the item was obtained, a value that the game saves with the item; the test sets a different one for each sword. After the load the same mark is in the same slot, once. Object numbers are stated to hold within one process only.
- **R1-F5** — `fixed` — commits: `38d2fffc85`
  scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:684-707, scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1:60-78, scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1:184. Eighteen named checks, twelve of them refusals: malformed flags, a product scenario, other mods, a product step, a dependent, unnamed, changed or foreign written save, a missing first check, and a mod that was loaded after all.
- **R1-F6** — `fixed` — commits: `38d2fffc85`
  evidence/known-issues/s02-a-saved-form-weapon.json:18315; docs/KNOWN-ISSUE-S02-A-HANDOFF.md:13-19 gives both inventories apart, with #329 landed in between. The table of earlier runs names the three DATA failures; each of them restored the machine.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session saved-form-longsword-game-only, DATA, 20270101T174935Z | no | pass | 163 s, 122 s, 139 s | Without this mod; the game reports only the test mod as active. |
| loader-compat session saved-form-longsword-alone, DATA, 20270101T175709Z | no | pass | 177 s, 170 s, 173 s | With this mod, same build, test mod, save and loader. |
| loader-compat session weapon-bonus-saved-form-alone, DATA, 20270102T005855Z | no | pass | 101 s, 106 s | This mod's own weapon bonuses and off-hand choice with a saved form; recorded, not judged. |
| Test-LoaderCompatSafety.ps1 | no | pass | about 17 s | 324 passed, 0 failed, 167 of 167 required scenarios. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
