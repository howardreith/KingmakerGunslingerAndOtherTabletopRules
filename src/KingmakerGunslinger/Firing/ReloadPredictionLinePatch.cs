using Harmony12;
using Kingmaker.TurnBasedMode;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Pointing an empty firearm at an enemy with automatic reloading on makes the reload the predicted order, and a
    /// reload targets its own user. The game draws the predicted target line for it anyway: from the character to the
    /// same character, which shows as an upright dashed line. That line goes away only when its target dies or leaves
    /// sight, so it stayed on after the fight. A reload has no enemy to point at; no line is drawn for it, and any
    /// earlier predicted line is taken down exactly as the game does for an order that has no line.
    /// </summary>
    [HarmonyPatch(typeof(CharacterUIDecal), nameof(CharacterUIDecal.ActionPrediction))]
    internal static class ReloadPredictionLinePatch
    {
        private static bool Prefix(CharacterUIDecal __instance, UnitCommand command)
        {
            // Every character's marker hears every prediction; only the reloading character's own line is concerned.
            if (!IsOwnReload(command) || !ReferenceEquals(__instance.Unit, command.Executor)) return true;
            __instance.AttackLine.Hide();
            return false;
        }

        private static bool IsOwnReload(UnitCommand command)
        {
            var use = command as UnitUseAbility;
            return use != null && use.Spell != null && use.Executor != null && BlueprintBootstrap.ReloadTestMusketAbility != null &&
                ReferenceEquals(use.Spell.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility) &&
                ReferenceEquals(use.TargetUnit, use.Executor);
        }
    }
}
