using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Feats
{
    /// <summary>
    /// A firearm keeps its crossbow donor's weapon category for animation and engine behavior only (ADR-0004). The native
    /// category feats compare nothing but that category, so Weapon Focus (Light Crossbow) also strengthened a pistol. These
    /// prefixes skip a native category feat for a weapon that carries the exact firearm marker (or is a firearm's Pistol-Whip
    /// surrogate). Firearm feats are separate, kind-based components and are untouched, as is every real crossbow.
    /// </summary>
    internal static class FirearmCrossbowFeatIsolation
    {
        private static readonly object Present = new object();
        private static readonly ConditionalWeakTable<BlueprintWeaponType, object> Surrogates =
            new ConditionalWeakTable<BlueprintWeaponType, object>();

        /// <summary>The native handlers that read the weapon's category, and the rule each receives.</summary>
        internal static readonly KeyValuePair<Type, Type>[] Handlers =
        {
            new KeyValuePair<Type, Type>(typeof(WeaponFocusParametrized), typeof(RuleCalculateAttackBonusWithoutTarget)),
            new KeyValuePair<Type, Type>(typeof(WeaponSpecializationParametrized), typeof(RuleCalculateWeaponStats)),
            new KeyValuePair<Type, Type>(typeof(ImprovedCriticalParametrized), typeof(RuleCalculateWeaponStats)),
            new KeyValuePair<Type, Type>(typeof(WeaponMasteryParametrized), typeof(RuleCalculateWeaponStats)),
            new KeyValuePair<Type, Type>(typeof(WeaponMasteryParametrized), typeof(RuleAttackRoll)),
            new KeyValuePair<Type, Type>(typeof(PointBlankMasterParametrized), typeof(RuleAttackRoll))
        };

        internal static void RegisterSurrogate(BlueprintWeaponType type)
        {
            if (type == null) throw new ArgumentNullException("type");
            Surrogates.Remove(type);
            Surrogates.Add(type, Present);
        }

        internal static void Install(ModContext context)
        {
            if (context == null) return;
            var installed = new List<MethodInfo>();
            var prefix = typeof(FirearmCrossbowFeatIsolation).GetMethod("Prefix",
                BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                MethodInfo[] targets = Handlers.Select(Target).ToArray();
                foreach (MethodInfo target in targets)
                {
                    context.Harmony.Patch(target, new HarmonyMethod(prefix), null, null);
                    installed.Add(target);
                }
                context.Logger.Info("firearms", "crossbow-feats.isolated", "handlers=" + installed.Count);
            }
            catch (Exception exception)
            {
                foreach (MethodInfo target in installed) context.Harmony.Unpatch(target, prefix);
                context.Logger.Failure("firearms", "crossbow-feats.refused",
                    "Native crossbow category feats could not be separated from firearms.", exception);
            }
        }

        private static MethodInfo Target(KeyValuePair<Type, Type> handler)
        {
            MethodInfo method = handler.Key.GetMethod("OnEventAboutToTrigger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly, null, new[] { handler.Value }, null);
            if (method == null || method.ReturnType != typeof(void))
                throw new MissingMethodException(handler.Key.FullName, "OnEventAboutToTrigger(" + handler.Value.Name + ")");
            return method;
        }

        private static bool Prefix(object __0)
        {
            return !IsFirearm(WeaponOf(__0));
        }

        internal static ItemEntityWeapon WeaponOf(object rule)
        {
            var stats = rule as RuleCalculateWeaponStats;
            if (stats != null) return stats.Weapon;
            var bonus = rule as RuleCalculateAttackBonusWithoutTarget;
            if (bonus != null) return bonus.Weapon;
            var roll = rule as RuleAttackRoll;
            return roll == null ? null : roll.Weapon;
        }

        internal static bool IsFirearm(ItemEntityWeapon weapon)
        {
            Firearms.FirearmKind kind;
            object surrogate;
            return FirearmCategoryIsolationPolicy.IsFirearm(NativeFirearmFeatIntegration.TryWeaponKind(weapon, out kind),
                weapon != null && weapon.Blueprint != null && weapon.Blueprint.Type != null &&
                Surrogates.TryGetValue(weapon.Blueprint.Type, out surrogate));
        }

        /// <summary>The club a firearm becomes when it is swung.</summary>
        internal static bool IsMeleeStandIn(BlueprintItemWeapon weapon)
        {
            object surrogate;
            return weapon != null && weapon.Type != null && Surrogates.TryGetValue(weapon.Type, out surrogate);
        }

        internal static bool IsFirearm(BlueprintItemWeapon weapon)
        {
            object surrogate;
            return FirearmCategoryIsolationPolicy.IsFirearm(FirearmFeatOwnership.IsMarkedFirearm(weapon),
                weapon != null && weapon.Type != null &&
                Surrogates.TryGetValue(weapon.Type, out surrogate));
        }
    }
}
