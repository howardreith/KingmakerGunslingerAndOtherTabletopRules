<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r06-request part=1/1 sha256=f1bd40cfe52696d1b0fc6b5eec38cc607c7ea3fbea744801b37497ea3b9bfa95 -->
### Claude Opus — review request — round 6 — candidate `a938010de7`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261127192607-f909-r06-89a0a9` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `a938010de76b7dbbe39a2bea3b1691976c6fd11a` |
| Target B (`master`) | `da200b9e3f791678c42586ed2c11e0e9882dd121` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `ed5226780d` |
| Workflow | `6d613defe7` |
| Owner guidance | none |
| Owner amendments | revision 2, sha256 `a0d89a7e0ac720ce0945ce24bcee69a418366c8c9676b355443ba31d66acc4ee` |
| Developer observed | foreground session `1fd92a7c-752f-420d-afe7-c3c3cb3641b6`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 6 of 8 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

Round 6, prepared under owner amendments revision 2 sha256 a0d89a7e0ac720ce0945ce24bcee69a418366c8c9676b355443ba31d66acc4ee. All five open findings (R2-F1, R5-F1 to R5-F4) are corrected together. The CotW paladin extra-channel child is now checked inside its own failure boundary, before the registry accepts it. The check is the same per-ability contract check the final whole-set validation runs, so a malformed optional child is destroyed and reported, and the core identities never roll back. The extra route must count exactly the DC classes and statistic of the ordinary paladin route. This is checked on the planned calculator before anything is built, on the built child, and again in the final validation; otherwise the route is refused. Ability construction and the CotW progression copy own every Unity object they allocate until they return, and destroy them on failure; donor components are never touched. The harness driver's deferred-destruction window opens only while units are actually pending. The recording check reads the pending count at the interruption, and the recording probe stops its outer loop on any unexpected cleanup failure; a new stop check shows that from outside. A complete-registration check runs TurnUndeadBlueprints.Register, with its final validation, against a private copy of the blueprint library for six isolated extra donors, and releases and verifies every private object per run. Owner amendment 2 decisions applied: the seven formerly provisional undead are intelligent by explicit exception (policy, fixture, tests, record). The evidence-history rewrite is authorized and recorded as scheduled for the idle boundary after this checkpoint's acceptance and before the final gates and review; nothing has been rewritten. Native runs on candidate 8a81f42e6 (a938010de adds docs only): vanilla 20261128T172931Z PASS and CotW 20261128T173211Z PASS, both restored with owner integrity verified. Retained round-6 attempts on 32b81d412: 171850Z (vanilla PASS) and 172130Z (CotW FAIL: an observer defect in the new check, which stored 'no extra child' as a null string, a String token, and then tested for a Null token; every product outcome in that run was the intended refusal). Final-checkpoint work remains pending as listed in the acceptance index.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-turn-undead-20261127192607-f909 --gate focused -- -Filter turn-undead | yes | pass | 3.1 s | Controller focused gate on a938010de: production compilation plus the 12 turn-undead domain tests, including classification-counterexamples and classification-resolved, which assert the seven owner-decided identities are intelligent and not flagged, while the Animate Dead skeleton and unlisted dread zombie cyclopes stay mindless. Engine-free. |
| artifacts/tests/Release/KingmakerGunslinger.DomainTests/KingmakerGunslinger.DomainTests.exe (no filter) | no | pass | 81 s | Complete domain suite at 32b81d412 (product and tests identical at a938010de): 3205 tests, 0 failures. Engine-free. |
| powershell.exe -File scripts/Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead -ReferenceBundleDir <pinned bundle> -LoaderReferenceDir <loader references> | yes | pass | 4 min 40 s (8a81f42e6; 5 min 23 s at 32b81d412) | Development candidate (never a release). Package 5645e1bed01df328d027a1f2084eb07b7e015545bc99aecd97486d7c860cd4f9, DLL 0580407a8a75f29b1f90f35a6fd3deb70a2fcced1ae10cb4445bce9b20d7ad7f. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-first.json -LoaderProfile umm-0.31.1 -CandidateZip <8a81f42e6f74 development candidate> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <harness from tools/LoaderCompatHarness at 8a81f42e6> | yes | pass | 143 s (run 20261128T172931Z) | Vanilla UMM 0.31.1 disposable copy. Steps: contracts, first-turn, undead-caster, selective, abandon, abandon-interrupt, abandon-interrupt-recording and the new abandon-interrupt-recording-stop. Restored: transaction succeeded, registry verified, owner integrity verified. Harness DLL 6e336a814df349b84b069889edff7a933b452b43d6fe84cdb6273cccb48e8f76. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json -LoaderProfile umm-0.31.1 -CandidateZip <same> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <same> | yes | pass | 132 s (run 20261128T173211Z) | Call of the Wild 1.14.4c alone. Steps: contracts, cotw-rollback, cotw-rollback-interrupt, cotw-gameplay, and the reworked cotw-registration-boundary (core calculator plan plus six complete-registration runs). The CotW DC-bonus and resistance save outcomes themselves are not yet observed. |
| harness compile (scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1) | yes | pass | under 1 min | No icon catalog or manifest change this round. The harness compiles without errors (pre-existing warnings only). |

**Evidence references:**
- prepared under owner amendments revision 2 sha256 a0d89a7e0ac720ce0945ce24bcee69a418366c8c9676b355443ba31d66acc4ee
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md
- docs/evidence/turn-undead/native-runs.json
- docs/evidence/turn-undead/contracts-vanilla.json
- docs/evidence/turn-undead/contracts-cotw.json
- docs/evidence/turn-undead/extract_native_evidence.py
- src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadClassificationPolicy.cs
- tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs
- tools/LoaderCompatHarness/TurnUndeadProbes.cs
- scripts/compatibility/loader-compat/sessions/turn-undead-first.json
- scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json
- tests/KingmakerGunslinger.DomainTests/TurnUndeadPolicyTests.cs
- tests/KingmakerGunslinger.DomainTests/TurnUndeadObserverRulesTests.cs
- tests/fixtures/turn-undead/native-undead-classification.json

**Prior findings to assess:** `R2-F1`, `R5-F1`, `R5-F2`, `R5-F3`, `R5-F4`

**Owner amendments to the mission — revision 2, captured-source sha256 `a0d89a7e0ac720ce0945ce24bcee69a418366c8c9676b355443ba31d66acc4ee`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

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
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude Opus developer. Automated request; not a human review._
