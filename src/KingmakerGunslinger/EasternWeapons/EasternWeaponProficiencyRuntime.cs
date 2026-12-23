using System;
using System.Linq;
using Harmony12;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Parts;
using UnityEngine;

namespace KingmakerGunslinger.EasternWeapons
{
    internal static class EasternWeaponProficiencyRuntime
    {
        private static readonly object Sync = new object();
        private static BlueprintFeature[] _broadMartialFacts =
            Array.Empty<BlueprintFeature>();
        private static BlueprintFeature _twoHandedKatana;

        /// <summary>The Heirloom Weapon choice that trains a two-handed katana.</summary>
        internal static void ConfigureTwoHandedKatana(BlueprintFeature training)
        {
            if (training == null) throw new ArgumentNullException("training");
            lock (Sync) _twoHandedKatana = training;
        }

        internal static void Configure(BlueprintFeature[] broadMartialFacts)
        {
            if (broadMartialFacts == null ||
                broadMartialFacts.Any(value => value == null) ||
                broadMartialFacts.Distinct().Count() != broadMartialFacts.Length)
                throw new ArgumentException(
                    "Broad martial proficiency facts are incomplete.");
            lock (Sync)
                _broadMartialFacts =
                    (BlueprintFeature[])broadMartialFacts.Clone();
        }

        internal static void Rollback()
        {
            lock (Sync) _broadMartialFacts = Array.Empty<BlueprintFeature>();
        }

        internal static bool HasBroadMartial(UnitDescriptor unit)
        {
            if (unit == null) return false;
            BlueprintFeature[] facts;
            lock (Sync) facts = (BlueprintFeature[])_broadMartialFacts.Clone();
            return facts.Any(unit.HasFact);
        }

        /// <summary>
        /// A katana held in two hands is a martial weapon. Broad martial
        /// training or the heirloom choice covers that grip and no other.
        /// </summary>
        internal static bool HasTwoHandedKatanaTraining(UnitDescriptor unit)
        {
            if (unit == null) return false;
            BlueprintFeature heirloom;
            lock (Sync) heirloom = _twoHandedKatana;
            return heirloom != null && unit.HasFact(heirloom) ||
                HasBroadMartial(unit);
        }

        internal static bool HasAnyKatanaTraining(UnitDescriptor unit)
        {
            return unit != null && (unit.Proficiencies.Contains(
                EasternWeaponCategoryRuntime.Category(
                    EasternWeaponFamily.Katana)) ||
                HasTwoHandedKatanaTraining(unit));
        }

        internal static bool IsProficient(UnitDescriptor unit,
            ItemEntityWeapon weapon)
        {
            if (unit == null || weapon == null || weapon.Blueprint == null ||
                weapon.Blueprint.Type == null) return false;
            WeaponCategory category = weapon.Blueprint.Type.Category;
            if (unit.Proficiencies.Contains(category)) return true;
            if (EasternWeaponCategoryRuntime.IsKatana(category))
                return weapon.HoldInTwoHands &&
                    HasTwoHandedKatanaTraining(unit);
            return false;
        }
    }

    /// <summary>
    /// The game equips a weapon only for a unit that holds its exact category.
    /// Two-handed katana training does not grant the category, so the katana
    /// is allowed here. Holding it in one hand keeps the ordinary -4, and every
    /// other equipment restriction still applies.
    /// </summary>
    [HarmonyPatch(typeof(ItemEntityWeapon), "CanBeEquippedInternal",
        new[] { typeof(UnitDescriptor) })]
    internal static class EasternWeaponKatanaEquipPatch
    {
        private static void Postfix(ItemEntityWeapon __instance,
            UnitDescriptor owner, ref bool __result)
        {
            if (__result || __instance == null || owner == null) return;
            BlueprintItemWeapon blueprint = __instance.Blueprint;
            if (blueprint == null || blueprint.Type == null ||
                !EasternWeaponCategoryRuntime.IsKatana(
                    blueprint.Type.Category)) return;
            __result = blueprint.CanBeEquippedBy(owner) &&
                EasternWeaponProficiencyRuntime.HasTwoHandedKatanaTraining(
                    owner);
        }
    }

    /// <summary>
    /// Runtime-added categories are outside Kingmaker's closed native enum
    /// switch. Apply the ordinary -4 only when the exact category/grip policy
    /// says the wielder is not proficient.
    /// </summary>
    internal sealed class EasternWeaponProficiencyPenaltyComponent :
        WeaponEnchantmentLogic,
        IInitiatorRulebookHandler<RuleAttackRoll>
    {
        internal static EasternWeaponProficiencyPenaltyComponent Create()
        {
            return ScriptableObject.CreateInstance<
                EasternWeaponProficiencyPenaltyComponent>();
        }

        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt == null || evt.Initiator == null || evt.Weapon == null ||
                evt.Weapon.Blueprint == null || evt.Weapon.Blueprint.Type == null)
                return;
            CustomWeapons.CustomWeaponCategoryDefinition definition;
            if (!EasternWeaponCategoryRuntime.TryGet(
                    evt.Weapon.Blueprint.Type.Category, out definition) ||
                EasternWeaponProficiencyRuntime.IsProficient(
                    evt.Initiator.Descriptor, evt.Weapon) ||
                Compatibility.EasternWeaponArmsArmorCompatibility
                    .AppliesOwnPenalty(evt.Initiator, evt.Weapon))
                return;
            evt.SetAttackBonusPenalty(evt.AttackBonusPenalty + 4);
        }

        public void OnEventDidTrigger(RuleAttackRoll evt) { }
    }

    /// <summary>
    /// Nodachi has one primary engine group (Heavy Blades), plus Polearms.
    /// Resolve the greater native training rank across the two groups so two
    /// qualifying facts never manufacture a doubled bonus.
    /// </summary>
    [HarmonyPatch(typeof(UnitPartWeaponTraining), "GetWeaponRank",
        new[] { typeof(ItemEntityWeapon) })]
    internal static class EasternWeaponMultiGroupTrainingPatch
    {
        private static void Postfix(UnitPartWeaponTraining __instance,
            ItemEntityWeapon weapon, ref int __result)
        {
            if (__instance == null || weapon == null || weapon.Blueprint == null ||
                weapon.Blueprint.Type == null ||
                !weapon.Blueprint.Type.Category.Equals(
                    EasternWeaponCategoryRuntime.Category(
                        EasternWeaponFamily.Nodachi)))
                return;
            foreach (Fact fact in __instance.WeaponTrainings ??
                new System.Collections.Generic.List<Fact>())
            {
                if (fact == null) continue;
                WeaponGroupAttackBonus training = fact.Get<WeaponGroupAttackBonus>();
                if (training == null ||
                    (training.WeaponGroup != WeaponFighterGroup.BladesHeavy &&
                     training.WeaponGroup != WeaponFighterGroup.Polearms))
                    continue;
                __result = Math.Max(__result, fact.GetRank());
            }
        }
    }
}
