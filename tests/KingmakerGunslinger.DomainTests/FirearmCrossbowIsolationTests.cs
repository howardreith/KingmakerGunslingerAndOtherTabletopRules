using System;
using System.IO;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// ADR-0004: a crossbow is only the firearm's engine adapter. The native rules read the fighter group and the weapon
    /// category directly, so these tests hold the wiring that keeps crossbow training and crossbow feats off firearms.
    /// The resulting attack and damage numbers are compared natively.
    /// </summary>
    internal static class FirearmCrossbowIsolationTests
    {
        private static string Source(params string[] parts)
        {
            string path = Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger");
            foreach (string part in parts) path = Path.Combine(path, part);
            return File.ReadAllText(path).Replace("\r\n", "\n");
        }

        internal static void EveryFirearmTypeLeavesTheCrossbowGroup()
        {
            string access = Source("Blueprints", "WeaponTypeMechanicalAccess.cs");
            Assertions.True(access.Contains("_fighterGroup.SetValue(weaponType, WeaponFighterGroup.None);"),
                "A firearm type must leave its donor's fighter group.");
            Assertions.True(access.Contains("_isTwoHanded.SetValue(weaponType, spec.IsTwoHanded);\n            DetachFromDonorGroup(weaponType);"),
                "Every production firearm must be detached when it is configured.");
            Assertions.True(access.Contains("RequireNoDonorGroup(weaponType);\n\n            var expectedDamage"),
                "Catalog validation must reject a firearm that kept the donor group.");
            foreach (string file in new[] { "TestMusketBlueprints.cs", "PistolWhipBlueprints.cs" })
                Assertions.True(Source("Blueprints", file).Contains("DetachFromDonorGroup("),
                    file + " clones a crossbow type and must detach it.");
        }

        internal static void CrossbowCategoryFeatsSkipFirearms()
        {
            string source = Source("Feats", "FirearmCrossbowFeatIsolation.cs");
            foreach (string handler in new[] { "WeaponFocusParametrized), typeof(RuleCalculateAttackBonusWithoutTarget)",
                "WeaponSpecializationParametrized), typeof(RuleCalculateWeaponStats)",
                "ImprovedCriticalParametrized), typeof(RuleCalculateWeaponStats)",
                "WeaponMasteryParametrized), typeof(RuleCalculateWeaponStats)",
                "WeaponMasteryParametrized), typeof(RuleAttackRoll)",
                "PointBlankMasterParametrized), typeof(RuleAttackRoll)" })
                Assertions.True(source.Contains(handler), "Missing native category handler: " + handler);
            Assertions.True(source.Contains("NativeFirearmFeatIntegration.TryWeaponKind(weapon, out kind)"),
                "The exact firearm marker must decide, not the crossbow category.");
            Assertions.True(!source.Contains("WeaponCategory."), "A real crossbow must never match by category.");
            Assertions.True(Source("Main.cs").Contains("Feats.FirearmCrossbowFeatIsolation.Install(context);"),
                "The isolation must be installed.");
        }

        internal static void OnlyFirearmsAreExcluded()
        {
            Assertions.True(KingmakerGunslinger.Feats.FirearmCategoryIsolationPolicy.IsFirearm(true, false), "a marked firearm");
            Assertions.True(KingmakerGunslinger.Feats.FirearmCategoryIsolationPolicy.IsFirearm(false, true), "a firearm used as a club");
            Assertions.False(KingmakerGunslinger.Feats.FirearmCategoryIsolationPolicy.IsFirearm(false, false), "a real crossbow");
            Assertions.True(KingmakerGunslinger.Feats.FirearmCategoryIsolationPolicy.Skips(true, true), "crossbow feat on a firearm");
            Assertions.False(KingmakerGunslinger.Feats.FirearmCategoryIsolationPolicy.Skips(false, true), "crossbow feat on a crossbow");
            Assertions.False(KingmakerGunslinger.Feats.FirearmCategoryIsolationPolicy.Skips(true, false),
                "a rule for every weapon still covers firearms");
        }

        internal static void CallOfTheWildCategoryRulesSkipFirearms()
        {
            string source = Source("Compatibility", "CotwFirearmCategoryIsolation.cs");
            foreach (string rule in new[] { "WeaponTrainingIfHasParametrizedFeatures", "ContextWeaponDamageDiceReplacement\"",
                "ContextWeaponDamageDiceReplacementForSpecificCategory", "GetMethod(\"GetWeaponRank\"" })
                Assertions.True(source.Contains(rule), "Missing Call of the Wild category rule: " + rule);
            Assertions.True(!source.Contains("Patch_UnitPartWeaponTraining"),
                "Preparing Call of the Wild's own rank patch before its library loads would break it for the session.");
            Assertions.True(Source("Main.cs").Contains("CotwFirearmCategoryIsolation.Install(context);"), "It must be installed.");
        }

        internal static void ZephyrsGiftStillCoversFirearms()
        {
            string source = Source("Compatibility", "CotwAirBlessingFirearms.cs");
            Assertions.True(source.Contains("evt.AddBonus(1, Fact)") &&
                source.Contains("evt.DoNotProvokeAttacksOfOpportunity = true") &&
                source.Contains("FirearmCrossbowFeatIsolation.IsFirearm(weapon) && weapon.Blueprint.IsRanged"),
                "The any-ranged-weapon blessing must keep covering ranged firearms.");
            Assertions.True(Source("Compatibility", "CustomWeaponMartialPerformanceCompatibility.cs")
                .Contains("CotwAirBlessingFirearms.Publish(library, context.Logger)"), "It must be published.");
            Assertions.True(source.Contains("if (buffs.Length == 0) return;"),
                "Nothing may change without Call of the Wild.");
        }
    }
}
