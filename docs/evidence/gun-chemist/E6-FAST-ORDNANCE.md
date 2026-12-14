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

Still pending (not exercised natively): target loss mid-chain, uses running out with the arm on, a two-pistol full
attack, and a cancelled or denied full attack.
