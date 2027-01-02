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

        /// <summary>
        /// The single firearm an order was given with when it is not an early pistol (a musket, for example). It is not a
        /// binding (delivery still resolves the single firearm as before); it only lets an order whose firearm was put away
        /// before it acts be cancelled instead of acquiring a different target, such as a pistol of a pair switched to.
        /// </summary>
        private static readonly ConditionalWeakTable<AbilityData, Holder> Ordered = new ConditionalWeakTable<AbilityData, Holder>();

        internal static void RecordOrderedFirearm(AbilityData ability, ItemEntityWeapon item)
        {
            if (ability == null || item == null) return;
            Ordered.Remove(ability);
            Ordered.Add(ability, new Holder { Item = item });
        }

        internal static ItemEntityWeapon OrderedFirearm(AbilityData ability)
        {
            Holder holder;
            return ability != null && Ordered.TryGetValue(ability, out holder) ? holder.Item : null;
        }
        private static readonly ConditionalWeakTable<Buff, Holder> Armed = new ConditionalWeakTable<Buff, Holder>();

        internal const string ChosenPistolGone = "The pistol chosen for this action is no longer in your hand.";

        internal static void BindAbility(AbilityData ability, ItemEntityWeapon item)
        {
            if (ability == null || item == null) return;
            Abilities.Remove(ability);
            Abilities.Add(ability, new Holder { Item = item });
        }

        /// <summary>
        /// The pistol bound to this command's ability, or null when the action is not bound (one firearm). Each command
        /// of a bound action owns its own ability data (see <see cref="DualPistolCommandAbilityPatch"/>), so two orders
        /// from the same action slot keep their own pistols, and the native availability check made when the command
        /// acts reads the same binding as its delivery.
        /// </summary>
        internal static ItemEntityWeapon BoundTo(AbilityData ability)
        {
            Holder holder;
            return ability != null && Abilities.TryGetValue(ability, out holder) ? holder.Item : null;
        }

        /// <summary>Whether the bound pistol is no longer in either of the caster's hands.</summary>
        internal static bool BoundGone(AbilityData ability)
        {
            ItemEntityWeapon bound = BoundTo(ability);
            return bound != null && !Holds(ability.Caster, bound);
        }

        internal static bool Holds(UnitDescriptor caster, ItemEntityWeapon item)
        {
            return caster != null && caster.Body != null && item != null &&
                (ReferenceEquals(caster.Body.PrimaryHand.MaybeWeapon, item) ||
                 ReferenceEquals(caster.Body.SecondaryHand.MaybeWeapon, item));
        }

        /// <summary>The exact pistol an armed deed marker is bound to, or null for an unbound marker.</summary>
        internal static ItemEntityWeapon ArmedItem(Buff marker)
        {
            if (marker == null) return null;
            DualPistolArmedFirearm persisted = marker.Components.OfType<DualPistolArmedFirearm>().FirstOrDefault();
            if (persisted != null && persisted.Firearm != null) return persisted.Firearm;
            Holder holder;
            return Armed.TryGetValue(marker, out holder) ? holder.Item : null;
        }

        /// <summary>
        /// An armed deed marker whose bound pistol is no longer held cannot be consumed by any attack. It does not block
        /// arming the deed again: a new arming replaces it (its grit was never spent: deeds spend on the attack).
        /// </summary>
        internal static bool IsStale(UnitDescriptor caster, Buff marker)
        {
            ItemEntityWeapon item = ArmedItem(marker);
            return item != null && !Holds(caster, item);
        }

        /// <summary>Whether a usable (not stale) marker of this deed is armed.</summary>
        internal static bool HasUsableMarker(UnitDescriptor caster, Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff armedMarker)
        {
            return caster != null && caster.Buffs.RawFacts.OfType<Buff>().Any(value =>
                ReferenceEquals(value.Blueprint, armedMarker) && !IsStale(caster, value));
        }

        /// <summary>Removes this deed's stale markers before it is armed again; logs each.</summary>
        internal static void RemoveStaleMarkers(UnitDescriptor caster, Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff armedMarker)
        {
            if (caster == null) return;
            foreach (Buff stale in caster.Buffs.RawFacts.OfType<Buff>().Where(value =>
                ReferenceEquals(value.Blueprint, armedMarker) && IsStale(caster, value)).ToArray())
            {
                Log("dual.armed-deed-replaced", "reason=armed-pistol-not-held;deed=" + armedMarker.name +
                    ";item=" + ArmedItem(stale).Blueprint.name);
                caster.Buffs.RemoveFact(stale);
            }
        }

        /// <summary>
        /// The firearm a bound deed command evaluates: its bound pistol (resolved exactly; a pistol no longer held fails),
        /// otherwise the current selection.
        /// </summary>
        internal static bool TryResolveFor(AbilityData ability, out ExactEquippedFirearmContext firearm, out string reason)
        {
            firearm = null;
            reason = null;
            if (ability == null || ability.Caster == null) return false;
            ItemEntityWeapon bound = BoundTo(ability);
            if (bound == null) return ExactEquippedFirearmResolver.TryResolveSelected(ability.Caster, out firearm, out reason);
            if (ExactEquippedFirearmResolver.TryResolveItem(ability.Caster, bound, out firearm, out reason)) return true;
            reason = ChosenPistolGone;
            return false;
        }

        /// <summary>Whether this blueprint is an action whose commands bind a chosen pistol (or a reload plan).</summary>
        internal static bool IsBoundAction(BlueprintAbility blueprint)
        {
            var gunslinger = BlueprintBootstrap.GunslingerClass;
            if (blueprint == null) return false;
            if (ReferenceEquals(blueprint, BlueprintBootstrap.ReloadTestMusketAbility) ||
                (BlueprintBootstrap.RepairTestMusketAbility != null && ReferenceEquals(blueprint, BlueprintBootstrap.RepairTestMusketAbility)) ||
                (BlueprintBootstrap.OverhaulTestMusketAbility != null && ReferenceEquals(blueprint, BlueprintBootstrap.OverhaulTestMusketAbility)))
                return true;
            if (GunChemist.GunChemistRuntime.IsClearMisfire(blueprint)) return true;
            return gunslinger != null && (ReferenceEquals(blueprint, gunslinger.QuickClear.StandardAbility) ||
                ReferenceEquals(blueprint, gunslinger.QuickClear.MoveAbility) ||
                ReferenceEquals(blueprint, gunslinger.LightningReload.Ability) ||
                ReferenceEquals(blueprint, gunslinger.StunningShot.Ability) ||
                ReferenceEquals(blueprint, gunslinger.DeathsShot.Ability) ||
                IsSelectorDeed(blueprint));
        }

        /// <summary>
        /// The firearm deeds that act with the pistol "Use Off-Hand Pistol" selects (Dead Shot, Pistol-Whip, Startling
        /// Shot, Stop Bleeding, the four Targeting deeds, Menacing Shot) and Fire Both Barrels: each command binds the pistol selected when it
        /// is ordered, and its evaluation and delivery resolve that pistol (<see cref="DualPistolCommandScope"/>).
        /// </summary>
        internal static bool IsSelectorDeed(BlueprintAbility blueprint)
        {
            var gunslinger = BlueprintBootstrap.GunslingerClass;
            if (blueprint != null && ReferenceEquals(blueprint, DoubleBarreledFirearms.FireBoth)) return true;
            if (blueprint == null || gunslinger == null) return false;
            return (gunslinger.DeadShot != null && ReferenceEquals(blueprint, gunslinger.DeadShot.Ability)) ||
                (gunslinger.PistolWhip != null && ReferenceEquals(blueprint, gunslinger.PistolWhip.Ability)) ||
                (gunslinger.StartlingShot != null && ReferenceEquals(blueprint, gunslinger.StartlingShot.Ability)) ||
                (gunslinger.UtilityShot != null && ReferenceEquals(blueprint, gunslinger.UtilityShot.StopBleeding)) ||
                (gunslinger.TargetingArms != null && ReferenceEquals(blueprint, gunslinger.TargetingArms.Ability)) ||
                (gunslinger.TargetingHead != null && ReferenceEquals(blueprint, gunslinger.TargetingHead.Ability)) ||
                (gunslinger.TargetingTorso != null && ReferenceEquals(blueprint, gunslinger.TargetingTorso.Ability)) ||
                (gunslinger.TargetingLegs != null && ReferenceEquals(blueprint, gunslinger.TargetingLegs.Ability)) ||
                (gunslinger.MenacingShot != null && ReferenceEquals(blueprint, gunslinger.MenacingShot.Ability));
        }

        internal static void BindArmed(Buff marker, ItemEntityWeapon item)
        {
            if (marker == null || item == null) return;
            Armed.Remove(marker);
            Armed.Add(marker, new Holder { Item = item });
        }

        /// <summary>
        /// Whether an attack with this weapon may consume this armed marker. A marker armed with a chosen pistol keeps a
        /// reference to that exact item, saved with the marker (the save serializer preserves object references, as it
        /// does for native modifiers whose source is an item), so the binding survives save and load and an identical
        /// replacement is a different item. A marker armed without two pistols is unbound and any firearm attack uses it.
        /// </summary>
        internal static bool ArmedAllows(Buff marker, ItemEntityWeapon weapon)
        {
            if (marker == null) return true;
            DualPistolArmedFirearm persisted = marker.Components.OfType<DualPistolArmedFirearm>().FirstOrDefault();
            if (persisted != null && persisted.Firearm != null)
                return weapon != null && ReferenceEquals(persisted.Firearm, weapon);
            Holder holder;
            return !Armed.TryGetValue(marker, out holder) || ReferenceEquals(holder.Item, weapon);
        }

        /// <summary>Records the chosen pistol on the armed marker so the binding survives save and load.</summary>
        internal static void Persist(Buff marker, ItemEntityWeapon item)
        {
            if (marker == null || item == null) return;
            BindArmed(marker, item);
            DualPistolArmedFirearm persisted = marker.Components.OfType<DualPistolArmedFirearm>().FirstOrDefault();
            if (persisted != null) persisted.Firearm = item;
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

        /// <summary>The only marked firearm held, when it is an early pistol (one pistol held); otherwise null.</summary>
        internal static ItemEntityWeapon SoleEarlyPistol(UnitDescriptor caster)
        {
            ExactEquippedFirearmContext context;
            string reason;
            return caster != null && ExactEquippedFirearmResolver.TryResolve(caster, out context, out reason) && context != null &&
                ExactEquippedFirearmResolver.IsEarlyPistol(context.Weapon) ? context.Weapon : null;
        }

        /// <summary>
        /// Whether this queued order's chosen pistol (an action binding or a reload plan's exact item) is no longer held:
        /// such an order is cancelled before it acts, so nothing is spent or charged.
        /// </summary>
        internal static bool IsStaleOrder(AbilityData spell)
        {
            if (spell == null || spell.Caster == null) return false;
            ItemEntityWeapon bound = BoundTo(spell) ?? Reloading.ReloadQueuedPlanBinding.BoundItem(spell) ?? OrderedFirearm(spell);
            return bound != null && !Holds(spell.Caster, bound);
        }

        /// <summary>
        /// Why this queued order can no longer act as it was ordered, or null: its chosen pistol is gone, or (Reload Firearm,
        /// explicit Lightning Reload) its ammunition profile or action price is no longer the one it was ordered at. Checked
        /// before the order acts, so the native action charge never applies to an order its delivery would refuse.
        /// </summary>
        internal static string InvalidOrderReason(AbilityData spell)
        {
            if (spell == null || spell.Caster == null) return null;
            if (IsStaleOrder(spell)) return "chosen-pistol-not-held";
            if (Reloading.ReloadAbilityPresentation.OrderRepriced(spell)) return "reload-price-changed";
            if (Deeds.LightningReloadPresentation.OrderRepriced(spell)) return "lightning-price-changed";
            if (spell.Blueprint != null && ReferenceEquals(spell.Blueprint, DoubleBarreledFirearms.FireBoth))
            {
                ExactEquippedFirearmContext ignored;
                Firing.FireBothRefusal refusal = Firing.FireBothRuntime.Evaluate(spell, out ignored);
                if (refusal != Firing.FireBothRefusal.None) return "fire-both-" + refusal;
            }
            if (spell.Blueprint != null && spell.Blueprint.ComponentsArray.OfType<Scatter.ScatterShotAbilityLogic>().Any())
            {
                string reason;
                if (!Scatter.ScatterShotRuntime.IsAvailable(spell.Caster, out reason))
                    return reason ?? "Scatter Shot is unavailable.";
            }
            return GunChemist.CartridgeResolutionRuntime.OrderInvalidReason(spell);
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

    /// <summary>
    /// The command whose evaluation or delivery is running on this thread, for the duration of one synchronous call
    /// (disposed in a finally block, so an exception cannot leave it set; nested scopes restore the outer one). While a
    /// scope is open, <see cref="ExactEquippedFirearmResolver.TryResolveSelected"/> resolves that command's bound pistol for
    /// its own caster instead of the current selection. Other casters, and commands without a binding, are unaffected.
    /// </summary>
    internal sealed class DualPistolCommandScope : IDisposable
    {
        [ThreadStatic] private static AbilityData _current;
        private readonly AbilityData _previous;
        private bool _disposed;

        private DualPistolCommandScope(AbilityData ability)
        {
            _previous = _current;
            _current = ability;
        }

        internal static DualPistolCommandScope Enter(AbilityData ability) { return new DualPistolCommandScope(ability); }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _current = _previous;
        }

        /// <summary>The pistol bound to the running command of this caster, or null.</summary>
        internal static ItemEntityWeapon BoundFor(UnitDescriptor caster)
        {
            AbilityData command = _current;
            if (command == null || caster == null || !ReferenceEquals(command.Caster, caster)) return null;
            return DualPistolActionBinding.BoundTo(command);
        }
    }

    /// <summary>
    /// A queued firearm order whose chosen pistol is no longer held is interrupted before it acts. The native controller
    /// charges an action's cooldown (or turn budget) when the command acts, whatever its result, so the order is stopped on
    /// its tick before that point: nothing is charged, spent or fired.
    /// </summary>
    [HarmonyPatch(typeof(UnitCommand), "Tick")]
    internal static class DualPistolStaleOrderPatch
    {
        private static bool Prefix(UnitCommand __instance)
        {
            var use = __instance as UnitUseAbility;
            if (use == null || use.IsActed || use.IsFinished) return true;
            try
            {
                string reason = DualPistolActionBinding.InvalidOrderReason(use.Spell);
                if (reason == null && Firing.EmptyFirearmAttackCommandPatch.WithdrawnOpening(use))
                    reason = "automatic-opening-withdrawn";
                if (reason == null) return true;
                DualPistolActionBinding.Log("dual.order-cancelled", "reason=" + reason + ";ability=" + use.Spell.Blueprint.name);
                use.Interrupt();
                return false;
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("firearms", "dual.order-check-failed", "The queued order's pistol check failed.", exception);
                return true;
            }
        }
    }

    /// <summary>The chosen pistol on an armed deed marker (per buff, saved with it as an object reference).</summary>
    public sealed class DualPistolArmedFirearm : Kingmaker.UnitLogic.Buffs.Components.BuffLogic
    {
        [Newtonsoft.Json.JsonProperty]
        public ItemEntityWeapon Firearm;
    }

    /// <summary>
    /// A command of a bound action receives its own copy of the action's ability data (equal by value to the slot's, so
    /// native comparisons are unchanged), before any other constructor patch binds to it. Without this every order from
    /// one action slot shares one ability object, and a later order's binding would overwrite an earlier queued one's.
    /// </summary>
    [HarmonyPatch(typeof(UnitUseAbility), MethodType.Constructor,
        typeof(UnitCommand.CommandType), typeof(AbilityData), typeof(TargetWrapper))]
    internal static class DualPistolCommandAbilityPatch
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(ref AbilityData __1)
        {
            try
            {
                if (__1 != null && __1.Caster != null && DualPistolActionBinding.IsBoundAction(__1.Blueprint))
                    __1 = new AbilityData(__1);
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("firearms", "dual.command-ability-failed", "The command could not own its ability data.", exception);
                throw;
            }
        }
    }

    /// <summary>Binds the chosen pistol when a Quick Clear, Lightning Reload, Repair Firearm (or its saved Overhaul alias),
    /// Stunning Shot or Death's Shot command is created.</summary>
    [HarmonyPatch(typeof(UnitUseAbility), MethodType.Constructor,
        typeof(UnitCommand.CommandType), typeof(AbilityData), typeof(TargetWrapper))]
    internal static class DualPistolActionBindingPatch
    {
        private static void Postfix(AbilityData __1)
        {
            try
            {
                if (__1 == null || __1.Caster == null) return;
                BlueprintAbility blueprint = __1.Blueprint;
                var gunslinger = BlueprintBootstrap.GunslingerClass;
                if (gunslinger == null) return;
                ItemEntityWeapon item = null;
                if (!ExactEquippedFirearmResolver.IsDualEarlyPistols(__1.Caster))
                {
                    // One early pistol held: the order is bound to it, so a pistol drawn (and selected) later is not this
                    // order's. Reload Firearm binds its exact item through its own plan binding.
                    if (!DualPistolActionBinding.IsBoundAction(blueprint) ||
                        ReferenceEquals(blueprint, BlueprintBootstrap.ReloadTestMusketAbility)) return;
                    item = DualPistolActionBinding.SoleEarlyPistol(__1.Caster);
                    if (item == null)
                    {
                        // Another single firearm (a musket): recorded, not bound, so an order whose firearm is put away
                        // (for example by switching to a set of two pistols) is cancelled before it acts.
                        ExactEquippedFirearmContext single;
                        string reason;
                        if (ExactEquippedFirearmResolver.TryResolve(__1.Caster, out single, out reason) && single != null)
                        {
                            DualPistolActionBinding.RecordOrderedFirearm(__1, single.Weapon);
                            DualPistolActionBinding.Log("dual.action-ordered-firearm", "ability=" + blueprint.name + ";item=" + single.Weapon.Blueprint.name);
                        }
                        return;
                    }
                }
                else if (ReferenceEquals(blueprint, gunslinger.QuickClear.StandardAbility) || ReferenceEquals(blueprint, gunslinger.QuickClear.MoveAbility) ||
                    GunChemist.GunChemistRuntime.IsClearMisfire(blueprint))
                    item = DualPistolActionBinding.ActionTarget(__1.Caster, c => c.Firearm.Repository.State.Condition == FirearmCondition.Broken);
                else if (ReferenceEquals(blueprint, gunslinger.LightningReload.Ability))
                    item = DualPistolActionBinding.ActionTarget(__1.Caster, c => Reloading.ReloadTestMusketRuntime.NeedsRound(c.Firearm) &&
                        c.EffectiveCondition != FirearmCondition.Wrecked);
                else if ((BlueprintBootstrap.RepairTestMusketAbility != null && ReferenceEquals(blueprint, BlueprintBootstrap.RepairTestMusketAbility)) ||
                    (BlueprintBootstrap.OverhaulTestMusketAbility != null && ReferenceEquals(blueprint, BlueprintBootstrap.OverhaulTestMusketAbility)))
                    item = DualPistolActionBinding.ActionTarget(__1.Caster, c => c.EffectiveCondition != FirearmCondition.Normal);
                else if (ReferenceEquals(blueprint, gunslinger.StunningShot.Ability) || ReferenceEquals(blueprint, gunslinger.DeathsShot.Ability) ||
                    DualPistolActionBinding.IsSelectorDeed(blueprint))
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
