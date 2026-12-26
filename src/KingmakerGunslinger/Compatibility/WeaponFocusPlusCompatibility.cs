using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Weapon Focus Plus lets a weapon feat cover its whole weapon group, looked up by category name in a map it reads once
    /// from its own groups.json. That file cannot know this mod's weapons. Their entries are added to the loaded map only:
    /// the file, and every entry the player put in it, stays untouched, and nothing survives a restart.
    /// </summary>
    internal static class WeaponFocusPlusCompatibility
    {
        private const string AssemblyName = "WeaponFocusPlus";
        private const string TypeName = "WeaponFocusPlus.WeaponFocus";
        private const string MapName = "WeaponGroupsMap";
        private static ModContext _context;
        private static bool _installed;
        private static IDictionary<string, string> _groups;
        private static WeaponFocusPlusEntry[] _added = new WeaponFocusPlusEntry[0];
        private static string[] _addedCategories = new string[0];
        private static bool _singleInstalled;

        internal static string Status { get; private set; }

        /// <summary>Waits for the first update, when every enabled mod has loaded in whatever order.</summary>
        internal static void Install(ModContext context)
        {
            if (_installed || context == null) return;
            _installed = true;
            _context = context;
            Status = "pending";
            context.ModEntry.OnUpdate += FirstUpdate;
        }

        private static void FirstUpdate(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            _context.ModEntry.OnUpdate -= FirstUpdate;
            Apply();
        }

        /// <summary>Safe to repeat: the previous additions are taken back first.</summary>
        internal static void Apply()
        {
            ModContext context = _context;
            if (context == null) return;
            try
            {
                Withdraw();
                Assembly[] matches = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(value => value.GetName().Name == AssemblyName).ToArray();
                if (matches.Length == 0)
                {
                    Status = "absent";
                    return;
                }
                Type type = matches.Length == 1 ? matches[0].GetType(TypeName, false) : null;
                PropertyInfo property = type == null ? null : type.GetProperty(MapName,
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                var groups = property == null || property.GetIndexParameters().Length != 0 ? null
                    : property.GetValue(null, null) as Dictionary<string, string>;
                if (groups == null)
                {
                    Status = "incompatible";
                    context.Logger.Warning("weapon-focus-plus", "groups.refused",
                        "This version of Weapon Focus Plus has no readable weapon group map; it was left unchanged.");
                    return;
                }
                InstallFirearmLabels(context, type);
                // First, so that no weapon can join a group while its feats could count twice.
                InstallSingleApplication(context);
                var skipped = new List<string>();
                _groups = groups;
                _added = WeaponFocusPlusGroupPolicy.Add(groups, WeaponFocusPlusGroupPolicy.Enabled(
                    context.FeatureModules.Active.ElvenBranchedSpears, context.FeatureModules.Active.EasternWeapons), skipped);
                _addedCategories = _added.Select(value => value.Category).ToArray();
                Status = "ready";
                string message = "added=" + string.Join(",", _added.Select(value => value.Weapon + ":" + value.Group).ToArray()) +
                    ";skipped=" + string.Join(",", skipped.ToArray());
                if (skipped.Count == 0) context.Logger.Info("weapon-focus-plus", "groups.ready", message);
                else context.Logger.Warning("weapon-focus-plus", "groups.partial", message);
            }
            catch (Exception exception)
            {
                Withdraw();
                Status = "failed";
                context.Logger.Failure("weapon-focus-plus", "groups.failed",
                    "Weapon Focus Plus was left without this mod's weapons.", exception);
            }
        }

        // The two places where Weapon Focus Plus writes the weapon's group on an item. It reads the group from the weapon
        // category, which on a firearm is only its crossbow engine adapter (ADR-0004), so a firearm keeps its own text.
        private static readonly KeyValuePair<string, Type>[] LabelPatches =
        {
            new KeyValuePair<string, Type>("BlueprintItemWeapon_SubtypeName_Getter_Patch", typeof(BlueprintItemWeapon)),
            new KeyValuePair<string, Type>("UIUtilityItem_GetHandUse_Patch", typeof(ItemEntity))
        };

        internal static string LabelStatus { get; private set; }

        private static void InstallFirearmLabels(ModContext context, Type type)
        {
            if (LabelStatus == "ready") return;
            var prefix = typeof(WeaponFocusPlusCompatibility).GetMethod("LabelsWeapon", BindingFlags.Static | BindingFlags.NonPublic);
            var installed = new List<MethodInfo>();
            try
            {
                MethodInfo[] targets = LabelPatches.Select(patch =>
                {
                    Type owner = type.GetNestedType(patch.Key, BindingFlags.Public | BindingFlags.NonPublic);
                    MethodInfo method = owner == null ? null : owner.GetMethod("Postfix",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
                        new[] { patch.Value, typeof(string).MakeByRefType() }, null);
                    if (method == null || method.ReturnType != typeof(void))
                        throw new MissingMethodException(type.FullName + "+" + patch.Key, "Postfix");
                    return method;
                }).ToArray();
                foreach (MethodInfo target in targets)
                {
                    context.Harmony.Patch(target, new HarmonyMethod(prefix), null, null);
                    installed.Add(target);
                }
                LabelStatus = "ready";
                context.Logger.Info("weapon-focus-plus", "firearm-labels.ready", "labels=" + installed.Count);
            }
            catch (Exception exception)
            {
                foreach (MethodInfo target in installed) context.Harmony.Unpatch(target, prefix);
                LabelStatus = "incompatible";
                context.Logger.Failure("weapon-focus-plus", "firearm-labels.refused",
                    "This version of Weapon Focus Plus labels items differently; firearms may still show a crossbow group.", exception);
            }
        }

        private static bool LabelsWeapon(object __0)
        {
            var blueprint = __0 as BlueprintItemWeapon;
            var item = __0 as ItemEntityWeapon;
            return !Feats.FirearmCrossbowFeatIsolation.IsFirearm(blueprint ?? (item == null ? null : item.Blueprint));
        }

        internal static void Withdraw()
        {
            if (_groups != null) WeaponFocusPlusGroupPolicy.Remove(_groups, _added);
            _groups = null;
            _added = new WeaponFocusPlusEntry[0];
            _addedCategories = new string[0];
        }

        // The native feats that add up when two copies cover one weapon. The others only switch something on.
        private static void InstallSingleApplication(ModContext context)
        {
            if (_singleInstalled) return;
            var prefix = typeof(WeaponFocusPlusCompatibility).GetMethod("AppliesOnce", BindingFlags.Static | BindingFlags.NonPublic);
            var targets = new[]
            {
                Handler(typeof(WeaponFocusParametrized), typeof(RuleCalculateAttackBonusWithoutTarget)),
                Handler(typeof(WeaponSpecializationParametrized), typeof(RuleCalculateWeaponStats)),
                Handler(typeof(WeaponMasteryParametrized), typeof(RuleCalculateWeaponStats))
            };
            var installed = new List<MethodInfo>();
            try
            {
                foreach (MethodInfo target in targets)
                {
                    context.Harmony.Patch(target, new HarmonyMethod(prefix), null, null);
                    installed.Add(target);
                }
                _singleInstalled = true;
            }
            catch
            {
                foreach (MethodInfo target in installed) context.Harmony.Unpatch(target, prefix);
                throw;
            }
        }

        private static MethodInfo Handler(Type type, Type rule)
        {
            MethodInfo method = type.GetMethod("OnEventAboutToTrigger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly, null, new[] { rule }, null);
            if (method == null) throw new MissingMethodException(type.FullName, "OnEventAboutToTrigger(" + rule.Name + ")");
            return method;
        }

        private static bool AppliesOnce(ParametrizedFeatureComponent __instance, object __0)
        {
            string[] added = _addedCategories;
            if (added.Length == 0) return true;
            var fact = __instance.Fact as Feature;
            var stats = __0 as RuleCalculateWeaponStats;
            var bonus = __0 as RuleCalculateAttackBonusWithoutTarget;
            ItemEntityWeapon weapon = stats != null ? stats.Weapon : bonus == null ? null : bonus.Weapon;
            if (fact == null || __instance.Owner == null || weapon == null || weapon.Blueprint == null) return true;
            WeaponCategory category = weapon.Blueprint.Category;
            // Weapon Focus Plus widens this comparison to the weapon group, exactly as it does inside the feat itself.
            Feature[] covering = __instance.Owner.Progression.Features.Enumerable.Where(value => value.Active &&
                ReferenceEquals(value.Blueprint, fact.Blueprint) && !ReferenceEquals(value.Param, null) &&
                value.Param.WeaponCategory.HasValue && value.Param == category).ToArray();
            return WeaponFocusPlusGroupPolicy.Applies(covering.Select(value => value.Param.WeaponCategory.Value.ToString()).ToArray(),
                Array.IndexOf(covering, fact), category.ToString(), added);
        }
    }
}
