# Review 7 | Require the spell's weapon command to succeed | 2026-12-20 EST

**F7 reproduced and corrected in the harness.** The previous harness returned
`complete` for a bound spell whose weapon command acted and ended with
`Interrupt`. The corrected harness returns `weapon-command-failed` and stops
the comparison. This is an offline result. No game was launched in this review.

The [last native run](REVIEW-6.md#native-evidence) remains an incomplete A.
The ordinary pistol dealt 7 physical damage, the command ended with Interrupt
and no spell was cast. B–D and both follow-ups remain unrun. The reported
Eldritch Scion stack still has no identified provider in this control.
The gameplay report stays open. Damage application is unchanged.

## Command identity and completion

I inspected the installed Kingmaker 2.1.7b assembly. `UnitUseAbility.OnAction`
creates a separate `UnitAttack`, calls `AddToQueueFirst` and returns Success
(015F–017D). `UnitCommands.AddToQueueOrRun` can call `Run` immediately
(0010) or enqueue the attack (0019). `UnitAttack.TriggerAttackRule` assigns
`LastAttackRule` at 0074 before dispatching it at 007F. `UnitCommand.Tick`
stores the action result and sets `IsActed` before raising the act event
(0175–0192). `OnEnded` raises the end event at 0074.

[SpellstrikeAttempt](../../tools/LoaderCompatHarness/SpellstrikeAttempt.cs)
keeps the issued command's snapshots separate from the archer's weapon
commands during spell trials. It groups callbacks by command reference and
saves the rule from the first observed action. A later action cannot replace
that rule or fill in a missing one. An end callback alone cannot supply it.

Once the existing queue, projectile, spell process, issued command and
cast checks pass, the harness requires **exactly one** first action matching
the first weapon roll's `RuleAttackWithWeapon` by reference. The command
must have acted, finished and succeeded, with a successful end callback.
Each entry in `weaponCommands` records the command ID, first and last
observed rule IDs and callback snapshots. `issuedCommand` and `commandEvents`
identify the initiating command. For A this remains the directly issued attack.

| Managed scenario | Result |
| --- | --- |
| Issued ability succeeds, matching attack ends Interrupt | `weapon-command-failed`. Stop even with a positive damage callback. |
| Ability and weapon succeed between polls | `complete`. Continue to the existing slot, roll, projectile and damage checks. |
| Full attack advances from the first rule to a later rule | The first association survives. Wait for the command's successful end. |
| Weapon succeeds, ability interrupted | `command-failed`. Stop. |
| No matching first action, wrong executor, unrelated or missing rule | `missing-weapon-command`. Remain incomplete within the existing bounded wait. |
| Matched command unfinished or missing its end callback | `weapon-command` or `missing-weapon-end`. Remain incomplete. |
| Two commands claim the same first rule | `ambiguous-weapon-command`. Stop. |

The [probe](../../tools/LoaderCompatHarness/SpellstrikeDeliveryProbe.cs)
still writes observations and checks slot changes before rejecting an
incomplete attempt. It cannot set `captureComplete` on a failed command.
A completed capture alone cannot establish physical damage or spell damage.

## Focused verification

The initial interrupted-command test ran against the retained [Review 6
harness](REVIEW-6.md#revised-harness-offline-only) using
`-HarnessDir artifacts/review6-a635bf3fc`. It failed as expected in 1.24 s, exit 1.
The bound cast and first roll matched. The test expected
`weapon-command-failed` and received `complete`. The expanded test also
injects a damage callback between action and end with a synthetic HP change
from 100 to 93. Both command results and the completed callback are retained.

The final build took 18.90 s with the same five unrelated warnings.
The [fixture suite](../../scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1)
passed 106/106 in 2.16 s. It retains 89 prior checks and replaces the
old bound-cast assertion with 17 checks. The suite uses managed engine
types and direct callbacks. It does not exercise live event dispatch, turn
scheduling, native damage calculation or command timing.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Build-LoaderCompatHarness.ps1 -SourceDir tools/LoaderCompatHarness -OutputDir artifacts/review7-a2dd3b179 -LoaderReferenceDir artifacts/references/loader
Copy-Item -LiteralPath tools/LoaderCompatHarness/Info.json -Destination artifacts/review7-a2dd3b179
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/compatibility/loader-compat/Test-SpellstrikeFixture.ps1 -HarnessDir artifacts/review7-a2dd3b179
```

| Artifact | Identity or SHA-256 |
| --- | --- |
| Local code commit | `e6b0b270a43a5cc682a327d26dc652c86319fa34` |
| GitHub code commit | `bed49827903c25882b86e90d7eadb759e87cedf5` |
| Shared tree | `a2dd3b1793c9573928525f348bee894f57deaa15` |
| Harness source tree | `81cbaeab21617dcd6a2de838e6518a27e6586439` |
| Two-file fixture diff against Review 6, nine-character Git abbreviations | `176ca4dd8a5cebf1ca26ca6959b6135d1bebc5b0c6696c65e9af038932423e93` |
| Kingmaker 2.1.7b Assembly-CSharp.dll | `3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb` |
| Call of the Wild 1.14.4c-2.1 | `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915` |
| Baseline harness DLL | `db4e5b31006721ebd569afc8781cce64a4ec77de3b1bf0c3e6807b5e38a165e0` |
| Initial failure log | `fc80f7c26dcbb831c3b5cb8c77f0dc63c8b6be04d997bca195d1d16ac5e6a312` |
| Corrected harness DLL | `3dc278cbc4d2cc22ad96aaa637f4a3934704233a586452bebf066fafd0702c7e` |
| Corrected harness MVID | `1c572818-e302-4e93-b4c7-579c0858c9bd` |
| fixture.log | `6309513ae37252a634a0ee8427e6f2fdee684dd69156701b5b281533fbb1daa8` |
| build.log | `54ef8cccda167ec7eefe6d9e410fa2684ff1349b9671960f06cf5c463de73901` |

## Next guarded session

The runtime lab was reserved for other controls during this correction.
Only the harness and fixture tests changed in code. The product, observer,
trace reader, session request and save admission are unchanged. No new
product build, package, product suite or live comparison ran.

When the lab is free, use the retained local code branch
`codex/firearm-spellstrike-213-r7-candidate` and verify its commit above.
Build a matching package using the [focused development command](REVIEW-5.md#commands-and-artifact-identities).
The harness and script are material inputs. Run the
[isolated session](REVIEW-5.md#resume-from-the-validated-producer) with the
new package and `-HarnessDir artifacts/review7-a2dd3b179` only after fresh
[Windows and Steam preflight](REVIEW-3.md#resume-from-a-normal-authorized-windows-session).
Retain all Cloud, save, isolation, lease and restoration checks. Confirm
the loaded identities and new capture ID. Verify every bystander release.

Start with A and inspect the action and end snapshots on the issued attack.
If it completes cleanly, follow the [trial plan](STATUS.md#resume-with-a-controlled-hit-and-retain-spell-combat-for-acceptance).
For B–D, match the first weapon action to the cast-bound roll and examine
both command results. In D require positive physical damage and matching
HP loss on the first spell-carrying shot and a separate Snowball event with
its own HP loss. Keep the later shots separate. If D alone fails, repeat C
with both toggles. If D works, check Scorching Ray projectile by projectile.
