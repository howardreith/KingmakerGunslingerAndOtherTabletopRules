using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Gunsmithing;

namespace KingmakerGunslinger.Actions
{
    /// <summary>
    /// Resolves exactly one marked firearm across both hands. Marker validation is
    /// deliberately completed before state-repository access, so an ordinary native
    /// weapon cannot acquire firearm metadata during an availability query.
    /// </summary>
    internal static class ExactEquippedFirearmResolver
    {
        private static readonly object AccessGate = new object();
        private static WeaponBlueprintAccess _weaponTypeAccess;

        internal static bool TryResolve(
            UnitDescriptor caster,
            out ExactEquippedFirearmContext context,
            out string reason)
        {
            context = null;
            reason = null;
            if (caster == null)
            {
                reason = "No concrete caster descriptor is available.";
                return false;
            }

            if (caster.Body == null)
            {
                reason = "The caster has no equipment body.";
                return false;
            }

            // Most attackers hold no firearm at all.
            if (!IsMarkedFirearm(caster.Body.PrimaryHand == null ? null : caster.Body.PrimaryHand.MaybeWeapon) &&
                !IsMarkedFirearm(caster.Body.SecondaryHand == null ? null : caster.Body.SecondaryHand.MaybeWeapon))
            {
                reason = "Equip exactly one marked firearm.";
                return false;
            }

            var equipped = new List<ItemEntityWeapon>();
            AddDistinct(equipped, caster.Body.PrimaryHand == null
                ? null
                : caster.Body.PrimaryHand.MaybeWeapon);
            AddDistinct(equipped, caster.Body.SecondaryHand == null
                ? null
                : caster.Body.SecondaryHand.MaybeWeapon);

            var marked = new List<MarkedWeapon>();
            foreach (ItemEntityWeapon weapon in equipped)
            {
                FirearmDefinition definition;
                if (TryReadDefinition(weapon, out definition))
                {
                    marked.Add(new MarkedWeapon(weapon, definition));
                }
            }

            if (marked.Count != 1)
            {
                reason = "More than one distinct marked firearm is equipped; target selection is ambiguous.";
                return false;
            }

            return TryBuild(caster, marked[0].Weapon, marked[0].Definition,
                HandOf(caster, marked[0].Weapon), out context, out reason);
        }

        /// <summary>
        /// Resolves the intended item only: it must be a marked firearm held in one of the caster's hands right now.
        /// Used where the action or attack context already names the item (a scheduled attack, a hand-targeted reload),
        /// so two held firearms are never ambiguous and nothing defaults to the primary hand.
        /// </summary>
        internal static bool TryResolveItem(
            UnitDescriptor caster,
            ItemEntityWeapon intended,
            out ExactEquippedFirearmContext context,
            out string reason)
        {
            context = null;
            reason = null;
            if (caster == null || caster.Body == null)
            {
                reason = "No concrete caster descriptor is available.";
                return false;
            }

            if (intended == null)
            {
                reason = "No firearm was named.";
                return false;
            }

            FirearmHand? hand = HandOf(caster, intended);
            if (!hand.HasValue)
            {
                reason = "The named firearm is not held in either hand.";
                return false;
            }

            FirearmDefinition definition;
            if (!TryReadDefinition(intended, out definition))
            {
                reason = "The named weapon is not a marked firearm.";
                return false;
            }

            return TryBuild(caster, intended, definition, hand, out context, out reason);
        }

        /// <summary>
        /// True when both hands hold distinct marked firearms of the supported early-pistol family (definition Era Early,
        /// Kind Pistol). Other two-firearm combinations keep the single-firearm ambiguity rules.
        /// </summary>
        internal static bool TryResolveDualEarlyPistols(
            UnitDescriptor caster,
            out ExactEquippedFirearmContext primary,
            out ExactEquippedFirearmContext secondary)
        {
            primary = null;
            secondary = null;
            ItemEntityWeapon first = caster == null || caster.Body == null || caster.Body.PrimaryHand == null
                ? null : caster.Body.PrimaryHand.MaybeWeapon;
            ItemEntityWeapon second = caster == null || caster.Body == null || caster.Body.SecondaryHand == null
                ? null : caster.Body.SecondaryHand.MaybeWeapon;
            if (first == null || second == null || ReferenceEquals(first, second)) return false;
            if (!IsEarlyPistol(first) || !IsEarlyPistol(second)) return false;
            string reason;
            return TryResolveItem(caster, first, out primary, out reason) &&
                TryResolveItem(caster, second, out secondary, out reason);
        }

        /// <summary>
        /// The target of a maintenance action that acts on one firearm (reload, Quick Clear, Repair Firearm, Lightning
        /// Reload): the single held firearm; with two held early pistols, the off-hand pistol while the unit's "Use
        /// Off-Hand Pistol" choice is on, otherwise the main-hand pistol, or the off-hand pistol when only it is one the
        /// action applies to. When the chosen pistol does not qualify, its state explains why the action is unavailable.
        /// </summary>
        internal static bool TryResolveActionTarget(
            UnitDescriptor caster,
            Func<ExactEquippedFirearmContext, bool> applies,
            out ExactEquippedFirearmContext context,
            out string reason)
        {
            if (TryResolve(caster, out context, out reason)) return true;
            ExactEquippedFirearmContext primary, secondary;
            if (!TryResolveDualEarlyPistols(caster, out primary, out secondary)) return false;
            if (DualPistolSelection.PrefersOffHand(caster)) context = secondary;
            else context = applies != null && !applies(primary) && applies(secondary) ? secondary : primary;
            reason = null;
            return true;
        }

        /// <summary>
        /// The target of a firearm deed that acts with one firearm: the single held firearm; with two held early pistols,
        /// the pistol the unit's "Use Off-Hand Pistol" choice selects (off hand when on, main hand when off). Never
        /// ambiguous; the single-firearm attack-order path keeps <see cref="TryResolve"/>.
        /// </summary>
        internal static bool TryResolveSelected(UnitDescriptor caster, out ExactEquippedFirearmContext context, out string reason)
        {
            // Inside a bound command's own evaluation or delivery, its chosen pistol is the target, not the current
            // selection: the order keeps the pistol it was given for. A chosen pistol no longer held fails.
            ItemEntityWeapon bound = DualPistolCommandScope.BoundFor(caster);
            if (bound != null)
            {
                if (TryResolveItem(caster, bound, out context, out reason)) return true;
                context = null;
                reason = DualPistolActionBinding.ChosenPistolGone;
                return false;
            }
            if (TryResolve(caster, out context, out reason)) return true;
            ExactEquippedFirearmContext primary, secondary;
            if (!TryResolveDualEarlyPistols(caster, out primary, out secondary)) return false;
            context = DualPistolSelection.PrefersOffHand(caster) ? secondary : primary;
            reason = null;
            return true;
        }

        internal static bool IsDualEarlyPistols(UnitDescriptor caster)
        {
            ItemEntityWeapon first = caster == null || caster.Body == null || caster.Body.PrimaryHand == null
                ? null : caster.Body.PrimaryHand.MaybeWeapon;
            ItemEntityWeapon second = caster == null || caster.Body == null || caster.Body.SecondaryHand == null
                ? null : caster.Body.SecondaryHand.MaybeWeapon;
            return first != null && second != null && !ReferenceEquals(first, second) &&
                IsEarlyPistol(first) && IsEarlyPistol(second);
        }

        /// <summary>Membership of the supported early-pistol family comes from the firearm definition, not names.</summary>
        internal static bool IsEarlyPistol(ItemEntityWeapon weapon)
        {
            FirearmDefinition definition;
            return TryReadDefinition(weapon, out definition) &&
                definition.Era == FirearmEra.Early && definition.Kind == FirearmKind.Pistol;
        }

        /// <summary>The weapon type's single firearm definition, read-only.</summary>
        internal static bool TryReadFirearmDefinition(ItemEntityWeapon weapon, out FirearmDefinition definition)
        {
            return TryReadDefinition(weapon, out definition);
        }

        internal static bool IsMarkedFirearm(ItemEntityWeapon weapon)
        {
            FirearmDefinition definition;
            return TryReadDefinition(weapon, out definition);
        }

        private static FirearmHand? HandOf(UnitDescriptor caster, ItemEntityWeapon weapon)
        {
            if (caster == null || caster.Body == null || weapon == null) return null;
            if (caster.Body.PrimaryHand != null &&
                ReferenceEquals(caster.Body.PrimaryHand.MaybeWeapon, weapon)) return FirearmHand.Primary;
            if (caster.Body.SecondaryHand != null &&
                ReferenceEquals(caster.Body.SecondaryHand.MaybeWeapon, weapon)) return FirearmHand.Secondary;
            return null;
        }

        private static bool TryBuild(
            UnitDescriptor caster,
            ItemEntityWeapon weapon,
            FirearmDefinition definition,
            FirearmHand? hand,
            out ExactEquippedFirearmContext context,
            out string reason)
        {
            context = null;
            FirearmItemStateSnapshot firearm;
            if (!FirearmRuntimeState.Service.TryGetOrCreate(weapon, out firearm, out reason))
            {
                return false;
            }

            BatteredFirearmUseDecision use =
                new BatteredFirearmRuntimeUseResolver().Evaluate(
                    weapon, caster.Unit,
                    firearm.Repository.State.Condition, 0);
            context = new ExactEquippedFirearmContext(
                weapon,
                definition,
                firearm,
                use.EffectiveCondition,
                hand ?? FirearmHand.Primary);
            return true;
        }

        private static bool TryReadDefinition(
            ItemEntityWeapon weapon,
            out FirearmDefinition definition)
        {
            definition = null;
            if (weapon == null || weapon.Blueprint == null)
            {
                return false;
            }

            BlueprintWeaponType weaponType = weapon.Blueprint.Type;
            // The validated reader names the item in its refusal of an incomplete blueprint.
            if (ReferenceEquals(weaponType, null)) weaponType = GetWeaponTypeAccess().Get(weapon.Blueprint);
            FirearmDefinitionComponent marker = FirearmMarkers.Single(weaponType);
            if (ReferenceEquals(marker, null)) return false;
            definition = marker.Definition;
            return definition != null;
        }

        private static WeaponBlueprintAccess GetWeaponTypeAccess()
        {
            lock (AccessGate)
            {
                if (_weaponTypeAccess == null)
                {
                    _weaponTypeAccess = WeaponBlueprintAccess.Resolve();
                }

                return _weaponTypeAccess;
            }
        }

        private static void AddDistinct(
            ICollection<ItemEntityWeapon> candidates,
            ItemEntityWeapon candidate)
        {
            if (candidate == null)
            {
                return;
            }

            foreach (ItemEntityWeapon existing in candidates)
            {
                if (ReferenceEquals(existing, candidate))
                {
                    return;
                }
            }

            candidates.Add(candidate);
        }

        private sealed class MarkedWeapon
        {
            internal MarkedWeapon(ItemEntityWeapon weapon, FirearmDefinition definition)
            {
                Weapon = weapon;
                Definition = definition;
            }

            internal ItemEntityWeapon Weapon { get; private set; }

            internal FirearmDefinition Definition { get; private set; }
        }
    }
}
