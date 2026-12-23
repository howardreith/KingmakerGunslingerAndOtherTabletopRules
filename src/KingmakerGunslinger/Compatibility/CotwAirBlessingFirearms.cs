using System;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Feats;
using UnityEngine;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Call of the Wild's Zephyr's Gift (Warpriest, Air) improves "any one ranged weapon", but lists the bow, crossbow and
    /// thrown fighter groups. Firearms qualified only through their crossbow donor. They no longer belong to that group, so
    /// the same +1 attack and freedom from attacks of opportunity is granted to the exact firearm marker instead.
    /// </summary>
    internal static class CotwAirBlessingFirearms
    {
        private const string BuffName = "WarpriestAirBlessingMinorBuff";
        private const string IgnoreAooType = "CallOfTheWild.NewMechanics.SpecifiedWeaponCategoryIgnoreAoo";

        internal static void Publish(LibraryScriptableObject library, ModLogger logger)
        {
            if (library == null || logger == null) return;
            try
            {
                BlueprintBuff[] buffs = library.GetAllBlueprints().OfType<BlueprintBuff>()
                    .Where(value => value != null && value.name == BuffName).ToArray();
                if (buffs.Length == 0) return;
                if (buffs.Length != 1) throw new InvalidOperationException("Ambiguous Zephyr's Gift buff.");
                BlueprintComponent[] source = buffs[0].ComponentsArray ?? Array.Empty<BlueprintComponent>();
                if (source.OfType<ZephyrsGiftFirearmBonus>().Any()) return;
                if (!source.Any(ListsCrossbows))
                    throw new InvalidOperationException("Zephyr's Gift no longer lists crossbows.");
                var bonus = ScriptableObject.CreateInstance<ZephyrsGiftFirearmBonus>();
                bonus.name = "$KMG_ZephyrsGift_Firearms";
                buffs[0].ComponentsArray = source.Concat(new BlueprintComponent[] { bonus }).ToArray();
                logger.Info("cotw-air-blessing", "firearms.included", "buff=" + BuffName);
            }
            catch (Exception exception)
            {
                logger.Failure("cotw-air-blessing", "firearms.refused",
                    "Zephyr's Gift was left unchanged; it does not improve firearms.", exception);
            }
        }

        private static bool ListsCrossbows(BlueprintComponent component)
        {
            if (component == null || component.GetType().FullName != IgnoreAooType) return false;
            FieldInfo field = component.GetType().GetField("WeaponGroups", BindingFlags.Instance | BindingFlags.Public);
            var groups = field == null ? null : field.GetValue(component) as WeaponFighterGroup[];
            return groups != null && groups.Contains(WeaponFighterGroup.Crossbows);
        }
    }

    internal sealed class ZephyrsGiftFirearmBonus : RuleInitiatorLogicComponent<RuleCalculateAttackBonusWithoutTarget>,
        IInitiatorRulebookHandler<RuleAttackRoll>
    {
        public override void OnEventAboutToTrigger(RuleCalculateAttackBonusWithoutTarget evt)
        {
            if (evt != null && IsRangedFirearm(evt.Weapon)) evt.AddBonus(1, Fact);
        }

        public override void OnEventDidTrigger(RuleCalculateAttackBonusWithoutTarget evt) { }

        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt != null && IsRangedFirearm(evt.Weapon)) evt.DoNotProvokeAttacksOfOpportunity = true;
        }

        public void OnEventDidTrigger(RuleAttackRoll evt) { }

        private static bool IsRangedFirearm(Kingmaker.Items.ItemEntityWeapon weapon)
        {
            return FirearmCrossbowFeatIsolation.IsFirearm(weapon) && weapon.Blueprint.IsRanged;
        }
    }
}
