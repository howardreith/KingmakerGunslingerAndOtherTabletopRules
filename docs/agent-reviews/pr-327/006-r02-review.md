<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r02-review part=1/2 sha256=62e5848f551dd8d805109370648a28b15a5c3a5af6851f949a6728f5c106830f -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 2 — candidate `f7e7856e76`

**Decision:** `changes_required` — The candidate substantially improves compatibility qualification and supplies meaningful native evidence. Four prior findings remain partly unresolved, and the new delayed installer and repair-state reporting have two additional defects. The focused gate passed, but these issues prevent final readiness.

Continuation for Claude

Complete the bounded startup handling for Favored Class and stacking, verify ownership of the shared completion object, and isolate reward inspection failures from independently qualified routes. Make repeated installation safe while CotW is still starting. Finish the effective-repair diagnostics under OWNER AMENDMENT 1, including repeated rebuilds while inactive and removal of the underlying hook.

Retain the successful DATA observations, especially the level-eight independent debits, persistence, localized registration and positive conversion controls. Complete the fractional elemental threshold observations and supply the missing isolated installer evidence identified below. Reuse existing private records where they establish the required facts. Run only affected checks and their closest controls through the authorized procedures.

Keep this work within PR #327. Preserve the distinction between controlled rebuilds, Chinese game-locale testing and the unverified reported Chinese bundle. A13 remains explicitly partial where guarded input is unavailable. Fighter progression belongs to #328. Integration, merge, release, version changes and reporter contact remain outside this review.

#### Findings

**R1-F2** · P1 · defect · blocks readiness — Provider ownership and later-ready handling remain incomplete
- Location: `src/KingmakerGunslinger/FavoredClass/FavoredClassIntegrationCoordinator.cs:182`; acceptance: A03, A07, A09, A12
- Basis: `requirement` — mission,exit:1,evidence:source:src/KingmakerGunslinger/Compatibility/LiveProvider.cs:1-90; origin: new_evidence (The new shared live-provider implementation makes the remaining ownership and timing gaps directly observable in the attempted repair of R1-F2.)
- Consequence: An ambiguously owned assembly can qualify, and a valid late-starting provider can lose rewards, Mostly Human access and the supported combined-archetype identity for the entire process.
- Evidence: LiveProvider.cs lines 63–82 and OptionalProvider.cs lines 21–24, 30–55 show the different ownership and waiting behavior. FavoredClassHostContract.cs lines 334–354, FavoredClassIntegrationCoordinator.cs lines 106–123 and 181–191, and ToxicantGunChemistStack.cs lines 73–82 establish the terminal early decision. The new live-provider tests examine individual observations, while the delayed-start installer test exercises the slot route only.
- Trigger: A second UMM entry references the same running provider assembly, or an enabled provider is still NotReady on the first update after blueprint bootstrap and starts on the next update.
- Expected: Verify a unique UMM owner of the inspected assembly and retain a bounded opportunity for explicitly pending providers to become ready at each consumer's initialization point. Preserve terminal absence, disabled, failed and ambiguous decisions.
- Actual: LiveProvider now checks the matching ID, enabled and started state, readable file and unique loaded assembly. However, Judge filters installed entries by ID before establishing ownership, so another UMM entry under a different ID pointing at the same assembly is invisible. FavoredClassHostContract also translates NotReady into not-loaded or dependency-not-loaded. The coordinator retries only library-unassigned and library-not-live, then detaches. The stacking callback treats that detached coordinator as finished and makes its only registration attempt. A provider becoming ready on the following update is consequently missed by those routes.
- Why it blocks / does not: A2 expressly requires a unique live binding and prohibits permanently treating an early pending observation as the final decision. The supported save identity also depends on the stacking route reaching its valid startup state.
- Requested correction: Complete the live ownership check and propagate the distinction between pending startup and terminal unavailability through Favored Class and stacking. Preserve bounded retries, existing publication ordering and the prohibition on repeating the host scan.
- Requested evidence: Exercise the production discovery and callback paths with an additional differently named entry owning the same assembly, a host and dependency becoming ready after the first eligible update, and a provider that never becomes ready. Demonstrate a single publication or identity registration after readiness, a bounded timeout and no activation for disabled or ambiguous inputs.

**R1-F6** · P1 · defect · blocks readiness — Shared completion ownership and reward failure isolation are still incomplete
- Location: `src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs:223`; acceptance: A03, A04, A07
- Basis: `requirement` — mission,exit:1,evidence:source:docs/evidence/localized-compat/cases.json:824-1223; origin: new_evidence (The new shared-readiness implementation and live defect evidence resolve several original examples but leave the same shared-versus-route-specific obligation incomplete.)
- Consequence: An incompletely initialized host can receive race or stacking access, while a malformed reward menu can suppress valid Mostly Human access. Both outcomes violate the intended separation of shared readiness from reward-specific checks.
- Evidence: FavoredClassHostAdapter.cs lines 158–174, 218–224, 243–274 and 329–346, FavoredClassHostContract.cs lines 418–461 and 521–526, and FavoredClassIntegrationCoordinator.cs lines 168–180 and 308–340 establish these paths. The new native defect cases cover a null completion marker and a stale Main.library but do not substitute a non-null completion object.
- Trigger: Main.library is current but prestigious_spellcaster references another selection or an earlier library's object, or a rebuilt host has a valid race check and a malformed reward-only member or class-map key.
- Expected: Every route relying on completed initialization verifies the actual completion object against the live library and expected identity. A reward-only reflection or graph failure declines that route while independently valid access remains available.
- Actual: ReadShared establishes that Main.library is current, but considers Core complete whenever prestigious_spellcaster is non-null. The expected GUID and ownership of that completion object are checked only inside the rebuilt reward GraphProblem. EvaluateRaceHost and EvaluateStackReadiness can therefore qualify a stale or substituted completion object. Reward-only errors can also escape their route. For example, Resolve reads the bonus map again outside Members even after a reward-member refusal, and GraphProblem feeds any 32-character key into hexadecimal parsing without handling malformed input. Those exceptions reach the coordinator before it can prepare an otherwise qualified ancestry bridge.
- Why it blocks / does not: A3 and A4 require genuine shared initialization and independent qualification of consumers. A non-null object from the wrong graph cannot prove completion.
- Requested correction: Move the completion object ownership requirement into shared readiness. Ensure reward-only member and graph inspection failures are contained within the appropriate decision, including repeated reflection reads and invalid map identities. Keep the successful bridge preparation diagnostic and existing integration-off semantics.
- Requested evidence: Use the controlled host fixture to replace prestigious_spellcaster with a different registered selection and with an equal-GUID object outside the live library. Verify all dependent routes refuse. Exercise an unreadable or ambiguous reward-only member and a malformed reward-map identity with a valid race check, and show that the race and stack decisions retain their independently established behavior.

**R1-F9** · P1 · evidence_gap · blocks readiness — The expanded installer ledger still cannot establish the required isolated counterexamples
- Location: `docs/evidence/localized-compat/offline.json:143`; acceptance: A10, A12
- Basis: `required_evidence` — mission,exit:2,evidence:source:docs/evidence/localized-compat/offline.json:143-323; origin: new_evidence (The new installer ledger provides the previously missing case names and outcomes, allowing the remaining per-fixture identity and observation gap in R1-F9 to be assessed precisely.)
- Consequence: An unrelated altered prefix supplied under several fixture labels could pass the same assertions. The review cannot establish that the required distinct counterexamples were executed against the authorized isolated inputs, despite the blanket installer PASS.
- Evidence: offline.json lines 143–323 retain aggregate results and conflict summaries. CotwSpontaneousSlotProbe.cs lines 281–296 and 389–411 show the stronger successful-install checks and the limits of RunUntouched. Test-CotwSpontaneousSlotCompatibility.ps1 lines 5–22 retain a real-install default. The supplied foreground transcript contains only the focused gate receipt.
- Trigger: The final A10–A12 assessment relies on the new offline ledger to establish the same-length branch, wrong receiver, two-read, four-read and unsupported-game cases.
- Expected: The headless records establish fresh isolated invocation, measured input identities and the specific mutation and observed decision for each required case, with the successful installer identity and ownership observations.
- Actual: The expanded offline ledger now names all requested installer variants and reports passing assertion counts. It contains no sanitized invocation showing the explicit isolated game root and candidate DLL, and the headless-only fixtures lack their measured module and game identities. The branch, receiver and read-count entries contain a label, digest and the same generic unverified-prefix expectation. RunUntouched confirms that generic refusal without independently establishing the advertised mutation or that the branch retained its length. The recorded output also omits the observed success MVID and ownership observations checked inside the full probe.
- Why it blocks / does not: A1 and A7 require identifiable run inputs and actual commands. A10 and A12 explicitly require these distinct installer variants and the observed build and patch behavior. The script executes third-party assemblies and has a real-install default.
- Requested correction: Retain sanitized invocation details and measured identities for the isolated runs. Establish each altered fixture's relevant shape independently of the product verdict, including unchanged method length for the branch case and the actual wrong receiver or getter count. Preserve the existing successful diagnostic-failure and conversion controls.
- Requested evidence: Supply a sanitized extraction or focused fresh-process results showing the explicit -KingmakerInstallDir and -ModAssemblyPath arguments, candidate and loaded module identities, relevant game and loader information, declared versus measured mutation, actual verdict, and patch ownership or before/after equality observations. Include the success MVID. Keep local paths, DLLs and raw machine logs private.

**R1-F12** · P2 · evidence_gap · blocks readiness — The elemental progression still measures only the final total
- Location: `src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs:413`; acceptance: A04
- Basis: `required_evidence` — mission,exit:2,evidence:source:docs/evidence/localized-compat/cases.json:1224-1701; origin: new_evidence (The newly submitted rebuilt progression establishes that the scenario ran. Inspection of that scenario and both retained results shows that the before-and-after observation explicitly requested in R1-F12 is still missing.)
- Consequence: An incorrect intermediate award or simultaneous eligibility of full and partial choices could pass the reported scenario. The required numerical transition and absence of a double choice remain unestablished.
- Evidence: RuntimeTestRunner.FavoredClassElemental.cs lines 316–334 and 376–413 select the expected leaf and observe only the final totals. The menu check at lines 282–285 combines the two leaves with OR and Distinct. cases.json lines 1654–1657 and 1686–1689 contain the new O/O and R/R progression results without threshold observations.
- Trigger: The six-level Undine Monk scenario reaches the expected final resource maximum even if an intermediate investment grants the resource too early or both leaves are selectable.
- Expected: A native elemental progression on an original and proven rebuilt host demonstrates the available leaves, committed ranks and actual numerical effect on both sides of a fractional threshold.
- Actual: Both O/O and R/R elemental scenarios now ran, and the separate level-eight debits are established. The elemental progression chooses the next leaf using the product's NextInvestmentIsFull policy and calls its numerical observer only once after all six levels. It never checks the opposite leaf's eligibility across the threshold. The retained progression rows are truncated during level one. The final +6 grapple CMD and +2 Stunning Fist maxima cannot distinguish the intended third-investment threshold from an early or delayed award with the same final total.
- Why it blocks / does not: A04 expressly requires native fractional progression across a threshold, actual effects and options, and no double choice. Final totals alone cannot establish those properties.
- Requested correction: Observe and assert the native full and partial choices and numerical deltas at consecutive investments spanning the threshold. Retain compact decisive rows in the extraction. The level-eight debit portion of the prior finding is resolved.
- Requested evidence: Provide guarded DATA or authorized laptop observations for O/O and R/R showing, for example, investments two and three with exactly one appropriate selectable leaf, one committed investment each, grapple CMD deltas of +2 and +3, and Stunning Fist use deltas of zero and +1 over the controls. Include artifact identity and restoration.

**R2-F1** · P1 · defect · blocks readiness — Two pending installation requests can invalidate the slot repair
- Location: `src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs:72`; acceptance: A03, A10, A12
- Basis: `regression` — file:src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs; origin: repair_regression (The delayed callback introduced by the round-two provider repair moves actual installation past the existing idempotency guard. The earlier synchronous installation path did not have this interval.)
- Consequence: Repeated installation requests during delayed startup can leave duplicate registrations or remove the successful correction. The defective upstream prefix can consequently remain exposed after an ostensibly successful startup.
- Evidence: CotwSpontaneousSlotCompatibility.cs lines 68–75 and 105–116 guard only the initial call and unpatch by the shared transpiler MethodInfo on refusal. OptionalProvider.cs lines 42–55 create a delegate per request. CotwSpontaneousSlotProbe.cs lines 255–270 issue one pending request, while lines 488–495 repeat installation only after success.
- Trigger: Install is called twice while the enabled CotW entry has not started, and both waiting callbacks run when it becomes ready.
- Expected: Repeated install requests while a provider is pending converge on one completed installation and leave no callbacks, duplicate registrations or cleanup of an earlier successful repair.
- Actual: Install checks _patched before it calls OptionalProvider.WhenStarted. Every invocation while CotW is NotReady registers another OnUpdate delegate. Once CotW starts, each delegate calls the private installer without checking whether an earlier callback already installed the repair. The second callback can register the same transpiler again on the corrected prefix. Its drift refusal and Remove path can then remove the working installation as well.
- Why it blocks / does not: A6 explicitly requires idempotent installation and cleanup that preserves a valid repair. Delayed readiness is a supported path introduced by this candidate.
- Requested correction: Make pending installation idempotent and recheck current installation state at the point a delayed callback is consumed. Ensure timeout and failure clear the pending state while preserving a successful registration.
- Requested evidence: Extend the existing real Harmony12 delayed-start fixture to invoke Install twice before readiness, then start the provider. Assert one owned transpiler, three corrected reads, no pending callback, unchanged foreign owners and a successful eligible conversion preserving source, caster, book and slot count. Include the bounded timeout case.

**R2-F2** · P2 · defect · blocks readiness — Effective-repair diagnostics can repeat or describe a stale registration
- Location: `src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs:206`; acceptance: A10, A12
- Basis: `requirement` — mission,amendment:1; origin: scope_change (OWNER AMENDMENT 1 expressly added verification of effective repair, accurate inactive diagnostics and recovery after a foreign change. The new conflict fixture exposes the remaining state-observation gap.)
- Consequence: The diagnostic stream can repeat a warning without a state change, and the observation can claim registration or effective correction when the relevant Harmony binding is gone. This undermines the distinction the owner specifically requested.
- Evidence: CotwSpontaneousSlotCompatibility.cs lines 54–64, 91–92 and 203–230 show the registration checks and unconditional inactive warning. CotwSpontaneousSlotProbe.cs lines 343–365 rebuild the inactive prefix after counting the warning, and lines 375–378 demonstrate retained _patched after removal. LocalizedCompatibilityProbe.cs lines 79–85 and 101 still infer registration from that field.
- Trigger: A foreign instruction change remains installed while another patch is added or removed, or the native provider prefix is unregistered after the adapter has been installed.
- Expected: Report actual adapter registration separately from effective repair, including whether the reviewed provider prefix remains bound to the native method. Emit one inactive diagnostic for an unchanged conflict and one recovery diagnostic when the effective correction returns.
- Actual: The amended conflict fixture demonstrates recovery and clears _drift, but Transpile emits repair.inactive on every rebuild of the same conflicting instructions. The fixture counts warnings before corrected() adds and removes its viewer transpiler, then clears Events without checking those additional rebuilds. Repair also checks only the transpiler list on the retained prefix. It can return effective after the provider prefix has been removed from the native method. The native probe still reports slotRegistered from _patched, which the new removal test explicitly demonstrates can remain non-null after actual removal.
- Why it blocks / does not: The owner requires registration and effectiveness to be distinguished accurately. A2 additionally requires one diagnostic per actual state change. The current fixture can pass while repeated identical warnings are emitted.
- Requested correction: Base registration and effective-state observations on the applicable live Harmony registrations. Deduplicate unchanged inactive states and retain the observed build and reason in transition diagnostics. Count the complete conflict interval in the fixture, including harmless rebuilds while inactive.
- Requested evidence: Repeat the owner-requested original and rebuilt conflict sequence with event counting after viewer installation and removal. Demonstrate exactly one inactive event and one recovery event per cycle, accurate state after removal of the adapter and of the provider's native prefix, cleared drift on recovery, one owned correction and an eligible conversion with no slot debit.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — Controlled admission now rejects duplicate normalized paths, limits substitutions to the intended provider DLL layout and compares the exact declared path-and-hash differences. Post-staging verification remains in place. The offline safety source includes the requested duplicate, unrelated change, added or removed file and staged mismatch cases.
- **R1-F2** — `fix_rejected` — The new shared observer fixes disabled, failed, duplicate-ID, duplicate-assembly, orphan and unreadable-file handling across the principal routes. A differently named second owner remains invisible, and the Favored Class coordinator and stacking callback still terminate on an explicitly pending provider.
- **R1-F3** — `fix_verified` — EffectiveHook now binds the reviewed MethodInfo to the native target, role, owning mod and registration count. The loading route also checks ordering. The production-path fixtures cover absent, substituted, duplicated, re-owned and reordered registrations. The separate post-installation state issue is recorded under R2-F2.
- **R1-F4** — `fix_verified` — VerifyContract now requires the conversion and settings contract for both corrected and defective prefixes. The pure corrected fixture and corrected-plus-altered-helper fixture have distinct results, including the recorded DATA refusal of the incompatible corrected build.
- **R1-F5** — `fix_verified` — The rebuilt graph reader checks fixed shared identities, ownership and rank properties. Gunslinger rows are assessed separately, with exact level coverage, one grant per level and availability in the host choice. The live defect records cover missing or substituted rows, repeated levels, double grants and aliased skill leaves. The shared completion-object issue remains under R1-F6.
- **R1-F6** — `fix_rejected` — Separate member observations, the live-library comparison and the bridge preparation result correct important parts of the finding. The completion object itself still receives its identity and ownership check only on the reward route. Reward-specific reflection and graph errors can also escape before independent race access is prepared.
- **R1-F7** — `fix_verified` — The revised reader evaluates condition and application fields, activation, round and ending actions, and separately detects unrecognized actions naming protected buffs. The DATA defect records cover unconditional and nested conflicts, repeated actions, changed child ownership and unrelated additions. Domain cases cover changed condition meanings and descriptors. The status change remains separate from Controlled Rage gameplay.
- **R1-F8** — `fix_verified` — Presentation checks now compare registered and rendered content safely, with no fixed English label or unsafe description length assumption. The DATA registration cases use a short translated pair label and description, reject member-only content and same-text conflicting identities, and demonstrate reuse in enGB and zhCN.
- **R1-F9** — `fix_rejected` — The added installer cases, diagnostic failure during installation, real installation failure, MVID comparison and Harmony metadata assertions substantially improve coverage. The retained records still omit the isolated invocation and decisive measured identities and mutation details needed to establish the named variants.
- **R1-F10** — `fix_verified` — The stacking fixture now snapshots and restores the applicable Harmony methods, owners, priorities and ordering constraints, removes temporary predicate instrumentation and checks restoration before the real attempt. Both provider pairs have recorded clean registration and repeat-reuse results.
- **R1-F11** — `fix_verified` — The guarded requests declare the anticipated profile independently, and the runner compares loaded provider identities against admitted bytes. All four intended permutations passed, the deliberately misdeclared rebuilt pair failed its identity assertion, and the stack-only changed predicate left the reward observer passing.
- **R1-F12** — `fix_rejected` — The rebuilt elemental scenario now runs. The level-eight Intelligence 18 observations establish two 12-use pools with independent poison and ordnance debits, resolving that portion. The elemental observer still measures the final total only and does not establish exclusive eligibility and numerical outcomes immediately across the fractional threshold.
- **R1-F13** — `fix_verified` — The guide now labels the unchanged-base gap and injected refusal ordering accurately, preserves the distinction between observed and inferred behavior, and separates numerical Rage effects from buff presence. The native records retain provider and game identities, settings and controlled source digests. A13 and A14 remain explicitly limited. The outstanding headless invocation and fixture-specific evidence is tracked under R1-F9.

#### Evidence assessment

- **Inspected:** The original mission, OWNER AMENDMENT 1, controller request and prior findings ledger, developer report and available transcript, AGENTS.md, validation policy and agent-review workflow.; The complete feature diff and affected provider readers, Harmony registration checks, startup callbacks, Favored Class decisions and publication, ancestry bridge, combined-archetype registration, Rage graph inspection and spontaneous-slot repair.; Guarded loader admission, staged provider comparisons, restoration paths, declared provider requests, domain cases, headless probes, native observers, controlled session definitions and sanitized evidence extraction.; Product DLL SHA-256 95bde41d3892d1f34519ff2a6b7e00f33f825829285507f08eee85ae325d4fe8, package SHA-256 f9c2b56751edf4233efaa8388e86c85f72556a44dc46cd7fb5002bce785c3b75 and harness SHA-256 d909a6bfaf0f1e3050c9850e5fca6cce0fc95e47d8a77822fd1a01590876ec0f in the current native session records.
- **Executed verification:** Independently confirmed the detached snapshot HEAD and ran git diff --check against e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4. No whitespace errors were reported.; Verified the controller-owned focused gate receipt and matching log for f7e7856e76da22e69fc2dcf8646e72d7bfec4a2a. Invoke-KmgGate.ps1 -Filter . completed in 104.3 seconds with production compilation, 3,545 PASS results, zero failures and one inapplicable symbolic-link check. The relevant new compatibility families ran.; Confirmed through Git that the difference between product commit 539a3763db185c4a3f8ca64926215d3951db31d7 and the reviewed commit consists exclusively of documentation and evidence files.; Reviewed the committed DATA session records for 24 current sessions and 56 launches using UMM 0.32.4. The records contain 23 passing sessions and the deliberately misdeclared profile failure. All 24 report restored registry state and unchanged owner installation and saves.; Reviewed the structured DATA observations for the four original/rebuilt permutations, changed-provider refusals, reward loss and restoration, level-eight independent resource debits, stacking persistence, localized registration, Rage powers and spontaneous-slot conversions.; Reviewed the recorded desktop .NET Framework results for 11 provider-contract cases and 13 installer cases. The original and rebuilt installer controls each report 144 passing assertions, including two subsequent conflict and recovery cycles.
- **Source inspection only:** The delayed-installation duplicate callback, permanent early Favored Class refusal, stale completion-object acceptance and repeated inactive warning paths were established by tracing the candidate source. They were not reproduced by launching a game or headless executable during review.; The candidate's controlled-provider admission changes and loader safety fixtures were reviewed statically.; The independently declared observer profiles, live Harmony binding comparisons and rollback mechanisms were inspected alongside their recorded outcomes.
- **Required gaps:** R1-F2 requires complete provider uniqueness and bounded later-ready handling across the Favored Class and stacking consumers.; R1-F6 requires shared completion ownership and isolation of reward-only inspection failures.; R1-F9 requires identifiable isolated installer invocations and decisive evidence for the named altered fixtures.; R1-F12 requires native elemental eligibility and numerical observations immediately across a fractional threshold.; R2-F1 requires idempotency when installation is requested twice before the provider starts.; R2-F2 requires truthful effective-repair state and one diagnostic per actual transition throughout the amended conflict sequence.
- **Limitations:** The review sandbox was read-only. I did not build, execute provider assemblies, launch Kingmaker, access installations or contact any external service.; The foreground developer transcript was withheld because it contains unrelated work. The focused gate is independently supported by its controller receipt. Native and headless results were assessed from committed sanitized records and their producing code.; The reported loader safety result of 287 passes and zero failures has no separate controller transcript here. I inspected its implementation and required cases.; The actual reported Chinese DLLs were unavailable. A14 is NOT RUN and the reported Chinese bundle remains unverified. The rebuilt fixtures and zhCN sessions establish separate claims.; A13 is PARTIAL. Direct native slot calls and positive conversions were recorded, without guarded controller or mouse/keyboard navigation, party switching or page switching.; A01 is correctly identified as PARTIAL. The reported rejection ordering was exercised through injected observations. The unchanged release was not run with the controlled rebuilt pair.; The retained Rage extracts establish the status and tested power outcomes but omit the full raw action and descriptor record generated by DescribeRage. Numerical effects were measured for three powers. The other power rows establish presence and removal.; All supplied current game observations ran on DATA. No OLD LAPTOP execution was claimed or independently performed. Broad release qualification remains deferred.

#### Summary

- **Delivered behavior:** The candidate adds behavior-based qualification for controlled rebuilt Favored Class and CotW providers, separate consumer decisions, stronger Harmony and blueprint checks, localized combined-archetype presentation, and effective-repair observations. The recorded DATA sessions demonstrate meaningful positive and refusal behavior, including cold reward restoration, independent level-eight resources and eligible spontaneous conversions without slot expenditure. Remaining startup, shared-readiness, diagnostic and acceptance-evidence gaps prevent readiness.
- **Scope reviewed:** Reviewed PR #327 from e722fdd9e through f7e7856e, including all thirteen prior findings and OWNER AMENDMENT 1. Adjacent paths included Main.Load and UMM update registration, BlueprintBootstrap and UrbanBarbarianBlueprints, Favored Class publication and numerical activation, dependency warnings and race bridge, stacking registration and rollback, FeatureModuleUi status, native level-up and persistence observers, Harmony12 conflict and conversion probes, guarded loader admission and restoration, and evidence extraction. The review considered false qualification of altered providers, false rejection of valid independent neighbors, stale registration or startup state, and passing probes that omit decisive intermediate observations.
- **Pending later-phase work:** none
- **Unresolved questions:** Actual compatibility of the reported Chinese DLLs remains unknown until the exact private inputs are available for authorized testing.; Controller and mouse/keyboard action-bar navigation remain unobserved under the available guarded procedures.
- **Remaining owner review:** Owner acceptance of the eventual corrected draft and player-facing presentation.; Any future integration with PR #328, preserving both Unreleased entries and performing the combined build and focused checks specified in OWNER AMENDMENT 1.; Separate release qualification and release authorization.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `d7d86b6d49d03d0b3cfca3d5d064f52cc098190ec42ccd87179a1b485111d69f`.

Codex CLI `0.179.0`, thread `01a2c10b-070f-7c43-ac3c-9ec5cf5d3321`, duration 870.7s, response sha256 `54ef29c2e5a3d0bd15e8238c639a321c881f2a6b85e5dec44f4dbdb14225789e`, request `kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r02-2cd017`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "f7e7856e76da22e69fc2dcf8646e72d7bfec4a2a",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The candidate substantially improves compatibility qualification and supplies meaningful native evidence. Four prior findings remain partly unresolved, and the new delayed installer and repair-state reporting have two additional defects. The focused gate passed, but these issues prevent final readiness.\n\nContinuation for Claude\n\nComplete the bounded startup handling for Favored Class and stacking, verify ownership of the shared completion object, and isolate reward inspection failures from independently qualified routes. Make repeated installation safe while CotW is still starting. Finish the effective-repair diagnostics under OWNER AMENDMENT 1, including repeated rebuilds while inactive and removal of the underlying hook.\n\nRetain the successful DATA observations, especially the level-eight independent debits, persistence, localized registration and positive conversion controls. Complete the fractional elemental threshold observations and supply the missing isolated installer evidence identified below. Reuse existing private records where they establish the required facts. Run only affected checks and their closest controls through the authorized procedures.\n\nKeep this work within PR #327. Preserve the distinction between controlled rebuilds, Chinese game-locale testing and the unverified reported Chinese bundle. A13 remains explicitly partial where guarded input is unavailable. Fighter progression belongs to #328. Integration, merge, release, version changes and reporter contact remain outside this review.",
  "evidence_assessment": {
    "executed_verification": [
      "Independently confirmed the detached snapshot HEAD and ran git diff --check against e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4. No whitespace errors were reported.",
      "Verified the controller-owned focused gate receipt and matching log for f7e7856e76da22e69fc2dcf8646e72d7bfec4a2a. Invoke-KmgGate.ps1 -Filter . completed in 104.3 seconds with production compilation, 3,545 PASS results, zero failures and one inapplicable symbolic-link check. The relevant new compatibility families ran.",
      "Confirmed through Git that the difference between product commit 539a3763db185c4a3f8ca64926215d3951db31d7 and the reviewed commit consists exclusively of documentation and evidence files.",
      "Reviewed the committed DATA session records for 24 current sessions and 56 launches using UMM 0.32.4. The records contain 23 passing sessions and the deliberately misdeclared profile failure. All 24 report restored registry state and unchanged owner installation and saves.",
      "Reviewed the structured DATA observations for the four original/rebuilt permutations, changed-provider refusals, reward loss and restoration, level-eight independent resource debits, stacking persistence, localized registration, Rage powers and spontaneous-slot conversions.",
      "Reviewed the recorded desktop .NET Framework results for 11 provider-contract cases and 13 installer cases. The original and rebuilt installer controls each report 144 passing assertions, including two subsequent conflict and recovery cycles."
    ],
    "inspected": [
      "The original mission, OWNER AMENDMENT 1, controller request and prior findings ledger, developer report and available transcript, AGENTS.md, validation policy and agent-review workflow.",
      "The complete feature diff and affected provider readers, Harmony registration checks, startup callbacks, Favored Class decisions and publication, ancestry bridge, combined-archetype registration, Rage graph inspection and spontaneous-slot repair.",
      "Guarded loader admission, staged provider comparisons, restoration paths, declared provider requests, domain cases, headless probes, native observers, controlled session definitions and sanitized evidence extraction.",
      "Product DLL SHA-256 95bde41d3892d1f34519ff2a6b7e00f33f825829285507f08eee85ae325d4fe8, package SHA-256 f9c2b56751edf4233efaa8388e86c85f72556a44dc46cd7fb5002bce785c3b75 and harness SHA-256 d909a6bfaf0f1e3050c9850e5fca6cce0fc95e47d8a77822fd1a01590876ec0f in the current native session records."
    ],
    "limitations": [
      "The review sandbox was read-only. I did not build, execute provider assemblies, launch Kingmaker, access installations or contact any external service.",
      "The foreground developer transcript was withheld because it contains unrelated work. The focused gate is independently supported by its controller receipt. Native and headless results were assessed from committed sanitized records and their producing code.",
      "The reported loader safety result of 287 passes and zero failures has no separate controller transcript here. I inspected its implementation and required cases.",
      "The actual reported Chinese DLLs were unavailable. A14 is NOT RUN and the reported Chinese bundle remains unverified. The rebuilt fixtures and zhCN sessions establish separate claims.",
      "A13 is PARTIAL. Direct native slot calls and positive conversions were recorded, without guarded controller or mouse/keyboard navigation, party switching or page switching.",
      "A01 is correctly identified as PARTIAL. The reported rejection ordering was exercised through injected observations. The unchanged release was not run with the controlled rebuilt pair.",
      "The retained Rage extracts establish the status and tested power outcomes but omit the full raw action and descriptor record generated by DescribeRage. Numerical effects were measured for three powers. The other power rows establish presence and removal.",
      "All supplied current game observations ran on DATA. No OLD LAPTOP execution was claimed or independently performed. Broad release qualification remains deferred."
    ],
    "required_gaps": [
      "R1-F2 requires complete provider uniqueness and bounded later-ready handling across the Favored Class and stacking consumers.",
      "R1-F6 requires shared completion ownership and isolation of reward-only inspection failures.",
      "R1-F9 requires identifiable isolated installer invocations and decisive evidence for the named altered fixtures.",
      "R1-F12 requires native elemental eligibility and numerical observations immediately across a fractional threshold.",
      "R2-F1 requires idempotency when installation is requested twice before the provider starts.",
      "R2-F2 requires truthful effective-repair state and one diagnostic per actual transition throughout the amended conflict sequence."
    ],
    "source_inspection_only": [
      "The delayed-installation duplicate callback, permanent early Favored Class refusal, stale completion-object acceptance and repeated inactive warning paths were established by tracing the candidate source. They were not reproduced by launching a game or headless executable during review.",
      "The candidate's controlled-provider admission changes and loader safety fixtures were reviewed statically.",
      "The independently declared observer profiles, live Harmony binding comparisons and rollback mechanisms were inspected alongside their recorded outcomes."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A03",
        "A07",
        "A09",
        "A12"
      ],
      "actual": "LiveProvider now checks the matching ID, enabled and started state, readable file and unique loaded assembly. However, Judge filters installed entries by ID before establishing ownership, so another UMM entry under a different ID pointing at the same assembly is invisible. FavoredClassHostContract also translates NotReady into not-loaded or dependency-not-loaded. The coordinator retries only library-unassigned and library-not-live, then detaches. The stacking callback treats that detached coordinator as finished and makes its only registration attempt. A provider becoming ready on the following update is consequently missed by those routes.",
      "basis": {
        "consequence": "An ambiguously owned assembly can qualify, and a valid late-starting provider can lose rewards, Mostly Human access and the supported combined-archetype identity for the entire process.",
        "evidence": "LiveProvider.cs lines 63\u201382 and OptionalProvider.cs lines 21\u201324, 30\u201355 show the different ownership and waiting behavior. FavoredClassHostContract.cs lines 334\u2013354, FavoredClassIntegrationCoordinator.cs lines 106\u2013123 and 181\u2013191, and ToxicantGunChemistStack.cs lines 73\u201382 establish the terminal early decision. The new live-provider tests examine individual observations, while the delayed-start installer test exercises the slot route only.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new shared live-provider implementation makes the remaining ownership and timing gaps directly observable in the attempted repair of R1-F2.",
        "reference": "mission,exit:1,evidence:source:src/KingmakerGunslinger/Compatibility/LiveProvider.cs:1-90",
        "related_to": []
      },
      "blocking_rationale": "A2 expressly requires a unique live binding and prohibits permanently treating an early pending observation as the final decision. The supported save identity also depends on the stacking route reaching its valid startup state.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Verify a unique UMM owner of the inspected assembly and retain a bounded opportunity for explicitly pending providers to become ready at each consumer's initialization point. Preserve terminal absence, disabled, failed and ambiguous decisions.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerGunslinger/FavoredClass/FavoredClassIntegrationCoordinator.cs",
        "line": 182
      },
      "priority": "P1",
      "requested_correction": "Complete the live ownership check and propagate the distinction between pending startup and terminal unavailability through Favored Class and stacking. Preserve bounded retries, existing publication ordering and the prohibition on repeating the host scan.",
      "requested_evidence": "Exercise the production discovery and callback paths with an additional differently named entry owning the same assembly, a host and dependency becoming ready after the first eligible update, and a provider that never becomes ready. Demonstrate a single publication or identity registration after readiness, a bounded timeout and no activation for disabled or ambiguous inputs.",
      "title": "Provider ownership and later-ready handling remain incomplete",
      "trigger": "A second UMM entry references the same running provider assembly, or an enabled provider is still NotReady on the first update after blueprint bootstrap and starts on the next update."
    },
    {
      "acceptance_ids": [
        "A03",
        "A04",
        "A07"
      ],
      "actual": "ReadShared establishes that Main.library is current, but considers Core complete whenever prestigious_spellcaster is non-null. The expected GUID and ownership of that completion object are checked only inside the rebuilt reward GraphProblem. EvaluateRaceHost and EvaluateStackReadiness can therefore qualify a stale or substituted completion object. Reward-only errors can also escape their route. For example, Resolve reads the bonus map again outside Members even after a reward-member refusal, and GraphProblem feeds any 32-character key into hexadecimal parsing without handling malformed input. Those exceptions reach the coordinator before it can prepare an otherwise qualified ancestry bridge.",
      "basis": {
        "consequence": "An incompletely initialized host can receive race or stacking access, while a malformed reward menu can suppress valid Mostly Human access. Both outcomes violate the intended separation of shared readiness from reward-specific checks.",
        "evidence": "FavoredClassHostAdapter.cs lines 158\u2013174, 218\u2013224, 243\u2013274 and 329\u2013346, FavoredClassHostContract.cs lines 418\u2013461 and 521\u2013526, and FavoredClassIntegrationCoordinator.cs lines 168\u2013180 and 308\u2013340 establish these paths. The new native defect cases cover a null completion marker and a stale Main.library but do not substitute a non-null completion object.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new shared-readiness implementation and live defect evidence resolve several original examples but leave the same shared-versus-route-specific obligation incomplete.",
        "reference": "mission,exit:1,evidence:source:docs/evidence/localized-compat/cases.json:824-1223",
        "related_to": []
      },
      "blocking_rationale": "A3 and A4 require genuine shared initialization and independent qualification of consumers. A non-null object from the wrong graph cannot prove completion.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every route relying on completed initialization verifies the actual completion object against the live library and expected identity. A reward-only reflection or graph failure declines that route while independently valid access remains available.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs",
        "line": 223
      },
      "priority": "P1",
      "requested_correction": "Move the completion object ownership requirement into shared readiness. Ensure reward-only member and graph inspection failures are contained within the appropriate decision, including repeated reflection reads and invalid map identities. Keep the successful bridge preparation diagnostic and existing integration-off semantics.",
      "requested_evidence": "Use the controlled host fixture to replace prestigious_spellcaster with a different registered selection and with an equal-GUID object outside the live library. Verify all dependent routes refuse. Exercise an unreadable or ambiguous reward-only member and a malformed reward-map identity with a valid race check, and show that the race and stack decisions retain their independently established behavior.",
      "title": "Shared completion ownership and reward failure isolation are still incomplete",
      "trigger": "Main.library is current but prestigious_spellcaster references another selection or an earlier library's object, or a rebuilt host has a valid race check and a malformed reward-only member or class-map key."
    },
    {
      "acceptance_ids": [
        "A10",
        "A12"
      ],
      "actual": "The expanded offline ledger now names all requested installer variants and reports passing assertion counts. It contains no sanitized invocation showing the explicit isolated game root and candidate DLL, and the headless-only fixtures lack their measured module and game identities. The branch, receiver and read-count entries contain a label, digest and the same generic unverified-prefix expectation. RunUntouched confirms that generic refusal without independently establishing the advertised mutation or that the branch retained its length. The recorded output also omits the observed success MVID and ownership observations checked inside the full probe.",
      "basis": {
        "consequence": "An unrelated altered prefix supplied under several fixture labels could pass the same assertions. The review cannot establish that the required distinct counterexamples were executed against the authorized isolated inputs, despite the blanket installer PASS.",
        "evidence": "offline.json lines 143\u2013323 retain aggregate results and conflict summaries. CotwSpontaneousSlotProbe.cs lines 281\u2013296 and 389\u2013411 show the stronger successful-install checks and the limits of RunUntouched. Test-CotwSpontaneousSlotCompatibility.ps1 lines 5\u201322 retain a real-install default. The supplied foreground transcript contains only the focused gate receipt.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new installer ledger provides the previously missing case names and outcomes, allowing the remaining per-fixture identity and observation gap in R1-F9 to be assessed precisely.",
        "reference": "mission,exit:2,evidence:source:docs/evidence/localized-compat/offline.json:143-323",
        "related_to": []
      },
      "blocking_rationale": "A1 and A7 require identifiable run inputs and actual commands. A10 and A12 explicitly require these distinct installer variants and the observed build and patch behavior. The script executes third-party assemblies and has a real-install default.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The headless records establish fresh isolated invocation, measured input identities and the specific mutation and observed decision for each required case, with the successful installer identity and ownership observations.",
      "id": "R1-F9",
      "location": {
        "file": "docs/evidence/localized-compat/offline.json",
        "line": 143
      },
      "priority": "P1",
      "requested_correction": "Retain sanitized invocation details and measured identities for the isolated runs. Establish each altered fixture's relevant shape independently of the product verdict, including unchanged method length for the branch case and the actual wrong receiver or getter count. Preserve the existing successful diagnostic-failure and conversion controls.",
      "requested_evidence": "Supply a sanitized extraction or focused fresh-process results showing the explicit -KingmakerInstallDir and -ModAssemblyPath arguments, candidate and loaded module identities, relevant game and loader information, declared versus measured mutation, actual verdict, and patch ownership or before/after equality observations. Include the success MVID. Keep local paths, DLLs and raw machine logs private.",
      "title": "The expanded installer ledger still cannot establish the required isolated counterexamples",
      "trigger": "The final A10\u2013A12 assessment relies on the new offline ledger to establish the same-length branch, wrong receiver, two-read, four-read and unsupported-game cases."
    },
    {
      "acceptance_ids": [
        "A04"
      ],
      "actual": "Both O/O and R/R elemental scenarios now ran, and the separate level-eight debits are established. The elemental progression chooses the next leaf using the product's NextInvestmentIsFull policy and calls its numerical observer only once after all six levels. It never checks the opposite leaf's eligibility across the threshold. The retained progression rows are truncated during level one. The final +6 grapple CMD and +2 Stunning Fist maxima cannot distinguish the intended third-investment threshold from an early or delayed award with the same final total.",
      "basis": {
        "consequence": "An incorrect intermediate award or simultaneous eligibility of full and partial choices could pass the reported scenario. The required numerical transition and absence of a double choice remain unestablished.",
        "evidence": "RuntimeTestRunner.FavoredClassElemental.cs lines 316\u2013334 and 376\u2013413 select the expected leaf and observe only the final totals. The menu check at lines 282\u2013285 combines the two leaves with OR and Distinct. cases.json lines 1654\u20131657 and 1686\u20131689 contain the new O/O and R/R progression results without threshold observations.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The newly submitted rebuilt progression establishes that the scenario ran. Inspection of that scenario and both retained results shows that the before-and-after observation explicitly requested in R1-F12 is still missing.",
        "reference": "mission,exit:2,evidence:source:docs/evidence/localized-compat/cases.json:1224-1701",
        "related_to": []
      },
      "blocking_rationale": "A04 expressly requires native fractional progression across a threshold, actual effects and options, and no double choice. Final totals alone cannot establish those properties.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A native elemental progression on an original and proven rebuilt host demonstrates the available leaves, committed ranks and actual numerical effect on both sides of a fractional threshold.",
      "id": "R1-F12",
      "location": {
        "file": "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs",
        "line": 413
      },
      "priority": "P2",
      "requested_correction": "Observe and assert the native full and partial choices and numerical deltas at consecutive investments spanning the threshold. Retain compact decisive rows in the extraction. The level-eight debit portion of the prior finding is resolved.",
      "requested_evidence": "Provide guarded DATA or authorized laptop observations for O/O and R/R showing, for example, investments two and three with exactly one appropriate selectable leaf, one committed investment each, grapple CMD deltas of +2 and +3, and Stunning Fist use deltas of zero and +1 over the controls. Include artifact identity and restoration.",
      "title": "The elemental progression still measures only the final total",
      "trigger": "The six-level Undine Monk scenario reaches the expected final resource maximum even if an intermediate investment grants the resource too early or both leaves are selectable."
    },
    {
      "acceptance_ids": [
        "A03",
        "A10",
        "A12"
      ],
      "actual": "Install checks _patched before it calls OptionalProvider.WhenStarted. Every invocation while CotW is NotReady registers another OnUpdate delegate. Once CotW starts, each delegate calls the private installer without checking whether an earlier callback already installed the repair. The second callback can register the same transpiler again on the corrected prefix. Its drift refusal and Remove path can then remove the working installation as well.",
      "basis": {
        "consequence": "Repeated installation requests during delayed startup can leave duplicate registrations or remove the successful correction. The defective upstream prefix can consequently remain exposed after an ostensibly successful startup.",
        "evidence": "CotwSpontaneousSlotCompatibility.cs lines 68\u201375 and 105\u2013116 guard only the initial call and unpatch by the shared transpiler MethodInfo on refusal. OptionalProvider.cs lines 42\u201355 create a delegate per request. CotwSpontaneousSlotProbe.cs lines 255\u2013270 issue one pending request, while lines 488\u2013495 repeat installation only after success.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The delayed callback introduced by the round-two provider repair moves actual installation past the existing idempotency guard. The earlier synchronous installation path did not have this interval.",
        "reference": "file:src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs",
        "related_to": []
      },
      "blocking_rationale": "A6 explicitly requires idempotent installation and cleanup that preserves a valid repair. Delayed readiness is a supported path introduced by this candidate.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Repeated install requests while a provider is pending converge on one completed installation and leave no callbacks, duplicate registrations or cleanup of an earlier successful repair.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs",
        "line": 72
      },
      "priority": "P1",
      "requested_correction": "Make pending installation idempotent and recheck current installation state at the point a delayed callback is consumed. Ensure timeout and failure clear the pending state while preserving a successful registration.",
      "requested_evidence": "Extend the existing real Harmony12 delayed-start fixture to invoke Install twice before readiness, then start the provider. Assert one owned transpiler, three corrected reads, no pending callback, unchanged foreign owners and a successful eligible conversion preserving source, caster, book and slot count. Include the bounded timeout case.",
      "title": "Two pending installation requests can invalidate the slot repair",
      "trigger": "Install is called twice while the enabled CotW entry has not started, and both waiting callbacks run when it becomes ready."
    },
    {
      "acceptance_ids": [
        "A10",
        "A12"
      ],
      "actual": "The amended conflict fixture demonstrates recovery and clears _drift, but Transpile emits repair.inactive on every rebuild of the same conflicting instructions. The fixture counts warnings before corrected() adds and removes its viewer transpiler, then clears Events without checking those additional rebuilds. Repair also checks only the transpiler list on the retained prefix. It can return effective after the provider prefix has been removed from the native method. The native probe still reports slotRegistered from _patched, which the new removal test explicitly demonstrates can remain non-null after actual removal.",
      "basis": {
        "consequence": "The diagnostic stream can repeat a warning without a state change, and the observation can claim registration or effective correction when the relevant Harmony binding is gone. This undermines the distinction the owner specifically requested.",
        "evidence": "CotwSpontaneousSlotCompatibility.cs lines 54\u201364, 91\u201392 and 203\u2013230 show the registration checks and unconditional inactive warning. CotwSpontaneousSlotProbe.cs lines 343\u2013365 rebuild the inactive prefix after counting the warning, and lines 375\u2013378 demonstrate retained _patched after removal. LocalizedCompatibilityProbe.cs lines 79\u201385 and 101 still infer registration from that field.",
        "kind": "requirement",
  

---

<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r02-review part=2/2 sha256=94eba5676243f4f10b0bb95328d74e442cab3e95bee7f9e69aa1e415c8b8030e -->
_Part 2 of 2._

      "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 1 expressly added verification of effective repair, accurate inactive diagnostics and recovery after a foreign change. The new conflict fixture exposes the remaining state-observation gap.",
        "reference": "mission,amendment:1",
        "related_to": []
      },
      "blocking_rationale": "The owner requires registration and effectiveness to be distinguished accurately. A2 additionally requires one diagnostic per actual state change. The current fixture can pass while repeated identical warnings are emitted.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Report actual adapter registration separately from effective repair, including whether the reviewed provider prefix remains bound to the native method. Emit one inactive diagnostic for an unchanged conflict and one recovery diagnostic when the effective correction returns.",
      "id": "R2-F2",
      "location": {
        "file": "src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs",
        "line": 206
      },
      "priority": "P2",
      "requested_correction": "Base registration and effective-state observations on the applicable live Harmony registrations. Deduplicate unchanged inactive states and retain the observed build and reason in transition diagnostics. Count the complete conflict interval in the fixture, including harmless rebuilds while inactive.",
      "requested_evidence": "Repeat the owner-requested original and rebuilt conflict sequence with event counting after viewer installation and removal. Demonstrate exactly one inactive event and one recovery event per cycle, accurate state after removal of the adapter and of the provider's native prefix, cleared drift on recovery, one owned correction and an eligible conversion with no slot debit.",
      "title": "Effective-repair diagnostics can repeat or describe a stale registration",
      "trigger": "A foreign instruction change remains installed while another patch is added or removed, or the native provider prefix is unregistered after the adapter has been installed."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "Controlled admission now rejects duplicate normalized paths, limits substitutions to the intended provider DLL layout and compares the exact declared path-and-hash differences. Post-staging verification remains in place. The offline safety source includes the requested duplicate, unrelated change, added or removed file and staged mismatch cases."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F2",
      "rationale": "The new shared observer fixes disabled, failed, duplicate-ID, duplicate-assembly, orphan and unreadable-file handling across the principal routes. A differently named second owner remains invisible, and the Favored Class coordinator and stacking callback still terminate on an explicitly pending provider."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "EffectiveHook now binds the reviewed MethodInfo to the native target, role, owning mod and registration count. The loading route also checks ordering. The production-path fixtures cover absent, substituted, duplicated, re-owned and reordered registrations. The separate post-installation state issue is recorded under R2-F2."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "VerifyContract now requires the conversion and settings contract for both corrected and defective prefixes. The pure corrected fixture and corrected-plus-altered-helper fixture have distinct results, including the recorded DATA refusal of the incompatible corrected build."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The rebuilt graph reader checks fixed shared identities, ownership and rank properties. Gunslinger rows are assessed separately, with exact level coverage, one grant per level and availability in the host choice. The live defect records cover missing or substituted rows, repeated levels, double grants and aliased skill leaves. The shared completion-object issue remains under R1-F6."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "Separate member observations, the live-library comparison and the bridge preparation result correct important parts of the finding. The completion object itself still receives its identity and ownership check only on the reward route. Reward-specific reflection and graph errors can also escape before independent race access is prepared."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "The revised reader evaluates condition and application fields, activation, round and ending actions, and separately detects unrecognized actions naming protected buffs. The DATA defect records cover unconditional and nested conflicts, repeated actions, changed child ownership and unrelated additions. Domain cases cover changed condition meanings and descriptors. The status change remains separate from Controlled Rage gameplay."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "Presentation checks now compare registered and rendered content safely, with no fixed English label or unsafe description length assumption. The DATA registration cases use a short translated pair label and description, reject member-only content and same-text conflicting identities, and demonstrate reuse in enGB and zhCN."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The added installer cases, diagnostic failure during installation, real installation failure, MVID comparison and Harmony metadata assertions substantially improve coverage. The retained records still omit the isolated invocation and decisive measured identities and mutation details needed to establish the named variants."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F10",
      "rationale": "The stacking fixture now snapshots and restores the applicable Harmony methods, owners, priorities and ordering constraints, removes temporary predicate instrumentation and checks restoration before the real attempt. Both provider pairs have recorded clean registration and repeat-reuse results."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F11",
      "rationale": "The guarded requests declare the anticipated profile independently, and the runner compares loaded provider identities against admitted bytes. All four intended permutations passed, the deliberately misdeclared rebuilt pair failed its identity assertion, and the stack-only changed predicate left the reward observer passing."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "The rebuilt elemental scenario now runs. The level-eight Intelligence 18 observations establish two 12-use pools with independent poison and ordnance debits, resolving that portion. The elemental observer still measures the final total only and does not establish exclusive eligibility and numerical outcomes immediately across the fractional threshold."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F13",
      "rationale": "The guide now labels the unchanged-base gap and injected refusal ordering accurately, preserves the distinction between observed and inferred behavior, and separates numerical Rage effects from buff presence. The native records retain provider and game identities, settings and controlled source digests. A13 and A14 remain explicitly limited. The outstanding headless invocation and fixture-specific evidence is tracked under R1-F9."
    }
  ],
  "request_id": "kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r02-2cd017",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds behavior-based qualification for controlled rebuilt Favored Class and CotW providers, separate consumer decisions, stronger Harmony and blueprint checks, localized combined-archetype presentation, and effective-repair observations. The recorded DATA sessions demonstrate meaningful positive and refusal behavior, including cold reward restoration, independent level-eight resources and eligible spontaneous conversions without slot expenditure. Remaining startup, shared-readiness, diagnostic and acceptance-evidence gaps prevent readiness.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Owner acceptance of the eventual corrected draft and player-facing presentation.",
      "Any future integration with PR #328, preserving both Unreleased entries and performing the combined build and focused checks specified in OWNER AMENDMENT 1.",
      "Separate release qualification and release authorization."
    ],
    "scope_reviewed": "Reviewed PR #327 from e722fdd9e through f7e7856e, including all thirteen prior findings and OWNER AMENDMENT 1. Adjacent paths included Main.Load and UMM update registration, BlueprintBootstrap and UrbanBarbarianBlueprints, Favored Class publication and numerical activation, dependency warnings and race bridge, stacking registration and rollback, FeatureModuleUi status, native level-up and persistence observers, Harmony12 conflict and conversion probes, guarded loader admission and restoration, and evidence extraction. The review considered false qualification of altered providers, false rejection of valid independent neighbors, stale registration or startup state, and passing probes that omit decisive intermediate observations.",
    "unresolved_questions": [
      "Actual compatibility of the reported Chinese DLLs remains unknown until the exact private inputs are available for authorized testing.",
      "Controller and mouse/keyboard action-bar navigation remain unobserved under the available guarded procedures."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
