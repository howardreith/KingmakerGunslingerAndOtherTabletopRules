<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r01-dispositions-4e6065b8c0 part=1/1 sha256=4e6065b8c04725f7c56136101a30ff2e09684ef1f998ae9a097182605dbda386 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `6e4f8cd2fd09084ed8441848266234c5f7ef8074`

- **R1-F1** — `fixed` — commits: `d87f1cdd67`, `e55a45e59f`
  One opportunity is bound to its trigger, firearm item, hand, foe and cartridge choice when it is dispatched, and checked again after handling and before discharge. Native: forced requests out of reach and behind a wall are refused without debit (run 20261226T155632Z, launches 01 and 02 (followup-5)); swaps, target loss and supply changes before the first tick, during handling and after the reload fire nothing and reload at most once (run 20261226T155632Z, launches 01 and 02 (followup-5), run 20261226T140229Z (followup-5)). A foe that walks away is shot once.
- **R1-F2** — `fixed` — commits: `d87f1cdd67`, `e55a45e59f`
  The reaction uses the same free-reload plans as a full attack, with the shared Lightning Reload allowance, hands and free holster. Native: free paper reload, Lightning Reload available and used up, paid reload refused, free holster, full other hand (run 20261226T155632Z, launches 01 and 02 (followup-5)).
- **R1-F3** — `fixed` — commits: `d87f1cdd67`, `e55a45e59f`
  The reaction's reload is classed as a selected automatic reload, and its infusion and live-shot allowance are forecast without mutation. Native: Gun Chemist cases with armed infusion, paid round and used-up allowance (run 20261226T155632Z, launches 01 and 02 (followup-5)).
- **R1-F4** — `fixed` — commits: `d87f1cdd67`, `e55a45e59f`
  Only the party can reload in a reaction, because the cartridges are the party's. Native: an emptied hostile pistol does not react and party stock is unchanged (run 20261226T155632Z, launches 01 and 02 (followup-5)).
- **R1-F5** — `fixed` — commits: `136ccf3ba6`, `5ddf5e2813`
  Provider contracts require the switched-on mod, the feature's identity, the intended ranged Focus group and the neighbouring gates; Extra Discovery needs a mandatory parent whose children keep their prerequisites. Native negative controls on cloned features (switched off, not installed, altered group, missing gate, missing or optional parent, repeated application, existing equivalent) refuse and leave the arrays unchanged (run 20261226T155632Z, launch 02 (followup-5)).
- **R1-F6** — `fixed` — commits: `136ccf3ba6`
  The line is suppressed only on the reloading character's own decal. Native: a second character's legitimate line survives (run 20261226T182655Z, launches 01 and 03 (followup-6)).
- **R1-F7** — `fixed` — commits: `5ddf5e2813`, `dbbb2082b4`, `894c2dcaaf`
  Each provocation is judged per user: completed rolls, chamber, stock, opportunity budget and item identity. Two opposing users give at most one shot each and exact deltas. Misses, misfires, Broken, wrecked, Combat Reflexes, Improved and Greater against a bow are included (run 20261226T155632Z, launches 01 and 02 (followup-5), run 20261226T140229Z (followup-5), turn-based run 20261226T140909Z (followup-5)).
- **R1-F8** — `fixed` — commits: `5ddf5e2813`, `dbbb2082b4`
  The choice is taken in the level-up controller, saved and read after a fresh start (run 20261226T141248Z (followup-5)). Focus only, wrong Specialization, cancelled level-up, scatter, off-hand and a free reload inside a full attack are separate cases (run 20261226T182655Z, launch 02 (followup-6), and 140229Z).
- **R1-F9** — `fixed` — commits: `5ddf5e2813`
  Musket and longbow, near and far, studied and unstudied: measured attack and damage differences, one 2d6 strike packet, one mark used once, nothing on the next shot (run 20261226T183435Z (followup-6)).
- **R1-F10** — `fixed` — commits: `5ddf5e2813`
  The full roster of twelve, both lists compared at levels 2 to 12, first and later picks, refused duplicates, other archetypes, a converted shot after a save and load (run 20261226T183435Z (followup-6)); absent provider in the alone session (run 20261226T141248Z (followup-5)).
- **R1-F11** — `fixed` — commits: `5ddf5e2813`
  The dice are fixed in advance and the expected amount is computed from them, not from the packet: 19 on the dice, +10, 29 force, ring 12 on its own, plus zero and negative bonus, resistance, immunity, critical, holy half, splash, lent pistol, Dead Shot and explosion; detail, summary and hit points must agree. English run 20261226T141248Z (followup-5), Chinese run 20261226T182655Z, launches 01 and 03 (followup-6), and the released behaviour run 20261226T164736Z (v0.0.218).
- **R1-F12** — `fixed` — commits: `136ccf3ba6`, `5ddf5e2813`, `dd2dd32eb3`
  Nine combinations of the two formats and a renamed group on the item card as drawn, the feat list and the character sheet, English and Chinese; exactly one label; blunderbuss in the bonus matrix (run 20261226T183435Z, launch 02 (followup-6)). An earlier card pass read text outside the card and is withdrawn; dd2dd32eb reads only the card and requires the weapon's name on it.
- **R1-F13** — `fixed` — commits: `5ddf5e2813`
  Stored handguns are sampled every frame on the world model and the inventory character through the first refresh, in each of the four sets, after switching, reopening and loading; a missing expected model fails (run 20261226T141248Z (followup-5)).
- **R1-F14** — `fixed` — commits: `5ddf5e2813`, `b38f7cca85`
  The line states require the turn, click, order, target and end of the fight, and include a real manual reload, a click followed by Stop, a completed shot, and a legitimate line, standing and walking (run 20261226T182655Z, launches 01 and 03 (followup-6)). The reporter's own trigger is unknown; the handoff says so.
- **R1-F15** — `fixed` — commits: `74ef374364`
  evidence/v217-firearm-followup/runs/ holds one sanitized record for each native run, failed ones included: package, mod and harness hashes, verdicts and failures, measurements of the decisive runs, and restoration checks.
- **R1-F16** — `fixed` — commits: `74ef374364`
  Counts, roster and limits corrected; native, offline and unverified results are separated; the unsent reporter reply is included.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-v217-firearm-followup-20261226012448-27bf --gate focused -- -Filter . | yes | pass | 80.0 s | On the candidate: production compilation and every test the filter '.' selects, 3527 of 3531 registered, 0 failures, 1 not applicable to this machine. Not native qualification. |
| scripts/Build-Local.ps1 -DevelopmentPurpose followup-6 (dd2dd32eb) | no | pass | about 7 min | Development package 62603f33bdeb..., DLL 25d32aa3185b..., strict package validation, 174 domain tests. No product file changed after it. Never a release. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-candidate (run 20261226T213630Z) | yes | pass | 383 s | followup-6. 17 ring cases by actual target saves (18/19/22/23, Intelligence option, suppression, splash, toggles and lending after infusion), then infusion, save, fresh process, three shots at the stored DC 29. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-baseline (run 20261226T214317Z) | yes | pass | 147 s | v0.0.218 package. The session records and passes; it shows the fault: thrown bomb 19/23/20, ordnance 18/22/19. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-providers-candidate (run 20261226T215021Z) | yes | pass | 432 s | followup-6 with six optional mods: the same 17 cases, and the ordnance formula regression. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-toxicant-candidate (run 20261226T214607Z) | yes | pass | 232 s | Local trial merge 12c6d3daf193 (dd2dd32eb + released v0.0.219), not pushed: the same 17 cases for a character with the combined Toxicant / Gun Chemist archetype. The toxin DC itself was not measured. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-lines-candidate (run 20261226T182655Z) | yes | pass | 442 s | followup-6: line states, Point-Blank Master, Chinese formula lines. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-providers-candidate (run 20261226T183435Z) | yes | pass | 585 s | followup-6: Ranged Study, Extra Discovery, cards and labels, Snap Shot with the providers. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-snap-bounds-candidate (run 20261226T155632Z) | yes | pass | 384 s | followup-5; the Snap Shot source is identical in followup-6. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-reactions, turn-based and alone (run 20261226T140229Z, 140909Z, 141248Z) | yes | pass | 371 + 192 + 978 s | followup-5: real-time and turn-based reactions, the build without optional mods with a save and a fresh load. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-regression and Deadeye (run 20261226T162117Z, 163914Z) | yes | pass | 1054 + 483 s | followup-5: bomb gear, belt, Ranged Spellstrike, groups, grips, Deadeye. |
| Failed native runs of the day, all recorded | no | fail | see records | Test-script failures are kept in evidence/v217-firearm-followup/runs and named in the handoff, among them six ring sessions (missing daily resource, unsettled clock, unsilenced room), the line states of 160315Z, the cards of 161052Z, and laptop run 51955673258. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
