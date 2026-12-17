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
        private const string StarredNote = "\n\n* Only one starred discovery can modify each infusion.";

        internal static string Discovery(string familyKey)
        {
            switch (familyKey)
            {
                case "acid-bomb":
                    return "Your ordnance deals acid damage in place of fire damage. On a direct hit, the acid eats into " +
                        "the target for another 1d6 acid damage one round later." + StarredNote;
                case "force-bomb":
                    return "Your ordnance deals force damage. Roll d4s in place of d6s. A direct hit knocks the target " +
                        "prone unless it succeeds at a Reflex save.\n\nRequires alchemist level 8." + StarredNote;
                case "holy-bomb":
                    return "Your ordnance deals holy damage. Evil creatures take full damage, neutral creatures take half, " +
                        "and good creatures take none. An evil creature hit directly is staggered for 1 round unless it " +
                        "succeeds at a Fortitude save.\n\nRequires alchemist level 8." + StarredNote;
                case "dispelling-bomb":
                    return "Trade your ordnance damage for a chance to end one spell on a direct hit. Roll 1d20 + your " +
                        "alchemist level against DC 11 + the spell’s caster level. Compare this roll to each spell, " +
                        "highest caster level first, until one ends. Your own spells need no check.\n\n" +
                        "Scatter Shot and Dragon’s Breath lose the extra damage but cannot dispel. " +
                        "You can combine this unstarred discovery with any starred choice except Acid Bomb, " +
                        "Explosive Bombs, or Exploding Bullet. The other effects of that choice still apply.\n\n" +
                        "Requires alchemist level 6.";
                case "blinding-bomb":
                    return "Your infused shot erupts in a flash. A direct hit blinds the target for 1 minute " +
                        "(Fortitude negates). Creatures caught in the ordnance splash are dazzled for 1 minute " +
                        "(Reflex negates).\n\nRequires alchemist level 8." + StarredNote;
                case "tanglefoot-bomb":
                    return "Your ordnance entangles creatures for 1 minute. A direct hit also glues " +
                        "the target in place, though it can try to break free each round. Creatures caught in the " +
                        "splash can still move. A successful Reflex save prevents both effects." + StarredNote;
                case "choking-bomb":
                    return "Your ordnance releases choking fumes in place of its usual damage. Creatures hit directly " +
                        "or caught in the splash are nauseated for 1 round per ordnance die (Fortitude negates). " +
                        "Affected creatures can repeat the save each round to end the nausea." + StarredNote;
                case "cursed-bomb":
                    return "A direct hit curses the target until the curse is removed (Will negates). Choose the curse " +
                        "when you infuse the shot.\n\nDeterioration gives a −4 penalty on attack rolls, saving throws, " +
                        "ability checks, and skill checks. Feeble Body reduces Constitution by 6. Idiocy reduces " +
                        "Intelligence, Wisdom, and Charisma by 6. Weakness reduces Strength and Dexterity by 6.\n\n" +
                        "Requires alchemist level 12." + StarredNote;
                case "explosive-bomb":
                    return "A direct hit sets the target ablaze. It takes 1d6 fire damage each round until it succeeds " +
                        "at a Reflex save. To splash nearby creatures instead, choose Exploding Bullet." + StarredNote;
                default:
                    throw new ArgumentOutOfRangeException("familyKey", familyKey, "Unknown conversion family.");
            }
        }

        internal static string Toggle(OrdnanceConversion conversion)
        {
            if (conversion == null) throw new ArgumentNullException("conversion");
            return "* " + ToggleEffect(conversion.Code) + (DispellingCompatibility.Compatible(conversion.Code)
                ? string.Empty : " Incompatible with Dispelling Bomb.");
        }

        private static string ToggleEffect(int code)
        {
            switch (code)
            {
                case OrdnanceModifierCodes.Acid:
                    return "Your infusions deal acid damage. A direct hit deals an extra 1d6 acid damage one round later.";
                case OrdnanceModifierCodes.Force:
                    return "Your infusions deal force damage using d4s in place of d6s. A direct hit can knock the " +
                        "target prone (Reflex negates).";
                case OrdnanceModifierCodes.Holy:
                    return "Your infusions deal full holy damage to evil creatures, half to neutral creatures, and " +
                        "none to good creatures. A direct hit staggers an evil target for 1 round (Fortitude negates).";
                case OrdnanceModifierCodes.Blinding:
                    return "A direct hit blinds the target for 1 minute (Fortitude negates). Ordnance splash dazzles " +
                        "creatures for 1 minute (Reflex negates).";
                case OrdnanceModifierCodes.Tanglefoot:
                    return "Your infusions entangle creatures hit directly or caught in the splash for 1 minute. " +
                        "A direct hit also glues the target in place. It can try to break free each round. A successful Reflex save prevents both effects.";
                case OrdnanceModifierCodes.Choking:
                    return "Choking fumes replace your ordnance damage. They nauseate creatures hit directly or caught " +
                        "in the splash for 1 round per ordnance die (Fortitude negates). Each round, a new save can end the nausea.";
                case OrdnanceModifierCodes.CurseDeterioration:
                    return Curse("−4 penalty on attack rolls, saving throws, ability checks, and skill checks");
                case OrdnanceModifierCodes.CurseFeebleBody:
                    return Curse("−6 penalty to Constitution");
                case OrdnanceModifierCodes.CurseIdiocy:
                    return Curse("−6 penalty to Intelligence, Wisdom, and Charisma");
                case OrdnanceModifierCodes.CurseWeakness:
                    return Curse("−6 penalty to Strength and Dexterity");
                case OrdnanceModifierCodes.Explosive:
                    return "A direct hit sets the target on fire for 1d6 fire damage each round until it succeeds " +
                        "at a Reflex save.";
                default:
                    throw new ArgumentOutOfRangeException("code", code, "Unknown conversion choice.");
            }
        }

        private static string Curse(string penalty)
        {
            return "On a direct hit, the target takes a " + penalty + " until the curse is removed (Will negates).";
        }

        internal static string DispellingToggle()
        {
            return "Give up ordnance damage to try to dispel one spell on a direct hit. Scatter Shot and Dragon’s " +
                "Breath lose the extra damage without dispelling. Incompatible with Acid Bomb, Explosive Bombs, " +
                "and Exploding Bullet.";
        }
    }
}
