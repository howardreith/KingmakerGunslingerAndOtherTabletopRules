# VIS-09 Giant ant stance

Worker, Soldier and Drone retain the launch models, materials, native Giant Spider rig and registered gameplay identities. Each native view still shows a wide outward leg fan. Worker and Soldier have substantially the same six-foot geometry. Drone is larger and uses the spare fourth upper and lower leg chains for its wings. The fourth foot drivers own no visible geometry.

| Variant | Registered blueprint | Standing, rear-low | Walking, outbound tracking |
| --- | --- | --- | --- |
| Worker | `9db94712f7b540679b8ff650dbaf746a` | [Standing comparison](measured-worker-standing.png) | [Walking comparison](measured-worker-walking.png) |
| Soldier | `ef2cd2abd3254cb2a90952253add918a` | [Standing comparison](measured-soldier-standing.png) | [Walking comparison](measured-soldier-walking.png) |
| Drone | `9387ef0ca1cd403a985893a85a6c7806` | [Standing comparison](measured-drone-standing.png) | [Walking comparison](measured-drone-walking.png) |

The left views are the launch capture and the right views are the latest admitted measurement run, on the same asset bytes. Each comparison is a 1:1 crop from the original 640 × 400 native capture. The sidecars bind each source and crop. The standing camera stays low at the rear. The walking camera tracks the outbound move. The launch session on `832fdac4a3128a7b926ed1222acade78030f5a97` passed 19 scoped assertions and recorded actual movement of 5.51, 6.26 and 4.69 m respectively. Both the launch and measured runs verify the exact actor and existing published renderer, native movement and private-view release. [Exact asset identities](export-identity.json) · [Launch package admission](baseline-admission.json) · [Launch session](baseline-session.json)

## Observed feet and narrower-stance constraint

Live bone-world and native bind-pose matrices supply the corrected positions of both the stable distal vertex and the lowest posed point in each original foot region. Repeated full bakes first established the scale error in the previous converter. Applying the renderer transform with scale moved some points by 0.33–0.38 m on these scaled variants. The bake matched weighted geometry when only rotation and translation were applied. The selected final run separately confirmed the match at rest and during both actual move legs for each variant, with sub-4-micrometer differences. It then evaluated the same weighted geometry directly for every measured frame. The median callback took 0.29–0.33 ms across the move legs. The median native frame interval remained about 0.17–0.18 s, so the long interval persisted with the faster observer.

At each point the trace records the directly hit native standing-mask surface, collider and normal. A point qualifies against the same nearby upward-facing surface hit under the actor. Other hits and hidden original renderers remain unknown. The retained Worker frame 68 hit the top of an adjacent wall collider 0.526 m above the walk surface. An upward normal alone would have admitted it. [Earlier wall hit](earlier-worker-wall-hit.json) · [Historical scale and cadence diagnosis](r05-native-scale-and-timing.json)

| Variant | Visible standing sole clearance | Driven foot-joint clearance at rest | Closest measured moving sole | Original renderer while moving, out / back |
| --- | ---: | ---: | ---: | --- |
| Worker | 0.177–0.254 m | 0.291–0.364 m | 0.175 m | 69/71 and 47/65 |
| Soldier | 0.177–0.254 m | 0.291–0.364 m | 0.175 m | 68/71 and 48/68 |
| Drone | 0.192–0.275 m | 0.315–0.394 m | 0.189 m | 71/71 and 71/71 |

There were no qualified soles within ±0.05 m in the measured standing or moving samples. The 22 passing native assertions cover route, rendering and telemetry completeness. The separate analysis below measures intended motion phases without requiring contact to recognize a phase. [Variant and phase summaries](current-support-summary.json) · [Phase-resolved measurements](current-skin-and-floor.json) · [Floor analysis procedure](analyze-stance.py)

The [gait analysis](analyze-native-gait.py) compares the native driven foot joint and the stable visible tarsus against root advancement on consecutive observed Unity frames. Both points must show slowed advancement for a stance-intent sample or accelerated advancement for swing intent. At least two feet per authored tripod must support opposing roles. The two tripods alternate on every observed walk leg. Hidden, transitional, and out-of-range samples remain unclassified. The roles are kinematic inferences from the recorded motion. Physical support is checked separately against the directly measured native ground under the visible sole.

| Variant | Opposing tripod intervals, out / back | Measured stance-intent sole intervals, out / back | Sole clearance in those intervals | Narrowed ground poses | Minimum shortfall to measured floor plane |
| --- | ---: | ---: | ---: | ---: | ---: |
| Worker | 21 / 25 | 43 / 65 | 0.200–0.344 m | 108 | 0.193–0.336 m |
| Soldier | 22 / 21 | 48 / 49 | 0.199–0.347 m | 96 | 0.184–0.332 m |
| Drone | 45 / 49 | 112 / 128 | 0.216–0.371 m | 240 | 0.201–0.363 m |

No analyzed stance-intent interval showed measured sole contact. Native time between samples and hidden renderers leave intervening contact and exact native footfall timing unknown. The [interval record](current-native-gait.json) preserves those limits, the classified frames and the measured clearance. An interval is counted per measured foot. The Soldier has one stance-intent interval whose narrowed target lacks qualified ground and is excluded from the pose calculation.

The older 10% tuck changes lateral sole position by 0.060–0.119 m for standing Worker and Soldier and 0.065–0.128 m for standing Drone. Its separate distance measure is the lower-leg-parent-to-sole distance. The current counterfactual instead queries the actual ground beneath the narrowed position and uses the observed driven terminal foot joint and visible sole. In every qualified pose, the shortest distance from the fixed joint to the measured local ground plane exceeds the existing joint-to-sole length by the amount above. A length-preserving rotation about that joint cannot reach that plane in those observed poses. This bounds the lateral tuck with the existing trajectories. Retargeting a moving joint or changing deformation would require a separate pilot.

The disposition is to retain all three variants. A bounded later option is a Worker-only pilot that retargets the existing six ground-chain trajectories to measured native floor during real stance and swing, with an explicit shortened-width choice. Its acceptance would require captured planted intervals and continuity of the visible feet before extending the treatment to Soldier or the winged Drone. No released geometry, weights, animations, speed, reach, collision, targeting or creature identities change in this draft.

## Native identity and restoration

The final R06 session `20261201T111509Z-owner-0.33.0-tabletop-s4-ant-foot-support-r06` used strict producer `859fc2bd106fddd3b4b7663493b6da1e9f0e5be3` and passed all 22 native assertions in 184 seconds. Its strict build compiled production and passed all 23 selected domain tests. The guard admitted ZIP `b4e5de2aa3d0cbfce55507f1120356ea2fbea216b32662ec910fde433448a1c5` and DLL `9f4ff492194c9d3540cdf9e33e41e98d444ca44f645e88f0a3b05dcbbca32ad6`. The full model harness used for attribution is `b4677b22eb07a2d26484b1b75ab691d96f416ef7a7701430f41ac87bbacedbd0`. The compiler record lists the 15 exact reference digests. The native runtime used Kingmaker 2.1.7b with the admitted `owner-0.33.0` profile and its identified providers. Both staged saves are tied to the exact session and match the archived fixture hashes. The final registry, owner installation and saves verified unchanged, and the fresh dedicated disposable copy was removed.

The first extra telemetry request was refused before loading. One probe stopped on the generic renderer assumption. The subsequent diagnostic preserved eight temporarily disabled early Soldier return samples and remains FAIL. The R04 observation telemetry passed with its earlier incorrect world conversion. R05 verified rotation-only scale attribution and still had slow native cadence. Its two staging-file hashes were compared with the exact archived fixture files and are included below. Earlier camera pairs and corrected measurements retain their own session and hashes. The launch used an existing disposable copy and verified protected host files and registry. Exact fresh-copy removal applies to the subsequent isolated transactions.

[Current strict admission](current-strict-admission.json) · [Current native session](current-support-session.json) · [Current isolated copy](current-isolated-copy.json) · [Exact prior staged fixtures](earlier-staged-fixtures.json) · [Complete harness compiler provenance](model-harness-compiler.json) · [Earlier failure records](prior-attempts.json) · [Earlier support measurement](native-support-measurements.json) · [R05 isolated copy](r05-isolated-copy.json)
