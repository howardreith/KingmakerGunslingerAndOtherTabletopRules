# VIS-09 Bearded Devil glaive

The launch body carries the native glaive blueprint `804dc1aecc9f43b9bcad0c48547c8b28` and mesh `WP_GlaiveBandits` under the right palm of the native donor. The launch walk on the selected first-area trail showed the blade entering the ground. The authored body mesh and albedo retain SHA-256 `22b4482f197f2d550cf583878ac8ad3072d74ff0baf1f1f899cf2f3a2e4b9b75` and `fd61649a0caf17e9ccd8d66e55092d2c1d98df88509295de98958c5b78d4c888`.

The provisional change raises only the visible glaive clone during active native walking. It rotates about the same held palm pivot, using measured native mesh ends. The equipped weapon, body, rig, grip outside movement, reach, collision and targeting remain the existing contract. The owner choice is whether the raised walking carry reads naturally.

## Matched native walk and attack

[Walking pair](matched-native-walk.png) · [Second strike at the native rule frame](matched-native-strike.png)

Both sides use the same strict candidate, save-free first-area fixture `ead426a6c23d39548a670ee515d77df4`, native camera, trail direction, 6 m destination and registered actor. The native-grip control suppresses only the new lift on the selected actor. Its floor and attack observers remain active. The walk pair uses the first actual native update past 1 m, with viewport (0.5, 0.5), matching direction and near-matched stride. Native view luminance was 61.3 and 63.1. The attack pair uses the second `Attack_01_3` rule frame on the same attack lane. Its view luminance was 65.8 and 68.5. Four fixed trail patches differ between the strike images by 2.0–13.5 levels on the 8-bit scale. Both pairs retain unaltered source pixels at 1:1. [Walk source hashes](matched-native-walk.png.json) · [Attack source hashes](matched-native-strike.png.json) · [Trail comparison](matched-lighting.json)

| Observed result | Native grip control | Corrected carry |
| --- | ---: | ---: |
| Moving frames with local floor under both weapon ends | 65 | 64 |
| Lowest signed clearance relative to the actual colliders queried under the two weapon ends | −0.43257 m | +0.00133 m |
| Minimum clearance at the walking image's last model refresh | −0.15982 m | +0.04087 m |
| Actual move / peak native speed | 5.821 m / 4.064 m/s | 5.749 m / 4.064 m/s |
| Native registered glaive / separate claw set | 10 ft / 5 ft reach | 10 ft / 5 ft reach |
| Glaive attack events and rolls | 2 events, 2 hits | 2 events, 1 hit |
| Claw attack events and rolls | 2 events, 2 hits | 2 events, 1 hit |

The two reach values are weapon properties. Owner/target centre separation at the glaive rule was 3.838 m in both runs, at the 8 ft beyond-bodies trial placement. The 5 ft claw set used its separate 3 ft beyond-bodies trial and hid the glaive model. The walking lift was inactive at each glaive strike. Geometry qualification requires the same owner, target, native attack command, equipped-item reference and rendered-model reference, with an active visible model and zero walking pitch. A callback or that strike's first presentation update may qualify. The corrected first strike is the discriminating positive case. Its rule gap was 2.165 m and refused, and its same-strike visible first update measured 0.429 m and qualified. The threshold was the unchanged 0.50 m target radius plus 0.65 m. The second callback shown above qualified at 0.344 m and 0.377 m. The drawn contact and stochastic hit rolls are separate observations. [Floor and same-strike records](current-native-observations.json)

The walking floor values use the registered vertical ground query at each actual end's world X/Z, retaining both coordinates, the hit collider and the signed clearance. The walk screenshots reference the model refresh directly preceding the camera read. The sampled trail observations establish both-end clearance in that run. Other terrain and intermediate blade points remain outside that measurement.

## Provenance and retained failures

Both single-parameter launches used independent child producer `ac78199b176ee18369ab6b89e5b8a3b48bbbe37b` and supported Kingmaker 2.1.7b, with UMM 0.31.1. Its strict build compiled production and passed all 23 selected domain tests. The session `20261201T103231Z-umm-0.31.1-tabletop-s4-infernal-floor` passed 19 native assertions in each launch, in 111 and 107 seconds. Its guard verified registry, owner installation and owner saves, and the dedicated disposable copy was removed. The complete model harness compiler reproduction used 15 exact inputs and matches its loaded DLL in both launches. [Strict admission](current-strict-admission.json) · [Harness compilation](model-harness-compiler.json) · [Verified copy cleanup](current-copy-cleanup.json)

The earlier 35-degree attempt still let the lower end fall 0.136 m below the actor plane. The later shared two-body phase passed 33 assertions on its own package. Its 68 moving measurements were relative to the actor plane. The current paired comparison measures actual floor at both weapon ends. The first two attempts to run that comparison reached different admission boundaries and retain their FAIL results, exact sources and cleanup records. [Admission diagnosis and retained refusals](admission-diagnosis.md) · [Refused copy lifecycles](attempt-copy-lifecycles.json)

[Earlier shared native rows](native-carry-and-contact.json) · [Earlier camera comparisons](walking.png) · [Earlier strike comparison](strike.png) · [Launch observation](baseline-session.json) · [Earlier candidate observation](candidate-session.json) · [Launch admission](baseline-admission.json) · [Earlier candidate admission](candidate-admission.json) · [Original model export identities](export-identity.json) · [Earlier isolated-copy lifecycle](model-copy-lifecycle.json)
