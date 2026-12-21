# Tabletop Added Rules v0.0.216

## Black Tentacles

Wizards, Sorcerers and Magi can now learn **Black Tentacles**, a 4th-level conjuration. The spell fills a 20-foot radius with difficult terrain for one round per caster level. Tentacles grab and crush creatures in the area, including allies and the caster. Flying creatures ignore the slow but can still be caught and damaged.

- Use **Escape Grapple** to spend a standard action trying to break free. The tooltip shows the number you need. In real time, automatic attempts start on and give your attack and spell orders priority. In turns you choose when to try.
- The caster can dismiss a chosen field. With Call of the Wild, use **Dismiss Spell**. If your caster lacks that command, use **Dismiss Black Tentacles**.
- Look for the scroll at the arcane scroll supplier. To aim it, put it in a belt slot. You can turn off the spell in the mod settings and restart the game.

## Riding and optional mods

With the official Kingmaker Mounted Combat 0.2.23 or 0.2.22 release diagnostic, a caught mount spends its own standard action trying to escape, even with the rider idle. The rider keeps a separate action. Both must be free before you can ride away.

In real time the original movement order finished after a failed attempt and a successful retry on both tested versions. **Riding away during the same shared turn remains unverified.** The test pair also refused a short move before any spell was cast.

The optional mod setups were tested separately. The CowWithHat 1.4.8b dismissal check used a private build of unmodified upstream source. Kingmaker Flight integration is deferred.

## Teleport

Divider lines in the Teleport confirmation now stay clear of the text.

## Updating

Back up your saves and replace the previous mod with one copy of this version. This release keeps all 8,013 existing blueprint identities and adds ten for Black Tentacles. Players updating from the Black Tentacles alpha should replace that copy too.

See the [player guide](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.216/docs/BLACK-TENTACLES.md) and [test results by build](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/v0.0.216/planning/BLACK-TENTACLES-ACCEPTANCE.md#mounted-combat-compatibility). The in-game observations belong to the development builds listed there. The mounted comparison and tooltip checks used `bt-fix-17`. The release ZIP has separate automated validation and has not been run in game.
