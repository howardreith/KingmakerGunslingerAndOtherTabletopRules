# VIS-09 Bearded Devil glaive

The launch body carries the native glaive blueprint `804dc1aecc9f43b9bcad0c48547c8b28` and mesh `WP_GlaiveBandits` under the right palm of the native donor. The launch walk on the selected first-area trail showed the blade entering the ground. The authored body mesh and albedo retain SHA-256 `22b4482f197f2d550cf583878ac8ad3072d74ff0baf1f1f899cf2f3a2e4b9b75` and `fd61649a0caf17e9ccd8d66e55092d2c1d98df88509295de98958c5b78d4c888`.

The provisional change raises only the visible glaive clone during active native walking. It rotates about the same held palm pivot. The equipped weapon, body, rig and attack mechanics remain the existing contract. Reach, strikes and the separate weapon set were checked on the selected route. The owner choice is whether the raised walking carry reads naturally.

## Matched native walk and attack

[Walking pair](stock-bound-walk.png) · [First strike under both carry modes on the same native frame](same-frame-strike.png)

Both launches use the same strict candidate, save-free first-area fixture `ead426a6c23d39548a670ee515d77df4`, native camera, trail direction, 6 m destination and registered actor. The control suppresses only the new lift on that actor. Both launch phases still execute the native walk and attack. The walk pair shows the first actual native update past 1 m at viewport (0.5, 0.5). Native view luminance was 62.9 and 61.3. The strike pair shows two camera reads at Unity frame 4611 during the first actual `Attack_01_3` rule callback. The observer refreshed the visual clone under each carry mode and restored the original mode before leaving the callback. Both reads show the same active native renderer, the original attack grip at 0° difference, luminance 68.4 and byte-identical source PNGs. Both pairs retain native pixels at 1:1. [Walk source hashes](stock-bound-walk.png.json) · [Same-frame strike source hashes](same-frame-strike.png.json)

| Observed result | Native grip control | Corrected carry |
| --- | ---: | ---: |
| Moving frames / valid local floor queries at stock bound corners | 57 / 456 | 62 / 496 |
| Lowest conservative blade-end clearance | −0.44662 m | +0.03004 m |
| Lowest conservative butt-end clearance | +1.33445 m | +0.84504 m |
| Blade-end clearance at the walking image's last model refresh | −0.18485 m | +0.05185 m |
| Actual move / peak native speed | 5.778 m / 4.064 m/s | 5.790 m / 4.064 m/s |
| Native registered glaive / separate claw set | 10 ft / 5 ft reach | 10 ft / 5 ft reach |
| Glaive attack events | 2 | 2 |
| Claw attack events | 2 | 2 |

The reach values are the native weapon properties. Owner/target centre separation was 3.838 m at the first 8 ft beyond-bodies glaive trial in each launch. The 5 ft claws had their own 3 ft trial and hid the glaive. The walking lift was inactive at all four observed glaive strikes. A contact sample binds owner, target, native command, equipped item, model, exact active blade renderer, native attack index, hand attack info, animation handle, active animation, playable clip and non-reset progress. The original rule callback or its first matching presentation update can qualify. The two first-strike rules gave rendered contact gaps of 0.345 m and 0.320 m against the unchanged 0.50 m target radius plus 0.65 m. The following updates also qualified at 0.843 m and 0.841 m. Other samples with a mismatched individual swing are recorded and excluded. Hit rolls and visual contact geometry are separate observations. [Measured bounds, attack identities and camera callbacks](stock-bound-native-observations.json)

The stock mesh is unreadable at runtime. The observer transforms all eight corners of its native mesh-local bounding box, assigns the four corners on each end and queries the ground at every corner's world X/Z. Each reported end clearance compares the lowest corner to the highest hit surface under that end. The reader retains each native floor point, hit collider and normal. The walk images bind to the immediately preceding visible model refresh. This is a conservative end-bound measurement on the selected trail. It does not sample every point of an arbitrary future surface or access proprietary mesh vertex data.

## Provenance and retained failures

Both single-parameter launches used independent child producer `154aeda897a000ecac38a1ad751c0976cd368dfd` and Kingmaker 2.1.7b with UMM 0.31.1. The strict build compiled production and passed all 23 selected domain tests. Session `20261201T114119Z-umm-0.31.1-tabletop-s4-infernal-floor` passed 19 and 20 native assertions, in 113 and 106 seconds. Its guard verified the registry, owner installation and owner saves. The dedicated disposable copy was removed. The complete model harness compiler reproduction used 15 exact inputs and matches its loaded DLL in both launches. [Strict admission](stock-bound-strict-admission.json) · [Harness compilation](model-harness-compiler.json) · [Verified copy cleanup](stock-bound-copy-cleanup.json)

The earlier 35° attempt still let the lower end fall 0.136 m below the actor plane. The later shared two-body phase passed 33 assertions on its own package with 68 moving measurements relative to the actor plane. Two initial local-floor requests were refused at different admission boundaries. A subsequent paired run measured end centerlines from −0.43257 to +0.00133 m. Its cross-process strike images showed measurable lighting differences and its floor results did not resolve blade-bound clearance. All earlier records retain their own identities. [Admission diagnosis and retained refusals](admission-diagnosis.md) · [Refused copy lifecycles](attempt-copy-lifecycles.json) · [Earlier centerline comparison](current-native-observations.json) · [Earlier cross-process lighting](matched-lighting.json)

[Earlier shared native rows](native-carry-and-contact.json) · [Earlier camera comparisons](walking.png) · [Earlier strike comparison](strike.png) · [Launch observation](baseline-session.json) · [Earlier candidate observation](candidate-session.json) · [Launch admission](baseline-admission.json) · [Earlier candidate admission](candidate-admission.json) · [Original model export identities](export-identity.json) · [Earlier isolated-copy lifecycle](model-copy-lifecycle.json)
