using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Actions
{
    /// <summary>
    /// Keeps the pistol the player chose for an action as that action's target through commitment, for a unit holding two
    /// pistols. A maintenance command (Quick Clear, Lightning Reload, Repair Firearm) binds its chosen pistol when the
    /// command is created; an armed deed (Stunning Shot, Death's Shot) binds it to its armed marker, which only that
    /// pistol's attack then consumes. A binding whose pistol is no longer held is reported and nothing is spent.
    /// </summary>
    internal static class DualPistolActionBinding
    {
        private sealed class Holder { internal ItemEntityWeapon Item; }

        private static readonly ConditionalWeakTable<AbilityData, Holder> Abilities = new ConditionalWeakTable<AbilityData, Holder>();
        private static readonly ConditionalWeakTable<Buff, Holder> Armed = new ConditionalWeakTable<Buff, Holder>();

        internal const string ChosenPistolGone = "The pistol chosen for this action is no longer in your hand.";

        internal static void BindAbility(AbilityData ability, ItemEntityWeapon item)
        {
            if (ability == null || item == null) return;
            Abilities.Remove(ability);
            Abilities.Add(ability, new Holder { Item = item });
        }

        /// <summary>The pistol bound to this command's ability, or null when the action is not bound (one firearm).</summary>
        internal static ItemEntityWeapon BoundTo(AbilityData ability)
        {
            Holder holder;
            return ability != null && Abilities.TryGetValue(ability, out holder) ? holder.Item : null;
        }

        internal static void BindArmed(Buff marker, ItemEntityWeapon item)
        {
            if (marker == null || item == null) return;
            Armed.Remove(marker);
            Armed.Add(marker, new Holder { Item = item });
        }

        /// <summary>
        /// Whether an attack with this weapon may consume this armed marker. A marker armed with a chosen pistol carries
        /// that pistol's persisted item identity (it survives save and load); only that exact pistol consumes it. A marker
        /// armed without two pistols is unbound and any firearm attack uses it, as before.
        /// </summary>
        internal static bool ArmedAllows(Buff marker, ItemEntityWeapon weapon)
        {
            if (marker == null) return true;
            DualPistolArmedFirearm persisted = marker.Components.OfType<DualPistolArmedFirearm>().FirstOrDefault();
            if (persisted != null && !string.IsNullOrEmpty(persisted.FirearmId))
                return weapon != null && persisted.FirearmId == IdentityOf(weapon);
            Holder holder;
            return !Armed.TryGetValue(marker, out holder) || ReferenceEquals(holder.Item, weapon);
        }

        /// <summary>Kingmaker's own persisted identity of the exact item (ItemEntity.UniqueId), or null.</summary>
        internal static string IdentityOf(ItemEntityWeapon weapon)
        {
            FirearmItemId identity;
            string reason;
            return weapon != null && new KingmakerFirearmItemIdentityProvider().TryGetIdentity(weapon, out identity, out reason) && identity != null
                ? identity.ToString() : null;
        }

        /// <summary>Records the chosen pistol on the armed marker so the binding survives save and load.</summary>
        internal static void Persist(Buff marker, ItemEntityWeapon item)
        {
            if (marker == null || item == null) return;
            BindArmed(marker, item);
            DualPistolArmedFirearm persisted = marker.Components.OfType<DualPistolArmedFirearm>().FirstOrDefault();
            if (persisted != null) persisted.FirearmId = IdentityOf(item);
        }

        /// <summary>
        /// Adds the persisted-binding component to the armed markers of Stunning Shot and Death's Shot (runtime-registered
        /// blueprints). An older save's marker has no stored identity and stays unbound.
        /// </summary>
        internal static void InstallArmedComponents()
        {
            var gunslinger = BlueprintBootstrap.GunslingerClass;
            if (gunslinger == null) return;
            foreach (var marker in new[] { gunslinger.StunningShot.ArmedMarker, gunslinger.DeathsShot.ArmedMarker })
            {
                if (marker == null || marker.ComponentsArray.OfType<DualPistolArmedFirearm>().Any()) continue;
                var component = UnityEngine.ScriptableObject.CreateInstance<DualPistolArmedFirearm>();
                component.name = "$KMG_DualPistols_ArmedFirearm";
                marker.ComponentsArray = marker.ComponentsArray.Concat(new Kingmaker.Blueprints.BlueprintComponent[] { component }).ToArray();
            }
        }

        /// <summary>The selected pistol (Use Off-Hand Pistol) when the unit holds two early pistols, otherwise null.</summary>
        internal static ItemEntityWeapon Selected(UnitDescriptor caster)
        {
            ExactEquippedFirearmContext primary, secondary;
            if (caster == null || !ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(caster, out primary, out secondary)) return null;
            return DualPistolSelection.PrefersOffHand(caster) ? secondary.Weapon : primary.Weapon;
        }

        /// <summary>The maintenance target the action would choose now (see TryResolveActionTarget), for binding.</summary>
        internal static ItemEntityWeapon ActionTarget(UnitDescriptor caster, Func<ExactEquippedFirearmContext, bool> applies)
        {
            if (caster == null || !ExactEquippedFirearmResolver.IsDualEarlyPistols(caster)) return null;
            ExactEquippedFirearmContext context;
            string reason;
            return ExactEquippedFirearmResolver.TryResolveActionTarget(caster, applies, out context, out reason) && context != null
                ? context.Weapon : null;
        }

        internal static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("firearms", eventName, detail);
        }
    }

    /// <summary>The chosen pistol's persisted identity on an armed deed marker (per buff, saved with it).</summary>
    public sealed class DualPistolArmedFirearm : Kingmaker.UnitLogic.Buffs.Components.BuffLogic
    {
        [Newtonsoft.Json.JsonProperty]
        public string FirearmId;
    }

    /// <summary>Binds the chosen pistol when a Quick Clear, Lightning Reload or Repair Firearm command is created.</summary>
    [HarmonyPatch(typeof(UnitUseAbility), MethodType.Constructor,
        typeof(UnitCommand.CommandType), typeof(AbilityData), typeof(TargetWrapper))]
    internal static class DualPistolActionBindingPatch
    {
        private static void Postfix(AbilityData __1)
        {
            try
            {
                if (__1 == null || __1.Caster == null || !ExactEquippedFirearmResolver.IsDualEarlyPistols(__1.Caster)) return;
                BlueprintAbility blueprint = __1.Blueprint;
                var gunslinger = BlueprintBootstrap.GunslingerClass;
                if (gunslinger == null) return;
                ItemEntityWeapon item = null;
                if (ReferenceEquals(blueprint, gunslinger.QuickClear.StandardAbility) || ReferenceEquals(blueprint, gunslinger.QuickClear.MoveAbility))
                    item = DualPistolActionBinding.ActionTarget(__1.Caster, c => c.Firearm.Repository.State.Condition == FirearmCondition.Broken);
                else if (ReferenceEquals(blueprint, gunslinger.LightningReload.Ability))
                    item = DualPistolActionBinding.ActionTarget(__1.Caster, c => c.Firearm.Repository.State.IsEmpty &&
                        c.EffectiveCondition != FirearmCondition.Wrecked);
                else if (BlueprintBootstrap.RepairTestMusketAbility != null && ReferenceEquals(blueprint, BlueprintBootstrap.RepairTestMusketAbility))
                    item = DualPistolActionBinding.ActionTarget(__1.Caster, c => c.EffectiveCondition != FirearmCondition.Normal);
                else if (ReferenceEquals(blueprint, gunslinger.StunningShot.Ability) || ReferenceEquals(blueprint, gunslinger.DeathsShot.Ability))
                    item = DualPistolActionBinding.Selected(__1.Caster);
                if (item == null) return;
                DualPistolActionBinding.BindAbility(__1, item);
                DualPistolActionBinding.Log("dual.action-bound", "ability=" + blueprint.name + ";item=" + item.Blueprint.name);
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("firearms", "dual.action-bind-failed", "The chosen pistol could not be bound to the action.", exception);
            }
        }
    }
}
