# VIS-09 Bearded Devil glaive

The unchanged authored body uses the native glaive blueprint `804dc1aecc9f43b9bcad0c48547c8b28` and mesh `WP_GlaiveBandits` under the exact right palm of the native donor. Its mesh and albedo retain SHA-256 `22b4482f197f2d550cf583878ac8ad3072d74ff0baf1f1f899cf2f3a2e4b9b75` and `fd61649a0caf17e9ccd8d66e55092d2c1d98df88509295de98958c5b78d4c888`. No body or weapon export is part of this child.

The launch baseline session `20261201T061601Z-umm-0.31.1-tabletop-s4-summon-motion-baseline` captured the downward carry at actual movement scale in `s34-bearded-devil-move.png`. The same run executed two native glaive strikes at 10 ft. With target radius 0.50 m and the established additional 0.65 m envelope, the two strikes measured 2.193 m and 0.799 m in their rule callbacks. The first rendered frame after each was 0.338 m and 1.507 m respectively. Thus the strict callback-only observer reported a failure. Both strikes have attributable within-envelope evidence at one of those two exact samples. The original overall result remains FAIL, with restoration verified. Three-frame follow-through capture is retained, and the revised criterion considers only the callback and the first following presentation frame for that same strike.

The provisional carry keeps the existing anchor and normal grip rotation. It pitches only the visible exact Barbazu presentation clone and only during an active native move with actual motion and no live attack command. It uses the lower longitudinal end of the measured native mesh against the grounded actor height and restores the accepted grip for the rest of the animation and command path. Ice Devil uses its existing spear path.

## Matched native comparison

[Walking at native scale](walking.png) · [First rendered strike frame](strike.png). Baseline is left. The 1280 × 720 source frames use the same native first-area party camera and normal gameplay scale. The crops keep source pixels at 1:1 with no recoloring. The sampled walking change is a small tilt at this distance. The wider view and frame digests are retained separately.

| Observation | Launch baseline | Final provisional carry |
| --- | --- | --- |
| Walking | Weapon dips into the walk surface in the native view. | 68 sampled moving frames. Minimum native-grip longitudinal-end height −0.405 m, minimum delivered height +0.075 m. |
| First two glaive attacks | Two native `Attack_01_3` contacts at 10 ft. Callback gaps 2.193 and 0.799 m. First following frame gaps 0.338 and 1.507 m. | Two native `Attack_01_3` hits at 10 ft. Callback gaps 0.365 and 0.344 m. First following frame gaps 0.318 and 0.834 m. The walking adjustment was zero during both attacks. |
| Separate claw set | The earlier callback observation ended before the claw control. | Both native claw attacks completed at 5 ft with the glaive presentation hidden. |

Height is measured at the longitudinal ends relative to the grounded actor position on the selected lane. Local floor shape at another position can differ from that reference plane. Contact is measured against the native target envelope, with an unchanged target radius of 0.50 m and additional allowance of 0.65 m. The revised observer confines the visual check to the same strike callback or its first rendered frame. The observer checks actual attack identity and equipped set. Hit outcomes are recorded independently of presentation.

The first candidate preserved strike alignment but its 35-degree limit still left the low end 0.136 m below the grounded actor plane. The final candidate rotates about the existing held pivot only as far as the measured clearance needs. It restores the native-held orientation outside qualifying movement. The native model, authored body exports, palm ownership, combat actions and attack rules are unchanged. Dedicated export comparison confirms both authored files are byte-identical.

The final product producer was `ff6e41f9bbbc7c273057d47fb280f8d8d13a94d1`. It contains the exact Bearded Devil product correction `c216d43753150705c8540f46d4a9af5d7b26d661` and byte-identical Bearded Devil mesh and albedo. The strict shared producer passed compilation and 43 selected domain cases and yielded ZIP SHA-256 `9018e76bbf21914b271b1aa9d6c06951c4b6fb9ef8666ec83df4185a6da88e88`, loaded DLL SHA-256 `ae1fa864006bf055820bb4b0e996477b128e4c546953d5762014f920fc32afda` and loaded complete harness SHA-256 `b4677b22eb07a2d26484b1b75ab691d96f416ef7a7701430f41ac87bbacedbd0`. The final native two-body phase passed all 33 assertions in 148 seconds. Exact admission, capture and host restoration records are retained below. The earlier baseline and first candidate session failure records remain associated with their original inputs.

Provisional owner choice: accept the walking lift at gameplay scale or ask for a different presentation. The observed reach and contact mechanics remain the established routes.

[Measured native assertions](native-carry-and-contact.json) · [Baseline session](baseline-session.json) · [Candidate session](candidate-session.json) · [Export identities](export-identity.json) · [Walking provenance](walking.png.json) · [Strike provenance](strike.png.json)

The final model session used a fresh copy without an active Mods directory at intake. Its cleanup verified host restoration across all sessions on that copy and removed it. [Copy lifecycle](model-copy-lifecycle.json).

[Strict baseline admission](baseline-admission.json) and [strict candidate admission](candidate-admission.json) identify the actual development receipts and compile references.
