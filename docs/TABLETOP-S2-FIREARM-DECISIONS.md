# Firearm decisions for owner review

The selected real-ability routes are qualified for the detached level-one RTWP fixtures below. The product was built at the accepted Sprint 1 baseline. The Sprint 2 changes are observation, test and reporting changes. Owner decisions remain open in the [current remediation register](../planning/GUNSLINGER-REMEDIATION-STATUS.md).

## NEW-05 · Deadeye rearming

The second registered activation was available with 4 grit and was ordered with 5.10 s left on the live state. It spent one grit, removed instance 1 about 5.06 s before its deadline, and added instance 2 for a fresh six seconds. One musket hit at 43.08 ft used Deadeye touch AC and consumed instance 2 at zero additional cost. With zero grit, the native order failed without delivery and the existing state kept its exact deadline and expired without a refund. The fixture cleared action cooldowns between orders. [Deadeye observation](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/25bf4fac894468125b53b30493e1b00b44ee982a/docs/evidence/tabletop-followup-s2/deadeye-rearming-same-tick.json)

| Choice | Player consequence |
| --- | --- |
| Keep the current available, paid replacement | One grit buys a fresh round. A deliberate refresh remains available and an accidental repeat can spend grit for little extra time. |
| Make Deadeye unavailable while armed | The original state and debit carry to the next eligible shot or expiry. The player regains eligibility at that point and loses deliberate early refresh. |
| Keep the button available and make the repeat free | Keeping the original state gives a free no-op. Refreshing it for free enables repeated window extensions and changes the cost of keeping Deadeye ready. |

**Recommendation** — Make the ability unavailable while armed. Keep the accepted flat one-grit cost on each valid activation and retain the exact existing state through any refused order. This prevents the observed extra spend and removes deliberate paid refresh as a tactic.

## NEW-07 · Distance convention

The native attack uses reach between the units' edges when acquiring the command. The firearm AC calculation uses the center distance from the attack roll's participants. The edge comparison below subtracts each participant's measured native corpulence from the center distance. The thresholds are the ordinary musket's 40 ft increment, the armed 50 ft increment and the direct blunderbuss's ordinary 10 ft increment. The combined observer classifies the actual unrounded roll distance with the product's 0.0001 m boundary tolerance. The displayed feet are rounded.

| Native attack | Shooter / target | Resolved center / edge | What the conventions classify |
| --- | --- | ---: | --- |
| Musket inside both base thresholds | Medium / Medium | 38.00 / 34.72 ft | First base increment by either convention. |
| Unarmed musket threshold control | Medium / Medium | 42.00 / 38.72 ft | Second base increment by center and first by edge. The attack reached and used ordinary AC. |
| Same musket positions with Steady Aim | Medium / Medium | 42.00 / 38.72 ft | First armed increment by either convention. The attack used touch AC with the 10 ft bonus. |
| Steady Aim musket at extended threshold | Huge / Colossal | 51.50 / 39.09 ft | Second armed increment by center and first by edge. The attack reached and used ordinary AC. |
| Direct unarmed blunderbuss | Medium / Medium | 13.00 / 9.72 ft | Second base increment by center and first by edge. The attack reached and used ordinary AC. |

Medium corpulence measured 0.50 m per actor. The Huge and Colossal corpulence values were 1.15 m and 2.64 m in the deliberately enlarged native fixture. The same radius difference would be smaller on smaller units. An additional Medium/Medium order at 54 ft center and 50.72 ft edge entered the command queue and remained at 54 ft without starting or rolling over eight game seconds. Both deeds had expired by the end of the window. General autonomous movement lies beyond this bounded no-roll control. [Steady Aim weapon routes](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/438491a5dba25baa2c652ba6b3e910bcb1d181e4/docs/evidence/tabletop-followup-s2/steady-aim-command-completion.json)

| Choice | Player consequence |
| --- | --- |
| Preserve edge acquisition and center-based firearm rules | Maintains existing penetration balance. Shots that the engine can issue near an edge can still use ordinary AC, particularly against large bodies. |
| Use edge distance consistently for firearm range eligibility | Aligns the modeled first increment with the command's geometric range. The observed 42 ft musket, 13 ft blunderbuss and large-target 51.5 ft shot can qualify at the same positions under an edge rule. Large units gain the most effective reach. |
| Use center distance for both | Preserves center-based AC treatment and may require the shooter to move before meeting a command's range. This would change attack acquisition and expose bodies and terrain to additional movement behavior. |

**Recommendation** — Use the native edge distance for firearm penetration and both deeds' range comparisons if the owner wants one convention. Keep command movement as it is. Steady Aim adds range at roll resolution. Under the edge-distance projection, the observed 42 ft and 51.5 ft shots would both be within the musket's 40 ft base increment at their existing positions, because the measured edges were 38.72 ft and 39.09 ft. That would reduce the AC benefit of arming either deed on those shots. Confirm each affected consumer, including advanced penetration and large target bounds, before changing the shared rule. Irregular terrain and scatter geometry need their own scope if affected. [Combined-deed observation](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2c387b29e9c4ae0e9bf28e4d06dc88eb84907f5e/docs/evidence/tabletop-followup-s2/combined-firearm-deeds-tolerance.json)

## NEW-08 · Steady Aim and Deadeye together

Each requested activation used the granted ability and completed delivery. The combined actor started with 5 grit. Steady Aim cost zero upon arming and Deadeye then spent one, leaving 4 at attack resolution. Steady Aim added 10 ft to each eligible roll in that funded sequence. In each completed combined shot both exact states were present at roll start and consumed by roll end. Grit stayed unchanged during the shots. The accepted Steady Aim grit-loss control is a separate observation. It established that the roll checks remaining grit and loses the range bonus if that requirement is no longer met. [Earlier Steady Aim grit-loss control](GUNSLINGER-STEADY-AIM-RANGE.md)

| Musket shot | What earned touch AC | Total grit | Consumption |
| --- | --- | ---: | --- |
| Both, 38 ft center | Ordinary first-increment penetration already qualifies. Steady Aim added range and Deadeye added no AC effect. | 1 | Both |
| Both, 42 ft center | Steady Aim placed this roll in the extended first increment. The Steady Aim-only control also used touch AC. The Deadeye-only control independently used touch AC. | 1 | Both |
| Both, 51.5 ft center | Steady Aim added 10 ft yet the roll remained outside its extended first increment. The Steady Aim-only control used ordinary AC at the same positions. Deadeye supplied touch AC in the combined shot. | 1 | Both |

The native observer tracked each armed object by reference from its activation to the attributable roll. The recorded removal event sequences for Steady Aim and Deadeye were 1 and 2 before roll-end event 3 at 38 ft, 13 and 14 before event 15 at 42 ft, and 22 and 23 before event 24 at 51.5 ft. Both original objects were present when each roll began, absent when it ended, and individually removed once before its original expiry. [Exact instance lifecycles](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2c387b29e9c4ae0e9bf28e4d06dc88eb84907f5e/docs/evidence/tabletop-followup-s2/combined-firearm-deeds-tolerance.json)

| Choice | Player consequence |
| --- | --- |
| Preserve two next-shot states and activation pricing | Predictable one-shot consumption in every band. Deadeye can be redundant on a shot that already targets touch AC. |
| Keep the already-paid Deadeye when its AC benefit is redundant | Gives a subsequent qualifying shot any remaining window. Steady Aim still expires or consumes as it does today. A player can carry Deadeye through intervening eligible shots, changing its next-shot meaning. |
| Refund redundant Deadeye or move its debit to the qualifying roll | Avoids charging for redundant AC on the observed near shots. Changes when Grit is available and requires explicit rules for retries, misses, expiry and resource rises between activation and attack. |

**Recommendation** — Preserve the accepted activation cost and both single-shot consumptions. Explain the touch-AC overlap in deed guidance. If the owner wants to preserve the value of an already-paid activation in combined use, retaining the exact Deadeye instance when redundant is the narrowest alternative for a later implementation. [Combined-deed observation](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2c387b29e9c4ae0e9bf28e4d06dc88eb84907f5e/docs/evidence/tabletop-followup-s2/combined-firearm-deeds-tolerance.json)

## NEW-09 · Projectile origin

The probe captured one actual command-attributed projectile each for the production early pistol, early musket and unmodified native heavy crossbow, on a common 17 ft walkable lane. The game camera captured the ready frame and flight frames. The native reader bound each moving view to the command's actual roll and sampled its own launch position at `ProjectileController.CreateView`. Each route used its real weapon model and native level-one base attack bonus. The fixture selected a single attack and used a controlled roll and an additional accuracy bonus.

The released firearm-only `BeforeLaunch` patch is intended to disable renderers on the cloned firearm projectile. In the observed shots the firearm `Arrow` and `Trail` renderers were enabled and active in flight. The captures corroborate that the projectile was visible. The native crossbow supplies a separate positive control for the inherited palm launch and bolt appearance. The timing or identity path that left the firearm renderers enabled remains open. [Released projectile view patch](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/b4c00028a4358ade09fdc0b3dc73d0216113c6eb/src/KingmakerGunslinger/Assets/FirearmProjectileVisualPatch.cs)

| Route | Actual projectile and launch | Visible presentation |
| --- | --- | --- |
| Early pistol | Firearm projectile `adcd3d85c18b4db694420cb443c4da99`, from `Locator_PalmFX_Left`. Its launch was 1.81 m from the muzzle in this capture. | The blue and orange bolt is clearly detached from the pistol muzzle in the first flight panel and moves independently across the next two panels. The offset is visible at this gameplay angle. |
| Early musket | Same firearm projectile and source bone. Its launch was 0.74 m from the muzzle. | The shaft is visible in the second flight panel. The source-to-muzzle separation is measurable and the view tracks the native crossbow control closely. The dark lane makes the separation less conspicuous than the pistol's. |
| Native heavy crossbow | Native projectile `0f083f2598b3e6441992ebadbc0325aa`, also from `Locator_PalmFX_Left`. | The moving native bolt is visible in the same part of the next frames. This control isolates an inherited launch convention. Its model has no authored firearm muzzle marker and the table reports only the live flight. |

The stills preserve the unretouched game pixels within each crop. Render frames and exact native source positions corroborate the presentation finding independently for these two production firearms, their captured poses and this camera angle. Other model and animation routes remain outside the observation. [Visual comparison](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2c387b29e9c4ae0e9bf28e4d06dc88eb84907f5e/docs/evidence/tabletop-followup-s2/projectile-contact-sheet-final-capture.png) · [Native positions, exact roll attribution and frame hashes](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2c387b29e9c4ae0e9bf28e4d06dc88eb84907f5e/docs/evidence/tabletop-followup-s2/firearm-projectile-retry-and-captured-motion.json)

| Choice | Player consequence |
| --- | --- |
| Restore the intended firearm-only renderer suppression | Removes the visible bolt and exposes only the other existing discharge cues. The mechanical projectile can keep its native origin and the crossbow stays visible. Diagnose the suppression path before implementing a correction. |
| Retain the currently observed visible palm-origin presentation | Accepts the visible native-looking bolt and its separation from the weapon. The separation is clearest on the early pistol in the captured angle. |
| Deliberately display the firearm projectile from the authored muzzle | Gives the shot a visible origin on the weapon while retaining the native crossbow's presentation. This needs a firearm-specific presentation path and qualification of each selected hand and weapon pose. |

**Recommendation** — Preserve the released intent to suppress the firearm-only bolt. Diagnose and restore suppression on the pistol first, using the musket and visible native crossbow as controls. If the owner chooses a visible firearm projectile instead, qualify the authored muzzle path as a separate presentation decision.

## DEF-01 · Grit indicators

The accepted [explicit-recipient repair](GUNSLINGER-GRIT-UI-RECIPIENT-REPAIR.md) recorded the shared indicator on Steady Aim even though it requires grit without spending it. Standard Quick Clear, Utility Shot, Startling Shot and Lightning Reload have a requirement without that indicator. The shared count divides current grit into one-grit units. For Deadeye this corresponds to the number of funded one-grit activations, subject to normal eligibility. For Steady Aim it shows available grit units even though arming costs zero and needs at least one remaining grit.

With grit available and the state already armed, Steady Aim reported unavailable at 5 grit. Deadeye remained available at 4 and the second registered activation executed and left 3. At zero grit, both selected requests failed without an ability delivery. The native sessions establish the availability, arming and debit observations. Indicator behavior comes from the accepted recipient and display record. [Steady Aim weapon routes](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/438491a5dba25baa2c652ba6b3e910bcb1d181e4/docs/evidence/tabletop-followup-s2/steady-aim-command-completion.json)

| Choice | Player consequence |
| --- | --- |
| Retain the current recipient set | Keeps the familiar Steady Aim indicator and the existing inconsistency with the other requirement-only deeds. |
| Reserve the count indicator for deeds that debit grit | Gives the count a consistent interpretation. Steady Aim needs a concise requirement label so a zero-grit refusal is understandable. |
| Replace or supplement counts with a dedicated minimum-grit cue | Makes the shared eligibility rule explicit across all requirement-only deeds. Requires a UI contract and coverage for labels, counts and unavailable actions. |

**Recommendation** — Reserve the count indicator for a debit and use requirement wording for Steady Aim. Treat the indicator decision independently of actual eligibility, current debits and the accepted recipient scan repair.

## Reproduction and restoration

- Frozen development package from `b4c00028a4358ade09fdc0b3dc73d0216113c6eb`, purpose `tabletop-s2-firearm-observations`. ZIP SHA-256 `5d88ffd521c4a312f9df7711260f41de57f3a1e550eb50a0e126b30bf6757ffe`. Product DLL SHA-256 `45716cd6502d5d23d18addecd075f23333637d113b9a63ba64bc61ed43397112`, MVID `33ca6a29-18ef-4691-b8ee-ada69e297642`. [Development candidate procedure](DEVELOPMENT-CANDIDATES.md)
- Both observers used source `97c28b9c8608fba017fce6664baf4f5d8bcbb158` and harness DLL SHA-256 `9466224074592d93af9dfd1be8884f25f7fe8bb87ff2023881772c82cbbc1e65`. Session `20261130T141620Z-umm-0.31.1-tabletop-s2-combined-firearm-deeds` passed in 111 s. The native level-one fixture set BAB to 100 and used one lead ball, an explicit natural 19, and natural armor to distinguish ordinary from touch AC. The two large-body rows use native size changes on detached units. [Combined-deed receipt](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2c387b29e9c4ae0e9bf28e4d06dc88eb84907f5e/docs/evidence/tabletop-followup-s2/combined-firearm-deeds-tolerance.json)
- Session `20261130T141840Z-umm-0.31.1-tabletop-s2-firearm-projectile-origin` passed in 85 s. The six-second timeout released the attached reader and restored the camera. A separate drill intentionally failed its first camera restore from the iterator's `finally`. Owned cleanup re-ran restoration and verified the original coordinates and reader release before the next step. All three actual shot routes showed displacement in captured frames 2 and 3, with captures also taken at creation and frame 1. [Projectile, timeout and restore-retry receipt](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2c387b29e9c4ae0e9bf28e4d06dc88eb84907f5e/docs/evidence/tabletop-followup-s2/firearm-projectile-retry-and-captured-motion.json)
- Both runs used the authorized loader-compat copy with Kingmaker 2.1.7b, UMM 0.31.1 and fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`. The product and harness were the active mods. The guard confirmed probe isolation, exact registry readback and owner saves and installation against intake. The evidence index retains earlier attempts and raw record digests, including a prior guarded pistol observation with a 1.55 m offset in its captured pose. [Earlier capture and geometry](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/c8a4d09bf60de252ff20030b3f9a5778e159638b/docs/evidence/tabletop-followup-s2/firearm-projectile-origin.json)

From the unchanged package producer worktree, use the existing guarded session runner with the exact development ZIP and purpose. Set `$producer` to that worktree, `$observer` to the source cited for the chosen probe, `$candidate` to the admitted ZIP and `$harness` to a separate output directory. Set `$session` to either `tabletop-s2-combined-firearm-deeds` or `tabletop-s2-firearm-projectile-origin` to match the selected source.

```powershell
$managed = 'C:/Dev/KingmakerGunslingerLab/game-copies/loader-compat/Kingmaker_Data/Managed'
$fixtures = 'C:/Dev/KingmakerSkipCinematicLab/fixtures'
$scripts = 'scripts/compatibility/loader-compat'
& "$observer/$scripts/Build-LoaderCompatHarness.ps1" `
    -SourceDir "$observer/tools/LoaderCompatHarness" -OutputDir $harness `
    -LoaderReferenceDir "$producer/artifacts/references/loader" -ManagedDir $managed
Copy-Item "$observer/tools/LoaderCompatHarness/Info.json" "$harness/Info.json"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$producer/$scripts/Invoke-LoaderCompatSession.ps1" `
    -SessionFile "$observer/$scripts/sessions/$session.json" -LoaderProfile umm-0.31.1 `
    -CandidateZip $candidate -CandidateDevelopmentPurpose tabletop-s2-firearm-observations `
    -HarnessDir $harness -FixtureDir $fixtures
```
