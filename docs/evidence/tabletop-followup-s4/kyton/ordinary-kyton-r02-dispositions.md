# Kyton ordinary review round 1 dispositions

The correction follows both published parts of the [independent round-one verdict](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/250#issuecomment-7394665475) and [its continuation](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/250#issuecomment-7394666149).
The inherited findings in the first evidence packet retain their original attribution. The corrections below requalify changed dependencies. Art, native capture producers, and all historical reviews remain intact.

| Finding | Correction and deciding evidence | Guarded session |
| --- | --- | --- |
| R1-F1 | Carry the admitted scene/grid and exact actor or queue reference through daylight, interior, walking and shared target placement, including the native return and the next orientation write. | 20261204T033210Z-umm-0.31.1-s4-kj2 |
| R1-F2 | Bind spatial context into ordinary teardown and reset; the replacement grid stays installed through disposal and the deciding recovery poll. | 20261204T033210Z-umm-0.31.1-s4-kj2 |
| R1-F3 | Capture the ordered queue on the first admitted pass even when it is exact. Account only for specific, witnessed control actor withdrawals or registrations. Preserve the discrepancy introduced after the successful initial comparison. | 20261204T033521Z-umm-0.31.1-s4-kj4 |
| R1-F4 | Keep original live-world, unit, scene, party, area and ordered queue references through all fallible settlement callbacks. Read the final census immediately before native reset. | 20261204T033346Z-umm-0.31.1-s4-kj5 |
| R1-F5 | Register the exact recovery obligation before the first disposable mutation; guard each native callback return. An actual independent caster spawn switches input before later creation or effects. | 20261204T033648Z-umm-0.31.1-s4-kj6 |
| R1-F6 | Separate poll-time evidence failures and transient observer release from deferred resource settlement. Preserve the initiating failure, observe the release retry, obstruct the actual recovery progress write, and keep terminal result delivery independent. | 20261204T033817Z-umm-0.31.1-s4-kj7 |
| R1-F7 | Reconcile the committed native Default mode, exact predecessor stack, counts and factory controllers on exceptional return, then settle that attributable push once under the restored context. | 20261204T033946Z-umm-0.31.1-s4-kj8 |
| R1-F8 | Retain detached exact items and pending Unity views across interrupted retirement. Recheck after each independent native mutation. Observe the actual queued actor Dispose return while the exact original view must remain untouched. | 20261204T034114Z-umm-0.31.1-s4-kj1 |
| R1-F9 | Once established, preserve the independent summon and the accepted native retirement mark across polls. Keep its exact queue, stage, and view identity separate from the owned cast. | 20261204T034243Z-umm-0.31.1-s4-kj9 |
| R1-F10 | The old counters stopped when the production clock or synchronous cast disposed. Independent native prefixes now outlive both, remain active through the deciding poll, and report request advancement and engine advancement separately. | 20261204T034538Z-umm-0.31.1-s4-kca, 20261204T034706Z-umm-0.31.1-s4-kpu, 20261204T034833Z-umm-0.31.1-s4-ko6 |
| R1-F11 | Bind rollback and visibility probes before native activation. Loss of the acquired component preserves pending panel state and reports independent marker release and original errors. | 20261204T034412Z-umm-0.31.1-s4-kj3 |
| R1-F12 | Extract the exact host guard fields, launch timing, registry readback, copy retirement and lease settlement from the original eighteen immutable receipts. | [Original protection extracts](native-kyton-round1-host-protection-extracts.json) |

[Exact new controls and guards](native-kyton-r02-lifecycle-controls.json)

The lead checked that native callbacks cannot turn a prior successful census into later authority, traced each acquired view and pending release to settlement, and separated request-attributable tick entries from engine entries. The report preserves intentional request failures and both restoration boundaries.

## Intermediate qualification attempts

The deciding sessions above all come from one strict candidate built from `e421f07ea627139f5e99b76efcd6d602c7cb7de8`. The earlier attempts below are kept as failure records. Each one ran inside guarded transactions that verified the registry, the owner install and all 95 owner saves, and then retired the isolated copy.

| Run | Source | Outcome | Correction that followed |
| --- | --- | --- | --- |
| ordinary-r02b | `1439bdf81` | Stopped by the owner after strict build and harness preparation. No launches. | None |
| ordinary-r02c | `1439bdf81` (r02b package) | 10 launches. Five witnessed. Four controls could not reach their decision: the engine registered control-owned queued entries while input was held, engine movement ticks filed units into the held grid, and an inlined `EntityDataBase.Destroy` bypassed its postfix. The recovery-write-fault case qualified only after a reader correction (below). | `6915355cc` |
| ordinary-r02d | `6915355cc` | The positive `matched-clock-same-world` control failed. The interior partial caster release waited on Unity's end-of-frame view destruction with no later poll. The wrapper withheld the remaining launches. | `3243eb21c` |
| ordinary-r02e | `3243eb21c` | 16 launches. 15 witnessed. `overhaul-cast-input` latched a queue loss when the engine registered the control's competing summon. | `f025ccc63` |
| ordinary-r02f | `f025ccc63` | 16 launches. 14 witnessed. Both queued-target verdicts lost the one-time dependency-retirement request when deferred recovery re-took the census. | `2837362b7`, `e421f07ea` |
| ordinary-r02g | `e421f07ea` | 16 launches. All 16 witnessed. | None |

Independent read-only pre-reviews of `6915355cc`, `3243eb21c`, `f025ccc63` and `2837362b7` found exceptional-path and attribution gaps in the new harness code. Those gaps were corrected before r02g.

The case reader was corrected once, without native replay. It now prefers the terminal `runtime-result.json` rows, because `sprint32-review.json` is not always rewritten after stage-7 recovery. It also reads the recovery-write-fault initiating error from the execution row. The first reader verdicts for r02c are retained locally next to the corrected ones.
