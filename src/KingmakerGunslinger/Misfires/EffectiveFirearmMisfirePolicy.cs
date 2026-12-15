using System;
using Kingmaker.Items;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Classes;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Misfires
{
    internal static class EffectiveFirearmMisfirePolicy
    {
        internal const int MinimumEffectiveValue =
            EffectiveFirearmMisfireValuePolicy.MinimumEffectiveValue;
        internal const int MaximumEffectiveValue =
            EffectiveFirearmMisfireValuePolicy.MaximumEffectiveValue;

        internal static int Evaluate(int baseValue, FirearmCondition condition,
            bool trained, ItemEntityWeapon exactWeapon)
        {
            return Evaluate(baseValue, condition, trained, exactWeapon,
                ReloadAmmunitionProfileCatalog.LooseBasic.LoadedAmmunition);
        }

        internal static int Evaluate(int baseValue, FirearmCondition condition,
            bool trained, ItemEntityWeapon exactWeapon,
            AmmunitionId loadedAmmunition)
        {
            return Evaluate(baseValue, condition, trained, exactWeapon,
                loadedAmmunition, 0);
        }

        /// <summary>
        /// As above, with the wielder's favored-class reduction for the
        /// weapon's firearm type applied last (see the value policy).
        /// </summary>
        internal static int Evaluate(int baseValue, FirearmCondition condition,
            bool trained, ItemEntityWeapon exactWeapon,
            AmmunitionId loadedAmmunition, int favoredClassReduction)
        {
            return Evaluate(baseValue, condition, trained, exactWeapon, loadedAmmunition, favoredClassReduction, 0);
        }

        /// <summary>As above, with a Gun Chemist live-ordnance adjustment (GunChemist.OrdnanceMisfirePolicy).</summary>
        internal static int Evaluate(int baseValue, FirearmCondition condition,
            bool trained, ItemEntityWeapon exactWeapon,
            AmmunitionId loadedAmmunition, int favoredClassReduction, int ordnanceAdjustment)
        {
            int reduction = Enchantments.FirearmMisfireReductionResolver.Resolve(exactWeapon);
            FirearmDefinition definition;
            FirearmKind kind = Actions.ExactEquippedFirearmResolver.TryReadFirearmDefinition(exactWeapon, out definition)
                ? definition.Kind : FirearmKind.Unknown;
            return EffectiveFirearmMisfireValuePolicy.Evaluate(baseValue, condition,
                trained, loadedAmmunition, reduction, favoredClassReduction, kind, ordnanceAdjustment);
        }

        internal static int EvaluateWithReduction(int baseValue,
            FirearmCondition condition, bool trained,
            AmmunitionId loadedAmmunition, int exactWeaponReduction)
        {
            return EffectiveFirearmMisfireValuePolicy.Evaluate(baseValue,
                condition, trained, loadedAmmunition, exactWeaponReduction);
        }

        internal static bool IsMisfire(int naturalRoll, int threshold)
        {
            if (naturalRoll < 1 || naturalRoll > 20)
                throw new ArgumentOutOfRangeException("naturalRoll");
            if (threshold < MinimumEffectiveValue || threshold > MaximumEffectiveValue)
                throw new ArgumentOutOfRangeException("threshold");
            return threshold != 0 && naturalRoll <= threshold;
        }
    }
}
