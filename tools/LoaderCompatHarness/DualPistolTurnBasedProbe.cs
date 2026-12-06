using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Dual pistols in Kingmaker's turn-based mode, read from the real turn controller's action states: a full attack
    /// with two loaded pistols (a full-round action), a full attack whose off-hand pistol is empty (one attack, so only
    /// the standard action), and with Quick Draw a hand-slot draw (free) and stow (the move action). The turn-based
    /// setting and combat are restored afterwards.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolTurnBased()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            game.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = SilenceOthers();
            UnitEntityData actor = DualWitness("TurnWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ?? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            var turns = new JArray();
            Record["turns"] = turns;
            try
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                actor.JoinCombat();
                target.JoinCombat();
                if (!target.Memory.Contains(actor)) target.Memory.Add(actor);
                if (!actor.Memory.Contains(target)) actor.Memory.Add(target);
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();

                for (int index = 0; index < 3; index++)
                {
                    var row = new JObject { ["case"] = index == 0 ? "both-loaded-full" : index == 1 ? "off-hand-empty-full" : "quick-draw-draw-then-stow" };
                    turns.Add(row);
                    Func<bool> ready = () => controller.CurrentTurn?.Unit == actor && !controller.WaitingForUI.Value &&
                        (controller.CurrentTurn.Status == TurnController.TurnStatus.Preparing ||
                         controller.CurrentTurn.Status == TurnController.TurnStatus.Acting);
                    var seen = new JArray();
                    row["turnsSeenWhileWaiting"] = seen;
                    string last = null;
                    yield return Until("the actor's turn", () =>
                    {
                        TurnController current = controller.CurrentTurn;
                        string now = current == null ? "none" : (current.Unit == actor ? "actor" : current.Unit == target ? "target" : current.Unit.CharacterName) +
                            ":" + current.Status + (controller.WaitingForUI.Value ? ":waitingForUi" : "");
                        if (now != last && seen.Count < 30) { seen.Add(now); last = now; }
                        if (current != null && current.Unit != actor &&
                            (current.Status == TurnController.TurnStatus.Acting || current.Status == TurnController.TurnStatus.Preparing))
                            current.ForceToEnd(true);
                        return ready();
                    }, 40);
                    row["rosterHasActor"] = controller.SortedUnits.Contains(actor);
                    TurnController turn = controller.CurrentTurn;
                    row["turnBased"] = CombatController.IsInTurnBasedCombat();
                    row["round"] = controller.RoundNumber;
                    row["readyForActor"] = ready();
                    if (!ready()) { findings.Add("turn-based: the actor never got a usable turn for " + row["case"]); yield break; }
                    row["before"] = States(turn);
                    if (index < 2)
                    {
                        SetRounds(primary, true);
                        SetRounds(secondary, index == 0);
                        int rolls = observer.Shots.Count;
                        // The turn-based full-attack choice: the native UI issues the attack with ForceFullAttack.
                        var command = new UnitAttack(target) { ForceFullAttack = true };
                        actor.Commands.Run(command);
                        double started = Now();
                        yield return Until("the turn-based attack", () => command.IsFinished || Now() > started + 12d, 60);
                        if (observer.Shots.Count == rolls && command.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Interrupt &&
                            controller.CurrentTurn == turn && !command.IsActed)
                        {
                            // A command issued while the turn is still preparing can be interrupted by the turn itself
                            // before it acts; reissue it once.
                            row["reissuedAfterPreparationInterrupt"] = true;
                            command = new UnitAttack(target) { ForceFullAttack = true };
                            actor.Commands.Run(command);
                            started = Now();
                            yield return Until("the reissued turn-based attack", () => command.IsFinished || Now() > started + 12d, 60);
                        }
                        row["commandResult"] = command.Result.ToString();
                        row["isFullAttack"] = command.IsFullAttack;
                        row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
                        row["attackRolls"] = observer.Shots.Count - rolls;
                        row["after"] = States(turn);
                    }
                    else
                    {
                        actor.Descriptor.Progression.Features.AddFeature(quickDraw);
                        actor.Body.SecondaryHand.RemoveItem(false);
                        for (int f = 0; f < 10; f++) yield return null;
                        row["afterSetupStow"] = States(turn);
                        if (turn.Status != TurnController.TurnStatus.Acting && turn.Status != TurnController.TurnStatus.Preparing)
                        { findings.Add("turn-based: the setup stow ended the turn"); yield break; }
                        row["note"] = "the setup stow is the first observation (it costs the move action); the draw follows";
                        actor.Body.SecondaryHand.InsertItem(secondary);
                        for (int f = 0; f < 30; f++) yield return null;
                        row["afterDraw"] = States(turn);
                    }
                    if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
                }
            }
            finally
            {
                actor.CombatState.LeaveCombat();
                target.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                Restore(silenced);
                Record["turnBasedRestored"] = !CombatController.IsInTurnBasedCombat() && SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue == wasEnabled;
            }
            ReleaseWitness(actor, target);
        }

        private static JObject States(TurnController turn)
        {
            return new JObject
            {
                ["status"] = turn.Status.ToString(),
                ["standard"] = turn.ActionsStates.Standard.Type.ToString(),
                ["move"] = turn.ActionsStates.Move.Type.ToString(),
                ["swift"] = turn.ActionsStates.Swift.Type.ToString(),
                ["usedOneMove"] = turn.Unit.UsedOneMoveAction(),
                ["hasMove"] = turn.Unit.HasMoveAction(),
                ["hasStandard"] = turn.Unit.HasStandardAction()
            };
        }
    }
}
