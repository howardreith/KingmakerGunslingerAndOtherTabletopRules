# Gunslinger expansion: record

Work from the owner's brief of 1 January 2027 (12 sprints, 65 cases). One section per sprint. Older documents describe the version they were written
for and stay as they are; where this record changes a rule, it says so with a date.

States: **Implemented** (code and domain checks), **Verified** (the case's own evidence from the game exists for the named build), **Failed**,
**Blocked**, **Not run**.

## GS01: Broken penalties for every early firearm

Branch `codex/gs01-broken-early-firearms`, from `master` at `2b7528ee5` (v0.0.223).

**Decision, 1 January 2027 (owner's brief).** The Broken rule now covers the pistol, the musket and the blunderbuss. This settles the open question
S08-E of the known-issues epic ("which Broken firearms take −2?") and replaces the pistol-only scope recorded in `DUAL-PISTOLS-ACCEPTANCE-LEDGER.md`.
The two advanced firearms that exist only for old saves keep their behavior.

| | Before (v0.0.223) | Now |
| --- | --- | --- |
| Broken pistol | −2 attack, −2 damage, 20/×2 | unchanged |
| Broken musket, blunderbuss | only the higher misfire value | −2 attack, −2 damage, 20/×2 as well |
| Targeting (Torso) with a Broken gun | threatened on 19-20 | threatens on 20 |
| Number shown for another character's starter that is in nobody's hand | the gun's real condition | the condition it has for the character you look at |

- The rule asks one question, `OfficialFirearmSupport.IsSupportedEarly`, and reads the condition the gun has for the unit using it. No other pistol-only
  rule was widened.
- Misfire values, training reductions, recovery and the explosion were not changed.

| Case | State | Evidence |
| --- | --- | --- |
| GS01-A to GS01-E | Implemented | Domain checks. The in-game session `gs01-broken` is written and has not run yet. |
