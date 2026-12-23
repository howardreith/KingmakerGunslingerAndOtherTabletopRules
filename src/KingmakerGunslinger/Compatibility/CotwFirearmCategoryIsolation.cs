using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Parts;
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
        private const string TwoHandedTraining = "88da2a5dfc505054f933bb81014e864f";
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
            MethodInfo ranks = null, rank = Own("FirearmWeaponRank");
            try
            {
                if (matches.Length != 1) throw new InvalidOperationException("Ambiguous Call of the Wild assembly.");
                Assembly cotw = matches[0];
                MethodInfo category = Own("SkipCategoryRule");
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
                // Call of the Wild's own rank patch must not be touched here: its class reads the blueprint library when it
                // is first prepared, and that library is not loaded yet. This runs after it, on the game's method.
                MethodInfo target = typeof(UnitPartWeaponTraining).GetMethod("GetWeaponRank", Declared, null,
                    new[] { typeof(ItemEntityWeapon) }, null);
                if (target == null || target.ReturnType != typeof(int))
                    throw new MissingMethodException(typeof(UnitPartWeaponTraining).FullName, "GetWeaponRank");
                foreach (KeyValuePair<MethodInfo, MethodInfo> patch in patches)
                {
                    _context.Harmony.Patch(patch.Key, new HarmonyMethod(patch.Value), null, null);
                    installed.Add(patch);
                }
                var last = new HarmonyMethod(rank);
                last.prioritiy = Priority.Last;
                _context.Harmony.Patch(target, null, last, null);
                ranks = target;
                Status = "ready";
                _context.Logger.Info("cotw-firearm-categories", "isolated", "handlers=" + (installed.Count + 1));
            }
            catch (Exception exception)
            {
                foreach (KeyValuePair<MethodInfo, MethodInfo> patch in installed) _context.Harmony.Unpatch(patch.Key, patch.Value);
                if (ranks != null) _context.Harmony.Unpatch(ranks, rank);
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

        // A firearm belongs to no fighter weapon group, so its native rank is always zero. What remains is what Call of the
        // Wild added: its two-handed training, which a two-handed firearm swung as a club keeps, and the crossbow match.
        private static void FirearmWeaponRank(UnitPartWeaponTraining __instance, ItemEntityWeapon __0, ref int __result)
        {
            if (__result == 0 || __0 == null || !FirearmCrossbowFeatIsolation.IsFirearm(__0)) return;
            Fact training = __0.Blueprint.IsMelee && __0.Blueprint.IsTwoHanded
                ? __instance.Owner.GetFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TwoHandedTraining)) : null;
            __result = training == null ? 0 : training.GetRank();
        }
    }
}
