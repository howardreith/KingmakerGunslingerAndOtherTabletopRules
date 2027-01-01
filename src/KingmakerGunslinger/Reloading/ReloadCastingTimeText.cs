using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.Common;
using Kingmaker.UI.Tooltip;
using Kingmaker.UnitLogic.Abilities;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firing;
using TurnBased.Controllers;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// The casting-time line of Reload Firearm in the ability description. The game writes the blueprint's fixed action there
    /// (Free) when it describes the ability on the character sheet, and falls back to it on the action bar while no reload is
    /// possible. The line shows what this character's reload costs now, or that there is none. In turn-based combat a reload
    /// that the character's turn cannot pay for any more keeps its price, marked as unavailable; in real time an order may wait
    /// for a running action, so there the price stands alone. Text only: prices, eligibility and every other ability are
    /// untouched, and a view without a character keeps the game's text.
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
            if (!ReloadAbilityPresentation.TryAction(ability, out action)) return FirearmAttackPreview.T("Unavailable");
            string price = UIUtilityTexts.GetActionText(ReloadAbilityPresentation.Command(action),
                action == EffectiveReloadAction.FullRound);
            return MayOrderNow(ability.Caster.Unit, action) ? price : price + " · " + FirearmAttackPreview.T("Unavailable");
        }

        /// <summary>
        /// The game's own rule for the action-bar button in turn-based combat: only in the character's own turn, and only with
        /// the action still left. Lying prone and an action being carried out also lock every button; they pass within the
        /// turn and are not the reload's price.
        /// </summary>
        private static bool MayOrderNow(UnitEntityData unit, EffectiveReloadAction action)
        {
            if (!CombatController.IsInTurnBasedCombat()) return true;
            TurnController turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            if (turn == null || turn.Unit != unit || turn.ActionsStates == null) return false;
            var left = turn.ActionsStates;
            return ReloadTurnBudgetPolicy.Pays(action, left.Free.CanUseAbility, left.Move.CanUseAbility,
                left.Standard.CanUseAbility, unit.IsSurprising());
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
