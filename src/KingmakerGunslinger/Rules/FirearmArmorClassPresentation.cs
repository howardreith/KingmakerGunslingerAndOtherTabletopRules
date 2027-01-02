using System;
using System.Globalization;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Rules
{
    internal static class FirearmArmorClassPresentation
    {
        internal static string Format(FirearmDefinition definition,
            double distanceMeters, double penetrationRangeFeet,
            bool usesTouchArmorClass, string reason, FirearmRangeBand band = null)
        {
            if (definition == null) throw new ArgumentNullException("definition");
            if (double.IsNaN(distanceMeters) || double.IsInfinity(distanceMeters) ||
                distanceMeters < 0d) throw new ArgumentOutOfRangeException("distanceMeters");
            if (double.IsNaN(penetrationRangeFeet) ||
                double.IsInfinity(penetrationRangeFeet) ||
                penetrationRangeFeet <= 0d)
                throw new ArgumentOutOfRangeException("penetrationRangeFeet");
            string defense = !usesTouchArmorClass ? "Normal AC" : string.Equals(reason, "touch-ac-deadeye",
                StringComparison.Ordinal) ? "Touch AC with Deadeye" : "Touch AC";
            return "Firearm: " + defense + " (" + (band == null
                ? string.Format(CultureInfo.InvariantCulture, "{0:0.#} ft.", distanceMeters / FirearmArmorClassService.MetersPerFoot)
                : FirearmRangeText.Shot(band)) + ").";
        }
    }
}
