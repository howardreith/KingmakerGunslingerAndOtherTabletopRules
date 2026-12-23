using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
                var skipped = new List<string>();
                _groups = groups;
                _added = WeaponFocusPlusGroupPolicy.Add(groups, WeaponFocusPlusGroupPolicy.Enabled(
                    context.FeatureModules.Active.ElvenBranchedSpears, context.FeatureModules.Active.EasternWeapons), skipped);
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

        internal static void Withdraw()
        {
            if (_groups != null) WeaponFocusPlusGroupPolicy.Remove(_groups, _added);
            _groups = null;
            _added = new WeaponFocusPlusEntry[0];
        }
    }
}
