using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.TurnBasedMode;
using Kingmaker.UI.Selection;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.Decals;
using Kingmaker.Visual.FogOfWar;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    // Range increments and Deadeye: matched unarmed and armed orders through the turn's own hover prediction and the native
    // desktop click. The registered ability arms the shot on the actor's own turn. No cooldown is cleared and no attack is
    // forced; only the natural d20 is fixed. With "mode" = "increments" each case is judged by what it says itself (see
    // RangeIncrementProbe.cs); any other mode only records.
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class ReachCase
        {
            internal string Name, Weapon = "Pistol";
            internal double? CenterFeet, EdgeFeet;
            internal bool Armed, LastGrit, InPlace, Blocked, HoverOnly, FreeReload, Ring, Cancel, ExpireInFlight;
            internal int Natural = 10;
            /// <summary>What the order must do: each roll as defense and penalty against the control case, e.g. "touch-2,ordinary-2". Null isn't judged.</summary>
            internal string Rolls, Control, Label;
            internal int Price;
            /// <summary>Feet walked before the first roll.</summary>
            internal double Walk;
            /// <summary>The armed shot can't be paid for. The order is refused, and then given again after Cancel Deadeye when Retry is set.</summary>
            internal bool Refused, Retry;
        }

        private const string ReachCharge = "c78506dd0e14f7c45a599990e4e65038";

        private double reachLaneMeters;
        private readonly ReachCommandWatch reachWatch = new ReachCommandWatch();

        /// <summary>
        /// The start radius the ordered command holds as each of its rolls starts, and right after each of its actions. The
        /// engine raises the second event before its own next range check, so that value was left there by the product.
        /// </summary>
        private sealed class ReachCommandWatch : IUnitCommandActHandler, IGlobalRulebookHandler<RuleAttackRoll>
        {
            private UnitAttack attack;
            internal JArray AtRoll, AfterAct;

            internal void Follow(UnitAttack command)
            {
                attack = command;
                AtRoll = new JArray();
                AfterAct = new JArray();
            }

            internal static double EdgeFeet(UnitAttack command) =>
                Math.Round((command.ApproachRadius - command.Executor.View.Corpulence - command.Target.View.Corpulence) * FeetPerMeter, 3);

            public void OnEventAboutToTrigger(RuleAttackRoll evt)
            {
                if (attack == null || evt.RuleAttackWithWeapon == null || !ReferenceEquals(attack.LastAttackRule, evt.RuleAttackWithWeapon)) return;
                AtRoll.Add(new JObject { ["approachRadiusMeters"] = attack.ApproachRadius, ["reachEdgeFeet"] = EdgeFeet(attack) });
            }

            public void OnEventDidTrigger(RuleAttackRoll evt) { }

            public void HandleUnitCommandDidAct(UnitCommand command)
            {
                if (attack == null || !ReferenceEquals(command, attack)) return;
                AfterAct.Add(new JObject { ["approachRadiusMeters"] = attack.ApproachRadius, ["reachEdgeFeet"] = EdgeFeet(attack),
                    ["attacksLeft"] = attack.AllAttacks.Count - attack.GetAttackIndex() });
            }
        }

        /// <summary>
        /// The attack-range ring the turn itself shows for its unit while the pointer is over open ground. Nothing here draws,
        /// shows or resizes it; the reading waits until the ring's own 0.2 s animation is over.
        /// </summary>
        private IEnumerable<object> ReachRing(UnitEntityData actor, UnitEntityData target, TurnController turn, JObject ring, string key)
        {
            const BindingFlags own = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo range = typeof(CharacterUIDecal).GetField("m_AttackRange", own), shown = typeof(CharacterUIDecal).GetField("m_IsAttackShow", own);
            turn.OnHoverObjectChanged(target.View.gameObject, null);
            Func<CharacterUIDecal[]> decals = () => actor.View.GetComponentsInChildren<CharacterUIDecal>(true).Where(decal => ReferenceEquals(decal.Unit, actor)).ToArray();
            float began = Time.realtimeSinceStartup;
            yield return Until("the range ring", () => Time.realtimeSinceStartup > began + 1f && decals().Any(decal => (bool)shown.GetValue(decal)) ||
                Time.realtimeSinceStartup > began + 6f, 20);
            CharacterUIDecal[] found = decals();
            var row = new JObject { ["decals"] = found.Length, ["armed"] = LiveDeadeye(actor, Blueprint<BlueprintBuff>("buff")).Length };
            ring[key] = row;
            if (found.Length != 1) yield break;
            var decalRing = (GUIDecal)range.GetValue(found[0]);
            Vector3 scale = decalRing.transform.localScale;
            row["shown"] = (bool)shown.GetValue(found[0]) && decalRing.IsShowed && decalRing.gameObject.activeInHierarchy;
            row["scaleX"] = scale.x;
            row["scaleZ"] = scale.z;
            row["worldScaleX"] = decalRing.transform.lossyScale.x;
            row["edgeFeet"] = Math.Round((scale.x / 2f - actor.View.Corpulence) * FeetPerMeter, 3);
        }

        /// <summary>The pointer's own last gate before a turn-based click: it refuses a click whose drawn path is not the order's.</summary>
        private static bool ReachClickRefused(UnitEntityData target, TurnController turn)
        {
            var pointer = Game.Instance.DefaultPointerController;
            FieldInfo[] fields = new[] { "<Mode>k__BackingField", "<PointerOn>k__BackingField", "<WorldPosition>k__BackingField",
                "m_WorldPositionForSimulation", "m_MouseDownHandler", "m_SimulateClickHandler" }
                .Select(name => pointer.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)).ToArray();
            object[] before = fields.Select(field => field.GetValue(pointer)).ToArray();
            try
            {
                fields[0].SetValue(pointer, Enum.ToObject(fields[0].FieldType, 0));
                fields[1].SetValue(pointer, target.View.gameObject);
                fields[2].SetValue(pointer, target.Position);
                fields[3].SetValue(pointer, target.Position);
                pointer.UpdateSelectedClickHandler();
                return turn.IgnoreClick();
            }
            finally { for (int index = 0; index < fields.Length; index++) fields[index].SetValue(pointer, before[index]); }
        }

        private bool ReachLane(out Vector3 target, out Vector3 away)
        {
            Vector3 main = Game.Instance.Player.MainCharacter.Value.Position;
            var units = Game.Instance.State.Units.Where(unit => unit?.View != null).ToArray();
            foreach (float length in new[] { 21f, 15f, 11f })
                foreach (float offset in new[] { 5f, 7f, 9f })
                    for (int sector = 0; sector < 16; sector++)
                    {
                        float angle = sector * Mathf.PI / 8f;
                        Vector3 spot = ObstacleAnalyzer.GetNearestNode(main + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * offset).clampedPosition;
                        if (!ObstacleAnalyzer.IsPointInsideNavMesh(spot) || units.Any(unit => unit.DistanceTo(spot) < 4f)) continue;
                        for (int heading = 0; heading < 24; heading++)
                        {
                            float turn = heading * Mathf.PI / 12f;
                            Vector3 direction = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                            Vector3 end = spot + direction * length, reached = ObstacleAnalyzer.TraceAlongNavmesh(spot, end);
                            if (new Vector2(reached.x - end.x, reached.z - end.z).magnitude > 0.05f ||
                                LineOfSightGeometry.Instance.HasObstacle(reached, spot) || LineOfSightGeometry.Instance.HasObstacle(spot, reached)) continue;
                            // Nobody stands on the firing line or the walk.
                            if (Enumerable.Range(0, 12).Any(step => units.Any(unit => unit.DistanceTo(Vector3.Lerp(spot, reached, step / 11f)) < 2f))) continue;
                            target = spot;
                            away = direction;
                            reachLaneMeters = length;
                            return true;
                        }
                    }
            target = away = Vector3.zero;
            return false;
        }

        /// <summary>
        /// The fixture room has no scenery on a lane this long, so one temporary segment is added to the engine's own sight
        /// geometry (the same call a map's sight blocker uses) and removed right after the measured turn.
        /// </summary>
        private sealed class ReachScreen : IDisposable
        {
            private readonly FogOfWarBlocker owner;

            internal ReachScreen(Vector3 middle, Vector3 along)
            {
                var holder = new GameObject("KmgLoaderCompat_ReachScreen");
                holder.SetActive(false);
                owner = holder.AddComponent<FogOfWarBlocker>();
                owner.HeightMinMax = new Vector2(middle.y - 10f, middle.y + 10f);
                Vector3 side = Vector3.Cross(along, Vector3.up).normalized * 2f;
                LineOfSightGeometry.Instance.AddPointsList(new[] { new Vector2(middle.x - side.x, middle.z - side.z),
                    new Vector2(middle.x + side.x, middle.z + side.z) }, false, owner);
            }

            public void Dispose()
            {
                LineOfSightGeometry.Instance.RemoveBlocker(owner);
                UnityEngine.Object.DestroyImmediate(owner.gameObject);
            }
        }

        /// <summary>Within one turn the game clock stands still, so a settling wait uses real time.</summary>
        private object ReachRealSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            return Until("a short settling wait", () => Time.realtimeSinceStartup >= end, seconds + 20d);
        }

        private static JObject ReachStates(TurnController turn)
        {
            JObject row = States(turn);
            row["approachRadiusMeters"] = turn.ActionsStates.ApproachRadius;
            row["outOfRange"] = turn.ActionsStates.IsOutOfRange;
            row["overused"] = turn.ActionsStates.Overused;
            row["predictsMovement"] = turn.ActionsStates.IsMove();
            row["predictsAttack"] = turn.ActionsStates.IsAttack();
            row["standardMovement"] = turn.ActionsStates.Standard.MovementActivityStatePredicted?.ToString();
            row["standardAttack"] = turn.ActionsStates.Standard.AttackActivityStatePredicted?.ToString();
            row["moveMovement"] = turn.ActionsStates.Move.MovementActivityStatePredicted?.ToString();
            row["moveAttack"] = turn.ActionsStates.Move.AttackActivityStatePredicted?.ToString();
            return row;
        }

        private static double ReachFeet(Vector3 a, Vector3 b) => Math.Round(new Vector2(a.x - b.x, a.z - b.z).magnitude * FeetPerMeter, 3);

        private static JObject ReachPath(UnitEntityData actor)
        {
            var path = PathVisualizer.Instance.CurrentPathForUnit(actor.View);
            var points = path?.vectorPath;
            double feet = 0d;
            for (int index = 1; points != null && index < points.Count; index++) feet += ReachFeet(points[index - 1], points[index]);
            return new JObject { ["present"] = points != null, ["points"] = points == null ? 0 : points.Count, ["feet"] = Math.Round(feet, 2) };
        }

        /// <summary>
        /// Equips between turns. WeaponSlot.CanRemoveItem refuses, silently, while another unit's turn runs, which would leave
        /// the previous case's off-hand weapon in place; the engine's own IgnoreLock lifts that for this fixture setup.
        /// </summary>
        private ItemEntityWeapon ReachWeapon(UnitEntityData actor, string kind)
        {
            Kingmaker.Items.Slots.ItemSlot.IgnoreLock.Retain();
            try { return ReachEquip(actor, kind); }
            finally { Kingmaker.Items.Slots.ItemSlot.IgnoreLock.Release(); }
        }

        private ItemEntityWeapon ReachEquip(UnitEntityData actor, string kind)
        {
            bool twoBarrels = kind.StartsWith("DoubleBarreled", StringComparison.Ordinal);
            ItemEntityWeapon main = Equip(actor, twoBarrels ? DoubleGun(kind) : kind == "Crossbow" ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid)
                : Firearm(kind == "Dual" || kind == "PistolAndSword" ? "Pistol" : kind));
            if (kind == "Dual") actor.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(Firearm("Pistol")));
            if (kind == "PistolAndSword") actor.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>()
                .Where(item => item.IsMelee && !item.IsTwoHanded && !item.IsNatural && !item.IsUnarmed && item.Category == WeaponCategory.Shortsword)
                .OrderBy(item => item.AssetGuid, StringComparer.Ordinal).First()));
            if (twoBarrels) SetState(main, TwoRounds("ball", "ball", 1));
            else if (kind != "Crossbow") SetRounds(main, true);
            if (kind == "Dual") SetRounds(actor.Body.SecondaryHand.MaybeWeapon, true);
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            return main;
        }

        private static JToken ReachRounds(ItemEntityWeapon item)
        {
            if (item == null) return null;
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            var arguments = new object[] { item, null, null };
            MethodInfo read = service.GetType().GetMethods(Any).Single(method => method.Name == "TryGetExisting" && method.GetParameters().Length == 3);
            if (!(bool)read.Invoke(service, arguments)) return "unread";
            object repository = Member(Member(arguments[1], "Repository"), "State");
            return (bool)Member(repository, "IsEmpty") ? "empty" : "loaded";
        }

        private JArray ReachBonuses(Kingmaker.RuleSystem.Rules.RuleAttackRoll roll)
        {
            return new JArray((roll.AttackBonusRule?.BonusSources ?? new List<Kingmaker.RuleSystem.Rules.BonusSource>())
                .Select(source => new JObject { ["bonus"] = source.Bonus, ["source"] = source.Source == null ? null : source.Source.Name,
                    ["blueprint"] = source.Source?.Blueprint?.name }));
        }

        /// <summary>One order: arm on the turn, hover, click, and everything up to the end of the command.</summary>
        private IEnumerable<object> ReachOrder(ReachCase test, UnitEntityData actor, UnitEntityData target, TurnController turn, JObject row)
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff armed = Blueprint<BlueprintBuff>("buff");
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            double meters = actor.DistanceTo(target);
            row["range"] = ShotGeometry.Measure(actor, target, meters);
            row["centerMetersUnrounded"] = meters;
            row["lineOfSightBlocked"] = LineOfSightGeometry.Instance.HasObstacle(actor.Position + LineOfSightGeometry.EyeShift,
                target.Position + LineOfSightGeometry.EyeShift);
            row["armedBeforeTurnOrders"] = LiveDeadeye(actor, armed).Length;
            if (turn != null) row["statesBefore"] = States(turn);
            var ring = new JObject();
            if (test.Ring)
            {
                row["ring"] = ring;
                foreach (object wait in ReachRing(actor, target, turn, ring, "unarmed")) yield return wait;
            }
            if (test.Armed)
            {
                actor.Descriptor.Resources.Restore(grit, 100);
                if (test.LastGrit) actor.Descriptor.Resources.Spend(grit, Grit(actor) - 1);
                var arming = new JObject { ["gritBefore"] = Grit(actor) };
                row["arming"] = arming;
                var data = new AbilityData(actor.Descriptor.Abilities.GetAbility(ability));
                arming["available"] = data.IsAvailable;
                arming["type"] = data.ActionType.ToString();
                var command = new UnitUseAbility(data, new TargetWrapper(actor));
                actor.Commands.Run(command);
                yield return Finished(command);
                arming.Merge(Used(command));
                arming["gritAfter"] = Grit(actor);
                arming["buff"] = SnapshotDeadeye(actor, armed);
                if (turn != null) arming["statesAfter"] = States(turn);
            }
            if (test.Ring) foreach (object wait in ReachRing(actor, target, turn, ring, "armed")) yield return wait;
            if (test.ExpireInFlight)
            {
                // The armed state runs out by the game's own clock; the order is given in its last second.
                yield return Until("the last second of the armed state", () => LiveDeadeye(actor, armed).All(live => live.TimeLeft.TotalSeconds < 0.5d), 40);
                row["armedSecondsLeftAtOrder"] = LiveDeadeye(actor, armed).Select(live => (double?)live.TimeLeft.TotalSeconds).FirstOrDefault();
            }
            int gritBefore = Grit(actor);
            var buff = LiveDeadeye(actor, armed).FirstOrDefault();
            row["armedBeforeOrder"] = buff != null;
            Vector3 start = actor.Position;
            if (turn != null)
            {
                row["hover"] = R6NativeHoverPrediction(actor, target, turn);
                row["hover"]["states"] = ReachStates(turn);
                row["hover"]["path"] = ReachPath(actor);
                row["hover"]["cursorAttackCount"] = UnitAttack.EstimateFullAttacks(actor);
                row["hover"]["gritAndBuffUnchanged"] = Grit(actor) == gritBefore && ReferenceEquals(LiveDeadeye(actor, armed).FirstOrDefault(), buff);
            }
            row["label"] = ShotLabel(actor, target);
            if (test.HoverOnly) yield break;
            if (test.Retry)
            {
                foreach (object wait in RefusedThenCancelled(actor, target, turn, armed, row)) yield return wait;
                buff = LiveDeadeye(actor, armed).FirstOrDefault();
            }
            row["roundsBefore"] = new JArray(ReachRounds(actor.Body.PrimaryHand.MaybeWeapon), ReachRounds(actor.Body.SecondaryHand.MaybeWeapon));
            Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
            if (turn != null) row["nativeClickRefused"] = ReachClickRefused(target, turn);
            int rolls = observer.Shots.Count;
            if (test.Weapon != "Crossbow") QueueNatural(test.Natural);
            row["clickHandled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
            UnitAttack attack = actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitAttack>().FirstOrDefault(c => c != null && !c.IsFinished);
            row["attackOrdered"] = attack != null;
            if (attack != null)
            {
                row["orderApproachRadiusMeters"] = attack.ApproachRadius;
                row["orderReachEdgeFeet"] = Math.Round((attack.ApproachRadius - actor.View.Corpulence - target.View.Corpulence) * FeetPerMeter, 3);
                row["orderShouldApproach"] = attack.ShouldUnitApproach;
                reachWatch.Follow(attack);
                float began = Time.realtimeSinceStartup;
                float limit = test.ExpireInFlight ? 30f : 14f;
                if (test.Cancel)
                {
                    yield return Until("the approach to begin", () => ReachFeet(start, actor.Position) > 1d || attack.IsFinished || Time.realtimeSinceStartup > began + 10f, 30);
                    row["cancel"] = new JObject { ["movedFeet"] = ReachFeet(start, actor.Position), ["started"] = attack.IsStarted, ["finished"] = attack.IsFinished };
                    // The player's own stop order.
                    Game.Instance.UI.SelectionManager.Stop();
                    limit = 3f;
                    began = Time.realtimeSinceStartup;
                }
                var course = new JArray();
                if (test.ExpireInFlight) row["course"] = course;
                double? reachSeen = null;
                bool? armedSeen = null;
                bool real = turn == null;
                int seen = rolls;
                float last = began;
                // Follow-up attacks start within the turn-based delay of the previous one, so four quiet seconds end the order.
                yield return Until("reach order " + test.Name, () =>
                {
                    double reach = ReachCommandWatch.EdgeFeet(attack);
                    bool live = LiveDeadeye(actor, armed).Length > 0;
                    if (test.ExpireInFlight && (reach != reachSeen || live != armedSeen))
                    {
                        reachSeen = reach;
                        armedSeen = live;
                        course.Add(new JObject { ["reachEdgeFeet"] = reach, ["armed"] = live, ["started"] = attack.IsStarted, ["rolls"] = observer.Shots.Count - rolls,
                            ["movedFeet"] = ReachFeet(start, actor.Position), ["seconds"] = Math.Round(Time.realtimeSinceStartup - began, 2) });
                    }
                    if (observer.Shots.Count != seen) { seen = observer.Shots.Count; last = Time.realtimeSinceStartup; }
                    return attack.IsFinished || Time.realtimeSinceStartup > began + limit ||
                        seen > rolls && (real || Time.realtimeSinceStartup > last + 4f);
                }, 40);
                row["commandFinishedByItself"] = attack.IsFinished;
                row["commandResult"] = attack.Result.ToString();
                row["radiusAtRoll"] = reachWatch.AtRoll;
                row["radiusAfterAct"] = reachWatch.AfterAct;
                row["isFullAttack"] = attack.IsFullAttack;
                row["plannedAttacks"] = attack.AllAttacks.Count;
                row["plannedWeapons"] = new JArray(attack.AllAttacks.Select(planned => planned.Hand?.MaybeWeapon?.Blueprint.name));
                if (!attack.IsFinished && !real) attack.Interrupt();
            }
            CancelNatural();
            yield return ReachRealSeconds(0.3f);
            var shots = observer.Shots.Skip(rolls).ToArray();
            row["rolls"] = new JArray(shots.Select(shot =>
            {
                JObject copy = (JObject)shot.Value.DeepClone();
                copy["rollIsTheCommandsOwn"] = attack != null && shot.Key.RuleAttackWithWeapon != null &&
                    (shots.Length > 1 || ReferenceEquals(attack.LastAttackRule, shot.Key.RuleAttackWithWeapon));
                copy["bonusSources"] = ReachBonuses(shot.Key);
                return copy;
            }));
            if (shots.Length > 0)
            {
                JToken at = shots[0].Value["rangeGeometry"]["shooterPositionMeters"];
                row["movedFeetBeforeFirstRoll"] = ReachFeet(start, new Vector3((float)at[0], 0f, (float)at[2]));
            }
            row["movedFeetTotal"] = ReachFeet(start, actor.Position);
            row["armedAfterOrder"] = LiveDeadeye(actor, armed).Length;
            row["sameArmedState"] = buff != null && ReferenceEquals(LiveDeadeye(actor, armed).FirstOrDefault(), buff);
            row["gritDuringOrder"] = Grit(actor) - gritBefore;
            row["roundsAfter"] = new JArray(ReachRounds(actor.Body.PrimaryHand.MaybeWeapon), ReachRounds(actor.Body.SecondaryHand.MaybeWeapon));
            if (turn != null && Game.Instance.TurnBasedCombatController.CurrentTurn == turn) row["statesAfter"] = States(turn);
            if (test.Ring) foreach (object wait in ReachRing(actor, target, turn, ring, "afterShot")) yield return wait;
        }

        private IEnumerable<object> ReachCharges(UnitEntityData actor, UnitEntityData target, bool arm, JObject row)
        {
            BlueprintBuff armed = Blueprint<BlueprintBuff>("buff");
            var charge = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(ReachCharge);
            row["chargeFound"] = charge != null;
            if (charge == null) yield break;
            if (arm)
            {
                actor.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                var use = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>("ability"))), new TargetWrapper(actor));
                actor.Commands.Run(use);
                yield return Finished(use);
            }
            row["armedBeforeOrder"] = LiveDeadeye(actor, armed).Length;
            var fact = actor.Descriptor.Abilities.GetAbility(charge) ?? (Kingmaker.UnitLogic.Abilities.Ability)actor.Descriptor.AddFact(charge);
            var data = new AbilityData(fact);
            row["canTarget"] = data.CanTarget(new TargetWrapper(target));
            row["range"] = ShotGeometry.Measure(actor, target, actor.DistanceTo(target));
            Vector3 start = actor.Position;
            int rolls = observer.Shots.Count;
            QueueNatural(10);
            var command = new UnitUseAbility(data, new TargetWrapper(target));
            actor.Commands.Run(command);
            float began = Time.realtimeSinceStartup;
            yield return Until("the charge", () => observer.Shots.Count > rolls || Time.realtimeSinceStartup > began + 12f, 40);
            CancelNatural();
            yield return ReachRealSeconds(0.3f);
            row["commandResult"] = command.Result.ToString();
            row["movedFeet"] = ReachFeet(start, actor.Position);
            row["rolls"] = new JArray(observer.Shots.Skip(rolls).Select(shot =>
            {
                JObject copy = (JObject)shot.Value.DeepClone();
                copy["bonusSources"] = ReachBonuses(shot.Key);
                return copy;
            }));
            row["armedAfterOrder"] = LiveDeadeye(actor, armed).Length;
        }

        /// <summary>The start radius the native command computes for each held weapon while the same armed state is live.</summary>
        private JObject ReachTable(UnitEntityData actor, UnitEntityData target)
        {
            var table = new JObject();
            foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss", "Crossbow", "EmptyPistol", "WreckedPistol", "Dual" })
            {
                ItemEntityWeapon weapon = ReachWeapon(actor, kind == "EmptyPistol" || kind == "WreckedPistol" ? "Pistol" : kind);
                if (kind == "EmptyPistol") SetRounds(weapon, false);
                if (kind == "WreckedPistol") SetReachCondition(weapon, "Wrecked");
                var attack = new UnitAttack(target);
                attack.Init(actor);
                table[kind] = Math.Round((attack.ApproachRadius - actor.View.Corpulence - target.View.Corpulence) * FeetPerMeter, 3);
            }
            return table;
        }

        private static void SetReachCondition(ItemEntityWeapon weapon, string condition)
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object value = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), condition);
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            object state = stateType.GetConstructors(Any).Single(constructor => constructor.GetParameters().Length == 4).Invoke(new[] { schema, 0, null, value });
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            service.GetType().GetMethods(Any).Single(method => method.Name == "Set" && method.GetParameters().Length == 2)
                .Invoke(service, new[] { (object)weapon, state });
        }

        private IEnumerator<object> DeadeyeArmedRange()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue, judged = Id("mode") == "increments";
            BlueprintBuff armed = Blueprint<BlueprintBuff>("buff");
            Watch(armed);
            observer.ArmedState = armed;
            game.IsPaused = true;
            var silenced = SilenceOthers();
            if (!ReachLane(out Vector3 spot, out Vector3 away)) throw new InvalidOperationException("The fixture has no clear firing lane.");
            Record["mode"] = Id("mode");
            Record["laneMeters"] = reachLaneMeters;
            UnitEntityData actor = Gunslinger("ReachGunslinger", spot + away * 10f, 1, 20), target = SpawnHostile(actor, spot);
            UnitEntityData main = game.Player.MainCharacter.Value;
            actor.IsBrainActive = target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.Dexterity.BaseValue = 10;
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            target.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, ModifierDescriptor.NaturalArmor);
            observer.Shooters.Add(actor);
            ReachWeapon(actor, "Pistol");
            Record["fixture"] = new JObject
            {
                ["weapon"] = Firearm("Pistol").AssetGuid, ["cartridge"] = "one prepared lead ball per loaded pistol; automatic reload off",
                ["targetOrdinaryAc"] = target.Stats.AC.ModifiedValue, ["targetTouchAc"] = target.Stats.AC.Touch,
                ["baseAttackBonus"] = actor.Stats.BaseAttackBonus.ModifiedValue, ["routes"] = "registered Deadeye ability, native hover prediction, native click"
            };
            var rows = new JObject();
            Record["cases"] = rows;
            List<ReachCase> cases = IncrementOrders();
            var ammunition = new AmmunitionScope();
            float radii = actor.View.Corpulence + target.View.Corpulence;
            IDisposable watching = null;
            // Wrapped around both phases, so an early exit from either one restores the fixture.
            try
            {
            watching = EventBus.Subscribe(reachWatch);
            try
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                Fight(actor, target);
                actor.Memory.Add(target).Visible = true;
                target.Memory.Add(actor).Visible = true;
                main.JoinCombat();
                if (!target.Memory.Contains(main)) target.Memory.Add(main);
                game.Player.UpdateIsInCombat();
                yield return GameSeconds(0.3);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                TurnController previous = null;
                foreach (ReachCase test in cases)
                {
                    var row = new JObject();
                    rows[test.Name] = row;
                    double center = test.CenterFeet ?? (test.EdgeFeet ?? 0d) + radii * FeetPerMeter;
                    if (!test.InPlace && center / FeetPerMeter > reachLaneMeters)
                    {
                        findings.Add(test.Name + ": the fixture lane is too short");
                        continue;
                    }
                    if (previous != null && controller.CurrentTurn == previous)
                    {
                        previous.OnHoverObjectChanged(target.View.gameObject, null);
                        previous.ForceToEnd(true);
                        yield return Until("the previous turn to end", () => controller.CurrentTurn != previous, 15);
                    }
                    // Placement and equipment change between turns, never inside the measured one.
                    actor.Commands.InterruptAll(true);
                    if (!test.InPlace)
                    {
                        Vector3 place = spot + away * (float)(center / FeetPerMeter);
                        actor.Translocate(ObstacleAnalyzer.GetNearestNode(place).clampedPosition, null);
                        ReachWeapon(actor, test.Weapon);
                        row["offHandAfterEquip"] = actor.Body.SecondaryHand.MaybeItem?.Blueprint.name;
                    }
                    else foreach (ItemEntityWeapon item in new[] { actor.Body.PrimaryHand.MaybeWeapon }) SetRounds(item, true);
                    if (test.FreeReload && actor.AutoUseAbility == null)
                    {
                        actor.Stats.BaseAttackBonus.BaseValue = 6;
                        AddFeat(actor, RapidReloadPistolChoice);
                        PaperMode(actor, true);
                        AutoUseReload(actor);
                    }
                    if (test.FreeReload) ammunition.Exactly(0, 0, 6);
                    target.Descriptor.Damage = 0;
                    foreach (object wait in WaitWitnessTurn(actor, controller, row, "turnsBefore", previous)) yield return wait;
                    if (!WitnessTurnReady(actor, controller) || controller.CurrentTurn == previous)
                    {
                        findings.Add(test.Name + ": the actor never got a usable turn");
                        yield break;
                    }
                    previous = controller.CurrentTurn;
                    row["offHandOnTurn"] = actor.Body.SecondaryHand.MaybeItem?.Blueprint.name;
                    // Only the two cases that ask for an off-hand weapon may be measured with one.
                    bool wantsOffHand = test.Weapon == "Dual" || test.Weapon == "PistolAndSword";
                    if (!wantsOffHand && actor.Body.SecondaryHand.HasItem) row["offHandRemovedOnTurn"] = actor.Body.SecondaryHand.RemoveItem();
                    if (wantsOffHand != actor.Body.SecondaryHand.HasItem) findings.Add(test.Name + ": the off hand does not hold what the case asks for");
                    row["mainHandOnTurn"] = actor.Body.PrimaryHand.MaybeItem?.Blueprint.name;
                    ReachScreen screen = test.Blocked ? new ReachScreen(Vector3.Lerp(actor.Position, target.Position, 0.35f), away) : null;
                    try { foreach (object wait in ReachOrder(test, actor, target, previous, row)) yield return wait; }
                    finally { if (screen != null) screen.Dispose(); }
                    if (test.Blocked) row["sightRestored"] = !LineOfSightGeometry.Instance.HasObstacle(spot + away * 9f + LineOfSightGeometry.EyeShift,
                        spot + LineOfSightGeometry.EyeShift);
                }

                // The game's own charge with the armed pistol as the first weapon must still run to its ordinary range and attack.
                actor.AutoUseAbility = null;
                foreach (bool chargeArmed in new[] { false, true })
                {
                    if (controller.CurrentTurn == previous) previous.ForceToEnd(true);
                    actor.Commands.InterruptAll(true);
                    actor.Translocate(ObstacleAnalyzer.GetNearestNode(spot + away * (float)(35d / FeetPerMeter + radii)).clampedPosition, null);
                    ReachWeapon(actor, "PistolAndSword");
                    var row = new JObject();
                    rows[chargeArmed ? "charge-armed-35-edge" : "charge-off-35-edge"] = row;
                    foreach (object wait in WaitWitnessTurn(actor, controller, row, "turnsBefore", previous)) yield return wait;
                    if (!WitnessTurnReady(actor, controller) || controller.CurrentTurn == previous) { findings.Add("charge: no usable turn"); break; }
                    previous = controller.CurrentTurn;
                    foreach (object wait in ReachCharges(actor, target, chargeArmed, row)) yield return wait;
                }

                // One armed state, every held weapon: which start radius would the native command use?
                if (controller.CurrentTurn == previous) previous.ForceToEnd(true);
                actor.Translocate(ObstacleAnalyzer.GetNearestNode(spot + away * 9f).clampedPosition, null);
                ReachWeapon(actor, "Pistol");
                var radiusRow = new JObject();
                Record["startReachEdgeFeet"] = radiusRow;
                foreach (object wait in WaitWitnessTurn(actor, controller, radiusRow, "turnsBefore", previous)) yield return wait;
                previous = controller.CurrentTurn;
                radiusRow["off"] = ReachTable(actor, target);
                ReachWeapon(actor, "Pistol");
                actor.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                var use = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>("ability"))), new TargetWrapper(actor));
                actor.Commands.Run(use);
                yield return Finished(use);
                radiusRow["armedLive"] = LiveDeadeye(actor, armed).Length;
                radiusRow["armed"] = ReachTable(actor, target);
                radiusRow["armedStillLive"] = LiveDeadeye(actor, armed).Length;
                yield return ReachRealSeconds(0.1f);
            }
            finally
            {
                CancelNatural();
                ammunition.Dispose();
                actor.AutoUseAbility = null;
                actor.CombatState.LeaveCombat();
                target.CombatState.LeaveCombat();
                main.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
            }

            try
            {
                // Real time: the same click from the same distance, then an unarmed second order.
                yield return Until("the armed state to expire", () => LiveDeadeye(actor, armed).Length == 0, 60);
                foreach (ReachCase test in IncrementRealTimeOrders())
                {
                    var row = new JObject();
                    rows[test.Name] = row;
                    actor.Commands.InterruptAll(true);
                    actor.Translocate(ObstacleAnalyzer.GetNearestNode(spot + away * (float)(test.EdgeFeet.Value / FeetPerMeter + radii)).clampedPosition, null);
                    ReachWeapon(actor, test.Weapon);
                    Fight(actor, target);
                    game.Player.UpdateIsInCombat();
                    yield return Until("real-time cooldowns", () => actor.CombatState.Cooldown.StandardAction <= 0f && actor.CombatState.Cooldown.MoveAction <= 0f, 40);
                    foreach (object wait in ReachOrder(test, actor, target, null, row)) yield return wait;
                    actor.Commands.InterruptAll(true);
                }

                // While this shooter's armed state is live: another gunslinger's pistol, and this shooter's scatter cone.
                var scopeRow = new JObject();
                Record["scope"] = scopeRow;
                UnitEntityData second = Gunslinger("ReachSecond", spot + away * 10.5f, 1, 20);
                BlueprintAbility cone = Blueprint<BlueprintAbility>("scatter");
                Action<string> scope = key =>
                {
                    ReachWeapon(second, "Pistol");
                    var attack = new UnitAttack(target);
                    attack.Init(second);
                    ReachWeapon(actor, "Blunderbuss");
                    var fact = actor.Descriptor.Abilities.GetAbility(cone) ?? (Kingmaker.UnitLogic.Abilities.Ability)actor.Descriptor.AddFact(cone);
                    var data = new AbilityData(fact);
                    scopeRow[key] = new JObject { ["armed"] = LiveDeadeye(actor, armed).Length, ["secondArmed"] = LiveDeadeye(second, armed).Length,
                        ["secondWielderEdgeFeet"] = Math.Round((attack.ApproachRadius - second.View.Corpulence - target.View.Corpulence) * FeetPerMeter, 3),
                        ["coneBlueprintFeet"] = cone.CustomRange.Value,
                        ["coneApproachMeters"] = Math.Round(data.GetApproachDistance(target), 4), ["coneVisualMeters"] = Math.Round(data.GetVisualDistance(), 4) };
                };
                scope("off");
                ReachWeapon(actor, "Pistol");
                actor.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                var arm = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>("ability"))), new TargetWrapper(actor));
                actor.Commands.Run(arm);
                yield return Finished(arm);
                scope("on");
            }
            finally
            {
                CancelNatural();
                actor.CombatState.LeaveCombat();
                target.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
            }
            }
            finally
            {
                watching?.Dispose();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                Restore(silenced);
                Record["turnBasedRestored"] = !CombatController.IsInTurnBasedCombat() && SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue == wasEnabled;
            }
            if (judged) JudgeIncrements(rows, (JObject)Record["startReachEdgeFeet"]);
            ReleaseWitness(actor, target);
        }
    }
}
