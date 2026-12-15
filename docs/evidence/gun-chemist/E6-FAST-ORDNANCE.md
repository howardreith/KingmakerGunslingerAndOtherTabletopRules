# Gun Chemist E6: native Fast Ordnance evidence

Session `gun-chemist-fast-ordnance` (probe `tools/LoaderCompatHarness/GunChemistFastOrdnanceProbe.cs`), `owner-0.33.0`,
the KMG-only game copy, fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks`, one launch.

| Session | Candidate | Package SHA-256 | Verdict |
|---|---|---|---|
| 20261214T153016Z | e6-c1 `05c74dece` | `0abc93ca04979ecee6a90afd90291fb658e24e0e17b5358d11806133bcb38ed5` | **PASS** (DLL `7b329cf2…`) |

## Setup

- The witness is a real level-8 Gun Chemist (Intelligence 18; two iterative attacks).
- It has Fast Ordnance, which grants the Infuse Full Attack arm, plus Rapid Reload (pistol), paper cartridges and the
  reload auto-use, so the full attack's own reload before its second attack is free.
- Each scenario is a real native full attack (`UnitAttack`, `ForceFullAttack`). Every attack is a forced natural 19,
  re-queued per shot.
- The pool is refilled and the pistol freshly loaded before each scenario (fixture).

## Observations

| Scenario | Planned and rolled attacks | Live shots | Deliveries | Withheld | Chains opened | Chain shots | Full-attack infusions | Uses spent in the attack | Arm after | Item |
|---|---|---|---|---|---|---|---|---|---|---|
| Chain: infused preload, Infuse Full Attack armed | 2 / 2 | 2 | 2 | 0 | 1 | 1 | 1 | 1 | off | infusion consumed, round spent |
| Ordinary first round, arm armed | 2 / 2 | 1 | 1 | 0 | 1 (on the second attack) | 0 | 1 | 1 | off | first shot ordinary |
| After a prior infused single shot this round (live 1, delivered 1) | 2 / 2 | 0 | 0 | 2 | 0 | 0 | 0 | 0 | off | **round and infusion kept** |
| Without Fast Ordnance | 2 / 2 | 1 | 1 | 0 | 0 | 0 | 0 (reload ordinary) | 0 | n/a | infusion consumed by the first shot |

**Pending (not exercised natively).** The domain tests check only these cases' policy predicates (chain opening and
continuation inputs, the reload predicate); they do not exercise the end callback, the toggle's lifetime, resource
exhaustion or a two-weapon sequence:
- target loss mid-chain;
- uses running out with the arm on;
- a two-pistol full attack;
- a cancelled or denied full attack (as opposed to an interrupted one).

The interruption case is now exercised natively for review F15 (below, after the correction).

## Review corrections F15 and F16

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261214T184526Z | e6-c2 `aaa5f55d9` | `6d6624ac…` | FAIL (observer) | Exclusivity passed both ways. The interrupt waited for the harness shot log (which recorded both attacks), so the full attack completed. |
| 20261214T185410Z | e6-c3 `8584807f8` | `cf9899a7…` | FAIL (observer) | The interrupt came at the right moment (attack index 1, pistol empty), but `InterruptAll(true)` skips a command whose attack animation is still running. |
| 20261214T190226Z | e6-c4 `d0c5739eb` | `a5621c12fdfddd36494dbf0ebbc5c854d18c09b4c047a0fa332832bf80501010` | **PASS** | Below. The DLL is `d3a9f481…`. |

Observations (e6-c4):

- **The four original scenarios held.** Each armed full attack bound the intent exactly once.
- **F16, exclusive modes.** Switching Infuse Full Attack on switched Infuse Next Reload off, and switching Infuse Next
  Reload on switched Infuse Full Attack off.
- **F15, interrupted before the first reload.**
  - The setup: Infuse Full Attack armed, an ordinary preloaded pistol, a full attack.
  - The interruption: after its first attack (native attack index 1, pistol empty), the observer gave a new order, as a
    player cancel does.
  - The command ended with `Interrupt` after 1 attack roll. No reload was infused, no use spent, and the arm is **off**.
  - A later full attack without re-arming made 2 attacks with no arm binding, no full-attack infusion, no use spent and
    no live discharge.

The cases listed as pending here were completed in the next section.

## Review F18 and the remaining Fast Ordnance boundaries (completion milestone)

**Defect F18 (review).** In RTwP the same `UnitAttack` can replace a dead target and make its next inline reload for the
new one. The reload plan checked only that the command owned the intent, so it could pay an infusion for B after a live
shot at A opened the chain, and the shot at B was then refused anyway.

**Fixes.**
- The intent is bound when the full attack starts executing, with its original target (the `OnStart` call of
  `InitAttacks`). The `Init` call, also made for a queued command and for a native prediction (`UnitCommands.Temporary`
  with a simulated click), binds nothing. That also closes a latent issue: a prediction's disposal interrupts its
  command (`OnEnded`), which with an `Init` binding would have switched the player's arm off.
- Before a full-attack reload is paid, the original target is checked (`FastOrdnanceRules.BoundaryOf`). A replaced, gone,
  dead, newly unconscious or out-of-reach target ends the intent and closes the chain, with one warning. The reload
  stays ordinary, committed loads stay on their items, and no second chain can use the first chain's allowance.
- Exhaustion is counted (`FullAttackExhaustions`). Domain: `gun-chemist.sequence-boundary`.

**Native (`gun-chemist-fast-ordnance-boundaries`, RTwP launch then turn-based launch).**

| Session | Candidate | Package SHA-256 | Verdict | Notes |
|---|---|---|---|---|
| 20261214T213952Z | e6-c5 `4f63a677d` | `73d77327…` | FAIL (observer) | Killable targets were attacked before the engine's creation tick (SpawnUnit only queues): every command interrupted with no roll. |
| 20261214T215437Z | e6-c6 `f0ddbb33b` | `5c4ceef4…` | FAIL (observer) | F18 held (retarget with ordinary and infused first shots, loss without replacement) and exhaustion held (re-evaluated). A non-provoking one-pistol free reload is made inside the next attack's own action, atomic with its shot, so the interruption came after the shot. A wrong ammunition key crashed the step. |
| 20261214T223243Z | e7-c2 `7f440844d` | `6842c3bd…` | FAIL (observer) | Every boundary held. The denied order's factory returned no command (a null string reads back String-typed in JSON). The replacement was merged natively into the running full attack (target replaced, the F18 boundary). A failed step ended the launch, so the turn-based step did not run. |
| 20261214T232130Z | e7-c3 `0ba26d03f` | `82e176c932fdeb048e5d9e5d98d83b073fbf72ac0c01815d063de61319aec4cf` | RTwP **PASS**; turn-based FAIL (observer), re-evaluated PASS | Below. A full attack already executing when its turn is ended completes natively. |

Observations (e7-c3). The fixture is a level-8 Gun Chemist with Fast Ordnance, Rapid Reload (pistol) and paper
cartridges; every attack is a forced natural 19.

| Case | Result |
|---|---|
| F18: an ordinary first round kills A | The same command continued against B (2 rolls). The boundary (TargetReplaced) ended the intent before the reload: 0 full-attack infusions, 0 uses, 0 live discharges, arm off. |
| F18: an infused first shot kills A | 1 live discharge and one chain on A. Then the boundary: no infusion for B, 0 uses spent after the preload, arm off. |
| Target loss, no other enemy in reach | A fell unconscious and the native command kept attacking it (2 rolls). The boundary (TargetUnconscious) stopped any infusion: 0 uses, arm off. |
| Interruption after a committed reload (provoking route: an armed enemy adjacent) | The reload committed at the next attack's start (1 full-attack infusion, 1 use), then the player-style cancel landed before the shot. The command ended `Interrupt` with 1 roll. The paid load stayed: rounds 1, layer present, the same record. Arm off. |
| Uses running out (0 uses, arm on) | One exhaustion (switched off, explained once). Both attacks were made ordinarily, 1 paper cartridge was used, 0 live discharges. |
| Queued full attack removed before it started | It was initialized and in the queue, never started. No arm bound, the arm stayed on, 0 uses. The next genuine full attack then owned it exactly once (1 infusion, 1 use, arm off). |
| Order denied before execution (empty pistol, no ammunition) | The factory returned no command. No arm bound, arm still on, 0 uses. |
| Cancelled before it started | Initialized, never started, `Interrupt`. No arm bound, arm still on, load kept. |
| Native prediction (temporary command set) | Planned 2 attacks, never started, disposed (`Interrupt`). No arm bound, arm still on, 0 uses. |
| Command replaced while armed | The native queue merged the new order into the running full attack (target replaced). The boundary ended the intent: no infusion, 0 uses, arm off. The new command never started separately. |
| Two-pistol full attack, live primary and ordinary secondary | One attack from each pistol (distinct items). One live discharge and one chain, no infused reload, 0 uses, arm off. |

Turn-based launch (e7-c3, re-evaluated on its retained rows):
- **Armed full attack in a real turn.** One binding, 2 rolls, its own reload infused once (1 use), arm off after.
- **Next real turn.** The round allowance was reset.
- **Prediction inside the turn.** No binding, the arm stayed on, 0 uses.
- **Turn ended during an armed full attack.** The native turn end does not interrupt an executing full attack. It
  completed inside its own command: 2 rolls, 1 infusion, 1 use. The arm ended with it.

The following limits apply to the c3 run. Integrated c5 subsequently exercised one remaining use and two paid reloads in a four-attack, two-pistol sequence. See the [acceptance ledger](ACCEPTANCE.md).

- The c3 two-pistol case did not reach a hand-specific infused reload (both pistols were preloaded and the plan kept one
  attack each).
- Off-hand mixed loads under a full-attack reload stay covered by the shared planner's existing evidence.

