# Craft Magic Items compatibility: evidence

Mission: [CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md](missions/CMI-SUPPLEMENT-COMPATIBILITY-MISSION.md).
Base: `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222).

Profiles: **S** Supplement 2.0 with Call of the Wild. **O** original Craft Magic
Items 2.1.0. **T** neither. **X** Supplement 1.2.1 Test Copy.

**No Supplement support is claimed.** The 2.0 archive (Nexus mod 374, file 2984,
167830 bytes, SHA-256 `3d1343ffa8d3cea653fdb8f8f2a4992141514e3f348621400910826f171abdb9`)
was not available, so every S observation is blocked on that one input.

## Expected results, written before the native runs

Sessions `crafted-weapons` (O) and `crafted-weapons-cotw` (O with Call of the
Wild and Favored Class), under `scripts/compatibility/loader-compat/sessions/`.
Each makes its copies with the crafting mod's own blueprint builder, `CraftItem`
and `WorkOnProjects`. Neither presses the crafting mod's menu buttons.

| Rows | Expected |
| --- | --- |
| C05, C07 | The copy gives the same bonus as the original. The Moonlit Crossing armor bonus stops in two hands; its damage bonus is +2 in two hands only. |
| C06, C23 | An ordinary hit gives nothing. A confirmed critical hit (Falling Petal) or an opportunity hit (Boughkeeper) with the copy gives +1 AC. |
| C08 | Cleave against four neighbors hurts two with a greatsword and three with Mountain-Sunder or its copy. Force damage applies once per round, only with Power Attack. |
| C10, C12 | Pistol: create and upgrade. Advanced Rifle: upgrade only. Advanced Revolver: neither. |
| C13, C26 | Round, condition token and live infusion move with the same deadline. An expired infusion is dropped and its round kept. |
| C16 | A refused transfer keeps the firearm and the project; cancelling returns the exact price. A failed instant craft returns the exact price. |
| C17 | After a fresh process the copies still work, and a project for the second of two identical stashed pistols finishes with that pistol. |
| C24 | With the original away, its twin stays untouched, the project is kept and no waiting days are owed. It finishes once the original returns. |
