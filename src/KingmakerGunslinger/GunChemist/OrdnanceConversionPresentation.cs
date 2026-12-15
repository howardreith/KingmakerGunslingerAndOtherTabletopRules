using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>Stable manifest symbols of the converted discoveries (GUIDs live only in blueprints/blueprints.json).</summary>
    internal static class GunChemistConversionSymbols
    {
        internal static string Feature(string familyKey)
        {
            return "KMG.GunChemist.Conversion." + Pascal(familyKey) + ".Feature";
        }

        internal static string Toggle(string conversionKey)
        {
            return "KMG.GunChemist.Conversion." + Pascal(conversionKey) + ".Ability";
        }

        internal static string LocalizationKey(string conversionKey)
        {
            return "KMG.GunChemist.Conversion." + Pascal(conversionKey);
        }

        /// <summary>"cursed-bomb.feeble-body" becomes "CursedBomb.FeebleBody".</summary>
        internal static string Pascal(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A conversion key is required.", "key");
            return string.Join(".", key.Split('.').Select(part => string.Concat(part.Split('-')
                .Where(word => word.Length > 0)
                .Select(word => char.ToUpperInvariant(word[0]).ToString(CultureInfo.InvariantCulture) + word.Substring(1))))
                .ToArray());
        }

        /// <summary>One toggle per modifier choice, then the family's feature, in catalog order; the unstarred Dispelling
        /// Bomb follows Holy Bomb (its manifest position).</summary>
        internal static IEnumerable<string> All()
        {
            foreach (string family in OrdnanceConversionCatalog.Families())
            {
                foreach (OrdnanceConversion choice in OrdnanceConversionCatalog.Family(family)) yield return Toggle(choice.Key);
                yield return Feature(family);
                if (family == "holy-bomb")
                {
                    yield return Toggle(OrdnanceConversionCatalog.Dispelling.Key);
                    yield return Feature(OrdnanceConversionCatalog.Dispelling.Key);
                }
            }
        }
    }

    /// <summary>Player-facing text of the converted discoveries (English source strings, localized by key).</summary>
    internal static class GunChemistConversionText
    {
        private const string StarredNote =
            " Starred. Ordnance counts as bombs for this discovery and no bomb is thrown. Choose one star per infusion. " +
            "Changing it leaves existing loads intact. The Infusion discovery shares extracts and is optional.";

        internal static string Discovery(string familyKey)
        {
            switch (familyKey)
            {
                case "acid-bomb":
                    return "An infusion armed with Acid Bomb deals acid damage instead of fire. A creature hit directly takes " +
                        "1d6 more acid damage when the following round ends. Splash recipients (Scatter Shot, Dragon's Breath) " +
                        "take the minimum as acid damage, without the lingering die." + StarredNote;
                case "force-bomb":
                    return "Gun Chemist, 8th level. An infusion armed with Force Bomb deals force damage with d4 dice instead " +
                        "of d6 fire. A creature hit directly must succeed on a Reflex save at the ordnance DC or be knocked " +
                        "prone. Splash recipients take the minimum as force damage and are not knocked prone." + StarredNote;
                case "holy-bomb":
                    return "Gun Chemist, 8th level. An infusion armed with Holy Bomb deals holy (good) damage: none to good " +
                        "creatures, full damage to evil creatures and half to everyone else. An evil creature hit directly " +
                        "must succeed on a Fortitude save at the ordnance DC or be staggered for 1 round. The firearm's own " +
                        "damage is unchanged." + StarredNote;
                case "dispelling-bomb":
                    return "Gun Chemist, 6th level. Not starred. Direct hits only. Scatter and Dragon’s Breath cannot dispel. Use this unstarred choice alone or " +
                        "together with Force, Holy, Blinding, Tanglefoot, Choking or Cursed Bomb. The infusion then deals no " +
                        "alchemical damage; a direct hit instead makes one targeted dispel check (d20 + Alchemist level against " +
                        "11 + each spell effect's caster level, highest caster level first), ending at most one effect. The " +
                        "starred discovery's other riders still apply, and the firearm's own damage still lands. It cannot be " +
                        "combined with Acid Bomb, Explosive Bomb or Exploding Bullet, whose effect is the alchemical damage. " +
                        "For a Gun Chemist this replaces the bomb version of the discovery (no bomb is thrown).";
                case "blinding-bomb":
                    return "Gun Chemist, 8th level. An infusion armed with Blinding Bomb deals fire damage. A creature hit " +
                        "directly must succeed on a Fortitude save at the ordnance DC or be blinded for 1 minute. Splash " +
                        "recipients that fail a Reflex save are dazzled for 1 minute. Flare Cartridges keep their own saves." +
                        StarredNote;
                case "tanglefoot-bomb":
                    return "An infusion armed with Tanglefoot Bomb deals fire damage. A creature hit directly must succeed " +
                        "on a Reflex save at the ordnance DC or be entangled and glued in place for 1 minute (it may try to " +
                        "break free each round). Splash recipients that fail a Reflex save are entangled, but not glued, for " +
                        "1 minute." + StarredNote;
                case "choking-bomb":
                    return "An infusion armed with Choking Bomb deals no alchemical damage. The creature hit directly and " +
                        "each splash recipient must succeed on a Fortitude save at the ordnance DC or be nauseated for 1 round " +
                        "per ordnance die; a new save each round ends it. The firearm's own damage still applies." +
                        StarredNote;
                case "cursed-bomb":
                    return "Gun Chemist, 12th level. Choose one curse for each infusion: Deterioration, Feeble Body, Idiocy " +
                        "or Weakness. A creature hit directly takes the fire damage and must succeed on a Will save at the " +
                        "ordnance DC or suffer the chosen curse until it is removed. Splash recipients take only the minimum " +
                        "fire damage." + StarredNote;
                case "explosive-bomb":
                    return "Explosive Bombs burns the direct target. Exploding Bullet splashes neighbors. You can learn both. " +
                        "An infusion armed with Explosive Bomb deals fire damage, and a creature hit directly catches " +
                        "fire, taking 1d6 fire damage each round until it succeeds on a Reflex save at the ordnance DC. A " +
                        "firearm has no bomb blast, so the larger radius creates no splash; splash recipients (Scatter Shot, " +
                        "Dragon's Breath) take only the minimum fire damage. Exploding Bullet is a separate starred choice and " +
                        "cannot be combined with it." + StarredNote;
                default:
                    throw new ArgumentOutOfRangeException("familyKey", familyKey, "Unknown conversion family.");
            }
        }

        internal static string Toggle(OrdnanceConversion conversion)
        {
            if (conversion == null) throw new ArgumentNullException("conversion");
            return "While active, each infusion carries " + conversion.Title + " (a starred modifier: switching it on " +
                "switches any other starred modifier off). With Dispelling Bomb and all starred modifiers off, the infusion deals plain fire damage. " +
                (DispellingCompatibility.Compatible(conversion.Code)
                    ? "Dispelling Bomb can be armed with it. "
                    : "Dispelling Bomb cannot be armed with it (switching either on switches the other off). ") +
                "Changing this never alters an infusion already loaded.";
        }

        internal static string DispellingToggle()
        {
            return "Dispelling Bomb replaces alchemical damage. Scatter and Dragon’s Breath cannot dispel. A direct hit makes one targeted " +
                "dispel check. It can be armed with Force, Holy, Blinding, Tanglefoot, Choking or Cursed Bomb; " +
                "switching it on switches Acid Bomb, Explosive Bomb or Exploding Bullet off. Changing this never alters an " +
                "infusion already loaded.";
        }
    }
}
