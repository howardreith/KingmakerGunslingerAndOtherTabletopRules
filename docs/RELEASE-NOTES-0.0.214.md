# Tabletop Added Rules v0.0.214

## Clearer player text

This release rewrites the expansion's player-facing text: 555 tooltips, ability and item descriptions, warnings, combat log entries and settings messages. Each description now says what the option does, what it costs and when it applies, in plain English. Internal terms and diagnostic codes no longer appear in tooltips.

For example, Use Paper Cartridges now explains that a paper cartridge makes reloading one step faster and raises the misfire value by 1. Summon choices say what arrives, such as "Summons 1d3 fiendish dire wolves to fight at your side." An out-of-date summon selection says "That selection is out of date. Reopen Elementals to choose a spell."

## Tooltips that follow the rules

- **Reload Firearm** advises about Dispelling Bomb only when the next reload will actually buy an infusion. If Infuse Reloads has already been paid this round, the next reload is ordinary and the advice is withheld. A pistol or musket with Dragon's Breath selected shows Unavailable instead of a reload cost, because only a blunderbuss can load that cartridge.
- **Attack previews** show Unavailable for a pistol that cannot be reloaded, whether because it is Wrecked, out of the selected ammunition or has no free hand.
- **Mostly Human** says whether you can choose all human favored class bonuses, only the human grit bonus as a gunslinger, or neither.
- **Unerring Weapon** shows its real duration of 1 round per character level.
- **Helpful** in the settings panel names the missing mod, says when a mod is still loading or inactive, and recommends a compatible version only for a real version mismatch.
- The [Gun Chemist player guide](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.214/docs/GUN-CHEMIST-PLAYER-GUIDE.md) now covers swarms and the extra fire damage when someone without Gun Chemist fires a live infusion and the gun explodes.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,013 blueprint identities and every localization key are unchanged. Gameplay and saves are not affected.

This release was reviewed in seven rounds and verified with automated and offline checks. The revised tooltips have not yet been observed in the game. Please report any tooltip that looks wrong, clipped or out of date.
