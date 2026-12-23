using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Feats;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Call of the Wild also reads the wielded weapon's category: Sacred Weapon and Focused Weapon replace damage dice, and
    /// the Arsenal Chaplain adds weapon training, for a weapon whose Weapon Focus the character has. Weapon Focus (Light
    /// Crossbow) therefore improved a pistol. These rules now pass over firearms, as the native ones do. No replacement
    /// benefit is invented for firearm Weapon Focus. Nothing is installed without Call of the Wild.
    /// </summary>
    internal static class CotwFirearmCategoryIsolation
    {
        private const string Mechanics = "CallOfTheWild.NewMechanics.";
        private const string RankPatch = "CallOfTheWild.WeaponTrainingMechanics.Patch_UnitPartWeaponTraining_GetWeaponRank";
        private const string RequiredFeatures = "required_parametrized_features";
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
            BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static readonly Dictionary<Type, FieldInfo> Required = new Dictionary<Type, FieldInfo>();
        private static ModContext _context;
        private static bool _done;

        internal static string Status { get; private set; }

        internal static void Install(ModContext context)
        {
            if (_done || context == null || _context != null) return;
            _context = context;
            Status = "pending";
            if (!TryInstall()) context.ModEntry.OnUpdate += FirstUpdate;
        }

        private static void FirstUpdate(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            _context.ModEntry.OnUpdate -= FirstUpdate;
            if (!TryInstall()) Status = "absent";
        }

        private static bool TryInstall()
        {
            if (_done) return true;
            Assembly[] matches = AppDomain.CurrentDomain.GetAssemblies()
                .Where(value => value.GetName().Name == "CallOfTheWild").ToArray();
            if (matches.Length == 0) return false;
            _done = true;
            var installed = new List<KeyValuePair<MethodInfo, MethodInfo>>();
            try
            {
                if (matches.Length != 1) throw new InvalidOperationException("Ambiguous Call of the Wild assembly.");
                Assembly cotw = matches[0];
                MethodInfo category = Own("SkipCategoryRule"), rank = Own("SkipWeaponRank");
                var patches = new List<KeyValuePair<MethodInfo, MethodInfo>>();
                foreach (string name in new[] { "WeaponTrainingIfHasParametrizedFeatures", "ContextWeaponDamageDiceReplacement" })
                {
                    Type type = cotw.GetType(Mechanics + name, true);
                    FieldInfo required = type.GetField(RequiredFeatures, Declared);
                    if (required == null || !typeof(Array).IsAssignableFrom(required.FieldType))
                        throw new MissingFieldException(type.FullName, RequiredFeatures);
                    Required[type] = required;
                    patches.Add(Pair(Handler(type, typeof(RuleCalculateWeaponStats)), category));
                    if (name == "WeaponTrainingIfHasParametrizedFeatures")
                        patches.Add(Pair(Handler(type, typeof(RuleCalculateAttackBonusWithoutTarget)), category));
                }
                patches.Add(Pair(Handler(cotw.GetType(Mechanics + "ContextWeaponDamageDiceReplacementForSpecificCategory", true),
                    typeof(RuleCalculateWeaponStats)), category));
                MethodInfo ranks = cotw.GetType(RankPatch, true).GetMethod("Postfix", Declared);
                ParameterInfo[] parameters = ranks == null ? new ParameterInfo[0] : ranks.GetParameters();
                if (parameters.Length != 3 || parameters[1].ParameterType != typeof(ItemEntityWeapon))
                    throw new MissingMethodException(RankPatch, "Postfix");
                patches.Add(Pair(ranks, rank));
                foreach (KeyValuePair<MethodInfo, MethodInfo> patch in patches)
                {
                    _context.Harmony.Patch(patch.Key, new HarmonyMethod(patch.Value), null, null);
                    installed.Add(patch);
                }
                Status = "ready";
                _context.Logger.Info("cotw-firearm-categories", "isolated", "handlers=" + installed.Count);
            }
            catch (Exception exception)
            {
                foreach (KeyValuePair<MethodInfo, MethodInfo> patch in installed) _context.Harmony.Unpatch(patch.Key, patch.Value);
                Status = "refused";
                _context.Logger.Failure("cotw-firearm-categories", "refused",
                    "Call of the Wild's crossbow category rules could not be separated from firearms.", exception);
            }
            return true;
        }

        private static KeyValuePair<MethodInfo, MethodInfo> Pair(MethodInfo target, MethodInfo prefix)
        {
            return new KeyValuePair<MethodInfo, MethodInfo>(target, prefix);
        }

        private static MethodInfo Own(string name)
        {
            return typeof(CotwFirearmCategoryIsolation).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
        }

        private static MethodInfo Handler(Type type, Type rule)
        {
            MethodInfo method = type.GetMethod("OnEventAboutToTrigger", Declared, null, new[] { rule }, null);
            if (method == null || method.ReturnType != typeof(void))
                throw new MissingMethodException(type.FullName, "OnEventAboutToTrigger(" + rule.Name + ")");
            return method;
        }

        private static bool SkipCategoryRule(object __instance, object __0)
        {
            bool firearm = FirearmCrossbowFeatIsolation.IsFirearm(FirearmCrossbowFeatIsolation.WeaponOf(__0));
            if (!firearm) return true;
            // With no required feature the component applies to every weapon, so it has nothing to do with crossbows.
            FieldInfo required;
            bool compares = !Required.TryGetValue(__instance.GetType(), out required) ||
                (required.GetValue(__instance) as Array ?? new object[0]).Length != 0;
            return !FirearmCategoryIsolationPolicy.Skips(true, compares);
        }

        // The same method adds two-handed weapon training to melee weapons, so a firearm swung as a club keeps it.
        private static bool SkipWeaponRank(ItemEntityWeapon __1)
        {
            return __1 == null || !__1.Blueprint.IsRanged || !FirearmCrossbowFeatIsolation.IsFirearm(__1);
        }
    }
}
