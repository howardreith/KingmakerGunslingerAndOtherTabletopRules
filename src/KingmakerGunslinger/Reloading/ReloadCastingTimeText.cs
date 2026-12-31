using Harmony12;
using Kingmaker.UI.Common;
using Kingmaker.UI.Tooltip;
using Kingmaker.UnitLogic.Abilities;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firing;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// The casting-time line of Reload Firearm in the ability description. The game writes the blueprint's fixed action there
    /// (Free) when it describes the ability on the character sheet, and falls back to it on the action bar while no reload is
    /// possible. The line shows what this character's reload costs now, or that there is none. Text only: prices, eligibility
    /// and every other ability are untouched, and a view without a character keeps the game's text.
    /// </summary>
    internal static class ReloadCastingTimeText
    {
        /// <summary>The ability being described; only set while the game builds that description.</summary>
        private static AbilityData _described;

        internal static string For(AbilityData ability)
        {
            if (ability == null || ability.Caster == null || BlueprintBootstrap.ReloadTestMusketAbility == null ||
                !ReferenceEquals(ability.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility)) return null;
            EffectiveReloadAction action;
            return ReloadAbilityPresentation.TryAction(ability, out action)
                ? UIUtilityTexts.GetActionText(ReloadAbilityPresentation.Command(action), action == EffectiveReloadAction.FullRound)
                : FirearmAttackPreview.T("Unavailable");
        }

        [HarmonyPatch(typeof(DescriptionTemplatesAbility), "AbilityDescription")]
        private static class DescribedAbility
        {
            private static void Prefix(TooltipData data)
            {
                _described = data == null ? null : data.Ability != null ? data.Ability.Data : data.AbilityData;
            }

            private static void Postfix() { _described = null; }
        }

        [HarmonyPatch(typeof(DescriptionTemplatesAbility), "AddCastingTime")]
        private static class CastingTime
        {
            private static void Prefix(ref string __1) { __1 = For(_described) ?? __1; }
        }
    }
}
