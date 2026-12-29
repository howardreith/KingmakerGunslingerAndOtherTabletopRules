using System;
using System.Globalization;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Development;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// Kingmaker adapter that resolves only concrete ItemEntityWeapon instances whose
    /// exact BlueprintWeaponType contains one FirearmDefinitionComponent.
    /// </summary>
    internal sealed class KingmakerFirearmRuntimeItemResolver : IFirearmRuntimeItemResolver
    {
        private static readonly string[] ItemBlueprintMembers =
        {
            "Blueprint",
            "m_Blueprint",
            "BlueprintItem",
            "ItemBlueprint"
        };

        private static readonly string[] RuntimeIdMembers =
        {
            "UniqueId",
            "m_UniqueId",
            "Id",
            "m_Id",
            "EntityId"
        };

        // The game's items have none of the members above.
        private const string NoRuntimeId = "<unavailable>";

        private readonly WeaponBlueprintAccess _weaponTypeAccess;

        internal KingmakerFirearmRuntimeItemResolver()
        {
            _weaponTypeAccess = WeaponBlueprintAccess.Resolve();
        }

        public bool TryResolve(
            object candidate,
            out ResolvedFirearmItem firearm,
            out string rejectionReason)
        {
            firearm = null;
            if (candidate == null)
            {
                rejectionReason = "No runtime weapon item was supplied.";
                return false;
            }

            if (candidate is BlueprintScriptableObject)
            {
                rejectionReason = "Blueprint objects are definitions, not concrete firearm item instances.";
                return false;
            }

            if (!IsItemEntityWeapon(candidate.GetType()))
            {
                rejectionReason = string.Format(
                    CultureInfo.InvariantCulture,
                    "Runtime candidate type '{0}' is not an ItemEntityWeapon.",
                    candidate.GetType().FullName);
                return false;
            }

            // Every held firearm is this exact type, and each decision about one resolves it again. The search by member name
            // is for any other shape.
            ItemEntityWeapon known = candidate.GetType() == typeof(ItemEntityWeapon) ? (ItemEntityWeapon)candidate : null;
            object blueprintObject = known == null ? null : known.Blueprint;
            string blueprintMember = ItemBlueprintMembers[0];
            if (ReferenceEquals(blueprintObject, null) && !ReflectionAccess.TryGetFirstNonNullMember(
                candidate,
                ItemBlueprintMembers,
                out blueprintObject,
                out blueprintMember))
            {
                rejectionReason = "The runtime ItemEntityWeapon exposes no readable item blueprint.";
                return false;
            }

            BlueprintItemWeapon itemBlueprint = blueprintObject as BlueprintItemWeapon;
            if (itemBlueprint == null)
            {
                rejectionReason = string.Format(
                    CultureInfo.InvariantCulture,
                    "The runtime weapon's {0} member is not a BlueprintItemWeapon.",
                    blueprintMember);
                return false;
            }

            BlueprintWeaponType weaponType;
            try
            {
                weaponType = itemBlueprint.Type;
                if (ReferenceEquals(weaponType, null)) weaponType = _weaponTypeAccess.Get(itemBlueprint);
            }
            catch (Exception exception)
            {
                rejectionReason = string.Format(
                    CultureInfo.InvariantCulture,
                    "The runtime weapon's BlueprintWeaponType could not be read: {0}: {1}",
                    exception.GetType().Name,
                    exception.Message);
                return false;
            }

            FirearmDefinitionComponent marker;
            int markers = FirearmMarkers.Count(weaponType, out marker);
            if (markers != 1)
            {
                rejectionReason = string.Format(
                    CultureInfo.InvariantCulture,
                    "Weapon type '{0}' contains {1} firearm markers; exactly one is required.",
                    weaponType.name,
                    markers);
                return false;
            }

            FirearmDefinition definition;
            try
            {
                definition = marker.Definition;
            }
            catch (Exception exception)
            {
                rejectionReason = string.Format(
                    CultureInfo.InvariantCulture,
                    "The firearm marker could not produce a valid definition: {0}: {1}",
                    exception.GetType().Name,
                    exception.Message);
                return false;
            }

            firearm = new ResolvedFirearmItem(
                candidate,
                definition,
                known == null ? DescribeObject(candidate) : ReadName(known),
                known == null ? ReadFirstString(candidate, RuntimeIdMembers) : NoRuntimeId,
                itemBlueprint.name,
                ReadBlueprintId(itemBlueprint),
                weaponType.name,
                ReadBlueprintId(weaponType));
            rejectionReason = null;
            return true;
        }

        private static bool IsItemEntityWeapon(Type runtimeType)
        {
            for (Type current = runtimeType; current != null; current = current.BaseType)
            {
                if (string.Equals(
                    current.FullName,
                    "Kingmaker.Items.ItemEntityWeapon",
                    StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // As DescribeObject answers for this type, including a name that is missing or cannot be read.
        private static string ReadName(ItemEntityWeapon weapon)
        {
            try { return weapon.Name ?? weapon.GetType().FullName; }
            catch (Exception) { return weapon.GetType().FullName; }
        }

        private static string ReadBlueprintId(BlueprintScriptableObject blueprint)
        {
            if (blueprint.AssetGuid != null) return blueprint.AssetGuid;
            return ReadFirstString(
                blueprint,
                new[] { "AssetGuid", "m_AssetGuid", "AssetId" });
        }

        private static string ReadFirstString(object source, string[] members)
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
