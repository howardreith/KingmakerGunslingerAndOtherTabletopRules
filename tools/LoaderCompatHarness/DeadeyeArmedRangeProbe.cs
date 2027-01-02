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
    // Armed Deadeye reach: matched unarmed and armed orders through the turn's own hover prediction and the native desktop
    // click. The registered ability arms the shot on the actor's own turn. No cooldown is cleared and no attack is forced;
    // only the natural d20 is fixed. With "mode" = "baseline" the same cases are recorded without the repaired expectations.
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class ReachCase
        {
            internal string Name, Weapon = "Pistol";
            internal double? CenterFeet, EdgeFeet;
            internal bool Armed, LastGrit, InPlace, Blocked, HoverOnly, FreeReload, Ring, Cancel, ExpireInFlight;
            internal int Natural = 10;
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
                try
                {
                    LineOfSightGeometry.Instance.AddPointsList(new[] { new Vector2(middle.x - side.x, middle.z - side.z),
                        new Vector2(middle.x + side.x, middle.z + side.z) }, false, owner);
                }
                catch { Dispose(); throw; }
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
            ItemEntityWeapon main = Equip(actor, kind == "Crossbow" ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid)
                : Firearm(kind == "Dual" || kind == "PistolAndSword" ? "Pistol" : kind));
            if (kind == "Dual") actor.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(Firearm("Pistol")));
            if (kind == "PistolAndSword") actor.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>()
                .Where(item => item.IsMelee && !item.IsTwoHanded && !item.IsNatural && !item.IsUnarmed && item.Category == WeaponCategory.Shortsword)
                .OrderBy(item => item.AssetGuid, StringComparer.Ordinal).First()));
            if (kind != "Crossbow") SetRounds(main, true);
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
                yield return Until("the last second of the armed state", () => LiveDeadeye(actor, armed).All(live => live.TimeLeft.TotalSeconds < 0.9d), 40);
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
            if (test.HoverOnly) yield break;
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
            if (test.Cancel) row["sameArmedState"] = buff != null && ReferenceEquals(LiveDeadeye(actor, armed).FirstOrDefault(), buff);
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
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            // Read before anything changes: a setup that fails half way must still give every unit its brain back.
            List<UnitEntityData> thinking = game.State.Units.Where(unit => unit != null && unit.IsBrainActive).ToList();
            // Each is given back on its own: one that fails is reported and keeps none of the others from being given back.
            using (tentacles.Hold("brains", () =>
            {
                // The cleanup control: this release forgets one creature and says nothing. Only the comparison afterwards can see it.
                if (InjectedFault == "kept")
                {
                    UnitEntityData forgotten = thinking.First(unit => unit.IsPlayerFaction);
                    thinking.Remove(forgotten);
                    Record["forgotten"] = forgotten.UniqueId;
                }
                Restore(thinking);
            }))
            using (tentacles.Hold("turn-based mode", () =>
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                Record["turnBasedRestored"] = !CombatController.IsInTurnBasedCombat() && SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue == wasEnabled;
                // The cleanup control: this release reports a failure while the brains are still waiting for theirs.
                if (ReleaseMustFail) throw new InvalidOperationException("made to fail by the test");
            }))
                foreach (object wait in ArmedRangeCases(game, controller)) yield return wait;
        }

        private static void EndReachFight(params UnitEntityData[] fighters)
        {
            foreach (UnitEntityData unit in fighters) unit.CombatState.LeaveCombat();
            Game.Instance.Player.UpdateIsInCombat();
        }

        private IEnumerable<object> ArmedRangeCases(Game game, CombatController controller)
        {
            bool repaired = Id("mode") == "repaired";
            BlueprintBuff armed = Blueprint<BlueprintBuff>("buff");
            Watch(armed);
            observer.ArmedState = armed;
            game.IsPaused = true;
            SilenceOthers();
            if (!ReachLane(out Vector3 spot, out Vector3 away)) throw new InvalidOperationException("The fixture has no clear firing lane.");
            Record["mode"] = Id("mode");
            Record["laneMeters"] = reachLaneMeters;
            UnitEntityData actor = Gunslinger("ReachGunslinger", spot + away * 10f, 1, 20), target = SpawnHostile(actor, spot);
            if (FaultHere("setup")) throw new InvalidOperationException("injected setup failure");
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
            var cases = new List<ReachCase>
            {
                new ReachCase { Name = "off-23-center", CenterFeet = 23d },
                new ReachCase { Name = "armed-23-center", CenterFeet = 23d, Armed = true },
                new ReachCase { Name = "off-23-edge", EdgeFeet = 23d },
                new ReachCase { Name = "armed-23-edge", EdgeFeet = 23d, Armed = true },
                new ReachCase { Name = "off-30-edge", EdgeFeet = 30d },
                new ReachCase { Name = "armed-30-edge-last-grit", EdgeFeet = 30d, Armed = true, LastGrit = true },
                new ReachCase { Name = "second-order-from-30", InPlace = true },
                new ReachCase { Name = "armed-15-edge", EdgeFeet = 15d, Armed = true },
                new ReachCase { Name = "armed-39.9-edge-miss", EdgeFeet = 39.9d, Armed = true, Natural = 3 },
                new ReachCase { Name = "armed-45-edge", EdgeFeet = 45d, Armed = true },
                new ReachCase { Name = "armed-30-hover-only", EdgeFeet = 30d, Armed = true, HoverOnly = true },
                new ReachCase { Name = "after-expiry-30", InPlace = true },
                new ReachCase { Name = "musket-armed-60-edge", Weapon = "Musket", EdgeFeet = 60d, Armed = true },
                new ReachCase { Name = "dual-armed-30-edge", Weapon = "Dual", EdgeFeet = 30d, Armed = true },
                new ReachCase { Name = "dual-armed-15-edge", Weapon = "Dual", EdgeFeet = 15d, Armed = true },
                new ReachCase { Name = "dual-armed-18-edge", Weapon = "Dual", EdgeFeet = 18d, Armed = true },
                new ReachCase { Name = "pistol-and-sword-armed-30-edge", Weapon = "PistolAndSword", EdgeFeet = 30d, Armed = true }
            };
            cases.Add(new ReachCase { Name = "blunderbuss-armed-18-edge", Weapon = "Blunderbuss", EdgeFeet = 18d, Armed = true });
            cases.Add(new ReachCase { Name = "ring-armed-30-edge", EdgeFeet = 30d, Armed = true, Ring = true });
            cases.Add(new ReachCase { Name = "armed-50-cancelled", EdgeFeet = 50d, Armed = true, Cancel = true });
            cases.Add(new ReachCase { Name = "armed-blocked-sight", EdgeFeet = 30d, Blocked = true, Armed = true });
            // Last: these need a second iterative attack and a legal free reload between shots.
            cases.Add(new ReachCase { Name = "iterative-armed-30-edge", EdgeFeet = 30d, Armed = true, FreeReload = true });
            cases.Add(new ReachCase { Name = "iterative-armed-15-edge", EdgeFeet = 15d, Armed = true, FreeReload = true });
            // The unarmed rows are recorded without an expectation: they show what a click did before the armed reach existed.
            cases.Add(new ReachCase { Name = "iterative-off-23-edge", EdgeFeet = 23d, FreeReload = true });
            cases.Add(new ReachCase { Name = "iterative-armed-23-edge", EdgeFeet = 23d, Armed = true, FreeReload = true });
            cases.Add(new ReachCase { Name = "iterative-off-27-edge", EdgeFeet = 27d, FreeReload = true });
            cases.Add(new ReachCase { Name = "iterative-off-29-edge", EdgeFeet = 29d, FreeReload = true });
            if (InjectedFault != null) cases.RemoveAll(test => test.Name != CleanupCase);
            var ammunition = new AmmunitionScope();
            float radii = actor.View.Corpulence + target.View.Corpulence;
            using (tentacles.Hold("shot reader", () => EventBus.Unsubscribe(reachWatch)))
            {
            EventBus.Subscribe(reachWatch);
            using (tentacles.Hold("turn-based mode of the cases", () =>
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
            }))
            using (tentacles.Hold("fight", () => EndReachFight(actor, target, main)))
            using (tentacles.Hold("automatic reload", () => actor.AutoUseAbility = null))
            using (tentacles.Hold("ammunition", ammunition.Dispose))
            using (tentacles.Hold("forced natural roll of the cases", CancelNatural))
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
                    // An injected fault needs the wall and the fight, not the actor's turn.
                    if (!FaultOnly) foreach (object wait in WaitWitnessTurn(actor, controller, row, "turnsBefore", previous)) yield return wait;
                    if (!FaultOnly && (!WitnessTurnReady(actor, controller) || controller.CurrentTurn == previous))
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
                    ReachScreen screen = null;
                    using (tentacles.Hold("sight wall", () => { if (screen != null) screen.Dispose(); }))
                    {
                        if (test.Blocked) screen = new ReachScreen(Vector3.Lerp(actor.Position, target.Position, 0.35f), away);
                        if (FaultHere("mid-step") || FaultHere("release-after-error") || FaultHere("kept")) throw new InvalidOperationException("injected mid-step failure");
                        // No end of its own: only the time limit of the runner's step ends this wait.
                        if (FaultHere("timeout")) yield return Until("the injected stall", () => false, 3600);
                        if (FaultHere("release-after-success")) yield break;
                        foreach (object wait in ReachOrder(test, actor, target, previous, row)) yield return wait;
                    }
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

                if (InjectedFault != null)
                {
                    JToken measured = rows[CleanupCase];
                    Expect(measured?["sightRestored"]?.Value<bool>() == true && measured["lineOfSightBlocked"]?.Value<bool>() == true,
                        "the case after the faults did not measure its blocked line of sight");
                    yield break;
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

            using (tentacles.Hold("second fight", () => EndReachFight(actor, target, main)))
            using (tentacles.Hold("forced natural roll in real time", CancelNatural))
            {
                // Real time: the same click from the same distance, then an unarmed second order.
                yield return Until("the armed state to expire", () => LiveDeadeye(actor, armed).Length == 0, 60);
                foreach (ReachCase test in new[] { new ReachCase { Name = "real-time-armed-30-edge", EdgeFeet = 30d, Armed = true },
                    new ReachCase { Name = "real-time-off-30-edge", EdgeFeet = 30d },
                    new ReachCase { Name = "real-time-expiring-62-edge", EdgeFeet = 62d, Armed = true, ExpireInFlight = true } })
                {
                    var row = new JObject();
                    rows[test.Name] = row;
                    actor.Commands.InterruptAll(true);
                    actor.Translocate(ObstacleAnalyzer.GetNearestNode(spot + away * (float)(test.EdgeFeet.Value / FeetPerMeter + radii)).clampedPosition, null);
                    ReachWeapon(actor, "Pistol");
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
            }
            if (repaired) JudgeReach(rows, (JObject)Record["startReachEdgeFeet"]);
            ReleaseWitness(actor, target);
        }

        private void JudgeReach(JObject rows, JObject reach)
        {
            // A case the fixture could not place is already a finding; it says nothing about the product.
            Func<string, bool> ran = name => rows[name] != null && rows[name]["rolls"] != null;
            Func<string, int, int, string, bool, bool> shot = (name, count, penalty, ac, stationary) =>
            {
                JObject row = rows[name] as JObject;
                var rolls = row?["rolls"] as JArray;
                if (rolls == null || rolls.Count != count || row["offHandRemovedOnTurn"] != null) return false;
                JObject roll = (JObject)rolls[0];
                double moved = (double)row["movedFeetBeforeFirstRoll"];
                int total = ((JArray)roll["bonusSources"]).Where(source => ((string)source["blueprint"] ?? "").IndexOf("Deadeye", StringComparison.Ordinal) >= 0)
                    .Sum(source => (int)source["bonus"]);
                return (stationary ? moved < 0.5d : moved > 1d) && total == penalty && (string)roll["selected"] == ac && (bool)roll["rollIsTheCommandsOwn"];
            };
            Func<string, string, JToken> value = (name, path) => rows[name]?.SelectToken(path);
            Func<string, int, int> bonus = (name, index) => (int?)value(name, "rolls[" + index + "].attackBonus") ?? int.MinValue;
            Func<string, bool> predicted = name => value(name, "hover.predictionFault") == null && (bool?)value(name, "hover.unitClickHandlerSelected") == true &&
                (bool?)value(name, "hover.pointerFieldsFound") == true && (bool?)value(name, "hover.states.predictsAttack") == true &&
                (bool?)value(name, "hover.states.outOfRange") == false;
            // Every contrast is required: an unarmed order from the same place must be shown to walk, and to be predicted to.
            foreach (string name in new[] { "off-23-edge", "off-30-edge", "second-order-from-30", "after-expiry-30" })
                Expect(predicted(name) && (bool?)value(name, "hover.states.predictsMovement") == true && (double?)value(name, "hover.path.feet") > 1d,
                    name + ": the unarmed preview did not predict an attack after movement");
            foreach (string name in new[] { "off-23-edge", "off-30-edge", "second-order-from-30", "after-expiry-30", "real-time-off-30-edge" })
                Expect(ran(name) && ((JArray)rows[name]["rolls"]).Count > 0 && (double)rows[name]["movedFeetBeforeFirstRoll"] > 1d &&
                    (int)rows[name]["armedAfterOrder"] == 0, name + ": the unarmed order did not approach before firing");
            Expect(shot("off-23-center", 1, 0, "ordinary", true), "off-23-center: expected a stationary ordinary shot");
            Expect(shot("armed-23-center", 1, 0, "touch", true), "armed-23-center: expected a stationary touch shot without a new penalty");
            foreach (string name in new[] { "armed-23-edge", "armed-30-edge-last-grit", "armed-39.9-edge-miss", "dual-armed-30-edge", "musket-armed-60-edge",
                "pistol-and-sword-armed-30-edge", "iterative-armed-30-edge", "real-time-armed-30-edge", "blunderbuss-armed-18-edge", "iterative-armed-23-edge" })
            {
                if (!ran(name)) { findings.Add(name + ": not observed"); continue; }
                Expect(shot(name, 1, -2, "touch", true), name + ": expected one stationary touch shot with exactly -2");
                Expect((int?)value(name, "armedAfterOrder") == 0 && (bool?)value(name, "rolls[0].armedWhenRollStarted") == true && (int?)value(name, "gritDuringOrder") == 0,
                    name + ": the exact armed state was not consumed by the shot without another grit debit");
                Expect(((string)value(name, "rolls[0].productArmorClassMessage") ?? "").IndexOf("Deadeye", StringComparison.OrdinalIgnoreCase) >= 0,
                    name + ": the combat log does not attribute touch AC to Deadeye");
                if (name.StartsWith("dual", StringComparison.Ordinal))
                    Expect(new[] { "roundsBefore[0]", "roundsBefore[1]" }.All(hand => (string)value(name, hand) == "loaded") &&
                        new[] { "roundsAfter[0]", "roundsAfter[1]" }.Select(hand => (string)value(name, hand)).OrderBy(state => state, StringComparer.Ordinal)
                            .SequenceEqual(new[] { "empty", "loaded" }), name + ": not exactly one of the two rounds was fired");
                else Expect((string)value(name, "roundsBefore[0]") == "loaded" && (string)value(name, "roundsAfter[0]") == "empty", name + ": the shot did not discharge its one round");
                string control = name.StartsWith("iterative", StringComparison.Ordinal) ? "iterative-armed-15-edge" :
                    name.StartsWith("real-time", StringComparison.Ordinal) ? "real-time-off-30-edge" : "armed-23-center";
                Expect(ran(control) && bonus(name, 0) == bonus(control, 0) - 2, name + ": the whole attack bonus is not exactly 2 below the matched shot " + control);
                if (!name.StartsWith("real-time", StringComparison.Ordinal))
                    Expect((double)value(name, "movedFeetTotal") < 0.5d && (bool?)value(name, "nativeClickRefused") == false, name + ": moved after the shot or the click was refused");
                if (name.StartsWith("real-time", StringComparison.Ordinal)) continue;
                Expect((bool?)value(name, "isFullAttack") == false && (bool?)value(name, "statesAfter.hasStandard") == false && (bool?)value(name, "statesAfter.hasMove") == true,
                    name + ": the shot did not cost exactly one standard action");
                Expect(predicted(name) && (bool?)value(name, "hover.path.present") == true && (double?)value(name, "hover.path.feet") < 0.5d &&
                    (bool?)value(name, "hover.states.predictsMovement") == false && (int?)value(name, "hover.cursorAttackCount") == 1 &&
                    (bool?)value(name, "hover.gritAndBuffUnchanged") == true, name + ": the preview did not show one stationary attack without side effects");
            }
            Expect((int?)value("armed-30-edge-last-grit", "arming.gritAfter") == 0, "the last grit point did not arm the shot");
            Expect((string)value("armed-39.9-edge-miss", "rolls[0].result") == "Miss", "the limit shot was meant to miss");
            Expect((bool?)value("dual-armed-18-edge", "isFullAttack") == true && ((JArray)value("dual-armed-18-edge", "rolls"))?.Count == 2 &&
                (string)value("dual-armed-18-edge", "rolls[0].selected") == "touch" && (string)value("dual-armed-18-edge", "rolls[1].selected") == "ordinary" &&
                bonus("dual-armed-18-edge", 0) == bonus("dual-armed-15-edge", 0) && bonus("dual-armed-18-edge", 1) == bonus("dual-armed-15-edge", 1) &&
                (int?)value("dual-armed-18-edge", "armedAfterOrder") == 0,
                "dual-armed-18-edge: a full attack inside native reach did not give Deadeye to its first shot alone, without a penalty");
            Expect((bool?)value("dual-armed-15-edge", "isFullAttack") == true && ((JArray)value("dual-armed-15-edge", "rolls"))?.Count == 2 &&
                (int?)value("dual-armed-15-edge", "hover.cursorAttackCount") == 2, "the close full attack with two pistols was not preserved");
            Expect((bool?)value("iterative-armed-15-edge", "isFullAttack") == true && ((JArray)value("iterative-armed-15-edge", "rolls"))?.Count == 2 &&
                ((JArray)value("iterative-armed-15-edge", "rolls[1].bonusSources")).Count == ((JArray)value("iterative-armed-15-edge", "rolls[0].bonusSources")).Count,
                "the close iterative attack was not preserved");
            foreach (string name in new[] { "dual-armed-18-edge", "iterative-armed-15-edge" })
                Expect(Close((double?)value(name, "radiusAtRoll[0].reachEdgeFeet") ?? 0d, 40d, 0.05) && (int?)value(name, "radiusAfterAct[0].attacksLeft") == 1 &&
                    Close((double?)value(name, "radiusAfterAct[0].reachEdgeFeet") ?? 0d, 20d, 0.05), name + ": the second attack did not get the native start radius back right after the armed shot");
            const string expiring = "real-time-expiring-62-edge";
            Expect((bool?)value(expiring, "armedBeforeOrder") == true && Close((double?)value(expiring, "orderReachEdgeFeet") ?? 0d, 40d, 0.05) &&
                (bool?)value(expiring, "orderShouldApproach") == true, expiring + ": the order was not given with the armed reach");
            Expect(shot(expiring, 1, 0, "ordinary", false) && (bool?)value(expiring, "rolls[0].armedWhenRollStarted") == false &&
                Close((double?)value(expiring, "radiusAtRoll[0].reachEdgeFeet") ?? 0d, 20d, 0.05) &&
                (double?)value(expiring, "rolls[0].rangeGeometry.edgeFeet") <= 20.05d, expiring + ": the shot was not an ordinary one from native reach after the armed state ran out");
            foreach (var part in new Dictionary<string, double> { ["unarmed"] = 20d, ["armed"] = 40d, ["afterShot"] = 20d })
                Expect((bool?)value("ring-armed-30-edge", "ring." + part.Key + ".shown") == true && (int?)value("ring-armed-30-edge", "ring." + part.Key + ".armed") == (part.Key == "armed" ? 1 : 0) &&
                    Close((double?)value("ring-armed-30-edge", "ring." + part.Key + ".edgeFeet") ?? 0d, part.Value, 0.05), "ring-armed-30-edge: the " + part.Key + " range ring was not shown at " + part.Value + " ft");
            Expect(shot("ring-armed-30-edge", 1, -2, "touch", true), "ring-armed-30-edge: expected one stationary touch shot with exactly -2");
            Expect(ran("armed-50-cancelled") && !((JArray)rows["armed-50-cancelled"]["rolls"]).Any() && (double?)value("armed-50-cancelled", "cancel.movedFeet") > 1d &&
                (bool?)value("armed-50-cancelled", "cancel.started") == false && (bool?)value("armed-50-cancelled", "cancel.finished") == false &&
                (string)value("armed-50-cancelled", "commandResult") == "Interrupt" && (bool?)value("armed-50-cancelled", "commandFinishedByItself") == true &&
                (bool?)value("armed-50-cancelled", "sameArmedState") == true &&
                (int?)value("armed-50-cancelled", "gritDuringOrder") == 0 && (string)value("armed-50-cancelled", "roundsAfter[0]") == "loaded",
                "armed-50-cancelled: a cancelled approach did not leave the armed state, grit and round alone");
            Expect((bool?)value("armed-30-hover-only", "hover.gritAndBuffUnchanged") == true && (int?)value("after-expiry-30", "armedBeforeTurnOrders") == 0,
                "the preview spent the armed state, or it did not expire");
            Expect(((JArray)value("charge-off-35-edge", "rolls"))?.Count > 0, "the unarmed charge control made no attack");
            Expect(((JArray)value("charge-armed-35-edge", "rolls"))?.Count > 0 &&
                Close((double)value("charge-armed-35-edge", "movedFeet"), (double)value("charge-off-35-edge", "movedFeet"), 2d),
                "the armed charge did not run and attack like the unarmed one");
            Expect(bonus("charge-armed-35-edge", 0) == bonus("charge-off-35-edge", 0), "the armed charge took a range penalty");
            Expect(shot("armed-15-edge", 1, 0, "touch", true), "armed-15-edge: the close shot changed");
            Expect(shot("armed-45-edge", 1, -2, "touch", false) && Close((double)value("armed-45-edge", "movedFeetBeforeFirstRoll"), 5d, 0.75) &&
                (bool?)value("armed-45-edge", "orderShouldApproach") == true, "armed-45-edge: the shooter did not approach to the armed reach and fire once");
            Expect(ran("armed-blocked-sight") && (bool?)value("armed-blocked-sight", "lineOfSightBlocked") == true &&
                (bool?)value("armed-blocked-sight", "sightRestored") == true && (bool?)value("armed-blocked-sight", "orderShouldApproach") == true &&
                (bool?)value("armed-blocked-sight", "hover.states.predictsMovement") == true &&
                (value("armed-blocked-sight", "movedFeetBeforeFirstRoll") == null || (double)value("armed-blocked-sight", "movedFeetBeforeFirstRoll") > 0.5d),
                "armed-blocked-sight: a shot was made through the obstruction");
            JToken scopeOff = Record["scope"]["off"], scopeOn = Record["scope"]["on"];
            Expect((int)scopeOff["armed"] == 0 && (int)scopeOn["armed"] == 1 && (int)scopeOn["secondArmed"] == 0 &&
                (double)scopeOff["secondWielderEdgeFeet"] == 20d && (double)scopeOn["secondWielderEdgeFeet"] == 20d,
                "another wielder of the same firearm type did not keep the native reach");
            Expect((double)scopeOff["coneBlueprintFeet"] == 15d && new[] { "coneBlueprintFeet", "coneApproachMeters", "coneVisualMeters" }
                .All(key => (double)scopeOff[key] == (double)scopeOn[key]), "the armed state changed the scatter cone");
            foreach (var pair in new Dictionary<string, double[]> { ["Pistol"] = new[] { 20d, 40d }, ["Musket"] = new[] { 40d, 80d }, ["Blunderbuss"] = new[] { 10d, 20d },
                ["EmptyPistol"] = new[] { 20d, 20d }, ["WreckedPistol"] = new[] { 20d, 20d }, ["Dual"] = new[] { 20d, 40d } })
                Expect(Close((double)reach["off"][pair.Key], pair.Value[0], 0.05) && Close((double)reach["armed"][pair.Key], pair.Value[1], 0.05), pair.Key + ": unexpected start reach");
            Expect((double)reach["off"]["Crossbow"] == (double)reach["armed"]["Crossbow"] && (int)reach["armedStillLive"] == 1,
                "the armed state changed a crossbow or was consumed by a query");
        }
    }
}
