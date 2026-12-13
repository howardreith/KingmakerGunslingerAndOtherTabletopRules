# Gun Chemist E1: native first proof

Session `gun-chemist-first-proof` (`scripts/compatibility/loader-compat/sessions/gun-chemist-first-proof.json`,
probe `tools/LoaderCompatHarness/GunChemistFirstProofProbe.cs`). Loader profile `owner-0.33.0`, the KMG-only
disposable game copy, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, two fresh game processes. Raw evidence stays in
the lab under `runtime-evidence/loader-compat/<session id>/`; it is not committed.

## Runs

| Session | Candidate | Package SHA-256 | Verdict | What it showed |
|---|---|---|---|---|
| 20261213T210911Z | c1 `a87f6791a` | `064a64f3…` | FAIL | The pool started at 0: the native resource grant restores before the max-amount handler subscribes. The armed intent fell back to an ordinary reload and switched off (proposed default 3). The probe's cross-set item move also left the hand empty. |
| 20261213T212239Z | c2 `56c6d5e75` | `44a0010a…` | FAIL | The pool started at 6 (fix confirmed). The carrier re-resolved the creator from `State.Units`, where a newly spawned unit is not yet registered, and threw. The transaction rolled back the load, ammunition and use and kept the intent armed. |
| 20261213T213224Z | c3 `e64eaad3f` | `da0dff6a…` | PASS, rejected on inspection | Persistence and one delivery were shown. However, the ordinary shot was interrupted by the combat start and never fired, so "ordinary first" passed vacuously. Inactive-set reads returned the empty hand. |
| 20261213T214426Z | c4 `4bb8feab1` | `74180821a6d7841c7c613e63fbe17072fbf10fec77694a3df508874817cdcd99` | **PASS** | Below. The DLL is `526dd258…`. Product source is the same as c3; only the probe changed. |

## c4 observations

Setup (process 1):
- The witness is a real level-1 Gun Chemist: native level-up with the archetype, spawned from the real
  default-character blueprint, Int 20.
- It has firearm proficiency and Gunsmithing, and no Throw Anything or Bomb. Class grit is false, yet it may fire.
- The pool reads 6.
- Two same-blueprint `KMG_EarlyPistol_Item` instances sit in weapon sets 0 and 1.
- Set-0 pistol: reloaded through the product reload transaction. Status Loaded, no attachment, 6 uses left.
- Set-1 pistol: Infuse Next Reload armed, then reloaded. Status Loaded with the attachment committed; 5 uses left
  and the intent switched off. Its record is
  `level=1;int=5;dice=1d6;dc=15;applied=43230;minimumEnd=43242;expiry=43260`, and the hidden enchantment's native
  EndTime is 43260.
- The weapon sets then switched 0→1→0. The layer stayed on the set-1 item and set 0 had none. The session saved.

Check (process 2, the written save):
- Exactly one Gun Chemist is loaded, with 5 uses. The set-1 pistol still carries the identical record; the set-0
  pistol is loaded with no layer.
- The ordinary pistol fired first. The first command was interrupted by the native combat start with the round still
  loaded, so it was retried. It discharged and dealt 35 weapon damage, with 0 ordnance deliveries and 0 live
  discharges. The infused pistol still carried its layer (22 s left).
- The infused pistol fired: 1 live discharge and 1 delivery, `1d6+5` rolled 3, 8 fire applied, one combat-log line.
  Afterwards it holds 0 rounds and no layer, and the wielder's round marker is present.

## Not covered by this session (deferred, see the record)

The reverse firing order, a transfer to another wielder, a partially elapsed or expired infusion, a withheld second
live shot in one round, and turn-based mode. The domain tests cover their decision logic; native coverage is
scheduled with the acceptance scenarios (GC04, GC07).
