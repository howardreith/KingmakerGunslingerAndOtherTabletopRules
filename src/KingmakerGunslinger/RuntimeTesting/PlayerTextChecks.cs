using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Spells.Teleportation;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Read the rendered English independently of the localization defaults.
    internal static class PlayerTextChecks
    {
        internal const string WreckedRepair =
            "Take a full rest with a gunsmith and a Gunsmith's Kit to repair this wrecked firearm.";

        internal static bool GunTraining(string text)
        {
            return text != null && text.IndexOf("pistol, musket or blunderbuss", StringComparison.OrdinalIgnoreCase) >= 0 &&
                text.Contains("each type only once") && text.Contains("fourth choice grants no additional bonus") &&
                text.Contains("You choose at levels 5, 9, 13 and 17") &&
                text.Contains("Mysterious Stranger chooses at levels 9, 13 and 17") &&
                text.Contains("Pistol Training or Musket Training at levels 5, 9, 13 and 17");
        }

        internal static bool Arrival(string[] notices, TeleportOutcomeKind outcome, string destination)
        {
            if (notices.Length != 1) return false;
            string label;
            switch (outcome)
            {
                case TeleportOutcomeKind.OnTarget: label = "On target"; break;
                case TeleportOutcomeKind.OffTarget: label = "Off target"; break;
                case TeleportOutcomeKind.SimilarLocation: label = "Badly off target"; break;
                default: return false;
            }
            string expected = string.IsNullOrWhiteSpace(destination)
                ? "Teleport — " + label + "."
                : "Teleport: " + label + ". The party arrived at " + destination + ".";
            return notices[0] == expected;
        }

        internal static bool Repair(string description)
        {
            string text = (description ?? "").Replace('’', '\'').ToLowerInvariant();
            return text.Contains("gunsmith's kit") && text.Contains("repair a broken firearm") &&
                text.Contains("wrecked firearm needs a full rest with a gunsmith and a kit");
        }

        internal static bool Acadamae(string text)
        {
            return text != null && text.Contains("1st-level specialist wizard or higher") &&
                text.Contains("Conjuration cannot be an opposition school");
        }

        internal static bool DesktopTeleport(string text)
        {
            return text != null && text.Contains("Overland visits 1\n") &&
                text.Contains("On target 76%\nOff target 12%\nBadly off target 8%\nMishap 4%");
        }

        internal static bool ControllerTeleport(string text)
        {
            return text != null && text.Contains("Overland visits 2\n") && text.Contains("On target 88%");
        }

        internal static bool ScrollVariants(string nine, string thirteen)
        {
            return nine != null && thirteen != null && nine != thirteen &&
                nine.Contains("Caster level 9 ·") && !nine.Contains("Caster level 13 ·") &&
                thirteen.Contains("Caster level 13 ·") && !thirteen.Contains("Caster level 9 ·");
        }

        internal const string UnsupportedScrollReader =
            "The party’s current effects make it unclear who has the best chance of using this scroll. Nothing was spent.";

        internal static bool NoReader(string text)
        {
            return text != null && text.Contains("No one in the party can use the Scroll of ") &&
                text.Contains("Nothing was spent.");
        }

        internal static bool CircleDescriptions(IEnumerable<string> descriptions, bool enhanced)
        {
            string[] surfaces = descriptions.ToArray();
            return surfaces.Length == 20 && surfaces.All(text => text != null &&
                text.Contains("+2 deflection") && text.Contains("+2 resistance") &&
                text.Contains("blocks new charms") == enhanced &&
                text.Contains("grants no immunity to mental control") != enhanced);
        }
    }
}
