<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r09-request part=1/1 sha256=16422810ca97a4e974106b44b39659cd6b7431776f7ec821c46acec279b33ef1 -->
### Claude Opus — review request — round 9 — candidate `8d6c3c41d0`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261127192607-f909-r09-4f0934` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `8d6c3c41d02ac00cea8feb9de3ddcc14f70dd3d8` |
| Target B (`master`) | `da200b9e3f791678c42586ed2c11e0e9882dd121` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `ed5226780d` |
| Workflow | `6d613defe7` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e` |
| Developer observed | foreground session `1fd92a7c-752f-420d-afe7-c3c3cb3641b6`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 9 of 12 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

Round 9, prepared under owner amendments revision 3 sha256 453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e. This is the bounded repair of the existing cleanup and failure-forwarding logic that owner amendment 3 asks for. It applies the amendment's rules A to C on every Turn Undead cleanup path, not one named example, through shared engine-free operations in TurnUndeadObserverRules.cs (ExactOnce, ReleaseOwned, ProbeFailureLedger and exact failure builders). The probes and the domain suite both use them. Rule A: contamination observed before, during or after an operation reaches the cleanup report and stops further mutation. The registration probe checks at entry for calculator instances it does not own (absolute, so 2 -> 2 is caught) and for extra-route objects outside the live child, and checks the live registration and text at entry, after every run and at the end. The rollback probe checks the live publication after every stage. Fault injection is skipped once contamination is known. Rule B: both older drivers and the recording stop check build the complete expected failure in advance and consume only that exact text, once. Rule C: every release step attempts each item, checks its result afterwards and keeps and reports each survivor once. Probes remove their own units and wait to see them gone, and wrappers adopt every survivor. Before any native run, an independent read-only review of the complete affected cleanup paths and their callers found one blocking gap (deferred unit destruction) and several minor ones. All were fixed and re-reviewed; the re-review found nothing blocking. Native runs on ed4a7c442 (the product source is identical to f6f3cf4ef; only the observer changed): vanilla 20261129T013818Z PASS and CotW 20261129T014057Z PASS. Both restored, with owner integrity verified, and together they show every case in the owner's acceptance set. Retained: 20261129T012938Z (vanilla, FAIL). First-turn gameplay held there, but a rule added this round wrongly treated silenced area NPCs that the fixture area itself destroyed as unrestored brains. They are now listed by identity. That run also restored with owner files verified. The full domain suite and gameplay campaign were not repeated (amendment 3, section 5). The seven classification decisions, scope and the scheduled history cleanup are unchanged.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-turn-undead-20261127192607-f909 --gate focused -- -Filter turn-undead | yes | pass | 3.0 s | Controller focused gate on 8d6c3c41d: production compilation and 17 turn-undead domain tests. New tests: observer-mixed-failures-outer-slot (R7-F1: retained 190344Z/190101Z inputs through ControlledFaultVerdict, the forwarding ledger and real ProbeSlots: the independent failure is in the outer CleanupReport, isolation is unrestored and the next probe is refused; the clean control stays reusable; an unjudged outcome is forwarded whole). observer-driver-exact-consumption (R8-F1: the retained 190344Z injected and distinct rows are each consumed once; under the 'release threw' origin, with extra text, duplicated, or beside an independent failure, the entry reaches the outer report and stops reuse; the builders match ProbeCleanup.RunAll's output). observer-final-release-postcondition (Rule C: two targets where the first throws or returns while still live; two survivors give two distinct entries). observer-stop-check now uses exact text. Engine-free. |
| powershell.exe -File scripts/Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead -ReferenceBundleDir <pinned bundle> -LoaderReferenceDir <loader references> | yes | pass | 4 min 39 s (ed4a7c442) | Development candidate (never a release). Package 226ab256e5302b63dc02bb31ce849af5dbd933eb4ee49cd5af9426e7d316ac97, DLL 44612040ee1b885d18b5191378bb779c9b579923a7ebb1165627a8c5493c26d4. Product source identical to f6f3cf4ef (git diff f6f3cf4ef -- src/ is empty); a rebuild is required because the harness is a candidate input (the 60106ff8e attempt on the f6f3cf4ef candidate was refused at admission before anything was acquired). |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-first.json -LoaderProfile umm-0.31.1 -CandidateZip <ed4a7c442a15 development candidate> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <harness from tools/LoaderCompatHarness at ed4a7c442> | yes | pass | 143 s (run 20261129T013818Z) | Vanilla UMM 0.31.1 disposable copy. Every step. The drivers and recording probe consumed exactly their predetermined failures. fixture-release-fault had two cases (throwing; returning with the target still live): each time the second target was destroyed, the first stayed owned, there was one identifying entry, the slot refused reuse, and the wrapper recovered the target and consumed exactly that entry. Own units were removed one frame after the request. Restored: transaction 9ceba92f... succeeded, registry verified, owner integrity verified. Harness DLL 65d66b0c6cd5e2b723323fc1bf6fda9d438caad74aa16044a02ea10be99c80a9. Retained earlier attempt: 20261129T012938Z on 7429e9ceb, FAIL on the over-strict destroyed-silenced-unit rule, restored, owner files verified. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json -LoaderProfile umm-0.31.1 -CandidateZip <same> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <same> | yes | pass | 125 s (run 20261129T014057Z) | Call of the Wild 1.14.4c alone. Registration boundary: at entry 0 foreign calculator instances, and 11 of 11 extra-route objects belong to the live child. Copy check 1 -> 1, then ten complete registrations, each followed by live checks. The stop wrapper's three controlled cases (withheld object, leak 1 -> 2, pre-existing instance 2 -> 2) each consumed exactly its observation after verified recovery, and each slot refused reuse. CotW progression DC 16 / 15 rolled. The CotW DC-bonus and resistance save outcomes are not yet observed (final checkpoint). |
| harness compile (scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1) | yes | pass | under 1 min | No errors; pre-existing warnings only. No icon catalog or manifest change. |
| artifacts/tests/Release/KingmakerGunslinger.DomainTests/KingmakerGunslinger.DomainTests.exe (no filter) | no | not_run | 0 | Not repeated, per owner amendment 3, section 5: the change is confined to the Turn Undead probes, shared observer operations and their focused tests, and the product source is unchanged. The last complete run (3207 tests, 0 failures) was on product f6f3cf4ef. |

**Evidence references:**
- prepared under owner amendments revision 3 sha256 453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md
- docs/evidence/turn-undead/native-runs.json
- docs/evidence/turn-undead/contracts-vanilla.json
- docs/evidence/turn-undead/contracts-cotw.json
- docs/evidence/turn-undead/extract_native_evidence.py
- tools/LoaderCompatHarness/TurnUndeadObserverRules.cs
- tools/LoaderCompatHarness/TurnUndeadProbes.cs
- tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs
- tools/LoaderCompatHarness/TurnUndeadContractProbes.cs
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- tests/KingmakerGunslinger.DomainTests/TurnUndeadObserverRulesTests.cs
- scripts/compatibility/loader-compat/sessions/turn-undead-first.json
- scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json

**Prior findings to assess:** `R6-F2`, `R7-F1`, `R8-F1`, `R8-F2`, `R8-F3`

**Owner amendments to the mission — revision 3, captured-source sha256 `453e20da8ba8e2bec66063d3d7054e251c27ad9713653f465e2f5c71ba0e9e1e`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-11-28T13:13:45Z; message sha256 19227c0598c5ec486aa856674048f51ef29428d95448a0034d35a17b1780ef4f) -----
Owner instruction (2026-11-28): Please execute according to this review.

---

My recommendation is to keep the review controller and resume with a specific correction plan, using the two remaining reviews at this checkpoint. The pause is justified. The feature has made real progress, but several remaining defects affect whether the tests can reliably establish correct behavior and cleanup.

I reviewed PR #230 at 4683099d71, the third review, the mission, and the relevant implementation and evidence. I also found an additional Call of the Wild DC compatibility problem that the status report does not mention. This was a read-only review of the product repository and controller.

1. The blueprint dumps need a broader correction than Claude describes

The finding is real. The committed evidence contains recursive native component data, prefab references, and large foreign ability lists. The mission explicitly says to keep native dumps outside Git. Mission instruction

The correction must cover the extractor and all affected outputs:
- contracts-vanilla.json
- contracts-cotw.json
- native-runs.json
- extract_native_evidence.py

Claude's report names the two contract files, but the extractor also copies the underlying dump data into native-runs.json. Merely trimming the two contract files would leave the same problem elsewhere and allow regeneration to reintroduce it. Extractor

The right replacement is an explicit selection of the fields needed to establish the contract: relevant identities, resource costs, class and stat calculation, targeting conditions, applicable modifier memberships, counts and hashes, source-record hashes, outcomes, and restoration evidence. Raw dumps should remain in the lab.

There is also a substantive omission to fix while doing this: the current export reduces each native harm save's m_ConditionalDCIncrease field to the string ConditionalDCIncrease[]. That tells us neither whether it contains adjustments nor whether any apply to Turn. A targeted read should record the count and relevant predicates and values. Do not blindly copy a damage-specific adjustment into Turn. Determine applicability first. Round-three finding R3-F2

Git history is a separate decision

Claude is correct that an ordinary corrective commit leaves older copies in history. It is also correct to avoid rewriting history without your authorization: the repository's AGENTS.md expressly requires owner authorization for history rewrites and force-pushes. Repository instruction

My recommendation is to sanitize the current files promptly after resumption and prepare a narrow, coordinated historical-cleanup plan for your approval. That plan should identify affected refs and explain how the controller's commit-linked review records will remain intelligible.

A rewrite changes commit hashes and can disrupt open PRs and associated tooling. It also cannot guarantee removal from existing clones, cached views, or PR references. Therefore, "delete the files" and "purge the historical copies" must remain separately tracked outcomes. GitHub Docs

2. The cleanup findings are more serious than the summary makes them sound

Two different cleanup defects remain, and both deserve correction before further live fault-injection work.

R2-F1 can lose a child probe's cleanup failure. The outer test can report a failed assertion while still telling the harness that isolation was restored. That distinction matters because the isolation result controls whether another test may safely reuse the process.

R3-F1 affects normal completion as well as interruption. The CotW rollback probe removes the module's live integration and yields before restoring it. An interruption can leave that integration removed. Even on successful completion, the probe creates a replacement publication locally while the module retains the original publication object, whose undo list has been cleared. Matching the resulting blueprint arrays does not establish that the module still owns a working rollback operation. Round-three findings R2-F1 and R3-F1

I favor an isolated fixture using the actual publication code. If live mutation is necessary, the probe must own restoration before its first mutation, retain all cleanup failures, and restore both the graph and usable publication ownership on every exit.

The focused checks should demonstrate:
- Normal completion preserves cleanup ownership.
- An interruption immediately after rollback restores state, or reports failed isolation.
- A nested cleanup failure reaches the final isolation verdict and prevents subsequent steps.

This does not establish that your installation or saves were damaged. The accepted review records verified restoration of the outer game-copy transactions. These findings concern mutations and ownership inside the running test process, which is a separate boundary. Accepted evidence and cleanup findings

3. Additional finding: Turn drops CotW prestige-class DC progression

This is the extra issue I found.

The current Turn builder constructs a new ContextCalculateAbilityParamsBasedOnClass using only the source's base class—cleric, paladin, or sorcerer. It replaces the donor's parameter calculation. Turn builder

However, the recorded installed CotW profile gives the native channel donors a ContextCalculateAbilityParamsBasedOnClasses calculation containing:
- The corresponding base class.
- Holy Vindicator.
- Dawnflower Anchorite.

For example, the installed cleric donor explicitly contains all three classes. CotW's calculator sums the configured class levels when determining the ability parameters. Installed donor evidence · CotW calculation

Consequently, Turn can undercalculate the DC for an already-supported channeler whose native channel progresses through those prestige classes. This is a source-and-installed-contract finding; I have not run a new in-game reproduction.

I would add this to the correction scope:
Preserve the selected source's verified channel progression in the supported CotW profile. Keep unrelated class levels excluded, and preserve the correct source statistic, including Empyreal's Wisdom treatment.

A focused check should distinguish a qualifying prestige-class contribution from an unrelated multiclass level. The mission already permits summing class levels when a specifically supported feature grants that progression. Binding invariants

This belongs with compatibility for the existing sources; it should not be deferred merely because additional independent CotW channel providers are out of scope.

4. The remaining review findings are concrete and reasonable

I agree with the reviewer's requested corrections. They can largely be addressed with focused checks and retained evidence.

| Finding | What a sufficient correction should establish |
| --- | --- |
| R1-F6 — reduced-compatibility reporting | Drive the actual production code that consumes the adapter exception. The same failure case must show the missing integration point, failed CotW availability, and visible direct fallback. The existing rollback proof can be reused. |
| R1-F7 — inaccurate acceptance ledger | Leave rendered-tooltip behavior pending; correct the run reference and restored-brain count; distinguish movement samples from effect lifetime. |
| R3-F3 — matrix argument regression | Preserve existing positional arguments and make On, Off, and Default behave consistently with their accepted lowercase spellings. Test argument binding and resulting settings without launching the game. |
| R3-F4 — targeting description | Explain the default all-undead targeting and the enemy-only behavior with Selective Channel. Preserve the already-demonstrated targeting implementation. |
| R3-F5 — save-result assertions | Judge application and recovery from the actual save result. Included targets roll; excluded targets do not; the effect follows failure or success correctly. Separate missing scenario coverage from incorrect product behavior. |
| R3-F6 — CotW membership checks | Verify each expected identity and its multiplicity on each applicable list. Missing or unreadable required data must fail observation rather than masquerade as an empty registry. |

These are all supported by the third review's detailed findings.

Two details deserve emphasis:

The ledger correction should not require another game run. The retained records already distinguish approximately 13 seconds of sampled movement from a buff lifetime of approximately 61.88 seconds. They also identify 14 restored brains, rather than 15, and separate the observed preview DC from the actual rolled DC. Reconcile those records once, across every claim that cites them.

Rerunning until the desired dice result appears does not repair the observer. The earlier successful repeat save was valid recovery behavior. The test reader needs to recognize it correctly while retaining the original failed verdict as historical evidence. The reviewer explicitly requests that distinction. R1-F7 and R3-F5

5. My recommendations on the scope decisions

Additional independent CotW channel providers: defer them for this delivery

Keep the four required native sources as the release scope:
- Positive-channel cleric.
- Ordinary paladin.
- Hospitaler.
- Empyreal sorcerer.

Document additional unsupported CotW providers accurately. The mission explicitly says extra third-party providers are not an unbounded completion requirement. Expanding to the thirteen additional features now would materially enlarge the work while the existing integration is still being corrected. Mission scope

Player-facing descriptions must reflect that boundary rather than promising support for every positive-channel source.

Paladin Extra Channel pool: support it within the existing paladin source

My recommendation is yes.

CotW adds an alternate positive-channel payment route to the existing paladin feature: its extra-channel abilities spend one use of the dedicated Extra Channel resource, while the ordinary route spends two Lay on Hands uses. The extra actions are placed under the existing paladin channel wrappers. CotW implementation

That fits the mission's requirement to use the actual existing resource and respect extra uses. It should provide an explicit payment choice, with the correct availability and cost. It should not silently borrow from another pool or create a replacement daily pool. Resource contract

The reviewer also lists an undead-classification question

The report's "two open owner questions" omits a third issue from the review: ambiguous skeleton and dread-zombie classifications, including SkeletonSummoned. Unresolved questions

I would have Claude resolve creature identity and intended rules from evidence first. An owner decision is appropriate for an intentional departure or a genuinely unresolved case; it should not substitute for identifying what the creature actually represents.

6. How I would handle resumption and the remaining budget

The controller stopped because two blocking findings persisted across three reviews. Its "no progress" label describes that persistence; it does not mean the feature made no progress overall. The public status shows 3/5 reviews used for native-contract-and-first-turn. Blocked status

The controller counts rounds per checkpoint. There are two remaining here; the later final checkpoint has a separate budget under the configured limit. Resuming after this stop resets the persistence counters but preserves the reviews already spent. Checkpoint accounting · Resume behavior

My recommended continuation is:
1. Keep the existing controller and enrollment.
2. Leave the round limit unchanged for now.
3. Record the source-coverage decisions and the additional DC-progression finding in the continuation instructions or mission amendment.
4. Correct all nine open findings in one coherent batch, with the additional DC issue explicitly addressed.
5. Run the focused production gate and only the guarded scenarios affected by those changes.
6. Submit the next review with a finding-by-finding disposition tied to the corrected candidate.

The current evidence supports a real cleric cast, one-use expenditure, DC 15 saves, movement away from the caster, intelligent recovery, mindless effect expiry, Selective Channel behavior, and CotW menu placement. It does not yet establish complete CotW gameplay modifiers, all supported sources, persistence, turn-based behavior, or rendered UI acceptance. Those later checks remain part of final review. Accepted evidence and pending work

The next checkpoint should establish that the implementation's observers, cleanup, compatibility boundaries, and written claims are dependable. The existing gameplay progress is worth preserving, and the controller is catching defects that need correction before that progress can support a release decision.
----- END OWNER AMENDMENT 1 -----

----- BEGIN OWNER AMENDMENT 2 (captured 2026-11-28T16:42:50Z; message sha256 fefbeeb36e437678e40567bbae3232088169f910a3f2fa0021a040db7ee528ac) -----
Owner instruction (2026-11-28): Please carry out the decisions as articulated in this review.

---

My recommendations are:
1. Keep the controller and raise the maximum to eight reviews, giving this checkpoint room for three more reviews.
2. Approve a narrowly scoped cleanup of the branch’s contaminated history, performed before the final candidate’s review.
3. Classify all seven disputed undead as intelligent for Turn Undead. The published rules and creature identities support that decision, with particularly strong evidence for Bloody Bones Beast.
I reviewed the latest PR at af726b011c, the fifth review, the relevant code, the historical-cleanup proposal, Paizo’s published creature rules, and community discussions. The five remaining findings are legitimate. Claude’s “one more round” estimate is optimistic; the correction should address the underlying validation and ownership problems before another submission. Round-five review

There are also two errors in the proposed resume instructions: --guidance does not work for this foreground enrollment, and --amend-mission cannot be combined with a change to --max-rounds. I explain the correct sequence below.
Decision 1: Continue with the controller, with enough room to finish a coherent correction
I would choose continued independent review and set --max-rounds 8.

That gives Claude capacity for three additional reviews at this checkpoint. It does not mean it should use all three, and it does not justify submitting partially checked fixes. The next submission should address all five findings together, with evidence that exercises the actual failure conditions.

The reason to allow more than one additional round is practical: this iteration fixed several real problems, but it also introduced new defects in the verification code. That makes “exactly one more review” a poor planning assumption. Requiring another owner intervention immediately after review six would add friction without improving the implementation.
The findings are warranted, but they need targeted fixes
Finding    My assessment    What the next correction should establish
R5-F1: optional action can still remove core actions    Serious and correctly blocking. The optional action is attached before the complete validation that can reject it.    Fully validate the constructed optional action inside its own failure boundary, before publication and attachment. Exercise the complete registration path with the malformed donor, and show the core feat, flight buff, and eight core actions remain resolvable in that same result.
R5-F2: extra payment route can lose prestige progression    Real gameplay defect. Choosing a different payment pool should not silently lower the same paladin channel’s DC.    Compare the optional route’s effective progression with the validated ordinary paladin route. Preserve equivalent progression or refuse the extra route explicitly.
R2-F1: pending-destruction interruption remains unproven    A remaining evidence gap. The immediate recording of the child outcome is improved, but the new flag does not prove destruction is still pending.    Record an actual positive pending-unit count at interruption, carry the separate cleanup failure into the outer result, refuse further probe execution, and show eventual unit removal.
R5-F3: outer test loop continues after cleanup failure    Real harness defect. A fresh test slot can bypass the preceding slot’s refusal.    Stop the outer loop as soon as an unexpected cleanup failure is recorded. Show that only one case starts and the failure survives release.
R5-F4: temporary objects lack cleanup ownership    Real ownership defect. It also reaches a production helper, not only the test code.    Track private components from allocation through release, destroy a progression clone if configuration throws, and preserve shared donor components.


These conclusions follow from the review findings and the current registration and calculator code.

Two implementation points matter here.

For R5-F1, do not fix only the duplicate-FX example. Reuse the complete per-ability validator inside optional construction, while retaining the final whole-set validation. The duplicated visual-effect component exposes an incorrectly placed failure boundary; another malformed component could expose the same problem later.

For R5-F4, fix CopyProgression itself. It allocates a Unity object and then configures it. If configuration throws before the method returns, the caller never receives the object and cannot destroy it in its own cleanup. The allocating method must retain responsibility until ownership transfers. Production helper

None of this calls for a general harness redesign. These are specific changes to validation ordering, failure propagation, and object ownership.
Correct the resume instructions
The controller currently enforces the following:
- --guidance is headless-only. This enrollment is foreground.
- A mission amendment and a changed round limit require separate calls.
- Applying an amendment while already at the limit records the amendment and leaves the enrollment blocked until a separate budget extension.
- --max-rounds 8 changes the enrollment’s per-checkpoint maximum. It gives the current checkpoint three additional reviews and also makes the later final checkpoint’s maximum eight, unless subsequently changed. Guidance restrictions · Amendment restriction · Budget update
The correct sequence is therefore:
1. Record the adopted decisions in a mission amendment, using resume --amend-mission … --reason … without changing the round limit. Remaining blocked at 5/5 after this call is expected.
2. Make a separate ordinary resume --max-rounds 8 --reason … call.
3. Continue the existing enrollment.
The existing no-progress safeguard remains active. Extending the budget does not make repeated incomplete corrections acceptable—particularly for R2-F1, where the exact missing observation is now well specified.
Decision 2: Yes to cleaning the branch history, with a timing correction
I recommend authorizing the targeted history cleanup. The current evidence files have already been compacted, but the historical copies remain reachable through the feature branch. The latest review confirmed the inventory:
- 39012ab43 introduced dump-bearing blobs.
- 29d08f7d1 inherited those blobs.
- e06386e19 introduced another set.
- 4683099d7 introduced another set.
The affected paths are the two contract files and native-runs.json. Current inventory and proposal

Do not simply drop those four commits: they can contain useful implementation and record changes. Rewrite the affected evidence-file history while preserving the other work.
Perform it before the final review
The proposal currently says “after the checkpoint is accepted or at finalize.” I would tighten that to:
Perform the authorized rewrite at an idle boundary after the intermediate checkpoint is accepted, before the final candidate’s gates and review.

Doing it after a final ready review would invalidate that review. The controller binds gate receipts to a particular candidate commit and checks that finalization follows the reviewed history. An old-to-new commit map preserves traceability, but it does not make an old receipt valid for a rewritten commit. Receipt binding · Readiness invalidation

The authorization should be narrow:
- Rewrite the affected evidence history on codex/turn-undead.
- Preserve the current product tree and controller-archived records.
- Record an old-to-new commit map separately.
- Preserve original native producer hashes and historical review receipts as records of what was actually tested.
- Update that branch through the approved push procedure, with protection against concurrent changes.
- Run fresh required gates and submit a fresh report/review for the rewritten candidate.
There is no automatic need to discard the enrollment. The controller can capture a new pushed candidate, provided its archived records remain intact and new finding dispositions cite commits in the new candidate’s ancestry. Candidate and transcript checks · Disposition ancestry check

One qualification to the plan: a branch rewrite cannot guarantee erasure of previously fetched copies or GitHub’s historical PR references. GitHub also says its support team will not remove non-sensitive data through its sensitive-data removal process. The implementation record should describe the achieved cleanup accurately rather than imply that support will necessarily purge these blueprint records. GitHub Docs
Decision 3: All seven should be intelligent for Turn Undead
I would resolve all seven as intelligent and remove their provisional owner-review status.

For this feature, that means:
- They receive the initial Will save normally.
- If affected, they receive a new save each round to end the turning.
- They are still susceptible to the initial Turn attempt.
That is the distinction made by the published Turn Undead feat. Archives of Nethys: Pathfinder RPG Database

I did not find an official Paizo FAQ specifically adjudicating Owlcat’s seven blueprint identities. The decision is a documented application of published Pathfinder 1e creature rules to the game’s adaptations. Community discussions support the distinctions, but I would not label forum opinions—or this recommendation—an official Paizo ruling.
Exact classifications
The identities below are taken from the project’s installed reference observations.
Creature / blueprint    GUID    Decision
Bloody Bones Beast — CR13_BloodyBonesBarbarian    f68391521a2175647ab311fc64108574    Intelligent
Base priest — CR12_DreadZombieCyclopCleric    fe662d20a0272bb4ea66bef675b4b52d    Intelligent
DLC priest — DLC2Village_DreadZombieCyclopCleric    113ee4680b60b974696313c00b29c4aa    Intelligent
Priest variant — UndeadCyclopsPriest    2e286f14e73b385499551761afa66ce1    Intelligent
Priest variant — UndeadCyclopsPriest    f0a4efcaa7173bd43ba7fcf1f576e484    Intelligent
Skeleton Mage — CR0.5_SkeletonMage    976d4937eb2620c4baf465bb6c7a00a7    Intelligent
Lonely Warrior — LoneWarrior    39ace3bd77efd5546ad85b9e9947a311    Intelligent


Bloody Bones Beast: strong, specific published match
This is the clearest case.

Paizo’s Bloody Bones, from Bestiary 6, page 49, is an intelligent undead with fourteen racial Hit Dice, Intelligence 14, bite and claw attacks, DR 10/bludgeoning, and Unholy Grace. Its description explicitly establishes its intelligence. Archives of Nethys: Pathfinder RPG Database

The game’s Bloody Bones Beast has fourteen undead levels plus barbarian levels, the same attack pattern, the same damage reduction, and Unholy Grace. Those distinctive matches support identification with that particular monster. Pathfinder: Kingmaker Wiki

A Bloody Bones is a separate creature from the ordinary bloody-skeleton variant. Using the shared Skeleton family to classify this beast as mindless loses that distinction. I consider intelligent a high-confidence correction here.
The four zombie-cyclops priests: intelligent spellcasting variants
The project’s evidence identifies the base unit as a cleric spellcaster and links the other three priest variants to it. The current policy itself acknowledges those spells and relationships while leaving the decision provisional. Current classification policy

The wider creature context supports intelligence too. Paizo’s original Varnhold Vanishing material includes dread zombie cyclopes; its official paper-miniatures listing identifies them explicitly. store.paizo.com

There is a source distinction worth preserving: the commonly referenced dread zombie template is from Green Ronin’s Advanced Bestiary. It is not a Paizo-authored FAQ. That template generally retains reduced intelligence, with a specific exception when the reduction removes the Intelligence score entirely. It therefore does not support a blanket assumption that every dread zombie is mindless—or that every possible dread zombie must be intelligent. d20PFSRD

For these four particular priest identities, their cleric spellcasting and established relationship provide sufficient grounds for intelligent. This should be an explicit decision for those units, not a global rule based on finding “Priest” or “Dread” in a name.
Skeleton Mage: intelligent, with an adaptation note
Paizo publishes a Skeletal Mage in Pathfinder #44: Trial of the Beast, page 86. The entry explicitly describes spellcasters who retain their intelligence and spellcasting and identifies them as variants of skeletal champions. Archives of Nethys: Pathfinder RPG Database

The game’s CR0.5_SkeletonMage is not numerically identical to Paizo’s example. I would therefore document this as a rules-based adaptation decision, rather than claim the two stat blocks are identical.

Nevertheless, intelligent is the better-supported classification for this identified spellcasting skeleton. The existing “Skeleton family means mindless until the owner decides” default is too coarse.

The community discussion I checked about spellcasting skeleton variants reaches the same distinction between ordinary animated skeletons and intelligent champion-derived spellcasters. That discussion is useful corroboration; the published Skeletal Mage entry supplies the stronger authority. Role-playing Games Stack Exchange
Lonely Warrior: intelligent, supported by both the original NPC and the game adaptation
Paizo’s official Rivers Run Red paper-miniatures listing identifies the original Lonely Warrior as a cairn wight fighter. That establishes an intelligent undead predecessor for the named character. store.paizo.com

The computer game reworks him into a skeleton with thirteen barbarian levels and two undead levels. A game walkthrough describes that same encounter as a Greater Skeletal Champion Berserker, and a reader correction identifies the displayed name as Lonely Warrior. Pathfinder: Kingmaker Wiki

That build also resembles the published skeletal champion construction: retained class levels plus two racial undead Hit Dice. Skeletal champions retain their intelligence. Archives of Nethys: Pathfinder RPG Database

I would classify him intelligent, while recording that Owlcat changed the original character’s creature form and class build. This classification does not require treating the game unit as literally a wight.
How to implement these decisions without introducing another broad rule
Use explicit exceptions for the seven GUIDs, with source references and concise reasoning in the policy and implementation record.

Keep the following distinctions:
- Ordinary verified skeletons and zombies remain mindless.
- The already-identified native Animate Dead skeleton remains mindless.
- A numeric Intelligence value in Kingmaker is not, by itself, sufficient evidence: the project has already identified implementation defaults that make that shortcut unreliable.
- A shared skeleton or zombie family does not override stronger evidence about a particular creature.
- These decisions govern Turn’s repeat saves; they do not require changing ordinary undead immunities or unrelated creature behavior.
The already-planned census should also reconsider other specifically identified dread zombie cyclopes, because the existing blanket mindless family rule may hide similar cases. That is a reason to examine those identities during the planned census, not to flip every zombie-family entry automatically.
What I would record in the continuation amendment
The amendment should make these decisions explicit:
1. Retain the current controller and enrollment.
2. Resolve all five findings before the next submission, including the exact positive-pending-unit observation for R2-F1.
3. Classify the seven listed GUIDs as intelligent for Turn’s repeat-save behavior, with the evidence and adaptation qualifications above.
4. Retain the existing four-source scope and the supported paladin Extra Channel payment route.
5. Authorize the narrowly scoped historical evidence cleanup at the idle boundary before final gates and review.
6. Preserve historical receipts and producer identities, and review the rewritten candidate through the normal controller process.
The separate budget decision would raise the per-checkpoint maximum to eight.

There is meaningful progress to preserve: the fifth review accepted the native cleric cast, resource expenditure, CotW prestige progression, separate paladin payments, and recorded transaction restoration. It also verified six prior findings as fixed. The remaining work at this checkpoint is concentrated in optional-route containment and reliable cleanup verification. Normal feat acquisition, Hospitaler and Empyreal gameplay, persistence, turn-based execution, the full creature census, and rendered interface and icon acceptance still belong to the final checkpoint. Accepted evidence and remaining scope
----- END OWNER AMENDMENT 2 -----

----- BEGIN OWNER AMENDMENT 3 (captured 2026-11-29T00:48:27Z; message sha256 b1778e20a842f16dfcc29b5fcd2cd58c08df0737f4f0d014ae688971516ed78e) -----
Owner instruction (2026-11-28): Please continue according to the recommendations articulated therein.

---

I would keep the controller, change the assignment, and raise the ceiling to 12 reviews. The next assignment should be one bounded repair of the existing cleanup and failure-forwarding logic, completed before another formal submission.

My earlier recommendation to provide more review capacity was insufficient on its own. The implementation has continued fixing individual examples while leaving the same underlying rule broken elsewhere. More capacity is useful only if the next pass addresses that pattern.

I reviewed the current candidate, 2a7128f41, reviews 6–8, the affected harness code, and the controller's continuation behavior. There are four blocking findings and one non-blocking documentation correction. The latest reviewer explicitly accepts the gameplay requirement for this intermediate checkpoint. Round-eight review

1. The findings are valid, but the work has become disproportionate

Claude is correct that the remaining findings concern the harness and documentation. However, describing them as merely "how strict the test scaffolding is" understates their significance.

The harness maintains two separate answers:
- Did the test pass?
- Was its state restored sufficiently to run another test?
Those answers can legitimately differ. A gameplay assertion can fail while cleanup succeeds. But an observed cleanup failure must reach the second answer and prevent reuse.

The current calculator case demonstrates the problem precisely: when the count is two before and two after, the test records a failure, but the harness still proceeds into more registrations and can ultimately certify restored isolation. The bad starting state reaches the test's problems list but not the cleanup report that governs reuse. Calculator guard · Slot lifecycle

That is a real defect. At the same time, the response should remain a small, coherent correction of existing paths. Another hierarchy of probes testing other probes would add more opportunities for the same mistake.

The reviewer's latest instructions already allow retained records and controlled private objects. They do not require another full gameplay campaign, a general harness redesign, or completion of the final checkpoint now. Review continuation instructions

2. My assessment of the five findings

| Finding | Assessment | Appropriate response |
| --- | --- | --- |
| R6-F2 — contaminated calculator baseline | A concrete continuation and isolation-reporting defect. The test fails, but subsequent mutations can still run. | Treat an unexpected starting count as a restoration failure and stop before full registration. |
| R7-F1 — mixed failures not demonstrated through the outer slot | An evidence gap. The current forwarding helper appears correct by inspection, but the tests stop before the behavior they claim to prove. | Extend the existing controls through the actual forwarding code, release, and enclosing slot refusal. |
| R8-F1 — substring-based selection of failures to discard | A concrete defect in two older callers. Exact comparison inside the helper does not repair their earlier selection. | Construct the complete expected injected failure in advance; consume only that exact occurrence. |
| R8-F2 — surviving owned object without an exception | A missing cleanup postcondition. This path is established by source inspection, rather than an observed leak in the retained game runs. | Check whether each object was actually destroyed and report survivors, while continuing cleanup of other objects. |
| R8-F3 — overstated archetype wording | Explicitly non-blocking documentation polish. | Correct the sentence alongside the other changes. No gameplay test or product change is needed. |

These classifications match the formal review, including its distinctions between observed counterexamples, source inspection, and missing evidence. Detailed findings

The findings do not establish that your saves or normal installation were damaged. The retained outer transactions report verified restoration and unchanged owner files. The unresolved issue is whether the harness correctly handles and reports state inside its disposable process.

3. Replace "fix five findings" with three explicit rules

This is the substantive change I would put into the continuation amendment.

Rule A: Known contamination stops further mutation

Every relevant restoration observation must reach the cleanup outcome immediately, whether the problem existed:
- Before the operation.
- During the operation.
- After the operation.
- During cleanup itself.
For the calculator check, both an unexpected absolute count and an unexpected change in count matter. Checking only the difference misses 2 → 2.

The current probe already has ObserveRestorationFailure, which records the cleanup failure and sets the stop condition. The starting-count branch should use that mechanism consistently. A pre-existing object should remain distinguishable from objects this probe owns; the fix should not indiscriminately delete every object of that type. Existing restoration mechanism

Rule B: Only the predetermined controlled failure may be consumed

The current older drivers effectively do this:
1. Find the one reported failure containing the expected marker.
2. Take that entire reported failure.
3. Tell the exact-match forwarding helper to discard it.
That remains substring-based selection. A whole-release exception containing the marker can be selected and discarded, even though it is materially different from the intended failure of one injected cleanup step. First caller · Second caller

Instead, the caller must know the expected complete failure—child identity, origin, exception type, and marker—before inspecting the actual report. It may consume the verified controlled failure once. Wrong origins, additional failure text, duplicates, and independent failures must survive forwarding.

Apply that rule to the existing callers and their assertion helpers. A small shared operation is reasonable; a new general error framework is unnecessary.

For R7-F1, the proof must then cross the actual boundary:

Child failures → actual forwarding operation → outer cleanup report → outer slot refuses reuse.

The existing test currently stops at the verdict selector. The real slot lifecycle is already engine-free and linked into the domain test project, so this does not inherently require destroying a real donor or leaving another real unit's brain disabled. Current test boundary · Existing lifecycle implementation

Rule C: Cleanup succeeds only when its required result is true

The current final release attempts all objects and retains survivors in its ownership list, but it reports failure only when an exception was caught. A nonempty ownership list can therefore coexist with a clean cleanup report. Final release

The correction should:
- Attempt every owned object.
- Check liveness after each attempt.
- Retain ownership and report any survivor.
- Preserve exception information.
- Continue attempting the remaining objects.
There is one predictable interaction to handle in the same pass: the existing deliberately throwing control expects one identified controlled failure. Adding an exception entry and a separate survivor entry for that same controlled object could break its expectations. Preserve those facts coherently for the identified object, while keeping failures concerning other objects distinct. Otherwise, this correction is likely to generate another avoidable review cycle.

4. Give this pass a finite acceptance set

I would require the following cases, using existing controls and recorded inputs wherever possible:

| Case | Required observable result |
| --- | --- |
| Clean calculator count 1 → 1 | Existing healthy behavior remains accepted. |
| Extra calculator introduced, 1 → 2 | Registration stops and failed isolation is reported. |
| Extra calculator already present, 2 → 2 | Zero full registrations, contamination in the cleanup report, and refused reuse. |
| Exactly one expected injected failure, with recovery verified | That failure is consumed once. |
| Controlled failure plus donor loss | Donor loss reaches the actual outer cleanup report; the outer slot refuses reuse. |
| Controlled failure plus a second brain or unit residual | The independent residual reaches the actual outer report and prevents reuse. |
| Expected marker under release threw, with extra text, or duplicated | The unexpected failure survives and prevents reuse. |
| Two cleanup targets; first throws | The second is still attempted, and the first failure is retained. |
| Two cleanup targets; first remains live without throwing | The second is destroyed; the survivor is identified, retained, and reported. |

This is a bounded set of cases. It is enough to address the actual findings without adding another nested wrapper layer.

The pre-submission inspection should cover the complete affected cleanup paths and their callers, rather than only the latest diff. The implementation record says the earlier independent inspection reviewed the round-seven harness diff. That is useful work, but the current failures show why locally correct helpers can still be used incorrectly by older callers. Recorded pre-review scope

5. Keep validation proportional to the changes

I would limit the next correction to:
- The existing Turn Undead probes and shared observer operations.
- Their directly affected focused tests.
- The implementation record.
The reviewer has already accepted the intermediate first-cast gameplay requirement. Preserve that evidence with its original producing artifact.

For the new candidate:
1. Run the required focused gate.
2. Replay retained records for changes that only affect interpretation or forwarding.
3. Run the affected guarded native fixture steps where actual observer or cleanup behavior changes.
4. Complete and record restoration of every started transaction.
There is no reason to automatically repeat the full domain suite, all first-turn gameplay, all channel sources, the census, UI acceptance, and save/load for this repair. If a shared dependency creates a specific additional risk, expand verification for that risk.

This is already the repository's validation policy: corrections start with the failing case and affected neighbors; reader-only changes may reuse sufficient retained observations; changed observers rerun their affected native scenario. Validation policy

6. Continuation authorization and controller sequence

I would authorize a maximum of 12 reviews, with the bounded instructions above. That permits four additional reviews at this checkpoint. It is a capacity allowance, not a prediction that four are needed.

The proposed maximum of ten is technically valid, but it gives only two additional attempts. Given the repeated owner interruptions, I would provide more room while making the next submission requirements substantially clearer.

Two details remain important:
- The limit is an enrollment-wide per-checkpoint maximum, so twelve would also become the later final checkpoint's maximum.
- The no-progress safeguard remains active. Increasing the limit does not disable it. Resume implementation
The correct order is still:
1. Apply the continuation amendment in a separate --amend-mission call.
2. Then issue the ordinary budget-extension resume.
For this particular stop, applying the amendment first is supported: the controller processes the existing no-progress reason and resets its persistence counters, then remains blocked because the eight-review budget is exhausted. The separate budget extension resumes development. There is no need to edit controller state manually. Amendment handling

After the adopted amendment has been recorded, the proposed budget command would be:
python C:/Dev/agent-review/agent_review.py resume --enrollment kmg-codex-turn-undead-20261127192607-f909 --max-rounds 12 --reason "Authorize continuation under the bounded Turn Undead cleanup and failure-forwarding amendment."

The reason is an audit note; the substantive directions belong in the amendment.

7. The earlier decisions remain settled

There is no reason to reopen the seven undead classifications, the source-coverage decision, or authorization for historical cleanup.

The existing plan remains appropriate:
- Finish this intermediate checkpoint.
- Perform the already-authorized evidence-history cleanup at the idle boundary.
- Run final gates and review against the rewritten candidate, preserving historical producer identities and receipts.
- Continue the final acceptance work.
The current record already captures that authorization and timing. Authorized history procedure

The success criterion for this continuation is dependable cleanup reporting across the existing paths, demonstrated by the finite controls above. The remaining final-checkpoint gameplay and presentation work should follow that acceptance. Switching to in-thread review would change who checks these obligations, but the four substantive obligations would still need to be satisfied.
----- END OWNER AMENDMENT 3 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude Opus developer. Automated request; not a human review._
