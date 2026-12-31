<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r01-review part=1/2 sha256=78a737b5036597755c927189a8e3b9fa70733fd1b4f3e7a0fbabd104abd2a360 -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 1 — candidate `521979dc64`

**Decision:** `changes_required` — The candidate makes substantial progress and the focused gate passed. Several compatibility decisions can still qualify an unverified provider, hook or live graph. The controlled-provider staging guard also admits an unlisted change in a concrete duplicate-manifest case. Required localization, installer and native evidence remains incomplete.

Continuation for Claude
Repair the provider and Harmony binding checks, the corrected-slot classification, the favored-class readiness and independence checks, and the Rage graph inspection. Correct the controlled-provider admission guard and verify its positive and negative behavior before further live use. Make the localized pair checks exercise real short translated content, restore the exact patch state after the stacking fixture, and give each validation profile independently declared expectations. Complete the missing installer refusal cases and affected native threshold checks, then reconcile the evidence ledger with the observations. The structured findings identify the individual triggers and resolving evidence. Preserve the original controls, released identities, independent optional routes and guarded runtime procedures. Reuse unchanged evidence where policy allows, rerun affected checks and closest controls, and keep the reported Chinese files explicitly unverified unless authorized exact inputs become available. No unrelated gameplay, release, installation or reporter-contact work is authorized by this review.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Controlled-provider admission can accept undeclared file changes
- Location: `scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:438`; acceptance: A02, A03
- Basis: `protected_guarantee` — guarantee:safety,instruction:docs/VALIDATION-POLICY.md; origin: first_review (The new controlled-provider admission path is part of this candidate.)
- Consequence: The guarded launcher can stage an unlisted change and treat subsequent comparisons against that changed tree as successful. This defeats the stated controlled-fixture boundary and undermines the behavioral evidence.
- Evidence: LoaderCompat.Common.ps1 lines 429–443 count differences and manifest entries without establishing a one-to-one correspondence. Assert-LcControlledProviders subsequently compares against the supplied rebuilt tree. The added safety cases do not cover repeated manifest paths.
- Trigger: A controlled manifest repeats the same changed DLL entry while another file in that mod directory also differs from the pristine copy.
- Expected: Each separately authorized provider DLL substitution has one unique normalized path and exactly the declared old and new hashes. Every other manifest entry remains identical to the pristine tree.
- Actual: Resolve-LcControlledProviders validates each listed hash but compares only the number of tree differences with twice the number of manifest rows. It also counts repeated paths in $seen. Repeating one valid DLL entry twice allows four differences, including a changed settings file alongside that DLL. The resulting tree is then recorded as the trusted staging tree.
- Why it blocks / does not: Controlled staging is a mandatory runtime safety boundary. A concrete input can pass admission while changing an undeclared file.
- Requested correction: Reject duplicate normalized paths and compare the actual path-and-hash differences with the precise declared substitutions. Restrict substitutions to the intended provider files of the authorized fixture. Preserve post-staging verification and transactional restoration.
- Requested evidence: Run the focused offline loader safety checks before further live use. Include a valid substitution, repeated and case-variant paths, a repeated entry plus an unrelated modified file, an undeclared added or removed file, and a staged-byte mismatch. Record the command and result.

**R1-F2** · P1 · defect · blocks readiness — Provider discovery does not establish the required live UMM binding
- Location: `src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs:56`; acceptance: A03, A07, A09, A12
- Basis: `requirement` — mission,exit:1; origin: first_review (The shared provider observation and all four consumer decisions are in the first review scope.)
- Consequence: An orphaned, disabled, incorrectly owned or unreadable CotW can be patched or reported compatible. An ambiguous provider can also receive an inaccurate absence diagnosis or bypass a reference-profile uniqueness check.
- Evidence: CotwSpontaneousSlotCompatibility.Install lines 56–62, UrbanCotwCompatibilityRuntime.Reconcile lines 32–45, and FavoredClassHostAdapter.Inspect lines 131–179 and Single lines 405–409. OptionalProvider.Find demonstrates that live assembly ownership is observable. The new domain tests inject provider states after discovery.
- Trigger: CotW remains loaded after its entry is disabled or fails initialization, an assembly has no readable location, or a second provider copy is present with an otherwise exact reference pair.
- Expected: At the appropriate initialization point, each consumer establishes a unique correct live provider and the required UMM state, with readable identity and the same loaded assembly used for inspection and execution.
- Actual: The slot installer selects an assembly solely by AppDomain simple name and proceeds even when ProviderBuild reports an unavailable file hash. Rage also selects by simple name without checking the owning UMM entry. The favored-class adapter checks several UMM flags but omits CotW.Enabled, collapses duplicate mod IDs into absence, and performs its duplicate-assembly check only for alternate pairs.
- Why it blocks / does not: A2 explicitly requires rejection of stale, disabled, duplicate, misbound and unreadable providers before a capability is enabled.
- Requested correction: Complete the live provider binding checks across the consumers, retaining their distinct timing and bounded readiness behavior. Distinguish expected absence, disabled state, ambiguity and unreadable identity. Apply the uniqueness guarantee to reference and rebuilt profiles without permanently caching an early pending observation.
- Requested evidence: Exercise production discovery with reference and rebuilt providers, an orphaned loaded assembly, disabled and failed entries, duplicate IDs or assemblies, an unreadable file and a later-ready provider. Show the affected route declining safely and healthy neighbors remaining available.

**R1-F3** · P1 · defect · blocks readiness — Reviewed method definitions are not bound to the effective Harmony hooks
- Location: `src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs:147`; acceptance: A03, A07, A09, A10, A12
- Basis: `requirement` — mission,exit:1; origin: first_review (The candidate introduces alternate-build method qualification and relies on these live hooks to make its decisions.)
- Consequence: An unchanged reviewed method can coexist with a missing, redirected, duplicated or different installed hook. The installer can report a repair on an unused prefix, or stacking can offer a row without the verified member-granting behavior.
- Evidence: CotwSpontaneousSlotCompatibility.cs lines 68–84 and 143–166, ProviderContract.cs lines 283–289, ToxicantGunChemistStack.cs lines 301–309, and UrbanCotwCompatibilityRuntime.cs lines 200–211. The headless positive control explicitly installs the expected native prefix before calling the installer. The FC contract documents the LoadDictionary ordering dependency.
- Trigger: A rebuild keeps the reviewed method body while changing which method Harmony registers, or the expected provider patch is missing or duplicated on the native target.
- Expected: The uniquely reviewed method is the effective patch on the required native target, with the required ownership, multiplicity and relevant ordering. Foreign neighbors retain their behavior.
- Actual: The slot target check flattens constructor arguments from attributes named HarmonyPatch. The actual native patch list is read only for diagnostics. The stacking and Rage consumers accept any postfix with a matching assembly, type name and method name. ProviderContract separately finds one matching method digest, without tying that MethodInfo to the registered patch. The favored-class loading contract similarly hashes the postfix body without verifying the registration and ordering it relies on.
- Why it blocks / does not: The mission requires the actual Harmony12 binding and verified installed implementations. Matching a definition and independently matching a patch name leaves a material false-readiness path.
- Requested correction: Bind the reviewed MethodInfo and actual Harmony registration together at each applicable consumer. Verify the target and required order through the installed Harmony12 surface, reject missing or ambiguous effective hooks and preserve unrelated owners. Avoid treating a matching attribute name as sufficient evidence.
- Requested evidence: Provide production-path negatives with a convincing patch declaration but no effective registration, a redirected target, a same-named unreviewed overload and duplicate registrations. Show no slot mutation or false stack offer, correct Rage and loading decisions, and unchanged foreign patch metadata.

**R1-F4** · P1 · defect · blocks readiness — Already-correct slot classification bypasses conversion verification
- Location: `src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs:151`; acceptance: A10, A12
- Basis: `requirement` — mission,exit:1; origin: first_review (The new three-way slot decision is being reviewed for the first time.)
- Consequence: Unknown conversion behavior receives a positive upstream-correction diagnosis and the player loses the warning that compatibility remains unresolved.
- Evidence: CotwSpontaneousSlotCompatibility.cs lines 149–154 return before contract.Problem(ProviderContract.SlotConversion). The offline records exercise corrected and altered-helper files separately.
- Trigger: A rebuild fixes all three slot reads while changing canBeUsedOn, another conversion helper or the relevant settings accessor.
- Expected: Only a corrected prefix with the reviewed settings and conversion behavior receives the already-correct verdict. Unknown variants remain untouched with a precise warning.
- Actual: VerifyContract returns immediately when the prefix digest equals CorrectPrefix. The SlotConversion helper and settings contract is checked only for DefectivePrefix. A corrected receiver with an incompatible conversion helper is consequently reported as already correct.
- Why it blocks / does not: A6 requires positive proof of the conversion contract for a verified upstream correction. Both unknown and corrected code stay untouched, but their verdicts and diagnostics must differ.
- Requested correction: Require the relevant helper and settings evidence before returning a verified corrected verdict. Retain distinct defective, corrected and unknown decisions.
- Requested evidence: Run a corrected-prefix fixture with an independently altered helper or settings accessor, alongside pure corrected and defective controls. Assert the exact verdict, warning and unchanged Harmony state for the incompatible corrected fixture.

**R1-F5** · P1 · defect · blocks readiness — Favored-class graph qualification misses wrong identities and progression defects
- Location: `src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs:298`; acceptance: A03, A04, A05, A07
- Basis: `requirement` — mission,exit:1; origin: first_review (The alternate-build graph proof and the associated acceptance fixtures are part of this change.)
- Consequence: An incorrect registered choice or malformed progression can qualify, leading to missing or doubled rewards. Conversely, a Gunslinger-specific defect can suppress valid elemental choices or produce an incorrect refusal reason.
- Evidence: FavoredClassHostAdapter.cs lines 255–280 and 298–322, FavoredClassHostContract.cs lines 449–469. The dependency policy fixes the shared favored-class choice GUID. ProviderContract explicitly leaves resource identities to live checks. RuntimeTestRunner.FavoredClassHostDefects.cs lines 158–166 and LocalizedCompatibilityTests.cs lines 115–116 manufacture true generic-presence flags for the absent-entry case.
- Trigger: An alternate provider supplies another library-owned object as a shared choice, duplicates a progression level or selection, or omits only the Gunslinger row from a class map.
- Expected: Shared menus, completion marker and generic leaves have the required identities and semantics. Gunslinger has exactly the expected progression and one selection grant at each level 1 through 20. Its own missing or invalid entry does not invalidate independently proven elemental routes.
- Actual: The rebuilt graph check verifies shared objects against their own AssetGuid values. It does not establish their expected identities or distinguish the full and partial skill leaves. The Gunslinger progression accepts any 20 entries containing the selection, including repeated levels or repeated grants. GraphProblem also rejects the entire host when a Gunslinger-only map entry is missing from one map or has a bad identity. When both rows are absent, the live adapter sets both generic-presence flags false, so the earlier generic-rewards-missing check masks gunslinger-not-scanned.
- Why it blocks / does not: A3 makes positive published identities, correct 20-level rewards and independent Gunslinger readiness explicit requirements with save and numerical consequences.
- Requested correction: Verify the expected shared identities, ownership, distinct generic leaves and relevant rank properties. Check actual level numbers and grant multiplicity. Separate Gunslinger-specific graph problems from shared readiness and evaluate missing-entry diagnostics against the observations the adapter really produces.
- Requested evidence: Exercise the real graph reader with a substituted registered shared choice, aliased skill leaves, repeated or missing levels, a double grant, and absent or inconsistent Gunslinger map rows. Show correct refusal scope, no partial publication, and unchanged eligible elemental options and effects.

**R1-F6** · P1 · defect · blocks readiness — Reward-only checks and shared readiness are applied to the wrong routes
- Location: `src/KingmakerGunslinger/FavoredClass/FavoredClassHostContract.cs:293`; acceptance: A03, A04, A07
- Basis: `requirement` — mission,exit:1; origin: first_review (The independently qualified Mostly Human and stacking routes are new responsibilities of this candidate.)
- Consequence: A reward-only incompatibility can remove independently valid human access. Shared initialization failures can pass another route, and a failed attachment can be reported as available.
- Evidence: FavoredClassHostContract.cs lines 291–294, 351–365 and 391–429, FavoredClassHostAdapter.cs lines 163–183, 191–205, 236–280 and 325–375, and FavoredClassIntegrationCoordinator.cs lines 175–188 and 428–447. Domain route tests vary behavior entries while leaving the shared required-member observation intact.
- Trigger: A compatible race check survives a removed reward-only method, or an initialized-looking host references another library, or the scoped race patch fails to attach.
- Expected: Each route requires only its own member shapes and behavior plus genuinely shared live host readiness. A failed bridge is reported as unavailable and cannot widen race access.
- Actual: EvaluateRaceRoute uses rewardMembers=true, so a missing full-rank prerequisite or custom bonus method blocks Mostly Human through the shared MissingMember field. Inspect and Resolve also read reward-only members for other routes. In the opposite direction, a stale Main.library is recorded inside GraphProblem, which EvaluateRaceHost ignores, while ResolveStack checks only non-null library and completion fields. The coordinator can report mostlyHumanAccess=kept even when PrepareAncestryBridge caught a failure and cleared the scope.
- Why it blocks / does not: The mission explicitly protects scoped Mostly Human access and independent stacking while requiring genuine shared host readiness.
- Requested correction: Separate shared library and completion ownership from bonus-menu checks. Scope reflection, required-member errors and exceptions to their consumers. Base the access diagnostic on successful bridge preparation. Preserve bounded retries and the existing integration-off behavior.
- Requested evidence: Use controlled missing-member and ambiguous-member fixtures in addition to changed method bodies. Demonstrate Mostly Human with a missing reward-only helper and bonus publication off, independent stacking, refusal for a stale shared library, and an attachment failure that leaves no active widened scope or false kept message.

**R1-F7** · P1 · defect · blocks readiness — Rage qualification discards conflicting actions before checking duplicates
- Location: `src/KingmakerGunslinger/UrbanBarbarian/UrbanCotwCompatibilityRuntime.cs:118`; acceptance: A09
- Basis: `requirement` — mission,exit:1; origin: first_review (The new alternate Rage reader and status qualification are reviewed for the first time.)
- Consequence: The status can claim verified compatibility while a protected power is applied under the wrong condition, applied twice or given different lifetime behavior. The same clone relationship does not independently validate native semantics.
- Evidence: UrbanCotwCompatibilityRuntime.cs lines 118–129 and 145–179, UrbanCotwCompatibilityPolicy.cs lines 182–197. The negative domain tests mutate already-projected strings. The planning correction about the actual Rage marker is not accompanied by a retained decisive action and descriptor observation in the supplied extracts.
- Trigger: A rebuild retains the expected step and adds another way to grant the same buff, or changes application fields on the native action shared with the Urban clone.
- Expected: The finalized protected native and Urban actions have the reviewed condition and application behavior, with no additional conflicting applications or endings. Legitimate unrelated powers remain permissible.
- Actual: The Rage reader reduces recognized activation steps to condition names and a buff GUID, discards unrecognized actions, and then filters the result to exact expected strings. An additional application of a protected buff through another condition or an unconditional action disappears from the comparison. Application semantics such as child ownership are omitted. SameActions only compares the native and Urban action references, so the same incorrect action on both sides can pass.
- Why it blocks / does not: A5 requires the actual condition, descriptor, ownership and absence of duplicates to be established before a supported status is shown.
- Requested correction: Inspect the relevant action and condition fields before projecting the graph. Detect any additional or malformed occurrence affecting a protected buff, including an otherwise unrecognized action. Establish the actual reference marker and descriptor through a retained sanitized observation. Keep this status-only and leave Controlled Rage behavior unchanged.
- Requested evidence: Exercise the production reader with a wrong condition under the same component type, a valid step plus a differently guarded or unconditional duplicate, altered application ownership, and an unrelated extra power. Record the resulting UMM text, reason and unchanged core behavior, with an original and equivalent positive control.

**R1-F8** · P2 · defect · blocks readiness — The stacking and presentation checks still assume long English text
- Location: `tools/LoaderCompatHarness/GunChemistStackProbe.cs:527`; acceptance: A08
- Basis: `requirement` — mission,exit:1; origin: first_review (A7 expressly names both presentation probes and A08 requires the localized positive and conflicting-identity cases.)
- Consequence: A valid translated pair can fail the roster and presentation checks or throw during observation. Conversely, a misleading row indistinguishable from a standalone member can pass the new content test. The reported A08 pass cannot demonstrate the requested localized presentation behavior.
- Evidence: GunChemistStackProbe.cs lines 330–344 and 527, GunChemistPresentationProbe.cs lines 1295–1306, ToxicantStackRules.cs lines 187–192, and LocalizedCompatibilityTests.cs lines 126–140. No paired zhCN result appears in the mission evidence.
- Trigger: The combined row has a useful translated name and a description shorter than 40 characters, or it copies a standalone member's display text.
- Expected: Short useful localized names and descriptions work without an English or length assumption. Rendered content is checked separately from the GUID, internal name, parent, ordered members, placement and ownership.
- Actual: ProveStackRow still requires the English display string and a description longer than 80 characters. The presentation probe requires the English name and takes Substring(0,40) on the rendered description. Production TextProblem accepts any non-whitespace content, and the new positive native fixture explicitly reuses the standalone Toxicant name for the pair. The short-text domain case supplies IdentityEquivalent=true directly. The supplied localized sessions use enGB.
- Why it blocks / does not: This is an explicit localization acceptance requirement. The remaining fixed substring can fail on precisely the input the mission introduces.
- Requested correction: Make both probes compare meaningful localized content safely while retaining the structural and placement checks. Use a genuine localized pair label and short description in the real registration fixture, including a conflicting identity with identical displayed text. Ensure a standalone member's presentation is not accepted as useful pair content merely because it is nonempty.
- Requested evidence: Show the same binaries under English and zhCN where relevant, with short translated text, one valid reuse, a same-text conflicting identity, no exception, no duplicate and the correct visible row and description.

**R1-F9** · P1 · evidence_gap · blocks readiness — The A10 and A12 installer evidence omits required refusal cases
- Location: `tests/CotwSpontaneousSlotProbe.cs:192`; acceptance: A10, A12
- Basis: `required_evidence` — mission,exit:2; origin: first_review (These named headless cases are explicit final acceptance obligations in the enrolled mission.)
- Consequence: The most sensitive compatibility change is marked fully passed without several required counterexamples or a decisive observation that the installer preserves ownership and reports the observed build when diagnostics fail.
- Evidence: docs/evidence/localized-compat/offline.json contains five installer rows. CotwSpontaneousSlotProbe.cs lines 169–170, 192–203, 261–292 and 334–342 show the extent of the exercised probes. The guide marks A10 through A12 PASS together.
- Trigger: The final handoff labels the installer matrix PASS based on the current five rows and the generic altered-prefix result.
- Expected: Each required unsafe variant is rejected by the production installer in an authorized fresh isolated process, with exact patch ownership and cleanup observations, and the observed MVID is verified on successful installation.
- Actual: The offline ledger contains original, rebuilt, corrected, one unspecified altered-prefix case and one changed-helper case. It does not establish the same-length branch, wrong receiver, two-read, four-read, unsupported-game and duplicate-host cases. RunUntouched checks the total number of patched methods, which cannot detect changed ownership on an already patched method. The probe invokes a failing diagnostic after successful installation and does not capture the actual success MVID or refusal log.
- Why it blocks / does not: A10 and A12 explicitly require the missing variants and observed installer behavior. The positive conversion and A11 coverage do not resolve those gaps.
- Requested correction: Complete the missing isolated installer matrix. Capture target and prefix patch metadata and the emitted decision and build identity. Exercise diagnostic failure during installation separately from a real installer failure. Record each expected and observed result distinctly in the evidence.
- Requested evidence: Supply sanitized per-case results for the same-length branch, wrong receiver, two and four wrong reads, unsupported game, duplicate host, corrected and altered-helper cases, drift, failed installation and diagnostic failure. Include before/after owners, order and own-transpiler count, the success MVID, explicit isolated-root invocation and the original and rebuilt conversion controls.

**R1-F10** · P1 · evidence_gap · blocks readiness — The stacking rollback fixture changes foreign patch ownership
- Location: `tools/LoaderCompatHarness/GunChemistStackProbe.cs:413`; acceptance: A07
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The mission relies on this changed battery as its A07 interrupted-publication and missing-hook evidence.)
- Consequence: The advertised clean fixture reaches the real registration attempt with altered foreign patch state and an additional harness prefix. The passing rollback rows cannot establish the required absence of patch residue.
- Evidence: GunChemistStackProbe.cs lines 154–171, 409–420 and 474–489. The restoration callback installs the original method using the harness instance. The final check tests hookRestored == 1 and the blueprint snapshot.
- Trigger: The native publication battery simulates a missing host postfix and a host predicate refusal before the real registration attempt.
- Expected: The hook-missing fixture restores the original effective registration and ordering and removes its own predicate interception even on failure, or uses an isolated process whose altered patch state cannot contaminate the positive control.
- Actual: The publication battery removes the host AddArchetype postfix and restores it using HarmonyInstance.Create("KmgLoaderCompatHarness.Stack"). It checks only that the MethodInfo occurs once. This changes its owner and can change ordering. The battery also installs StackPredicate on the host predicate and only resets its flag at exit. StackState.Unchanged does not compare the patch registries.
- Why it blocks / does not: A07 requires a clean patch state and a proven surviving neighbor. Counting the method under a different owner cannot establish either guarantee.
- Requested correction: Preserve and verify the complete applicable Harmony state through the negative fixture. Remove harness-owned temporary patches in reliable cleanup. If exact restoration is unavailable through the installed surface, isolate that case from the real positive attempt and describe the boundary accurately.
- Requested evidence: Record before and after method, owner, priority and ordering information for AddArchetype and canCombineArchetypes, including an interrupted case. Demonstrate a clean real registration, functional standalone Gun Chemist and unaffected independently qualified rewards.

**R1-F11** · P1 · defect · blocks readiness — Runtime observers can accept the observed profile as their expected profile
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassContract.cs:354`; acceptance: A02, A03, A04, A07
- Basis: `requirement` — mission,exit:1,exit:2; origin: first_review (The mission explicitly requires independently declared alternate and refusal expectations and an audit of these observers.)
- Consequence: A run can pass under the wrong provider permutation, or fail a valid reward route because a stack-only requirement failed. The clone tests are internally inconsistent on a rebuilt host. These checks cannot reliably distinguish the expected profiles and independent outcomes.
- Evidence: RuntimeTestRunner.FavoredClassContract.cs lines 83–86 and 353–366, RuntimeTestRunner.FavoredClassHostDefects.cs lines 56–101 and 282–300, and Invoke-LoaderCompatSession.ps1 lines 346–368. The equivalent session identifies all mixed and rebuilt profiles through the same equivalent expectation.
- Trigger: An equivalent run receives a different O/R, R/O or R/R pair, an exact-profile observer receives an equivalent build, or a stack-only method fails on an otherwise valid reward host.
- Expected: The declared profile and feature expectations are supplied independently of the product result, and the live provider identities are compared with the intended input for each launch.
- Actual: DescribeFcbBinary determines the expected reference or alternate profile from the candidate observation itself and then accepts either. It also requires every entry of the combined behavior dictionary to pass, including stack-only requirements. The host-defect observer copies alternate behavior evidence while expecting flipped hash or raw-body values to trigger exact-profile refusals. The controlled launcher records the staged provider hashes but does not compare the loaded provider assemblies with those hashes as it does for other pinned profiles.
- Why it blocks / does not: A7 prohibits the result being tested from choosing its own expected verdict. The missing runtime identity comparison also weakens the evidence attribution for the controlled runs.
- Requested correction: Have the guarded fixture declare the expected provider pair and per-route verdicts before execution. Verify in-process provider identities against the admitted files. Keep exact-profile defect expectations separate from rebuilt behavior mutations, and have the reward observer evaluate its own required evidence.
- Requested evidence: Show that an intentionally mismatched declared and loaded profile fails, that all four intended pairs pass their own expectations, and that a stack-only rejection leaves the reward observer passing. Exercise the applicable original and rebuilt refusal observers with independently specified reasons.

**R1-F12** · P2 · evidence_gap · blocks readiness — Rebuilt elemental progression and level 8 separate debits remain unverified
- Location: `docs/evidence/localized-compat/extract.py:174`; acceptance: A04, A06
- Basis: `required_evidence` — mission,exit:2; origin: first_review (A04 and A06 expressly require these native observations, and the controlled alternative is available.)
- Consequence: The ledger overstates the required native coverage. A rebuilt elemental selection or divisor failure and level-specific cross-pool debit defects remain untested.
- Evidence: extract.py lines 169–185 selects the sole elemental run from 20261228T211528Z and derives separate debits from setup.coating. GunChemistStackProbe.cs lines 1014–1043 perform the level 7 setup and lines 1107–1111 check level 8 maxima. The distinct GunChemistStackPoison path contains the relevant level 8 operations but has no mission execution row.
- Trigger: A04 and A06 are marked PASS using the original-only elemental run and the level 7 debit evidence.
- Expected: A proven alternative demonstrates a real fractional elemental reward across its threshold. At level 8 and Intelligence 18, each 12-use pool is shown to debit independently.
- Actual: The elemental threshold extract is present only for O/O. The rebuilt pair has grit and Mostly Human observations but no corresponding fractional elemental progression. The separate-debits row comes from the level 7 persistence setup. Level 8 observations verify the two maxima and retained balances without exercising the two separate debits at that level.
- Why it blocks / does not: The final checkpoint requires actual numerical evidence for the specified alternative and level. The existing cold-load and level 7 evidence is valuable but incomplete.
- Requested correction: Run the affected guarded elemental scenario on the proven rebuilt profile and the focused combined-archetype debit checks at the requested level. Retain the existing O/O and persistence records at their actual evidence levels.
- Requested evidence: Provide DATA or authorized laptop observations of the elemental choices and numerical effects before and after the fractional threshold without duplication. Record level 8 Intelligence 18, both pools at 12, poison-only and ordnance-only before/after balances, level 6 selections, artifact identities and restoration.

**R1-F13** · P2 · evidence_gap · blocks readiness — The handoff overstates baseline reproduction and omits required build evidence
- Location: `docs/LOCALIZED-COMPATIBILITY.md:77`; acceptance: A01, A02, A09, A10, A12, A14
- Basis: `required_evidence` — mission,exit:2,exit:3; origin: first_review (The baseline, evidence-level distinctions and artifact inventory are explicit requirements of the final handoff.)
- Consequence: The handoff merges reported symptoms, source inference and observed gameplay, and makes controlled builds harder to identify independently. Readers can infer a demonstrated loss or verified behavior that the evidence does not establish.
- Evidence: docs/LOCALIZED-COMPATIBILITY.md lines 5–6 and 77–96, LocalizedCompatibilityTests.cs lines 19–57, the sole e722fdd9 session in sessions.json, and extract.py lines 54–85. The committed decision rows contain anonymous IDs instead of the measured provider MVIDs. LocalizedCompatibilityProbe.cs lines 241–266 separates buff observations from powers with a numerical change.
- Trigger: A reader relies on the PASS table or attempts to identify the actual provider build and settings behind a controlled result.
- Expected: The report separates the reporter's logs, unchanged-base observations, injected decisions, controlled rebuilds and native behavior. Each exercised profile has the required nonprivate identity, settings and evidence level. Conditional missing coverage stays explicit.
- Actual: The guide states that the player lost four features and marks the reported refusal reproduction PASS. The unchanged-base session covers two original-profile observer failures. The reported rejection ordering is exercised through injected observations in the new FC decision code. The submitted records do not establish the four unchanged-base decisions or disclose that precise gap. The evidence extractor also replaces module IDs with anonymous labels and omits the per-run game fingerprint and relevant provider settings. The Rage summary claims all powers work, although most rows establish buff presence and removal without a measured gameplay effect.
- Why it blocks / does not: The owner requires truthful evidence attribution and a precise baseline gap when reproduction is unavailable. The current guide overclaims the baseline and leaves required build information unresolved.
- Requested correction: Correct the baseline and gameplay claims. Either supply the matched unchanged-base decisions or record the precise missing reproduction and label the injected checks accordingly. Retain the measured provider and game module IDs, relevant settings or safe fingerprints, controlled rebuild provenance and sanitized invocation details. Separate observed power buffs from measured effects and update case statuses to match the completed evidence.
- Requested evidence: Provide an updated profile and case ledger tied to identifiable artifacts and actual observations. Include the two original rejection reasons in order and the evidence level for each of the four decisions, controlled metadata and presentation changes, observed build identities and the remaining A13/A14 limits. Keep private logs, paths, DLLs and saves outside Git.

#### Evidence assessment

- **Inspected:** Read the enrolled mission, AGENTS.md, validation policy, agent-review workflow, developer report, transcript guide, focused receipt and prior-findings ledger.; Reviewed the full feature change and relevant unchanged callers, compatibility contracts, original implementation, new domain and headless probes, guarded session definitions, staging and restoration paths, evidence extraction and player-facing documentation.; Compared the candidate's declared case outcomes with the individual offline and native records, including failed and repeated sessions.
- **Executed verification:** Confirmed the controller-bound focused gate receipt for 521979dc6460a7857bb9c24aeb9717f80115fb0d. Production compilation passed and the filter selected 3,544 of 3,548 registered tests. There were 3,543 passes, one Windows symbolic-link case marked not applicable and zero failures in 156.6 seconds.; Confirmed the new localized compatibility and resolved-method test registrations in the focused output, alongside the relevant existing families.; Read-only Git comparison confirmed identical src, blueprints and assets trees between the candidate and the packaged product commits d8b5db809 and 59c8d492c.; The supplied offline extracts record 16 successful desktop .NET Framework probes on the packaged product of 59c8d492c, including 11 provider-contract rows and five real installer rows. The original and rebuilt installer runs each report 79 assertions.; The supplied guarded session extracts record 30 sessions on DATA with UMM 0.32.4, 19 passing sessions and 11 failed sessions, with 46 of 60 launches passing. All 30 record completed transactions, registry restoration and unchanged owner installation and saves. No OLD LAPTOP execution was reported.; The native extracts support positive decisions for O/O, R/R, O/R and R/O, several mutated refusals, Gunslinger progression, Mostly Human scope, publication and rollback observations, and cold-load reward ranks with gains changing from 1/1 to 0/0 and back to 1/1.; The DATA extracts also support combined-archetype creation, retraining, cold reload and module cycling, 48 publication cases on each main profile, and ordinary versus Controlled Rage buff presence and removal for 32 powers per main profile. Three powers have recorded numerical changes.
- **Source inspection only:** The potential false qualifications and cross-route refusals described below follow from the candidate's control flow and the tested observation shapes. They were not reproduced by launching a game during review.; The original rejection ordering, load-order dependencies, fixed method digests and production Harmony operations were inspected in source and against the supplied records.; The additional controlled-provider safety tests were inspected. No execution receipt for those PowerShell safety tests was supplied.
- **Required gaps:** Positive provider ownership, actual installed patch binding, complete corrected-slot qualification and accurate decision-state reporting.; Live favored-class identity and progression checks, independent race and reward readiness, and complete Rage condition and duplicate detection.; Exact controlled-provider admission and independently verified runtime profile expectations.; Localization-safe presentation checks, complete Harmony fixture restoration, the outstanding A10/A12 refusal cases, and the missing A04/A06 native measurements.; Accurate baseline and per-profile evidence with observed module IDs, relevant settings and explicit limits.
- **Limitations:** The review was read-only. I did not run builds, execute assemblies, operate the game, access installations or private fixture roots, or use the network.; The foreground developer command transcript is withheld. The controller receipt independently binds the focused gate to the candidate. The desktop and native results are committed extracts from earlier packaged commits, with unchanged product source confirmed separately.; Private raw observations, controlled DLLs and their creation records were unavailable. I could not independently reproduce their metadata changes, harness hashes, runtime identities or restoration checks.; The report identifies harness changes after some native runs, including a different expected publication count for the Rage harness. The earlier observations remain attributed to their original artifacts.; A13 is PARTIAL. Five direct native slot queries returned zero conversions without a reported exception. Controller and mouse/keyboard action-bar interaction, page changes and party switching were not demonstrated.; A14 is NOT RUN. The reported Chinese DLLs were unavailable. The reported Chinese bundle unverified status remains necessary.

#### Summary

- **Delivered behavior:** The candidate adds fixed resolved-instruction contracts, separate consumer decisions, alternate-build Rage inspection, a real Harmony slot installer with stream revalidation, controlled-provider staging and substantial desktop and DATA evidence. The focused gate passed and the supplied native records demonstrate meaningful positive behavior, persistence and multiple refusals. The remaining findings prevent complete acceptance of the compatibility and safety guarantees.
- **Scope reviewed:** Full mission A1–A7 and A01–A14 across the feature diff. Adjacent paths inspected include Main.Load, BlueprintBootstrap, OptionalProvider, ModLogger, favored-class publication, activation, dependency warnings and race bridge, Gun Chemist standalone registration and stack reuse, roster and presentation probes, Urban Rage construction and UMM status, Harmony installation and cleanup, runtime observers, loader admission, staging, rollback, restoration and evidence extraction.
- **Pending later-phase work:** none
- **Unresolved questions:** The exact reported Chinese DLLs were unavailable. A14 remains NOT RUN and the reported Chinese bundle unverified.; A13 guarded controller and mouse/keyboard interaction coverage remains unverified. The direct slot observations do not establish action-bar navigation behavior.
- **Remaining owner review:** Owner acceptance of the repaired draft and its player-facing guidance.; Any eventual merge, release qualification and release decision remain separate.; Whether to send the unsent reporter reply and arrange private access to the exact reported files.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2befe-66cf-7ee3-9c10-dd6e69a25b95`, duration 876.1s, response sha256 `2081eca8d220054e5741c1173ed68ab73c3276f0ce792a6fcf011940c08fe083`, request `kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r01-e7ea57`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "521979dc6460a7857bb9c24aeb9717f80115fb0d",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The candidate makes substantial progress and the focused gate passed. Several compatibility decisions can still qualify an unverified provider, hook or live graph. The controlled-provider staging guard also admits an unlisted change in a concrete duplicate-manifest case. Required localization, installer and native evidence remains incomplete.\n\nContinuation for Claude\nRepair the provider and Harmony binding checks, the corrected-slot classification, the favored-class readiness and independence checks, and the Rage graph inspection. Correct the controlled-provider admission guard and verify its positive and negative behavior before further live use. Make the localized pair checks exercise real short translated content, restore the exact patch state after the stacking fixture, and give each validation profile independently declared expectations. Complete the missing installer refusal cases and affected native threshold checks, then reconcile the evidence ledger with the observations. The structured findings identify the individual triggers and resolving evidence. Preserve the original controls, released identities, independent optional routes and guarded runtime procedures. Reuse unchanged evidence where policy allows, rerun affected checks and closest controls, and keep the reported Chinese files explicitly unverified unless authorized exact inputs become available. No unrelated gameplay, release, installation or reporter-contact work is authorized by this review.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller-bound focused gate receipt for 521979dc6460a7857bb9c24aeb9717f80115fb0d. Production compilation passed and the filter selected 3,544 of 3,548 registered tests. There were 3,543 passes, one Windows symbolic-link case marked not applicable and zero failures in 156.6 seconds.",
      "Confirmed the new localized compatibility and resolved-method test registrations in the focused output, alongside the relevant existing families.",
      "Read-only Git comparison confirmed identical src, blueprints and assets trees between the candidate and the packaged product commits d8b5db809 and 59c8d492c.",
      "The supplied offline extracts record 16 successful desktop .NET Framework probes on the packaged product of 59c8d492c, including 11 provider-contract rows and five real installer rows. The original and rebuilt installer runs each report 79 assertions.",
      "The supplied guarded session extracts record 30 sessions on DATA with UMM 0.32.4, 19 passing sessions and 11 failed sessions, with 46 of 60 launches passing. All 30 record completed transactions, registry restoration and unchanged owner installation and saves. No OLD LAPTOP execution was reported.",
      "The native extracts support positive decisions for O/O, R/R, O/R and R/O, several mutated refusals, Gunslinger progression, Mostly Human scope, publication and rollback observations, and cold-load reward ranks with gains changing from 1/1 to 0/0 and back to 1/1.",
      "The DATA extracts also support combined-archetype creation, retraining, cold reload and module cycling, 48 publication cases on each main profile, and ordinary versus Controlled Rage buff presence and removal for 32 powers per main profile. Three powers have recorded numerical changes."
    ],
    "inspected": [
      "Read the enrolled mission, AGENTS.md, validation policy, agent-review workflow, developer report, transcript guide, focused receipt and prior-findings ledger.",
      "Reviewed the full feature change and relevant unchanged callers, compatibility contracts, original implementation, new domain and headless probes, guarded session definitions, staging and restoration paths, evidence extraction and player-facing documentation.",
      "Compared the candidate's declared case outcomes with the individual offline and native records, including failed and repeated sessions."
    ],
    "limitations": [
      "The review was read-only. I did not run builds, execute assemblies, operate the game, access installations or private fixture roots, or use the network.",
      "The foreground developer command transcript is withheld. The controller receipt independently binds the focused gate to the candidate. The desktop and native results are committed extracts from earlier packaged commits, with unchanged product source confirmed separately.",
      "Private raw observations, controlled DLLs and their creation records were unavailable. I could not independently reproduce their metadata changes, harness hashes, runtime identities or restoration checks.",
      "The report identifies harness changes after some native runs, including a different expected publication count for the Rage harness. The earlier observations remain attributed to their original artifacts.",
      "A13 is PARTIAL. Five direct native slot queries returned zero conversions without a reported exception. Controller and mouse/keyboard action-bar interaction, page changes and party switching were not demonstrated.",
      "A14 is NOT RUN. The reported Chinese DLLs were unavailable. The reported Chinese bundle unverified status remains necessary."
    ],
    "required_gaps": [
      "Positive provider ownership, actual installed patch binding, complete corrected-slot qualification and accurate decision-state reporting.",
      "Live favored-class identity and progression checks, independent race and reward readiness, and complete Rage condition and duplicate detection.",
      "Exact controlled-provider admission and independently verified runtime profile expectations.",
      "Localization-safe presentation checks, complete Harmony fixture restoration, the outstanding A10/A12 refusal cases, and the missing A04/A06 native measurements.",
      "Accurate baseline and per-profile evidence with observed module IDs, relevant settings and explicit limits."
    ],
    "source_inspection_only": [
      "The potential false qualifications and cross-route refusals described below follow from the candidate's control flow and the tested observation shapes. They were not reproduced by launching a game during review.",
      "The original rejection ordering, load-order dependencies, fixed method digests and production Harmony operations were inspected in source and against the supplied records.",
      "The additional controlled-provider safety tests were inspected. No execution receipt for those PowerShell safety tests was supplied."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A02",
        "A03"
      ],
      "actual": "Resolve-LcControlledProviders validates each listed hash but compares only the number of tree differences with twice the number of manifest rows. It also counts repeated paths in $seen. Repeating one valid DLL entry twice allows four differences, including a changed settings file alongside that DLL. The resulting tree is then recorded as the trusted staging tree.",
      "basis": {
        "consequence": "The guarded launcher can stage an unlisted change and treat subsequent comparisons against that changed tree as successful. This defeats the stated controlled-fixture boundary and undermines the behavioral evidence.",
        "evidence": "LoaderCompat.Common.ps1 lines 429\u2013443 count differences and manifest entries without establishing a one-to-one correspondence. Assert-LcControlledProviders subsequently compares against the supplied rebuilt tree. The added safety cases do not cover repeated manifest paths.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The new controlled-provider admission path is part of this candidate.",
        "reference": "guarantee:safety,instruction:docs/VALIDATION-POLICY.md",
        "related_to": []
      },
      "blocking_rationale": "Controlled staging is a mandatory runtime safety boundary. A concrete input can pass admission while changing an undeclared file.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each separately authorized provider DLL substitution has one unique normalized path and exactly the declared old and new hashes. Every other manifest entry remains identical to the pristine tree.",
      "id": "R1-F1",
      "location": {
        "file": "scripts/compatibility/loader-compat/LoaderCompat.Common.ps1",
        "line": 438
      },
      "priority": "P1",
      "requested_correction": "Reject duplicate normalized paths and compare the actual path-and-hash differences with the precise declared substitutions. Restrict substitutions to the intended provider files of the authorized fixture. Preserve post-staging verification and transactional restoration.",
      "requested_evidence": "Run the focused offline loader safety checks before further live use. Include a valid substitution, repeated and case-variant paths, a repeated entry plus an unrelated modified file, an undeclared added or removed file, and a staged-byte mismatch. Record the command and result.",
      "title": "Controlled-provider admission can accept undeclared file changes",
      "trigger": "A controlled manifest repeats the same changed DLL entry while another file in that mod directory also differs from the pristine copy."
    },
    {
      "acceptance_ids": [
        "A03",
        "A07",
        "A09",
        "A12"
      ],
      "actual": "The slot installer selects an assembly solely by AppDomain simple name and proceeds even when ProviderBuild reports an unavailable file hash. Rage also selects by simple name without checking the owning UMM entry. The favored-class adapter checks several UMM flags but omits CotW.Enabled, collapses duplicate mod IDs into absence, and performs its duplicate-assembly check only for alternate pairs.",
      "basis": {
        "consequence": "An orphaned, disabled, incorrectly owned or unreadable CotW can be patched or reported compatible. An ambiguous provider can also receive an inaccurate absence diagnosis or bypass a reference-profile uniqueness check.",
        "evidence": "CotwSpontaneousSlotCompatibility.Install lines 56\u201362, UrbanCotwCompatibilityRuntime.Reconcile lines 32\u201345, and FavoredClassHostAdapter.Inspect lines 131\u2013179 and Single lines 405\u2013409. OptionalProvider.Find demonstrates that live assembly ownership is observable. The new domain tests inject provider states after discovery.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The shared provider observation and all four consumer decisions are in the first review scope.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "A2 explicitly requires rejection of stale, disabled, duplicate, misbound and unreadable providers before a capability is enabled.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "At the appropriate initialization point, each consumer establishes a unique correct live provider and the required UMM state, with readable identity and the same loaded assembly used for inspection and execution.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs",
        "line": 56
      },
      "priority": "P1",
      "requested_correction": "Complete the live provider binding checks across the consumers, retaining their distinct timing and bounded readiness behavior. Distinguish expected absence, disabled state, ambiguity and unreadable identity. Apply the uniqueness guarantee to reference and rebuilt profiles without permanently caching an early pending observation.",
      "requested_evidence": "Exercise production discovery with reference and rebuilt providers, an orphaned loaded assembly, disabled and failed entries, duplicate IDs or assemblies, an unreadable file and a later-ready provider. Show the affected route declining safely and healthy neighbors remaining available.",
      "title": "Provider discovery does not establish the required live UMM binding",
      "trigger": "CotW remains loaded after its entry is disabled or fails initialization, an assembly has no readable location, or a second provider copy is present with an otherwise exact reference pair."
    },
    {
      "acceptance_ids": [
        "A03",
        "A07",
        "A09",
        "A10",
        "A12"
      ],
      "actual": "The slot target check flattens constructor arguments from attributes named HarmonyPatch. The actual native patch list is read only for diagnostics. The stacking and Rage consumers accept any postfix with a matching assembly, type name and method name. ProviderContract separately finds one matching method digest, without tying that MethodInfo to the registered patch. The favored-class loading contract similarly hashes the postfix body without verifying the registration and ordering it relies on.",
      "basis": {
        "consequence": "An unchanged reviewed method can coexist with a missing, redirected, duplicated or different installed hook. The installer can report a repair on an unused prefix, or stacking can offer a row without the verified member-granting behavior.",
        "evidence": "CotwSpontaneousSlotCompatibility.cs lines 68\u201384 and 143\u2013166, ProviderContract.cs lines 283\u2013289, ToxicantGunChemistStack.cs lines 301\u2013309, and UrbanCotwCompatibilityRuntime.cs lines 200\u2013211. The headless positive control explicitly installs the expected native prefix before calling the installer. The FC contract documents the LoadDictionary ordering dependency.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The candidate introduces alternate-build method qualification and relies on these live hooks to make its decisions.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires the actual Harmony12 binding and verified installed implementations. Matching a definition and independently matching a patch name leaves a material false-readiness path.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The uniquely reviewed method is the effective patch on the required native target, with the required ownership, multiplicity and relevant ordering. Foreign neighbors retain their behavior.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs",
        "line": 147
      },
      "priority": "P1",
      "requested_correction": "Bind the reviewed MethodInfo and actual Harmony registration together at each applicable consumer. Verify the target and required order through the installed Harmony12 surface, reject missing or ambiguous effective hooks and preserve unrelated owners. Avoid treating a matching attribute name as sufficient evidence.",
      "requested_evidence": "Provide production-path negatives with a convincing patch declaration but no effective registration, a redirected target, a same-named unreviewed overload and duplicate registrations. Show no slot mutation or false stack offer, correct Rage and loading decisions, and unchanged foreign patch metadata.",
      "title": "Reviewed method definitions are not bound to the effective Harmony hooks",
      "trigger": "A rebuild keeps the reviewed method body while changing which method Harmony registers, or the expected provider patch is missing or duplicated on the native target."
    },
    {
      "acceptance_ids": [
        "A10",
        "A12"
      ],
      "actual": "VerifyContract returns immediately when the prefix digest equals CorrectPrefix. The SlotConversion helper and settings contract is checked only for DefectivePrefix. A corrected receiver with an incompatible conversion helper is consequently reported as already correct.",
      "basis": {
        "consequence": "Unknown conversion behavior receives a positive upstream-correction diagnosis and the player loses the warning that compatibility remains unresolved.",
        "evidence": "CotwSpontaneousSlotCompatibility.cs lines 149\u2013154 return before contract.Problem(ProviderContract.SlotConversion). The offline records exercise corrected and altered-helper files separately.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new three-way slot decision is being reviewed for the first time.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "A6 requires positive proof of the c

---

<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r01-review part=2/2 sha256=8a09e8ed1e7d2c7fd152a672123d514babf0edac1e26fb13e0b82a08fb788109 -->
_Part 2 of 2._

onversion contract for a verified upstream correction. Both unknown and corrected code stay untouched, but their verdicts and diagnostics must differ.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only a corrected prefix with the reviewed settings and conversion behavior receives the already-correct verdict. Unknown variants remain untouched with a precise warning.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs",
        "line": 151
      },
      "priority": "P1",
      "requested_correction": "Require the relevant helper and settings evidence before returning a verified corrected verdict. Retain distinct defective, corrected and unknown decisions.",
      "requested_evidence": "Run a corrected-prefix fixture with an independently altered helper or settings accessor, alongside pure corrected and defective controls. Assert the exact verdict, warning and unchanged Harmony state for the incompatible corrected fixture.",
      "title": "Already-correct slot classification bypasses conversion verification",
      "trigger": "A rebuild fixes all three slot reads while changing canBeUsedOn, another conversion helper or the relevant settings accessor."
    },
    {
      "acceptance_ids": [
        "A03",
        "A04",
        "A05",
        "A07"
      ],
      "actual": "The rebuilt graph check verifies shared objects against their own AssetGuid values. It does not establish their expected identities or distinguish the full and partial skill leaves. The Gunslinger progression accepts any 20 entries containing the selection, including repeated levels or repeated grants. GraphProblem also rejects the entire host when a Gunslinger-only map entry is missing from one map or has a bad identity. When both rows are absent, the live adapter sets both generic-presence flags false, so the earlier generic-rewards-missing check masks gunslinger-not-scanned.",
      "basis": {
        "consequence": "An incorrect registered choice or malformed progression can qualify, leading to missing or doubled rewards. Conversely, a Gunslinger-specific defect can suppress valid elemental choices or produce an incorrect refusal reason.",
        "evidence": "FavoredClassHostAdapter.cs lines 255\u2013280 and 298\u2013322, FavoredClassHostContract.cs lines 449\u2013469. The dependency policy fixes the shared favored-class choice GUID. ProviderContract explicitly leaves resource identities to live checks. RuntimeTestRunner.FavoredClassHostDefects.cs lines 158\u2013166 and LocalizedCompatibilityTests.cs lines 115\u2013116 manufacture true generic-presence flags for the absent-entry case.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The alternate-build graph proof and the associated acceptance fixtures are part of this change.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "A3 makes positive published identities, correct 20-level rewards and independent Gunslinger readiness explicit requirements with save and numerical consequences.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Shared menus, completion marker and generic leaves have the required identities and semantics. Gunslinger has exactly the expected progression and one selection grant at each level 1 through 20. Its own missing or invalid entry does not invalidate independently proven elemental routes.",
      "id": "R1-F5",
      "location": {
        "file": "src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs",
        "line": 298
      },
      "priority": "P1",
      "requested_correction": "Verify the expected shared identities, ownership, distinct generic leaves and relevant rank properties. Check actual level numbers and grant multiplicity. Separate Gunslinger-specific graph problems from shared readiness and evaluate missing-entry diagnostics against the observations the adapter really produces.",
      "requested_evidence": "Exercise the real graph reader with a substituted registered shared choice, aliased skill leaves, repeated or missing levels, a double grant, and absent or inconsistent Gunslinger map rows. Show correct refusal scope, no partial publication, and unchanged eligible elemental options and effects.",
      "title": "Favored-class graph qualification misses wrong identities and progression defects",
      "trigger": "An alternate provider supplies another library-owned object as a shared choice, duplicates a progression level or selection, or omits only the Gunslinger row from a class map."
    },
    {
      "acceptance_ids": [
        "A03",
        "A04",
        "A07"
      ],
      "actual": "EvaluateRaceRoute uses rewardMembers=true, so a missing full-rank prerequisite or custom bonus method blocks Mostly Human through the shared MissingMember field. Inspect and Resolve also read reward-only members for other routes. In the opposite direction, a stale Main.library is recorded inside GraphProblem, which EvaluateRaceHost ignores, while ResolveStack checks only non-null library and completion fields. The coordinator can report mostlyHumanAccess=kept even when PrepareAncestryBridge caught a failure and cleared the scope.",
      "basis": {
        "consequence": "A reward-only incompatibility can remove independently valid human access. Shared initialization failures can pass another route, and a failed attachment can be reported as available.",
        "evidence": "FavoredClassHostContract.cs lines 291\u2013294, 351\u2013365 and 391\u2013429, FavoredClassHostAdapter.cs lines 163\u2013183, 191\u2013205, 236\u2013280 and 325\u2013375, and FavoredClassIntegrationCoordinator.cs lines 175\u2013188 and 428\u2013447. Domain route tests vary behavior entries while leaving the shared required-member observation intact.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The independently qualified Mostly Human and stacking routes are new responsibilities of this candidate.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly protects scoped Mostly Human access and independent stacking while requiring genuine shared host readiness.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each route requires only its own member shapes and behavior plus genuinely shared live host readiness. A failed bridge is reported as unavailable and cannot widen race access.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/FavoredClass/FavoredClassHostContract.cs",
        "line": 293
      },
      "priority": "P1",
      "requested_correction": "Separate shared library and completion ownership from bonus-menu checks. Scope reflection, required-member errors and exceptions to their consumers. Base the access diagnostic on successful bridge preparation. Preserve bounded retries and the existing integration-off behavior.",
      "requested_evidence": "Use controlled missing-member and ambiguous-member fixtures in addition to changed method bodies. Demonstrate Mostly Human with a missing reward-only helper and bonus publication off, independent stacking, refusal for a stale shared library, and an attachment failure that leaves no active widened scope or false kept message.",
      "title": "Reward-only checks and shared readiness are applied to the wrong routes",
      "trigger": "A compatible race check survives a removed reward-only method, or an initialized-looking host references another library, or the scoped race patch fails to attach."
    },
    {
      "acceptance_ids": [
        "A09"
      ],
      "actual": "The Rage reader reduces recognized activation steps to condition names and a buff GUID, discards unrecognized actions, and then filters the result to exact expected strings. An additional application of a protected buff through another condition or an unconditional action disappears from the comparison. Application semantics such as child ownership are omitted. SameActions only compares the native and Urban action references, so the same incorrect action on both sides can pass.",
      "basis": {
        "consequence": "The status can claim verified compatibility while a protected power is applied under the wrong condition, applied twice or given different lifetime behavior. The same clone relationship does not independently validate native semantics.",
        "evidence": "UrbanCotwCompatibilityRuntime.cs lines 118\u2013129 and 145\u2013179, UrbanCotwCompatibilityPolicy.cs lines 182\u2013197. The negative domain tests mutate already-projected strings. The planning correction about the actual Rage marker is not accompanied by a retained decisive action and descriptor observation in the supplied extracts.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new alternate Rage reader and status qualification are reviewed for the first time.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "A5 requires the actual condition, descriptor, ownership and absence of duplicates to be established before a supported status is shown.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The finalized protected native and Urban actions have the reviewed condition and application behavior, with no additional conflicting applications or endings. Legitimate unrelated powers remain permissible.",
      "id": "R1-F7",
      "location": {
        "file": "src/KingmakerGunslinger/UrbanBarbarian/UrbanCotwCompatibilityRuntime.cs",
        "line": 118
      },
      "priority": "P1",
      "requested_correction": "Inspect the relevant action and condition fields before projecting the graph. Detect any additional or malformed occurrence affecting a protected buff, including an otherwise unrecognized action. Establish the actual reference marker and descriptor through a retained sanitized observation. Keep this status-only and leave Controlled Rage behavior unchanged.",
      "requested_evidence": "Exercise the production reader with a wrong condition under the same component type, a valid step plus a differently guarded or unconditional duplicate, altered application ownership, and an unrelated extra power. Record the resulting UMM text, reason and unchanged core behavior, with an original and equivalent positive control.",
      "title": "Rage qualification discards conflicting actions before checking duplicates",
      "trigger": "A rebuild retains the expected step and adds another way to grant the same buff, or changes application fields on the native action shared with the Urban clone."
    },
    {
      "acceptance_ids": [
        "A08"
      ],
      "actual": "ProveStackRow still requires the English display string and a description longer than 80 characters. The presentation probe requires the English name and takes Substring(0,40) on the rendered description. Production TextProblem accepts any non-whitespace content, and the new positive native fixture explicitly reuses the standalone Toxicant name for the pair. The short-text domain case supplies IdentityEquivalent=true directly. The supplied localized sessions use enGB.",
      "basis": {
        "consequence": "A valid translated pair can fail the roster and presentation checks or throw during observation. Conversely, a misleading row indistinguishable from a standalone member can pass the new content test. The reported A08 pass cannot demonstrate the requested localized presentation behavior.",
        "evidence": "GunChemistStackProbe.cs lines 330\u2013344 and 527, GunChemistPresentationProbe.cs lines 1295\u20131306, ToxicantStackRules.cs lines 187\u2013192, and LocalizedCompatibilityTests.cs lines 126\u2013140. No paired zhCN result appears in the mission evidence.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "A7 expressly names both presentation probes and A08 requires the localized positive and conflicting-identity cases.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "This is an explicit localization acceptance requirement. The remaining fixed substring can fail on precisely the input the mission introduces.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Short useful localized names and descriptions work without an English or length assumption. Rendered content is checked separately from the GUID, internal name, parent, ordered members, placement and ownership.",
      "id": "R1-F8",
      "location": {
        "file": "tools/LoaderCompatHarness/GunChemistStackProbe.cs",
        "line": 527
      },
      "priority": "P2",
      "requested_correction": "Make both probes compare meaningful localized content safely while retaining the structural and placement checks. Use a genuine localized pair label and short description in the real registration fixture, including a conflicting identity with identical displayed text. Ensure a standalone member's presentation is not accepted as useful pair content merely because it is nonempty.",
      "requested_evidence": "Show the same binaries under English and zhCN where relevant, with short translated text, one valid reuse, a same-text conflicting identity, no exception, no duplicate and the correct visible row and description.",
      "title": "The stacking and presentation checks still assume long English text",
      "trigger": "The combined row has a useful translated name and a description shorter than 40 characters, or it copies a standalone member's display text."
    },
    {
      "acceptance_ids": [
        "A10",
        "A12"
      ],
      "actual": "The offline ledger contains original, rebuilt, corrected, one unspecified altered-prefix case and one changed-helper case. It does not establish the same-length branch, wrong receiver, two-read, four-read, unsupported-game and duplicate-host cases. RunUntouched checks the total number of patched methods, which cannot detect changed ownership on an already patched method. The probe invokes a failing diagnostic after successful installation and does not capture the actual success MVID or refusal log.",
      "basis": {
        "consequence": "The most sensitive compatibility change is marked fully passed without several required counterexamples or a decisive observation that the installer preserves ownership and reports the observed build when diagnostics fail.",
        "evidence": "docs/evidence/localized-compat/offline.json contains five installer rows. CotwSpontaneousSlotProbe.cs lines 169\u2013170, 192\u2013203, 261\u2013292 and 334\u2013342 show the extent of the exercised probes. The guide marks A10 through A12 PASS together.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "These named headless cases are explicit final acceptance obligations in the enrolled mission.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "A10 and A12 explicitly require the missing variants and observed installer behavior. The positive conversion and A11 coverage do not resolve those gaps.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each required unsafe variant is rejected by the production installer in an authorized fresh isolated process, with exact patch ownership and cleanup observations, and the observed MVID is verified on successful installation.",
      "id": "R1-F9",
      "location": {
        "file": "tests/CotwSpontaneousSlotProbe.cs",
        "line": 192
      },
      "priority": "P1",
      "requested_correction": "Complete the missing isolated installer matrix. Capture target and prefix patch metadata and the emitted decision and build identity. Exercise diagnostic failure during installation separately from a real installer failure. Record each expected and observed result distinctly in the evidence.",
      "requested_evidence": "Supply sanitized per-case results for the same-length branch, wrong receiver, two and four wrong reads, unsupported game, duplicate host, corrected and altered-helper cases, drift, failed installation and diagnostic failure. Include before/after owners, order and own-transpiler count, the success MVID, explicit isolated-root invocation and the original and rebuilt conversion controls.",
      "title": "The A10 and A12 installer evidence omits required refusal cases",
      "trigger": "The final handoff labels the installer matrix PASS based on the current five rows and the generic altered-prefix result."
    },
    {
      "acceptance_ids": [
        "A07"
      ],
      "actual": "The publication battery removes the host AddArchetype postfix and restores it using HarmonyInstance.Create(\"KmgLoaderCompatHarness.Stack\"). It checks only that the MethodInfo occurs once. This changes its owner and can change ordering. The battery also installs StackPredicate on the host predicate and only resets its flag at exit. StackState.Unchanged does not compare the patch registries.",
      "basis": {
        "consequence": "The advertised clean fixture reaches the real registration attempt with altered foreign patch state and an additional harness prefix. The passing rollback rows cannot establish the required absence of patch residue.",
        "evidence": "GunChemistStackProbe.cs lines 154\u2013171, 409\u2013420 and 474\u2013489. The restoration callback installs the original method using the harness instance. The final check tests hookRestored == 1 and the blueprint snapshot.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The mission relies on this changed battery as its A07 interrupted-publication and missing-hook evidence.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "A07 requires a clean patch state and a proven surviving neighbor. Counting the method under a different owner cannot establish either guarantee.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The hook-missing fixture restores the original effective registration and ordering and removes its own predicate interception even on failure, or uses an isolated process whose altered patch state cannot contaminate the positive control.",
      "id": "R1-F10",
      "location": {
        "file": "tools/LoaderCompatHarness/GunChemistStackProbe.cs",
        "line": 413
      },
      "priority": "P1",
      "requested_correction": "Preserve and verify the complete applicable Harmony state through the negative fixture. Remove harness-owned temporary patches in reliable cleanup. If exact restoration is unavailable through the installed surface, isolate that case from the real positive attempt and describe the boundary accurately.",
      "requested_evidence": "Record before and after method, owner, priority and ordering information for AddArchetype and canCombineArchetypes, including an interrupted case. Demonstrate a clean real registration, functional standalone Gun Chemist and unaffected independently qualified rewards.",
      "title": "The stacking rollback fixture changes foreign patch ownership",
      "trigger": "The native publication battery simulates a missing host postfix and a host predicate refusal before the real registration attempt."
    },
    {
      "acceptance_ids": [
        "A02",
        "A03",
        "A04",
        "A07"
      ],
      "actual": "DescribeFcbBinary determines the expected reference or alternate profile from the candidate observation itself and then accepts either. It also requires every entry of the combined behavior dictionary to pass, including stack-only requirements. The host-defect observer copies alternate behavior evidence while expecting flipped hash or raw-body values to trigger exact-profile refusals. The controlled launcher records the staged provider hashes but does not compare the loaded provider assemblies with those hashes as it does for other pinned profiles.",
      "basis": {
        "consequence": "A run can pass under the wrong provider permutation, or fail a valid reward route because a stack-only requirement failed. The clone tests are internally inconsistent on a rebuilt host. These checks cannot reliably distinguish the expected profiles and independent outcomes.",
        "evidence": "RuntimeTestRunner.FavoredClassContract.cs lines 83\u201386 and 353\u2013366, RuntimeTestRunner.FavoredClassHostDefects.cs lines 56\u2013101 and 282\u2013300, and Invoke-LoaderCompatSession.ps1 lines 346\u2013368. The equivalent session identifies all mixed and rebuilt profiles through the same equivalent expectation.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The mission explicitly requires independently declared alternate and refusal expectations and an audit of these observers.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "A7 prohibits the result being tested from choosing its own expected verdict. The missing runtime identity comparison also weakens the evidence attribution for the controlled runs.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The declared profile and feature expectations are supplied independently of the product result, and the live provider identities are compared with the intended input for each launch.",
      "id": "R1-F11",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassContract.cs",
        "line": 354
      },
      "priority": "P1",
      "requested_correction": "Have the guarded fixture declare the expected provider pair and per-route verdicts before execution. Verify in-process provider identities against the admitted files. Keep exact-profile defect expectations separate from rebuilt behavior mutations, and have the reward observer evaluate its own required evidence.",
      "requested_evidence": "Show that an intentionally mismatched declared and loaded profile fails, that all four intended pairs pass their own expectations, and that a stack-only rejection leaves the reward observer passing. Exercise the applicable original and rebuilt refusal observers with independently specified reasons.",
      "title": "Runtime observers can accept the observed profile as their expected profile",
      "trigger": "An equivalent run receives a different O/R, R/O or R/R pair, an exact-profile observer receives an equivalent build, or a stack-only method fails on an otherwise valid reward host."
    },
    {
      "acceptance_ids": [
        "A04",
        "A06"
      ],
      "actual": "The elemental threshold extract is present only for O/O. The rebuilt pair has grit and Mostly Human observations but no corresponding fractional elemental progression. The separate-debits row comes from the level 7 persistence setup. Level 8 observations verify the two maxima and retained balances without exercising the two separate debits at that level.",
      "basis": {
        "consequence": "The ledger overstates the required native coverage. A rebuilt elemental selection or divisor failure and level-specific cross-pool debit defects remain untested.",
        "evidence": "extract.py lines 169\u2013185 selects the sole elemental run from 20261228T211528Z and derives separate debits from setup.coating. GunChemistStackProbe.cs lines 1014\u20131043 perform the level 7 setup and lines 1107\u20131111 check level 8 maxima. The distinct GunChemistStackPoison path contains the relevant level 8 operations but has no mission execution row.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "A04 and A06 expressly require these native observations, and the controlled alternative is available.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The final checkpoint requires actual numerical evidence for the specified alternative and level. The existing cold-load and level 7 evidence is valuable but incomplete.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A proven alternative demonstrates a real fractional elemental reward across its threshold. At level 8 and Intelligence 18, each 12-use pool is shown to debit independently.",
      "id": "R1-F12",
      "location": {
        "file": "docs/evidence/localized-compat/extract.py",
        "line": 174
      },
      "priority": "P2",
      "requested_correction": "Run the affected guarded elemental scenario on the proven rebuilt profile and the focused combined-archetype debit checks at the requested level. Retain the existing O/O and persistence records at their actual evidence levels.",
      "requested_evidence": "Provide DATA or authorized laptop observations of the elemental choices and numerical effects before and after the fractional threshold without duplication. Record level 8 Intelligence 18, both pools at 12, poison-only and ordnance-only before/after balances, level 6 selections, artifact identities and restoration.",
      "title": "Rebuilt elemental progression and level 8 separate debits remain unverified",
      "trigger": "A04 and A06 are marked PASS using the original-only elemental run and the level 7 debit evidence."
    },
    {
      "acceptance_ids": [
        "A01",
        "A02",
        "A09",
        "A10",
        "A12",
        "A14"
      ],
      "actual": "The guide states that the player lost four features and marks the reported refusal reproduction PASS. The unchanged-base session covers two original-profile observer failures. The reported rejection ordering is exercised through injected observations in the new FC decision code. The submitted records do not establish the four unchanged-base decisions or disclose that precise gap. The evidence extractor also replaces module IDs with anonymous labels and omits the per-run game fingerprint and relevant provider settings. The Rage summary claims all powers work, although most rows establish buff presence and removal without a measured gameplay effect.",
      "basis": {
        "consequence": "The handoff merges reported symptoms, source inference and observed gameplay, and makes controlled builds harder to identify independently. Readers can infer a demonstrated loss or verified behavior that the evidence does not establish.",
        "evidence": "docs/LOCALIZED-COMPATIBILITY.md lines 5\u20136 and 77\u201396, LocalizedCompatibilityTests.cs lines 19\u201357, the sole e722fdd9 session in sessions.json, and extract.py lines 54\u201385. The committed decision rows contain anonymous IDs instead of the measured provider MVIDs. LocalizedCompatibilityProbe.cs lines 241\u2013266 separates buff observations from powers with a numerical change.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The baseline, evidence-level distinctions and artifact inventory are explicit requirements of the final handoff.",
        "reference": "mission,exit:2,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The owner requires truthful evidence attribution and a precise baseline gap when reproduction is unavailable. The current guide overclaims the baseline and leaves required build information unresolved.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The report separates the reporter's logs, unchanged-base observations, injected decisions, controlled rebuilds and native behavior. Each exercised profile has the required nonprivate identity, settings and evidence level. Conditional missing coverage stays explicit.",
      "id": "R1-F13",
      "location": {
        "file": "docs/LOCALIZED-COMPATIBILITY.md",
        "line": 77
      },
      "priority": "P2",
      "requested_correction": "Correct the baseline and gameplay claims. Either supply the matched unchanged-base decisions or record the precise missing reproduction and label the injected checks accordingly. Retain the measured provider and game module IDs, relevant settings or safe fingerprints, controlled rebuild provenance and sanitized invocation details. Separate observed power buffs from measured effects and update case statuses to match the completed evidence.",
      "requested_evidence": "Provide an updated profile and case ledger tied to identifiable artifacts and actual observations. Include the two original rejection reasons in order and the evidence level for each of the four decisions, controlled metadata and presentation changes, observed build identities and the remaining A13/A14 limits. Keep private logs, paths, DLLs and saves outside Git.",
      "title": "The handoff overstates baseline reproduction and omits required build evidence",
      "trigger": "A reader relies on the PASS table or attempts to identify the actual provider build and settings behind a controlled result."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r01-e7ea57",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds fixed resolved-instruction contracts, separate consumer decisions, alternate-build Rage inspection, a real Harmony slot installer with stream revalidation, controlled-provider staging and substantial desktop and DATA evidence. The focused gate passed and the supplied native records demonstrate meaningful positive behavior, persistence and multiple refusals. The remaining findings prevent complete acceptance of the compatibility and safety guarantees.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Owner acceptance of the repaired draft and its player-facing guidance.",
      "Any eventual merge, release qualification and release decision remain separate.",
      "Whether to send the unsent reporter reply and arrange private access to the exact reported files."
    ],
    "scope_reviewed": "Full mission A1\u2013A7 and A01\u2013A14 across the feature diff. Adjacent paths inspected include Main.Load, BlueprintBootstrap, OptionalProvider, ModLogger, favored-class publication, activation, dependency warnings and race bridge, Gun Chemist standalone registration and stack reuse, roster and presentation probes, Urban Rage construction and UMM status, Harmony installation and cleanup, runtime observers, loader admission, staging, rollback, restoration and evidence extraction.",
    "unresolved_questions": [
      "The exact reported Chinese DLLs were unavailable. A14 remains NOT RUN and the reported Chinese bundle unverified.",
      "A13 guarded controller and mouse/keyboard interaction coverage remains unverified. The direct slot observations do not establish action-bar navigation behavior."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
