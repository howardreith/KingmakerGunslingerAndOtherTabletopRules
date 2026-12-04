# Build, package, and publish

## 0.0.201 publication authorization

**Published (completed).** Stable [v0.0.201](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.201) is Latest and not a prerelease. The tag peels to the release commit `2e97c941d4` (PR #254), which was `origin/master` when the publisher ran.

- **Authorization.** On 2026-12-04 the owner accepted Kyton PR #250 through an in-thread Pro review of `81d6291a05`. The owner then wrote: "This is approved. Wait for the turn undead work to be merged and released, then merge it in and start working on merging and release your work."
- **Integration.** PR #253 merged the verified Sprint 4 archive overlay `3dd54e0071` onto v0.0.200 (`25e46a6da2`) as `15f0d214fe`. The overlay holds the source composition `cc21edfc40` of #251, #247, #246, #249 and #250. See [the Sprint 4 owner packet](TABLETOP-S4-FINAL-OWNER-PACKET.md).
- **Release branch.** PR #254 contains:
  - the version metadata, changelog, release notes and the release201 validator, which seals the product to `15f0d214fe`;
  - test-only commit `c40cb20a24`. It updates `expanded-summoning.sprint25-native-evidence-array` for the deferred Kyton recovery's third direct `JArray` write. That test also failed on the accepted Kyton source; behaviour was unchanged.

  The release branch's complete suite passed 3,279/3,279 with repository validation (349 s).
- **Gate.** The publisher's complete suite passed 3,279/3,279 with 0 failures, and the release201 validator passed.
- **Builds.** There were two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references:
  - package SHA-256 `658b75596c5010c4dda27c134763dd02e89a6a96af9afb846aa09e5a8d28aa91`;
  - DLL SHA-256 `985870136a36d963abbeb8ceaa74efb3cfaf8ff0ed0f25886120f32e829c093a`.
- **Reference bundle.** `artifacts/turn-undead-positive-providers/artifacts/turn-private-input/KingmakerGunslinger-private-build-references`, as for v0.0.200.
- **Public download test.** A fresh download of the three assets matched `SHA256SUMS.txt`.
  - The manifest names the release commit `2e97c941d44f230c2ba2a64b60514b2167e4686d` with two deterministic builds and a validated package.
  - The package has one `KingmakerGunslinger` root (464 files).
  - Its `Info.json` reads 0.0.201.
- **Native evidence.** The Sprint 4 native observations belong to their recorded development producers. They ran in disposable game copies and are listed in the owner packet. No session ran on the published bytes, and none ran on the merged master product.
- **Timing.** The publisher run took 695 s.
- **Installation.** No deployment was performed, and the live installation was not touched.

## 0.0.198 publication authorization

**Published (completed).** Stable
[v0.0.198](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.198)
is Latest and not a prerelease. The tag peels to the release commit `7fec1d61d2` (PR #232), which was `origin/master`
when the publisher ran.

- **Gate.** The publisher's complete suite passed 3,218/3,218 with 0 failures, and the release198 validator passed.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references:
  - package SHA-256 `90215b68ef6421d32776ef85cea09897690610554a921c59df89cccd33f3009c`;
  - DLL SHA-256 `456e5380eab685f1f15b49568e754b623ee734ec9cb9839913f2f19bc03ecea1`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.197.
- **Public download test.** A fresh download of the three assets matched `SHA256SUMS.txt`.
  - The manifest names the release commit `7fec1d61d2c3234f7c5d1c51c7bbf8bc8cd7c4a2` with two deterministic builds.
  - The package has one `KingmakerGunslinger` root (458 files).
  - Its `Info.json` reads 0.0.198 with `ManagerVersion` 0.31.1 and `Id` `KingmakerGunslinger`, and its DLL has the hash
    above.
- **Release-branch test correction.** The first complete-suite run on the release branch (`a7fd189bcd`) gave 3,217/3,218.
  - The failing case was `expanded-summoning.alphabetical-phase-capture-dispatch`. It also fails on the accepted Sprint 7
    source `3ebdda17da`, because Sprint 7's `6f2f16ca88` moved the screen-capture decision into
    `ExpandedSummoningNativeProfilePolicy.Sprint32ScreenCaptureAdmitted`, while the test still searched the capture
    helper's source text for the phase name.
  - The behaviour was unchanged: the policy admits the phase.
  - Test-only commit `bc3dd1ff49` checks the decision through the policy and checks that the helper uses it.
  - The repository wrapper and complete suite then passed (3,218/3,218, 344 s), and the product tree stayed equal to
    the qualified candidate `66a0b9c724`.
- **Native check on the published bytes.** Not run. The post-publication check used for earlier releases deploys to the
  live installation, which this authorization did not cover. The release's native evidence is the development candidate
  `66a0b9c724`. Its product tree equals the release's, and it was run in the disposable loader-compat game copy:
  `s7-c3-mechanics` 43/43 and `s7-ghaele-lifecycle` PASS, both restored.
- **Timing.** The publisher run took 708.9 s outer.
- **Installation.** No deployment was performed, and the live installation was not touched.
- **Merges.** PR #231 merged as `72e4a222d3`; release PR #232 as `7fec1d61d2`.

Originally authorized as follows.

On 2026-11-28 Howie accepted the PR #231 qualification (reviewed `785014815d`, archive `785d9e44d1`, development
package `5824c444…c4e8`, DLL `eb5f8f4c…1ca4`) and accepted all five Sprint 7 presentation items ("Those five items
are all accepted"). Then he wrote: "I authorize merging and releasing a new version." PR #231 merged into master as
`72e4a222d3`. No channel was named, so this follows v0.0.197 as the next stable patch, v0.0.198, from master
`72e4a222d3`.

- **Reviewed product.** Master `72e4a222d3`, whose tree equals the PR #231 archive `785d9e44d1`.
  - Two changes since v0.0.197 are included:
    - PR #220, the pinned-loader build contract, merged after v0.0.197;
    - PR #231, which integrates the Sprint 7 parent PR #219 and its recovery children #221–#223.
  - The product change from v0.0.197 (tag target `329ad1b073`) is 25 files, listed and pinned in
    `tools/validate_gunslinger_sprint7_release198.py`:
    - the Nalfeshnee and Salamander assets and their generators;
    - the Sprint 7 presentation, cue and Dust files under `Summoning/` and `Blueprints/`;
    - the Sprint 7 observers under `RuntimeTesting/`;
    - the project file, which carries Sprint 7's compile items and PR #220's pinned-loader targets.
  - The product delta from v0.0.197 under `src/KingmakerGunslinger`, `assets`, `assets-source`, `blueprints` and
    `Directory.Build.props` is exactly those 25 files, in both directions.
  - The merged `src/KingmakerGunslinger` tree `8b04d87830` equals the natively qualified development candidate
    `66a0b9c724`. The candidate's product roots equal the reviewed product exactly.
  - `Info.json` and the UMM 0.31.1 loader pins are unchanged from v0.0.197. The build inputs equal the reviewed product
    (PR #220's contract).
  - Only the three AssemblyInfo version attributes and the Info and props version values change.
  - All 7,935 released identities stay exact and in order, and none is appended.
  - The creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices).
  - v0.0.192's DEF-05 inherited-template policy stays.
  - One static release record is added.
- **Preparation.** On the PR #231 reviewed head `785014815d`, the required focused gates passed: `sprint7-visual`
  25/25 and `loader.production-dll-references-pinned-loader` 1/1. The release-branch repository wrapper and complete
  suite are recorded in the release PR.
- **Native evidence.** On development candidate `66a0b9c724` (package `5824c444…c4e8`), in the disposable loader-compat
  game copy on owner UMM 0.33.0, recorded in
  `docs/missions/sprint7/integration/S7-INTEGRATION-QUALIFICATION-RECORD.md`:
  - `s7-c3-mechanics` `20261128T144025Z`: PASS 43/43, seven required cells, physical restoration true;
  - `s7-ghaele-lifecycle` `20261128T144642Z`: PASS;
  - both completed their transactions and verified restoration.
  - Earlier presentation and audio evidence stays on its producing Sprint 7 candidates (`docs/GUNSLINGER-SPRINT7-RECORD.md`
    §3).
  - Any in-game check of the published bytes is recorded with the publication.
- **Not established.**
  - Controller-mode rendering of the Trample/Overrun window.
  - The released outdoor/bright Ghaele case, and the October Ghaele incident, which remains unexplained.
  - Constructed callback overlap, synthetic callback loss and the injected late Ghaele notification keep their stated
    scope.
  - The disclosures recorded for v0.0.197 still stand. The release notes list the player-facing ones.
- **Publication path.** The ordinary exact-reference publisher runs from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.198.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.197 publication authorization

**Published (completed).** Stable
[v0.0.197](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.197)
is Latest and not a prerelease. The tag peels to the release commit `329ad1b073` (PR #228), which was `origin/master`
when the publisher ran.

- **Gate.** The publisher's complete suite passed 3,192/3,192 with 0 failures, and the release197 validator passed.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references:
  - package SHA-256 `1600c4d3fe4e107319e06faea5e2c8643658b5cfd36b4cd0093d3d1fe6d6f52f`;
  - DLL SHA-256 `dc6a3d1a48730f7b2b7b01f1fecb397dcd3ba8b39cfab7a357bd9fa8d2150670`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.196.
- **Public download test.** A fresh download of the three assets matched `SHA256SUMS.txt`, and the manifest names
  the release commit `329ad1b0738b0060f180df8931d41b3c7fb00430` with two deterministic builds. The package has one
  `KingmakerGunslinger` root (458 files); its `Info.json` reads 0.0.197 with `ManagerVersion` 0.31.1 and `Id`
  `KingmakerGunslinger`, beside the DLL hash above.
- **Native check on the published bytes.** The publisher's primary package, byte-identical to the public asset
  (`1600c4d3…`), was deployed to the live installation through the guarded runtime route (deployment DLL
  `dc6a3d1a…`, loaded mod version 0.0.197). Because this release changes the persistence check, the whole ordinary
  4-launch persistence chain ran on these bytes, one deployment, 887 s with restoration:

  | Phase | Run | Result |
  | --- | --- | --- |
  | prepare | `20261126T2305445749229Z` | PASS 66/66 |
  | module OFF fresh load | `20261126T2308503374323Z` | PASS 175/175 |
  | module ON fresh load + native respec + cleanup | `20261126T2311411685251Z` | **PASS 255/255**, `restored-captures` reports `lifecycle=exact` |
  | fresh-load absence | `20261126T2317595163579Z` | **PASS 8/8** |

  - This also exercises the review follow-up `c28f4efd50` natively: the diagnostic reports `exact` after the
    evaluator ran.
  - Absence continuity: prepare saved at game tick 443,721,950,000; module ON loaded it and its cleanup saved at
    443,722,340,000; `verify-absent` loaded 443,722,340,000.
  - Afterwards the live mod was restored byte-exact from its pre-deploy backup, `Params.xml` and
    `FeatureModules.json` went back to their intake bytes, and all 95 saves equal intake, including
    `KMG_AUTOMATION_WORKING` with its original bytes and mtime.
  - The Nereid qualification scope was not run natively.
  - A no-Kingmaker window was agreed with the three active peer sessions and released afterwards.
- **Timing.** The publisher run took 1,042 s.
- **Installation.** The publisher performed no deployment. The post-publication check deployed temporarily and
  restored the installation exactly.
- **Merges.** PR #227 merged as `f75a9f4569`; release PR #228 as `329ad1b073`.

Originally authorized as follows.

On 2026-11-26, after reviewing PR #227 at `80ddc8a8cb` ("I approve the scoped persistence-test repair"), Howie
wrote: "This is approved. Could you please merge and cut a new release?" The two nonblocking review items (a
lifecycle diagnostic that could read `exact` without an evaluation, and a stale wider-validation sentence) were
committed as `c28f4efd50`, and PR #227 merged into master as `f75a9f4569`. No channel was named, so this follows
v0.0.196 as the next stable patch, v0.0.197, from master `f75a9f4569`.

- **Reviewed product.** Master `f75a9f4569`. The product change from v0.0.196 (tag target `227456ab6f`) is three
  files under `src/KingmakerGunslinger`, listed and pinned in
  `tools/validate_elemental_persistence_coverage_release197.py`:
  - `ElementalRaces/ElementalVisibleTraitPersistencePolicy.cs` (the per-scope coverage contract and evaluator);
  - `RuntimeTesting/ElementalVisibleTraitLifecycleScenario.cs` and `RuntimeTesting/ElementalRacePersistenceScenario.cs`
    (the persistence scenario uses the evaluator and reports its verdict);
  - the product delta from v0.0.196 under `src/KingmakerGunslinger`, `assets`, `assets-source`, `blueprints` and
    `Directory.Build.props` is exactly those three files, in both directions;
  - the merged `src/KingmakerGunslinger` tree is `3e0c3ffcb3`. It differs from the natively tested candidate
    `c9453f9d07` (tree `f8128f70b0`) only in the two RuntimeTesting files changed by the review follow-up
    `c28f4efd50`, which is diagnostic only;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.196;
  - only the three AssemblyInfo version attributes and the Info and props version values change;
  - all 7,935 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - v0.0.192's DEF-05 inherited-template policy stays;
  - one static release record is added.
- **Preparation.** On the PR #227 head `c28f4efd50`, the focused gate `elemental-traits;elemental-race` passed
  45/45 and the complete domain suite passed 3,192/3,192 with 0 failures (103 s). The release-branch repository
  wrapper and complete suite are recorded in the release PR.
- **Native evidence.** On development candidate `c9453f9d07`, recorded in
  `docs/ELEMENTAL-HERITAGE-ABILITY-SCORE-LABEL-REPAIR.md`, one deployment, ordinary scope:
  - persistence prepare 66/66;
  - fresh load with the module OFF 175/175;
  - fresh load with the module ON plus native respec and cleanup 255/255, `lifecycle=exact`;
  - fresh-load absence 8/8 on the cleanup save that sequence wrote.

  The review follow-up `c28f4efd50` was checked offline before publication. The release build was run in the
  game after publication (above).
- **Not established.** The Nereid qualification scope was checked by domain tests only. The disclosures recorded for
  v0.0.196 still stand. The release notes list the player-facing ones.
- **Publication path.** The ordinary exact-reference publisher runs from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.197.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.196 publication authorization

**Published (completed).** Stable
[v0.0.196](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.196)
is Latest and not a prerelease. The tag peels to the release commit `227456ab6f` (PR #225), which was `origin/master`
when the publisher ran.

- **Gate.** The publisher's complete suite passed 3,188/3,188 with 0 failures, and the release196 validator passed.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references:
  - package SHA-256 `d60ccfe50e03012d6ca319042e88cbe6a0a44ef6e09cfdeebbc8ba37181bd680`;
  - DLL SHA-256 `e31a369c0eab33f179712fdd5f594d229d69d9ce90e2db4c0c8385deeb56c554`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.195.
- **Public download test.** A fresh download of the three assets matched `SHA256SUMS.txt`, and the manifest names
  the release commit `227456ab6fefd39c4660c70cbf37430bdca53537` with two deterministic builds. The package has one
  `KingmakerGunslinger` root (458 files); its `Info.json` reads 0.0.196 with `ManagerVersion` 0.31.1 and `Id`
  `KingmakerGunslinger`, beside the DLL hash above.
- **Native check on the published bytes.** The publisher's primary package, byte-identical to the public asset
  (`d60ccfe5…`), was deployed to the live installation through the guarded runtime route. It ran the save-free
  `disposable-elemental-heritage-mechanics` scenario: run `20261126T1636591624524Z`, **PASS 81/81**, 53 s in game,
  106 s with deployment and restoration. The game loaded the DLL above (`KingmakerGunslinger 0.0.196`, MVID
  `9f7af3cb-ab96-43bb-b359-23435a0c821e`).
  - The scenario covers all 12 heritage sets' racial labels through the native PC and console methods, the four
    transition sequences, the Dwarf native-race control and the Enhancement case.
  - Afterwards the live mod was restored byte-exact from its pre-deploy backup, `Params.xml` went back to its
    intake bytes, and the lock was released.
  - The creator, respec and persistence scenarios ran on the development candidates and were not repeated on the
    published bytes.
  - A no-Kingmaker window was agreed with the two active peer sessions and released afterwards.
- **Timing.** The publisher run took 1,009 s.
- **Installation.** The publisher performed no deployment. The post-publication check deployed temporarily and
  restored the installation exactly.
- **Merges.** PR #224 merged as `b112793982`; release PR #225 as `227456ab6f`.

Originally authorized as follows.

On 2026-11-26, after approving PR #224 at `65a6a40367` ("approved for the focused repair"), Howie wrote: "I think
this is ready for a merge and release of a new version. Could you please perform that?" The two nonblocking record
corrections from that approval were committed as `f5c4fe9f5d`, and PR #224 merged into master as `b112793982`. No
channel was named, so this follows v0.0.195 as the next stable patch, v0.0.196, from master `b112793982`.

- **Reviewed product.** Master `b112793982`. The product change from v0.0.195 is eleven files under
  `src/KingmakerGunslinger`, listed and pinned in `tools/validate_elemental_heritage_labels_release196.py`:
  - `ElementalRaces/ElementalRacialBonusDisplay.cs` (the label repair) and its project entry;
  - ten observer files under `RuntimeTesting/` (native label, creator panel, sheet totals, respec and persistence
    checks) and their project entries;
  - the product delta from the v0.0.195 tag target under `src/KingmakerGunslinger`, `assets`, `assets-source`,
    `blueprints` and `Directory.Build.props` is exactly those eleven files, in both directions;
  - the merged `src/KingmakerGunslinger` tree `469cd49484` equals the natively tested development candidate
    `a49dffd66c`;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.195;
  - only the three AssemblyInfo version attributes and the Info and props version values change;
  - all 7,935 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - v0.0.192's DEF-05 inherited-template policy stays;
  - one static release record is added.
- **Preparation.** The complete domain suite on the PR #224 head `f5c4fe9f5d` passed 3,188/3,188 with 0 failures
  (88 s). The release-branch repository wrapper and complete suite are recorded in the release PR.
- **Native evidence.** On development candidates, recorded in `docs/ELEMENTAL-HERITAGE-ABILITY-SCORE-LABEL-REPAIR.md`.
  Baseline `adcba2f314` reproduced the defect. Final candidate `a49dffd66c` results:
  - heritage mechanics 81/81;
  - Sylph native respec 12/12;
  - persistence prepare 66/66;
  - fresh load with the module OFF 175/175;
  - fresh load with the module ON plus native respec 254/255, with all label assertions passing and one pre-existing
    trait-set capture check failing (unchanged since v0.0.120).

  The release build was run in the game after publication (above).
- **Not established.** The console screen in controller mode was not rendered. The Ifrit, Oread and Undine creator
  and respec routes were not run. `elemental-race-persistence-verify-absent` did not run on the final candidate. The
  rolled creator route still pins Dice Roller 0.1.2. The release notes list the player-facing ones.
- **Publication path.** The ordinary exact-reference publisher runs from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.196.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.195 publication authorization

**Published (completed).** Stable
[v0.0.195](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.195)
is Latest and not a prerelease. The tag peels to the release commit `ef0e1fe15d` (PR #217), which was `origin/master`
when the publisher ran.

- **Gate.** The publisher's complete suite passed 3,188/3,188 with 0 failures, and the release195 validator passed.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references:
  - package SHA-256 `456d504ddde0ad3d0bb41a7dc141848a99feeee83d9665db9eeadcd95c359444`;
  - DLL SHA-256 `3ef052ea441af368381b1cea7d2ee7acaa813000986de8644430ff63ee1d6a6b`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.194.
- **Public download test.** A fresh download of the three assets matched `SHA256SUMS.txt`, and the manifest names
  the release commit `ef0e1fe15d59fc6f04ef4956337690f14de3c528` with two deterministic builds. The package has one
  `KingmakerGunslinger` root (458 files); its `Info.json` reads 0.0.195 with `ManagerVersion` 0.31.1 and `Id`
  `KingmakerGunslinger`, beside the DLL hash above.
- **Native check on the published bytes.** The downloaded public package ran in the disposable loader-compat game
  copy on Unity Mod Manager owner profile **0.33.0** through master's runner, with the harness built from the merged
  master (`04c9d1d44ecd54c29f488eef0e0d60ca14a628f9e62a77b7277c25e12033cfa`). The game loaded the DLL above
  (`KingmakerGunslinger 0.0.195`) in every launch. Both sessions passed, each with the registry readback matching the
  verified backup (`verified`), owner files unchanged (95 saves, installation unchanged), no host conflict, the lease
  completed and every lock released:
  - `20261123T224258Z-owner-0.33.0-d1-lim01-protected` (summary `a2b5cdd9…2162`, product alone): **PASS 3/3**, 260 s
    (seed 86 s, reconcile 75 s, fresh reload 74 s). The LIM-01 retired rows and the ambiguous materialized copies
    behave as on the D1 candidate.
  - `20261123T224748Z-owner-0.33.0-risk02-bf-restore` (summary `8cc20339…a317`, with Call of the Wild 1.14.4c-2.1):
    **PASS 3/3**, 312 s (create 91 s, reload 102 s, final 102 s). The dismissed caster's Powerful Change keeps its
    exact increase through a fresh load, and removal forgets the record, through the A2 Brown-Fur persistence code.

  These two sessions also exercise the combined product (Sprint 6 with v0.0.194's Bag of Tricks change), which no
  development candidate contained. The other Sprint 6 sessions (A1, A2, C1 to G1-R, D2, D3) ran on their own
  development candidates and were not repeated on the published bytes. A no-Kingmaker window was agreed with the two
  active peer sessions and released afterwards.
- **Timing.** The publisher run took 1,046 s.
- **Installation.** The installed mod was not touched; the publisher performed no deployment.
- **Merges.** PRs #198 to #216 merged bottom-up (PR #216 as `ee4df4e442`); release PR #217 as `ef0e1fe15d`.

Originally authorized as follows.

On 2026-11-23, after the Sprint 6 disposition review of PR #216, Howie wrote: "This is accepted. Please merge this and
all other sprint 6 PRs and cut a new release once they are all merged." The 16 stacked Sprint 6 pull requests #198 to
#216 were marked ready and merged bottom-up into master as merge commits, ending with PR #216 as `ee4df4e442`. No
channel was named, so this follows v0.0.194 as the next stable patch, v0.0.195, from master `ee4df4e442`.

- **Integration.** The stack forked from `dfc182aee7` (v0.0.193 records); master had moved to v0.0.194 (`06abcc775e`).
  Four branches conflicted with master in one line of the loader-compat harness (the condition-admission check in
  `tools/LoaderCompatHarness/ReproductionConditions.cs`, which Bag of Tricks' weight conditions and the Sprint 6 probes
  both extended). Master was merged into each of them with an ordinary merge commit that keeps both admissions: A1
  `4ce996e6bb` (#198), A2 `0305588ea6` (#200), C2a `49cd72f151` (#206) and D3 `c6b3bee751` (#215). No history was
  rewritten. The merged master tree equals the reviewed stack top `94233cf750` merged with `06abcc775e` under the same
  resolution.
- **Reviewed product.** Master `ee4df4e442`. Each story was accepted in manual review at its own head
  (`docs/GUNSLINGER-SPRINT6-DISPOSITION.md`). The product change from v0.0.194 is seventeen files under
  `src/KingmakerGunslinger`, listed and pinned in `tools/validate_gunslinger_sprint6_release195.py`:
  - the product delta from the v0.0.194 tag target under `src/KingmakerGunslinger`, `assets`, `assets-source`,
    `blueprints` and `Directory.Build.props` is exactly those seventeen files, in both directions, and the accepted
    Sprint 6 product change from the fork is the same seventeen;
  - sixteen are byte-identical to the accepted Sprint 6 source `5fdc422265`, which is the accepted D1 candidate
    `634a6efdd3` plus one comment-only change (checked to touch only comment lines); the project file is v0.0.194's
    plus exactly the four Sprint 6 compile entries;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.194 and the reviewed master;
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,935 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - v0.0.192's DEF-05 inherited-template policy stays;
  - one static release record is added.
- **Owner-authorized test pin refresh.** The complete domain suite on the release branch passed 3,186 of 3,188. The two
  failures were `model-d.RegionalEasternAndNamedLootUnchanged` (the vendor-spec slice of
  `EasternWeaponCampaignBlueprints.cs`) and `model-d.RegionalSpearsAndNamedLootUnchanged`
  (`ElvenBranchedSpearCampaignBlueprints.cs`). Each pin still equalled its v0.0.194 file; D1 (`634a6efdd3`) deliberately
  rewrote only comments in both (vendor data unchanged), and its focused gate did not select these tests. On 2026-11-23
  Howie chose "Refresh pins, then release": those two pins in `tests/KingmakerGunslinger.DomainTests/ModelDVendorTests.cs`
  now read the merged files' hashes. No other pin changes.
- **Preparation.** On the release branch, the repository wrapper (dispatched to the release195 validator, PASS) and
  the complete suite (3,188/3,188, 0 failures, with the owner-authorized pin refresh) took 476 s. The loader-compat
  harness built from the merged master compiles (`04c9d1d44ecd54c29f488eef0e0d60ca14a628f9e62a77b7277c25e12033cfa`).
- **Native evidence.** Development candidates per checkpoint, as recorded in the disposition and the checkpoint records,
  in the disposable loader-compat game copy on UMM owner profile 0.33.0. Every Sprint 6 candidate was built on the
  v0.0.193 base and so lacks v0.0.194's Bag of Tricks change; earlier owners were not requalified on the final D1
  package. No session ran on the merged master product. The release build is run in the game after publication, and
  the result is added here.
- **Not established.** REP-05 and REP-06 stay blocked and unattributed; LIM-02's authentic pre-fix-save qualification
  is unexecuted; LIM-03 is qualified only on an induced route; VER-02 stays open with G5 fixture-blocked; turn-based
  mode, other loader versions and profiles, downgrade and the other unexecuted cases in the disposition stand. The
  release notes list the player-facing ones.
- **Publication path.** The ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.195.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.194 publication authorization

**Published (completed).** Stable
[v0.0.194](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.194)
is Latest and not a prerelease. The tag peels to the release commit `805f9d59a1` (PR #201), which was `origin/master`
when the publisher ran.

- **Gate.** The publisher's complete suite passed 3,166/3,166 with 0 failures, and the release194 validator passed.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references:
  - package SHA-256 `0e894ceb871a91a0105f05c08ce3feeaba5f6ebecead15be432e88aa10c1b8e6`;
  - DLL SHA-256 `07214501757b1df026d462a90b3512919260ed0e7f814117299a7be6e19b1f35`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.193.
- **First publisher attempt.** The first run refused after 169 s, before building or publishing, with "No running game
  permitted for source-only tests". A peer session had started a loader-compat game in the meantime. No tag, release
  or asset was created. After the peer granted a no-Kingmaker window, the second run published.
- **Public download test.** A fresh download of the three assets matched `SHA256SUMS.txt`, and the manifest names
  the release commit `805f9d59a14733170a07ce1d016e1df6647c79c1` with two deterministic builds. The package has one
  `KingmakerGunslinger` root (458 files); its `Info.json` reads 0.0.194 with `ManagerVersion` 0.31.1 and `Id`
  `KingmakerGunslinger`, beside the DLL hash above.
- **Native check on the published bytes.** The downloaded public package ran in the disposable loader-compat game
  copy on Unity Mod Manager **0.31.1.0** through master's runner with the full `bag-of-tricks-no-item-weight.json`
  session, Bag of Tricks 1.16.4 (`d0362659…a0e6`) and Call of the Wild 1.14.4c-2.1. The harness was built from
  master (source unchanged since `c4e1259457`): `e5287daa74759a9fd09aaa80026a2850ce30bab6606f2a1ba2d46e15c5c9ff0a`.
  The game loaded the DLL above (version 0.0.194) in every launch. Session
  `20261122T180014Z-umm-0.31.1-bag-of-tricks-no-item-weight` (summary `f761a78f…3ee8`, lease
  `runtime-20261122T180014Z-a68b3abe…`): **PASS 6/6**, exit 0, 665 s.
  - Launch 1 (104 s): the reporter's modules set through real panel clicks; No Item Weight turned on through Bag of
    Tricks' own settings.
  - Launch 2 (163 s, `harness-result.json` `deb484f1…6b97`), setting on at startup:
    - initialization completed with Magic Circle and Teleportation published, and the Longspear donor unchanged;
    - the census passed on and live-off;
    - real items, including stacks, armor, the Test Musket and repair kits, read 0 and followed the in-inventory
      toggles, including items added in each state;
    - the fixture was saved;
    - the new sorcerer's Summon Monster I summon and the residue check passed.
  - Launch 3 (118 s): the saved fixture reloaded with the setting on.
  - Launch 4 (70 s): a wrong stored spear weight failed startup with
    `weight [owned-field]: expected=10 actual=0 donor=9; getter not read (runtime setting); fields only`.
  - Launch 5 (71 s): a wrong live spear reach failed startup with `attack-range [effective-getter]`.
  - Launch 6 (124 s), setting off at startup: the same fixture reloaded with normal weights, and the complementary
    toggles, prices and tooltips passed, with no runtime-override line.
  - Restoration: the registry readback matched the verified backup (`verified`), owner files were unchanged (95
    saves), no host conflict was observed, the lease completed, and every lock was released. A no-Kingmaker window
    was agreed with the one active peer session and released afterwards.

  The Bag of Tricks-absent session ran on the development candidate of the same product source and was not repeated
  on the published bytes.
- **Timing.** The successful publisher run took 988 s.
- **Installation.** The installed mod was not touched; the publisher performed no deployment.
- **Merges.** PR #199 merged as `8f36604fb6`; release PR #201 as `805f9d59a1`.

Originally authorized as follows.

On 2026-11-22, after the owner review of PR #199 with ChatGPT, Howie accepted the lab-restoration scope exception and
wrote: "This is accepted. Please merge and cut a release." PR #199 (Bag of Tricks No Item Weight compatibility) was
marked ready and merged as `8f36604fb6`. No channel was named, so this follows v0.0.193 as the next stable patch,
v0.0.194, from master `8f36604fb6`.

- **Reviewed product.** Master `8f36604fb6`. Its `src/KingmakerGunslinger` tree is
  `d9167aadf5771140f400296f45f8b95ebff56c80`, identical to the reviewed PR head `43b4ec4711` and to the natively
  tested development candidate `c4e1259457e0`. The product change from v0.0.193 is thirteen files, listed and pinned
  in `tools/validate_bag_of_tricks_no_item_weight_release194.py`:
  - the product delta from the v0.0.193 tag target under `src/KingmakerGunslinger`, `assets`, `assets-source`,
    `blueprints` and `Directory.Build.props` is exactly those thirteen files, in both directions;
  - the reviewed product tree is the natively tested one;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.193 and the reviewed master;
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,935 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - v0.0.192's DEF-05 inherited-template policy stays;
  - one static release record is added.
- **Owner-authorized test pin refresh.** The complete domain suite on the reviewed PR head (product identical to
  master `8f36604fb6`) passed 3,165 of 3,166. The one failure was `model-d.ItemIdentityEconomicsEnchantmentsAndCraftingUnchanged`,
  which pins five product files PR #199 changed deliberately: `ProductionFirearmBlueprints.cs`,
  `MagicFirearmBlueprints.cs`, `BasicAmmunitionBlueprints.cs`, `EasternWeaponBlueprints.cs` and
  `ElvenBranchedSpearBlueprints.cs`. Each pin still equalled its v0.0.193 file. PR #199's focused gate did not select
  this test. On 2026-11-22 Howie chose "Refresh pins, then release": those five pins in
  `tests/KingmakerGunslinger.DomainTests/ModelDVendorTests.cs` now read the merged files' hashes. No other pin changes.
- **Preparation.** On the release branch, the repository wrapper (dispatched to the release194 validator, PASS) and
  the complete suite (3,166/3,166, 0 failures, with the owner-authorized pin refresh) took 646 s.
- **Native evidence.** Development candidate `c4e1259457e0` (package `c2f6a95d…fca52`, DLL `d31be89b…42c2`) in the
  disposable loader-compat game copy on UMM 0.31.1 with the real Bag of Tricks 1.16.4, as recorded in
  `docs/BAG-OF-TRICKS-NO-ITEM-WEIGHT-COMPATIBILITY.md`:
  - the published v0.0.193 package reproduces the failure with No Item Weight on (baseline `20261122T143947Z`);
  - the candidate starts with the setting on and the reporter's modules; all 213 item identities read 0 on and their
    normal weights off, real instances and stacks follow live toggles, save/reload works both ways, and the new
    sorcerer's Fire Beetle summon succeeds (`20261122T161435Z`, 6/6);
  - Bag of Tricks absent keeps normal weights, prices and tooltips (`20261122T155547Z`, 3/3).

  The release build differs from that candidate by version metadata and build stamps. It is run in the game after
  publication, and the result is added here.
- **Accepted exception.** Exact restoration of the disposable lab to its pre-mission live configuration was not
  demonstrated; the owner installation, saves and registry were verified. The owner accepted this on 2026-11-22.
- **Not established.** The reporter's full installation and raw log; byte identity with the reporter's Bag of Tricks
  copy; rendered tooltip text.
- **Publication path.** The ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.194.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.193 publication authorization

**Published (completed).** Stable
[v0.0.193](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.193)
is Latest and not a prerelease. The tag peels to the release commit `527f7e2fba` (PR #196), which was `origin/master`
when the publisher ran.

- **Preparation.** On the release branch at `4d8848d328`, the repository wrapper (dispatched to the release193
  validator, PASS) and the complete suite (3,163/3,163, 0 failures, with the owner-authorized pin refresh) took 461 s.
- **Gate.** The publisher's complete suite passed 3,163/3,163 with 0 failures, and the release193 validator passed.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references:
  - package SHA-256 `e51546a874fe33d8e5b14f2d04df81f8c5b936d8243999089f36f4935a1b9e70`;
  - DLL SHA-256 `78ac14eed465a1b8eefe6b2bfe2093d00145cfad988f3080c2bfd460a5c5f429`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.192.
- **Public download test.** A fresh download of the three assets matched `SHA256SUMS.txt`, and the manifest names
  the release commit `527f7e2fba36d92ecc80ebd98be3267c287e6d58`. The package has one `KingmakerGunslinger` root (458
  files); its `Info.json` reads 0.0.193 with `ManagerVersion` 0.31.1 and `Id` `KingmakerGunslinger`, beside the DLL
  hash above.
- **Native check on the published bytes.** The downloaded public package ran in the disposable loader-compat game
  copy on Unity Mod Manager **0.31.1.0** through master's runner (identical to the reviewed `f221553dee`), with
  harness `494dadf97e95c4b3170eca048b566bee36573ca168eba839f5ca8d8ac1d1d471` (harness source unchanged on master), and
  the game loaded the DLL above (version 0.0.193) in both launches. Session
  `20261122T073427Z-umm-0.31.1-spear-bootstrap-simulated-leased` (summary `2929a51c…ee05`, lease
  `runtime-20261122T073427Z-b414ca60…`): **PASS**, exit 0.
  - Launch 1 (73 s): under the simulated 15 ft / Polearms Longspear donor mutation, startup completed with the
    intended spear profile.
  - Launch 2 (73 s, `harness-result.json` `a46a66fc…b835`): an invalid owned profile failed with `1 of 18 checks
    failed` and its diagnostic once. Longspear, Longsword, Greataxe and Heavy Crossbow each took 25 price queries
    and 25 tooltip fills at 1, 4, 5 and 13 gp with 0 throws and one unavailable-state warning. The native Summon
    Monster I summon and the residue check passed.
  - Restoration: the registry readback matched the verified backup (`verified`), owner files were unchanged (95
    saves), no host conflict was observed, the lease completed and every lock and the journal were released.

  The other recorded sessions (R7, P7 and the earlier ones) ran on development candidates of the same product source
  and were not repeated on the published bytes. A no-Kingmaker window was agreed with the one active peer session.
- **Timing.** The publisher run took 971 s.
- **Installation.** The installed mod was not touched; the publisher performed no deployment.
- **Merges.** PR #195 merged as `3beaeb83ed`; release PR #196 as `527f7e2fba`.

Originally authorized as follows.

On 2026-11-22, after the manual review of PR #195 by Howie and ChatGPT, Howie wrote: "This is approved. Please merge
this and cut a new release." PR #195 (the spear startup, summoning and weapon-tooltip repair) was marked ready and
merged as `3beaeb83ed`. No channel was named, so this follows v0.0.192 as the next stable patch, v0.0.193, from master
`3beaeb83ed`.

- **Reviewed product.** Master `3beaeb83ed`. Its `src/KingmakerGunslinger` tree is
  `c948a78d1c6b3d56bb43a92a248da72e199d068e`, identical to the reviewed PR head `3cfb497cc0` and to the natively
  tested development candidate `4e0ac475aabc`. The product change from v0.0.192 is eight files, listed and pinned in
  `tools/validate_spear_bootstrap_tooltip_repair_release193.py`:
  - the product delta from the v0.0.192 tag target under `src/KingmakerGunslinger`, `assets`, `assets-source`,
    `blueprints` and `Directory.Build.props` is exactly those eight files, in both directions;
  - the reviewed product tree is the natively tested one;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.192 and the reviewed master;
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,935 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - v0.0.192's DEF-05 inherited-template policy stays;
  - one static release record is added.
- **Owner-authorized test pin refresh.** The complete domain suite on the reviewed master fails one test,
  `model-d.ItemIdentityEconomicsEnchantmentsAndCraftingUnchanged`, which pins
  `src/KingmakerGunslinger/Blueprints/ElvenBranchedSpearBlueprints.cs` to its v0.0.192 hash `bc2199650c42…19d9`.
  PR #195 changed that file deliberately (the explicit owned spear profile and its validation). PR #195's focused
  gate (`-Filter elven-branched-spear`) did not select this test. On 2026-11-22 Howie chose "Refresh pin, then
  release": that one pin in `tests/KingmakerGunslinger.DomainTests/ModelDVendorTests.cs` now reads the merged file's
  hash `e37bcc481afba97fb147c04fdeb52d4da5e8aeac974db47812d91a8a9baa92e8`. No other pin changes. Before the refresh,
  3,162 of 3,163 tests passed on master `3beaeb83ed` (wrapper skipped, because the frozen release192 validator rejects
  any post-0.0.192 product by design).
- **Native evidence.** Development candidate `4e0ac475aabc` (package `253fbe43…3518`, DLL `6b2696c7…7049f`) in the
  disposable loader-compat game copy on UMM 0.31.1, as recorded in `docs/SPEAR-BOOTSTRAP-TOOLTIP-REPAIR.md`:
  - the published v0.0.192 package reproduces the cascade under the simulated donor mutation (B10);
  - the candidate starts under that mutation, and an invalid owned profile fails with its single diagnostic while
    ordinary prices and tooltips stay native (S10; session M on the final runner, with verified registry restoration);
  - the Fire Beetle summon passes on the reporter-shaped four-mod stack (R7);
  - the spear and the 22 gp battered pistol persist across a fresh process with Gunslinger off (P7).

  The release build differs from that candidate by version metadata and build stamps. It is run in the game after
  publication, and the result is added here.
- **Not established.** The reporter's exact failing predicate and the interfering modification in their 43-mod
  installation remain unidentified. The repair is supported against the established failure mechanism; the
  reporter's exact installation remains unverified.
- **Publication path.** The ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.193.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.192 publication authorization

**Published (completed).** Stable
[v0.0.192](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.192)
is Latest and not a prerelease. The annotated tag peels to the release commit `f1304d05f5` (PR #192), which was
`origin/master` when the publisher ran.

- **Preparation.** On the release branch: the repository wrapper (dispatched to the release192 validator, PASS) and
  the complete suite (3,148/3,148, 0 failures, with the owner-authorized pin refresh) took 426 s.
- **Gate.** The publisher's complete suite passed 3,148/3,148 with 0 failures.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references:
  - package SHA-256 `936f3571a5f948911b410e6e39134629b60d0fc469d0cd6347d88971af072d69`;
  - DLL SHA-256 `0eff2af36f15e6986e8f0f18c07e8544d2b4ad5f0b82368d1f22625cfc2ab96f`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.191.
- **Public download test.** A fresh download of the three assets matched `SHA256SUMS.txt`.
- **Native check on the published bytes.** The downloaded public package ran in the disposable loader-compat game copy
  on Unity Mod Manager 0.33.0 with harness `c47e7f14d48edac88740b4c9bf1841e805c45a88043dc162789b4c86dbc1b089` (harness
  source unchanged on master), and the game loaded the DLL above (version 0.0.192). Session
  `20261120T174116Z-owner-0.33.0-risk06-trample-ai`: **PASS, 28 of 28**, the same cells as the RISK-06 qualification
  (ownership and shared brain, 32-output route inventory, owned Trample selected and executed in real time and turn
  based with same-round suppression and later-round reuse, the ordinary attack kept in the five refusal cells, death
  mid-Trample). Owner saves and installation unchanged; registry restored. The pointer driver recorded 1,432 failed
  pointer reads and 559 displacements during this session (it re-parked the pointer each time); the verdict is
  recorded as observed. Only this one session ran on the published bytes; the other stories' sessions ran on their
  own development candidates.
- **Timing.** The publisher run took 899 s.
- **Installation.** The installed mod was not touched; the publisher performed no deployment.
- **Merges.** PRs #169 to #191 merged bottom-up (PR #191 as `5d297cfe4a`); release PR #192 as `f1304d05f5`.

Originally authorized as follows.

On 2026-11-20 Howie sent the Sprint 5 closure review (S5 T6 accepted at `9d2f5e7c4f`; Sprint 5 closure approved) and
wrote: "I think we can wrap up sprint 5. ... Just merge, push, close, and cut a release of what we've achieve so far."
The Sprint 5 closure was recorded (`88212ecc77`, `docs/GUNSLINGER-SPRINT5-CLOSURE.md`), and the 23 stacked remediation
pull requests #169 to #191 (Sprints 3 to 5) were merged bottom-up into master, ending with PR #191 as `5d297cfe4a`. No
channel was named, so this follows v0.0.191 as the next stable patch, v0.0.192, from master `5d297cfe4a`.

- **Reviewed product.** Master `5d297cfe4a`, content-identical to the Sprint 5 closure head `88212ecc77`. Each story
  was accepted in principal review at its own head; the product delta from v0.0.191 is 105 files under
  `src/KingmakerGunslinger`, `assets-source` and `blueprints` (34 of them the in-product runtime test runner),
  listed and pinned in `tools/validate_gunslinger_remediation_release192.py`:
  - the product delta from the v0.0.191 tag target is exactly those files, in both directions;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.191 and the reviewed master;
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay in order; the only change is the owner-authorized INT-07 Gunsmith's Kit note
    at position 206; exactly two identities are appended (the Mastodon Trample AI action and its brain);
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - the DEF-05 obligation: v0.0.191's twelve-name inherited-template list is replaced by the graph-derived policy;
  - one static release record is added.
- **Owner-authorized test pin refresh.** The complete domain suite on the reviewed master fails one test,
  `model-d.ItemIdentityEconomicsEnchantmentsAndCraftingUnchanged`, which pins
  `src/KingmakerGunslinger/Blueprints/ProductionFirearmBlueprints.cs` to its 0.0.142 hash; RISK-01 (`0c0a211e62`, S4
  T5, accepted) changed that file deliberately to contain the legacy Advanced Revolver. On 2026-11-20 Howie chose
  "Refresh pin, then release": that one pin in `tests/KingmakerGunslinger.DomainTests/ModelDVendorTests.cs` now reads
  the accepted file's hash `7308f208f7741e177e3607af0bd16c8f2f468b1567ca141fc719782505992f78`. No other pin changes.
- **Release obligations carried and discharged here.** The release notes state that v0.0.128's "Recovery alone grants
  no new order" is superseded (POL-01); the validator accounts for the INT-07 note correction and for DEF-05 replacing
  the name list.
- **Native evidence.** Development candidates per story, as recorded in the Sprint 4 and Sprint 5 closures and the
  story records. No session ran on the merged master product. The release build is run in the game after publication
  and the result is added here.
- **Not established.** Every story's recorded limitation stands; the release notes list the player-facing ones.
- **Publication path.** The ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.192.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.191 publication authorization

**Published (completed).** Stable
[v0.0.191](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.191)
is Latest and not a prerelease. The annotated tag `360478b00e` peels to the release commit `3e13965d9d`,
which was `origin/master` when the publisher ran.

- **Preparation.** On the release branch, the repository wrapper (dispatched to the release191 validator, PASS) plus
  the complete suite (2,993/2,993, 0 failures) took 736 s.
- **Gate.** The publisher's complete suite passed 2,993/2,993 with 0 failures.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references
  produced identical archives:
  - package SHA-256 `c09ca6255feefe6c547d051ab3cf3ead8bc918402d7488f077efa0ac5d2e7fbb`;
  - DLL SHA-256 `7c3b0324f40e32b0a476c24e9e66a63a2ecefd8908dc3902bed8ec81a5d87287`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.190.
- **Public download test.** A fresh download of all three assets matched `SHA256SUMS.txt`, and the manifest
  names the release commit `3e13965d9dfda843a18e19758e4689e3d3d95e91`. The embedded `Info.json` reads 0.0.191 with
  `ManagerVersion` 0.31.1 and `Id` `KingmakerGunslinger`, alongside the DLL hash above (458 files).
- **Native check on the published bytes.** After publication, the downloaded public package ran in the disposable
  loader-compat game copy on Unity Mod Manager 0.33.0, with the harness built from master `3e13965d9d`, and the game
  loaded the DLL above. All three sessions passed:
  - `gunslinger-grit-ui-recipients` (`20261115T191036Z`, seven launches): with unassigned text resolving to null,
    initialization completes, the Gunslinger is published once, the class screen lists it once and its toggle selects
    it, and native creation commits one; exactly the 24 audited abilities carry the grit contract; the pass reads no
    ability description; a repeat returns 22 and replaces nothing; five malformed recipient lists are refused.
  - `gunslinger-grit-spending` (`20261115T191716Z`, five launches): the indicator count and no-op Spend, Deadeye,
    Dead Shot, Expert Loading and both Slinger's Luck variants.
  - `named-spear-buffs` (`20261115T192229Z`, two launches): the spear combat scenario and the eight timed buffs.

  The owner's saves and installation were unchanged and the registry settings restored after each. The release notes
  say the release build is checked after publication; this is that check. The other disclosures in the notes stand:
  the reporting installation was not reproduced, Gunslinger's Dodge has no passing spend check, the Pistolero deeds
  scenario was not run on the published bytes (one of its damage assertions is intermittent, cause not established),
  and the three hidden summoning abilities still have no stored description.
- **Timing.** The publisher run took 910 s.
- **Installation.** The installed mod is untouched and still reads 0.0.140; the publisher performed no
  deployment.
- **Merges.** PR #166 merged as `b8ba915d36`; release PR #167 as `3e13965d9d`.

Originally authorized as follows.

On 2026-11-15 Howie sent the review of PR #166 and wrote: "Please address the minor issues identified, then merge this
and cut a new release. Thank you." The review's two corrections were made on the PR branch (`e99888c4ad`), and PR #166
(the grit UI recipient repair for the second missing Gunslinger class report) was merged as `b8ba915d36`. No channel
was named, so this follows v0.0.190 as the next stable patch, v0.0.191, from master `b8ba915d36`.

- **Reviewed product.** Master `b8ba915d36`. PR #166 was reviewed at `21387ac767`; the review follow-ups, which touch
  only the test harness, a session description and the records, landed in `e99888c4ad`. The release also carries the
  two named Elven Branched Spear buff changes that were merged after v0.0.190 at the owner's direction and held for
  this release: PR #164 (`30e9fdf68b`, effect links on all eight named-spear buffs and Boughkeeper's icon) and PR #165
  (`ce3d0be334`, the spear icon on the three visible penalty buffs). The product change from v0.0.190 is six files,
  listed in `tools/validate_grit_ui_recipient_release191.py`, which pins it:
  - the product delta from the v0.0.190 tag target under `src/KingmakerGunslinger`, `assets`, `assets-source`,
    `blueprints` and `Directory.Build.props` is exactly those six files;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.190 and the reviewed master;
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - the disclosed inherited-template membership still equals v0.0.190's twelve keys;
  - one static release record is added.
- **Offline evidence.** At `4acb7055c9` (the same product source as the reviewed master), the complete domain suite
  passed 2,993/2,993 and the development candidate build passed its validation and strict package validation.
- **Native evidence.** Development candidate `4acb7055c92c` (DLL `4611260e...`) ran in the disposable loader-compat
  game copy on Unity Mod Manager 0.33.0, with the published v0.0.190 package failing the same launches. See
  `docs/GUNSLINGER-GRIT-UI-RECIPIENT-REPAIR.md` for the sessions, and `reports/boughkeeper-buff-icon/` for the
  named-spear checks. The release build differs from that candidate by version metadata and build stamps. It is run
  in the game after publication and the result is added here.
- **Not established.** Which ability failed on the reporting installation and what makes text resolve to null there.
  The reporter's setup was not reproduced. Gunslinger's Dodge has no passing spend check, and one Pistolero damage
  assertion is intermittent on the candidate with its cause not established.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.191.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.190 publication authorization

**Published (completed).** Stable
[v0.0.190](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.190)
is Latest and not a prerelease. The annotated tag `40ef1191c0` peels to the release commit `27244257b1`,
which was `origin/master` when the publisher ran.

- **Gate.** The complete suite passed 2,991/2,991 with 0 failures.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references
  produced identical archives:
  - package SHA-256 `1f1f31fa161ea251396733f6ee45d6f7df20930f89431a4c9d91771bd4446de6`;
  - DLL SHA-256 `88ab89933746fb1072a0b1c68ddad8a105320d911cccc202204c97fe0bc3df9c`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.189.
- **Public download test.** A fresh download of all three assets matched `SHA256SUMS.txt`, and the manifest
  names the release commit `27244257b1ba6f823f999611bd28cecbb1d329fb`. The embedded `Info.json` reads 0.0.190 with
  `ManagerVersion` 0.31.1 and `Id` `KingmakerGunslinger`, alongside the DLL hash above (458 files).
- **Native check on the published bytes.** After publication, the downloaded public package ran in the disposable
  loader-compat game copy on Unity Mod Manager 0.33.0, and the game loaded the DLL above. All three sessions passed:
  `gunslinger-missing-class` (`20261115T070459Z`, six launches), `gunslinger-missing-class-screens`
  (`20261115T071116Z`, three launches) and `gunslinger-missing-class-shared-mods` (`20261115T071504Z`, two launches).
  The owner's saves and installation were unchanged and the registry settings restored after each. The published
  release notes were written before this run and still say the released build was not run in the game; that
  statement is now out of date. The other disclosures in the notes stand: the reporting installation was not
  reproduced, the buffs were not armed through their abilities or spent in combat, and the other buffs built without
  effect links are unchanged.
- **Timing.** The publisher run took 916 s.
- **Installation.** The installed mod is untouched and still reads 0.0.140; the publisher performed no
  deployment.
- **Merges.** PR #161 merged as `268a934192`; release PR #162 as `27244257b1`.

Originally authorized as follows.

On 2026-11-15 Howie sent the review of PR #161 and wrote: "Could you do the thing mentioned in this review, then merge
and cut a new release please?" The review's items were done on the PR branch, PR #161 (the missing Gunslinger class
repair) was marked ready and merged as `268a934192`. No channel was named, so this follows v0.0.189 as the next stable
patch, v0.0.190, from master `268a934192`.

- **Reviewed product.** Master `268a934192`. PR #161 was reviewed at `42d8230b4c`; the review follow-ups landed in
  `cb3d383178`. The product change from v0.0.189 is sixteen files under `src/KingmakerGunslinger`, listed in
  `tools/validate_missing_gunslinger_class_release190.py`, which pins it:
  - the product delta from the v0.0.189 tag target under `src/KingmakerGunslinger`, `assets`, `assets-source`,
    `blueprints` and `Directory.Build.props` is exactly those sixteen files;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.189 and the reviewed master;
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - the disclosed inherited-template membership still equals v0.0.189's twelve keys;
  - one static release record is added.
- **Offline evidence.** At `cb3d383178`, the complete domain suite passed 2,991/2,991, and the development candidate
  build passed its validation and strict package validation.
- **Native evidence.** Development candidate `cb3d383178c3` (DLL `39a6ca1d…`, the same product source as the reviewed
  master) ran in the disposable loader-compat game copy on Unity Mod Manager 0.33.0, with the published v0.0.189
  package failing the same launches. See `docs/GUNSLINGER-MISSING-CLASS-REPAIR.md` for the sessions. The release
  build differs from that candidate by version metadata and build stamps and was not itself run in the game; the
  release notes say so.
- **Not established.** What made unstored text resolve blank on the reporting installation. The reporter's setup was
  not reproduced.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.190.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.189 publication authorization

**Published (completed).** Stable
[v0.0.189](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.189)
is Latest and not a prerelease. The annotated tag `13f90daad0` peels to the release commit `90bbfbb08d`,
which is `origin/master`.

- **First run refused.** On master `46cc185f16` the publisher's complete suite failed `mission.native-warning-route`
  (2,982/2,983) before any build, tag or publication. PR #159 (`fabe5d211b` plus the validator repin) repaired it;
  the owner approved merging it.
- **Gate.** The complete suite passed 2,983/2,983 with 0 failures.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references
  produced identical archives:
  - package SHA-256 `23eccbe657548dca0decbf335eaed9785d6238e846987e1f1bb20a2e1ac8013d`;
  - DLL SHA-256 `f963c6158bbd8b58dda7baba29644889d53adc055757b08fb266879f5aa12e1d`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.188.
- **Public download test.** A fresh download of all three assets matched `SHA256SUMS.txt`, and the manifest
  names the release commit `90bbfbb08d7b56decf60c5f3f68a315d20c4e0e0`. The embedded `Info.json` reads 0.0.189 with
  `ManagerVersion` 0.31.1 and `Id` `KingmakerGunslinger`, alongside the DLL hash above (458 files).
- **Native check.** None, on the published bytes or any candidate. This is disclosed in the release notes.
- **Timing.** The successful publisher run took 1,216 s.
- **Installation.** The installed mod is untouched and still reads 0.0.140; the publisher performed no
  deployment.
- **Merges.** PR #156 merged as `784b5e27ec`; release PR #158 as `46cc185f16`; PR #159 as `90bbfbb08d`.

Originally authorized as follows.

On 2026-11-14 Howie wrote: "Please merge this and cut a new release." Draft PR #156 (the Expanded Summoning
action-bar Elementals launcher repair) was marked ready and merged as `784b5e27ec`. No channel was named, so this
follows v0.0.188 as the next stable patch, v0.0.189, from master `784b5e27ec`.

- **Reviewed product.** `fabe5d211b`: master `784b5e27ec` plus a one-line repair. PR #156 was reviewed at
  `7298937558`, `b7029441cf` and `d548b150d8`. The first publisher run on `784b5e27ec` refused in its complete suite:
  `mission.native-warning-route` failed (2,982/2,983) because `RequestNativeRows` raised the native warning event
  directly. Nothing was built, tagged or published. `fabe5d211b` routes that warning through `UIUtility.SendWarning`
  with the same text, and the complete suite then passed 2,983/2,983. The only product change from v0.0.188 is in
  three files: `ElementalSourceChooserPolicy.cs`,
  `ElementalSourceChooserRuntime.cs` and `ElementalSourceChooserView.cs`. `tools/validate_elementals_launcher_release189.py`
  pins it:
  - the product delta from the v0.0.188 tag target under `src/KingmakerGunslinger`, `assets`, `assets-source`,
    `blueprints` and `Directory.Build.props` is exactly those three files;
  - `Info.json`, the UMM 0.31.1 loader pins and the build inputs are unchanged from v0.0.188 and the reviewed master;
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - the disclosed inherited-template membership still equals v0.0.188's twelve keys;
  - one static release record is added.
- **Offline evidence.** At `d548b150d8`, the focused gate compiled production and passed 44/44 related tests, and
  `Test-SummonCleanup2ConsolePatchTargets.ps1` passed 50/50 against the installed game and Harmony12.
- **Native evidence.** None. No development candidate or released build of this change ran in the game before
  publication. The release notes disclose this, along with the unchanged controller path.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.189.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.188 publication authorization

**Published (completed).** Stable
[v0.0.188](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.188)
is Latest and not a prerelease. The annotated tag `6bf87d0004` peels to the release commit `097e522f9f`,
which is `origin/master`.

- **Gate.** The complete suite passed 2,971/2,971 with 0 failures.
- **Builds.** Two deterministic exact-reference builds against the pinned UMM 0.31.1 loader references
  produced identical archives:
  - package SHA-256 `64d83955478c3824c5fee485f4189b7d0be1141938a89e70e4cdab037461d412`;
  - DLL SHA-256 `0eb2f0027f1b8639cb8988f24fffda263cf92bfdadd180f40b1aebe79019b151`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.187.
- **Public download test.** A fresh download of all three assets matched `SHA256SUMS.txt`, and the manifest
  names the release commit `097e522f9fa0a8fdc8a773fb51fc3cfbf91d115c`. The embedded `Info.json` reads 0.0.188 with
  `ManagerVersion` 0.31.1 and `Id` `KingmakerGunslinger`, alongside the DLL hash above (458 files). The published DLL
  references `UnityModManager 0.31.1.0`. Its bound loader members are identical to the tested candidate and all
  present in UMM 0.31.1, 0.32.4 and 0.33.0.
- **Native check of the published bytes.** On UMM 0.31.1 (component-assembled, Harmony 2.3.1.1) in the disposable
  game copy, both sessions ran the published ZIP and passed with in-process DLL `0eb2f002…`. Owner saves, installation
  and settings were unchanged or restored.
  - `alone`, 11 launches (`20261114T031843Z`);
  - `cmi-bugfixes`, 4 launches (`20261114T033120Z`).
  0.32.4, 0.33.0 and Call of the Wild/Favored Class were not repeated on these bytes; their results are on the
  development candidate (same product source).
- **Timing.** The publisher took 1,158 s, after 431 s of release-branch preparation; the post-publication native
  check took 1,055 s.
- **Installation.** The installed mod is untouched and still reads 0.0.140; the publisher performed no
  deployment.
- **Merges.** PR #153 merged as `99fd8fa04a`; release PR #154 merged as `097e522f9f`.

Originally authorized as follows.

On 2026-11-13 Howie wrote: "Thank you. Please merge and cut a new release." PR #153 (UMM 0.31.1 minimum,
pinned loader references and the loader-compatibility matrix) merged as `99fd8fa04a`. No channel was named, so
this follows v0.0.187 as the next stable patch, v0.0.188, from master `99fd8fa04a`.

- **Reviewed product.** Master `99fd8fa04a`. The only product change from v0.0.187 is `Info.json`
  `ManagerVersion` 0.32.4 -> 0.31.1. The DLL is compiled against the pinned UMM 0.31.1 loader references
  (`scripts/loader-reference-pins.json`) instead of the installed loader. `tools/validate_umm_minimum_release188.py`
  pins it:
  - the reviewed product differs from the v0.0.187 tag target only in the Info `ManagerVersion`, with no
    change under `src/KingmakerGunslinger`, `assets`, `assets-source`, `blueprints` or `Directory.Build.props`;
  - the reviewed pins name the verified UMM 0.31.1 `UnityModManager.dll` and `0Harmony12.dll` hashes, and the
    pins and build inputs (`Build-Local.ps1`, `ReferenceProvenance.Common.ps1`, `validate-package.ps1`,
    `DevelopmentCandidate.Common.ps1`, the exact-reference compiler) equal the reviewed master;
  - only the three AssemblyInfo version attributes and the Info and props version values may change, and
    `ManagerVersion` stays 0.31.1;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - the disclosed inherited-template membership still equals v0.0.187's twelve keys;
  - one static release record is added.
  Four executable controls each FAIL: a stray product edit, `ManagerVersion` back at 0.32.4, a changed
  release record and a changed loader pin. The intended tree PASSes.
- **Native evidence.** The development candidate `umm-0311-compat` (`b9400333e5`, ZIP `c82c73ab…`, DLL `7fa421d7…`)
  has the same product source apart from version attributes. Eight sessions passed on UMM 0.31.1, 0.32.4 and
  0.33.0 in a disposable game copy, with exact in-process loader identities (`docs/UMM-LOADER-COMPATIBILITY.md`).
  The released DLL differs from it in its version attributes and commit stamp; any native run on the published
  bytes is recorded with the publication.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.188.md` and the explicit summon-overhaul-baseline reference bundle. It runs the complete
  gate and two deterministic builds, then publishes.

## 0.0.187 publication authorization

**Published (completed).** Stable
[v0.0.187](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.187)
is Latest and not a prerelease. The annotated tag `191004ddef` peels to the release commit `bfaac01f52`,
which is `origin/master`.

- **Gate.** The complete suite passed 2,971/2,971 with 0 failures.
- **Builds.** Two deterministic exact-reference builds produced identical archives:
  - package SHA-256 `230e9298afdc534d6017fd2914101649827d7d53ffaed10056361cbade1fa48c`;
  - DLL SHA-256 `7b23241c3a219153e688041c905f8485ea70a7f36abb6f6a94e8beb7bbafc368`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`,
  as for v0.0.185. A first publisher attempt with the `private/refresh-2026-10-15` extracted bundle stopped
  after 5 s on the provenance check (`Managed/UniRx.dll` missing), before any build, tag or upload.
- **Public download test.** A fresh download of all three assets matched `SHA256SUMS.txt`, the manifest
  names the release commit `bfaac01f522080aa43a8f89b9c119de1e1a744ae`, and the embedded `Info.json` reads
  0.0.187 with `DisplayName` "Mr. Bard's Tabletop Rules Expansion", `Id` `KingmakerGunslinger`, and the
  DLL hash above (458 files in the package).
- **Timing.** The publisher took 1,102 s; with the 780 s release-branch preparation the release spent about
  1,882 s, about 80 s over its 30-minute planning budget.
- **Installation.** The installed mod is untouched and still reads 0.0.140; the publisher performed no
  deployment.
- **Merges.** PRs #149, #148 and #150 merged as `d949d83c9b`, `f7a9143a95` and `ca6f4c0543`. The owner
  merged release PR #151 as `bfaac01f52`.

Originally authorized as follows.

On 2026-11-13 Howie wrote: "Please merge all 3 PRs and then cut a new release." PRs #149 (project-level
Claude Code attribution settings), #148 (Unity Mod Manager display name) and #150 (commit-id map after
the 2026-11-13 history rewrite) merged in that order. No channel was named, so this follows v0.0.186 as
the next stable patch, v0.0.187, from master `ca6f4c0543`.

- **Reviewed product.** Master `ca6f4c0543`. The only product change from v0.0.186 is the `Info.json`
  `DisplayName`, from "Kingmaker Gunslinger" to "Mr. Bard's Tabletop Rules Expansion". The mod `Id`,
  assembly, entry point, settings keys and identities are unchanged.
  `tools/validate_umm_display_name_release187.py` pins it:
  - the reviewed product differs from the v0.0.186 tag target only in the Info `DisplayName`, with no
    change under `src/KingmakerGunslinger`, `assets`, `assets-source`, `blueprints` or `Directory.Build.props`;
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - the disclosed inherited-template membership still equals v0.0.186's twelve keys;
  - one static release record is added.
  Three executable controls each FAIL: a stray product edit, a different display name and a changed
  release record. The intended tree PASSes.
- **Native evidence.** None. The compiled source changes only in its version attributes. The new name is
  not observed in the Unity Mod Manager window; this is disclosed in the notes.
- **Commit ids.** v0.0.186 and earlier tags were moved by the 2026-11-13 rewrite. The ids in this section
  and in the release187 validator are post-rewrite ids. Older sections keep their original ids; translate
  them with `docs/history/commit-id-map-2026-11-13.tsv`.
- **Preparation.** On the release branch, the repository wrapper (dispatched to the release187 validator,
  PASS) plus the complete suite (2,971/2,971, 0 failures) took 780 s.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.187.md`. It runs the complete gate and two deterministic builds, then publishes.
  Planning budget: 30 minutes, excluding necessary safe completion.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.187.md' -Publish -ConfirmReleaseReady
```

## 0.0.186 publication authorization

**Published (completed).** Stable
[v0.0.186](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.186)
is Latest and not a prerelease. The tag peels to the release commit `0d5f95e3a5`, which is
`origin/master`.

- **Builds.** Two deterministic exact-reference builds produced identical archives:
  - package SHA-256 `6c1aad978cd31b47518b1fe9b59317fd9ea169fd4e0c3b88b8538d3c125373b4`;
  - DLL SHA-256 `4450f6fa6ed9ebcb0bdcb02d996a0dd0c62bcd4e39a1be81b1b16ad1f3596bec`.
- **Reference bundle.** The lab's private extracted-references bundle, as for v0.0.185. Its path is
  machine-local and deliberately not recorded here.
- **Public download test.** A fresh download of all three assets matched `SHA256SUMS.txt`, the manifest
  names the release commit `0d5f95e3a5cb11eff25ceb216681125356bef3de`, and the embedded `Info.json`
  reads 0.0.186 with the DLL hash above (458 files in the package).
- **Installation.** The installed mod is untouched and still reads 0.0.117, 136 files, DLL
  `FD2FC61C…`, settings `A06601C5…` at `Archive`, beside the same eleven mod folders.
- **Merges.** The seven repair PRs merged as above; release PR #146 merged as `0d5f95e3a5`.
- **One prerequisite, recorded because it changed local state.** The publisher's
  `git fetch --prune --tags origin master` failed: eighteen local tags (v0.0.136-v0.0.153) still held
  the pre-lineage-rewrite SHAs and would have been clobbered. They were aligned to the remote with
  `git fetch --tags --force origin`, which only updates local refs and touches no remote. The two
  local-only tags (`safety/sprint21-checkpoint-b1ca8539`, `v0.0.30-runtime-qualified`) were deliberately
  preserved; `--prune-tags` was NOT used.

Originally authorized as the next stable patch after v0.0.185, from master `2c7ff93be9` after the
seven v0.0.182-audit repair PRs.

- **Reviewed product.** Master `2c7ff93be9eb`. The seven PRs were reviewed at their own heads and merged
  in the order #134 -> #136 -> #137 -> #139 -> #135 -> #138 -> #140, each pinned with
  `--match-head-commit`. `tools/validate_gunslinger_audit_repairs_release186.py` pins the release:
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - the DISCLOSED inherited-template membership must still equal v0.0.185's twelve keys, so the release
    cannot quietly change what it discloses as pre-existing;
  - one static release record is added.
- **Gate.** Complete suite 2,971/2,971 with 0 failures on `1de8b5c7305d`, and 2,954/2,954 on post-merge
  master `ffc40bd2b` before #140. Focused gate 33/33 on
  `selection-boundary;crafting-compensation;gunsmithing;ammunition`.
- **Native evidence.** Guarded save-free runs with the installation snapshot-restored and verified after
  each: `disposable-gunslinger-scatter-dead-shot` 50/0 on `6c866f83a1dd`;
  `observe-feature-module-settings` staged writable and read-only on `468391fc06a3`;
  `disposable-firearm-dependent-feats` 17/17 and `disposable-paper-cartridge-crafting-vendors` 13/13 on
  `1de8b5c7305d`. The crafting budget cap was also demonstrated against negative control
  `a6fcd6e51d3b`, where the observation FAILS. No save was named in any run.
- **Release triage.** GS-REP-0002 (inherited-template set) is **pre-existing and unchanged** — membership
  byte-identical to v0.0.185 — so it does not block. Disclosed in `KNOWN-ISSUES.md` and the notes. The two
  failing feature-module publication gates reproduce identically on released master `a3912f569ac5`, so
  they are pre-existing; their mechanism is untraced and they are disclosed.
- **Disclosed limits.** In `KNOWN-ISSUES.md` and the notes: the Cord clamp is not natively observed, the
  composition repair's neutrality is a source inference for the measured route, and the selection-boundary
  evidence uses a SYNTHETIC foreign row because no installed mod supplies one.
- **Publication path.** Ordinary exact-reference publisher from clean, pushed master.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.186.md' -Publish -ConfirmReleaseReady
```

## 0.0.185 publication authorization

**Published (completed).** Stable
[v0.0.185](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.185)
is Latest and not a prerelease. The annotated tag `49bd4a6bc8` peels to the
release commit `c136527a99`.

- **Gate.** The complete suite passed 2,950/2,950 with 0 failures.
- **Builds.** Two deterministic exact-reference builds produced identical
  archives:
  - package SHA-256
    `c48be70e6aef546e23c8414abec3090af77225248e150eef3bad97259eec5ccf`;
  - DLL SHA-256
    `5dc21d40a1a3474d3a0f6fc4cbb8012c664fd0848d280ca62a3109fab4dfa694`;
  - MVID `8c11f422-481b-4a0b-8573-b75bb786fa8f`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`.
- **Public download.** A fresh download matched `SHA256SUMS.txt`, the manifest names the release commit, and the
  embedded `Info.json` reads 0.0.185 with the matching DLL.
- **Timing.** The publisher took 1,363 s; with the 421 s release-branch preparation the release spent about
  1,784 s, within its 30-minute planning budget.
- **Installation.** The installed mod is untouched and still reads 0.0.140.
- **Merges.** PR #143 was merged as `70eeed101a`. The owner merged release PR #144 as `c136527a99`.

On 2026-11-12 Howie wrote: "Repair that one issue then merge and cut a release please." The review P3 (stale
Eastern manifest paragraph) was repaired as `4455a418c6`. PR #143 was marked ready and merged as `70eeed101a`. No
channel was named, so this follows v0.0.184 as the next stable patch, v0.0.185, from master after PR #143.

- **Reviewed product.** Master `70eeed101a`; its tree equals the reviewed branch head `4455a418c6`.
  `tools/validate_regional_vendor_withdrawal_release185.py` pins it:
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - one static release record is added.
- **Native evidence.** None. Focused gate 128 of 2,950 with 0 failures, production compilation and the decompiled
  2.1.7b `SharedVendorTables` contract only. The native rows in `planning/regional-vendor-melee-withdrawal/STATUS.md`
  stay NOT RUN.
- **Disclosed migration limits.** The sold-back decrement and the missing-history case are in `KNOWN-ISSUES.md`
  and the notes.
- **Preparation.** On the release branch, the repository wrapper (dispatched to the release185 validator, PASS)
  plus the complete suite (2,950/2,950, 0 failures) took 421 s.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.185.md`. It runs the complete gate and two deterministic builds, then publishes.
  Planning budget: 30 minutes, excluding necessary safe completion.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.185.md' -Publish -ConfirmReleaseReady
```

## 0.0.184 publication authorization

**Published (completed).** Stable
[v0.0.184](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.184)
is Latest and not a prerelease. The annotated tag `1b2eaa3bee` peels to the
release commit `6d033bc4d9`.

- **Gate.** The complete suite passed 2,949/2,949 with 0 failures.
- **Builds.** Two deterministic exact-reference builds produced identical
  archives:
  - package SHA-256
    `1496ead5dbfd8227943fd0fc068aca881f830b52d498ab8357ecd5d764332c76`;
  - DLL SHA-256
    `9251118ef487e6393628b70a8198f20a238d533321a6dc10724d86f27e185fee`;
  - MVID `7b0d2325-988c-4dd2-8aef-c053b1899904`.
- **Reference bundle.** `artifacts/summon-overhaul-baseline/reference-input/KingmakerGunslinger-private-build-references`
  (the verified bundle with `UniRx.dll`, used for every development candidate of this work).
- **Public download.** A fresh download matched `SHA256SUMS.txt`, the manifest names the release commit, and the
  embedded `Info.json` reads 0.0.184 with the matching DLL.
- **Timing.**
  - The publisher took 1,579 s; a peer session's short package build overlapped part of it.
  - Preparation: the release-branch repository wrapper plus complete suite took 603 s.
  - Total about 2,182 s, about 380 s over the 30-minute planning budget.
- **Installation.** The installed mod is untouched and still reads 0.0.140.
- **Merges.** PR #133 was merged as `9469105336`. The owner merged release PR #141 as `6d033bc4d9`.

On 2026-11-12 Howie wrote: "Approved. Please merge and cut a release." PR #133 was marked ready and merged as
`9469105336`. No channel was named, so this follows v0.0.183 as the next stable patch, v0.0.184, from master after
PR #133.

- **Reviewed product.** Master `9469105336`; its tree equals the reviewed branch head `75621038a7`.
  `tools/validate_hide_original_summon_elemental_release184.py` pins it:
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - one static release record is added.
- **Native evidence.** Desktop development candidate `60d2d1b618` passed one guarded run, 22/22: mixed spellbook
  and PC metamagic tab hidden and revealed, preparation/undo, revealed learning with native replacement and normal
  cancellation. Candidate `0d944a262f` observed the default-hidden learning list and the reveal after reopening.
  Earlier candidates keep their FAIL results. Nothing was re-executed on this version-stamped build. Controller
  coverage is compile, Harmony target and shared-policy tests only. Details:
  `planning/hide-original-summon-elemental/STATUS.md`.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.184.md`. It runs the complete gate and two deterministic builds, then publishes.
  Planning budget: 30 minutes, excluding necessary safe completion.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.184.md' -Publish -ConfirmReleaseReady
```

## 0.0.183 publication authorization

**Published (completed).** Stable
[v0.0.183](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.183)
is Latest and not a prerelease. The annotated tag `017930dd1d` peels to the
release commit `6365ddb261`.

- **Gate.** The complete suite passed 2,948/2,948 with 0 failures.
- **Builds.** Two deterministic exact-reference builds produced identical
  archives:
  - package SHA-256
    `018b41f12b83091e603ef59b3816c687abaa4ec0371a78d157babaf64d8c6288`;
  - DLL SHA-256
    `e8b03b81b62f75e69f731122eff0a21ac37afc40ebca7c4c9077dabce5a40e81`;
  - MVID `0d07e114-b0a6-4991-8c86-a7294bcafc32`.
- **Public download.** The asset matched `SHA256SUMS.txt`, the manifest names the release
  commit, and the embedded `Info.json` reads 0.0.183 with the matching DLL.
- **Preparation.** The first complete-suite run on the release branch had 1 failure of 2,948:
  `feature-modules.runtime-matrix` still pinned the observer's spear loot-row count at 6, which #129
  had changed to 5. The correction is test-only and shipped in release PR #130.
- **Timing.** The publisher took 1,386 s. With the preparatory complete suites (55 and 61 s) and
  the repository wrapper (388 s), the release spent about 1,890 s, about 90 s over its 30-minute
  planning budget.
- **Installation.** The installed mod is untouched and still reads 0.0.140.
- **Merges.** PR #129 was merged as `57d8640323`. The owner merged release PR #130 as `6365ddb261`.

On 2026-11-11 Howie wrote: "This is acceptable. Please merge this and cut a new release." PR #129 was marked
ready and merged as `57d8640323`. No channel was named, so this follows v0.0.182 as the next stable patch,
v0.0.183, from master after PR #129.

- **Reviewed product.** Master `57d8640323`; its tree equals the reviewed branch head `121623b5be`.
  `tools/validate_gunslinger_playtest_release183.py` pins it:
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,933 released identities stay exact and in order, and none is appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public choices);
  - one static release record is added.
- **Native evidence.** None. The six repairs have focused-test (153 of 2,948, 0 failures), compilation,
  read-only Harmony target (spellbook 40/40, retired-loot 1/1) and engine-contract evidence only. The owner
  accepted the source review; the native rows in `planning/gunslinger-playtest-repairs/STATUS.md` stay NOT RUN.
- **Disclosed migration limits.** The Oleg sold-copy decrement and the engine-added zero-time Thornstep are in
  `KNOWN-ISSUES.md` and the notes.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.183.md`. It runs the complete gate and two deterministic builds, then publishes.
  Planning budget: 30 minutes, excluding necessary safe completion.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.183.md' -Publish -ConfirmReleaseReady
```

## 0.0.182 publication authorization

**Published (completed).** Stable
[v0.0.182](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.182)
is Latest and not a prerelease. The annotated tag `6f44d76823` peels to the
release commit `c19d12e095`.

- **Gate.** The complete suite passed 2,942/2,942 with 0 failures.
- **Builds.** Two deterministic exact-reference builds produced identical
  archives:
  - package SHA-256
    `84424d74dc9cd4e39bd1ba25b0a018d1056eeb200e5ad187100f424ac9be771b`;
  - DLL SHA-256
    `2ef86f154dd27d663f77841a104f4bda8dbf3d4cefb802a1415894d8fc5fe858`;
  - MVID `cceb476e-138c-4837-add8-107363c77250`.
- **Public download.** The asset matched `SHA256SUMS.txt`, the manifest names the release
  commit, and the embedded `Info.json` reads 0.0.182 with the matching DLL.
- **Interrupted first attempt.** The first publisher run (about 996 s) was stopped by the
  operator session for low system memory during the reproducibility build, after its primary
  build and complete suite passed. It published nothing and created no tag. Its outputs were
  moved, unchanged, to the git-ignored `artifacts/interrupted-release-attempts/`; its primary
  package hash equals the published one. The publisher refused to overwrite them, which it
  should, and the rerun repeated the whole sequence.
- **Timing.** The successful publisher run took 1,122 s. With the interrupted attempt, the
  refused restart (5 s), the repository wrapper (378 s) and two preparatory complete suites
  (143 s), the release spent about 2,644 s, over its 30-minute planning budget because of the
  repeated run.
- **Installation.** The installed mod is untouched and still reads 0.0.140.
- **Merges.** PR #125 was merged as `3fd5bf5d0b` and PR #126 as `22eea359b6`. Release PR #127
  was merged as `c19d12e095`.

On 2026-11-11 Howie wrote: "Accepted. Please merge, push, and cut a new release with a new version
number." PR #126 was merged as `22eea359b6`. No channel was named, so this follows v0.0.181 as the
next stable patch, v0.0.182, from master after PRs #125 and #126.

- **Reviewed product.** Master `22eea359b6`. `tools/validate_summon_menu_order_release182.py` pins it:
  - only the three AssemblyInfo version attributes and the Info and props version values may change;
  - all 7,894 released identities stay exact and in order, and exactly 39 `KMG.Summoning.Spider.*`
    identities are appended;
  - the creature catalog is unchanged, with only the owner-withdrawn Stirge withheld (1,208 public
    choices);
  - one static release record is added.
- **Native evidence.** Development-candidate results stay with their own artifacts; none was
  re-executed on the version-stamped build:
  - Spider Summoner: `0908e3415fa4`, every RU row closed;
  - menu order and Sunder: `3f170d4a9cea`, 44 PASS / 1 FAIL (census observer defect; reader-only
    re-evaluation PASS);
  - `c6e861a98a93`: initialization FAIL.

  The Bebelith Dismantle Armor withdrawal and the corrected census observer have focused and compile
  evidence only.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master with
  `docs/RELEASE-NOTES-0.0.182.md`. It runs the complete gate and two deterministic builds, then
  publishes. Planning budget: 30 minutes, excluding necessary safe completion.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.182.md' -Publish -ConfirmReleaseReady
```

## 0.0.181 publication authorization

**Published (completed).** Stable
[v0.0.181](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.181)
is Latest and not a prerelease. The annotated tag `e29f4a7261` peels to the
release commit `daf87b5456`.

- **Gate.** The complete suite passed 2,913/2,913 with 0 failures.
- **Builds.** Two deterministic exact-reference builds produced identical
  archives:
  - package SHA-256
    `6733aea0c131c80a28482ca91ab11a8e1ce23381c7942ed94317929a4dfc8532`;
  - DLL SHA-256
    `c34783de6a05e09841896b765ec298634ff9b85ac24ba69613f171e9b3109678`;
  - MVID `6f7f70db-5d5a-4802-88ea-463aefbf8086`.
- **Public download.** The asset matched `SHA256SUMS.txt`, the manifest names the release
  commit, and the embedded `Info.json` reads 0.0.181 with the matching DLL.
- **Timing.** The publisher took 1,220 s. With the preparatory complete suite (81 s) and the
  repository wrapper (374 s), the release spent about 1,675 s against its 30-minute planning
  budget.
- **Installation.** The installed mod is untouched and still reads 0.0.140.
- **Merges.** PR #122 was merged as `2f5703f7c9`. The owner merged release PR #123 as `daf87b5456`.

On 2026-11-09 Howie wrote: "Merge PR #122 and cut a release". No channel was named, so this
follows v0.0.180 as the next stable patch, v0.0.181, from master after PR #122.

- **Reviewed product.** Master `2f5703f7c9`, the merge of PR #122.
  `tools/validate_cleric_alignment_release181.py` pins it:
  - Only the three AssemblyInfo version attributes and the Info and props version values
    may change.
  - All 7,894 released identities stay exact and in order; none is appended.
  - The creature catalog is unchanged; only the owner-withdrawn Stirge is withheld, leaving
    1,208 public choices.
  - One static release record is added.
- **Owner-accepted exception, carried forward.** The latest native result for this feature
  remains FAIL, 70 PASS / 1 FAIL, on development candidate `efc75b8cc0b0`. Its unresolved
  Races Unleashed census findings are accepted and appear in `KNOWN-ISSUES.md` and the notes.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master
  with `docs/RELEASE-NOTES-0.0.181.md`. It runs the complete gate and two deterministic
  builds, then publishes. Planning budget: 30 minutes, excluding necessary safe completion.
- **Native evidence.** Development-candidate results stay with their own artifacts. None was
  re-executed on the version-stamped build.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.181.md' -Publish -ConfirmReleaseReady
```

## 0.0.180 publication authorization

**Published (completed).** Stable
[v0.0.180](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.180)
is Latest and not a prerelease. The annotated tag `68bdb3b37d` peels to the
release commit `282666c94b`.

- **Gate.** The complete suite passed 2,894/2,894 with 0 failures.
- **Builds.** Two deterministic exact-reference builds produced identical
  archives:
  - package SHA-256
    `d8b29d1170267f3edba10a5549e1e2832bed2a32683ced8a4035598e05d9c696`;
  - DLL SHA-256
    `671b81246c4cab86afc992e5e665d23e8ede67a3aaa79b59857b15d8e3011315`;
  - MVID `361e7af5-eec8-4de0-ae31-d063caa8819e`.
- **Public download.** The asset matched `SHA256SUMS.txt`, and the embedded
  `Info.json` reads 0.0.180.
- **Timing.** The publisher took 1,406 s. With the preparatory complete-suite runs (80 and
  69 s) and the repository wrapper (32 s for the attempt under the wrong PowerShell, 382 s
  under 5.1), the release spent about 1,969 s against its 30-minute planning budget, about
  170 s over.
- **Installation.** The installed mod is untouched and still reads 0.0.140.

On 2026-11-09 Howie wrote: "Go ahead and cut a release." No channel was named, so this
follows v0.0.179 as the next stable patch, v0.0.180, from master after every merged PR.

- **Reviewed product.** Master `325e10c4a1`, which includes #111 to #119.
  `tools/validate_summon_playtest_release180.py` pins it:
  - Only the three AssemblyInfo version attributes and the Info and props version values
    may change.
  - All 7,868 released identities stay exact and in order; 26 are appended.
  - The creature catalog is unchanged; only the owner-withdrawn Stirge is withheld, leaving
    1,208 public choices.
  - One static release record is added.
- **Stale tests corrected before publication.** The first complete-suite run on master had 2
  failures of 2,894, both stale test expectations, and the correction is test-only.
  `expanded-summoning.correction-mephit-roles` named the call signature from before R4.
  `expanded-summoning.overhaul-atlas-seams` used the Nalfeshnee for its negative control, but
  R7 re-baked that model to a single tile, so the control moved to the Vrock. Every shipped
  mesh still passes the zero-crossing check.
- **Publication path.** Use the ordinary exact-reference publisher from clean, pushed master
  with `docs/RELEASE-NOTES-0.0.180.md`. It runs the complete gate and two deterministic
  builds, then publishes. Planning budget: 30 minutes, excluding necessary safe completion.
- **Disclosed, not repaired.** The notes list the alphabetical-menu observation limits, owner
  viewing and listening, and the open audit findings. Development-candidate native results
  stay with their own artifacts.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.180.md' -Publish -ConfirmReleaseReady
```

## 0.0.179 publication authorization

**Published (completed).** Stable
[v0.0.179](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.179)
is Latest and not a prerelease. The annotated tag `60dca547d3` peels to the
release commit `b337a73743`.

- **Gate.** The complete suite passed 2,843/2,843 with 0 failures.
- **Builds.** Two deterministic exact-reference builds produced identical
  archives:
  - package SHA-256
    `42daa4169b949109fb015457a514a2ee4b5914eba7c058657a480554ad2c64c4`;
  - DLL SHA-256
    `96140fd89d30d0a9a1125e5b7603d6a46c36b3dda2fdbe830fc8859effdb4290`;
  - MVID `22f933b9-6cab-4746-b3e3-49edf4afaa06`.
- **Public download.** The asset matched `SHA256SUMS.txt`, and the embedded
  `Info.json` reads 0.0.179.
- **Timing.** The publisher took 1,097 s.
- **Installation.** The installed mod is untouched and still reads 0.0.140.

On 2026-11-07 Howie wrote: "Alright. Please cut a release that I will test
with. Thank you." Asked to choose between a test prerelease and a stable
release, he answered: "Stable 0.0.179. I also just merged the other PRs that
were in the repo so make sure everything is incorporated." This authorizes the
next stable patch, v0.0.179, from master after every merged PR.

- **Reviewed product.** Master `9e67c45f46`, which includes #98, #101, #102 to
  #108. `tools/validate_expanded_summoning_closeout_release179.py` pins it:
  - Only the three AssemblyInfo version attributes and the Info and props
    version values may change.
  - All 7,868 released identities stay unchanged, with no additions.
  - The released routes and the 1,217 public choices stay unchanged.
  - One static release record is added.
- **Sprint 41 A-8.** Opening this version and registering its validator is the
  repair A-8 named, so the released 0.0.178 pin stops being the active one.
- **Publication path.** Use the ordinary exact-reference publisher from clean,
  pushed master with `docs/RELEASE-NOTES-0.0.179.md`. It runs the complete
  gate and two deterministic builds, then publishes. Planning budget: 30
  minutes, excluding necessary safe completion.
- **Disclosed, not repaired.** Sprint 41 A-15 and the other open findings,
  Ice Devil visual acceptance, and the not-run persistence matrix are all
  disclosed in the notes. Development-candidate native results stay with
  their own artifacts.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.179.md' -Publish -ConfirmReleaseReady
```

## 0.0.170 Satyr/Lillend repair publication (completed)

[Stable v0.0.170](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.170)
is published from `43abeedfd223e95dec33a3556cc5606a029e4cd3`, after PR80 and PR81.
The complete2,759-test gate and two deterministic exact-reference builds passed;
public download/checksum/manifest, embedded Info/DLL/MVID, Latest and remote tag
were verified. The first attempt's strict file-count failure remains preserved;
PR81 corrected the declared count for the new release notes without changing
product code. See [exact release evidence](../planning/SATYR-LILLEND-RELEASE170-EVIDENCE.json).
The procedure below is retained as provenance; no additional release run is selected.

On 2026-10-29 the owner reviewed the repair gallery and wrote: "Alright, this
looks good. Please merge, push to remote, and cut a new release." This authorizes
normal integration and the next stable patch, v0.0.170; it selects no Sprint33.
The previously disclosed affected cold save/reload remains NOT_RUN, as do older
release gaps. The v0.0.169 reproducibility waiver is historical and does not
apply to this new release.

Use the ordinary exact-reference publisher from clean, pushed master, with
`docs/RELEASE-NOTES-0.0.170.md`. Its full gate and two deterministic builds are
the selected release campaign (planning budget 30 minutes, excluding necessary
safe completion). Do not add a redundant pre-merge product rebuild or relabel
the 53-assertion development native run as execution on release bytes.
`validate_satyr_lillend_repair_release170.py` pins the owner-reviewed e965cfd885
product, project, source art and exports, admits only version metadata changes,
requires the released 7,511-entry ledger unchanged, and preserves historical
static records. Native-tested product source is 4428109744; e965cfd885 adds
records only. Verify the public ZIP, checksum, manifest, embedded DLL/Info and tag.

## 0.0.169 Sprint 32 publication (completed)

On 2026-10-27 Howie wrote "Merge and release it thank you" after the qualified
PR74 handoff. This authorizes Sprint32's merge and next stable release, not
Sprint33. Stable [v0.0.169](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.169) is published from
`d4e1f656971bd2010110c331fa51f65cdf919f7b`. The first full build/package passed. Howie
then explicitly waived further release procedures: two-build reproducibility is
NOT_RUN_OWNER_WAIVED. Public assets and exact protected intake are verified.
PR77 is accepted on master; no new artifact was built after the waiver.
Earlier approved omissions/adaptations remain. The default procedure below is
retained for provenance, not an instruction to resume waived testing.

The release validator pins all production code (including observers), project,
assets/source art and ledger to qualified87 sourceefd237d1. Only the three
AssemblyInfo version attributes and corresponding Info/props version values may
change. The released168 ledger remains an exact prefix:7372+139=7511 identities.
The qualified public census is1189 choices; no historical evidence is rewritten.

Use the existing ordinary exact-reference publisher from clean pushed master,
with explicit169 notes, after review and focused positive/refusal checks of this
metadata-only adapter. The product already passed the complete qualified87 gate;
the publisher runs the complete release gate and two deterministic builds,
skipping domain tests only on the second reproducibility build. No extra
pre-merge product rebuild or native campaign is implied by metadata/build stamps.
Native evidence stays attributed to its original artifacts; release DLL/MVID
will differ. Public download, checksum, embeddedDLL/Info and tag/commit are verified.

The exact-reference publisher uses a primary immutable candidate and a separate
`-reproducibility` sibling. Its second Build-Local call explicitly pairs
`-SkipDomainTests` with `-ReproducibilityBuild`, requiring the first validated
full-suite receipt, exact source and references. Both compile through one bounded
scratch path because the DLL embeds its PDB path; each archives its own exact
output. Existing candidate outputs and incomplete primary scratch still refuse
overwrite. The publisher verifies that the first package, receipt and complete
archive remain unchanged after the second build. Run under Limited Interactive
Howard, as the offline runtime-safety fixtures correctly refuse elevation.

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -ReleaseNotesPath 'docs\RELEASE-NOTES-0.0.169.md' -Publish -ConfirmReleaseReady
```

This grants no waiver to prior167/168 NOT_RUN gaps. Keep their disclosures and
the finite Sprint32 evidence limits in the release notes and active record.

## 0.0.168 Sprints 30-31 follow-up publication authorization

On 2026-10-25 the owner reviewed the follow-up checkpoint (branch
`codex/s30-31-rules-and-model-refinement`), asked for a true lesser globe and a
fixed Hound sword grip, and wrote "When you're done here please proceed with
finalization, merging, pushing, and releasing a new version. You do not need
another approval from me." That covers the v0.0.168 release validator and
Sprint-level candidate gate, merging the follow-up PR into master, publishing
through `Publish-Release.ps1`, and checking the public download. The release is
0.0.168, one above the published 0.0.167; the publisher checks the tag again.

`tools/validate_expanded_summoning_sprints3031_followup_release168.py` admits,
relative to released v0.0.167 master `48e6fb4abf`:
- no identity change;
- the pinned production files and the version metadata;
- the released project file, unchanged;
- the rebuilt Lemure, Dretch and Hound Archon exports and source art, and the
  added sculpt module, each pinned to its reviewed bytes;
- its own static record.

The released roster and 1,179-choice census still hold. The historical sprint
and release validators stay as they were, including the v0.0.167 validator
that pins the released art. The release follows the v0.0.166 route: one
Sprint-level release candidate gate, a normal merge, then the ordinary
exact-reference publisher from clean, pushed `master`. Native evidence comes
from development candidates of the same product source, listed in
`docs/SPRINT30-31-REVIEW-FOLLOWUP.md`; the published DLL differs from them in
version metadata and build stamps. Known limits are listed in
`docs/RELEASE-NOTES-0.0.168.md`.

## 0.0.166 Druid rows and giant sizes publication authorization

On 2026-10-24 the owner reviewed the Druid duplicate and giant size fixes
(PR #71) and wrote "Could you go ahead and push, merge, and do a new release of
this?" That covers the v0.0.166 release validator and Sprint-level candidate
gate, merging PR #71 into master, publishing through `Publish-Release.ps1`, and
checking the public download. The release is 0.0.166, one above the published
0.0.165; the publisher checks the tag again.

`tools/validate_expanded_summoning_druid_giant_sizes_release166.py` admits,
relative to released v0.0.165 master `00ef53dd82`:
- no identity change;
- the eight pinned production files and the version metadata;
- the released project file, unchanged;
- no asset or source-art change;
- its own static record.

The released roster and 1,156-choice census still hold. The historical sprint
and release validators stay as they were. The release follows the v0.0.165
route: one Sprint-level release candidate gate and guarded reviews on that
candidate, a normal merge, then the ordinary exact-reference publisher from
clean, pushed `master`. The published DLL differs from the gated candidate's
only in its build stamps. Known limits are listed in
`docs/RELEASE-NOTES-0.0.166.md`.

## 0.0.165 cleanup follow-up publication authorization

On 2026-10-24 the owner reviewed the follow-up corrections (PR #69) and wrote
"Go ahead and merge and release please." That covers the v0.0.165 release
validator and Sprint-level candidate gate, merging PR #69 into master,
publishing through `Publish-Release.ps1`, and checking the public download.
The release is 0.0.165, one above the published 0.0.164; the publisher checks
the tag again.

`tools/validate_expanded_summoning_cleanup_followup_release165.py` admits,
relative to released v0.0.164 master `114564ac71`:
- no identity change;
- the six pinned follow-up production files and the version metadata;
- the released project file, unchanged;
- the ten pinned modified and four pinned added assets and source-art files,
  at exactly their reviewed bytes;
- its own static record.

The released roster and 1,156-choice census still hold. The historical sprint
and release validators stay as they were.

The branch passes one Sprint-level release candidate gate and guarded reviews
on that candidate. Its PR then merges normally, and the ordinary
exact-reference publisher runs from clean, pushed `master`:

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -Publish -ConfirmReleaseReady
```

The publisher's build stamps the merge commit and its own PDB path, so the
published DLL differs from the gated candidate's in those stamps only; v0.0.158
and v0.0.164 shipped the same way. Known limits are listed in
`docs/RELEASE-NOTES-0.0.165.md`.

## 0.0.164 Cleanup 2 publication authorization

On 2026-10-23, after reviewing the Summon Cleanup Iteration 2 gallery and a
Pro code review, the owner wrote "The artwork looks great" and authorized the
release once the review's checks are clear. That covers the v0.0.164 release
validator and Sprint-level candidate gate, merging PR #67 into master,
publishing through `Publish-Release.ps1`, and checking the public download. The
release is 0.0.164, one above the published 0.0.163; the publisher checks the
tag again.

`tools/validate_expanded_summoning_cleanup2_release164.py` admits, relative to
released v0.0.163 master `a35a3277a9`:
- no identity change;
- the 74 pinned Cleanup 2 production files and the version metadata;
- the 62 pinned project lines (compile items, the UniRx and Cloth module
  references and the Gorgon parameter content);
- the 33 pinned modified and 22 pinned added assets and source-art files, at
  exactly their reviewed bytes;
- its own static record.

The released Sprint 29 roster and 1,156-choice census still hold. The
historical sprint and release validators stay as they were.

The branch passes one Sprint-level release candidate gate and a guarded
creature review on that candidate. Its PR then merges normally, and the
ordinary exact-reference publisher runs from clean, pushed `master`:

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir '<private build references>' `
  -Publish -ConfirmReleaseReady
```

Known limits are listed in `docs/RELEASE-NOTES-0.0.164.md`.

## Selected Sprint 25 exact-artifact publication

The owner explicitly authorized native qualification, public promotion, PR #49
merge and the next available stable patch, then public-download/restoration
verification and final records. Master v0.0.158 is integrated normally; the
current expectation is v0.0.159, checked again by the publisher, not reserved.
Build once in `wt/s25` with `Invoke-KmgGate.ps1 -Level Sprint`; retain the
original identities of scoped reused native evidence. After fresh public
inventory/icon/all-eleven-root checks, use `Publish-Release.ps1` with
`-ReuseQualifiedCandidate -Sprint25GiantBodies -ProductPrNumber 49`, the exact
package/root/ledger/notes arguments. First run `-PreflightOnly` with the fresh
`-ExpectedBaseCommit` while PR49 is draft. Actual publication requires the
verified `-MergedReleaseCommit` and explicit `-Publish -ConfirmReleaseReady`.
These are separate modes; preflight creates no tag, release or promotion copy.
No rebuild stamps a later merge or reporting commit. No Sprint 26 is selected.

## Historical 0.0.158 publication authorization

On 2026-10-17, after testing `v0.0.157-visual-refinement-alpha.2`, the owner
wrote: "Alright, I have some changes to make, but this is an EXCELLENT
revision. Please merge this into master and cut a new full release. The next
stage of revisions are minor and can go when we have more summons added to
revise." The release is 0.0.158, one above the published 0.0.157. Draft
Sprint 25 (PR #49) renumbers when it releases, as the owner chose for
v0.0.157.

It ships the Expanded Summoning visual refinement
(`codex/expanded-summoning-visual-refinement-pilot`), which already carries
`master` through PR #54, the Brown-Fur startup-order and CotW controller
save-loading repair. `tools/validate_expanded_summoning_visual_refinement_release158.py`
admits, relative to released v0.0.157 master `2eed3944f6`:

- no identity change;
- the seven visual-refinement and thirteen startup-repair production files;
- the version metadata;
- six compile items;
- 57 assets modified in place to their pinned reviewed bytes;
- its own static record.

The historical sprint and release validators stay as they were. The refined
Tyrannosaurus and Deinonychus supersede the Sprint 24 art hashes only through
this validator.

The branch passes one Sprint-level release candidate gate and a guarded
creature review on that candidate. Its PR then merges normally, and the
exact-reference publisher runs from clean, pushed `master`:

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir `
  'C:\Dev\KingmakerGunslingerLab\private\refresh-2026-10-15\extracted\KingmakerGunslinger-private-build-references' `
  -Publish -ConfirmReleaseReady
```

The owner's in-game visual review is accepted provisionally for this release
("Let's assume that your repairs are good. Move forward with them."). Known
limits are listed in `docs/RELEASE-NOTES-0.0.158.md`.

## Visual refinement alphas — 2026-10-17

- **Alpha 1.** On the owner's instruction ("Please cut an alpha release. No need
  to run all the tests for a normal release."), prerelease
  `v0.0.157-visual-refinement-alpha.1` was published by hand. Its tag is at
  `95a5c2e2f0`, and it carries that commit's exact native-reviewed development
  package (`a2f00e7b…3c5a`).
- **Alpha 2.** On the request "merge master into your current work and build a
  fresh alpha release", `v0.0.157-visual-refinement-alpha.2` followed. Its tag
  is at merge `c035a9ba9f`, with package `81e4f3a9…ed5f`, and a guarded load
  check passed 6/6 on it.

Both were prereleases, never Latest, with `releaseQualification=false`. They
authorize nothing else.

## Controller-load alpha 3 authorization — 2026-10-17

After the output_log2 correction/local ZIP handoff, the owner requested:
"Please put it up in github." This authorizes one public test prerelease of
exact product `39c60fb5e9167f1b2fe35a07b545fa2a2ebaac2e`, including required
review-branch/tag push. Use `Publish-CotwActionBarAlpha.ps1 -AlphaVersion 3`
with its exact receipt/hash/MVID/evidence profile. Tag
`v0.0.157-controller-load-alpha.3`, prerelease / never Latest; reuse the tested
ZIP without rebuilding, full-suite/native rerun or qualification promotion.
The alpha 2 profile/pins remain unchanged and cannot select the new product.
No default-branch merge, stable release, game installation or unrelated alpha
change is authorized. See [notes](RELEASE-NOTES-CONTROLLER-LOAD-ALPHA-3.md).

## Controller-load alpha 2 authorization — 2026-10-17

The owner subsequently asked to push another alpha to test and clarify whether
Gunslinger needs an accompanying change. This authorizes one public test alpha
of exact KMG product `92b442c06dd8d13f246ca006fdda6382b9eb6236`, including its
review-branch/tag push. `Publish-CotwActionBarAlpha.ps1` accepts only its pinned
development receipt, ZIP/DLL/MVID and 39-assertion evidence log. Publish tag
`v0.0.157-controller-load-alpha.2` as prerelease / never Latest; retain
releaseQualification=false. No full suite, rebuild, native run, merge or game
installation is selected. This is the Gunslinger update itself; no companion
Buff Planner or CotW update is part of the repair. See
[alpha notes](RELEASE-NOTES-CONTROLLER-LOAD-ALPHA-2.md). All stable release and
other development-candidate publication guards remain unchanged.

## Brown-Fur alpha 1 authorization — 2026-10-17

After the local repair handoff, the owner explicitly requested: "Could you
publish a new alpha build for me to test please?" This supersedes the earlier
no-publication / remote-write boundary for this one test prerelease only.
It does not authorize a stable release, default-branch merge or installation.

Publish the exact tested product `913dfd6e89386ff233849f06f902ca8ea2de239e`
as **v0.0.157-brown-fur-alpha.1**, following the repository's earlier convention
of a distinct alpha tag over unchanged UMM version metadata. UMM still displays
0.0.157. Do not rebuild, change GUIDs, relabel the binary's test provenance,
mark Latest, or replace any existing stable tag/asset.

This is a narrow owner-authorized **public unqualified preview** of a development
artifact, not a promotion to a qualified release. The stable publisher and its
development-proof refusals remain unchanged. The selected package keeps its
development receipt; only a sanitized alpha manifest is public. Other development
candidates remain private. See [alpha notes](RELEASE-NOTES-BROWN-FUR-ALPHA-1.md).

```powershell
# First commit and push the clean review branch through the project push guard.
./scripts/Test-BrownFurAlpha.ps1
./scripts/Publish-BrownFurAlpha.ps1 -Publish -ConfirmAlphaTestPublication -WhatIf
./scripts/Publish-BrownFurAlpha.ps1 -Publish -ConfirmAlphaTestPublication -Confirm:$false
```

The alpha-specific publisher revalidates the frozen source/receipt/package,
checks exact native evidence identity and remote source ancestry, copies the
ZIP byte-for-byte, tags the product commit, verifies all uploaded draft asset
digests, and only then publishes prerelease / not Latest. It verifies the public
download SHA-256 and unchanged stable Latest. It refuses existing release/tag
collisions and never clobbers an asset. No full build/runtime campaign is selected.

## Qualified Sprint 21 artifact promotion

The October 11 owner closure mission authorizes PR #36 merge and stable release
only after its complete closure ledger qualifies. The policy requires one frozen
candidate pipeline and exact artifact promotion. Use the tested package from its
unchanged candidate checkout; reporting and merge commits have separate provenance.
The explicit promotion path does not compile or replace the tested ZIP:

```powershell
.\scripts\Publish-Release.ps1 -ReuseQualifiedCandidate `
  -CandidateRepositoryRoot '<actual frozen candidate checkout>' `
  -PackagePath '<actual validated Build-Local ZIP>' `
  -QualificationLedgerPath 'planning/SPRINT21-CLOSURE-LEDGER.json' `
  -MergedReleaseCommit '<verified PR36 merge SHA>' `
  -Publish -ConfirmReleaseReady
```

Run from the clean, pushed Sprint 21 reporting branch. The publisher requires the
merged master lineage, unchanged product inputs, exact candidate/source/package
identity, immutable proof hashes, every mandatory coverage row, native fixture
cleanup and exact actual human-installation restoration. It refuses an existing
stable tag/release. Any narrowly authorized inherited failed exception remains
failed and must meet the owner mission's matched-baseline conditions and appear
in the notes/manifest. Earlier release procedures below retain their historical
authorization and original build cadence.

## Historical 0.0.157 publication authorization

On 2026-10-16 the owner reviewed the alternate summoning sources checkpoint
(PR #52, third pass with its evidence matrix) and wrote: "This look close to
ready to go. Pro has some recommendations for finalizations." followed by a
review's narrow correction pass, and then "After that, please merge tihs, push
it to remote, and cut a new release, incrementing the version number." Asked
which number to use because draft Sprint 25 (PR #49) already carries 0.0.157,
the owner chose "0.0.157 (Recommended)": one above the published 0.0.156, with
Sprint 25 renumbering when it releases. That accepts the checkpoint's stated
limits: the owner checklist cases (hotbar binding, saved-shortcut cold load,
a turn-based round, a scroll-required menu) are not run, and the
blocked-family shortcut load and grapple/swallow reset on reload need
maintainer fixtures (see `docs/ALTERNATE-SUMMONING-SOURCES.md`).

The release is 0.0.157. The branch passes one Sprint-level `Build-Local`
release candidate gate and the guarded alternate summoning native scenarios
on that candidate before its PR merges normally; the existing exact-reference
publisher then runs from clean, pushed `master` with the refreshed private
reference bundle:

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir `
  'C:\Dev\KingmakerGunslingerLab\private\refresh-2026-10-15\extracted\KingmakerGunslinger-private-build-references' `
  -Publish -ConfirmReleaseReady
```

## Historical 0.0.156 publication authorization

On 2026-10-15 the owner reviewed the firearm RTWP kill-continuation
checkpoint (second review revision, guarded native run 491/491) and wrote:
"I think this is satisfactory. If you feel the goals set out to be
accomplished in this mission are adequately resolved, I think we can finalize
this and merge it and cut a new release." and then "I explicitly allow it."
That accepts the checkpoint's stated limits: the original within-full-attack
symptom was not reproduced in the save-free fixture, the owner's live RTWP
check was not performed, and the recorded open design questions remain open
(see `docs/FIREARM-RTWP-KILL-CONTINUATION.md`).

The release is 0.0.156, one above the published 0.0.155. The fix branch
passes one Sprint-level `Build-Local` candidate gate and the guarded firearm
native scenario before its PR merges normally; the existing exact-reference
publisher then runs from clean, pushed `master` with the refreshed private
reference bundle (the older bundle lacks `UnityEngine.PhysicsModule.dll`):

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir `
  'C:\Dev\KingmakerGunslingerLab\private\refresh-2026-10-15\extracted\KingmakerGunslinger-private-build-references' `
  -Publish -ConfirmReleaseReady
```

## Historical 0.0.154 publication authorization

On 2026-10-15 the owner reviewed the animal-companion Gunslinger eligibility
checkpoint and wrote: "This is acceptable. Please merge and cut a release."
That accepts the checkpoint's stated limits: Gunslinger keeps Fighter's
selector presentation, no real companion was observed in game, and Call of the
Wild's Eidolon, Phantom and Dragon companions remain a separate follow-up.

The release is 0.0.154, one above the published 0.0.153. The fix branch passes
one Sprint-level `Build-Local` candidate gate before its PR merges normally;
the existing exact-reference publisher then runs from clean, pushed `master`:

```powershell
.\scripts\Publish-Release.ps1 -ReferenceBundleDir `
  'C:\Dev\KingmakerGunslingerLab\private\extracted-references\KingmakerGunslinger-private-build-references' `
  -Publish -ConfirmReleaseReady
```

## Supported release baseline

Kingmaker Gunslinger `0.0.120-elemental-races-completion` targets:

- Pathfinder: Kingmaker Enhanced Plus Edition 2.1.7b;
- Unity Mod Manager 0.32.4 API contracts; guarded 0.0.119 runtime testing uses
  UMM 0.33.0.0, with 0.32.4 runtime acceptance deferred to owner testing;
- Harmony 1.2 through `0Harmony12.dll`;
- .NET Framework 4.7;
- C# 7.3;
- Windows Release/AnyCPU.

Game, Unity, Unity Mod Manager, Harmony, Newtonsoft, compiler, save, and local
configuration files are build inputs only. They must not be committed or bundled
as extra binaries in the UMM package.

## Machine prerequisites

Install Git, GitHub CLI, Python 3, Visual Studio 2022 Build Tools with MSBuild
and the .NET desktop build workload, and the .NET Framework 4.7 targeting pack.

Authenticate GitHub CLI once:

```powershell
gh auth login
gh auth status
```

Copy the ignored game-path example:

```powershell
Copy-Item .\GamePath.props.example .\GamePath.props
```

The checked-in example already points to the usual Steam installation:

```text
C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker
```

Unity Mod Manager must already be installed for Kingmaker, including:

```text
Kingmaker_Data\Managed\UnityModManager\UnityModManager.dll
Kingmaker_Data\Managed\UnityModManager\0Harmony12.dll
```

On a fresh Windows installation, remove Mark-of-the-Web from the locally
installed UMM files before .NET Framework contract tests:

```powershell
$umm = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker\Kingmaker_Data\Managed\UnityModManager'
Get-ChildItem $umm -File -Recurse | Unblock-File
```

## Ordinary release build

From a clean checkout:

```powershell
powershell -NoLogo -NoProfile -ExecutionPolicy Bypass `
  -File .\scripts\build.ps1 `
  -Configuration Release `
  -Clean `
  -Package
```

The build runs version-aware repository validation, the complete
dependency-free test suite, production compilation, strict build-output
validation, SoundBank validation, deterministic ZIP creation, and strict UMM
package validation.

## Historical 0.0.138 publication authorization

On 2026-09-23 the owner reviewed the Better Vendors progression candidate
(PR #22), including its stated limits. The owner then wrote: "Run the final
tests. IF they have issues, please address them. If not, please proceeding
with committing, merging, pushing to remote, incrementing the version number
and cutting a new release."

The candidate already carries 0.0.138, one above the last published 0.0.137,
so the release version is 0.0.138. After the final gates, `master` is
fast-forwarded to the tested branch commit, so the released commit is the one
the guarded runtime check exercised. The existing exact-reference publisher
then runs from clean, pushed `master`.

The five merchant and persistence acceptance areas in
`docs/BETTER-VENDORS-COMPATIBILITY.md` were NOT RUN, because no kingdom-stage
test save was authorized. Asked to confirm, the owner replied: "Yes confirm
those are waived. I will test that in my main game and revisit this thread if
it's broken." The owner also permitted updating the 0.0.138 validator from its
candidate state to this release state. The five areas remain open and must not
be reported as qualified. Save/load compatibility is unverified.

## Historical 0.0.134 publication authorization

The owner accepted Magic Circle PR #19, including the shared lease follow-up,
and explicitly requested finalization, merge to master, push and a new release.
Integrate master 0.0.133 without dropping its Word of Recall Favored Class repair.
Use the existing exact-reference publisher from clean pushed master after the
0.0.134 candidate passes required gates and focused guarded native checks.
Retain exact artifact attribution, prior artwork approval and honest qualification
limits; verify downloaded public assets and restore the normal-play installation.
See `planning/MAGIC-CIRCLE-RELEASE-134.md` and `docs/RELEASE-NOTES-0.0.134.md`.

## Historical 0.0.132 publication authorization

The owner explicitly requested merge to master, push and a public release of
the icon art overhaul on 2026-09-18 ("Please merge to master, push to remote,
and cut a release. I will install that release on my main computer and test
the icons there."). Use version 0.0.132 from merged, clean, pushed master,
with the existing exact-reference publisher and current notes. Preserve the
qualification evidence, honest limits and owner review materials under
reports/icon-overhaul and planning/ICON-OVERHAUL-STATE.md. Focused guarded
runtime checks qualified the versioned artifact before publication; verify
the downloaded public ZIP/checksum/manifest and preserve installed settings
and other mods.

## Historical 0.0.129 publication authorization

The owner accepted the completed Recall/automatic-reader mission and explicitly
requested merge, push and a new full public release on 2026-09-13. Preserve the
accepted candidate's evidence and limitations in Z-RECALL-AND-SMART-SCROLL-STATE.md.

## Historical 0.0.119 publication authorization

The owner subsequently instructed: "You can forego the remaining tests. Please
wrap things up, commit, push to origin, and cut the release." This supersedes
the remaining native-repeat requirements in the original plan below. Preserve
completed results with their exact artifact identities; do not claim the sealed
release binary passed runtime tests that were waived. The existing publisher's
built-in deterministic build/package/provenance checks remain in use.

## Original 0.0.119 release gate plan

The owner authorized a normal public patch from the dedicated repair branch,
without merging or modifying master. Use the existing provenance-checked
`Publish-Release.ps1` with `-ReleaseBranch codex/teleportation-post-release-hardening`
and `-AllowNonDefaultReleaseBranch` only after the same clean committed artifact
passes all 45 required fresh-process launches and the original-configuration
restoration startup. Build twice with the exact reference bundle and compare
ZIP/DLL bytes; the publisher repeats both builds. Recheck public releases before
publication, preserving all historical tags/assets. Download the public ZIP,
checksums and manifest again, independently compare them with the runtime-tested
artifact, validate the strict package and install that exact public ZIP while
preserving existing settings. Curated final evidence belongs in the hardening
report; raw saves/packages/runtime artifacts remain ignored.

## Historical release authorizations

The public master 0.0.115 Share Transmutation fix is incorporated into this
branch. Its authorized publication and its NOT-RUN save-backed gameplay
record remain distinct from this mission's unpublished release checkpoints.

The owner explicitly authorized finalizing, merging, pushing, and publishing
0.0.116. The accepted content candidate passed the complete domain suite,
24-state module boundary matrix, and guarded shop, firearm, and purchase
save/load scenarios. Release sealing reuses that unchanged-source evidence and
checks the rebuilt release artifact through the guarded runtime workflow.
Exact fingerprints and results belong in the task report. Historical 0.0.114
compatibility evidence stays pinned to that package; 0.0.115's separate
save-backed API qualification is not inferred from these content scenarios.

The owner accepted the installed 0.0.117 stabilization candidate and explicitly
authorized finalization, integration with latest master, merge, push and public
release on 2026-09-07. This supersedes the earlier candidate-only boundary.
The prior acceptance handoff and incremental notes remain historical evidence;
the [public release report](ELEMENTAL-RACES-0.0.117-PUBLIC-RELEASE.md) records the
new authorization and final artifact verification.

Where installed UMM targets a newer framework, pass `-ReferenceBundleDir` to
the publisher to use the existing provenance-checked `Build-Local.ps1` path
for both clean deterministic builds. It runs the same source, full domain,
output, SoundBank, and strict package gates. No installed UMM/Harmony files
are changed. If the legacy external Unity output is absent, Build-Local uses
the tracked bundle only after the existing manifest hash check succeeds.

Release 0.0.117 preserves all existing elemental identities and publishes only
nineteen implemented alternate traits. Treacherous Earth and Nereid Fascination
remain registered but unavailable. The accepted artifact passed 1,458 tests,
259 harness preflight checks and 13,847 assertions across 28 guarded processes.
Release sealing preserves gameplay source and assets, compares the new payload
against that accepted artifact, and verifies the rebuilt DLL's final commit
through focused guarded character-creation, native respec and load checks.
Earlier matrix evidence retains its original artifact attribution. The owner's
acceptance does not fabricate individual full-screen checklist results.

The GitHub repository's release branch is `master`. Before publishing, make
`master` the repository's GitHub default branch. The publisher blocks a default
branch mismatch unless `-AllowNonDefaultReleaseBranch` is supplied deliberately.

After explicit owner authorization, create a draft release for inspection:

```powershell
powershell -NoLogo -NoProfile -ExecutionPolicy Bypass `
  -File .\scripts\Publish-Release.ps1
```

Publish only the owner-approved release:

```powershell
powershell -NoLogo -NoProfile -ExecutionPolicy Bypass `
  -File .\scripts\Publish-Release.ps1 `
  -Publish `
  -ConfirmReleaseReady
```

The publisher:

1. requires a clean, fully pushed `master`;
2. verifies GitHub CLI authentication, the remote repository, visibility, and
   version metadata;
3. runs the complete build and package pipeline twice;
4. requires byte-identical package and DLL hashes across both clean builds;
5. validates the final release copy;
6. creates `SHA256SUMS.txt` and `release-manifest.json`;
7. creates and pushes annotated tag `v<Info.json Version>`;
8. creates or refreshes a GitHub release, remaining draft unless `-Publish`
   is supplied; and
9. uploads the actual UMM ZIP, checksum, and manifest.

A published release is immutable project history. The script refuses to replace
one. Any later code change requires a new version, validator entry, changelog
section, and release asset.

## End-user download test

After publication, download the named file under **Assets**. Do not download
GitHub's automatic **Source code (zip)** archive.

```powershell
gh release download v0.0.117 `
  --repo howardreith/KingmakerGunslingerAndOtherTabletopRules `
  --pattern 'KingmakerGunslinger-0.0.117-elemental-char-gen-stabilization.zip' `
  --dir "artifacts\release-download\0.0.117"
```

Drag that downloaded ZIP directly into Unity Mod Manager's Mods tab. The
installed layout must contain one `KingmakerGunslinger` directory with
`Info.json`, `KingmakerGunslinger.dll`, the approved assets, blueprints, and
documentation. The package validator rejects foreign game, UMM, Harmony,
Newtonsoft, compiler, or symbol binaries.
