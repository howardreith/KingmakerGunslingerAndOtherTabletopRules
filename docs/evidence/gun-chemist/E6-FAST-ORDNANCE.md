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
