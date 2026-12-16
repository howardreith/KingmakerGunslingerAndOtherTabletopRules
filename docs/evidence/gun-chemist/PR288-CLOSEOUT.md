# Gun Chemist · PR #288 closeout · 16 December 2026 UTC

The owner selected a stable v0.0.210 release. These are development observations on 0.0.209. The stable build uses separate version metadata and the release publisher. See the [41 dispositions](PR288-WORKSHEET.md), [c27 run index](PR288-FINAL.md) and [player guide](../../GUN-CHEMIST-PLAYER-GUIDE.md).

## Corrections after the c27 review

### F62 · A dead target could still cost a Move

The automatic command targets its caster. The accepted order holds the enemy separately. In the guarded delivery fixture a real click handler accepted a live victim with a Move quote, auto-use selected, and one powder and ball. While paused, the disposable enemy was defeated and the native life controller resolved death. At release the same command was still pending and unacted. On c27 the command reported success and charged Move even though delivery rejected the dead target.

| Run | Order accepted and death observed | Release | Terminal frame | Move cooldown | Load, debit or continuation |
| --- | --- | --- | --- | --- | --- |
| D28a on c27 | 6175 | 6176 | 6411 · Success | 0.977515459 | None |
| D28b on c28 | 6604 | 6605 | 6607 · Interrupt | 0 | None |

D28a retained submission 2 and the command as accepted owner. The fix checks the captured enemy for death or loss in the existing pending-opening guard before action cost. It does not judge range there. The quote, owner, delivery and reaction checks still apply. Manual and background actions have no such pending enemy. In D28b the exact owner still held submission 2 at acceptance. Death interrupted it before action. Move, Standard and Swift stayed zero, no reaction or roll occurred, one powder and ball remained, the item stayed empty and all five uses remained. Disabling auto-use also interrupted at zero. The intentional manual control spent Move (0.9727045 sampled), paid one powder and ball and held one round without a continuation. The live automatic control spent Move (0.978256464 sampled), paid one powder and ball and resumed once on the intended enemy with one ordinary receipt. Neither used ordnance.

### F63 · One attack means one alternative

With both firearm entries denied, the old preview counted every alternative even on a single action. The extracted c27 branch returned 0/1/2 for both modes with zero, one and two other earned entries. Single execution can choose just one. The production decision now stops at the first eligible alternative for a single action and uses that same count to format the label. Six focused cases exercise the count and full label together. Zero alternatives retain the class refusal. Full attacks give 0/1/2 and single attacks give 0/1/1. This was a forecast correction. The firing and order rules are unchanged.

### UI03 · Two-hand tooltip

Re-read both retained c27 level 8 Reload captures (TP27 and W27) and their hash-checked item records. The main pistol had one live infused Paper round and the separate off-hand pistol held one ordinary Basic round. The current selector was Basic, with no matching Rapid Reload. The compiled price matrix gave Standard in this setup. Each full block matched independently, with size 18, full opacity and no reported truncation.

```text
Main hand · Pistol · Loaded · Paper · Infused
Next reload · Basic · Standard
Off hand · Pistol · Loaded · Basic · Ordinary
Next reload · Basic · Standard
```

The retained reader rejected a hand swap, either wrong price, invisible or truncated text, the wrong hand name and wrong ammunition in each run. The two prices were readable on the tested view. The long rules text scrolls. The separate native casting-time field can still show Free on an unavailable action. This check does not establish cursor behavior or owner visual approval.

### F61 · Foreground verification stopped the attended route

U28 reached the first Gunslinger Basic control with Unity focus true. The foreground guard returned `foreign-or-unverified`. It could not establish that the foreground window belonged to this game process. It stopped before a pointer move, target hit or handler click. There was no desktop label observation. No focus override, synthetic hover, physical click or longer matrix followed. A separate attended test needs a matching foreground process and Unity focus at the first sample. Verify a real leave and reacquisition, readable multi-frame output, stable state and the same target before attempting the paid hands. The handler is distinct from physical input. Dismissal on leave, selection, modal, focus, device and area changes remains unverified.

## Evidence and scope

| ID | Guarded scenario | 16 Dec start, UTC | Candidate | Seconds | Result |
| --- | --- | --- | --- | --- | --- |
| D28a | delivery-23 | 13:47:16 | c27 | 157.5 | FAIL · cost on dead target |
| D28b | delivery-23 | 14:14:41 | c28 | 162.9 | PASS · dead, live, manual, auto-off and delayed delivery controls |
| U28 | player-follow-ups | 14:17:38 | c28 | 151.6 | FAIL · foreground ownership not established |

All three used observer pr28a at `71b44429fb12df4e850e5406f6e8633c694f3ff2`, DLL SHA-256 `18e174211a111165071d23663835ee7b04227881646cfa7fa08a24ed0e4c4eae`. Its 435 compiled synthetic controls passed. The delivery fixture keeps pointer use out of the Move test. Each wrapper used Steam 640820 and an isolated fixture. Independent receipt checks matched the package, observer, current installation, protected saves, registry and completed lease with no recovery required. No game, build, lock or transaction journal remained at handback. Machine receipts and captures remain private.

- c27 baseline source `0c6b7e09bbae19f2b1b6a47d283d0ab678cb70f5`, ZIP SHA-256 `17f315a5300c79c49f2d1d045f7436773d2901f57bbe4384b68e2e54fa07a62c`.
- c28 producer `d9126b7953e3a15958df44c80739069ad5f1c1e2`, purpose `gun-chemist-e7-c28`.
- ZIP SHA-256 `157337eeb049a5470bf815d1a856031986e90bb9e2a59bba6871974ecfffae70`.
- DLL SHA-256 `119c510412e6de7265c872aef384064af265df01d3940acc60040d7629078dde`.
- Development receipt SHA-256 `87b0f4b8e24c850ad60f20017f99256d681adb4d55dbb302ddea952342c33c7f`.

The focused pass took 1,138.5 seconds of active checks including retries and native receipts. Build-Local with the named development purpose and the firearm, order, reload and Gun Chemist filter passed 221 of 3,444 registered cases in the selected scope. The final build took 298.1 seconds. The first input path was missing (1.4 seconds). A shared loader cache disappeared during a second attempt after its tests passed (352.0 seconds). The successful run used the same verified 14 game assemblies and two loader pins. The local package reader initially required an explicit false complete-suite field. The focused receipt omits that field. Re-reading it required the exact filter and selected and registered totals. ZIP integrity, all 7,957 prior entries plus 55 additions, 14 icon hashes, compiled bindings, 48 supply and 240 preference decisions passed. No complete-suite claim attaches to c28.

The product differences from c27 are confined to pending automatic target validation and the denied single-action forecast. Earlier evidence for rest, migration, AI recovery, discovery effects, provider screens, merchant exclusions and crafting retains its original build attribution. Neither Flare nor Dragon's Breath gains a merchant or loot path. Third-party coverage remains bounded by the tested profiles. Physical controller input, visual approval and adaptation decisions remain separate.
