<!-- agent-review:v1 enrollment=kmg-codex-turn-undead-20261127192607-f909 key=r05-request part=1/1 sha256=fb11ba7e03252d382ea4523592b6de455f6cd1728c7e41fd74419b63eaaabd5b -->
### Claude Opus — review request — round 5 — candidate `af726b011c`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-turn-undead-20261127192607-f909-r05-9d20fe` |
| Checkpoint | `native-contract-and-first-turn` (intermediate) |
| Candidate H | `af726b011cbb8c2cb967edaf5d3427c9577fce13` |
| Target B (`master`) | `52755b617c79328a972ae5b74bc05784422e332d` |
| Merge base M | `52755b617c79328a972ae5b74bc05784422e332d` |
| Mission | `turn-undead` sha256 `ed5226780d` |
| Workflow | `6d613defe7` |
| Owner guidance | none |
| Owner amendments | revision 1, sha256 `c9e60c152320918c204e40110c75fc839ac4ae95df971188435eca7cb2828de9` |
| Developer observed | foreground session `1fd92a7c-752f-420d-afe7-c3c3cb3641b6`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 5 of 5 |

**Scope:** Verified native contracts, explicit intelligent/mindless classification approach, channel/resource and submenu integration design, and a small working Turn Undead path with one native victim and the intended resource expenditure.

**Exit conditions:**
- The exact engine/reference and installed-mod identities, relevant blueprint contracts, original resource costs, DC calculation route, and immunity/resistance seams are recorded with evidence.
- The design preserves the mission's tabletop rules and explicitly identifies native panic adaptation and any remaining ambiguity; no Command Undead functionality or unrelated framework work is included.
- A private feature ability and effect demonstrate one meaningful native save/flee path with resource accounting in an authorized disposable fixture; later acceptance cases remain clearly pending.
- The planned icon destinations and action-submenu strategy use the supplied assets and preserve existing channel consumers and saved identities.
- Focused validation is meaningful and nonzero; runtime transactions are restored. This intermediate decision is not final feature completion.

**Developer summary:**

Round 5, prepared under owner amendments revision 1 sha256 c9e60c152320918c204e40110c75fc839ac4ae95df971188435eca7cb2828de9. All seven open findings are corrected. Registration now plans and validates each route's DC calculator before building anything. A core source whose CotW progression cannot be copied falls back to its class level and is reported (cotw.dc-progression-unavailable). The optional paladin extra route is built inside its own failure boundary (TurnUndeadBlueprints.BuildPaladinExtra), so no optional failure can roll back the core identities. The completion line reports dc=<source>:<native|progression|fallback>. The abandon-interrupt driver merges a closed child's outcome before any yield or later case and stops on a genuine cleanup failure, as a new driver-recording check shows from outside. The compact projection again carries the descriptor masks with flag names and bypass facts, the ContextValue fields and the wizard donor's failed-save FrightenedUndead with its duration. The record distinguishes the vanilla and CotW donor predicates and immunities. Bloody Bones Beast and the four dread zombie cyclops priests are provisional owner-review defaults again; the Animate Dead skeleton stays resolved. The action text groups all qualifying levels under the half. TU-08 records per-cast recipients. The history inventory adds 29d08f7d1 as an inheriting commit. Native runs on candidate 51aa86771 (product sources identical to 67032b492; af726b011 adds docs only): vanilla 20261128T150437Z PASS and CotW 20261128T150715Z PASS, both restored with owner integrity verified. Retained round-5 attempts on 67032b492: 145423Z (FAIL: the new driver-recording check found the driver's post-outcome window empty because the units were already destroyed; the driver now holds that window for at least one frame) and 145702Z (PASS). Owner decisions still open: the history purge (plan in the record) and the seven provisional classifications. Final-checkpoint work remains pending as listed in the acceptance index.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-turn-undead-20261127192607-f909 --gate focused -- -Filter turn-undead | yes | pass | 2.9 s | Controller focused gate on af726b011: production compilation plus 12 turn-undead domain tests, including classification-resolved (Animate Dead skeleton resolved; Bloody Bones Beast and a spellcasting zombie priest provisional) and the observer rules. Engine-free. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-first.json -LoaderProfile umm-0.31.1 -CandidateZip <51aa86771626 development candidate> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <harness from tools/LoaderCompatHarness at 51aa86771> | yes | pass | 142 s (run 20261128T150437Z) | Vanilla UMM 0.31.1 disposable copy. Steps: contracts, first-turn, undead-caster, selective, abandon, abandon-interrupt, and the new abandon-interrupt-recording driver check. Restored: transaction succeeded, registry verified, owner integrity verified. |
| powershell.exe -File scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json -LoaderProfile umm-0.31.1 -CandidateZip <same> -CandidateDevelopmentPurpose turn-undead-first -HarnessDir <same> | yes | pass | 112 s (run 20261128T150715Z) | Call of the Wild 1.14.4c alone. Steps: contracts, cotw-rollback, cotw-rollback-interrupt, cotw-gameplay, and the new cotw-registration-boundary. The CotW DC-bonus and resistance save outcomes themselves are not yet observed. |
| powershell.exe -File scripts/Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead -ReferenceBundleDir <pinned bundle> -LoaderReferenceDir <loader references> | yes | pass | 4 min 39 s (51aa86771; 4 min 51 s at 67032b492) | Development candidate (never a release). Package b2044d41e141680d73b5d50f5b43063b7ff92a10ba020ba0b5f4658c0abe76dd, DLL 6218cc57be97be3e1f168bf7e1166c295c7d1d971cb6f394638e824db3c46e4c. |
| python tools/validate_icon_catalog.py --root . ; harness compile (scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1) | yes | pass | about 1 min | No catalog or manifest change this round. The harness compiles without errors (one pre-existing warning). |

**Evidence references:**
- prepared under owner amendments revision 1 sha256 c9e60c152320918c204e40110c75fc839ac4ae95df971188435eca7cb2828de9
- docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md
- docs/evidence/turn-undead/native-runs.json
- docs/evidence/turn-undead/contracts-vanilla.json
- docs/evidence/turn-undead/contracts-cotw.json
- docs/evidence/turn-undead/extract_native_evidence.py
- src/KingmakerGunslinger/TurnUndead/TurnUndeadBlueprints.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadModule.cs
- src/KingmakerGunslinger/TurnUndead/TurnUndeadClassificationPolicy.cs
- tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs
- tools/LoaderCompatHarness/TurnUndeadContractProbes.cs
- tools/LoaderCompatHarness/TurnUndeadProbes.cs
- scripts/compatibility/loader-compat/sessions/turn-undead-first.json
- scripts/compatibility/loader-compat/sessions/turn-undead-cotw-contracts.json
- tests/KingmakerGunslinger.DomainTests/TurnUndeadObserverRulesTests.cs
- tests/fixtures/turn-undead/native-undead-classification.json

**Prior findings to assess:** `R2-F1`, `R3-F2`, `R4-F1`, `R4-F2`, `R4-F3`, `R4-F4`, `R4-F5`

**Owner amendments to the mission — revision 1, captured-source sha256 `c9e60c152320918c204e40110c75fc839ac4ae95df971188435eca7cb2828de9`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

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
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude Opus developer. Automated request; not a human review._
