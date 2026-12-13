# Tabletop Added Rules v0.0.209

## Fewer mod weapons in the campaign Tenebrous Depths shop

Honest Guy's weapon shop in the Tenebrous Depths (Beneath the Stolen Lands, main campaign) carried the mod's full
roguelike weapon set: mundane and +1 firearms, six Elven Branched Spears and twelve Eastern weapons. In the main
campaign that stock was out of place. With every module on, he now sells only two of the mod's weapons:

- the +1 Blunderbuss;
- the +1 Cold Iron Elven Branched Spear (with the Elven Branched Spear module on).

The roguelike Beneath the Stolen Lands Honest Guy keeps the full set. Xelliren, the dragon, still sells Black Powder,
Lead Balls, Paper Cartridges and the Gunsmith's Kit in both modes. Native merchandise, other merchants, crafting and
every weapon's identity are unchanged. In the main campaign the removed cold iron and +1 Eastern weapons and the plain
+1 Elven Branched Spear are no longer sold by any fixed merchant; they remain available through the optional Better
Vendors integration.

## Saves

If a save has already opened Honest Guy's shop, Kingmaker's own stock reconciliation runs the first time the shop is
opened after loading: one copy of each removed weapon is taken out of his stock. A single unsold copy disappears; if he
holds extra matching copies (for example ones the party sold to him), those stay. Weapons the party carries are never
touched. A save that has not yet visited him simply never sees the removed weapons.

## Blueprint manifest on symbolic-link deployments

Some mod managers deploy files as symbolic links, and Windows can report such a link as zero bytes. The blueprint
manifest's size check now reads the size from the open file itself, so a valid manifest deployed that way loads
normally. The size limit, encoding check and manifest validation are unchanged (PR #278).

No blueprint identity was added, removed or reordered: all 7,957 released identities are preserved.

## Verification

- **Tests.** Production compiles and the complete domain suite passes, including the updated shop contracts and the
  manifest checks on real temporary files, hard links and symbolic links.
- **Not observed in the game.** The game was not launched for these changes. The campaign shop's stock, the
  reconciliation of a save that already opened the shop, and a symbolic-link deployment have not been watched in play.
