# Tabletop Added Rules v0.0.202

## Turn Undead: plain tooltips and no floating cast name

- **Title:** every Turn Undead action is now simply titled "Turn Undead". The earlier titles that named the class and pool, such as "Turn Undead (Cleric)" or "Turn Undead (Oracle Channel, 1 use)", are gone.
- **Tooltip:** the description starts with what the action costs, for example "Spend 1 use of Life Channel." It then gives the Will save, the 1-minute flight, the extra save each round for intelligent undead, the Selective Channel rule, and the fact that turning deals no damage and heals nothing.
- **No internal details:** tooltips no longer show resource identifiers (such as "[5e2bba3e]") or lists of contributing classes. A character with more than one way to pay, such as Fervor and Warpriest Extra Channel, sees the pool named in each action's description.
- **Pools from other mods:** a pool's name is taken from its own localized text. A trailing identifier is removed, and a name made only of an identifier is not shown.
- **No floating name:** casting Turn Undead no longer shows its name above the caster, with mouse or gamepad. The combat log still records the cast, saving-throw results still appear over the affected undead, and other abilities still show their names.

## Compatibility and verification

- Unity Mod Manager 0.31.1 or newer is required. The mod keeps its UMM ID and all 7,946 released blueprint identities. Only Turn Undead text and the cast-name display changed. Costs, saves, durations and saved games are unaffected.
- The change was tested in an isolated copy of Kingmaker with Call of the Wild. The tests covered a Life Channel Oracle's selection, tooltip and cast (one use spent, DC 14 Will save), the floating-name comparison against the Oracle's own channel, Cleric and modified-calculator tooltips, Warpriest Fervor and Extra Channel, a moved Paladin pool, and pools supplied by another mod. The owner reviewed the result. [Pull request #256](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/256) has the evidence.
- The Sprint 4 icons and model refinements from v0.0.201 are included unchanged.
