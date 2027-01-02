using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>One deed that Signature Deed can be taken for, with every variant of it that spends grit.</summary>
    internal sealed class SignatureDeedChoice
    {
        internal SignatureDeedChoice(string key, string displayName, string description, params TrueGritDeed[] deeds)
        {
            Key = key;
            DisplayName = displayName;
            Description = description;
            Deeds = deeds;
        }

        internal string Key { get; private set; }
        internal string DisplayName { get; private set; }
        internal string Description { get; private set; }
        internal TrueGritDeed[] Deeds { get; private set; }
    }

    /// <summary>
    /// The deeds that spend grit, so that Signature Deed can lower their price. This is not True Grit's list: variants of one deed
    /// are one choice here, and a deed that only needs grit to remain is absent, because it has no price to lower (Gunslinger
    /// Initiative, Utility Shot, Startling Shot, Lightning Reload, Evasive, Steady Aim, Fast Musket). Slinger's Luck, Clipping Shot
    /// and Up Close and Deadly spend grit, but their rules fix what they cost. Gun Twirling's feint comes from a feat, not a deed.
    /// </summary>
    internal static class SignatureDeedCatalog
    {
        private static readonly SignatureDeedChoice[] Values =
        {
            Choice("Deadeye", "Deadeye", "Once per round, a Deadeye shot beyond the first range increment costs 1 less grit.",
                TrueGritDeed.Deadeye),
            Choice("GunslingersDodge", "Gunslinger’s Dodge", null, TrueGritDeed.GunslingersDodge),
            Choice("QuickClear", "Quick Clear",
                "Once per round, clearing a misfire as a move action costs 1 less grit. The standard action stays free.",
                TrueGritDeed.QuickClear),
            Choice("PistolWhip", "Pistol-Whip", null, TrueGritDeed.PistolWhip),
            Choice("DeadShot", "Dead Shot", null, TrueGritDeed.DeadShot),
            Choice("Targeting", "Targeting", "Once per round, Targeting costs 1 less grit, whichever part of the body you aim at.",
                TrueGritDeed.TargetingArms, TrueGritDeed.TargetingHead, TrueGritDeed.TargetingTorso, TrueGritDeed.TargetingLegs),
            Choice("BleedingWound", "Bleeding Wound", "Once per round, Bleeding Wound costs 1 less grit, whichever wound you inflict.",
                TrueGritDeed.BleedingWound),
            Choice("ExpertLoading", "Expert Loading", null, TrueGritDeed.ExpertLoading),
            Choice("MenacingShot", "Menacing Shot", null, TrueGritDeed.MenacingShot),
            Choice("CheatDeath", "Cheat Death", "Once per round, Cheat Death spends all your grit but 1.", TrueGritDeed.CheatDeath),
            Choice("DeathsShot", "Death’s Shot", null, TrueGritDeed.DeathsShot),
            Choice("StunningShot", "Stunning Shot", null, TrueGritDeed.StunningShot),
            Choice("FocusedAim", "Focused Aim", null, TrueGritDeed.FocusedAim),
            Choice("TwinShotKnockdown", "Twin Shot Knockdown", null, TrueGritDeed.TwinShotKnockdown)
        };

        private static readonly Dictionary<TrueGritDeed, int> Indices = Values
            .SelectMany((choice, index) => choice.Deeds.Select(deed => new KeyValuePair<TrueGritDeed, int>(deed, index)))
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        internal static SignatureDeedChoice[] Choices { get { return Values.ToArray(); } }

        /// <summary>The choice that covers this deed or variant, or -1 when Signature Deed can't be taken for it.</summary>
        internal static int IndexOf(TrueGritDeed deed)
        {
            int index;
            return Indices.TryGetValue(deed, out index) ? index : -1;
        }

        private static SignatureDeedChoice Choice(string key, string displayName, string description, params TrueGritDeed[] deeds)
        {
            return new SignatureDeedChoice(key, displayName, (description ?? "Once per round, " + displayName + " costs 1 less grit.") +
                " You need at least 1 grit, even when the cost drops to 0.", deeds);
        }
    }
}
