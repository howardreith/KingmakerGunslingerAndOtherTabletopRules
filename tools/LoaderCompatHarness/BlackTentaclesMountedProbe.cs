using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Real KMC companion feature and relationship. Never issue an escape order to the horse,
        // change either actor's action budget, or drive the partner context from the fixture.
        private sealed class RiddenPair
        {
            internal TentacleStage Stage;
            internal UnitEntityData Horse;
            internal object Service, Participant;
            internal Type Bridge;
            internal TentacleWitness Witness;
            internal readonly JObject Facts = new JObject();
            internal readonly JArray Orders = new JArray(), States = new JArray();
            internal UnitEntityData OtherRider;
            internal RiddenPair Neighbour;
            internal UnitMoveTo LastWalk;
            internal UnitEntityData Rider => OtherRider ?? Stage.Main;
            internal object Lookup(string name, UnitEntityData actor)
            {
                return Bridge.GetMethod(name, Any, null, new[] { typeof(UnitEntityData) }, null).Invoke(null, new object[] { actor });
            }
            internal bool Attached => ReferenceEquals(Member(Service, "Mount"), Horse) && ReferenceEquals(Member(Service, "Rider"), Rider)
                && Member(Service, "State").ToString() == "Mounted" && ReferenceEquals(Lookup("Owner", Horse), Service)
                && ReferenceEquals(Lookup("Owner", Rider), Service);
            internal int Strikes(UnitEntityData actor) => Witness.Attacks.Count(a => a.Initiator == actor && !a.IsAttackOfOpportunity);
            internal int Paid(UnitEntityData actor) => Orders.Count(o => (string)o["moment"] == "paid" && (bool)o["escape"] && (string)o["actor"] == actor.UniqueId);
            internal JToken[] Checks(UnitEntityData actor) => TentacleTrace.Events.Where(r => (string)r["event"] == "break-free" && (string)r["unit"] == actor.UniqueId).ToArray();

            private JObject Actor(UnitEntityData actor)
            {
                JObject data = Budget(actor);
                var hold = OnUnit(actor, Stage.Held);
                var area = hold == null ? null : Stage.Fields.FirstOrDefault(a => a.UniqueId == hold.SourceAreaEffectId);
                var current = actor.Commands.Standard;
                var escape = actor.Descriptor.Abilities.GetAbility(Stage.BreakFree);
                data["field"] = hold?.SourceAreaEffectId;
                data["grip"] = area == null ? 0 : Generation(Stage, area, actor);
                data["canMove"] = actor.Descriptor.State.CanMove;
                data["canAct"] = actor.Descriptor.State.CanAct;
                data["hp"] = actor.HPLeft;
                data["strikes"] = Strikes(actor);
                data["payments"] = Paid(actor);
                data["checks"] = Checks(actor).Length;
                data["slot"] = current == null ? null : current.GetType().Name + "/" + RuntimeHelpers.GetHashCode(current);
                var walk = actor.Commands.Move;
                if (walk != null)
                {
                    data["walk"] = RuntimeHelpers.GetHashCode(walk);
                    data["walkStarted"] = walk.IsStarted;
                    data["walkPlayer"] = walk.CreatedByPlayer;
                }
                data["queue"] = actor.Commands.Queue.Count;
                data["inCombat"] = actor.IsInCombat;
                data["canActInCombat"] = actor.CombatState.CanActInCombat;
                data["granted"] = escape != null;
                data["available"] = escape != null && escape.Data.IsAvailableForCast;
                data["unfinished"] = actor.Commands.HasUnfinished();
                if (current != null)
                {
                    data["started"] = current.IsStarted;
                    data["finished"] = current.IsFinished;
                    data["acted"] = current.IsActed;
                    data["inReach"] = current.IsUnitEnoughClose;
                    data["cooldown"] = actor.CombatState.HasCooldownForCommand(current);
                }
                data["brain"] = actor.IsBrainActive;
                data["autoUse"] = actor.AutoUseAbility?.Blueprint?.AssetGuid;
                var toggle = actor.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => ReferenceEquals(a.Blueprint, Stage.Keep));
                data["autoEscape"] = toggle?.IsOn;
                data["x"] = actor.Position.x;
                data["z"] = actor.Position.z;
                return data;
            }

            internal JObject Observe(string moment)
            {
                var turn = Stage.Combat.CurrentTurn;
                var partner = Participant == null ? null : Member(Participant, "PartnerContext") as TurnController;
                var state = new JObject
                {
                    ["moment"] = moment, ["frame"] = Time.frameCount, ["time"] = Game.Instance.TimeController.GameTime.TotalSeconds,
                    ["turn"] = turn?.Unit?.UniqueId, ["status"] = turn?.Status.ToString(), ["paused"] = Game.Instance.IsPaused,
                    ["waitingForUI"] = Stage.Combat.WaitingForUI.Value, ["turns"] = CombatController.IsInTurnBasedCombat(),
                    ["autoEnd"] = SettingsRoot.Instance.AutoEndTurn.CurrentValue, ["round"] = Stage.Combat.RoundNumber,
                    ["partyInCombat"] = Game.Instance.Player.IsInCombat, ["casterInCombat"] = Stage.Caster.IsInCombat,
                    ["foeInCombat"] = Stage.Foe?.IsInCombat,
                    ["partner"] = partner?.Unit?.UniqueId, ["partnerStatus"] = partner?.Status.ToString(),
                    ["pair"] = (long)Member(Service, "MountedPairGeneration"), ["attached"] = Attached,
                    ["activation"] = Participant == null ? null : (string)Member(Participant, "ActivationIdentity"),
                    ["sequence"] = Participant == null ? 0L : (long)Member(Participant, "ActivationSequence"),
                    ["addressable"] = turn != null && Participant != null &&
                        (bool)Participant.GetType().GetMethod("CanAddressActor", Any).Invoke(Participant, new object[] { Horse, turn }),
                    ["mount"] = Actor(Horse), ["rider"] = Actor(Rider)
                };
                if (Neighbour != null) state["otherPair"] = Neighbour.Observe(moment);
                return state;
            }

            internal void Mark(string moment) { States.Add(Observe(moment)); }
            internal void Order(string moment, UnitCommand command)
            {
                Neighbour?.Order(moment, command);
                if (command == null || command.Executor != Horse && command.Executor != Rider) return;
                JObject row = Observe(moment);
                row["actor"] = command.Executor.UniqueId;
                row["kind"] = command.GetType().Name;
                row["id"] = RuntimeHelpers.GetHashCode(command);
                row["price"] = command.Type.ToString();
                row["player"] = command.CreatedByPlayer;
                row["started"] = command.IsStarted;
                row["acted"] = command.IsActed;
                row["result"] = command.Result.ToString();
                row["target"] = command.Target?.Unit?.UniqueId;
                row["attack"] = command is UnitAttack && !(command is UnitAttackOfOpportunity);
                row["escape"] = command is UnitUseAbility use && ReferenceEquals(use.Spell.Blueprint, Stage.BreakFree);
                Orders.Add(row);
            }

            internal void Dismount()
            {
                if (!Attached) return;
                MethodInfo method = Service.GetType().GetMethod("Dismount", Any);
                object result = method.Invoke(Service, new[] { Enum.Parse(method.GetParameters()[0].ParameterType, "Manual") });
                if (!(bool)Member(result, "Succeeded") || Attached) throw new InvalidOperationException("KMC refused dismount: " +
                    string.Join(", ", (IEnumerable<string>)Member(result, "Errors")));
            }

            internal void Attack()
            {
                Game.Instance.UI.SelectionManager.SelectUnit(Rider.View, true, false, false);
                var row = Observe("rider clicks hostile");
                States.Add(row);
                row["handled"] = new ClickUnitHandler().OnClick(Stage.Foe.View.gameObject, Stage.Foe.Position, 0);
            }
        }

        private RiddenPair ObservePair(TentacleStage stage)
        {
            var main = stage.Main;
            var kmc = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "KingmakerMountedCombat");
            var pair = new RiddenPair
            {
                Stage = stage, Bridge = kmc.GetType("KingmakerMountedCombat.Integration.MountedPatchController+PatchBridge", true),
                Witness = OwnWitness()
            };
            var facts = pair.Facts;
            Record["mounted"] = facts;
            facts["states"] = pair.States;
            facts["orders"] = pair.Orders;
            facts["mvid"] = kmc.ManifestModule.ModuleVersionId.ToString();
            facts["adapter"] = (bool)ProductStatic("KingmakerGunslinger.Spells.BlackTentacles.MountedEscape", "Installed");
            facts["binding"] = MountedBinding();
            facts["rider"] = main.UniqueId;
            facts["size"] = main.Descriptor.State.Size.ToString();
            facts["riderBrain"] = main.IsBrainActive;
            pair.Service = pair.Bridge.GetField("Service", Any).GetValue(null);
            object settings = Member(pair.Service, "settings");
            foreach (string setting in new[] { "EnableUnsafeMovementExperiment", "EnablePairedActivation", "EnablePairedCommandScheduler", "EnableUnifiedMountedTurn" })
                facts[setting] = (bool)Member(settings, setting);
            return pair;
        }

        private void ListenToPair(RiddenPair pair)
        {
            var mount = pair.Horse;
            var stage = pair.Stage;
            var listener = new TentacleCommandListener(c => pair.Order("start", c), c => pair.Order("end", c));
            tentacles.Own("paired observers", () => { listener.Dispose(); TentacleTrace.ObserveCommand = null; });
            TentacleTrace.ObserveCommand = pair.Order;
            TentacleTrace.WatchedUnit = mount;
            TentacleTrace.WatchedAbility = stage.BreakFree;
            TentacleTrace.WatchedGeneration = () => stage.Fields.Select(a => Generation(stage, a, mount)).FirstOrDefault(g => g != 0);
        }

        private IEnumerable<object> TentacleMounted(TentacleStage stage)
        {
            string scene = Id("scene");
            bool saving = scene == "mounted-save";
            bool walks = scene == "mounted-held", attacks = scene == "mounted-held-attack", approaches = scene == "mounted-held-approach", live = scene == "mounted-held-real";
            bool riderOnly = walks || attacks || approaches || live || scene == "mounted-rider", arrival = scene == "mounted-arrival";
            bool turns = scene != "mounted-real" && !live, unmounted = scene == "mounted-unmounted";
            var game = Game.Instance;
            var main = stage.Main;
            var combat = stage.Combat;
            var pair = ObservePair(stage);
            var facts = pair.Facts;
            var rank = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("1670990255e4fe948a863bafd5dbda5d");
            var horse = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("7db7c50677e39f09feef56f3831fc723");
            if (main.Descriptor.Pet != null || rank == null || horse == null || main.Descriptor.HasFact(rank) || main.Descriptor.HasFact(horse))
                throw new InvalidOperationException("The KMC Horse requires the petless fixture and both companion features.");
            if (!saving) Wield(main, new ItemEntityWeapon(PlainWeapon("StandardShortsword", false)), null);
            // The hostile can open combat as soon as it spawns. Build the full roster
            // before activating turns, as in the other combat probes.
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            combat.Activate();
            var rankFact = main.Descriptor.AddFact(rank);
            if (!saving) tentacles.Own("companion rank", () => main.Descriptor.RemoveFact(rankFact));
            var horseFact = main.Descriptor.AddFact(horse);
            if (!saving) tentacles.Own("horse feature", () => main.Descriptor.RemoveFact(horseFact));
            yield return Until("real KMC Horse", () => main.Descriptor.Pet != null && main.Descriptor.Pet.IsInState &&
                main.Descriptor.Pet.View?.AgentASP != null, 15);
            var mount = pair.Horse = main.Descriptor.Pet;
            facts["horse"] = mount.UniqueId;
            facts["horseBlueprint"] = mount.Blueprint.AssetGuid;
            if (mount.Blueprint.AssetGuid != "4016c7db400ab721ff125aef9e65e202" || mount.Descriptor.Master.Value != main)
                throw new InvalidOperationException("Wrong KMC companion.");
            mount.Position = stage.Centre + stage.Away;
            mount.Stats.HitPoints.BaseValue = 300;
            yield return GameFrames(6);
            facts["exploration"] = !main.IsInCombat && !mount.IsInCombat && !game.Player.IsInCombat;
            if (!(bool)facts["exploration"]) throw new InvalidOperationException("Fixture was in combat before any hostile was created.");
            if (!unmounted)
            {
                object result = pair.Service.GetType().GetMethod("MountRiderOn", Any, null,
                    new[] { typeof(UnitEntityData), typeof(UnitEntityData) }, null).Invoke(pair.Service, new object[] { main, mount });
                facts["admitted"] = (bool)Member(result, "Succeeded");
                facts["errors"] = new JArray((IEnumerable<string>)Member(result, "Errors"));
                if (!saving) tentacles.Own("dismount", pair.Dismount);
                if (!(bool)facts["admitted"] || !pair.Attached) throw new InvalidOperationException("KMC did not admit the exact pair: " + facts["errors"]);
                if (live)
                {
                    // The same two, taken apart and joined again before the fight: a new pair, one generation later. Everything
                    // below then happens to that one, and the rule has to find it and not the first.
                    var again = new JObject();
                    facts["remounted"] = again;
                    long first = (long)Member(pair.Service, "MountedPairGeneration");
                    yield return GameFrames(10);
                    pair.Dismount();
                    yield return GameFrames(10);
                    main.Translocate(ObstacleAnalyzer.GetNearestNode(mount.Position - stage.Away * 1.8f).clampedPosition, main.Orientation);
                    yield return GameFrames(20);
                    result = pair.Service.GetType().GetMethod("MountRiderOn", Any, null, new[] { typeof(UnitEntityData), typeof(UnitEntityData) }, null)
                        .Invoke(pair.Service, new object[] { main, mount });
                    again["admitted"] = (bool)Member(result, "Succeeded");
                    again["errors"] = new JArray((IEnumerable<string>)Member(result, "Errors"));
                    again["firstGeneration"] = first;
                    again["generation"] = (long)Member(pair.Service, "MountedPairGeneration");
                    if (!(bool)again["admitted"] || !pair.Attached || (long)again["generation"] <= first) throw new InvalidOperationException("The same two did not become a new pair: " + again);
                }
                pair.Participant = Member(pair.Lookup("CombatFor", mount), "TurnParticipant");
                yield return GameFrames(5);
                if (!pair.Attached) throw new InvalidOperationException("KMC released the pair before the encounter.");
            }
            ListenToPair(pair);
            if (!saving) WatchHolds(pair);
            int cmd = main.Stats.AdditionalCMD.BaseValue;
            if (!saving) tentacles.Own("rider defence", () => main.Stats.AdditionalCMD.BaseValue = cmd);
            main.Stats.AdditionalCMD.BaseValue += scene == "mounted-both" || riderOnly ? -40 : 40;
            mount.Stats.AdditionalCMD.BaseValue += riderOnly ? 40 : -40;
            if (saving)
            {
                // Leave the real pair in the disposable profile until the runner's
                // saveGame step. Do not form a combat or manually order an escape.
                TentacleTrace.EscapeSeeds.Enqueue(Seed(1));
                foreach (var wait in CastTentacles(stage, mount.Position, 10)) yield return wait;
                yield return Running("first exploration escape", () => pair.Checks(mount).Length > 0, 10);
                game.IsPaused = true;
                pair.Mark("before mounted save");
                var attempt = pair.Checks(mount).Single();
                if (!pair.Attached || (bool)attempt["Success"] || !(bool)attempt["resolved"] || (bool)attempt["Automatic"] ||
                    OnUnit(mount, stage.Held) == null || OnUnit(main, stage.Held) != null ||
                    game.Player.IsInCombat || mount.IsInCombat || !game.SaveManager.IsSaveAllowed())
                    throw new InvalidOperationException("Missing the peaceful, mounted, saveable failed attempt.");
                facts["saveAllowed"] = true;
                facts["savedHold"] = MountedSaveState(pair);
                yield break;
            }
            bool delay = scene == "mounted-delay";
            UnitEntityData last = null;
            if (delay)
            {
                // The last initiative can fall exactly on the round boundary, where
                // the game ends the turn instead of delaying. Give the enemy a
                // later neighbour and form the full roster before time advances.
                game.IsPaused = true;
                last = SpawnFriendly("DelayWitness", stage.Caster.Position + stage.Away * 1.8f);
                last.IsBrainActive = false;
                last.Stats.Initiative.BaseValue = -40;
                yield return Until("the last actor", () => last.IsInState && last.View != null, 15);
                int prior = main.Stats.Initiative.BaseValue;
                tentacles.Own("rider initiative", () => main.Stats.Initiative.BaseValue = prior);
                main.Stats.Initiative.BaseValue = 120;
                mount.Stats.Initiative.BaseValue = 110;
                stage.Caster.Stats.Initiative.BaseValue = 75;
                // KMC intentionally waits a full six seconds when it adopts a
                // real-time encounter. Start this combat in turns so the first
                // paired grant can be delayed before the end of the round.
                if (game.Player.IsInCombat) throw new InvalidOperationException("combat started before the delay setup");
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                combat.Activate();
            }
            if (arrival)
            {
                // The whole encounter in turns: the player has the setting on before there is any enemy, and nobody touches it again.
                game.IsPaused = true;
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                combat.Activate();
                facts["beforeAnyEnemy"] = new JObject { ["turnBasedSetting"] = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue, ["partyInCombat"] = game.Player.IsInCombat,
                    ["mountInCombat"] = mount.IsInCombat, ["riderInCombat"] = main.IsInCombat, ["foe"] = stage.Foe != null };
                if (game.Player.IsInCombat || main.IsInCombat || mount.IsInCombat) throw new InvalidOperationException("combat started before the turn-based setting");
            }
            stage.Centre = mount.Position;
            if (scene == "mounted-switch")
                foreach (var wait in AddRiddenNeighbour(pair, rank, horse)) yield return wait;
            pair.Mark("before combat");
            SpawnTentacleFoe(stage);
            Record["ids"]["hostile"] = stage.Foe.UniqueId;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 50;
            if (delay) stage.Foe.Stats.Initiative.BaseValue = 35;
            yield return Until("the adjacent hostile", () => stage.Foe.IsInState && stage.Foe.View != null, 15);
            facts["range"] = Vector3.Distance(stage.Foe.Position, mount.Position);
            if (delay)
            {
                main.JoinCombat();
                last.JoinCombat();
                if (!last.Memory.Contains(stage.Foe)) last.Memory.Add(stage.Foe);
                if (!stage.Foe.Memory.Contains(last)) stage.Foe.Memory.Add(last);
            }
            mount.JoinCombat();
            if (pair.Neighbour != null)
            {
                pair.Neighbour.Rider.JoinCombat();
                pair.Neighbour.Horse.JoinCombat();
            }
            tentacles.Own("horse combat", () => mount.CombatState.LeaveCombat());
            if (!mount.Memory.Contains(stage.Foe)) mount.Memory.Add(stage.Foe);
            if (!stage.Foe.Memory.Contains(mount)) stage.Foe.Memory.Add(mount);
            JoinTentacleFight(stage, turns, alreadyInTurns: delay || arrival);
            game.IsPaused = false;
            pair.Mark("roster joined");
            bool spent = scene == "mounted-spent";
            long delayedSequence = 0;
            int delayedRound = 0;
            if (delay)
            {
                // CanDelayPaired requires both command containers to be empty. Ask
                // before exposure, let the caster catch the horse during suspension,
                // then require resumption of this very grant on a new boundary.
                var opportunities = new JArray();
                facts["opportunities"] = opportunities;
                for (int opportunity = 0; ; opportunity++)
                {
                    foreach (var wait in PairedTurn(pair, main)) yield return wait;
                    var order = combat.SortedUnits.ToList();
                    facts["pairedInitiative"] = (string)Member(pair.Participant, "LastInitiativeObservation");
                    facts["canDelay"] = combat.CurrentTurn.CanDelay();
                    facts["casterPosition"] = order.IndexOf(stage.Caster);
                    facts["foePosition"] = order.IndexOf(stage.Foe);
                    facts["riderPosition"] = order.IndexOf(main);
                    facts["foeDelay"] = stage.Foe.GetTimeToNextTurn();
                    facts["roundLeft"] = combat.TimeToNextRound;
                    opportunities.Add(new JObject
                    {
                        ["round"] = combat.RoundNumber, ["remaining"] = combat.TimeToNextRound,
                        ["canDelay"] = (bool)facts["canDelay"],
                        ["order"] = new JArray(order.Select(unit => new JObject
                        {
                            ["id"] = unit.UniqueId, ["bonus"] = unit.Stats.Initiative.ModifiedValue,
                            ["initiative"] = unit.CombatState.Initiative, ["wait"] = unit.GetTimeToNextTurn()
                        }))
                    });
                    if ((bool)facts["canDelay"] && order.IndexOf(main) >= 0 && order.IndexOf(stage.Caster) > order.IndexOf(main) &&
                        order.IndexOf(stage.Foe) > order.IndexOf(stage.Caster) && stage.Foe.GetTimeToNextTurn() < combat.TimeToNextRound) break;
                    if (opportunity != 0) throw new InvalidOperationException("No legal pair delay across the wizard within a round");
                    // One empty opening turn is allowed if combat started late in
                    // the initiative order. No field, hold or escape exists yet.
                    pair.Mark("opening turn without a delay target");
                    EndTurn(combat);
                    yield return Until("leaving the opening turn", () => combat.CurrentTurn?.Unit != main, 15);
                }
                delayedRound = combat.RoundNumber;
                delayedSequence = (long)Member(pair.Participant, "ActivationSequence");
                pair.Mark("before delay");
                combat.CurrentTurn.DelayInitiaive(stage.Foe);
                pair.Mark("delay");
                yield return Until("delayed turn to yield", () => combat.CurrentTurn?.Unit != main, 15);
            }
            bool ordinary = scene == "mounted-ordinary";
            if (turns) foreach (var wait in PairedTurn(pair, spent || ordinary || walks || attacks || approaches ? main : stage.Caster)) yield return wait;
            pair.Mark("before field");
            if (pair.Attached == unmounted) throw new InvalidOperationException("Unexpected relationship entering combat.");
            pair.Witness.Clear();
            if (ordinary)
            {
                // Before the first spell, attack, hold or use of either budget.
                // Keep this observation separate from both post-spell clicks.
                if (stage.Fields.Length != 0 || !main.HasStandardAction() || !mount.HasStandardAction())
                    throw new InvalidOperationException("Missing a fresh shared activation.");
                yield return GameFrames(20);
                pair.Mark("untouched activation");
                foreach (var wait in Arrives(pair, "openingMove", 2f, false)) yield return wait;
                // The matched terrain control needs a new, unspent shared activation.
                foreach (var wait in NextActivation(pair)) yield return wait;
                stage.Centre = mount.Position;
                foreach (var wait in MountedGroundComparison(pair, null)) yield return wait;
                yield break;
            }
            if (walks || attacks || approaches || live)
            {
                foreach (var wait in walks ? MountedHeldWalks(pair) : attacks ? MountedHeldAttacks(pair) : approaches ? MountedHeldApproach(pair) : MountedHeldRealTime(pair)) yield return wait;
                yield break;
            }
            if (!turns)
            {
                foreach (var wait in MountedRealTime(pair)) yield return wait;
                yield break;
            }
            TentacleTrace.EscapeSeeds.Enqueue(Seed(scene == "mounted-both" ? 20 : 1));
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            if (spent)
            {
                // Catch an actual committed mount swing. The first field arrives in
                // wind-up, the second after resolution. Neither grants another action.
                pair.Attack();
                UnitAttack strike = null;
                yield return Running("the mount's native attack wind-up", () =>
                {
                    var current = mount.Commands.Standard as UnitAttack;
                    if (current == null || !current.IsStarted || current.IsFinished || current.IsActed ||
                        current.GetType().Name != "MountedPairAttackCommand" || !(bool)Member(current, "NativeSequenceStarted")) return false;
                    strike = current;
                    return true;
                }, 20);
                if (strike == null) yield break;
                facts["committedAttack"] = RuntimeHelpers.GetHashCode(strike);
                pair.Mark("native horse attack committed");
                PlaceHazard(stage);
                yield return FieldStarts(stage, 1);
                pair.Mark("gripped during swing");
                Expect(OnUnit(mount, stage.Held) != null && !strike.IsActed && pair.Strikes(mount) == 0,
                    "the first hold missed the committed swing");
                yield return Running("the pair's paid strikes", () => strike.IsActed && pair.Strikes(mount) > 0 &&
                    !mount.HasStandardAction() && pair.Strikes(main) > 0 && !main.HasStandardAction(), 20);
                pair.Mark("already paid");
                Expect(combat.CurrentTurn?.Unit == main && pair.Strikes(mount) == 1, "wrong activation or extra attack");
                PlaceHazard(stage);
                yield return FieldStarts(stage, 2);
                yield return GameFrames(15);
            }
            else foreach (var wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            pair.Mark("cast");
            Expect((OnUnit(main, stage.Held) != null) == (scene == "mounted-both" || scene == "mounted-rider"), "wrong rider hold");
            Expect((OnUnit(mount, stage.Held) != null) == (scene != "mounted-rider"), "wrong horse hold");
            if (turns)
            {
                Expect(pair.Paid(mount) == 0 && pair.Checks(mount).Length == 0, "horse acted before an available paired budget");
                EndTurn(combat);
                if (spent) yield return Until("leaving the spent activation", () => combat.CurrentTurn?.Unit != main, 15);
                foreach (var wait in PairedTurn(pair, unmounted ? mount : main)) yield return wait;
            }
            pair.Mark("first opportunity");
            int observed = 0;
            string lastSlot = null;
            Func<bool> monitor = () =>
            {
                var command = mount.Commands.Standard;
                string slot = command == null ? "empty" : RuntimeHelpers.GetHashCode(command) + "/" + command.IsStarted + "/" + command.IsActed;
                if (slot != lastSlot && observed < 12) { pair.Mark("slot " + slot); lastSlot = slot; }
                return ++observed >= 50;
            };
            if (delay)
            {
                pair.Mark("resumed");
                Expect(combat.RoundNumber == delayedRound && delayedSequence > 0 &&
                    (long)Member(pair.Participant, "ActivationSequence") == delayedSequence,
                    "the activation did not resume with the same grant");
            }
            if (unmounted || scene == "mounted-rider")
            {
                yield return GameFrames(40);
                pair.Mark("ordinary control");
                Expect(pair.Paid(mount) == 0 && pair.Checks(mount).Length == 0 && mount.HasStandardAction(), "forced a companion action");
                if (!unmounted)
                {
                    foreach (var wait in HeldTravel(pair, "riderHeld")) yield return wait;
                    pair.Attack();
                    yield return Running("the ridden pair's ordinary attacks", () => pair.Strikes(mount) > 0, 15);
                    pair.Mark("free horse attacked");
                    Expect(pair.Strikes(mount) > 0 && OnUnit(main, stage.Held) != null && pair.Checks(main).Length == 0, "rider-only control failed");
                }
                yield break;
            }
            yield return Until("observe the mount without rider input", monitor, 15);
            pair.Mark("idle rider");
            bool both = scene == "mounted-both";
            CheckHorsePayment(pair, 0, both, true);
            if (spent)
            {
                Expect(stage.Fields.Length == 2 && pair.Paid(mount) == 1 && pair.Checks(mount).Length == 1,
                    "a spent horse did not wait for the next activation or escaped twice across two fields");
                yield break;
            }
            Expect(pair.Strikes(mount) == 0 && pair.Checks(main).Length == 0 && main.HasStandardAction(), "idle rider or mount made another action");
            if (pair.Paid(mount) != 1) yield break;
            if (scene == "mounted-delay")
            {
                // Unlike the both-held control, the rider has spent nothing.
                foreach (var wait in HeldTravel(pair, "horseHeld")) yield return wait;
                Expect(main.HasStandardAction() && pair.Paid(mount) == 1 && OnUnit(mount, stage.Held) != null,
                    "travel spent the free rider's action or freed the horse");
                foreach (var wait in MountedDispel(pair)) yield return wait;
                yield break;
            }
            if (scene == "mounted-switch")
            {
                var neighbour = pair.Neighbour;
                var start = pair.Orders.First(o => (bool)o["escape"] && (string)o["moment"] == "start")["otherPair"];
                var paid = pair.Orders.First(o => (bool)o["escape"] && (string)o["moment"] == "paid")["otherPair"];
                Expect((bool)start["attached"] && (bool)paid["attached"] && !(bool)paid["addressable"] &&
                    (long)start["pair"] == (long)paid["pair"] && (long)start["sequence"] == (long)paid["sequence"],
                    "the unrelated pair changed ownership during escape");
                foreach (string actor in new[] { "mount", "rider" })
                    foreach (string key in new[] { "slot", "queue", "standardCooldown", "moveCooldown", "grip", "checks" })
                        Expect(JToken.DeepEquals(start[actor][key], paid[actor][key]), "changed another pair's " + actor + " " + key);
                Expect(TraceCount("check", neighbour.Horse) > 0 && TraceCount("check", neighbour.Rider) > 0 &&
                    OnUnit(neighbour.Horse, stage.Held) == null && OnUnit(neighbour.Rider, stage.Held) == null &&
                    neighbour.Checks(neighbour.Horse).Length == 0 && neighbour.Checks(neighbour.Rider).Length == 0,
                    "expected both unrelated actors to face the field and remain free");
                game.IsPaused = true;
                pair.Mark("pause");
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                combat.Activate();
                yield return GameFrames(15);
                pair.Mark("switched while paused");
                Expect(pair.Checks(mount).Length == 1 && pair.Paid(mount) == 1, "duplicate across pause or mode switch");
                game.IsPaused = false;
                yield return Running("ordinary time to resume", WaitSeconds(0.3), 10);
                pair.Mark("resumed in real time");
                Expect(pair.Checks(mount).Length == 1 && pair.Paid(mount) == 1, "switch refunded the spent standard");
                holdWatch.Apart();
                if (pair.Attached) pair.Dismount();
                pair.Mark("dismounted");
                Expect(!pair.Attached && OnUnit(mount, stage.Held) != null, "separation removed the grip");
                Expect(neighbour.Attached && neighbour.Checks(neighbour.Horse).Length == 0 &&
                    neighbour.Checks(neighbour.Rider).Length == 0 && !neighbour.Orders.Any(o => (bool)o["escape"]),
                    "dismount changed the other pair or a command crossed between pairs");
                yield break;
            }
            if (both)
            {
                Expect(OnUnit(main, stage.Held) != null && OnUnit(mount, stage.Held) == null, "mount escape transferred");
                // The first of two releases carries nobody away.
                foreach (var wait in StaysPut(pair, "horseReleasedFirst", row => RequestTravel(pair, row), isolated: false)) yield return wait;
                var own = ClickBreakFree(stage, main);
                yield return Running("rider's independent attempt", () => own != null && own.IsFinished, 15);
                pair.Mark("rider's independent attempt");
                Expect(pair.Paid(main) == 1 && pair.Checks(main).Length == 1 && OnUnit(main, stage.Held) == null, "rider could not pay separately");
                // Reverse the two outcomes during a fresh activation, leaving the mount restrained.
                foreach (var field in stage.Fields) field.ForceEnd();
                if (combat.CurrentTurn?.Unit == main) EndTurn(combat);
                foreach (var wait in PairedTurn(pair, stage.Caster)) yield return wait;
                TentacleTrace.EscapeSeeds.Enqueue(Seed(1));
                TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
                foreach (var wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
                EndTurn(combat);
                foreach (var wait in PairedTurn(pair, main)) yield return wait;
                yield return GameFrames(50);
                CheckHorsePayment(pair, 1, false, true);
                var remaining = OnUnit(mount, stage.Held);
                Expect(remaining != null && OnUnit(main, stage.Held) != null && pair.Checks(main).Length == 1,
                    "the second grip did not hold both independently");
                var second = ClickBreakFree(stage, main);
                yield return Running("rider frees only the rider", () => second != null && second.IsFinished, 15);
                pair.Mark("rider frees only the rider");
                Expect(pair.Paid(main) == 2 && pair.Paid(mount) == 2 && pair.Checks(main).Length == 2 &&
                    OnUnit(main, stage.Held) == null && ReferenceEquals(remaining, OnUnit(mount, stage.Held)),
                    "the rider's success removed or replaced the horse's grip");
                foreach (var wait in HeldTravel(pair, "horseHeld")) yield return wait;
                yield break;
            }
            pair.Attack();
            yield return Running("rider's independent attack", () => pair.Strikes(main) > 0 && !main.HasStandardAction(), 15);
            pair.Mark("rider attacked");
            Expect(pair.Strikes(main) > 0 && pair.Strikes(mount) == 0 && pair.Paid(mount) == 1 && !main.HasStandardAction(), "wrong rider attack payment");
            if (combat.CurrentTurn?.Unit == main) EndTurn(combat);
            yield return Until("leaving the rider turn", () => combat.CurrentTurn?.Unit != main, 15);
            foreach (var wait in PairedTurn(pair, main)) yield return wait;
            yield return GameFrames(50);
            pair.Mark("next activation");
            CheckHorsePayment(pair, 1, true, true);
            Expect(pair.Paid(mount) == 2 && main.HasStandardAction() && !mount.HasStandardAction() && OnUnit(mount, stage.Held) == null &&
                pair.Strikes(mount) == 0 && mount.Descriptor.State.CanMove, "no independent recovery after the second paid attempt");
            if (arrival)
            {
                // E1: both free, the rider unspent, no delay, no injected condition and no change of mode. One fresh player
                // click, beyond a free step and inside the field, has to end at its goal in this very turn.
                foreach (var wait in Arrives(pair, "arrivalAfterEscape", 4f, true, afterEscape: true)) yield return wait;
                facts["turnsInEveryObservation"] = pair.States.Skip(1).Concat(pair.Orders).Where(state => (bool)state["partyInCombat"]).All(state => (bool)state["turns"]);
                facts["settingAfterwards"] = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
                Expect((bool)facts["turnsInEveryObservation"] && (bool)facts["settingAfterwards"], "the encounter was not in turns from its first moment");
                Expect(pair.Paid(mount) == 2 && !mount.HasStandardAction() && main.HasStandardAction() && stage.Fields.Length == 1 &&
                    stage.Fields.Single().View.Shape.Contains(mount.Position, mount.View.Corpulence), "the walk refunded the escape, spent the rider or left the field");
                TentacleTrace.SteadyFieldSeed = Seed(1);
                foreach (var wait in NextActivation(pair)) yield return wait;
                Expect(main.HasStandardAction() && mount.HasStandardAction() && main.HasMoveAction() && mount.HasMoveAction(), "the next turn did not renew both budgets");
                yield break;
            }
            // Start the queued-order regression directly from this spent horse and
            // idle rider. It must run even when KMC accepts paired travel in turns.
            foreach (var wait in RealTimeTravel(pair)) yield return wait;
        }

        // An actual second pair in the same field. The live world's admission service
        // allocates the independent owner. Neither partner is given a KMG command.
        private IEnumerable<object> AddRiddenNeighbour(RiddenPair first, BlueprintFeature rank, BlueprintFeature horse)
        {
            var stage = first.Stage;
            var position = stage.Centre + Vector3.Cross(Vector3.up, stage.Away) * 4f;
            var rider = StarterCompanion(position);
            tentacles.Own("second rider", () =>
            {
                var player = Game.Instance.Player;
                rider.CombatState.LeaveCombat();
                rider.Descriptor.State.CanRemoveFromParty = true;
                player.DismissCompanion(rider);
                Game.Instance.EntityDestroyer.Tick();
                if (player.PartyCharacters.Any(r => r.Value == rider) || player.RemoteCompanions.Any(r => r.Value == rider) ||
                    player.ExCompanions.Any(r => r.Value == rider) || player.CrossSceneState.AllEntityData.Contains(rider) ||
                    rider.HoldingState != null) throw new InvalidOperationException("second rider was not released");
            });
            if (!rider.Descriptor.IsTurnedOn) rider.Descriptor.TurnOn();
            if (rider.Descriptor.Pet != null) throw new InvalidOperationException("second rider already has a pet");
            var level = rider.Descriptor.AddFact(rank);
            tentacles.Own("second rank", () => rider.Descriptor.RemoveFact(level));
            var companion = rider.Descriptor.AddFact(horse);
            tentacles.Own("second companion", () => rider.Descriptor.RemoveFact(companion));
            yield return Until("second KMC Horse", () => rider.Descriptor.Pet != null && rider.Descriptor.Pet.IsInState &&
                rider.Descriptor.Pet.View?.AgentASP != null, 15);
            var animal = rider.Descriptor.Pet;
            if (animal == null || animal == first.Horse || animal.Blueprint.AssetGuid != first.Horse.Blueprint.AssetGuid ||
                animal.Descriptor.Master.Value != rider) throw new InvalidOperationException("wrong second horse");
            animal.Position = position + stage.Away;
            animal.Stats.AdditionalCMD.BaseValue += 40;
            rider.Stats.AdditionalCMD.BaseValue += 40;
            yield return GameFrames(6);
            object world = first.Bridge.GetProperty("World", Any).GetValue(null, null);
            var owner = world.GetType().GetMethod("GetOrCreateAdmission", Any).Invoke(world, new object[] { rider, animal });
            if (owner == null || ReferenceEquals(owner, first.Service)) throw new InvalidOperationException("no independent KMC admission");
            var next = new RiddenPair { Stage = stage, Service = owner, Bridge = first.Bridge, OtherRider = rider,
                Horse = animal, Witness = first.Witness };
            // This newly spawned companion has no authored scene hierarchy. Give
            // its view a stable container for KMC's own sibling reservation. KMC
            // still owns the entire attachment, restoration and dismount.
            var body = rider.View.transform;
            var previous = body.parent;
            int index = body.GetSiblingIndex();
            var container = new GameObject("TentacleSecondRider");
            first.Facts["secondRiderAtRoot"] = previous == null;
            tentacles.Own("second rider container", () =>
            {
                if (next.Attached || body.parent != container.transform || container.transform.childCount != 1)
                    throw new InvalidOperationException("KMC did not restore the second rider's sibling slot");
                body.SetParent(previous, true);
                body.SetSiblingIndex(index);
                if (container.transform.childCount != 0 || body.parent != previous)
                    throw new InvalidOperationException("second rider container still occupied");
                UnityEngine.Object.Destroy(container);
                first.Facts["secondRiderRestored"] = true;
            });
            body.SetParent(container.transform, true);
            if (body.GetSiblingIndex() != 0 || container.transform.childCount != 1)
                throw new InvalidOperationException("no stable second rider sibling slot");
            var result = owner.GetType().GetMethod("MountRiderOn", Any, null,
                new[] { typeof(UnitEntityData), typeof(UnitEntityData) }, null).Invoke(owner, new object[] { rider, animal });
            tentacles.Own("second horse combat", () => animal.CombatState.LeaveCombat());
            tentacles.Own("second dismount", next.Dismount);
            if (!(bool)Member(result, "Succeeded") || !next.Attached)
                throw new InvalidOperationException("KMC second mount: " + string.Join(", ", (IEnumerable<string>)Member(result, "Errors")));
            next.Participant = Member(next.Lookup("CombatFor", animal), "TurnParticipant");
            if (next.Participant == null || ReferenceEquals(next.Participant, first.Participant))
                throw new InvalidOperationException("KMC second participant missing or shared");
            first.Neighbour = next;
            first.Facts["otherHorse"] = animal.UniqueId;
            first.Facts["otherRider"] = rider.UniqueId;
            first.Facts["otherOrders"] = next.Orders;
            yield return GameFrames(5);
            Expect(first.Attached && next.Attached, "second admission displaced a rider");
        }

        private IEnumerable<object> PairedTurn(RiddenPair pair, UnitEntityData wanted)
        {
            var combat = pair.Stage.Combat;
            var transitions = new JArray();
            var waits = (JArray)(pair.Facts["turnWaits"] ?? (pair.Facts["turnWaits"] = new JArray()));
            waits.Add(new JObject { ["wanted"] = wanted.UniqueId, ["transitions"] = transitions });
            string previous = null;
            yield return Until("the native turn of " + wanted.CharacterName, () =>
            {
                var turn = combat.CurrentTurn;
                var key = turn?.Unit?.UniqueId + "/" + turn?.Status + "/" + combat.WaitingForUI.Value + "/" +
                    Game.Instance.IsPaused + "/" + combat.RoundNumber;
                if (previous != key && transitions.Count < 32)
                {
                    transitions.Add(pair.Observe("waiting"));
                    previous = key;
                }
                if (turn == null || combat.WaitingForUI.Value || Game.Instance.IsPaused) return false;
                if (turn.Status != TurnController.TurnStatus.Preparing && turn.Status != TurnController.TurnStatus.Acting) return false;
                if (turn.Unit == wanted) return true;
                turn.ForceToEnd(true);
                return false;
            }, 30);
            pair.Mark("turn wait ended");
            if (combat.CurrentTurn?.Unit != wanted || combat.WaitingForUI.Value || Game.Instance.IsPaused)
                throw new InvalidOperationException("No usable activation for " + wanted.CharacterName);
        }

        // Only establish a hazard at a specific point inside another actor's turn.
        // This uses a real spell effect but provides no evidence of the wizard's cost.
        private static void PlaceHazard(TentacleStage stage, int die = 10)
        {
            stage.Book.Rest();
            TentacleTrace.FieldSeeds.Enqueue(Seed(die));
            Rulebook.Trigger(new RuleCastSpell(stage.Book.GetMemorizedSpells(4).First(value =>
                value.Spell != null && ReferenceEquals(value.Spell.Blueprint, stage.Spell)).Spell, new TargetWrapper(stage.Centre)));
        }

        private IEnumerable<object> MountedDispel(RiddenPair pair)
        {
            var stage = pair.Stage;
            var horse = pair.Horse;
            var original = stage.Fields.Single();
            UnitUseAbility interrupted = null;
            bool dispelled = false;
            // Start and act share a frame. Use the native start notification to end the
            // old field at the last possible point, then let the game settle the command.
            Action<UnitCommand> started = command =>
            {
                var use = command as UnitUseAbility;
                if (interrupted != null || use == null || command.Executor != horse || use.Spell.Blueprint != stage.BreakFree) return;
                interrupted = use;
                UnityEngine.Random.InitState(Seed(20));
                var dispel = new RuleDispelMagic(stage.Caster, stage.Caster, original, RuleDispelMagic.CheckType.CasterLevel, StatType.Unknown);
                Rulebook.Trigger(dispel);
                dispelled = dispel.Success;
                pair.Mark("dispel on command start");
            };
            using (new TentacleCommandListener(started, command => { }))
            {
                EndTurn(stage.Combat);
                yield return Until("leaving the pair before dispel", () => stage.Combat.CurrentTurn?.Unit != pair.Rider, 15);
                foreach (var wait in PairedTurn(pair, pair.Rider)) yield return wait;
                yield return Until("canceled horse command", () => interrupted != null && interrupted.IsFinished, 15);
            }
            yield return GameFrames(10);
            pair.Mark("after interruption");
            Expect(dispelled && !interrupted.IsActed && stage.Fields.Length == 0 && horse.HasStandardAction() &&
                pair.Rider.HasStandardAction() && pair.Checks(horse).Length == 1 && pair.Paid(horse) == 1,
                "canceled horse order rolled, paid or occupied the new activation");
            if (!dispelled || stage.Fields.Length != 0) yield break;
            foreach (var wait in MountedGroundComparison(pair, original)) yield return wait;
        }

        private IEnumerable<object> MountedGroundComparison(RiddenPair pair, AreaEffectEntityData original)
        {
            bool ordinary = original == null;
            var stage = pair.Stage;
            var horse = pair.Horse;
            var spell = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(MagicMissileId);
            if (pair.Rider.Descriptor.HasFact(spell)) throw new InvalidOperationException("Expected the rider without Magic Missile.");
            var missile = pair.Rider.Descriptor.AddFact<Ability>(spell);
            tentacles.Own("rider missile", () => pair.Rider.Descriptor.RemoveFact(missile));
            var order = new UnitUseAbility(missile.Data, new TargetWrapper(stage.Foe));
            pair.Rider.Commands.Run(order);
            yield return Running("the rider's spell to finish", () => order.IsFinished, 15);
            pair.Mark("rider paid before second field");
            Expect(order.Result == UnitCommand.ResultType.Success && !pair.Rider.HasStandardAction() && horse.HasStandardAction(),
                "the rider's spell did not consume only the rider's action");
            if (ordinary)
            {
                // Same spell, seat, destination, field and action by the rider.
                // Force a natural miss. The horse keeps its standard in the control.
                PlaceHazard(stage, 1);
                yield return FieldStarts(stage, 1);
                yield return GameFrames(65);
                pair.Mark("ordinary shared turn");
                Expect(OnUnit(horse, stage.Held) == null && OnUnit(pair.Rider, stage.Held) == null &&
                    OnUnit(horse, stage.Terrain) != null && pair.Paid(horse) == 0 && pair.Checks(horse).Length == 0 &&
                    horse.HasStandardAction() && !pair.Rider.HasStandardAction(), "ordinary control acquired a hold or lost a budget");
                foreach (var wait in FreeTravel(pair, true)) yield return wait;
                yield break;
            }
            if (!horse.Descriptor.State.CanAct) throw new InvalidOperationException("Expected an able mount before the condition.");
            horse.Descriptor.State.AddCondition(UnitCondition.CantAct);
            bool blocked = true;
            tentacles.Own("unable to act", () => { if (blocked) horse.Descriptor.State.RemoveCondition(UnitCondition.CantAct); });
            PlaceHazard(stage);
            yield return FieldStarts(stage, 1);
            yield return GameFrames(15);
            pair.Mark("held but unable to act");
            Expect(OnUnit(horse, stage.Held) != null && !horse.Descriptor.State.CanAct &&
                pair.Paid(horse) == 1 && pair.Checks(horse).Length == 1, "mount acted while unable");
            horse.Descriptor.State.RemoveCondition(UnitCondition.CantAct);
            blocked = false;
            yield return GameFrames(50);
            pair.Mark("new field in the same activation");
            CheckHorsePayment(pair, 1, true, true, riderSpent: true);
            Expect(stage.Fields.Single() != original && pair.Paid(horse) == 2 && pair.Checks(horse).Length == 2 &&
                !horse.HasStandardAction() && !pair.Rider.HasStandardAction() && OnUnit(horse, stage.Held) == null &&
                pair.Strikes(horse) == 0, "the new grip reused the stale command or lost the unspent action");
            foreach (var wait in FreeTravel(pair, false)) yield return wait;
        }

        private static bool UnpreparedRefusal(JObject walk)
        {
            var issued = walk["issued"];
            return (bool?)walk["input"]["Prepared"] == false && (bool?)issued["Prepared"] == false &&
                (float)issued["MoveUsed"] == 0 && (float)issued["TimeMoved"] == 0 &&
                (int)issued["mountMoves"] == 0 && (int)issued["riderMoves"] == 0 &&
                (string)issued["feedback"] == "The mount has no movement available in this paired activation." &&
                issued["rejections"].Values<string>().SequenceEqual(new[] { "WrongActionState" });
        }

        private IEnumerable<object> FreeTravel(RiddenPair pair, bool ordinary)
        {
            // Mounted Combat before 0.3.1 refused this click in turns. That is still named in the record, and it is a failure:
            // a positive control needs the original order to arrive.
            foreach (var wait in Arrives(pair, "freeMove", 2f, false, afterEscape: !ordinary, gameChooses: true)) yield return wait;
            var walk = (JObject)pair.Facts["freeMove"];
            walk["allocationRefused"] = UnpreparedRefusal(walk);
            pair.Mark(ordinary ? "ordinary movement" : "movement after escape");
            Expect(pair.Attached && pair.Paid(pair.Horse) == (ordinary ? 0 : 2) && pair.Horse.HasStandardAction() == ordinary && !pair.Rider.HasStandardAction(),
                "post-escape movement restored a standard action or split the pair");
        }

        private IEnumerable<object> RealTimeTravel(RiddenPair pair)
        {
            var horse = pair.Horse;
            var from = horse.Position;
            var seat = pair.Rider.Position;
            var field = pair.Stage.Fields.Single();
            var game = Game.Instance;
            // The caster's initiative determines the next field deadline. It can
            // be due at the mode boundary or still be several seconds away.
            pair.Facts["nextPulse"] = (long)TentacleTrace.Read(pair.Stage.State(field), "NextPulse");
            TentacleTrace.FieldSeeds.Enqueue(Seed(10));
            TentacleTrace.EscapeSeeds.Enqueue(Seed(1));
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            game.IsPaused = true;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            pair.Stage.Combat.Activate();
            yield return GameFrames(15);
            game.IsPaused = false;
            yield return Running("return to real time", () => !CombatController.IsInTurnBasedCombat(), 10);
            yield return Running("the next field check to catch the horse again", () =>
                OnUnit(horse, pair.Stage.Held)?.SourceAreaEffectId == field.UniqueId, 8);
            if (OnUnit(horse, pair.Stage.Held) == null || pair.Paid(horse) != 2 || Vector3.Distance(from, horse.Position) > 0.05f)
                throw new InvalidOperationException("Expected recapture before the next payment at the original location.");
            var live = new JObject();
            pair.Facts["realMove"] = live;
            pair.Mark("before real-time order");
            float riderClock = pair.Rider.CombatState.Cooldown.StandardAction;
            RequestTravel(pair, live);
            var order = horse.Commands.Move;
            pair.Mark("blocked ground order");
            if (order == null || !ReferenceEquals(order.Executor, horse) || order.IsStarted || !order.CreatedByPlayer ||
                horse.Descriptor.State.CanMove || OnUnit(horse, pair.Stage.Held)?.SourceAreaEffectId != field.UniqueId ||
                horse.HasStandardAction() || pair.Rider.CombatState.Cooldown.StandardAction != riderClock)
                throw new InvalidOperationException("Missing fresh hold, spent horse or live stationary ground order.");
            live["order"] = RuntimeHelpers.GetHashCode(order);
            live["targetDistance"] = Vector3.Distance(from, order.Target);
            for (int i = 2; i <= 3; i++)
            {
                bool ready = false;
                yield return Running("paid escape with a blocked ground order", () =>
                {
                    if (!ready && horse.HasStandardAction() && horse.CombatState.CanActInCombat)
                    {
                        ready = true;
                        pair.Mark("standard available for payment " + (i + 1));
                    }
                    return pair.Paid(horse) > i;
                }, 15);
                pair.Mark("ground order checkpoint " + (i + 1));
                if (pair.Paid(horse) <= i) throw new InvalidOperationException("No escape payment with a blocked ground order.");
                CheckHorsePayment(pair, i, i == 3, false);
                var prices = pair.Orders.Where(o => (bool)o["escape"] && (string)o["actor"] == horse.UniqueId &&
                    (string)o["moment"] == "paid").ToArray();
                Expect(prices.Length == i + 1 && (double)prices[i]["time"] - (double)prices[i - 1]["time"] >= 5.5 &&
                    (int?)prices[i]["mount"]["walk"] == RuntimeHelpers.GetHashCode(order) &&
                    (bool)prices[i]["rider"]["hasStandard"] && !horse.HasStandardAction() &&
                    ReferenceEquals(order, horse.Commands.Move) && pair.Attached && pair.Strikes(horse) == 0 &&
                    (i == 3 || OnUnit(horse, pair.Stage.Held) != null && Vector3.Distance(from, horse.Position) < 0.05f &&
                        Vector3.Distance(seat, pair.Rider.Position) < 0.05f), "the blocked order, hold or budget changed unexpectedly");
            }
            Expect(OnUnit(horse, pair.Stage.Held) == null && horse.Descriptor.State.CanMove,
                "a successful retry did not free the horse for movement");
            // The pair is still inside the field. A later pulse can coincide
            // with arrival. Isolate completion with a miss on that next roll.
            TentacleTrace.FieldSeeds.Enqueue(Seed(1));
            yield return Running("the same ground order in real time", () => Vector3.Distance(horse.Position, from) > 0.6f &&
                Vector3.Distance(pair.Rider.Position, seat) > 0.6f, 10);
            live["settled"] = TravelState(pair);
            live["horseTravel"] = Vector3.Distance(horse.Position, from);
            live["riderTravel"] = Vector3.Distance(pair.Rider.Position, seat);
            pair.Mark("real-time movement");
            live["sameOrder"] = ReferenceEquals(order, horse.Commands.Move);
            live["approachRemaining"] = Vector3.Distance(horse.Position, order.Target);
            // UnitMoveTo approaches before its action starts. Observe that same
            // command all the way to its native completion at the destination.
            Expect((bool)live["sameOrder"] && (float)live["approachRemaining"] < (float)live["targetDistance"] - 0.4f,
                "the original order did not approach its destination");
            yield return Running("arrival on the original order", () => order.IsFinished, 4);
            pair.Mark("ground order ended");
            live["result"] = order.Result.ToString();
            live["remaining"] = Vector3.Distance(horse.Position, order.Target);
            Expect(order.IsFinished && order.Result == UnitCommand.ResultType.Success &&
                (float)live["remaining"] < 0.5f && pair.Rider.HasStandardAction() && pair.Paid(pair.Rider) == 0,
                "the original ground command did not finish independently");
            Expect(pair.Attached && pair.Stage.Fields.Single() == field &&
                pair.Paid(horse) == 4 && pair.Checks(horse).Length == 4 &&
                OnUnit(horse, pair.Stage.Held) == null && OnUnit(pair.Rider, pair.Stage.Held) == null,
                "the positive control lost the pair or field, or changed escape counts");
        }

        private IEnumerable<object> MountedRealTime(RiddenPair pair)
        {
            var stage = pair.Stage;
            var main = pair.Rider;
            var horse = pair.Horse;
            var autoUse = main.AutoUseAbility;
            for (int pass = 0; pass < 2; pass++)
            {
                bool both = pass == 1;
                if (both) main.Stats.AdditionalCMD.BaseValue -= 80;
                TentacleTrace.EscapeSeeds.Enqueue(Seed(1));
                TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
                int first = pair.Orders.Count;
                int hits = pair.Strikes(main);
                int attempts = pass * 2;
                // Queue the rider's actual attack on pause. Leave both native budgets, the
                // mount's brain and KMC's attack intent alone while the field takes effect.
                Game.Instance.IsPaused = true;
                pair.Attack();
                pair.Mark("queued before exposure");
                if (both) TentacleTrace.OnNewHold = (id, row) =>
                {
                    if (id != main.UniqueId) return;
                    var keep = main.Descriptor.ActivatableAbilities.Enumerable.Single(a => ReferenceEquals(a.Blueprint, stage.Keep));
                    row["beforeChoice"] = keep.IsOn;
                    new MechanicActionBarSlotActivableAbility { Unit = main, ActivatableAbility = keep }.OnClick();
                    row["afterChoice"] = keep.IsOn;
                    Expect((bool)row["beforeChoice"] && !keep.IsOn, "rider could not opt out on this hold");
                };
                PlaceHazard(stage);
                Game.Instance.IsPaused = false;
                yield return FieldStarts(stage, 1);
                pair.Mark("real-time grip");
                TentacleTrace.OnNewHold = null;
                Expect(OnUnit(horse, stage.Held) != null && (OnUnit(main, stage.Held) != null) == both, "wrong real-time grips");
                yield return Running("the mount's two checks and the rider's attack",
                    () => pair.Paid(horse) >= attempts + 2 && pair.Checks(horse).Length >= attempts + 2 &&
                        pair.Strikes(main) > hits && OnUnit(horse, stage.Held) == null, 25);
                pair.Mark("real-time escape");
                CheckHorsePayment(pair, attempts, false, false);
                CheckHorsePayment(pair, attempts + 1, true, false);
                var orders = pair.Orders.Skip(first).ToArray();
                var attacks = orders.Where(o => (bool)o["attack"]).ToArray(); // includes KMC's MountedPairSingleAttack
                var prices = orders.Where(o => (string)o["actor"] == horse.UniqueId && (bool)o["escape"] && (string)o["moment"] == "paid").ToArray();
                Expect(prices.Length == 2 && (double)prices[1]["time"] - (double)prices[0]["time"] >= 5.5 &&
                    pair.Paid(horse) == attempts + 2 && pair.Checks(horse).Length == attempts + 2 &&
                    pair.Paid(main) == 0 && pair.Checks(main).Length == 0 && (OnUnit(main, stage.Held) != null) == both &&
                    ReferenceEquals(autoUse, main.AutoUseAbility), "real-time cadence, independence or rider choice changed");
                Expect(attacks.Any(o => (string)o["actor"] == main.UniqueId && (string)o["target"] == stage.Foe.UniqueId &&
                    (string)o["moment"] == "paid") && !attacks.Any(o => (string)o["actor"] == horse.UniqueId &&
                    (string)o["moment"] == "start" && (int)o["mount"]["grip"] != 0), "lost the rider order or started horse melee under a grip");
                yield return FieldsEnd(stage);
            }
            int prior = pair.Strikes(horse);
            pair.Attack();
            yield return Running("the free mount to resume ordinary melee", () => pair.Strikes(horse) > prior, 20);
            pair.Mark("resumed ordinary melee");
            Expect(pair.Attached && pair.Paid(horse) == 4 && pair.Checks(horse).Length == 4, "mount repeated an attempt after release");
        }

        private static JObject TravelState(RiddenPair pair)
        {
            var turn = pair.Stage.Combat.CurrentTurn;
            var control = pair.Lookup("CombatFor", pair.Horse);
            var partner = Member(pair.Participant, "PartnerContext") as TurnController;
            var allocations = (System.Collections.IDictionary)Member(Member(pair.Participant, "movementState"), "allocations");
            var row = new JObject
            {
                ["frame"] = Time.frameCount, ["paused"] = Game.Instance.IsPaused,
                ["horseSpeed"] = pair.Horse.View.AgentASP.MaxSpeed, ["nominal"] = pair.Horse.CurrentSpeedMps,
                ["moveRestricted"] = pair.Horse.IsMoveActionRestricted(),
                ["partnerStep"] = partner?.EnabledFiveFootStep, ["partnerSingle"] = partner?.EnabledSingleActionMove,
                ["step"] = turn?.EnabledFiveFootStep, ["single"] = turn?.EnabledSingleActionMove,
                ["acted"] = turn?.IsActed(), ["horseMetres"] = partner?.GetRemainingMovementRange(false, true),
                ["horseActed"] = partner?.IsActed(), ["horseCanMove"] = partner?.CanMove,
                ["feedback"] = (string)Member(control, "LastFeedback"),
                ["rejections"] = new JArray(((Array)Member(control, "LastRejectionCodes")).Cast<object>().Select(v => v.ToString())),
                ["canMove"] = turn?.CanMove, ["metres"] = turn?.GetRemainingMovementRange(false, true),
                ["mountMoves"] = pair.Horse.Commands.Raw.OfType<UnitMoveTo>().Count(c => !c.IsFinished),
                ["riderMoves"] = pair.Rider.Commands.Raw.OfType<UnitMoveTo>().Count(c => !c.IsFinished)
            };
            foreach (string key in new[] { "LastPlayerMoveOutcome", "LastGroundMoveResult", "LastGroundMoveDriveCount",
                "HasActiveGroundMovement", "LastPairedMovementObservation" })
                row[key] = Member(control, key)?.ToString();
            object allocation = allocations[pair.Horse];
            if (allocation != null)
            {
                foreach (string key in new[] { "Prepared", "MoveUsed", "StandardUsed" })
                    row[key] = JToken.FromObject(Member(allocation, key));
                foreach (string key in new[] { "TimeMoved", "TimeForced", "TimeStepped", "AutoStopPending" })
                    row[key] = JToken.FromObject(Member(Member(allocation, "Movement"), key));
            }
            return row;
        }

        // Use the same stock click and clear stretch of ground with and without a grip.
        private static void RequestTravel(RiddenPair pair, JObject row)
        {
            var selected = Game.Instance.UI.SelectionManager;
            selected.SelectUnit(pair.Rider.View, true, true, false);
            bool single = selected.SelectedUnits.Count == 1 && selected.SelectedUnits[0] == pair.Rider;
            row["riderSelected"] = single;
            if (!single) throw new InvalidOperationException("Expected only the rider selected for the ground order.");
            var origin = pair.Horse.Position;
            var target = Kingmaker.View.ObstacleAnalyzer.GetNearestNode(origin + pair.Stage.Away * 2f).clampedPosition;
            row["distance"] = Vector3.Distance(origin, target);
            if (Math.Abs(Vector3.Distance(origin, target) - 2f) > 0.1f || Math.Abs(target.y - origin.y) > 0.25f)
                throw new InvalidOperationException("Missing a comparable ground target for the pair.");
            row["input"] = TravelState(pair);
            if (CombatController.IsInTurnBasedCombat() && OnUnit(pair.Horse, pair.Stage.Held) == null && OnUnit(pair.Rider, pair.Stage.Held) == null &&
                !((float)row["input"]["metres"] >= (float)row["distance"] && (float)row["input"]["horseMetres"] >= (float)row["distance"]))
                throw new InvalidOperationException("The ground destination exceeds the observed movement allowance.");
            ClickGroundHandler.MoveSelectedUnitsToPoint(target, false);
            pair.LastWalk = pair.Horse.Commands.Move as UnitMoveTo;
            row["issued"] = TravelState(pair);
        }

        // Use the game's rider selection and stock movement plus KMC's actual charge command.
        // The walk and the charge are judged separately.
        private IEnumerable<object> HeldTravel(RiddenPair pair, string label)
        {
            var main = pair.Rider;
            var horse = pair.Horse;
            var stage = pair.Stage;
            var row = new JObject();
            pair.Facts[label] = row;
            var start = horse.Position;
            var seat = main.Position;
            var selected = Game.Instance.UI.SelectionManager;
            var point = start + Vector3.Cross(Vector3.up, stage.Away) * 8f;
            row["before"] = pair.Observe("before move");
            holdWatch.Label = label;
            JObject purse = Purse(pair);
            string riderGrip = Grip(pair, main), horseGrip = Grip(pair, horse);
            row["purse"] = purse;
            RequestTravel(pair, row);
            yield return GameFrames(25);
            row["settled"] = TravelState(pair);
            row["afterMove"] = pair.Observe("after move");
            row["moveHorse"] = Vector3.Distance(horse.Position, start);
            row["moveRider"] = Vector3.Distance(main.Position, seat);
            // The walk has its own verdict. A final position after two orders could hide it.
            Expect((double)row["moveHorse"] < StillMetres && (double)row["moveRider"] < SeatMetres && pair.Attached, label + ": a ground order moved the held pair");
            row["purseAfterMove"] = Purse(pair);
            Expect(JToken.DeepEquals(purse, row["purseAfterMove"]), label + ": the refused ground order was charged");
            Vector3 beforeCharge = horse.Position, seatBeforeCharge = main.Position;
            var enemy = SpawnHostile(main, point);
            enemy.IsBrainActive = false;
            yield return Until("charge target", () => enemy.IsInState && enemy.View != null, 12);
            var charge = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("d79eaec224a7a832e738eb81baef9d49");
            var fact = charge == null ? null : main.Descriptor.Abilities.GetAbility(charge);
            row["chargeGranted"] = fact != null;
            if (fact != null)
            {
                selected.SelectUnit(main.View, true, false, false);
                var input = Game.Instance.SelectedAbilityHandler;
                row["chargeAvailable"] = fact.Data.IsAvailableForCast;
                row["canTarget"] = fact.Data.CanTarget(new TargetWrapper(enemy));
                input.SetAbility(fact.Data);
                try
                {
                    row["selected"] = input.Ability == fact.Data;
                    if ((bool)row["selected"]) row["click"] = input.OnClick(enemy.View.gameObject, enemy.Position, 0);
                }
                finally { input.DropAbility(); }
                yield return GameFrames(25);
            }
            row["afterCharge"] = pair.Observe("after charge");
            row["purseAfterCharge"] = Purse(pair);
            Expect(JToken.DeepEquals(purse, row["purseAfterCharge"]) && Grip(pair, main) == riderGrip && Grip(pair, horse) == horseGrip,
                label + ": the refused charge was charged, or a grip changed");
            row["horseDisplacement"] = Vector3.Distance(horse.Position, start);
            row["riderDisplacement"] = Vector3.Distance(main.Position, seat);
            row["chargeHorse"] = Vector3.Distance(horse.Position, beforeCharge);
            row["chargeRider"] = Vector3.Distance(main.Position, seatBeforeCharge);
            // Difficult ground alone already refuses this charge. "mounted-held-approach" isolates the hold.
            Expect(fact != null && pair.Attached && (double)row["chargeHorse"] < StillMetres && (double)row["chargeRider"] < SeatMetres, label + ": the charge moved the held pair, or was not granted");
        }

        private void CheckHorsePayment(RiddenPair pair, int index, bool success, bool turns, bool riderSpent = false)
        {
            var actor = pair.Horse;
            var checks = pair.Checks(actor);
            var orders = pair.Orders.Where(r => (string)r["actor"] == actor.UniqueId && (bool)r["escape"]).ToArray();
            var prices = orders.Where(r => (string)r["moment"] == "paid").ToArray();
            Expect(prices.Length > index && checks.Length > index, "missing native escape check or payment " + index);
            if (prices.Length <= index || checks.Length <= index) return;
            var check = checks[index];
            var paid = prices[index];
            var command = orders.Where(r => (int)r["id"] == (int)paid["id"]).ToArray();
            var start = command.FirstOrDefault(r => (string)r["moment"] == "start");
            Expect(start != null && command.Count(r => (string)r["moment"] == "acts") == 1 &&
                command.Count(r => (string)r["moment"] == "paid") == 1 && (bool)check["resolved"] &&
                (bool)check["Success"] == success && !(bool)check["Automatic"] &&
                (int)check["Generation"] == (int)start["mount"]["grip"] && !(bool)start["player"] &&
                (string)start["price"] == "Standard" && (string)start["target"] == actor.UniqueId &&
                (double)paid["mount"]["standardCooldown"] > (double)start["mount"]["standardCooldown"],
                "horse check, grant or standard payment mismatch " + index);
            if (turns && start != null)
                Expect((bool)start["addressable"] && (string)start["partner"] == actor.UniqueId &&
                    (string)start["turn"] == pair.Rider.UniqueId && (string)start["status"] == (riderSpent ? "Acting" : "Preparing") &&
                    (bool)start["rider"]["hasStandard"] == !riderSpent && (bool)paid["rider"]["hasStandard"] == !riderSpent &&
                    (long)start["sequence"] == (long)paid["sequence"] && (long)start["pair"] == (long)paid["pair"],
                    "escape lacked the expected shared activation or changed the rider's budget " + index);
        }
    }
}
