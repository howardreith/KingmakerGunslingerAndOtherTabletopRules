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
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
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
                // Standalone, the party is not yet fighting: bring the main character in so a turn order forms.
                UnitEntityData mainCharacter = game.Player.MainCharacter.Value;
                mainCharacter.JoinCombat();
                if (!target.Memory.Contains(mainCharacter)) target.Memory.Add(mainCharacter);
                if (!target.Memory.Contains(actor)) target.Memory.Add(actor);
                if (!actor.Memory.Contains(target)) actor.Memory.Add(target);
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();

                string[] caseNames = { "both-loaded-full", "off-hand-empty-full", "quick-draw-draw-then-stow",
                    "quick-draw-manual-cycle-one-turn", "move-then-attack" };
                for (int index = 0; index < caseNames.Length; index++)
                {
                    var row = new JObject { ["case"] = caseNames[index] };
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
                    else if (index == 3)
                    {
                        // One turn, ordinary controls only (no cooldown bypass): stow the off-hand pistol, reload the empty
                        // main-hand pistol with Reload Firearm (paper + Rapid Reload: free), redraw (Quick Draw: free),
                        // then a single attack with what the turn has left.
                        if (!actor.Descriptor.HasFact(quickDraw)) actor.Descriptor.Progression.Features.AddFeature(quickDraw);
                        AddFeat(actor, RapidReloadPistolChoice);
                        PaperMode(actor, true);
                        var ammunition = new AmmunitionScope();
                        try
                        {
                            ammunition.Exactly(0, 0, 4);
                            SetRounds(primary, false);
                            SetRounds(secondary, true);
                            row["start"] = States(turn);
                            actor.Body.SecondaryHand.RemoveItem(false);
                            game.Player.Inventory.Add(secondary);
                            for (int f = 0; f < 10; f++) yield return null;
                            row["afterStow"] = States(turn);
                            var reload = actor.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
                            var use = new UnitUseAbility(new Kingmaker.UnitLogic.Abilities.AbilityData(reload), new Kingmaker.Utility.TargetWrapper(actor));
                            actor.Commands.Run(use);
                            double t0 = Now();
                            float r0 = Time.realtimeSinceStartup;
                            yield return Until("manual reload", () => use.IsFinished || Time.realtimeSinceStartup > r0 + 10f, 60);
                            row["reloadResult"] = use.Result.ToString();
                            row["afterReload"] = States(turn);
                            row["primaryAfterReload"] = Loaded(primary);
                            game.Player.Inventory.Remove(secondary);
                            actor.Body.SecondaryHand.InsertItem(secondary);
                            for (int f = 0; f < 10; f++) yield return null;
                            row["afterRedraw"] = States(turn);
                            int rolls = observer.Shots.Count;
                            var single = new UnitAttack(target) { IsSingleAttack = true };
                            actor.Commands.Run(single);
                            r0 = Time.realtimeSinceStartup;
                            yield return Until("cycle attack", () => single.IsFinished || Time.realtimeSinceStartup > r0 + 10f, 60);
                            row["attackResult"] = single.Result.ToString();
                            row["attackRolls"] = observer.Shots.Count - rolls;
                            row["afterAttack"] = States(turn);
                            row["ammunitionAfter"] = ammunition.Counts();
                        }
                        finally { ammunition.Dispose(); }
                    }
                    else if (index == 4)
                    {
                        // A move, then the full-attack choice: the turn has only a standard action left.
                        SetRounds(primary, true);
                        SetRounds(secondary, true);
                        row["start"] = States(turn);
                        var move = new UnitMoveTo(actor.Position + (actor.Position - target.Position).normalized * 1.5f, 0.3f);
                        actor.Commands.Run(move);
                        float r0 = Time.realtimeSinceStartup;
                        yield return Until("tb move", () => move.IsFinished || Time.realtimeSinceStartup > r0 + 8f, 60);
                        row["afterMove"] = States(turn);
                        int rolls = observer.Shots.Count;
                        var command = new UnitAttack(target) { ForceFullAttack = true };
                        actor.Commands.Run(command);
                        r0 = Time.realtimeSinceStartup;
                        yield return Until("tb attack after move", () => command.IsFinished || Time.realtimeSinceStartup > r0 + 12f, 60);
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
