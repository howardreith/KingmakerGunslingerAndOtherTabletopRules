<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r08-request part=1/1 sha256=05cf13a95d875ad19e3f7e346cfa1828bee47760515848090a0719eab7271f20 -->
### Codex — review request — round 8 — candidate `3576d480bb`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-20261217221020-1171-r08-eb43a2` |
| Checkpoint | `final` (final) |
| Candidate H | `3576d480bba40f77c93b107b7615c408b4268b91` |
| Target B (`master`) | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Merge base M | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Mission | `black-tentacles` sha256 `dff397d3f3` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground Codex thread `01a293f2-9f3a-7c01-bda4-532e9d90c482`, CLI 0.179.0, models ['gpt-6.3-astra'], effort ['xhigh'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 5 |

**Scope:** The complete mission (Phases 0-4) and the Section 12 handoff on one coherent draft-PR candidate.

**Exit conditions:**
- BT01-BT36 are each marked passed, failed, blocked or not run in planning/BLACK-TENTACLES-ACCEPTANCE.md, with evidence appropriate to each claim; required failures are not hidden among optional deferrals.
- Native evidence supports ordinary spell access, both combat modes with pause, the paid Break Free escape, persistence across save/load, overlap, dismissal, cleanup and restoration claims.
- Candidate-bound in-game motion and image samples are available for the owner's visual review (BT33-BT35); a static screenshot alone is insufficient.
- Focused test/native results record scope, commands, durations and limits; evidence is tied to source and binary identity.
- The handoff states separately whether the feature is mechanically complete and ready for visual review; it never claims release.

**Developer summary:**

I reviewed the seven remaining corrections against the mission and the prior verdict, including the firearm authorization and discharge paths, reachable spell grants, caster context and actual rule hooks, command settlement, overlapping clocks and save routes. I independently audited all 17 bt-fix-8 attempts, their manifests, loaded identities and restoration. The 13 passing sessions cover 64 launches on daeca8a7bf82. Production last changed at dbb3eda97. I replaced a source-text scan with an expiry regression, corrected stale counts and scope claims, paired the caster rule events, checked saved stacks and regenerated and inspected nine silent films and ten stills. No new game run or replacement package. All 36 rows are supported within the stated limits. Flight used a stand-in and Mounted Combat was not installed. The plain Dragon’s Breath cartridge does not directly test an infusion pool. Owner visual and sound judgments and any release are separate.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-black-tentacles-20261217221020-1171 --gate focused -- -Filter black-tentacles | yes | pass | 35.7 s | Compiled production on 3576d480bba40f77c93b107b7615c408b4268b91 and ran 17 selected tests including the new expiry control. Receipt focused#ab7802940e. Broader release qualification deferred. |
| KMG_TEST_FILTER=black-tentacles.overlap powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/test-domain.ps1 -SkipRepositoryValidation | no | pass | 4.03 s | Three passing overlap tests on the submitted sources. Domain only. |
| KingmakerGunslinger.DomainTests.exe in eight overlapping KMG_TEST_FILTER groups | no | fail | 143.5 s | Earlier dbb3eda97 sources. Summed runner times. 3478 distinct passes, symbolic link not applicable and loader.production-dll-references-pinned-loader failed for lack of bound DLL. Retained separately from the exact DLL check below. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-8 -DevelopmentTestFilter "black-tentacles;loader.production-dll" -ReferenceBundleDir <private references> -LoaderReferenceDir <pinned loader> | no | pass | 477 s | Inherited frozen daeca8a7bf82 package. Seventeen selected checks passed on the first run including a static scan, then the deferred pinned-loader case passed against the exact DLL. No release build. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-corrections.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | fail | 698 s | 20261219T075156Z Cartridge catalog type lookup failed before the attempt. Restored. Observer corrected before retry. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-choices.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | fail | 524 s | 20261219T081501Z Foreign area was missing from the lookup, so the control cast created no field. Restored. Observer corrected before retry. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-persistence.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | fail | 986 s | 20261219T082344Z Nonparty wizard belt binding changed on reload. Eight failed observations and three downstream loads blocked. Restored. Observer corrected before retry. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-corrections.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | fail | 760 s | 20261219T084027Z The observer counted a wizard hit against the gunner’s cone and read the hold too early. Restored. Observer corrected before retry. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-boundaries.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 686 s | 20261219T080334Z-umm-0.31.1-black-tentacles-boundaries, 4 launches, harness daeca8a7b. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-choices.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 499 s | 20261219T085307Z-umm-0.31.1-black-tentacles-choices, 3 launches, harness 4e8b87193. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-persistence.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 1552 s | 20261219T090128Z-umm-0.31.1-black-tentacles-persistence, 14 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-corrections.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 734 s | 20261219T112741Z-umm-0.31.1-black-tentacles-corrections, 5 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-first-proof.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 206 s | 20261219T113954Z-umm-0.31.1-black-tentacles-first-proof, 1 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-combat.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 867 s | 20261219T114321Z-umm-0.31.1-black-tentacles-combat, 6 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-fields.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 545 s | 20261219T115748Z-umm-0.31.1-black-tentacles-fields, 4 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-cotw.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 818 s | 20261219T120653Z-umm-0.31.1-black-tentacles-cotw, 5 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-play.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 592 s | 20261219T122031Z-umm-0.31.1-black-tentacles-play, 4 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-owner-stack.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 559 s | 20261219T123023Z-umm-0.31.1-black-tentacles-owner-stack, 4 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-market.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 693 s | 20261219T123942Z-umm-0.31.1-black-tentacles-market, 9 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-interrupted.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 374 s | 20261219T125115Z-umm-0.31.1-black-tentacles-interrupted, 4 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -SessionFile scripts/compatibility/loader-compat/sessions/black-tentacles-mode-end.json -LoaderProfile umm-0.31.1 -CandidateZip <package> -CandidateDevelopmentPurpose bt-fix-8 -HarnessDir <harness> | no | pass | 142 s | 20261219T125729Z-umm-0.31.1-black-tentacles-mode-end, 1 launches, harness 18a94c16d. Timed child exit 0. Manifest, loaded bytes, observations, registry readback, installation, 95 saves and completed lease verified. Fixture limits in acceptance. |

**Evidence references:**
- prepared by the developer assigned by foreground transfer e3cc71f48e4047cbb05c01e3fa703150
- focused#ab7802940e
- gate-focused-3576d480bba4-d88e49a1250-aab7802940e-20261220T151615611532Z.json
- planning/BLACK-TENTACLES-ACCEPTANCE.md
- planning/BLACK-TENTACLES-DECISIONS.md
- docs/BLACK-TENTACLES.md
- bt-fix-8/daeca8a7bf82 receipt 2856e54283b62f06e664d70ec64ab0bc09755df116f1de2a4cbfd2ff99b9071d
- ZIP 9c8cabf02f0b502391ce11cba206c0a70c8ea6bf66a0e0d306e05abd259df4d1
- DLL e1b5cd1157c76ab1e647690a13b40baf3cdb1170d8152342e2ff883b1442432a MVID 275aac9f-e286-49fb-922e-6dea46510a82
- private reference list SHA-256 9f2bcd6fcb029d23b0b35a22bcf691993088acbc36b6f4b6f9404543832ccbc4
- docs/evidence/black-tentacles/restoration.json
- docs/evidence/black-tentacles/first-proof.json
- docs/evidence/black-tentacles/choices.json
- docs/evidence/black-tentacles/persistence.json
- docs/evidence/black-tentacles/corrections.json
- docs/evidence/black-tentacles/boundaries.json
- docs/evidence/black-tentacles/market.json
- docs/evidence/black-tentacles/stills.jpg
- docs/evidence/black-tentacles/first-proof.webm
- docs/evidence/black-tentacles/crowd.webm
- docs/evidence/black-tentacles/dismiss-one-spot.webm
- docs/evidence/black-tentacles/dismiss-spell.webm

**Prior findings to assess:** `R6-F1`, `R6-F10`, `R6-F12`, `R6-F13`, `R6-F15`, `R6-F4`, `R6-F8`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex developer. Automated request; not a human review._
