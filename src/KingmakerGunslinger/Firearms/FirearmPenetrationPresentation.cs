using System;
using System.Globalization;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.Firearms
{
    internal static class FirearmPenetrationPresentation
    {
        internal static string Describe(FirearmDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException("definition");
            double range = FirearmPenetrationRangePolicy
                .EffectivePenetrationRangeFeet(definition, 0);
            string attacks = definition.Kind == FirearmKind.Blunderbuss
                ? "Attacks with a lead ball"
                : "Attacks with this firearm";
            string window = definition.Era == FirearmEra.Advanced
                ? "its first five range increments"
                : "its first range increment";
            return string.Format(CultureInfo.InvariantCulture,
                "{0} target touch AC within {2} (normally {1:0} ft.) and normal AC at greater distances.",
                attacks, range, window);
        }
    }
}
