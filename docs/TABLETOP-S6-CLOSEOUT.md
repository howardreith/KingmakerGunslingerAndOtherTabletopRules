# Tabletop follow-up Sprint 6: closeout audit ("Are we done?")

Scope: a disposition audit of the [remediation register](../planning/GUNSLINGER-REMEDIATION-STATUS.md)
for the Tabletop Remaining Work Mission of November 28: the 50 original epic records, the 12
additive findings and the 22 DEF-02 buff identities, 84 records in all. Each record was read
against its existing evidence and owner decision; accepted evidence is reused with its original
scope. New validation was spent only where a changed risk or a gap could change the closeout
recommendation: the release players received, v0.0.203, qualified under VER-03 in
[TABLETOP-S6-QUALIFICATION.md](TABLETOP-S6-QUALIFICATION.md).

## 1. Count

| Group | Records | Closed for their recorded scope | Remaining |
|---|---|---|---|
| Original epic records | 50 | 45 (VER-03 included, on acceptance of the Sprint 6 packet) | 5 (REP-05, REP-06, LIM-02, VIS-09, VER-02) |
| Additive findings (NEW-01–12) | 12 | 5 (NEW-01, 02, 03, 06, 12) | 7 (NEW-04, 05, 07, 08, 09, 10, 11) |
| DEF-02 buff identities (BUFF-01–22) | 22 | 22 | 0 (per-identity evidence limits retained) |
| **All** | **84** | **72** | **12** |

"Closed" means a released repair, corrected diagnostic, demonstrated invariant, intentional
policy, accepted limitation or owner-accepted presentation, each for the scope its record
states. It does not mean every hypothetical variant was observed. "Remaining" means an owner
decision, a blocked historical input or an open evidence question is still recorded.

## 2. Remaining items

The selected Sprint 6 release matrix found no blocking regression. One remaining item does have a recorded
reproduction: NEW-09, a presentation mismatch. Sprint 2 captured a visible pistol bolt 1.81 m from the muzzle
despite the intended firearm renderer suppression. Sprint 6 did not retest it on v0.0.203, and the owner's
presentation decision is still pending (section 2.1). No other remaining item has a current reproduction.
Counts in section 1 follow each record's
primary disposition. Some closed records also keep a recorded follow-up or a conditional limit (section 2.4). These are listed
separately so they are neither lost nor counted twice.

### 2.1 Owner decisions on current behaviour (Sprints 2–4)

Each describes released behaviour that works as built; the open question is whether it should
change. The [Sprint 2 packet](TABLETOP-S2-FIREARM-DECISIONS.md) and the
[Sprint 4 owner packet](TABLETOP-S4-FINAL-OWNER-PACKET.md) hold the options and recommendations.
Closing the project does not decide them: they stay pending until the owner chooses.

| ID | What a player could encounter | What the evidence establishes | What would close or reopen it |
|---|---|---|---|
| NEW-05 Deadeye rearming | Pressing Deadeye while already armed spends another grit and only refreshes the six-second window. | A second registered command spent one grit and replaced the live state. The next musket shot consumed the replacement with no extra debit. At zero grit the order failed without changing the state (Sprint 2, development build). | An owner choice among the three options (recommendation: unavailable while armed). Until then the current behaviour stands. |
| NEW-07 Distance convention | A musket or blunderbuss shot the game lets you take near the edge of the first range increment can still use ordinary AC; large targets show it most. | Command acquisition uses edge distance; the firearm AC rule uses centre distance. Observed at 42 ft musket, 13 ft blunderbuss and a 51.5 ft Huge/Colossal case (Sprint 2). | An owner choice of convention and its consumers (recommendation: edge distance for firearm penetration and both deeds). |
| NEW-08 Steady Aim with Deadeye | With both armed, the next eligible musket attack consumes both states; both are present until that roll. At 38 and 42 ft Deadeye's grit buys nothing over Steady Aim. At 51.5 ft Deadeye turns the ordinary AC of the Steady Aim-only control into touch AC. | Observed with controls at 38, 42 and 51.5 ft; Deadeye's activation cost one grit in each combined case (Sprint 2). The flat one-grit price (POL-02) is separately accepted. | An owner choice of consumption and pricing (recommendation: keep pricing and single-shot consumption; explain the overlap). |
| NEW-09 Projectile origin | A native-looking bolt flies from the shooter's palm, visibly detached from the pistol muzzle (1.81 m in the capture; 0.74 m on the musket). | Reproduced in Sprint 2: the released firearm-only renderer suppression does not suppress it, and a native crossbow uses the same palm origin. Not retested on v0.0.203. | An owner choice: restore suppression (recommended), keep the look, or show a muzzle-aligned projectile. |
| NEW-10 Powerful Change and replacement books | The three Brown-Fur combined Arcanist archetypes progressed natively through levels 1–9 on the routes tested. A class-granted replacement-book spell (Reduce Person, tested through the two Unlettered combinations) is not enhanced by Powerful Change. | Native levels 1–9 on Favored Class 1.3.1 and CotW 1.14.4c-2.1 with balance fixes on, over nine ordinary spell commands from the named books. Canonical Bull's Strength was enhanced; replacement-book Reduce Person was not. Later levels and other ability routes are outside the run (Sprint 3). | An owner decision on eligibility. Reopen progression only on a conflicting or duplicate grant. |
| NEW-04 Six buff icons | The six visible buffs show the provisional Sprint 4 icons: Deadeye Armed and Falling Petal in their established action and weapon families, and four distinct Bleeding Wound emblems for the HP and ability-score targets. | Native portrait slots and text tooltips, selected expiry, and a cold load with both modules off (Sprint 4). Restoration was verified on the corrected isolated copy. Exact restoration of the original shared copy is not established, under the owner-accepted December 2 A4 exception. | Owner aesthetic approval or replacement of any of the six. |
| VIS-09 Lillend, Bearded Devil, Kyton aesthetics | The Lillend's wing contour, the Bearded Devil's glaive lift while walking and the Kyton's face are the Sprint 4 technical versions. | Matched captures and technical checks on their Sprint 4 builds; the ant stance retention is accepted. | Owner aesthetic approval or a new visual request (new scope). |

### 2.2 Blocked inputs

These keep their exact acquisition requirements. A new reproduction can establish a current defect but
not a historical cause.

| ID | What a player could encounter now | What the evidence establishes | Exact input that would reopen it |
|---|---|---|---|
| REP-05 Tenebrous saves stalled | Nothing current is known; the incident concerned two specific historical saves. | After the v0.0.88 compatibility repair, the affected save and a marker-free same-area control both stalled before the after-load callback. No matching inputs were found on DATA (2026-11-22). | Affected `Quick_6.zks` (game `Akasa`, ID `a62c36f7-e9ab-4a97-85e4-f67fc0d6ad01`, `Area_Dwarf_10`, 489,715 B, SHA-256 `B4D6D093EABAB2080E8AE4D8A501B56449E0FC8D7850C0527495BA853032655D`) and control `Quick_5.zks` (644,034 B, SHA-256 `980821EB2450346F2439EAF912DA00CF52822565C7658D7B9592DD485CF6C921`), or their `artifacts/save-forensics` copies. Also needed: the runs `20260820T1245409883715Z-p0-affected-focused-aim-save-load`, `20260820T1250040030957Z-p0-affected-focused-aim-save-load` and `20260820T1307384811579Z-p0-affected-focused-aim-save-load`, the mod stack, DLC and loader ([forensics](GUNSLINGER-SAVE-LOAD-FORENSICS.md), [Sprint 6 disposition](GUNSLINGER-SPRINT6-DISPOSITION.md)). |
| REP-06 Buff restoration area-load incident | Nothing current is known. | The null-FX attribution was withdrawn; a null blueprint remains a hypothesis. | The original 2,680,892-byte `output_log.txt` showing both the `Buff.SpawnParticleEffect` and `OnAreaLoaded` frames, with `_prev` or the crash folder, the save, the package hash and the machine. An equivalent reproduction is labelled separately ([Sprint 6 disposition](GUNSLINGER-SPRINT6-DISPOSITION.md)). |
| LIM-02 Old summons keep old state | A KMG Greater or Elder Earth Elemental saved before v0.0.182 keeps its preference for lightly armoured or sundered targets until it expires. A KMG Griffon saved before v0.0.180 may show two identical Charge actions until it expires. Separately, a character marked by a Bebelith in a pre-v0.0.182 save keeps a "Dismantled Armor" marker, described as a retired legacy effect. The marker has no scheduled end, survives the Bebelith's expiry and changes no AC. | Source ownership inference, plus a 2/2 current-build marker diagnostic. No authentic pre-fix save was loaded and no old summon was mutated. Retention until summon expiry (Earth Elemental, Griffon) and keeping the inert marker are accepted. | Any one of the following ([D2 §2](GUNSLINGER-SPRINT6-D2-LIM02-LEGACY-SUMMON-STATE.md)): a save written by a released build from v0.0.101–v0.0.181 holding a living KMG Greater or Elder Earth Elemental with time left on its native `SummonedUnitBuff`, the native `GreaterEarthElementalBrain`, the native Sunder and attack AI actions and Improved Sunder; a save written by a released build from v0.0.161–v0.0.179 holding a living KMG Griffon with two `ChargeAbility` facts; or a save written before v0.0.182 in which a Bebelith's Dismantle Armor left its marker on a character. Each must come with the writing package hash and commit, the save hash and the actor's `UniqueId`, under the admitted profile (Kingmaker 2.1.7b, UMM 0.33.0, KMG mod-only). The exact legacy state is verified before any mutation. |
| VER-02 (two open parts) | **G5 party exit:** a party leaving the area while a summon holds a creature is unobserved. **Impatience buff:** in one Sprint 3 run, a swallowed victim's self-owned Impatience buff was absent after the save; whether a player would see this is not established. | The other terminals are repaired or demonstrated: C1/C2, C3a–c, G1/G2, G1-R, G4 and the Sprint 3 D2 route. Xill and Scorpion rest on shared-route inspection plus historical evidence. In the Sprint 3 RTWP run, the completed native save preserved the exact swallow payload and the independent control within the continuing session. The hold resets on a fresh load, which is accepted and intentional. Turn-based mode, 3–4 links, successful Dismissal and the stale-callback race are outside the result. | G5: an admitted disposable, product-only-loadable save with an unrestricted, unscripted local-area exit. Impatience: a targeted diagnostic of the buff's removal in the same fixture, or a player report. |

### 2.3 Open evidence question

| ID | What a player could encounter | What the evidence establishes | What would close or reopen it |
|---|---|---|---|
| NEW-11 Controller learning seam | With original Summon Elemental hidden, the controller's learning seam returned one original in both the candidate and the matched baseline runs. Only the revealed list was rendered (one ordinary row), so whether a player sees an original in the hidden state is not established. | Identical failing assertion and values on the candidate and the matched baseline. The filter exit that returns the original is still unknown. The shipped policy (v0.0.184) hides originals by default. | A diagnostic identifying the filter exit and whether the fixture row was removable from the learning budget, then a filter or observer correction. |

### 2.4 Follow-ups retained on closed records

| Record | Closed disposition | Retained follow-up | What would reopen it |
|---|---|---|---|
| DEF-01 | Released repair (v0.0.191) | **Grit indicators (owner consistency choice):** Steady Aim shows the shared grit indicator though it spends none; other requirement-only deeds show none. Sprint 2 confirmed no debit from Steady Aim and one from Deadeye. | An owner choice from the Sprint 2 packet. |
| DEF-01 | as above | **Conditional getter risk:** another mod reading the descriptions of three hidden abilities with no stored description could throw: Barbed Devil's Orders Wrath and Pyrotechnics, and Bone Devil's Dimensional Anchor. This has never been observed. A controlled null-resolution fixture shows why a reader could throw. Startup, the class screen and creation passed. | A captured reader with its localization and mod stack, or a matched reproduction. |
| REP-04 | Demonstrated invariant (v0.0.198) | **October Ghaele incident (historical input):** the looping band is native and harmless, and no admitted observation showed surface loss or a shortened lifetime. | The October run's original evidence, or a matched current surface-loss or lifetime reproduction. |
| DEF-03, NEW-01 | Released repairs (v0.0.191) | **Slot-size legibility (conditional):** the Boughkeeper portrait square and the three spear penalty icons rest on technical captures and the published named-spear-buffs check. | Owner selection of a legibility review, or current slot-size capture evidence. |
| REP-04 | Demonstrated invariant (v0.0.198) | **Released outdoor lighting (conditional):** bright outdoor coverage belongs to the development candidate; v0.0.195 had no admitted bright-outdoor route. | An explicit selection with a suitable released-package fixture. |
| REP-01, NEW-12 | Released repairs (v0.0.193, v0.0.194) | **Original 43-mod stack (historical input):** the reporter confirmed tooltip recovery. Controlled startup, publication, tooltip and weight routes passed, including published v0.0.194 with Bag of Tricks and CotW. | The exact original stack, save and logs, or a current complete stack reproducing rollback or SM I loss. |

## 3. Closed records

Each closed record keeps its evidence limits and its own reopening condition in the register.

| Records | Disposition | Basis |
|---|---|---|
| DEF-01, DEF-02, DEF-03, DEF-05, DEF-06 | Released repairs | PRs #166, #164/#169, #164, #186, #187; v0.0.191–v0.0.192 |
| DEF-04, POL-02, POL-04, POL-05, LIM-03 | Intentional policies | Owner decisions recorded in the register |
| REP-01, NEW-12 | Released repairs (historical stack unverified, section 2.4) | PRs #195, #199; v0.0.193, v0.0.194 |
| REP-02, REP-03, INT-01–INT-05, INT-08 | Corrected diagnostics | PRs #171–#179 (REP-02: #179; each record names its own merge in the register); v0.0.192 |
| REP-04, RISK-04, VER-01 | Demonstrated invariants | Sprint 7; Sprint 4 records |
| POL-01, POL-06, RISK-02, RISK-03, RISK-06 | Released repairs | PRs #180, #190, #203, #198/#200, #191 |
| POL-03 | Intentional refusal with accepted diagnostic | PRs #135, #239; first stable release of the Sprint 3 correction: v0.0.200 |
| RISK-01 | Released containment | PR #182 |
| RISK-05, LIM-01 | Accepted limitations | Owner decisions |
| RISK-07 | Accepted native invariant for the named profile | PR #240 (records, contained from v0.0.200) |
| INT-06, INT-07, INT-09 | Accepted prerequisite, documentation, reconciliation | PRs #235, #176, #234 |
| VIS-01–VIS-06 | Owner-accepted presentation | Sprint 7, v0.0.198 |
| VIS-07, VIS-08, VIS-10 | Released repairs and retained presentation, owner-accepted | Sprint 5, PR #262, v0.0.203 |
| VER-03 | Qualified for the selected matrix on published v0.0.203. Q1–Q6 and Q8 pass on the public bytes, with the lifecycle from the second round and the cost comparison from the third, matched round (after review withdrew the first round's Q3–Q6 and an unmatched camera voided the second round's cost judgement). Q7, the complete suite and harness compile, is an offline check of the final composition of both PRs (owner packet). Residual: for a moving group of eight, the candidate's moving-frame median was 0.05–0.10 ms above the two baseline runs, inside the pre-registered limit; the trail's cost is not shown to be zero | Sprint 6 PR 1, [#264](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/264); [qualification record, section 7.10](TABLETOP-S6-QUALIFICATION.md#710-final-results) |
| NEW-01, NEW-02, NEW-03 | Released repairs | PRs #165, #169, #170 |
| NEW-06 | Selected real-route observations complete | PRs #171, #236, #237 |
| BUFF-01–BUFF-22 | Released repairs (effect links) | PRs #164, #169; v0.0.191, v0.0.192. Each identity keeps its mode, expiry and save limits in the register's child table; no identity has an open defect. |

## 4. Delivery checks

- **v0.0.198 published-byte smoke (historical):** still unexecuted. It is a publication check of
  that release and stays recorded as such. Players now receive v0.0.203; the Sprint 6 release
  smoke below does not stand in for it.
- **v0.0.203 release smoke (new):** the pinned `alone.json` session ran on the public ZIP
  `159de9a0…` under UMM 0.31.1 in a disposable copy: 11 of 11 launches passed and restoration was verified
  (session `20261205T172600Z-umm-0.31.1-alone`). It checks v0.0.203 only.

## 5. Register changes in this PR

- VER-03 closed from the Sprint 6 qualification.
- First containing stable releases recorded where the register still showed none for merged
  work: POL-03's Sprint 3 correction (#239), RISK-07 (#240), NEW-10 (#241) and VER-02's selected
  D2 observation (#242), all contained from v0.0.200.
- A Sprint 6 note at the top, and the separate-delivery section extended with the v0.0.203 release
  smoke, the v0.0.198 entry unchanged.
