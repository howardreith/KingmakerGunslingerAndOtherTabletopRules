using System;
using System.Globalization;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Development;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Diagnostics
{
    /// <summary>
    /// Resolves firearm identity from a concrete weapon item and its exact weapon-type marker.
    /// Reused Heavy Crossbow categories or names never establish firearm identity.
    /// </summary>
    internal static class FirearmMarkerLookup
    {
        private static readonly object AccessGate = new object();
        private static WeaponBlueprintAccess _weaponTypeAccess;

        /// <summary>
        /// The firearm identity of the event's weapon, for a rule to decide on. Every attack in the game asks this, so the
        /// native attack events are read through their typed members and no name is read. The trace, which prints the names,
        /// uses <see cref="DescribeRuleEvent"/>; both agree on the weapon, the marker count and the definition.
        /// </summary>
        internal static FirearmMarkerSnapshot ReadFromRuleEvent(object ruleEvent)
        {
            ItemEntityWeapon weapon;
            if (!TryReadKnownEvent(ruleEvent, out weapon)) return DescribeRuleEvent(ruleEvent);
            if (weapon == null) return FirearmMarkerSnapshot.NoWeapon();
            BlueprintItemWeapon blueprint = weapon.Blueprint;
            BlueprintWeaponType type = ReferenceEquals(blueprint, null) ? null : blueprint.Type;
            // An incomplete blueprint is reported, or refused, by the full read.
            if (ReferenceEquals(type, null)) return DescribeRuleEvent(ruleEvent);

            FirearmDefinitionComponent marker;
            int count = FirearmMarkers.Count(type, out marker);
            return count == 0
                ? FirearmMarkerSnapshot.Unmarked
                : FirearmMarkerSnapshot.Identity(true, count, count == 1 ? marker.Definition : null);
        }

        /// <summary>
        /// Reads the weapon of the engine's own attack events. False means that the event is of another type, or lacks what
        /// these types always have, and that only the search by member name can answer. True with a null weapon means that
        /// the search would find none.
        /// </summary>
        private static bool TryReadKnownEvent(object ruleEvent, out ItemEntityWeapon weapon)
        {
            weapon = null;
            if (ruleEvent == null) return true;
            Type type = ruleEvent.GetType();
            if (type == typeof(RuleAttackRoll))
            {
                var roll = (RuleAttackRoll)ruleEvent;
                weapon = roll.WeaponStats == null ? null : roll.Weapon;
                return weapon != null;
            }
            if (type == typeof(RuleAttackWithWeapon))
            {
                weapon = ((RuleAttackWithWeapon)ruleEvent).Weapon;
                return weapon != null;
            }
            if (type != typeof(RuleCalculateAC)) return false;
            // The armor-class event has no weapon of its own; only the rule that caused it can name one.
            RuleReason reason = ((RuleCalculateAC)ruleEvent).Reason;
            RulebookEvent cause = reason == null ? null : reason.Rule;
            return cause == null || !(cause is RuleCalculateAC) && TryReadKnownEvent(cause, out weapon);
        }

        internal static FirearmMarkerSnapshot DescribeRuleEvent(object ruleEvent)
        {
            object weapon;
            if (!TryResolveWeapon(ruleEvent, out weapon))
            {
                return FirearmMarkerSnapshot.NoWeapon();
            }

            return ReadFromWeapon(weapon);
        }

        internal static bool TryResolveWeapon(object ruleEvent, out object weapon)
        {
            weapon = null;
            if (ruleEvent == null)
            {
                return false;
            }

            ItemEntityWeapon known;
            if (TryReadKnownEvent(ruleEvent, out known))
            {
                weapon = known;
                return known != null;
            }

            object candidate;
            string ignored;
            if (ReflectionAccess.TryGetFirstNonNullMember(
                ruleEvent,
                new[] { "Weapon", "m_Weapon" },
                out candidate,
                out ignored))
            {
                weapon = candidate;
                return true;
            }

            string[] paths =
            {
                "RuleAttackWithWeapon.Weapon",
                "AttackWithWeapon.Weapon",
                "Attack.Weapon",
                "Reason.Rule.Weapon",
                "Reason.Event.Weapon"
            };
            foreach (string path in paths)
            {
                if (ReflectionAccess.TryGetPath(ruleEvent, path, out candidate) && candidate != null)
                {
                    weapon = candidate;
                    return true;
                }
            }

            return false;
        }

        private static FirearmMarkerSnapshot ReadFromWeapon(object weapon)
        {
            object blueprintObject;
            string ignored;
            if (!ReflectionAccess.TryGetFirstNonNullMember(
                weapon,
                new[] { "Blueprint", "m_Blueprint" },
                out blueprintObject,
                out ignored))
            {
                return new FirearmMarkerSnapshot(
                    true,
                    -1,
                    null,
                    DescribeObject(weapon),
                    ReadFirstString(weapon, "UniqueId", "Id", "EntityId"),
                    "<unavailable>",
                    "<unavailable>",
                    "<unavailable>",
                    "<unavailable>");
            }

            BlueprintItemWeapon itemBlueprint = blueprintObject as BlueprintItemWeapon;
            if (itemBlueprint == null)
            {
                return new FirearmMarkerSnapshot(
                    true,
                    -1,
                    null,
                    DescribeObject(weapon),
                    ReadFirstString(weapon, "UniqueId", "Id", "EntityId"),
                    DescribeObject(blueprintObject),
                    ReadBlueprintId(blueprintObject),
                    "<unavailable>",
                    "<unavailable>");
            }

            BlueprintWeaponType weaponType = GetWeaponTypeAccess().Get(itemBlueprint);
            FirearmDefinitionComponent marker;
            int markers = FirearmMarkers.Count(weaponType, out marker);
            FirearmDefinition definition = markers == 1 ? marker.Definition : null;

            return new FirearmMarkerSnapshot(
                true,
                markers,
                definition,
                DescribeObject(weapon),
                ReadFirstString(weapon, "UniqueId", "Id", "EntityId"),
                itemBlueprint.name,
                ReadBlueprintId(itemBlueprint),
                weaponType.name,
                ReadBlueprintId(weaponType));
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

        private static string ReadBlueprintId(object blueprint)
        {
            return ReadFirstString(blueprint, "AssetGuid", "m_AssetGuid", "AssetId");
        }

        private static string ReadFirstString(object source, params string[] members)
        {
            object value;
            string ignored;
            if (!ReflectionAccess.TryGetFirstNonNullMember(
                source,
                members,
                out value,
                out ignored))
            {
                return "<unavailable>";
            }

            return ConvertToInvariantString(value);
        }

        private static string DescribeObject(object value)
        {
            if (value == null)
            {
                return "<unavailable>";
            }

            object name;
            string ignored;
            if (ReflectionAccess.TryGetFirstNonNullMember(
                value,
                new[] { "Name", "name" },
                out name,
                out ignored))
            {
                return ConvertToInvariantString(name);
            }

            return value.GetType().FullName;
        }

        private static string ConvertToInvariantString(object value)
        {
            if (value == null)
            {
                return "<null>";
            }

            IFormattable formattable = value as IFormattable;
            return formattable == null
                ? value.ToString()
                : formattable.ToString(null, CultureInfo.InvariantCulture);
        }
    }
}
