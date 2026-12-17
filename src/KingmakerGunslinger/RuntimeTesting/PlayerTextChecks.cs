using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Read the rendered English independently of the localization defaults.
    internal static class PlayerTextChecks
    {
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
