# Tabletop follow-up Sprint 6: integrated qualification (VER-03)

Scope: VER-03 from the [remediation register](../planning/GUNSLINGER-REMEDIATION-STATUS.md) and Sprint 6
of the November 28 Tabletop Remaining Work Mission. This record qualifies the release players
received, v0.0.203, against a risk-selected matrix. The matrix, its thresholds and its
omissions were committed before any result in this record was produced (see
[Pre-registration](#pre-registration)).

## 1. Starting point: the published release

The published assets were downloaded from GitHub and measured offline
(`Measure-ReleaseIdentity.ps1` in the lab;
[release-identity.json](evidence/tabletop-followup-s6/release-identity.json)).

| | v0.0.203 (candidate) | v0.0.202 (prior stable, comparison) |
|---|---|---|
| Tag → commit | `v0.0.203` → `a2f332b9e11af7ae9b951cf4cf11ac13a15be31d` (merge of release PR #263) | `v0.0.202` → `865000868bb76ccd6275e271b05988524db596e9` |
| Asset | `KingmakerGunslinger-0.0.203-tabletop-followup-s5.zip` | `KingmakerGunslinger-0.0.202-turn-undead-ui.zip` |
| ZIP SHA-256 (measured = `SHA256SUMS.txt` = release manifest) | `159de9a0152828db0dfbf0b8adbba410116afa927e982b4df674c6d1ba4372bd` | `22fde7c0fc8ba4fc7c152634c4f006935b06c28092453a9c846ec77b2d947a34` |
| Packaged DLL SHA-256 (measured = manifest) | `5a393c764300a6100f36ef09b4224817435355c2dd24dc87f78449616176d32d` | `b63d3e9efe8835fc866f21a6fddc6e88ea2616c894e7a362e8e00d7e7e86980a` |
| DLL MVID / embedded source stamp | `36e3b5f3-3125-478b-8169-4ddba686b227` / `a2f332b9e` | `47542fab-4525-4b47-9ee7-6e5a1782b825` / `865000868` |
| `Info.json` version | 0.0.203 | 0.0.202 |

- **The accepted Sprint 5 source is in the release:** the tag commit's first parent is the #262
  merge `56e71652b`, whose second parent is the owner-accepted head `7dcdf720e` (same tree), and
  the release seal `tools/validate_tabletop_followup_s5_release203.py` pins the 16 product paths
  to the verified composition `3ad1bf465`.
- **Later master commits:** at the start of Sprint 6 master was the tag commit itself. Any later
  documentation-only master commit is listed separately in [section 7.10](#710-final-results), not as
  release content.
- **Admission of public bytes:** both identities are added to `scripts/historical-release-records.json`,
  so the guarded loader-compat runner admits these exact ZIPs through its supported
  `-HistoricalReleaseControl` route (package hash, tag commit, DLL hash, MVID and source stamp
  all checked before staging). No development package is needed for any scenario below: the
  instrumentation lives in the test-only harness, which runs unchanged against either release.
- **Carried forward:** the owner's Sprint 5 decisions of 2026-12-05 (Salamander trail and fold
  accepted with the documented clipping; Viper and Constrictor rigs, chest-wing presentation and
  crowd hover retained; Babau gain 1.6 accepted). Nothing here reopens them.

## 2. What changed since v0.0.198

Product source outside the runtime test runner, per release (`git diff` on product paths):

| Release | Product change | Risk it carries |
|---|---|---|
| v0.0.199 (#230) | Turn Undead feat and channel actions; two icons; 11 appended blueprints; feature-module settings store and UI | Startup, settings persistence across restarts, Call of the Wild channel submenus |
| v0.0.200 (#244, #239) | Turn Undead acquired-channel providers; settings-store newer-schema refusal (POL-03); Favored Class revelation level | Provider interaction (Call of the Wild, other mods), settings file handling |
| v0.0.201 (#253) | Six buff icons; Kyton, Lillend and Bearded Devil model refinements | Summon presentation, asset loading |
| v0.0.202 (#256) | Turn Undead titles, tooltips and cast-name suppression | Text only |
| v0.0.203 (#262) | Salamander trailing coil and fold (per-instance, per-frame presentation); Babau albedo gain (once, at asset load) | Per-frame cost, object lifetime across summon/despawn, presentation re-attachment after a load |

Turn Undead, the S4 models and the S4 icons were qualified natively on their own development
builds in their sprints, and v0.0.202's text change on its own guarded sessions. The new risk
that no earlier sprint measured is v0.0.203's per-instance, per-frame Salamander presentation:
its cost, its cleanup across repeated summons, and its behaviour across a save and a fresh load.
That is where most new validation goes.

## 3. Matrix

Every native scenario runs in a disposable copy of the lab game (`game-copies/loader-compat`,
Kingmaker 2.1.7b) through `Invoke-LoaderCompatSession.ps1`, with the published ZIP admitted by
`-HistoricalReleaseControl` and the Sprint 6 harness built from this branch. Each session is
one guarded transaction whose completion verifies the owner's saves, the owner's installation and
the registry key unchanged. Three isolated copies are used (performance; lifecycle; release smoke,
which saves a module setting) and each is removed only after its sessions verified restoration.

| ID | Scenario | Regression it could detect | Fixture | Loader / providers | Bytes | Comparison | Observable | Pass threshold | Why selected |
|---|---|---|---|---|---|---|---|---|---|
| Q1 | Published release identity | A wrong, corrupt or unsealed public asset | Offline | — | Public v0.0.203 and v0.0.202 ZIPs | Release manifest and `SHA256SUMS.txt` | ZIP and DLL hashes, MVID, stamp, tag commit, #262 ancestry | Every identity equal; accepted head an ancestor | The owner's prerequisite for qualification |
| Q2 | Release smoke: existing `alone.json` | Startup, module settings across real restarts, firearm state through save and fresh-process load, the product's own creation, level-up, reload, full-attack and public summon-route scenarios | Main menu and `KMCS_AFTER_NORMAL_012_MODONLY` | UMM 0.31.1 (pinned floor), product alone | Public v0.0.203 | Public v0.0.202, run only if v0.0.203 fails a launch (to classify the failure as pre-existing or new) | Every launch's harness and product verdicts | Every launch PASS | Reuses the pinned candidate-alone session on the bytes players received; covers the v0.0.199–v0.0.200 settings-store and startup changes |
| Q3 | Summon lifecycle through save and fresh-process load: `tabletop-s6-life.json` | Lost summoner record or lifetime on load; presentation that fails to re-attach after a load; early, late or missing expiry; product cleanup that removes an independent unit or effect; leaked Salamander view resources | `KMCS_AFTER_NORMAL_012_MODONLY` (one-member party) | UMM 0.31.1, product alone | Public v0.0.203 | Public v0.0.202 (same session) | Probe readbacks: summoner, `SummonedUnitBuff` remaining, product components, removal time, independent Salamander and buff, product-owned Salamander meshes | No probe problem: summoner kept; lifetime kept; Salamander presentation attached before the save and after the load; each removal within [end − 1 s, end + 15 s] of its native lifetime end; the Babau present at the Salamander's expiry; the unsummoned same-blueprint Salamander, its presentation and the main character's buff present after both expiries; exactly one product Salamander mesh (the survivor's) after both | The cumulative change touching persistence is the Salamander presentation re-attaching on load; Salamander and Babau are both v0.0.203 creatures |
| Q4 | Q3 beside providers: `tabletop-s6-life-stack.json` | A provider, or the owner's UMM 0.33.0 loader profile, breaking the summon lifecycle or its presentation | As Q3 | **UMM 0.33.0 (owner profile, Harmony 2.3.6)** with Call of the Wild 1.14.4c-2.1, CraftMagicItems 2.1.0, KingmakerBugfixes 1.3.3, RacesUnleashed 1.0.11 (the reporter-shaped stack this lab pins in `spear-bootstrap-reporter-stack.json`) | Public v0.0.203 | Q3 (floor loader, product alone) | As Q3 | As Q3, plus every provider active and loaded without error | Pairs the floor loader (0.31.1) with the owner's UMM 0.33.0 profile and adds the providers that touch summons (CotW summon spells, RacesUnleashed summon rows, Bugfixes rules). UMM 0.33.4, the newest stable release, has only a static audit ([loader compatibility](UMM-LOADER-COMPATIBILITY.md)); it was not run |
| Q5 | Presentation cost, moving group: `tabletop-s6-cost.json` route | A per-frame cost or command delay added by the Salamander trail | `KMCS_AFTER_NORMAL_012_MODONLY` | UMM 0.31.1, product alone | Public v0.0.203 | Public v0.0.202 (prior stable), same harness bytes | Per frame: unscaled frame time while eight Salamanders stand (idle) and move as a group (moving), fixed camera, caps lifted; per unit per leg: first motion after the command | See [thresholds](#4-performance-thresholds) | The new per-frame presentation work |
| Q6 | Presentation cost, accumulation: `tabletop-s6-cost.json` cycles | Objects or memory that accumulate across repeated summon and despawn | As Q5 | As Q5 | Public v0.0.203 | Public v0.0.202 | Census before the first cycle and after each of ten despawns: units, product-owned Salamander objects, GameObject, Mesh, Material, Texture2D and AnimationClip counts, product components, managed heap | See [thresholds](#4-performance-thresholds) | Per-instance owned meshes, textures, materials and animation sets |
| Q7 | Complete domain suite and complete harness compilation | A regression any registered test catches; a harness that does not compile against the game references | Offline | — | The final composition of both Sprint 6 PRs | v0.0.203 suite (3,299/3,299) | Test results; compiler exit and DLL hash | Every registered test passes; the harness compiles | The owner's required combined verification |
| Q8 | Lab restoration | A session that leaves the owner's saves, installation, registry or lab state changed | Every native session | — | — | — | Session summary fields; copy-removal receipts; no retained journal or lock | `transactionSucceeded`, `registryRestored`, `ownerSavesUnchanged`, `ownerInstallUnchanged` all true, nothing retained, each copy removed | Required for every guarded run |

**Creatures exercised natively:** the product Salamander (Q3–Q6) and Babau (Q3, Q4), plus the
summons `alone.json`'s own public summon-route scenario selects (Q2). **Broader roster from
source:** the complete domain suite (Q7) carries the registered-roster, publication and
presentation-policy tests for the summon catalog; that is source evidence, not native observation.

### Material omissions

| Omitted | Reason |
|---|---|
| Native runs of the whole summon roster | No roster-wide product change since v0.0.198. The creatures changed in Sprints 4 and 5 were observed natively in their sprints on their own development builds; the suite covers the roster from source. |
| Turn Undead native rerun | Turn Undead source is unchanged since v0.0.202, whose guarded sessions (PR #256) covered it with Call of the Wild; v0.0.203's seal pins 16 product paths, none in Turn Undead. |
| Firearm and deed routes beyond Q2 | No firearm or deed product source changed since v0.0.198. Q2 keeps the firearm save and reload and the paper-cartridge scenarios as a smoke. |
| UMM 0.32.4 | Between the floor (Q2, Q3, Q5, Q6) and the owner's UMM 0.33.0 profile (Q4). |
| The owner's full twelve-mod stack | The reporter-shaped four-mod stack is the pinned stack proven to load this fixture and summon in it; the twelve-mod stack has only main-menu censuses in this lab. The four providers it carries are the ones that touch summons. |
| Turn-based mode, gamepad | No cumulative change touches either route except Turn Undead's menus, qualified in their sprint. |
| Outdoor or bright fixtures for cost | Q5 and Q6 compare two builds under matched conditions; one fixture suffices for a relative cost. Absolute frame rates are reported, not judged. |
| Babau frame cost | The gain is applied once to the decoded albedo at asset load; no per-frame or per-instance work exists to measure. Q3 and Q4 read the Babau's product texture before and after a load. |
| The historical v0.0.198 public-package smoke | A separate delivery check recorded in the register; this release smoke (Q2) is a new check of v0.0.203 and does not stand in for it. |
| Live installation | Outside the owner's authorization. |

## 4. Performance thresholds

Fixed before any baseline run. Per launch, each timing metric is the mean of its three repeats.

- **Order:** baseline B (public v0.0.202, three fresh processes) → numeric thresholds committed →
  candidate C (public v0.0.203, three fresh processes) → baseline repeat B2 (public v0.0.202,
  three fresh processes), all in the same isolated copy, the same harness bytes and the same
  runtime settings.
- **Timing metrics:** moving-frame median and p95 (ms), idle-frame median (ms), first-motion
  median (ms) and first-motion median (frames).
- **Stable baseline:** for every timing metric, (max − min) / mean over B's three launches is at
  most 15%. Otherwise one more baseline session is run and both are pooled before thresholds are
  set.
- **Tolerance:** Δ = max(2 × (max − min of B's three launch values), floor), with floors 0.1 ms
  for frame times, 5 ms for first-motion time and 1 frame for first-motion frames (the timer and
  frame quanta).
- **Pass:** for every timing metric, mean(C) ≤ mean(B) + Δ.
- **Drift check:** if |mean(B2) − mean(B)| > Δ for any timing metric, the comparison is
  inconclusive and is repeated rather than judged.
- **Accumulation (Q6), per launch, cycles indexed 0–9 (cycle 0 is warm-up):**
  - product-owned Salamander objects (`KMG_SalamanderHuman_*`) are zero after every despawn, and
    units return to the count before the first cycle: exact, both builds;
  - growth from cycle 1 to cycle 9 of each counted object type is at most max(B growth) +
    max(2 × range of B growth, 10 objects);
  - growth of the managed heap over the same cycles is at most max(B growth) + max(2 × range of B
    growth, 1 MiB).

### Numeric thresholds (committed after the baseline, before the candidate)

Baseline B: public v0.0.202, session `20261205T154002Z-umm-0.31.1-s6-cost`, three fresh processes,
harness tree `a47b1d26c` ([cost-baseline-b.json](evidence/tabletop-followup-s6/cost-baseline-b.json),
[cost-thresholds.json](evidence/tabletop-followup-s6/cost-thresholds.json), computed by
[analyze_s6.py](evidence/tabletop-followup-s6/analyze_s6.py)). Every timing metric met the 15% stability
rule, so no extra baseline session was needed.

| Timing metric | Baseline mean | Range over 3 launches | Δ | Candidate limit |
|---|---|---|---|---|
| Moving-frame median (ms) | 13.70 | 0.26 (1.9%) | 0.53 | **14.23** |
| Moving-frame p95 (ms) | 15.96 | 0.31 (1.9%) | 0.62 | **16.58** |
| Idle-frame median (ms) | 13.28 | 1.49 (11.2%) | 2.99 | **16.27** |
| First-motion median (ms) | 134.44 | 14.19 (10.6%) | 28.38 | **162.82** |
| First-motion median (frames) | 9.67 | 1.00 (10.3%) | 2.00 | **11.67** |

| Accumulation, growth cycle 1 → 9 | Baseline (3 launches) | Candidate limit |
|---|---|---|
| GameObject | -1692, -1692, -1723 | **62** |
| Mesh | 107, 108, 100 | **124** |
| Material | 156, 155, 156 | **166** |
| Texture2D | 0, 0, 0 | **10** |
| AnimationClip | 0, 0, 0 | **10** |
| managed | 4829184, 5677056, 5459968 | **7372800** |

The baseline build itself grows by about 20 materials, 13 meshes and 0.6 MB of managed heap per
cycle while product-owned Salamander objects stay at zero; the limits are relative to that.

**Amendment, before any candidate result:** the exact unit rule ("units return to the count before
the first cycle") could not hold on the baseline either. The count before the first cycle (13)
included the route's eight Salamanders, already marked destroyed but not yet removed from the
engine's unit list; it fell to 4 over the first three cycles and stayed there. The rule is
re-expressed as: no cycle leaves a surviving unit (the count never rises from one cycle to the next)
and the final count equals the baseline's (4).

**Second amendment, before any candidate result:** applied literally, the growth formula gives
GameObject a negative limit (−1630), because the baseline's GameObject count falls across cycles
(native pools releasing objects); the candidate would have had to shrink too. The base of each
growth limit is max(B growth, 0), so a shrinking baseline does not oblige the candidate to shrink.

**Attempts recorded, not used:** the first baseline attempt, session
`20261205T153039Z-umm-0.31.1-s6-cost` on harness tree `1fd5f7637`, passed every route but failed
every cycle step on a harness defect: the game's JSON defaults serialize a dictionary as an array, so
`JObject.FromObject` refused the census
([cost-baseline-attempt-1.json](evidence/tabletop-followup-s6/cost-baseline-attempt-1.json)). The census was fixed (commit
`107d87198`) and the whole baseline rerun on the fixed harness, so that B, C and B2 share harness
bytes. That attempt's frames were faster (moving median about 9.3 ms against 13.7 ms in B): the
machine's state differs between sessions, which is what the B2 drift check is for. A peer session's
one-minute offline build (15:57:00–15:57:52 UTC) fell inside B's second-launch cycle census
(15:52–15:58), not inside any timed route window.

## 5. Procedure and attribution

- **Harness:** `tools/LoaderCompatHarness/TabletopS6Probes.cs` (`kmgS6Lifecycle`,
  `kmgS6PresentationCost`) with game-free rules in `TabletopS6Measures.cs` (domain tests
  `tabletop-s6-measures.*`). The probes cast the product's published SM V summons as native
  `UnitUseAbility` commands, save through `Game.SaveGame`, and let native lifetimes expire. Their
  disclosed conveniences: caster levels set for the cast only (6 and 20 for the lifecycle, 20
  and 2 for cost), summon brains off for commanded motion, units woken, a fixed camera, frame
  caps lifted during measurement and restored.
- **Attribution:** every native observation names its session id, the admitted ZIP and DLL, the
  loader profile and the harness DLL hash. Observations on v0.0.203 bytes are not reused for
  v0.0.202 or the reverse; Sprint 4 and 5 observations keep their original development-build
  attribution.
- **Shared lab:** runs happen only in windows agreed with the peer session that shares the lab.

## 6. First-round results (Q3–Q6 superseded by section 7)

> **Status:** an independent read-only review of this record found defects in the first round's
> evidence for Q3–Q6 (section 7.1). Its Q3–Q6 verdicts are **withdrawn** and are re-established by the
> second round in section 7. Q1, Q2 and Q8 are unaffected and stand. The tables below are kept as the
> record of what ran; the corrections the review found in their wording are applied in place.

Results were written after every run below finished. Sections 1–5 are unchanged, apart from the numeric
thresholds and two amendments committed before the performance candidate ran (section 4).

### 6.1 Sessions and the bytes behind each observation

Every session ran under `Invoke-LoaderCompatSession.ps1` in an isolated copy of the lab game, from a clean
worktree at the branch commit its receipt names (`source`): `c53b4a40c` for `life-203` and `cost-b`,
`107d87198` for `cost-b-h2`, and `646781825` for the other six. The runner script and the harness bytes
are recorded per session in the receipts. The admitted ZIPs were the
checksum-verified public assets in section 1: v0.0.203 `159de9a0…` (DLL `5a393c76…`, MVID
`36e3b5f3-…`) and v0.0.202 `22fde7c0…` (DLL `b63d3e9e…`, MVID `47542fab-…`). Each admission was recorded by the
runner as `historical-release` with the tag commit, package hash, DLL hash and MVID. Harness DLL
`56678800fb87…` is built from harness tree `a47b1d26c`; `78f9aabcf1c4…` is built from tree `1fd5f7637`, before the
census fix, and only the first lifecycle run and the failed first cost attempt used it.

| Label | Session | Bytes | Loader | Harness | Verdict | Duration | Restoration |
|---|---|---|---|---|---|---|---|
| cost-b | `20261205T153039Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `78f9aabcf1c4…` | FAIL (scenario; harness defect) | 494 s | verified |
| cost-b-h2 | `20261205T154002Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `56678800fb87…` | PASS | 1684 s | verified |
| cost-c | `20261205T161024Z-umm-0.31.1-s6-cost` | v0.0.203 | umm-0.31.1 | `56678800fb87…` | PASS | 1680 s | verified |
| cost-b2 | `20261205T163826Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `56678800fb87…` | PASS | 1750 s | verified |
| life-203 | `20261205T152431Z-umm-0.31.1-s6-life` | v0.0.203 | umm-0.31.1 | `78f9aabcf1c4…` | PASS | 299 s | verified |
| life-202 | `20261205T170802Z-umm-0.31.1-s6-life` | v0.0.202 | umm-0.31.1 | `56678800fb87…` | PASS | 325 s | verified |
| life-203-h2 | `20261205T171329Z-umm-0.31.1-s6-life` | v0.0.203 | umm-0.31.1 | `56678800fb87…` | PASS | 316 s | verified |
| life-stack-203 | `20261205T171845Z-owner-0.33.0-s6-life-stack` | v0.0.203 | owner-0.33.0 | `56678800fb87…` | PASS | 391 s | verified |
| smoke-203 | `20261205T172600Z-umm-0.31.1-alone` | v0.0.203 | umm-0.31.1 | `56678800fb87…` | PASS | 898 s | verified |

"Restoration verified" means the session summary recorded `transactionSucceeded`, `registryRestored`,
`ownerSavesUnchanged` and `ownerInstallUnchanged`, with nothing retained
([session-receipts.json](evidence/tabletop-followup-s6/session-receipts.json)). After the last session the three
isolated copies were removed by their cleanup receipts. Each receipt names the sessions run on its copy and
re-checks their summaries ([copy-removal.json](evidence/tabletop-followup-s6/copy-removal.json), 17:41–17:42 UTC).
No lab lock, journal or Kingmaker process remained. Sessions ran only in windows agreed with the two peer
sessions sharing the lab, and a peer held its builds while the timed sessions (cost-b-h2, cost-c, cost-b2) ran.

**Later master commits:** none. `origin/master` was still the tag commit `a2f332b9e` when the runs finished.

### 6.2 Results matrix

| ID | Result | Evidence |
|---|---|---|
| Q1 | **Pass.** Every identity in section 1 matched; the accepted head `7dcdf720e` is an ancestor of `v0.0.203`. | [release-identity.json](evidence/tabletop-followup-s6/release-identity.json) |
| Q2 | **Pass, 11 of 11 launches** on public v0.0.203 under UMM 0.31.1: startup and module disable, the module setting kept across a real restart, firearm save and fresh-process reload, mod-load smoke, settings observation, Gunslinger creation and level-up commits, paper-cartridge reload and full attack, and the public summon routes. The last launch cast Astral Deva, Dretch, Hound Archon, Lantern Archon, Lemure and Trumpet Archon natively and found all 30 chartered public routes. No v0.0.202 run was needed, since no v0.0.203 launch failed. | `smoke-203` in [lifecycle-and-smoke.json](evidence/tabletop-followup-s6/lifecycle-and-smoke.json) |
| Q3 | **Withdrawn (section 7).** The probe reported pass on both builds (table below), but it could also have passed a reset lifetime, a dead control or an inert attachment. | `life-203-h2`, `life-202` |
| Q4 | **Withdrawn (section 7)**, for the same reason as Q3. The probe reported pass under UMM 0.33.0 (Harmony 2.3.6) beside Call of the Wild 1.14.4c-2.1, CraftMagicItems 2.1.0, KingmakerBugfixes 1.3.3 and RacesUnleashed 1.0.11. UMM loaded 6 of 6 mods, the `expectMods` step passed, and the harness recorded no mod load error. Disclosed: KingmakerBugfixes' own JSON logger printed three "LibraryObject does not exist … QuestWithSaveDescription" lines while the game read save headers; no product message accompanied them. | `life-stack-203` |
| Q5 | **Withdrawn (section 7).** Every timing metric was inside its limit, but the third baseline-repeat launch ran at 1920×1080 while every other launch ran at 1920×1200, so the drift check was not matched and the result is not conclusive. | [cost-judgement.json](evidence/tabletop-followup-s6/cost-judgement.json) |
| Q6 | **Withdrawn (section 7).** At caster level 2 the first of each cycle's three Salamanders had already expired when movement was commanded, and the second had about 4 s left, so the declared workload did not run. The name census also could not see unprefixed owned objects. | as Q5 |
| Q7 | **Pass on the merged composition `112d2b061`:** complete domain suite 3,302 / 3,302, 0 failures (157.8 s). The repository wrapper refuses as expected: the version-keyed v0.0.203 release seal allows only version files after its release base, and this branch adds session files and release records under `scripts/`. Sprint 5 recorded the same refusal for its v0.0.202 seal. The next version-bump PR updates the seal. The complete harness compiled against the game references with the strict receipt (`56678800…`, tree `a47b1d26c`). The suite is rerun on the final composition of both PRs and recorded in the owner packet. | precheck log in the lab |
| Q8 | **Pass** for all nine sessions, including the failed first cost attempt; all three copies were removed. | 6.1 |

### 6.3 Summon lifecycle (Q3, Q4)

Each row is one guarded session of two fresh processes. The first casts and saves; the second loads that save
(`Manual_1_tts6life.zks`) and waits for both native expiries. Lifetimes are the `SummonedUnitBuff` time
remaining, read by the probe.

| Run | Session | Bytes, loader | Lifetime before save: Salamander / Babau | At load | Summoner | Salamander presentation after load | Babau texture | Salamander removed after its end | Babau removed after its end | Babau present at Salamander expiry | Independent Salamander / main's buff after both | Product Salamander views after both | Probe problems, cleanup failures |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Q3 comparison | `20261205T170802Z-umm-0.31.1-s6-life` | v0.0.202, umm-0.31.1 | 27.96 / 118.0 s | 26.27 / 116.31 s | kept | yes (`SalamanderHumanVisualAttachment` and a per-view paint texture) | `KMG_babau_Albedo` | +6.00 s | +1.81 s | yes | yes / yes | 1 | none |
| Q3 candidate | `20261205T171329Z-umm-0.31.1-s6-life` | v0.0.203, umm-0.31.1 | 27.89 / 117.99 s | 26.07 / 116.18 s | kept | yes (`SalamanderHumanVisualAttachment` and a per-view paint texture) | `KMG_babau_Albedo` | +6.06 s | +1.80 s | yes | yes / yes | 1 | none |
| Q4 | `20261205T171845Z-owner-0.33.0-s6-life-stack` | v0.0.203, owner-0.33.0 | 27.95 / 117.99 s | 26.07 / 116.11 s | kept | yes (`SalamanderHumanVisualAttachment` and a per-view paint texture) | `KMG_babau_Albedo` | +6.01 s | +1.81 s | yes | yes / yes | 1 | none |
| Q3 candidate, first run | `20261205T152431Z-umm-0.31.1-s6-life` | v0.0.203, umm-0.31.1 | 27.97 / 118.0 s | 26.18 / 116.2 s | kept | yes (`SalamanderHumanVisualAttachment` and a per-view paint texture) | `KMG_babau_Albedo` | +6.01 s | +1.81 s | yes | yes / yes | 1 | none |

The about 6 s from the Salamander's lifetime end to its removal, and the 1.8 s for the Babau, are the same on
both builds and both loaders. Every removal falls inside the pre-registered window [end − 1 s, end + 15 s].
The independent, unsummoned same-blueprint Salamander kept its own presentation through both expiries. The
one product Salamander view left afterwards is the survivor's: product cleanup removed neither the
independent unit nor the main character's independent buff. **Creatures exercised natively in this round:**
Salamander (Q3–Q6) and Babau (Q3, Q4: lifecycle and texture only), plus the six Q2 summons above.

### 6.4 Presentation cost (Q5, Q6)

Each figure is the mean over three fresh processes, with the same harness bytes, fixture, camera, route,
eight-Salamander group and runtime settings on every launch. B is v0.0.202 at 15:40 UTC, C is v0.0.203 at
16:10 and B2 is v0.0.202 again at 16:38.

| Timing metric | B (v0.0.202) | **C (v0.0.203)** | B2 (v0.0.202 repeat) | Limit | Verdict |
|---|---|---|---|---|---|
| Moving-frame median (ms) | 13.70 | **13.84** | 13.49 | 14.23 | pass |
| Moving-frame p95 (ms) | 15.96 | **15.66** | 15.56 | 16.58 | pass |
| Idle-frame median (ms) | 13.28 | **13.56** | 13.47 | 16.27 | pass |
| First-motion median (ms) | 134.44 | **132.51** | 134.84 | 162.82 | pass |
| First-motion median (frames) | 9.67 | **9.33** | 9.44 | 11.67 | pass |

Frame rate over the route windows: B 72.3–73.8 fps, C 72.0–72.6, B2 73.1–75.9 (reported, not judged).

| Growth, census after cycle 1 → after cycle 9 (per launch) | B | **C** | B2 | Limit | Verdict |
|---|---|---|---|---|---|
| GameObject | -1692, -1692, -1723 | **-1721, -1692, -1692** | -1723, -1725, -1721 | 62 | pass |
| Mesh | 107, 108, 100 | **100, 108, 108** | 100, 100, 100 | 124 | pass |
| Material | 156, 155, 156 | **157, 159, 156** | 157, 155, 157 | 166 | pass |
| Texture2D | 0, 0, 0 | **0, 0, 0** | 0, 0, 0 | 10 | pass |
| AnimationClip | 0, 0, 0 | **0, 0, 0** | 0, 0, 0 | 10 | pass |
| managed (MiB) | 4.61, 5.41, 5.21 | **5.34, 5.62, 6.26** | 4.43, 5.08, 5.12 | 7.03 | pass |

**Reading the accumulation figures:** both builds grow at the same engine-side rate, about 20 materials,
12–14 meshes and 0.5–0.9 MiB of managed heap per three-summon cycle, while product-owned Salamander objects
return to zero after every despawn. The candidate's managed-heap growth was inside its limit. Its launches
grew 5.34–6.26 MiB against 4.43–5.41 MiB for the baseline launches over eight intervals, so the lowest
candidate launch was below one baseline launch. The candidate mean was about 0.76 MiB above the combined
baseline mean. This is measured process growth: `GC.GetTotalMemory(true)` also counts the probe's own
retained records, so the census cannot attribute it to the engine or the product. Section 7 re-measures it
under the corrected workload.

### 6.5 Outcome

Superseded for Q3–Q6 by section 7. Q1, Q2 and Q8 stand as recorded above.

## 7. Second round (registered before any second-round run)

### 7.1 What the review found

The independent read-only review (Codex, on PR #264 at `41bc81aa9`) reported the following; each was
checked against the retained evidence and confirmed. A second read-only review of the first second-round
harness (`8dbb77941`), before any run, found further gaps; they are folded into 7.2:

- a cast's execution process could outlive its command;
- normal native teardown could be read as a leak;
- the analyzer could discard a recorded failure or accept a reused baseline;
- a stopped trail driver could pass;
- the movement window was tight against the first summon's lifetime;
- removal timing was not judged;
- the moving window included the command start delay;
- a permanent lifetime or a same-end replacement buff could pass.

1. **Unmatched drift check (Q5).** B2's third launch recorded 1920×1080 at the route's start and end;
   every other launch recorded 1920×1200. The analyzer did not compare display settings.
2. **Cycle workload not met (Q6).** At caster level 2 a summon lasts 12 s and each of the three casts
   takes about 6 s. In all 90 judged cycles the first summon's lifetime was already null when movement
   was commanded, and the second had about 3.9 s left. The out-and-back checked neither command success
   nor displacement. The name census could not see unprefixed owned objects, such as the tail bones, if
   cleanup detached them. The net unit count could hide an extra survivor.
3. **Weak lifecycle assertions (Q3, Q4).**
   - The expiry window was judged against the lifetime read after the load, so a reset timer could pass.
   - The independent unit could be dead and still count as present.
   - A replacement buff of the same blueprint would satisfy the buff check.
   - An inert component satisfied "attached".
   - A distinct-name mesh count accepted the wrong view's mesh.
4. **Route gating (Q5).**
   - A formation timeout did not fail the run.
   - A failed command was accepted.
   - Any 5 cm displacement counted as first motion, including a push from a neighbour.
   - Arrival error was not gated.
   - The first sample of each window carried the harness's own preceding work.
5. **Abort-path ownership.** On release the suspended script was not disposed and an in-flight cast was not
   cancelled. Reload took ownership of the summons only at the end, and `DestroyOwned` dropped unsettled
   units from cleanup. No run aborted, and every transaction restored the lab, but the gap is real.
6. **Analyzer.**
   - Incomplete launch sets still judged pass.
   - Drift failure produced `pass: true, conclusive: false` rather than a single outcome.
   - The stability flag and the pooling rule were not enforced.
   - Two tested helpers were unused by the probes.
7. **Attribution.** Section 6.1 named one runner checkout for every session (corrected in place above).

### 7.2 Changes for the second round

All of these are committed with this section, before any second-round session.

- **Lifecycle probe (`kmgS6Lifecycle`).**
  - Each participant's name carries the absolute end it had when the save was written: each summon's
    native lifetime end, and on the independent Salamander the end of the main character's independent
    buff.
  - After the load, each summon's lifetime end must equal the saved end within 0.1 s
    (`LifetimeContinuity`). Expiry is judged against the saved end in the same window [end − 1 s,
    end + 15 s].
  - The independent buff is identified by its saved end. The independent Salamander must be present, not
    dead and live.
  - "Live" means the product attachment's own `Live` contract: its owned mesh on the body renderer and its
    native actions unchanged. In addition, the renderer must be enabled and active, and the body mesh must
    be the one this view owns by name. `Live`, `Body` and the naming are the same in v0.0.202 and v0.0.203.
  - Both summons must stay gone after their expiries. The only product Salamander mesh left must be the
    survivor's, compared by object identity.
  - The participants are owned from identification, so an early exit releases them.
- **Cost probe (`kmgS6PresentationCost`), route.**
  - The formation must settle: every command accepted, finished without failing, and within the arrival
    bound.
  - Every leg's commands must be accepted and finish. Each unit must make progress toward its own target and
    arrive within 1.5 m. That bound is just over one 1.4 m slot spacing; the worst first-round leg was
    1.12 m. Each command's native result is recorded. See amendment 7.4 for why `Success` is not required.
  - First motion is the first frame with more than 5 cm of progress toward the unit's own target, so a
    sideways or backward push does not count.
  - Raw samples go into preallocated buffers during the timed windows and are summarized after the last
    one. The first frame of each idle window is discarded.
  - A leg's moving window opens at the first frame on which any unit has progressed toward its target and
    closes when every command has finished. The command start delay is first-motion latency, not
    moving-frame time.
  - All eight Salamanders must still be live at the end.
  - **On a build with the trail** (v0.0.203, identified by the trail's members), every Salamander's trail
    driver must still be running, must have run at least 30 gait frames during the timed route, must have
    been applied within the last five frames, and must have laid at least 3 m of trail. On v0.0.202, which
    has no trail, the gait-frame count is recorded only.
- **Cost probe, cycles.**
  - The three summons are cast at **caster level 6** (36 s) instead of 2. Each must hold at least 17 s of
    lifetime when its movement is commanded (`WorkloadVerdict`), more than the two 8 s leg allowances.
  - Every summon must accept the out-and-back, progress at least 1.5 m out, and return within the arrival
    bound.
  - As soon as the presentation settles, before any movement, the probe captures the exact units, each
    one's native lifetime end, and every object that must not outlive them. Those objects are each view's
    root GameObject and the attachment's own resource set as the product enumerates it for cleanup
    (`CaptureOwnedResources`, present in both builds; per-instance product resources only, no borrowed
    native assets).
  - Each removal is judged against that unit's own end, in the lifecycle window [end − 1 s, end + 15 s].
  - After removal the probe waits up to 10 s for native view teardown (the fade runs in scaled time). After
    that wait, none of the captured objects or units may survive. Any survivor is listed by type and name.
  - The step timeout rises from 600 s to 900 s.
- **Casts and release on abort.**
  - Every summon a cast produces is owned from its rule event, and one cast must produce exactly one.
  - On a timeout, an exception, disposal or release, a cast's native work stops exactly: an unfinished command
    is interrupted, and an unended execution process (which outlives its command) is detached, before the
    ability loan returns.
  - The suspended script is disposed, and unsettled units stay owned.
- **Lifetimes.** A permanent (`TimeSpan.MaxValue`) or already expired lifetime counts as no lifetime.
  Continuity across the save is compared in ticks. The independent buff must be the same instance found at
  load, with its saved end, through both expiries.
- **Analyzer** ([analyze_s6.py](evidence/tabletop-followup-s6/analyze_s6.py); the first round's is kept as
  `analyze_s6_round1.py`).
  - It requires exactly three launches per set, three repeats of two legs, and ten complete cycles.
  - Display settings (screen size, full screen, quality) must be identical at each route's start and end
    and across every launch of B, C and B2.
  - It enforces the stability rule, pooling a second baseline session when B is unstable.
  - It refuses a repeat without idle, moving or all sixteen first-motion samples.
  - Thresholds refuse a baseline with a recorded probe failure or a failed exact rule, and record the
    baseline's harness run ids. The judge requires B to be that baseline, and every launch of B, C and B2 to
    be distinct.
  - It emits one outcome:
    - `invalid`: incomplete or unmatched evidence; nothing is judged.
    - `baseline-failure`: a probe recorded a failure on B or B2 only. It is diagnosed, never rerun as
      incomplete evidence.
    - `fail`: a probe recorded a failure on C, an exact rule failed, or a limit was exceeded with drift
      within Δ.
    - `inconclusive`: drift beyond Δ. The comparison is repeated.
    - `pass`.
  - The exact per-cycle rules (no owned object or unit survives; product-owned names at zero) replace the
    first round's unit-count rule.
- **Domain tests:** `tabletop-s6-measures.*` now cover every pure rule the probes call (progress toward a
  target, lifetime continuity, name encoding, workload, nearest-rank summary, expiry window, owned kinds).

### 7.3 Second-round procedure

All sessions use one harness build from this commit's harness tree, each in a fresh isolated copy, with
the same checksum-verified public ZIPs and admission as section 6.

1. Lifecycle, untimed: `tabletop-s6-life.json` on v0.0.202 and on v0.0.203 (UMM 0.31.1), then
   `tabletop-s6-life-stack.json` on v0.0.203 (UMM 0.33.0 with the four providers).
2. Cost: baseline B on v0.0.202 (three fresh processes). Numeric thresholds are computed by the analyzer
   and committed before the candidate. If B is unstable, one more baseline session is run and pooled
   first.
3. Candidate C on v0.0.203, then baseline repeat B2 on v0.0.202, in the same copy with the same harness
   bytes.
4. A set with mismatched display settings is `invalid` and is rerun; it is not judged. An `inconclusive`
   comparison is repeated.

The pass thresholds in section 4 are unchanged, except that the exact per-cycle identity rules above
replace the unit-count rule. The first round's numeric thresholds are not reused: the cycle workload
changed.

### 7.4 Amendment after the first second-round baseline attempt (before any candidate)

The first baseline attempt on harness `c953ea2e6` was session `20261205T193407Z-umm-0.31.1-s6-cost`, on
public v0.0.202. It failed in every launch at formation setup.

- All eight formation commands were accepted and finished, and every unit stood within its slot's bound:
  the worst errors were 1.09, 1.07 and 1.10 m against 1.5 m.
- However, 4, 3 and 6 of the eight commands ended without the native `Success` result.

In a crowded group, a unit whose exact slot point is occupied by a neighbour ends its move without
`Success` even though it has arrived. This is native behaviour on the prior stable build, before any
product comparison. The pre-run review's `Success` requirement therefore cannot hold for group moves.

The rule is now: every command finishes, and arrival is judged by the 1.5 m bound. Each command's native
result is recorded per formation, leg and cycle. The lifecycle, the cycles' identity and expiry rules and the
analyzer are unchanged. The attempt is retained, and the baseline is rerun on the amended harness before
any candidate.

### 7.5 Amendment after the second baseline attempt (before any candidate)

The second baseline attempt on harness `163f38c89` was session `20261205T194308Z-umm-0.31.1-s6-cost`, on
public v0.0.202. Every probe procedure and exact rule passed in all three launches:

- every cycle summon held at least 21.7 s of lifetime when moved;
- no owned object or unit survived any despawn.

The analyzer nevertheless refused it as `invalid`: the launches rendered at 1920×1080, 1280×720 and
1920×1080. The cause is the host. It is used over Remote Desktop, the active display is the remote session's
adapter, and the game's full-screen resolution follows whatever size that session presents. In the first
round the same effect produced the 1920×1080 launch in B2.

The route now fixes the render resolution at **1280×720**, which every display observed here supports:

- it sets the resolution before the timed windows;
- it fails the run if the resolution does not take effect within 5 s;
- it records the resolution before and during the windows, and restores the prior resolution afterwards.

The analyzer's display rule then holds by construction. A launch that cannot apply the resolution fails
visibly, rather than being judged. Cycles, lifecycle and analyzer rules are unchanged. The attempt is
retained, and the baseline is rerun before any candidate.

### 7.6 Amendment after the third baseline attempt (before any candidate)

The third baseline attempt on harness `d947d5633` was session `20261205T204007Z-umm-0.31.1-s6-cost`, on
public v0.0.202.

- Launches 2 and 3 passed every rule at the fixed 1280×720.
- Launch 1 failed at formation setup. The player log shows a native `NullReferenceException` in
  `UnitMovementAgent.OnPathComplete` (`UnitMovementAgentBase.get_CombatMode`) during pathfinding, which
  left one unit 17.6 m from its slot while its command reported finished. Formation had settled in the
  other five launches of the last two attempts.

Formation is untimed setup. A unit still outside the arrival bound after its command finishes is therefore
sent to its slot again, up to three attempts in all, and each attempt is recorded. The timed legs are
unchanged and stay strict: a stranded unit there fails the launch. The attempt is retained, and the baseline
is rerun before any candidate.

### 7.7 Second-round numeric thresholds (committed after the baseline, before the candidate)

> **Void (section 7.8):** launch 1 of this baseline ran with an unmatched camera. These thresholds are kept as
> the record of what was computed; they are not used.

**Baseline:** public v0.0.202 on harness `1da9be05e`, at 1280×720, fixed by the probe.

- Session `20261205T214527Z-umm-0.31.1-s6-cost` passed every probe and exact rule in all three launches.
- Its moving-frame p95 varied 23 percent across the launches, which breaks the 15 percent stability rule.
  That launch-1 outlier rendered at about 120 fps, against about 134 fps in the other launches.
- As section 4 requires, one more baseline session, `20261205T222519Z-umm-0.31.1-s6-cost`, was run and
  pooled. It also passed every rule.
- The thresholds below are computed over the six pooled launches by the analyzer
  ([round2-cost-thresholds.json](evidence/tabletop-followup-s6/round2-cost-thresholds.json), with the
  extracts `round2-cost-baseline-b.json` and `round2-cost-baseline-b-extra.json`, committed in `c145ef690`
  before this text).
- They are bound to those six harness run ids. B in the judgement is the first session, C and B2 must be
  new launches, and B2 drift is judged against the pooled mean and Δ.

The pooled ranges are wide, chiefly because of the slower first launch, so the limits are correspondingly
generous. They are reported as computed, not tightened after the fact.

First motion is much longer than in the first round. Two second-round changes cause this: motion must now
make progress toward the unit's own target, and frames are shorter at the fixed resolution. Both builds are
measured the same way.

| Timing metric (6 pooled launches) | Mean | Range | Within 15 percent | Δ | Candidate limit |
|---|---|---|---|---|---|
| Moving-frame median (ms) | 7.59 | 0.90 (11.8 percent) | yes | 1.80 | **9.39** |
| Moving-frame p95 (ms) | 9.24 | 2.23 (24.2 percent) | no | 4.47 | **13.70** |
| Idle-frame median (ms) | 7.38 | 0.73 (9.9 percent) | yes | 1.46 | **8.84** |
| First-motion median (ms) | 415.53 | 60.93 (14.7 percent) | yes | 121.86 | **537.39** |
| First-motion median (frames) | 53.11 | 9.67 (18.2 percent) | no | 19.33 | **72.44** |

| Accumulation, growth cycle 1 → 9 | Baseline (6 launches) | Candidate limit |
|---|---|---|
| GameObject | -686, -686, -669, -667, -686, -686 | **38** |
| Mesh | 100, 100, 100, 100, 100, 100 | **110** |
| Material | 163, 163, 163, 163, 163, 163 | **173** |
| Texture2D | 0, 0, 0, 0, 0, 0 | **10** |
| AnimationClip | 0, 0, 0, 0, 0, 0 | **10** |
| managed (MiB) | 6.66, 5.98, 6.04, 6.07, 5.98, 5.65 | **8.67** |

The exact per-cycle rules held in every baseline launch. Every summon held at least 21.7 s of lifetime
when moved, and no captured owned object or unit outlived its despawn in any of the 60 baseline cycles.

### 7.8 Amendment after the second-round candidate: an unmatched camera voids the cost judgement

The second-round candidate C and baseline repeat B2 ran after section 7.7 on harness `f48bb111f`, the same
harness bytes as the baseline (`0e529458c5de…`, tree `37c754ee2`):

- C: public v0.0.203, session `20261205T230556Z-umm-0.31.1-s6-cost`;
- B2: public v0.0.202, session `20261205T234512Z-umm-0.31.1-s6-cost`.

Both passed every probe procedure and exact rule, and the analyzer reported `pass`. While writing up the
results, the per-launch display records showed something that pass did not check: the threshold baseline
was not run with a matched camera.

- **The finding.** Launch 1 of baseline session `20261205T214527Z-umm-0.31.1-s6-cost` recorded a camera
  field of view of 10° at the start and at the end of its route. Every other launch of the pooled baseline, C
  and B2 recorded 22° at both points. Those two snapshots do not show what happened between them, but they are
  enough to establish the mismatch that voids the comparison. That
  launch is the slow one (about 120 fps against about 134 fps) that made the baseline unstable and widened the
  pooled ranges in section 7.7.
- **Earlier evidence.** In two launches of the already invalid second attempt (`20261205T194308Z`), the
  camera position also changed between the start and end of the route.
- **Cause.** The native camera controller applies live mouse-wheel zoom and edge or keyboard scroll on every
  tick, and this host is driven over a remote session. The probe fixed the camera's position but not its zoom,
  and did not stop input. The analyzer's match rule compared screen size, full screen and quality only.
- **Effect.** The owner's matched-camera condition did not hold for the threshold baseline. Under a match rule
  that includes the camera, the section 7.7 thresholds are unusable and the second-round cost judgement is
  `invalid`.
  - The thresholds and the judgement are void.
  - The analyzer's `pass` on C is withdrawn.
  - C and B2 are retained as evidence of what ran, but are not judged.
  - The second-round lifecycle results (Q3, Q4) are unaffected: they are untimed, and every harness change
    since their runs is in the cost probe only.

Changes, committed with this section before any further session:

- **Fixed camera (cost probe).** For the timed windows the probe:
  - holds the native controller's own `FixCamera` guard, whose only reader is the controller tick, so the
    tick's scroll, zoom and shake stop. The game's multi-entrance map uses the same pattern;
  - forces the zoom to its zoomed-out end (`ForceSetZoomValue(0)`);
  - records the camera beforehand (field of view, normalized zoom, the zoom limits and the guard count);
  - checks on every sampled frame of every idle window and leg that the field of view, position and rotation
    are unchanged and the guard is still held. Each window with any differing frame is recorded
    (`cameraChanges`). A camera change is unmatched evidence, not a product failure. It is kept apart from the
    probe's problems, and the analyzer refuses the launch as `invalid`, as section 7.3 specifies for
    mismatched displays;
  - restores the zoom state, the field of view and the guard afterwards.
- **Analyzer.**
  - The display match now includes the camera's field of view, position and angles, and each field must
    have its expected type: position and angles are three numbers each. Baselines must match each other.
    The thresholds must carry the complete record, and every launch of B, C and B2 must match it.
  - A launch with a missing camera-change record or any recorded camera change is `invalid`. This is judged
    before any probe failure in the same launch, so an unmatched launch is never reported as `fail` or
    `baseline-failure`. Camera and threshold fields must be finite numbers of the expected type.
  - Each route's trail record is carried, and its `trailBuild` flag must be an exact boolean. Every baseline
    launch must be a build without the trail, extra pooled sessions included. C must be a trail build, and
    B2 must not be.
  - An adversarial replay on synthetic variants of the round-two extracts checks each of these cases
    ([analyzer_replay.py](evidence/tabletop-followup-s6/analyzer_replay.py)). The intact set passes; each
    mutation is refused as `invalid`.
  - With these rules, the voided round's thresholds are refused as unmatched and its judgement is `invalid`
    ([round2-cost-judgement-void.json](evidence/tabletop-followup-s6/round2-cost-judgement-void.json)).

Procedure: a new baseline B on public v0.0.202, in a fresh isolated copy. Numeric thresholds are computed
from that baseline alone and committed before the candidate. If B is unstable, one more session is pooled,
as section 4 requires. Then C on v0.0.203 and B2 on v0.0.202, with the same harness bytes. Every other rule
in sections 4 and 7 is unchanged.

Disclosure: the voided C and B2 values were seen before this amendment. They are not used to choose any rule
or threshold. The new thresholds come only from the new baseline.

### 7.9 Third-round numeric thresholds (committed after the baseline, before the candidate)

**Baseline:** public v0.0.202 on harness `4bf8b5733` (`3121644ff578…`), at 1280×720 with the fixed camera (field of view 22.0°,
position (34.32, 27.66, 19.09), angles (43.0, 225.0, 0.0), identical in every launch).

- `20261206T012922Z-umm-0.31.1-s6-cost` (`cost3-b`): every probe and exact rule passed in all three launches, with no camera change recorded.

Every metric met the 15 percent stability rule, so no extra session was needed. The thresholds below are computed by the analyzer over the 3 launches
([round3-cost-thresholds.json](evidence/tabletop-followup-s6/round3-cost-thresholds.json), with the extract
`round3-cost-baseline-b.json`). They are bound to those harness run ids and that display and camera record.

| Timing metric (3 launches) | Mean | Range | Within 15 percent | Δ | Candidate limit |
|---|---|---|---|---|---|
| Moving-frame median (ms) | 7.48 | 0.04 (0.5 percent) | yes | 0.10 | **7.58** |
| Moving-frame p95 (ms) | 9.18 | 0.96 (10.4 percent) | yes | 1.92 | **11.10** |
| Idle-frame median (ms) | 7.30 | 0.24 (3.3 percent) | yes | 0.48 | **7.77** |
| First-motion median (ms) | 409.14 | 31.40 (7.7 percent) | yes | 62.79 | **471.93** |
| First-motion median (frames) | 52.44 | 5.33 (10.2 percent) | yes | 10.67 | **63.11** |

| Accumulation, growth cycle 1 → 9 | Baseline (3 launches) | Candidate limit |
|---|---|---|
| GameObject | -665, -686, -688 | **46** |
| Mesh | 100, 100, 100 | **110** |
| Material | 164, 164, 164 | **174** |
| Texture2D | 0, 0, 0 | **10** |
| AnimationClip | 0, 0, 0 | **10** |
| managed (MiB) | 6.12, 5.96, 5.30 | **7.77** |

The exact per-cycle rules held in every baseline launch. Every summon held at least 21.7 s of lifetime when
moved, and no captured owned object or unit outlived its despawn.

Each launch recorded the camera before the probe fixed it: field of view 22°, normalized zoom 0, zoom limits
10° to 22°, guard count 0. The voided round-two launch at 10° was therefore at the fully zoomed-in end.

The moving-frame median limit is tight because the range over the three launches (0.04 ms) is below the
metric's 0.1 ms floor, so Δ is the floor. It is reported as computed.

### 7.10 Final results

Written after every run below finished. Q1, Q2 and Q8 of the first round stand as recorded in section 6. Q3
and Q4 come from the second round, and Q5 and Q6 from the third. The round-two cost judgement is void
(section 7.8) and is not used.

#### Sessions

Every session ran under `Invoke-LoaderCompatSession.ps1` in a fresh isolated copy of the lab game, from a clean
worktree at the branch commit in the `Source` column. Each used the checksum-verified public ZIP of its version,
admitted as `historical-release` with the tag commit, package hash, DLL hash and MVID of section 1: v0.0.203
`159de9a0…` (DLL `5a393c76…`) and v0.0.202 `22fde7c0…` (DLL `b63d3e9e…`). The harness DLL is the strict build
of that commit's harness tree. Harness changes after `c953ea2e6` are confined to the cost probe, so the
lifecycle sessions' harness is the one they were judged on. Receipts:
[round2-session-receipts.json](evidence/tabletop-followup-s6/round2-session-receipts.json) and
[round3-session-receipts.json](evidence/tabletop-followup-s6/round3-session-receipts.json).

| Label | Session | Bytes | Loader | Source | Harness | Verdict | Duration | Restoration |
|---|---|---|---|---|---|---|---|---|
| life2-202 | `20261205T191533Z-umm-0.31.1-s6-life` | v0.0.202 | umm-0.31.1 | `c953ea2e6` | `6fd51e01be44…` | PASS | 309 s | verified |
| life2-203 | `20261205T192043Z-umm-0.31.1-s6-life` | v0.0.203 | umm-0.31.1 | `c953ea2e6` | `6fd51e01be44…` | PASS | 282 s | verified |
| life2-stack-203 | `20261205T192525Z-owner-0.33.0-s6-life-stack` | v0.0.203 | owner-0.33.0 | `c953ea2e6` | `6fd51e01be44…` | PASS | 442 s | verified |
| cost2-b | `20261205T193407Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `c953ea2e6` | `6fd51e01be44…` | FAIL (formation `Success` rule, 7.4) | 446 s | verified |
| cost2-b-a2 | `20261205T194308Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `163f38c89` | `4e390c830395…` | PASS; analyzer `invalid` (display, 7.5) | 2527 s | verified |
| cost2-b-a3 | `20261205T204007Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `d947d5633` | `97e7910de3dd…` | FAIL (native pathfinding NRE at formation, 7.6) | 1707 s | verified |
| cost2-b-a4 | `20261205T214527Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `1da9be05e` | `0e529458c5de…` | PASS; void (camera, 7.8) | 2358 s | verified |
| cost2-b-extra | `20261205T222519Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `1da9be05e` | `0e529458c5de…` | PASS; void (7.8) | 2358 s | verified |
| cost2-c | `20261205T230556Z-umm-0.31.1-s6-cost` | v0.0.203 | umm-0.31.1 | `f48bb111f` | `0e529458c5de…` | PASS; not judged (7.8) | 2355 s | verified |
| cost2-b2 | `20261205T234512Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `f48bb111f` | `0e529458c5de…` | PASS; not judged (7.8) | 2353 s | verified |
| cost3-b | `20261206T012922Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `4bf8b5733` | `3121644ff578…` | PASS (threshold baseline) | 2357 s | verified |
| cost3-c | `20261206T020940Z-umm-0.31.1-s6-cost` | v0.0.203 | umm-0.31.1 | `6b03fd9d2` | `3121644ff578…` | PASS (candidate) | 2361 s | verified |
| cost3-b2 | `20261206T024902Z-umm-0.31.1-s6-cost` | v0.0.202 | umm-0.31.1 | `6b03fd9d2` | `3121644ff578…` | PASS (baseline repeat) | 2366 s | verified |

Every session recorded `transactionSucceeded`, `registryRestored`, `ownerSavesUnchanged` and
`ownerInstallUnchanged`, with nothing retained. Each isolated copy was removed by a cleanup receipt that
re-checks the summaries of the sessions run on it
([round2-copy-removal.json](evidence/tabletop-followup-s6/round2-copy-removal.json);
[round3-copy-removal.json](evidence/tabletop-followup-s6/round3-copy-removal.json), 2026-12-06 03:29:30 UTC). No lab lock,
journal, copy or Kingmaker process of this sprint remained. Every timed session ran in a window agreed with
the two peer sessions that share the lab, and both held their builds and native work for its duration.

**Later master commits:** none. When the last session finished, `origin/master` was still `a2f332b9e`, the
commit that the annotated tag `v0.0.203` points to.

#### Results matrix

| ID | Result | Evidence |
|---|---|---|
| Q1 | **Pass** (section 6.2). | [release-identity.json](evidence/tabletop-followup-s6/release-identity.json) |
| Q2 | **Pass, 11 of 11 launches** on public v0.0.203 (section 6.2). This is a new smoke of v0.0.203. It does not stand in for the historical v0.0.198 public-package smoke. | [lifecycle-and-smoke.json](evidence/tabletop-followup-s6/lifecycle-and-smoke.json) |
| Q3 | **Pass on both builds** under UMM 0.31.1 with the strengthened probe (7.2): lifetime continuous across the save to within 0.1 s, presentation live before the save and after the fresh load, each removal inside its window, the independent unit and buff (same instance, same end) intact, and the one product mesh left the survivor's by identity. | [round2-lifecycle.json](evidence/tabletop-followup-s6/round2-lifecycle.json) |
| Q4 | **Pass** on v0.0.203 under UMM 0.33.0 (Harmony 2.3.6) beside Call of the Wild, CraftMagicItems, KingmakerBugfixes and RacesUnleashed, with the same probe. The session's `expectMods` step passed for the product, the harness and all four providers, and the harness recorded no mod load error. | as Q3 |
| Q5 | **Pass.** Every timing metric is inside its limit, and B2 drift is within Δ for all five metrics. Every launch was matched: 1280×720, a fixed camera with no recorded change, and a trail record of the expected kind. | [round3-cost-judgement.json](evidence/tabletop-followup-s6/round3-cost-judgement.json) |
| Q6 | **Pass** for cleanup under the observed out-and-back workload (section 7.11 on folds). The exact rules held in all 90 judged cycles of B, C and B2. Every summon held at least 21.7 s of lifetime when moved, and no captured owned object or unit outlived its despawn. Each counted type's growth is inside its limit. | as Q5 |
| Q7 | Pending here: run on the final composition of both Sprint 6 PRs and recorded in the closeout PR ([#265](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/265)) and its owner packet. On this branch, the complete harness compiled under the strict build contract at tree `577cf627c` (`3121644ff578…`). | #265 |
| Q8 | **Pass** for all 9 first-round, 10 second-round and 3 third-round sessions, failed attempts included. Every copy was removed. | this section and 6.1 |

#### Summon lifecycle (Q3, Q4), second round

Each row is one guarded session of two fresh processes: a cast and save, then a fresh-process load of that save
followed by both native expiries. Salamander at caster level 6 and Babau at caster level 20.

| Run | Bytes, loader | Lifetime before save: Salamander / Babau | At load | Saved end = loaded end | Removal after its end: Salamander / Babau | Presentation live before save and after load | Independent unit and buff after both expiries | Product mesh left | Probe problems |
|---|---|---|---|---|---|---|---|---|---|
| life2-202 | v0.0.202, umm-0.31.1 | 27.86 / 117.97 s | 25.84 / 115.95 s | yes (≤ 0.1 s) | +6.04 / +1.80 s | yes | alive, live, same buff | the survivor's | none |
| life2-203 | v0.0.203, umm-0.31.1 | 27.91 / 118.00 s | 25.89 / 115.99 s | yes (≤ 0.1 s) | +6.02 / +1.81 s | yes | alive, live, same buff | the survivor's | none |
| life2-stack-203 | v0.0.203, owner-0.33.0 + 4 providers | 27.94 / 117.99 s | 26.20 / 116.26 s | yes (≤ 0.1 s) | +6.01 / +1.82 s | yes | alive, live, same buff | the survivor's | none |

Both summons stayed gone after their expiries in every run. The about 6 s from the Salamander's lifetime end to
its removal is the same on both builds and both loaders, and so is the 1.8 s for the Babau. Both fall inside
the pre-registered window [end − 1 s, end + 15 s].

#### Presentation cost (Q5, Q6), third round

Same harness bytes (`3121644ff578…`), isolated copy, fixture, route, eight-Salamander group, 1280×720
resolution, fixed camera (field of view 22°, the zoomed-out end) and runtime settings in every launch.
B is v0.0.202 at 01:29 UTC, C is v0.0.203 at 02:09, and B2 is v0.0.202 again at 02:49. Each figure is the
mean over three fresh processes; in each launch, a timing figure is the mean of three repeats of two legs.

| Timing metric | B (v0.0.202) | **C (v0.0.203)** | B2 (v0.0.202 repeat) | Limit | B2 drift within Δ | Verdict |
|---|---|---|---|---|---|---|
| Moving-frame median (ms) | 7.480 | **7.525** | 7.428 | 7.580 | yes | pass |
| Moving-frame p95 (ms) | 9.18 | **9.20** | 8.98 | 11.10 | yes | pass |
| Idle-frame median (ms) | 7.30 | **7.27** | 7.21 | 7.77 | yes | pass |
| First-motion median (ms) | 409.1 | **402.3** | 416.0 | 471.9 | yes | pass |
| First-motion median (frames) | 52.44 | **52.33** | 53.44 | 63.11 | yes | pass |

Frame rate implied by each launch's moving-frame median (1000 / median; reported, not judged): B 133.3–134.0, C 132.3–134.1, B2 134.2–135.1 fps.

**Reading the timing figures:**
- The candidate's moving-frame median was 0.045 ms above B and 0.097 ms above B2, about 1 percent of a
  7.5 ms frame. The pre-registered rule accepts the candidate up to B + 0.1 ms (the metric's floor), and it
  was 0.055 ms inside that limit.
- That limit is an acceptance tolerance, not a measured bound on the trail's cost. Under the same rules a
  candidate could sit up to about 0.2 ms above B2. The result shows a small observed difference for a moving
  group of eight Salamanders at this resolution, not a zero cost.
- The candidate's p95 was 9.195 ms, 0.015 ms above B and 0.215 ms above B2, against an 11.096 ms limit.
  Its idle median was 0.03 ms below B and 0.06 ms above B2, and its first motion was below both.

| Growth, census after cycle 1 → after cycle 9 (per launch) | B | **C** | B2 | Limit | Verdict |
|---|---|---|---|---|---|
| GameObject | -665, -686, -688 | **-686, -688, -686** | -686, -688, -688 | 46 | pass |
| Mesh | 100, 100, 100 | **100, 100, 100** | 100, 100, 100 | 110 | pass |
| Material | 164, 164, 164 | **164, 163, 163** | 164, 163, 163 | 174 | pass |
| Texture2D | 0, 0, 0 | **0, 0, 0** | 0, 0, 0 | 10 | pass |
| AnimationClip | 0, 0, 0 | **0, 0, 0** | 0, 0, 0 | 10 | pass |
| managed (MiB) | 6.12, 5.96, 5.30 | **5.78, 5.71, 5.55** | 6.08, 6.04, 5.46 | 7.77 | pass |

**Reading the accumulation figures:**
- Product-owned objects and units: none outlived a despawn in any build.
- GameObject, Mesh, Material, Texture2D and AnimationClip: the candidate's net GameObject growth was within
  B's observed range; its Mesh, Texture2D and AnimationClip growth equalled both baselines'; and its Material
  growth (164, 163, 163) was within one of both (B 164 in every launch, B2 164, 163, 163). These are net counts,
  which could hide offsetting changes. The cleanup result rests on the captured-object identity check (zero
  survivors), not on the counts.
- Managed heap: the candidate grew 5.68 MiB on average, against 5.79 MiB for B and 5.86 MiB for B2. The
  first round's candidate grew about 0.76 MiB more than its baseline, but under a different, defective cycle
  workload. Under the revised workload the candidate's relative growth was lower, so that tendency was not
  observed again.

**Trail health on C:** in every launch every trail driver was still running at the end of the route, with
its last application one frame old. Gait frames ran 3991–4239 per launch, and each Salamander's peak
travel was 36.1–41.0 m.

**Native command results**
([round3-command-results.json](evidence/tabletop-followup-s6/round3-command-results.json)):

| Session | Formation attempts per launch | Formation results | Leg results (3 launches × 3 repeats × 2 legs × 8) | Cycle movement results |
|---|---|---|---|---|
| cost3-b | 1, 1, 1 | Success 9, Interrupt 15 | Success 132, Interrupt 12 | Success 174, Interrupt 6 |
| cost3-c | 1, 1, 1 | Success 8, Interrupt 16 | Success 133, Interrupt 11 | Success 178, Interrupt 2 |
| cost3-b2 | 2, 1, 1 | Success 4, Interrupt 21 | Success 129, Interrupt 15 | Success 180 |

`Interrupt` in crowded group moves is the native outcome described in 7.4, and it occurs on both builds;
arrival was judged by the bound, and the worst timed-leg arrival error was 1.10 m against 1.5 m. One B2
launch needed a second formation attempt, which is untimed setup (7.6). Every player log carries one native
`NullReferenceException` at startup, in `Kingmaker.UI.BugReportCanvas.OnEnable`, on both builds. No product
exception was logged.

#### VER-03 outcome

On the bytes players received, v0.0.203 qualifies against the pre-registered matrix:
- identity, release smoke and lab restoration pass;
- the summon lifecycle through save, fresh-process load and expiry passes, on the floor loader alone and on
  the owner's UMM 0.33.0 profile beside the providers that touch summons;
- for a moving group of eight Salamanders, the candidate's frame times stayed inside the pre-registered
  limits. Its moving-frame median was 0.05–0.10 ms above the two baseline runs. No captured product object
  or unit outlived a despawn across repeated summon and despawn under the observed workload.

No reproducible product regression was found, so no product change was made. Every correction in this record
is to the harness, the analyzer or the procedure.

### 7.11 Final review (after the results)

An independent read-only review of the finished PR at `be31ab445` replayed the committed round-three judgement
exactly (`pass`) and recomputed the thresholds exactly. It confirmed:
- the session identities, durations and verdicts, and the lifecycle, command, heap and trail figures;
- the 22 session summaries against their cleanup receipts, and the nine round-three player logs;
- that `6b03fd9d2` was committed at 02:09:22 UTC, 18 s before the candidate's session id;
- that B, C and B2 loaded the same harness DLL, and that the harness diff after `c953ea2e6` is confined to the
  cost probe.

Its findings, and how each was resolved:

1. **Overclaimed reading.** Section 7.10 had turned the acceptance tolerance into a measured bound on the
   trail's cost, and read the net growth counts and the heap comparison too strongly. The text above now
   reports the observed differences, the limits and the captured-object result.
2. **Frame caps not matched.** The analyzer compared display and camera, but not the frame caps the probe lifts.
   It now requires each route's start and end to record exactly the lifted caps the procedure specifies
   (`vSyncCount` 0, `targetFrameRate` −1, as integers), so every launch of B, C and B2 and the threshold
   baseline ran uncapped. Every retained launch records these values at both points.
   - **Disclosed limit:** the probe records resolution at the route's endpoints. It checks the camera on every
     sampled frame, but not the screen size. A temporary resize that reversed before the end of a window would
     not be detected. All nine launches recorded 1280×720 at both endpoints, and their frame times sit within
     about 1 percent of one another.
3. **Analyzer trusted the probe's workload verdict and an incomplete threshold schema.** The analyzer now
   re-checks, from the recorded lifetimes, that every cycle had three finite lifetimes of at least 17 s when
   moved; a cycle that did not is an exact-rule failure. It also refuses thresholds that do not carry every
   timing and growth rule with finite numbers. The reported minimum lifetime is the true minimum over every
   recorded lifetime, so a failing cycle shows its own value.
4. **Folds are rare in the cycle workload.** The out-and-back gates movement and presence, not trail activity.
   Of the candidate's 90 cycle summons, one recorded a fold. On the timed route, 6 of 24 candidate Salamanders
   folded (12 folds in all). Q6 therefore establishes cleanup under the observed out-and-back workload. It
   makes no claim about cleanup after repeated folds. The probe's source comment, which says each trail lays and
   folds, is left unchanged so that the harness bytes behind every session stay as recorded.

The hardened analyzer was re-run on the committed round-three inputs. The thresholds' rules, limits and run
ids are unchanged, and the judgement is again `pass`, with identical timing and growth figures and the
workload floor met in every launch (minimum 21.70 s). The committed
[round3-cost-judgement.json](evidence/tabletop-followup-s6/round3-cost-judgement.json) is the hardened analyzer's output. The adversarial replay
([analyzer_replay.py](evidence/tabletop-followup-s6/analyzer_replay.py)) adds these cases, each refused (an exact-rule
`fail` for the lifetimes, `invalid` for the rest):
- changed frame caps, caps of 60 fps in every launch, and a boolean vSync value;
- cycle lifetimes of 4 s, in one cycle and in all;
- a missing managed-heap rule;
- an infinite managed-heap limit.

These changes were made after the results and can only add refusals. None loosens a rule.

A read-only verification pass over the first version of these fixes found three further gaps: caps matched only
between launches, a boolean vSync value accepted, and a misleading minimum on a failing cycle. It also found
two wrong prose comparisons. All are corrected above, and a very large integer limit no longer crashes the
finiteness check.

### 7.12 Owner-acceptance wording corrections

At acceptance the owner's review asked for the loader Q4 ran to be named. The matrix row for Q4 and its
UMM 0.32.4 omission said "the newest loader", and the VER-03 outcome repeated it. Q4 ran on the owner's
UMM 0.33.0 profile (Harmony 2.3.6). UMM 0.33.4, the newest stable release, has only the static audit in
[UMM-LOADER-COMPATIBILITY.md](UMM-LOADER-COMPATIBILITY.md). Those three passages now name UMM 0.33.0. The
pre-registered wording is preserved in commit `b88328653`. No profile, session, rule, threshold or result
changed.

## Pre-registration

Sections 1–5 were committed before any Sprint 6 native session ran. The first round's numeric thresholds
for Q5 and Q6 were added after its baseline and before its performance candidate, in a separate commit.
Section 7 was committed after the review and before any second-round session; the second round's numeric
thresholds follow its baseline and precede its candidate in the same way. Section 7.8 was committed after the voided
second-round candidate and before any further session; its new thresholds again follow their baseline and precede
the candidate. Sections 7.10 and 7.11 were written after every session had finished; 7.11 records the final review and the analyzer hardening it prompted. Section 7.12 records the wording corrections made at owner acceptance.
