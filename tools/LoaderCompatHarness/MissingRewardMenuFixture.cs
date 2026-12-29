using System;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints.Classes.Selection;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The product is told that Favored Class has no bonus menu for one class (its guid), from the first question on. It then
    /// publishes the other classes, and its own observer meets the missing menu.
    /// </summary>
    internal static class MissingRewardMenuFixture
    {
        internal const string Condition = "favoredClassMenuMissingFor";
        private static string _class;

        internal static void Install(HarmonyInstance harmony, string value)
        {
            if (value == null || value.Length != 32) throw new InvalidOperationException("a class guid is needed: " + value);
            _class = value;
            MethodInfo asked = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.FavoredClass.FavoredClassHostHandles", true)
                .GetMethod("BonusSelectionFor", BindingFlags.Instance | BindingFlags.NonPublic);
            harmony.Patch(asked, new HarmonyMethod(typeof(MissingRewardMenuFixture).GetMethod(nameof(Without), BindingFlags.Static | BindingFlags.NonPublic)));
        }

        private static bool Without(string classGuid, ref BlueprintFeatureSelection __result)
        {
            if (classGuid != _class) return true;
            __result = null;
            return false;
        }
    }
}
