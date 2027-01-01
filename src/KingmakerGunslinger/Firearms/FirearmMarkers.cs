using Kingmaker.Blueprints.Items.Weapons;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// The firearm markers of one weapon type. Exactly one makes it a firearm; two or more are a defect that is never trusted.
    /// </summary>
    internal static class FirearmMarkers
    {
        internal static int Count(BlueprintWeaponType type, out FirearmDefinitionComponent first)
        {
            first = null;
            return ReferenceEquals(type, null) ? 0 : MarkerCount.Of(type.ComponentsArray, out first);
        }

        /// <summary>The single marker of this weapon type, or null when it has none or more than one.</summary>
        internal static FirearmDefinitionComponent Single(BlueprintWeaponType type)
        {
            FirearmDefinitionComponent marker;
            return Count(type, out marker) == 1 ? marker : null;
        }
    }
}
