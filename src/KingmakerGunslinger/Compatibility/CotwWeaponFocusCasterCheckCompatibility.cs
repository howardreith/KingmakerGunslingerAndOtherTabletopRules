using System;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Feats;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Call of the Wild replaces the caster check of abilities that require Weapon Focus with the wielded weapon (Dazzling
    /// Display among them) with its own check, which compares the Weapon Focus parameter to the wielded weapon's category.
    /// A firearm's Weapon Focus is parameterized by the project's firearm kind instead, so that check never recognizes it.
    /// This postfix only adds the missing case: when the check refused, the caster wields a project firearm in either hand,
    /// and owns the checked Weapon Focus for exactly that firearm kind, the check passes. Everything else stays Call of
    /// the Wild's decision. Nothing is installed when Call of the Wild is absent or its contract differs.
    /// </summary>
    internal static class CotwWeaponFocusCasterCheckCompatibility
    {
        private const string CheckType = "CallOfTheWild.NewMechanics.AbilityCasterEquippedWeaponCheckHasParametrizedFeature";
        private static FieldInfo _feature;
        private static bool _installed, _deferred;
        private static ModContext _context;

        /// <summary>
        /// Installs now when Call of the Wild is already loaded; otherwise once more on the first mod-manager update, when
        /// every enabled mod has loaded (so the order in which the mod manager loads the two mods does not matter).
        /// </summary>
        internal static void Install(ModContext context)
        {
            if (_installed || context == null) return;
            if (TryInstall(context, "load") || _deferred) return;
            _deferred = true;
            _context = context;
            context.ModEntry.OnUpdate += FirstUpdate;
            context.Logger.Info("cotw-weapon-focus", "caster-check.deferred", "callOfTheWildLoaded=false;retry=first-update");
        }

        private static void FirstUpdate(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            ModContext context = _context;
            if (context == null) return;
            context.ModEntry.OnUpdate -= FirstUpdate;
            if (!TryInstall(context, "first-update"))
                context.Logger.Info("cotw-weapon-focus", "caster-check.absent", "callOfTheWildLoaded=false;checkpoint=first-update");
        }

        private static bool TryInstall(ModContext context, string checkpoint)
        {
            if (_installed) return true;
            try
            {
                Assembly[] matches = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(value => value.GetName().Name == "CallOfTheWild").ToArray();
                if (matches.Length == 0) return false;
                if (matches.Length != 1) throw new InvalidOperationException("Ambiguous CotW assembly.");
                Type type = matches[0].GetType(CheckType, false);
                MethodInfo check = type == null ? null : type.GetMethod("CorrectCaster",
                    BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(UnitEntityData) }, null);
                FieldInfo feature = type == null ? null : type.GetField("feature", BindingFlags.Instance | BindingFlags.Public);
                if (check == null || check.ReturnType != typeof(bool) || feature == null ||
                    feature.FieldType != typeof(BlueprintParametrizedFeature))
                    throw new InvalidOperationException("CotW equipped-weapon caster check contract changed.");
                _feature = feature;
                context.Harmony.Patch(check, null, new HarmonyMethod(typeof(CotwWeaponFocusCasterCheckCompatibility)
                    .GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic)), null);
                _installed = true;
                context.Logger.Info("cotw-weapon-focus", "caster-check.installed", "firearmWeaponFocusRecognized=true;checkpoint=" + checkpoint);
                return true;
            }
            catch (Exception exception)
            {
                context.Logger.Failure("cotw-weapon-focus", "caster-check.refused",
                    "Optional Call of the Wild firearm Weapon Focus caster-check compatibility was not installed.", exception);
                return true;
            }
        }

        private static void Postfix(object __instance, UnitEntityData __0, ref bool __result)
        {
            if (__result || __instance == null || __0 == null || _feature == null) return;
            try
            {
                var focus = _feature.GetValue(__instance) as BlueprintParametrizedFeature;
                if (focus == null || !NativeFirearmFeatIntegration.IsIntegrated(focus)) return;
                UnitDescriptor caster = __0.Descriptor;
                foreach (ItemEntityWeapon weapon in new[] { caster.Body.PrimaryHand.MaybeWeapon, caster.Body.SecondaryHand.MaybeWeapon })
                {
                    FirearmKind wielded;
                    if (weapon == null || !NativeFirearmFeatIntegration.TryWeaponKind(weapon, out wielded)) continue;
                    if (caster.Progression.Features.Enumerable.Any(fact =>
                    {
                        FirearmKind owned;
                        return ReferenceEquals(fact.Blueprint, focus) && fact.Param != null &&
                            NativeFirearmFeatIntegration.TryKind(fact.Param, out owned) && owned == wielded;
                    }))
                    {
                        __result = true;
                        return;
                    }
                }
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("cotw-weapon-focus", "caster-check.failed",
                        "The firearm Weapon Focus caster check failed; Call of the Wild's decision stands.", exception);
            }
        }
    }
}
