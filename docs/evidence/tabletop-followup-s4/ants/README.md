# VIS-09 Giant ant stance

The current Worker, Soldier and Drone retain their existing model, materials, native Giant Spider rig and registered gameplay identities. In the selected low rear views, all three stand and move with the existing wide leg fan. Worker and Soldier have substantially the same visible support geometry despite their different body and mandibles. Drone is broader and uses the spare upper/lower fourth-chain drivers for its wings. Its fourth feet drive no visible geometry.

| Variant | Exact registered blueprint | Native standing | Native outbound walk |
| --- | --- | --- | --- |
| Worker | `9db94712f7b540679b8ff650dbaf746a` | [Worker standing](worker-standing.png) | [Worker walking](worker-walking.png) |
| Soldier | `ef2cd2abd3254cb2a90952253add918a` | [Soldier standing](soldier-standing.png) | [Soldier walking](soldier-walking.png) |
| Drone | `9387ef0ca1cd403a985893a85a6c7806` | [Drone standing](drone-standing.png) | [Drone walking](drone-walking.png) |

The left views are the launch baseline. The right views show the same asset bytes under the independently admitted support observer. These are 1:1 crops of the existing 637 × 402 native capture views and retain their original pose-frame and hashes. The baseline run on launch source `832fdac4a3128a7b926ed1222acade78030f5a97` passed 19 scoped assertions. It measured legs moving 5.51 m, 6.26 m and 4.69 m respectively for Worker, Soldier and Drone in that run. It verified the three registered actors, the per-variant original view and release of private view resources. All six mesh and albedo files agree byte for byte with launch, including the compiled observer candidate.

## Feet, floor and limits

The admitted working-save fixture ran each actual native move along the existing scoped visual-review route. For each of six original foot bindings, the observer separately retains a stable distal point and the lowest posed vertex in that fully weighted foot region. It measures the native standing-surface query at the selected world position. The lowest posed point gives a better local support estimate than the original distal pick. Neither measure is an engine footfall event. Floor material, occlusion and transient renderer state can affect what is measurable.

| Variant | Measured standing / outbound / return samples | Closest standing point above queried support | Return coverage |
| --- | --- | --- | --- |
| Worker | 1 / 17 / 12 | 0.128 m | Four moving samples lacked a visible original renderer. |
| Soldier | 1 / 17 / 11 | 0.128 m | Four moving samples lacked a visible original renderer. |
| Drone | 1 / 17 / 17 | 0.149 m | All selected moving samples had the original renderer. |

No measured frame put both sides within the analysis band of ±0.05 m. The Worker trace has one −0.255 m value at outbound sample 68, where the native ray hit a wall collider. It is retained as an ambiguous floor sample, so it cannot establish penetration or contact of the walk surface. Foot region heights and lateral offsets change with the baked gait. The selected evidence establishes that the wide foot trajectories exist while standing and moving, and leaves exact planted contact unresolved.

Further narrowing the visible support base while keeping native planted timing requires a controlled change to the driven foot trajectories and actual floor-contact evidence. The sprint retains the current three variants. If the owner elects to explore a narrower stance, a bounded option is a Worker-only pilot that adjusts the six ground-chain trajectories with a bind-compatible animation treatment, compares floor support through stance and swing and keeps Drone's spare wing drivers out of the experiment. A static tuck alone has no demonstrated contact preservation. This checkpoint changes only the guarded observation code and its records. Creature size, identities, targeting, reach, collision, speed and actual presentation assets stay as at launch.

## Native identity and failures

The final support observer used strict product source `fbaa1c10d592`, ZIP SHA-256 `05d57aac4f7558715f90caa15d6c22b2406b3739c2b9207b6bf397054406706b` and loaded DLL SHA-256 `cf0f33dbd7bfb37d5c36debb46498a2175621a03f075de4d64a1d22a075ba331`. Production compilation and all 23 selected domain tests passed for that strict build. The pinned complete model observer was loaded on the `owner-0.33.0` profile with supported Kingmaker 2.1.7b. The archived disposable baseline and working save hashes are `cc7cbb0d08581873ed0ad2a6ac8ebd16a95333b5665cd74dcd0c538e16119c07` and `b29c1ccb5dd0235cd8dddeee5e9d3c23a2d4357b426691a93f4d71ca574755b2` respectively.

The first telemetry request was refused before loading. The next probe aborted the Worker and Soldier return traces on its generic renderer assumption. The subsequent diagnostic preserved the native actions and recorded eight temporarily disabled early Soldier return samples while the actor remained alive and in state. That session remains FAIL with 21 passing assertions and one failing all-visible-frame telemetry assertion. The final session passed all 22 assertions, including bakes and floor data for measured visible samples on each actual leg. The different assertion deliberately does not imply continuous visibility or contact. Its full package producer, fixture, profile, loaded harness, individual source frame identities and selected raw trace digests are linked below.

The baseline used the existing shared disposable copy. Its guarded protected-owner files and registry checks are recorded. The final support session used an isolated copy. Its registry, owner installation and saves verified unchanged and the verified dedicated copy was removed. These are separate restoration scopes.

[Exact asset identities](export-identity.json) · [Baseline package admission](baseline-admission.json) · [Baseline session](baseline-session.json) · [Support package admission](support-admission.json) · [Support session](support-session.json) · [Measured feet and floor observations](native-support-measurements.json) · [Earlier probe failure records](prior-attempts.json) · [Earlier distal point data](earlier-distal-point-measurements.json) · [Final isolated-copy lifecycle](isolated-game-copy.json)
