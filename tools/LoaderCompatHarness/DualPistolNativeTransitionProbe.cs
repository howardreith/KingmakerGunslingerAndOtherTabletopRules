using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View.MapObjects;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R1-F5, round 4: a dual-pistol full attack in progress meets (a) a real switch between real time and turn-based in
    /// both directions and (b) a real area change, and each reaches a natural completion or cancellation boundary from
    /// which the NEXT ORDINARY command works. Nothing in these cases clears the command queue, calls InterruptAll, leaves
    /// combat or refills a chamber after the transition: the only ammunition route afterwards is the ordinary free reload
    /// (paper cartridges, Rapid Reload, Reload Firearm auto-use and the handling feats were set up before the transition).
    /// Restoring the turn-based setting and leaving combat happen only after every observation.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        // ---------------------------------------------------------------- mode switch

        private IEnumerator<object> DualPistolModeSwitch()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            game.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = SilenceOthers();
            var rows = new JObject();
            Record["modeSwitch"] = rows;
            UnitEntityData actor = DualWitness("ModeSwitchWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            UnitEntityData mainCharacter = game.Player.MainCharacter.Value;
            var ammunition = new AmmunitionScope();
            try
            {
                rows["fixture"] = "synthetic level-1 Gunslinger witness with two identical early pistols, the handling feats (Dazzling Display, " +
                    "Pistol Weapon Focus, Gun Twirling, Quick Draw), Rapid Reload (pistol), paper mode on, Reload Firearm auto-use and 6 paper " +
                    "cartridges, set up before any transition; the fixture main character joins the fight so a turn order forms (a standalone " +
                    "turn-based fixture needs it). While waiting for the witness's turn, other units' turns are ended through the turn " +
                    "controller's own ForceToEnd (the player's end-turn route); the witness's own commands are never touched.";
                actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                HandlingFeats(actor);
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                AutoUseReload(actor);
                ammunition.Exactly(0, 0, 6);
                SetRounds(primary, true);
                SetRounds(secondary, true);
                rows["primaryId"] = ItemIdentity(primary);
                rows["secondaryId"] = ItemIdentity(secondary);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                Fight(actor, target);
                mainCharacter.JoinCombat();
                if (!target.Memory.Contains(mainCharacter)) target.Memory.Add(mainCharacter);
                game.Player.UpdateIsInCombat();
                yield return GameSeconds(0.3);

                // (1) real time -> turn-based after the first shot.
                var toTurnBased = new JObject();
                rows["realTimeToTurnBased"] = toTurnBased;
                var first = new UnitAttack(target) { ForceFullAttack = true };
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                foreach (object w in SwitchDuringAttack(actor, target, primary, secondary, first, true, toTurnBased, ammunition)) yield return w;
                foreach (object w in NextOrdinaryTurnBased(actor, target, primary, secondary, controller, toTurnBased, ammunition)) yield return w;
                TurnController spent = controller.CurrentTurn;

                // (2) turn-based -> real time after the first shot of a full attack made on the witness's own turn.
                var toRealTime = new JObject();
                rows["turnBasedToRealTime"] = toRealTime;
                // A new turn of the witness's (its previous turn's actions are spent; ending it is the end-turn route).
                foreach (object w in WaitWitnessTurn(actor, controller, toRealTime, "turnBeforeAttack", spent)) yield return w;
                if (!WitnessTurnReady(actor, controller) || controller.CurrentTurn == spent)
                {
                    findings.Add("mode switch: the witness never got a new turn for the turn-based attack");
                    yield break;
                }
                var second = new UnitAttack(target) { ForceFullAttack = true };
                foreach (object w in SwitchDuringAttack(actor, target, primary, secondary, second, false, toRealTime, ammunition)) yield return w;
                foreach (object w in NextOrdinaryRealTime(actor, target, primary, secondary, toRealTime, ammunition)) yield return w;
            }
            finally
            {
                // Cleanup only after every observation above.
                ammunition.Dispose();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                foreach (UnitEntityData unit in new[] { actor, target, mainCharacter })
                    if (unit != null && unit.CombatState != null) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                controller.Activate();
                Restore(silenced);
            }
            ReleaseWitness(actor, target);
        }

        private static bool WitnessTurnReady(UnitEntityData actor, CombatController controller)
        {
            TurnController turn = controller.CurrentTurn;
            return turn != null && turn.Unit == actor && !controller.WaitingForUI.Value &&
                (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting);
        }

        private static string TurnLabel(UnitEntityData actor, UnitEntityData target, CombatController controller)
        {
            TurnController current = controller.CurrentTurn;
            return current == null ? "none" : (current.Unit == actor ? "actor" : current.Unit == target ? "target" : current.Unit.CharacterName) +
                ":" + current.Status + (controller.WaitingForUI.Value ? ":waitingForUi" : "");
        }

        private IEnumerable<object> WaitWitnessTurn(UnitEntityData actor, CombatController controller, JObject row, string key,
            TurnController previous = null)
        {
            var seen = new JArray();
            row[key] = seen;
            string last = null;
            yield return Until("the witness's turn", () =>
            {
                string now = TurnLabel(actor, null, controller);
                if (now != last && seen.Count < 40) { seen.Add(now); last = now; }
                TurnController current = controller.CurrentTurn;
                if (current != null && (current.Unit != actor || current == previous) &&
                    (current.Status == TurnController.TurnStatus.Acting || current.Status == TurnController.TurnStatus.Preparing))
                    current.ForceToEnd(true);
                return WitnessTurnReady(actor, controller) && controller.CurrentTurn != previous;
            }, 60);
        }

        /// <summary>
        /// Runs the full attack and switches the combat mode right after its first shot's attack roll; then waits, bounded,
        /// for the engine to finish that command on its own, sampling what it did. Nothing is cleared or refilled.
        /// </summary>
        private IEnumerable<object> SwitchDuringAttack(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon primary,
            ItemEntityWeapon secondary, UnitAttack command, bool toTurnBased, JObject row, AmmunitionScope ammunition)
        {
            CombatController controller = Game.Instance.TurnBasedCombatController;
            row["before"] = Pair(primary, secondary);
            row["turnBasedBefore"] = CombatController.IsInTurnBasedCombat();
            row["ammunitionBefore"] = ammunition.Counts();
            int before = observer.Shots.Count;
            actor.Commands.Run(command);
            bool switched = false;
            float realStarted = Time.realtimeSinceStartup;
            yield return Until("the first shot", () =>
            {
                if (!switched && observer.Shots.Count > before)
                {
                    switched = true;
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = toTurnBased;
                    controller.Activate();
                }
                return switched || command.IsFinished || Time.realtimeSinceStartup > realStarted + 15f;
            }, 30);
            row["switchedAfterFirstShot"] = switched;
            row["shotsBeforeSwitch"] = observer.Shots.Count - before;
            row["commandFinishedAtSwitch"] = command.IsFinished;
            // The engine's own course: no queue clearing, no interrupt, no combat exit.
            var timeline = new JArray();
            row["timeline"] = timeline;
            string lastSample = null;
            float waitStarted = Time.realtimeSinceStartup;
            yield return Until("the switched command's natural end", () =>
            {
                string sample = "finished=" + command.IsFinished + ";result=" + command.Result + ";acted=" + command.IsActed +
                    ";turnBased=" + CombatController.IsInTurnBasedCombat() + ";turn=" + TurnLabel(actor, target, controller) +
                    ";paused=" + Game.Instance.IsPaused;
                if (sample != lastSample && timeline.Count < 60)
                {
                    timeline.Add(new JObject { ["realSeconds"] = Math.Round(Time.realtimeSinceStartup - waitStarted, 2), ["state"] = sample });
                    lastSample = sample;
                }
                // In turn-based the witness's command can only run its course on its own turn: other units' turns end
                // through the turn controller (the player's end-turn route); the witness is never touched.
                TurnController current = controller.CurrentTurn;
                if (toTurnBased && current != null && current.Unit != actor &&
                    (current.Status == TurnController.TurnStatus.Acting || current.Status == TurnController.TurnStatus.Preparing))
                    current.ForceToEnd(true);
                return command.IsFinished && !actor.Commands.Raw.Any(c => c != null && !c.IsFinished);
            }, 45);
            row["commandFinished"] = command.IsFinished;
            row["commandResult"] = command.Result.ToString();
            row["actorCommandsIdle"] = !actor.Commands.Raw.Any(c => c != null && !c.IsFinished);
            row["pendingCommands"] = new JArray(actor.Commands.Raw.Where(c => c != null && !c.IsFinished).Select(c => c.GetType().Name));
            row["naturalEndReached"] = command.IsFinished && (bool)row["actorCommandsIdle"];
            row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
            {
                ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString()
            }));
            row["turnBasedAfter"] = CombatController.IsInTurnBasedCombat();
            row["primaryStillHeld"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeItem, primary);
            row["secondaryStillHeld"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, secondary);
            row["after"] = Pair(primary, secondary);
            row["ammunitionAfter"] = ammunition.Counts();
            row["actorInCombat"] = actor.IsInCombat;
            if (!switched) findings.Add("mode switch (" + (toTurnBased ? "to turn-based" : "to real time") + "): no first shot was observed");
            if (!(bool)row["naturalEndReached"])
                findings.Add("mode switch (" + (toTurnBased ? "to turn-based" : "to real time") + "): the command did not reach a natural end within the deadline");
            if (!(bool)row["primaryStillHeld"] || !(bool)row["secondaryStillHeld"])
                findings.Add("mode switch (" + (toTurnBased ? "to turn-based" : "to real time") + "): an exact pistol is no longer held");
        }

        /// <summary>The next ordinary command in turn-based: on the witness's own turn, the full-attack choice (as the native UI issues it).</summary>
        private IEnumerable<object> NextOrdinaryTurnBased(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon primary,
            ItemEntityWeapon secondary, CombatController controller, JObject row, AmmunitionScope ammunition)
        {
            var next = new JObject();
            row["nextOrdinaryCommand"] = next;
            foreach (object w in WaitWitnessTurn(actor, controller, next, "turnsSeenWhileWaiting")) yield return w;
            next["witnessTurnReady"] = WitnessTurnReady(actor, controller);
            if (!WitnessTurnReady(actor, controller))
            {
                findings.Add("mode switch to turn-based: the witness never got a turn for the next ordinary command");
                yield break;
            }
            next["turnStateBefore"] = States(controller.CurrentTurn);
            foreach (object w in OrdinaryAttack(actor, target, primary, secondary, next, ammunition, true)) yield return w;
        }

        /// <summary>The next ordinary command in real time: a full attack, no cooldown reset or bypass (it waits for the native cooldown).</summary>
        private IEnumerable<object> NextOrdinaryRealTime(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon primary,
            ItemEntityWeapon secondary, JObject row, AmmunitionScope ammunition)
        {
            var next = new JObject();
            row["nextOrdinaryCommand"] = next;
            next["standardCooldownBefore"] = Math.Round(actor.CombatState.Cooldown.StandardAction, 2);
            foreach (object w in OrdinaryAttack(actor, target, primary, secondary, next, ammunition, false)) yield return w;
        }

        private IEnumerable<object> OrdinaryAttack(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon primary,
            ItemEntityWeapon secondary, JObject next, AmmunitionScope ammunition, bool turnBased)
        {
            next["before"] = Pair(primary, secondary);
            next["ammunitionBefore"] = ammunition.Counts();
            int before = observer.Shots.Count;
            var command = new UnitAttack(target) { ForceFullAttack = true };
            actor.Commands.Run(command);
            float started = Time.realtimeSinceStartup;
            yield return Until("the next ordinary command", () => command.IsFinished || Time.realtimeSinceStartup > started + 30f, 40);
            yield return GameSeconds(0.5);
            next["commandResult"] = command.Result.ToString();
            next["commandFinished"] = command.IsFinished;
            next["isFullAttack"] = command.IsFullAttack;
            next["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
            next["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
            {
                ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString()
            }));
            next["after"] = Pair(primary, secondary);
            next["ammunitionAfter"] = ammunition.Counts();
            next["turnBased"] = CombatController.IsInTurnBasedCombat();
            next["works"] = command.IsFinished && observer.Shots.Count > before;
            if (!(bool)next["works"])
                findings.Add("mode switch (" + (turnBased ? "turn-based" : "real time") + "): the next ordinary command made no attack");
        }

        // ---------------------------------------------------------------- area change

        /// <summary>Carried from the leave step to the arrival step within one process.</summary>
        private sealed class AreaTransitionPlan
        {
            internal string Origin, Destination, EnterPoint, Route, MainId;
            internal UnitEntityData Main;
            internal UnitAttack Command;
            internal ItemEntityWeapon Primary, Secondary;
            internal ItemEntity PriorPrimary, PriorSecondary;
            internal readonly List<Feature> Feats = new List<Feature>();
            internal bool GrantedReload, PriorBrain;
            internal AbilityData PriorAutoUse;
            internal AmmunitionScope Ammunition;
        }

        private static AreaTransitionPlan areaPlan;

        private IEnumerator<object> DualPistolAreaLeave()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            var row = new JObject();
            Record["areaLeave"] = row;
            areaPlan = null;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            AreaTransition[] exits = UnityEngine.Object.FindObjectsOfType<AreaTransition>();
            row["areaTransitions"] = new JArray(exits.Select(exit => new JObject
            {
                ["object"] = exit.gameObject.name,
                ["enterPoint"] = exit.AreaEnterPoint == null ? null : exit.AreaEnterPoint.name,
                ["targetArea"] = exit.AreaEnterPoint == null || exit.AreaEnterPoint.Area == null ? null : exit.AreaEnterPoint.Area.name,
                ["scripted"] = exit.Blueprint != null && exit.Blueprint.Actions.Any(ca => ca.Condition.Check())
            }));
            AreaTransition[] elsewhere = exits.Where(exit => exit.AreaEnterPoint != null && exit.AreaEnterPoint.Area != null &&
                exit.AreaEnterPoint.Area != game.CurrentlyLoadedArea).ToArray();
            AreaTransition chosen = elsewhere.FirstOrDefault(exit => exit.Blueprint == null || !exit.Blueprint.Actions.Any(ca => ca.Condition.Check())) ??
                (elsewhere.Length == 1 ? elsewhere[0] : null);
            if (chosen == null)
            {
                findings.Add("area change: the fixture area has no single exit to another area");
                yield break;
            }
            bool scripted = chosen.Blueprint != null && chosen.Blueprint.Actions.Any(ca => ca.Condition.Check());
            // The scripted exit's destination opens an entry dialog (the prologue), which the probe must not drive. A scripted
            // exit is therefore replaced by a load of the origin area through its own enter point: a full area unload and
            // load with no destination script.
            BlueprintAreaEnterPoint home = scripted ? ResourcesLibrary.GetBlueprints<BlueprintAreaEnterPoint>()
                .Where(e => e != null && e.Area == game.CurrentlyLoadedArea).OrderBy(e => e.AssetGuid, StringComparer.Ordinal).FirstOrDefault() : null;
            BlueprintAreaEnterPoint destinationPoint = home ?? chosen.AreaEnterPoint;
            row["destinationEnterPoint"] = destinationPoint.name;
            row["destinationIsOriginArea"] = home != null;
            row["fixture"] = "fixture main character (party member) with two early pistols, the handling feats, Rapid Reload (pistol), paper " +
                "mode, Reload Firearm auto-use and 6 paper cartridges, set up before the transition; a disposable hostile 5 m ahead. " +
                (scripted
                    ? "The fixture's only exit is scripted (its own actions run instead of a transition, e.g. dialog), so the probe takes the " +
                      "engine's non-scripted branch of AreaTransitionGroupCommand.ExecuteTransition itself: the IPartyLeaveAreaHandler leave " +
                      "event, then Game.LoadArea(exit enter point) with AutoSaveMode.None (no autosave written into the disposable profile)."
                    : "The party takes the exit through AreaTransitionGroupCommand.ExecuteTransition.") +
                " The disposable hostile is left behind for the engine's own area unload: the probe neither disposes it nor destroys its " +
                "blueprint copy (a unit disposed by the probe is not what a player's transition leaves behind).";
            row["route"] = scripted ? "leave-event+LoadArea" : "ExecuteTransition";
            row["exit"] = new JObject
            {
                ["object"] = chosen.gameObject.name, ["targetArea"] = chosen.AreaEnterPoint.Area.name,
                ["enterPoint"] = chosen.AreaEnterPoint.name, ["scripted"] = scripted, ["exitAutoSaveMode"] = chosen.AutoSaveMode.ToString()
            };

            UnitEntityData main = game.Player.MainCharacter.Value;
            var plan = new AreaTransitionPlan
            {
                Origin = game.CurrentlyLoadedArea.name, Destination = destinationPoint.Area.name, EnterPoint = destinationPoint.name,
                Route = (string)row["route"], Main = main, MainId = main.UniqueId,
                PriorPrimary = main.Body.PrimaryHand.MaybeItem, PriorSecondary = main.Body.SecondaryHand.MaybeItem,
                PriorAutoUse = main.AutoUseAbility, PriorBrain = main.IsBrainActive
            };
            var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            plan.GrantedReload = main.Descriptor.Abilities.GetAbility(reloadBlueprint) == null;
            if (plan.GrantedReload) main.Descriptor.AddFact(reloadBlueprint);
            var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ?? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            foreach (string guid in new[] { AmateurGunslingerFeat, DazzlingDisplayFeature, GunTwirlingFeat, quickDraw.AssetGuid, RapidReloadPistolChoice })
            {
                var feat = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid);
                if (feat != null && !main.Descriptor.HasFact(feat)) plan.Feats.Add(main.Descriptor.Progression.Features.AddFeature(feat));
            }
            plan.Feats.Add(AddFeat(main, WeaponFocusParametrized, PistolFocusParam()));
            main.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 10);
            main.IsBrainActive = false;
            if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
            if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
            plan.Primary = new ItemEntityWeapon(Firearm("Pistol"));
            plan.Secondary = new ItemEntityWeapon(Firearm("Pistol"));
            main.Body.PrimaryHand.InsertItem(plan.Primary);
            main.Body.SecondaryHand.InsertItem(plan.Secondary);
            main.View.HandsEquipment.UpdateAll();
            PaperMode(main, true);
            AutoUseReload(main);
            plan.Ammunition = new AmmunitionScope();
            plan.Ammunition.Exactly(0, 0, 6);
            SetRounds(plan.Primary, true);
            SetRounds(plan.Secondary, true);
            areaPlan = plan;
            observer.Shooters.Add(main);

            UnitEntityData target = SpawnHostile(main, main.Position + (to - from).normalized * 5f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            Fight(main, target);
            game.Player.UpdateIsInCombat();
            yield return GameSeconds(0.5);
            row["primaryId"] = ItemIdentity(plan.Primary);
            row["secondaryId"] = ItemIdentity(plan.Secondary);
            row["before"] = Pair(plan.Primary, plan.Secondary);
            row["ammunitionBefore"] = plan.Ammunition.Counts();
            row["partyInCombatBefore"] = game.Player.IsInCombat;

            int before = observer.Shots.Count;
            main.CombatState.Cooldown.StandardAction = 0f;
            main.CombatState.Cooldown.MoveAction = 0f;
            plan.Command = new UnitAttack(target) { ForceFullAttack = true };
            main.Commands.Run(plan.Command);
            float realStarted = Time.realtimeSinceStartup;
            yield return Until("the first shot before the area change", () =>
                observer.Shots.Count > before || plan.Command.IsFinished || Time.realtimeSinceStartup > realStarted + 15f, 30);
            row["shotsBeforeTransition"] = observer.Shots.Count - before;
            row["commandFinishedBeforeTransition"] = plan.Command.IsFinished;
            row["plannedAttacks"] = new JArray(plan.Command.AllAttacks.Select(a => Hand(main, a.Weapon)));
            row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
            {
                ["hand"] = Hand(main, s.Key.Weapon), ["result"] = s.Key.Result.ToString()
            }));
            row["atTransition"] = Pair(plan.Primary, plan.Secondary);
            if (observer.Shots.Count == before || plan.Command.IsFinished)
                findings.Add("area change: the full attack was not in progress after its first shot (shots " + (observer.Shots.Count - before) +
                    ", finished " + plan.Command.IsFinished + ")");

            // The party uses the exit.
            if (scripted)
            {
                BlueprintArea currentArea = game.CurrentlyLoadedArea;
                BlueprintAreaEnterPoint enterPoint = destinationPoint;
                EventBus.RaiseEvent<IPartyLeaveAreaHandler>(h => h.HandlePartyLeaveArea(currentArea, enterPoint));
                game.LoadArea(enterPoint, AutoSaveMode.None);
            }
            else AreaTransitionGroupCommand.ExecuteTransition(chosen);
            row["loadingStarted"] = LoadingProcess.Instance.IsLoadingInProcess;
            row["commandFinishedAtLeave"] = plan.Command.IsFinished;
            // Left to the engine: out of the step's cleanup lists, so it is neither disposed nor has its blueprint copy destroyed.
            spawned.Remove(target);
            observer.Units.Remove(target);
            clones.Remove(target.Blueprint);
            row["plan"] = new JObject { ["origin"] = plan.Origin, ["destination"] = plan.Destination, ["enterPoint"] = plan.EnterPoint };
            if (!(bool)row["loadingStarted"]) findings.Add("area change: the engine did not start loading the destination");
        }

        private IEnumerator<object> DualPistolAreaArrive()
        {
            Game game = Game.Instance;
            var row = new JObject();
            Record["areaArrive"] = row;
            AreaTransitionPlan plan = areaPlan;
            if (plan == null) { findings.Add("area arrival: no leave-step plan in this process"); yield break; }
            row["plan"] = new JObject { ["origin"] = plan.Origin, ["destination"] = plan.Destination, ["enterPoint"] = plan.EnterPoint, ["route"] = plan.Route };
            yield return Until("the destination to load", () => !LoadingProcess.Instance.IsLoadingInProcess && game.CurrentlyLoadedArea != null, 210);
            for (int frame = 0; frame < 30; frame++) yield return null;
            // An entry cutscene is left to play out on its own (Kingmaker has no player skip); nothing drives it. A dialog
            // that needs input, or a cutscene still running at the bound, is reported.
            row["modeOnLoad"] = game.CurrentMode.ToString();
            float cutsceneStart = Time.realtimeSinceStartup;
            yield return Until("an entry cutscene to end by itself", () =>
                game.CurrentMode != Kingmaker.GameModes.GameModeType.Cutscene || Time.realtimeSinceStartup > cutsceneStart + 150f, 160);
            row["cutsceneSeconds"] = Math.Round(Time.realtimeSinceStartup - cutsceneStart, 1);
            for (int frame = 0; frame < 30; frame++) yield return null;
            UnitEntityData main = game.Player.MainCharacter.Value;
            try
            {
                row["area"] = game.CurrentlyLoadedArea == null ? null : game.CurrentlyLoadedArea.name;
                row["gameMode"] = game.CurrentMode.ToString();
                if (LoadingProcess.Instance.IsLoadingInProcess || game.CurrentlyLoadedArea == null)
                { findings.Add("area arrival: loading had not finished at the deadline"); yield break; }
                if (game.CurrentlyLoadedArea.name != plan.Destination)
                { findings.Add("area arrival: loaded " + game.CurrentlyLoadedArea.name + ", not the intended destination " + plan.Destination); yield break; }
                // Unexpected UI (a dialog or cutscene on entry) is reported, never driven.
                if (game.CurrentMode != Kingmaker.GameModes.GameModeType.Default && game.CurrentMode != Kingmaker.GameModes.GameModeType.Pause)
                { findings.Add("area arrival: the destination opened game mode " + game.CurrentMode + "; it was not driven"); yield break; }
                row["sameMainCharacter"] = ReferenceEquals(main, plan.Main) && main.UniqueId == plan.MainId;
                observer.Shooters.Add(main);
                foreach (object w in ArrivalState(main, plan, row, "atArrival")) yield return w;
                // The engine's own course for two game seconds, then again.
                yield return GameSeconds(2.0);
                foreach (object w in ArrivalState(main, plan, row, "afterTicks")) yield return w;
                JObject settled = (JObject)row["afterTicks"];
                if (!(bool)settled["primaryStillHeld"] || !(bool)settled["secondaryStillHeld"])
                    findings.Add("area arrival: an exact pistol is no longer held");
                if (!(bool)settled["oldCommandFinished"])
                    findings.Add("area arrival: the old full attack did not reach a completion or cancellation boundary");

                // The next ordinary command: the native desktop click on a fresh enemy in the destination.
                var next = new JObject();
                row["nextOrdinaryCommand"] = next;
                next["fixture"] = "a fresh disposable hostile 5 m from the main character; native ClickUnitHandler.OnClick on it; no queue clearing, interrupt, combat exit or chamber refill before it";
                Vector3 ahead = main.Position + main.View.transform.forward * 5f;
                UnitEntityData fresh = SpawnHostile(main, ahead);
                fresh.IsBrainActive = false;
                fresh.Descriptor.State.AddCondition(UnitCondition.CantMove);
                fresh.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                if (!fresh.Memory.Contains(main)) fresh.Memory.Add(main);
                yield return GameSeconds(0.5);
                next["before"] = Pair(plan.Primary, plan.Secondary);
                next["ammunitionBefore"] = plan.Ammunition.Counts();
                next["pendingCommandsBefore"] = new JArray(main.Commands.Raw.Where(c => c != null && !c.IsFinished).Select(c => c.GetType().Name));
                Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                next["selected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Contains(main);
                int before = observer.Shots.Count;
                bool handled = new ClickUnitHandler().OnClick(fresh.View.gameObject, fresh.Position, 0);
                next["clickHandled"] = handled;
                UnitCommand retained = main.Commands.Raw.FirstOrDefault(c => c != null && !c.IsFinished);
                next["commandRetained"] = retained == null ? null : retained.GetType().Name;
                next["commandTarget"] = retained == null || retained.Target == null || retained.Target.Unit == null ? null :
                    (ReferenceEquals(retained.Target.Unit, fresh) ? "fresh-enemy" : ReferenceEquals(retained.Target.Unit, main) ? "self" : "other");
                float started = Time.realtimeSinceStartup;
                yield return Until("the next ordinary command", () => retained == null || retained.IsFinished || Time.realtimeSinceStartup > started + 20f, 30);
                yield return GameSeconds(0.5);
                next["commandResult"] = retained == null ? null : retained.Result.ToString();
                next["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                {
                    ["hand"] = Hand(main, s.Key.Weapon), ["result"] = s.Key.Result.ToString()
                }));
                next["after"] = Pair(plan.Primary, plan.Secondary);
                next["ammunitionAfter"] = plan.Ammunition.Counts();
                next["works"] = retained != null && retained.IsFinished && observer.Shots.Count > before;
                if (!(bool)next["works"]) findings.Add("area arrival: the next ordinary command made no attack");
            }
            finally
            {
                // Cleanup only after every observation.
                observer.Shooters.Remove(main);
                plan.Ammunition.Dispose();
                if (main.Body.SecondaryHand.HasItem && ReferenceEquals(main.Body.SecondaryHand.MaybeItem, plan.Secondary)) main.Body.SecondaryHand.RemoveItem(false);
                if (main.Body.PrimaryHand.HasItem && ReferenceEquals(main.Body.PrimaryHand.MaybeItem, plan.Primary)) main.Body.PrimaryHand.RemoveItem(false);
                if (plan.PriorPrimary != null && plan.PriorPrimary.Collection != null && !main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.InsertItem(plan.PriorPrimary);
                if (plan.PriorSecondary != null && plan.PriorSecondary.Collection != null && !main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.InsertItem(plan.PriorSecondary);
                plan.Primary.Dispose();
                plan.Secondary.Dispose();
                main.AutoUseAbility = plan.PriorAutoUse;
                main.IsBrainActive = plan.PriorBrain;
                foreach (Feature feat in plan.Feats) if (feat != null) main.Descriptor.Progression.Features.RemoveFact(feat);
                if (plan.GrantedReload)
                {
                    var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                    main.Descriptor.RemoveFact(main.Descriptor.Abilities.GetAbility(reloadBlueprint));
                }
                areaPlan = null;
            }
        }

        private IEnumerable<object> ArrivalState(UnitEntityData main, AreaTransitionPlan plan, JObject row, string key)
        {
            var state = new JObject
            {
                ["primaryStillHeld"] = ReferenceEquals(main.Body.PrimaryHand.MaybeItem, plan.Primary),
                ["secondaryStillHeld"] = ReferenceEquals(main.Body.SecondaryHand.MaybeItem, plan.Secondary),
                ["primaryId"] = ItemIdentity(main.Body.PrimaryHand.MaybeWeapon),
                ["secondaryId"] = ItemIdentity(main.Body.SecondaryHand.MaybeWeapon),
                ["pistols"] = Pair(plan.Primary, plan.Secondary),
                ["oldCommandFinished"] = plan.Command.IsFinished,
                ["oldCommandResult"] = plan.Command.Result.ToString(),
                ["oldCommandActed"] = plan.Command.IsActed,
                ["oldCommandStillQueued"] = main.Commands.Raw.Contains(plan.Command),
                ["pendingCommands"] = new JArray(main.Commands.Raw.Where(c => c != null && !c.IsFinished).Select(c => c.GetType().Name)),
                ["mainInCombat"] = main.IsInCombat,
                ["partyInCombat"] = Game.Instance.Player.IsInCombat,
                ["turnBased"] = CombatController.IsInTurnBasedCombat(),
                ["ammunition"] = plan.Ammunition.Counts(),
                ["paused"] = Game.Instance.IsPaused,
                ["mainAwake"] = Game.Instance.State.AwakeUnits.Contains(main),
                ["mainGettingUp"] = main.View != null && main.View.IsGetUp,
                ["oldCommandRunning"] = plan.Command.IsRunning,
                ["oldCommandStarted"] = plan.Command.IsStarted,
                ["oldCommandExecutorIsMain"] = ReferenceEquals(plan.Command.Executor, main),
                ["oldTarget"] = OldTargetState(plan.Command)
            };
            row[key] = state;
            yield break;
        }

        /// <summary>The old command's target as the native command tick reads it (each read guarded, its exception recorded).</summary>
        private static JObject OldTargetState(UnitAttack command)
        {
            var state = new JObject();
            Action<string, Func<JToken>> read = (name, value) =>
            {
                try { state[name] = value(); }
                catch (Exception exception) { state[name] = "throws " + exception.GetType().Name; }
            };
            UnitEntityData target = command.TargetUnit;
            state["present"] = target != null;
            if (target == null) return state;
            read("inState", () => target.IsInState);
            read("viewPresent", () => target.View != null);
            read("descriptorPresent", () => target.Descriptor != null);
            read("dead", () => target.Descriptor.State.IsDead);
            read("shouldBeInterrupted", () => command.ShouldBeInterrupted);
            return state;
        }
    }
}
