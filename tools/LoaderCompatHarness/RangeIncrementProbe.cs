using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS06 and GS07: five range increments for direct shots, and Deadeye paid at the shot. Distances here are measured between the
    /// units' edges by the harness itself, from their positions and radii, never read from the product.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string IntentRuntimeType = "KingmakerGunslinger.Deeds.DeadeyeIntentRuntime";
        private static readonly Dictionary<string, int> IncrementFeet = new Dictionary<string, int>
        {
            ["Pistol"] = 20, ["DoubleBarreledPistol"] = 20, ["Musket"] = 40, ["DoubleBarreledMusket"] = 40, ["Blunderbuss"] = 10
        };

        private static double EdgeFeetBetween(UnitEntityData a, UnitEntityData b) => (a.DistanceTo(b) - a.Corpulence - b.Corpulence) * FeetPerMeter;

        /// <summary>1 for the first increment; 0.001 ft more than a boundary already counts as beyond it.</summary>
        private static int BandAt(double feet, int increment) => Math.Max(1, (int)Math.Ceiling((feet - 0.001d) / increment));

        /// <summary>The product's own text beside the mouse pointer for this shooter and target.</summary>
        private static string ShotLabel(UnitEntityData shooter, UnitEntityData target) =>
            (string)Product("KingmakerGunslinger.Firing.FirearmShotLabel").GetMethod("Describe", Any).Invoke(null, new object[] { shooter, target, null });

        private static BlueprintAbility CancelDeadeye() => (BlueprintAbility)ProductStatic("KingmakerGunslinger.Deeds.DeadeyeIntent", "Cancel");

        /// <summary>One of the five firearms, with one round in each barrel.</summary>
        private ItemEntityWeapon HoldGun(UnitEntityData actor, string kind)
        {
            ItemEntityWeapon item = Equip(actor, kind.StartsWith("DoubleBarreled", StringComparison.Ordinal) ? DoubleGun(kind) : Firearm(kind));
            actor.View.HandsEquipment.UpdateAll();
            FillGun(item, kind);
            return item;
        }

        private static void FillGun(ItemEntityWeapon item, string kind)
        {
            if (kind.StartsWith("DoubleBarreled", StringComparison.Ordinal)) SetState(item, TwoRounds("ball", "ball", 1));
            else SetRounds(item, true);
        }

        private static void SetGrit(UnitEntityData unit, BlueprintAbilityResource grit, int amount)
        {
            unit.Descriptor.Resources.Restore(grit, 100);
            unit.Descriptor.Resources.Spend(grit, unit.Descriptor.Resources.GetResourceAmount(grit) - amount);
        }

        private void Disarm(UnitEntityData unit, params BlueprintBuff[] states)
        {
            foreach (BlueprintBuff state in states) foreach (Buff live in LiveDeadeye(unit, state)) live.Remove();
        }

        // ---- GS06-A, GS06-B and GS07-A: every boundary of every firearm ----

        /// <summary>
        /// Each firearm just inside, on and just outside each of its five increments. The shot is the game's weapon attack rule, so a
        /// 200 ft lane is not needed; the walking, clicking and sight of an order are judged by the turn-based cases.
        /// </summary>
        private IEnumerator<object> RangeSweep()
        {
            BlueprintBuff intent = Blueprint<BlueprintBuff>("buff");
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 along = (to - from).normalized;
            UnitEntityData actor = Gunslinger("SweepGunslinger", from, 1, 20), target = SpawnHostile(actor, from + along * 3f);
            actor.IsBrainActive = target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.Dexterity.BaseValue = 10;
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            target.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, ModifierDescriptor.NaturalArmor);
            observer.Shooters.Add(actor);
            yield return Until("the sweep's units", () => { Game.Instance.IsPaused = false; return actor.IsInState && target.IsInState; }, 15);
            Fight(actor, target);
            yield return GameSeconds(0.5);
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["sweep"] = rows;
            int checkedShots = 0;
            try
            {
                foreach (var gun in IncrementFeet)
                {
                    ItemEntityWeapon weapon = HoldGun(actor, gun.Key);
                    foreach (Size size in gun.Key == "DoubleBarreledPistol" || gun.Key == "DoubleBarreledMusket" ? new[] { Size.Medium } : new[] { Size.Medium, Size.Huge, Size.Colossal })
                    {
                        target.Descriptor.State.Size = size;
                        yield return null;
                        double radii = (actor.Corpulence + target.Corpulence) * FeetPerMeter;
                        var wanted = new List<double>();
                        // Medium: every boundary of the card. Larger targets: the card's center distances and one boundary.
                        for (int band = 1; band <= 5 && size == Size.Medium; band++) foreach (double step in new[] { -0.01d, 0d, 0.01d }) wanted.Add(band * gun.Value + step);
                        foreach (double center in gun.Key == "Pistol" ? new[] { 23d } : gun.Key == "Musket" ? new[] { 38d, 42d, 51.5d } : gun.Key == "Blunderbuss" ? new[] { 13d } : new double[0]) wanted.Add(center - radii);
                        if (size != Size.Medium) { wanted.Add(gun.Value); wanted.Add(gun.Value + 0.01d); }
                        foreach (double feet in wanted)
                        {
                            string title = gun.Key + ", " + size + ", " + Math.Round(feet, 3);
                            JObject row = Row2(rows, title);
                            actor.Position = target.Position + along * (float)((feet + radii) / FeetPerMeter);
                            double edge = EdgeFeetBetween(actor, target);
                            int band = BandAt(edge, gun.Value), penalty = -2 * (band - 1);
                            row["centerFeet"] = Math.Round(actor.DistanceTo(target) * FeetPerMeter, 4);
                            row["edgeFeet"] = Math.Round(edge, 4);
                            row["band"] = band;
                            Expect(Math.Abs(edge - feet) < 0.002d, title + ": placed at " + edge);
                            Disarm(actor, intent);
                            SetGrit(actor, grit, 5);

                            // Where the order may start: five increments from edge to edge, whatever the size.
                            var order = new UnitAttack(target);
                            order.Init(actor);
                            row["reachFeet"] = Math.Round(ReachCommandWatch.EdgeFeet(order), 3);
                            Expect(Close((double)row["reachFeet"], gun.Value * 5d, 0.01), title + ": the order reaches " + row["reachFeet"] + " ft");
                            string plainLabel = ShotLabel(actor, target);
                            row["label"] = plainLabel;
                            actor.Descriptor.AddBuff(intent, actor, TimeSpan.FromSeconds(6));
                            string armedLabel = ShotLabel(actor, target);
                            row["armedLabel"] = armedLabel;
                            if (band > 5)
                            {
                                Expect(plainLabel != null && plainLabel.Contains("out of range") && (armedLabel ?? "").EndsWith("4 grit after moving closer", StringComparison.Ordinal), title + ": the text for a target out of range");
                                Disarm(actor, intent);
                                continue;
                            }
                            Expect(plainLabel != null && plainLabel.EndsWith(band == 1 ? "\nTouch AC" : "\nNormal AC", StringComparison.Ordinal) && plainLabel.Contains("range increment " + band) &&
                                plainLabel.Contains("–" + -penalty) == (band > 1), title + ": the text beside the pointer is \"" + plainLabel + "\"");
                            Expect((armedLabel ?? "").EndsWith(band == 1 ? "\nTouch AC, Deadeye costs 0 grit" : "\nTouch AC with Deadeye, " + (band - 1) + " grit", StringComparison.Ordinal), title + ": the armed text is \"" + armedLabel + "\"");

                            // One grit short: the shot is refused by the rule itself, with its round and the grit kept.
                            if (band > 2 && size == Size.Medium)
                            {
                                SetGrit(actor, grit, band - 2);
                                JObject refused = Row2(row, "refused");
                                refused["label"] = ShotLabel(actor, target);
                                FillGun(weapon, gun.Key);
                                string held = Barrels(weapon);
                                string reason = Refusal(actor, target);
                                refused["reason"] = reason;
                                Expect(reason != null && reason.Contains("needs " + (band - 1) + " grit") && reason.Contains("You have " + (band - 2) + ".") && ((string)refused["label"] ?? "").Contains("needs " + (band - 1)) &&
                                    Grit(actor) == band - 2 && Barrels(weapon) == held && LiveDeadeye(actor, intent).Length == 1, title + ": the unaffordable shot isn't refused with its price");
                                SetGrit(actor, grit, 5);
                            }

                            int plain = (int)BrokenNumbers(actor, target, weapon)["attack"];
                            foreach (bool armed in new[] { true, false })
                            {
                                if (!armed) Disarm(actor, intent);
                                FillGun(weapon, gun.Key);
                                JObject shot = Row2(row, armed ? "armed" : "ordinary");
                                int before = observer.Shots.Count, had = Grit(actor);
                                target.Descriptor.Damage = 0;
                                QueueNatural(10);
                                try { Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, weapon, 0)); }
                                finally { CancelNatural(); }
                                JObject roll = observer.Shots.Count == before + 1 ? observer.Shots[before].Value : null;
                                shot["rolls"] = observer.Shots.Count - before;
                                shot["toPlainAttack"] = roll == null ? null : (JToken)((int)roll["attackBonus"] - plain);
                                shot["defense"] = roll?["selected"];
                                shot["grit"] = Grit(actor) - had;
                                shot["log"] = roll?["productArmorClassMessage"];
                                shot["leftArmed"] = LiveDeadeye(actor, intent).Length;
                                Expect(roll != null && (int)shot["toPlainAttack"] == penalty, title + (armed ? ", armed" : "") + ": the range penalty is " + shot["toPlainAttack"] + ", not " + penalty);
                                Expect((string)shot["defense"] == (armed || band == 1 ? "touch" : "ordinary"), title + (armed ? ", armed" : "") + ": the defense is " + shot["defense"]);
                                Expect((int)shot["grit"] == (armed ? 1 - band : 0) && (int)shot["leftArmed"] == 0, title + (armed ? ", armed" : "") + ": grit " + shot["grit"] + ", still armed " + shot["leftArmed"]);
                                checkedShots++;
                            }
                        }
                    }
                    target.Descriptor.State.Size = Size.Medium;
                    yield return null;
                }
                Record["shots"] = checkedShots;
            }
            finally
            {
                actor.Position = from;
                observer.Shooters.Remove(actor);
            }
            foreach (object wait in EndDuel(target, actor)) yield return wait;
        }

        /// <summary>What the product tells the player when it refuses this unit's order, or null.</summary>
        private static string Refusal(UnitEntityData shooter, UnitEntityData target)
        {
            var arguments = new object[] { shooter, target, null };
            return (bool)Product(IntentRuntimeType).GetMethod("RefusesOrder", Any).Invoke(null, arguments) ? (string)arguments[2] : null;
        }

        // ---- GS06-A, C, D and GS07-B: orders through the preview and the click ----

        private static List<ReachCase> IncrementOrders()
        {
            return new List<ReachCase>
            {
                new ReachCase { Name = "off-15-edge", EdgeFeet = 15d, Rolls = "touch0", Label = "Touch AC" },
                new ReachCase { Name = "off-23-center", CenterFeet = 23d, Rolls = "touch0", Control = "off-15-edge" },
                new ReachCase { Name = "off-23-edge", EdgeFeet = 23d, Rolls = "ordinary-2", Control = "off-15-edge", Label = "Normal AC" },
                new ReachCase { Name = "off-50-edge", EdgeFeet = 50d, Rolls = "ordinary-4", Control = "off-15-edge" },
                new ReachCase { Name = "armed-15-edge", EdgeFeet = 15d, Armed = true, Rolls = "touch0", Control = "off-15-edge", Label = "Touch AC, Deadeye costs 0 grit" },
                new ReachCase { Name = "armed-23-edge", EdgeFeet = 23d, Armed = true, Rolls = "touch-2", Price = 1, Control = "off-15-edge" },
                new ReachCase { Name = "armed-50-edge", EdgeFeet = 50d, Armed = true, Rolls = "touch-4", Price = 2, Control = "off-15-edge", Label = "Touch AC with Deadeye, 2 grit" },
                new ReachCase { Name = "armed-30-edge-last-grit", EdgeFeet = 30d, Armed = true, LastGrit = true, Rolls = "touch-2", Price = 1, Control = "off-15-edge" },
                new ReachCase { Name = "armed-50-edge-one-grit", EdgeFeet = 50d, Armed = true, LastGrit = true, Refused = true, Label = "Deadeye needs 2 grit. You have 1." },
                new ReachCase { Name = "armed-50-edge-one-grit-then-cancelled", EdgeFeet = 50d, Armed = true, LastGrit = true, Retry = true, Rolls = "ordinary-4", Control = "off-15-edge" },
                new ReachCase { Name = "second-order-from-50", InPlace = true, Rolls = "ordinary-4", Control = "off-15-edge" },
                new ReachCase { Name = "armed-39.9-edge-miss", EdgeFeet = 39.9d, Armed = true, Natural = 3, Rolls = "touch-2", Price = 1, Control = "off-15-edge" },
                new ReachCase { Name = "armed-30-hover-only", EdgeFeet = 30d, Armed = true, HoverOnly = true },
                new ReachCase { Name = "after-expiry-30", InPlace = true, Rolls = "ordinary-2", Control = "off-15-edge" },
                new ReachCase { Name = "musket-off-30-edge", Weapon = "Musket", EdgeFeet = 30d, Rolls = "touch0" },
                new ReachCase { Name = "musket-off-60-edge", Weapon = "Musket", EdgeFeet = 60d, Rolls = "ordinary-2", Control = "musket-off-30-edge" },
                new ReachCase { Name = "musket-armed-60-edge", Weapon = "Musket", EdgeFeet = 60d, Armed = true, Rolls = "touch-2", Price = 1, Control = "musket-off-30-edge" },
                new ReachCase { Name = "two-barrel-pistol-armed-30-edge", Weapon = "DoubleBarreledPistol", EdgeFeet = 30d, Armed = true, Rolls = "touch-2", Price = 1, Control = "off-15-edge" },
                new ReachCase { Name = "two-barrel-musket-off-60-edge", Weapon = "DoubleBarreledMusket", EdgeFeet = 60d, Rolls = "ordinary-2", Control = "musket-off-30-edge" },
                new ReachCase { Name = "blunderbuss-off-8-edge", Weapon = "Blunderbuss", EdgeFeet = 8d, Rolls = "touch0" },
                new ReachCase { Name = "blunderbuss-armed-45-edge", Weapon = "Blunderbuss", EdgeFeet = 45d, Armed = true, Rolls = "touch-8", Price = 4, Control = "blunderbuss-off-8-edge" },
                // Beyond the fifth increment the order walks to it and no farther.
                new ReachCase { Name = "blunderbuss-off-54-edge", Weapon = "Blunderbuss", EdgeFeet = 54d, Walk = 4d, Rolls = "ordinary-8", Control = "blunderbuss-off-8-edge" },
                new ReachCase { Name = "blunderbuss-armed-54-edge", Weapon = "Blunderbuss", EdgeFeet = 54d, Armed = true, Walk = 4d, Rolls = "touch-8", Price = 4, Control = "blunderbuss-off-8-edge",
                    Label = "Touch AC with Deadeye, 4 grit after moving closer" },
                new ReachCase { Name = "blunderbuss-armed-54-edge-one-grit", Weapon = "Blunderbuss", EdgeFeet = 54d, Armed = true, LastGrit = true, Refused = true },
                new ReachCase { Name = "blunderbuss-armed-62-cancelled", Weapon = "Blunderbuss", EdgeFeet = 62d, Armed = true, Cancel = true },
                new ReachCase { Name = "dual-off-15-edge", Weapon = "Dual", EdgeFeet = 15d, Rolls = "touch0,touch0" },
                new ReachCase { Name = "dual-off-30-edge", Weapon = "Dual", EdgeFeet = 30d, Rolls = "ordinary-2,ordinary-2", Control = "dual-off-15-edge" },
                new ReachCase { Name = "dual-armed-30-edge", Weapon = "Dual", EdgeFeet = 30d, Armed = true, Rolls = "touch-2,ordinary-2", Price = 1, Control = "dual-off-15-edge" },
                new ReachCase { Name = "dual-armed-18-edge", Weapon = "Dual", EdgeFeet = 18d, Armed = true, Rolls = "touch0,touch0", Control = "dual-off-15-edge" },
                // The sword doesn't reach, so the order is one ordinary shot.
                new ReachCase { Name = "pistol-and-sword-off-15-edge", Weapon = "PistolAndSword", EdgeFeet = 15d, Rolls = "touch0" },
                new ReachCase { Name = "pistol-and-sword-armed-30-edge", Weapon = "PistolAndSword", EdgeFeet = 30d, Armed = true, Rolls = "touch-2", Price = 1, Control = "pistol-and-sword-off-15-edge" },
                new ReachCase { Name = "ring-armed-30-edge", EdgeFeet = 30d, Armed = true, Ring = true, Rolls = "touch-2", Price = 1, Control = "off-15-edge" },
                new ReachCase { Name = "armed-blocked-sight", EdgeFeet = 30d, Blocked = true, Armed = true },
                // Last: these need a second iterative attack and a legal free reload between shots.
                new ReachCase { Name = "iterative-off-15-edge", EdgeFeet = 15d, FreeReload = true, Rolls = "touch0,touch0" },
                new ReachCase { Name = "iterative-off-30-edge", EdgeFeet = 30d, FreeReload = true, Rolls = "ordinary-2,ordinary-2", Control = "iterative-off-15-edge" },
                new ReachCase { Name = "iterative-armed-50-edge", EdgeFeet = 50d, Armed = true, FreeReload = true, Rolls = "touch-4,ordinary-4", Price = 2, Control = "iterative-off-15-edge" }
            };
        }

        private static ReachCase[] IncrementRealTimeOrders()
        {
            return new[]
            {
                new ReachCase { Name = "real-time-off-15-edge", EdgeFeet = 15d, Rolls = "touch0" },
                new ReachCase { Name = "real-time-armed-30-edge", EdgeFeet = 30d, Armed = true, Rolls = "touch-2", Price = 1, Control = "real-time-off-15-edge" },
                new ReachCase { Name = "real-time-off-30-edge", EdgeFeet = 30d, Rolls = "ordinary-2", Control = "real-time-off-15-edge" },
                new ReachCase { Name = "real-time-armed-50-one-grit", EdgeFeet = 50d, Armed = true, LastGrit = true, Refused = true },
                // Deadeye ends during the walk to the fifth increment: the shot is ordinary and costs nothing.
                new ReachCase { Name = "real-time-expiring-62-edge", Weapon = "Blunderbuss", EdgeFeet = 62d, Armed = true, ExpireInFlight = true }
            };
        }

        /// <summary>The order that Deadeye can't pay for, then Cancel Deadeye. What follows is the same order again.</summary>
        private IEnumerable<object> RefusedThenCancelled(UnitEntityData actor, UnitEntityData target, TurnController turn, BlueprintBuff armed, JObject row)
        {
            JObject refused = Row2(row, "refused");
            int grit = Grit(actor), shots = observer.Shots.Count;
            Vector3 start = actor.Position;
            refused["reason"] = Refusal(actor, target);
            Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
            refused["clickHandled"] = new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
            yield return ReachRealSeconds(2f);
            refused["rolls"] = observer.Shots.Count - shots;
            refused["grit"] = Grit(actor) - grit;
            refused["movedFeet"] = ReachFeet(start, actor.Position);
            refused["round"] = ReachRounds(actor.Body.PrimaryHand.MaybeWeapon);
            refused["armed"] = LiveDeadeye(actor, armed).Length;
            if (turn != null) refused["states"] = States(turn);
            JObject cancel = Row2(row, "cancelDeadeye");
            var fact = actor.Descriptor.Abilities.GetAbility(CancelDeadeye());
            cancel["offered"] = fact != null;
            if (fact == null) yield break;
            var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
            cancel["action"] = command.Type.ToString();
            actor.Commands.Run(command);
            yield return Finished(command);
            cancel["armed"] = LiveDeadeye(actor, armed).Length;
            cancel["grit"] = Grit(actor) - grit;
            cancel["stillOffered"] = actor.Descriptor.Abilities.GetAbility(CancelDeadeye()) != null;
            cancel["label"] = ShotLabel(actor, target);
            if (turn != null)
            {
                cancel["states"] = States(turn);
                // The preview of the order that follows.
                turn.OnHoverObjectChanged(target.View.gameObject, null);
                yield return ReachRealSeconds(0.3f);
                R6NativeHoverPrediction(actor, target, turn);
            }
        }

        private static KeyValuePair<string, int>[] ExpectedRolls(string text) => text.Split(',').Select(part =>
        {
            string defense = part.StartsWith("touch", StringComparison.Ordinal) ? "touch" : "ordinary";
            return new KeyValuePair<string, int>(defense, int.Parse(part.Substring(defense.Length), System.Globalization.CultureInfo.InvariantCulture));
        }).ToArray();

        private void JudgeIncrements(JObject rows, JObject reach)
        {
            List<ReachCase> cases = IncrementOrders();
            int turnBased = cases.Count;
            cases.AddRange(IncrementRealTimeOrders());
            Dictionary<string, ReachCase> byName = cases.ToDictionary(test => test.Name);
            Func<string, int, int?> bonus = (name, index) => (int?)(rows[name]?["rolls"] as JArray)?.ElementAtOrDefault(index)?["attackBonus"];
            for (int at = 0; at < cases.Count; at++)
            {
                ReachCase test = cases[at];
                string name = test.Name;
                JObject row = rows[name] as JObject;
                bool turns = at < turnBased;
                // A case the fixture could not place is already a finding; it says nothing about the product.
                if (row == null || row["label"] == null && row["centerMetersUnrounded"] == null) { Expect(false, name + ": the case did not run"); continue; }
                Expect(!test.Armed || (bool)row["armedBeforeOrder"], name + ": Deadeye was not armed");
                if (test.Armed) Expect((int)row["arming"]["gritBefore"] == (int)row["arming"]["gritAfter"] && (string)row["arming"]["type"] == "Free", name + ": arming was not a free action that costs no grit");
                if (test.Label != null) Expect(((string)row["label"] ?? "").EndsWith("\n" + test.Label, StringComparison.Ordinal), name + ": the text beside the pointer is \"" + row["label"] + "\"");
                if (turns) Expect((bool)row["hover"]["gritAndBuffUnchanged"], name + ": the preview changed grit or Deadeye");
                if (test.HoverOnly) continue;

                var rolls = row["rolls"] as JArray;
                if (test.Retry)
                {
                    JToken no = row["refused"], ended = row["cancelDeadeye"];
                    Expect((string)no["reason"] != null && (int)no["rolls"] == 0 && (int)no["grit"] == 0 && (double)no["movedFeet"] < 0.5d && (string)no["round"] == "loaded" && (int)no["armed"] == 1 &&
                        (bool)no["states"]["hasStandard"] && (bool)no["states"]["hasMove"], name + ": the refusal cost something");
                    Expect((bool)ended["offered"] && (string)ended["action"] == "Free" && (int)ended["armed"] == 0 && (int)ended["grit"] == 0 && !(bool)ended["stillOffered"] &&
                        (bool)ended["states"]["hasStandard"] && (bool)ended["states"]["hasMove"] && ((string)ended["label"]).EndsWith("\nNormal AC", StringComparison.Ordinal), name + ": Cancel Deadeye");
                }
                if (test.Refused)
                {
                    Expect(rolls != null && rolls.Count == 0 && (int)row["gritDuringOrder"] == 0 && (double)row["movedFeetTotal"] < 0.5d && (bool)row["sameArmedState"] &&
                        (string)row["roundsAfter"][0] == "loaded" && (!turns || (bool)row["statesAfter"]["hasStandard"] && (bool)row["statesAfter"]["hasMove"]),
                        name + ": an order that can't be paid for cost a round, grit, an action or a step");
                    continue;
                }
                if (test.Cancel)
                {
                    Expect(rolls != null && rolls.Count == 0 && (double?)row["cancel"]?["movedFeet"] > 1d && !(bool)row["cancel"]["started"] && (bool)row["sameArmedState"] && (int)row["gritDuringOrder"] == 0 &&
                        (string)row["roundsAfter"][0] == "loaded", name + ": a cancelled approach did not leave Deadeye, grit and the round alone");
                    continue;
                }
                if (test.ExpireInFlight)
                {
                    Expect(rolls != null && rolls.Count >= 1 && !(bool)rolls[0]["armedWhenRollStarted"] && (string)rolls[0]["selected"] == "ordinary" && (int)row["gritDuringOrder"] == 0 &&
                        (double)rolls[0]["rangeGeometry"]["edgeFeet"] <= 50.05d, name + ": the shot after Deadeye ended was not an ordinary one from the fifth increment");
                    continue;
                }
                if (test.Rolls == null) continue;

                KeyValuePair<string, int>[] wanted = ExpectedRolls(test.Rolls);
                // In real time the attack goes on after the first shot; only that one is judged.
                Expect(rolls != null && (turns ? rolls.Count == wanted.Length : rolls.Count >= 1), name + ": " + rolls?.Count + " shots, not " + wanted.Length);
                if (rolls == null || rolls.Count == 0) continue;
                for (int index = 0; index < Math.Min(wanted.Length, rolls.Count); index++)
                {
                    Expect((string)rolls[index]["selected"] == wanted[index].Key, name + ", shot " + (index + 1) + ": against " + rolls[index]["selected"] + " AC");
                    int? control = test.Control == null ? bonus(name, index) : bonus(test.Control, index);
                    int basis = test.Control == null ? wanted[index].Value : ExpectedRolls(byName[test.Control].Rolls)[index].Value;
                    Expect(bonus(name, index).HasValue && control.HasValue && bonus(name, index) - wanted[index].Value == control - basis,
                        name + ", shot " + (index + 1) + ": attack bonus " + bonus(name, index) + " against the control's " + control + ", expected a difference of " + (wanted[index].Value - basis));
                }
                Expect((int)row["gritDuringOrder"] == -test.Price && (int)row["armedAfterOrder"] == 0, name + ": grit " + row["gritDuringOrder"] + ", expected " + -test.Price);
                double moved = (double)row["movedFeetBeforeFirstRoll"];
                Expect(test.Walk == 0d ? moved < 0.5d : Close(moved, test.Walk, 0.75d), name + ": walked " + moved + " ft before the shot, not " + test.Walk);
                if (!turns) continue;
                Expect((bool)row["hover"]["states"]["predictsMovement"] == (test.Walk > 0d) && (test.Walk > 0d || (int)row["hover"]["cursorAttackCount"] == wanted.Length) && !(bool)row["nativeClickRefused"],
                    name + ": the preview did not show this order");
            }

            JToken ring = rows["ring-armed-30-edge"]?["ring"];
            foreach (string part in new[] { "unarmed", "armed", "afterShot" })
                Expect((bool?)ring?[part]?["shown"] == true && Close((double?)ring[part]["edgeFeet"] ?? 0d, 100d, 0.05), "the " + part + " range ring is not shown at 100 ft");
            JToken blocked = rows["armed-blocked-sight"];
            Expect((bool?)blocked?["lineOfSightBlocked"] == true && (bool?)blocked["sightRestored"] == true && (bool?)blocked["orderShouldApproach"] == true &&
                (blocked["movedFeetBeforeFirstRoll"] == null || (double)blocked["movedFeetBeforeFirstRoll"] > 0.5d), "armed-blocked-sight: a shot was made through the obstruction");
            JToken off = rows["charge-off-35-edge"], on = rows["charge-armed-35-edge"];
            Expect((off?["rolls"] as JArray)?.Count > 0 && (on?["rolls"] as JArray)?.Count > 0 && Close((double)on["movedFeet"], (double)off["movedFeet"], 2d) &&
                bonus("charge-off-35-edge", 0) == bonus("charge-armed-35-edge", 0), "the charge with Deadeye armed did not run and attack like the one without it");
            JToken scopeOff = Record["scope"]["off"], scopeOn = Record["scope"]["on"];
            Expect((int)scopeOn["armed"] == 1 && (int)scopeOn["secondArmed"] == 0 && Close((double)scopeOff["secondWielderEdgeFeet"], 100d, 0.05) && Close((double)scopeOn["secondWielderEdgeFeet"], 100d, 0.05),
                "another shooter's reach follows this shooter's Deadeye");
            Expect((double)scopeOff["coneBlueprintFeet"] == 15d && new[] { "coneBlueprintFeet", "coneApproachMeters", "coneVisualMeters" }.All(key => (double)scopeOff[key] == (double)scopeOn[key]), "the scatter cone changed");
            foreach (var pair in new Dictionary<string, double> { ["Pistol"] = 100d, ["Musket"] = 200d, ["Blunderbuss"] = 50d, ["EmptyPistol"] = 100d, ["Dual"] = 100d })
                Expect(Close((double)reach["off"][pair.Key], pair.Value, 0.05) && Close((double)reach["armed"][pair.Key], pair.Value, 0.05), pair.Key + ": the order reaches " + reach["off"][pair.Key] + " ft");
            Expect((double)reach["off"]["Crossbow"] == ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>(NativeLightCrossbowGuid).AttackRange.Value &&
                (double)reach["armed"]["Crossbow"] == (double)reach["off"]["Crossbow"] && (int)reach["armedStillLive"] == 1, "a crossbow's range changed, or reading the reach used Deadeye");
        }

        // ---- GS06-C, GS06-D and GS07-B to E: moving targets, paired shots, Steady Aim, misfires ----

        private UnitEntityData PriceDuel(string label, double edgeFeet, int levels, BlueprintArchetype archetype, out UnitEntityData target)
        {
            double meters = edgeFeet / FeetPerMeter + 1.2d;
            Vector3 from, to, away;
            if (ReachLane(out to, out away) && reachLaneMeters >= meters) from = ObstacleAnalyzer.GetNearestNode(to + away * (float)meters).clampedPosition;
            else if (!ClearLine(meters, true, out from, out to) && !ClearLine(meters, false, out from, out to))
                throw new InvalidOperationException("no straight walkable line of " + edgeFeet + " ft was found");
            UnitEntityData actor = Gunslinger(label, from, levels, 20, archetype);
            target = SpawnHostile(actor, to);
            foreach (UnitEntityData unit in new[] { actor, target }) { unit.IsBrainActive = false; unit.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None); }
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.Dexterity.BaseValue = 10;
            target.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, ModifierDescriptor.NaturalArmor);
            observer.Shooters.Add(actor);
            return actor;
        }

        /// <summary>Puts the target on the line from the shooter, this far from edge to edge.</summary>
        private static void PlaceTarget(UnitEntityData actor, UnitEntityData target, double edgeFeet)
        {
            Vector3 along = target.Position - actor.Position;
            along.y = 0f;
            target.Position = actor.Position + along.normalized * (float)(edgeFeet / FeetPerMeter + actor.Corpulence + target.Corpulence);
        }

        private static JArray ShotRows(IEnumerable<KeyValuePair<RuleAttackRoll, JObject>> shots, int plain) => new JArray(shots.Select(shot => (object)new JObject
        {
            ["defense"] = shot.Value["selected"], ["toPlainAttack"] = (int)shot.Value["attackBonus"] - plain, ["edgeFeet"] = shot.Value["rangeGeometry"]["edgeFeet"],
            ["rangeBonusFeet"] = shot.Value["rangeBonusFeet"], ["natural"] = shot.Value["natural"], ["withoutMisfire"] = shot.Value["completedWithoutMisfire"],
            ["critical"] = shot.Value["criticalConfirmed"], ["log"] = shot.Value["productArmorClassMessage"]
        }).ToArray());

        private static string Line(JArray shots) => string.Join(",", shots.Select(shot => (string)shot["defense"] + shot["toPlainAttack"]).ToArray());

        private IEnumerator<object> DeadeyePrices()
        {
            BlueprintAbility deadeye = Blueprint<BlueprintAbility>("ability"), steady = Blueprint<BlueprintAbility>("steadyAbility"), deadShot = Blueprint<BlueprintAbility>("deadShot");
            BlueprintBuff intent = Blueprint<BlueprintBuff>("buff"), steadyBuff = Blueprint<BlueprintBuff>("steadyBuff");
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            var archetype = Blueprint<BlueprintArchetype>("archetype");
            Watch(intent, steadyBuff);
            observer.ArmedState = intent;
            var rows = new JObject();
            Record["cases"] = rows;

            // Steady Aim and Deadeye in both orders. The first shot uses a 50 ft increment; the next one is back at 40 ft.
            foreach (var one in new[] {
                new { Name = "steady 45", Feet = 45d, Order = "S", First = "touch0", Price = 0, Second = "ordinary-2" },
                new { Name = "steady 60", Feet = 60d, Order = "S", First = "ordinary-2", Price = 0, Second = "ordinary-2" },
                new { Name = "deadeye 45", Feet = 45d, Order = "D", First = "touch-2", Price = 1, Second = "ordinary-2" },
                new { Name = "steady, deadeye 45", Feet = 45d, Order = "SD", First = "touch0", Price = 0, Second = "ordinary-2" },
                new { Name = "deadeye, steady 45", Feet = 45d, Order = "DS", First = "touch0", Price = 0, Second = "ordinary-2" },
                new { Name = "steady, deadeye 60, last grit", Feet = 60d, Order = "SD", First = "touch-2", Price = 1, Second = "ordinary-2" },
                new { Name = "deadeye, steady 60, last grit", Feet = 60d, Order = "DS", First = "touch-2", Price = 1, Second = "ordinary-2" } })
            {
                JObject row = Row2(rows, one.Name);
                UnitEntityData actor = PriceDuel("PriceMusket", one.Feet, 1, archetype, out UnitEntityData target);
                ItemEntityWeapon musket = Equip(actor, Firearm("Musket"));
                yield return GameSeconds(0.5);
                PlaceTarget(actor, target, one.Feet);
                SetGrit(actor, grit, one.Name.EndsWith("last grit", StringComparison.Ordinal) ? 1 : 3);
                int had = Grit(actor), plain = (int)BrokenNumbers(actor, target, musket)["attack"], before = observer.Shots.Count;
                foreach (char effect in one.Order)
                {
                    JObject step = Row2(row, effect == 'S' ? "steady aim" : "deadeye");
                    if (effect == 'S') foreach (object wait in Arm(actor, steady, steadyBuff, step)) yield return wait;
                    else foreach (object wait in DeadeyeArm(actor, deadeye, intent, step)) yield return wait;
                }
                row["gritAfterArming"] = Grit(actor) - had;
                row["label"] = ShotLabel(actor, target);
                JObject shot = Row2(row, "shot");
                foreach (object wait in Shoot(actor, target, musket, 15, shot, singleAttack: true)) yield return wait;
                row["price"] = had - Grit(actor);
                row["left"] = LiveDeadeye(actor, intent).Length + LiveDeadeye(actor, steadyBuff).Length;
                JObject second = Row2(row, "second shot");
                foreach (object wait in Shoot(actor, target, musket, 15, second, singleAttack: true)) yield return wait;
                JArray shots = ShotRows(observer.Shots.Skip(before), plain);
                row["shots"] = shots;
                Expect(Line(shots) == one.First + "," + one.Second && (int)row["price"] == one.Price && (int)row["gritAfterArming"] == 0 && (int)row["left"] == 0 && had - Grit(actor) == one.Price,
                    one.Name + ": " + Line(shots) + " for " + row["price"] + " grit");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // A second use while armed: no second state, no longer time. Then Deadeye runs out unused.
            {
                JObject row = Row2(rows, "armed twice, then expired");
                UnitEntityData actor = PriceDuel("PriceTwice", 30d, 1, null, out UnitEntityData target);
                Equip(actor, Firearm("Pistol"));
                yield return GameSeconds(0.5);
                SetGrit(actor, grit, 3);
                JObject first = Row2(row, "first"), second = Row2(row, "second");
                foreach (object wait in DeadeyeArm(actor, deadeye, intent, first)) yield return wait;
                Buff armed = OnUnit(actor, intent);
                long ends = armed.EndTime.Ticks;
                yield return GameSeconds(1.5);
                foreach (object wait in DeadeyeArm(actor, deadeye, intent, second)) yield return wait;
                // The same state given directly, as a queued duplicate would.
                actor.Descriptor.AddBuff(intent, actor, TimeSpan.FromSeconds(6));
                Buff[] live = LiveDeadeye(actor, intent);
                row["states"] = live.Length;
                row["sameStateAndEnd"] = live.Length == 1 && ReferenceEquals(live[0], armed) && live[0].EndTime.Ticks == ends;
                row["reason"] = new AbilityData(actor.Descriptor.Abilities.GetAbility(deadeye)).GetUnavailableReason();
                yield return Ended(intent, actor);
                row["grit"] = Grit(actor);
                row["cancelGone"] = actor.Descriptor.Abilities.GetAbility(CancelDeadeye()) == null;
                Expect((bool)first["availableBeforeUse"] && !(bool)second["availableBeforeUse"] && (bool)row["sameStateAndEnd"] && (int)row["grit"] == 3 && (bool)row["cancelGone"], "a second use of Deadeye changed the first");
                SetGrit(actor, grit, 0);
                JObject none = Row2(row, "without grit");
                foreach (object wait in DeadeyeArm(actor, deadeye, intent, none)) yield return wait;
                Expect(!(bool)none["availableBeforeUse"] && !(bool)none["armedOnUnit"], "Deadeye was armed without grit");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // Misfire, miss and a confirmed critical hit: one payment each.
            foreach (var one in new[] { new { Name = "misfire", Natural = 1, Armor = 0 }, new { Name = "miss", Natural = 10, Armor = 500 }, new { Name = "critical", Natural = 20, Armor = 0 } })
            {
                JObject row = Row2(rows, one.Name);
                UnitEntityData actor = PriceDuel("Price" + one.Name, 50d, 1, null, out UnitEntityData target);
                ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 60;
                if (one.Armor > 0) target.Descriptor.Stats.AC.AddModifier(one.Armor, (GameLogicComponent)null, ModifierDescriptor.Deflection);
                yield return GameSeconds(0.5);
                PlaceTarget(actor, target, 50d);
                Fight(actor, target);
                SetGrit(actor, grit, 3);
                foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(row, "deadeye"))) yield return wait;
                int plain = (int)BrokenNumbers(actor, target, pistol)["attack"], before = observer.Shots.Count, events = observer.BuffEvents.Count;
                foreach (object wait in Shoot(actor, target, pistol, one.Natural, Row2(row, "shot"), singleAttack: true)) yield return wait;
                row["shots"] = ShotRows(observer.Shots.Skip(before), plain);
                row["grit"] = Grit(actor);
                row["ended"] = observer.BuffEvents.Skip(events).Count(value => (string)value["event"] == "removed" && (string)value["guid"] == intent.AssetGuid);
                row["after"] = Barrels(pistol);
                // The target has no level, so the critical hit gives no grit back.
                Expect(Line((JArray)row["shots"]) == "touch-4" && (int)row["grit"] == 1 && (int)row["ended"] == 1 && LiveDeadeye(actor, intent).Length == 0, one.Name + ": not exactly one payment of 2 grit");
                Expect(((string)row["after"]).EndsWith(one.Name == "misfire" ? "Broken" : "Normal", StringComparison.Ordinal), one.Name + ": the pistol is " + row["after"]);
                if (one.Name == "critical") Expect((bool)row["shots"][0]["critical"], "the critical hit was not confirmed");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // Fire Both Barrels: one of the two rounds uses Deadeye, and both take the range penalty. One grit short, neither leaves.
            {
                JObject row = Row2(rows, "fire both 50");
                UnitEntityData actor = PriceDuel("PriceBoth", 50d, 7, null, out UnitEntityData target);
                actor.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
                ItemEntityWeapon gun = HoldDouble(actor, DoubleGun("DoubleBarreledPistol"), TwoRounds("ball", "ball", 1));
                yield return GameSeconds(0.5);
                PlaceTarget(actor, target, 50d);
                foreach (bool paid in new[] { false, true })
                {
                    JObject side = Row2(row, paid ? "paid" : "one grit");
                    SetGrit(actor, grit, paid ? 3 : 1);
                    foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(side, "deadeye"))) yield return wait;
                    int plain = (int)BrokenNumbers(actor, target, gun)["attack"], before = observer.Shots.Count;
                    foreach (object wait in FireBothOnce(actor, target, gun, side, 15, 15)) yield return wait;
                    side["shots"] = ShotRows(observer.Shots.Skip(before), plain);
                    side["grit"] = Grit(actor);
                    side["armed"] = LiveDeadeye(actor, intent).Length;
                    if (paid) Expect(Line((JArray)side["shots"]) == "touch-8,ordinary-8" && (int)side["grit"] == 1 && (int)side["armed"] == 0 && (string)side["after"] == "empty, Normal", "Fire Both with Deadeye: " + Line((JArray)side["shots"]));
                    else Expect(!side["shots"].Any() && (int)side["grit"] == 1 && (int)side["armed"] == 1 && (string)side["after"] == (string)side["before"] && !(bool)side["standardActionUsed"], "Fire Both that can't be paid for cost something");
                }
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // Dead Shot is one shot, however many rolls it makes.
            {
                JObject row = Row2(rows, "dead shot 15");
                UnitEntityData actor = PriceDuel("PriceDeadShot", 15d, 11, null, out UnitEntityData target);
                ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                SetRounds(pistol, true);
                yield return GameSeconds(0.5);
                PlaceTarget(actor, target, 15d);
                Fight(actor, target);
                yield return GameSeconds(0.3);
                row["offered"] = actor.Descriptor.Abilities.GetAbility(deadShot) != null;
                int full = actor.Descriptor.Resources.GetResourceAmount(grit);
                foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(row, "deadeye"))) yield return wait;
                int events = observer.BuffEvents.Count;
                UnitUseAbility command = Use(actor, deadShot, target, row);
                yield return Finished(command);
                yield return GameSeconds(1);
                row["result"] = command.Result.ToString();
                row["grit"] = Grit(actor) - full;
                row["ended"] = observer.BuffEvents.Skip(events).Count(value => (string)value["event"] == "removed" && (string)value["guid"] == intent.AssetGuid);
                row["after"] = Barrels(pistol);
                Expect((string)row["result"] == "Success" && (int)row["ended"] == 1 && (int)row["grit"] == -1, "Dead Shot did not use Deadeye once for its own 1 grit: " + row["grit"] + " grit, ended " + row["ended"]);
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // The target moves away after the order: the shot is measured and priced again, and nothing is lost when it can't be paid.
            foreach (bool armed in new[] { false, true })
            {
                JObject row = Row2(rows, armed ? "target moves out of budget" : "target moves, unarmed");
                UnitEntityData actor = PriceDuel("PriceMoving", 38d, 1, null, out UnitEntityData target);
                ItemEntityWeapon gun = Equip(actor, Firearm("Blunderbuss"));
                SetRounds(gun, true);
                yield return GameSeconds(0.5);
                PlaceTarget(actor, target, 18d);
                Fight(actor, target);
                SetGrit(actor, grit, 1);
                if (armed) foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(row, "deadeye"))) yield return wait;
                yield return GameSeconds(0.3);
                actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                int plain = (int)BrokenNumbers(actor, target, gun)["attack"], before = observer.Shots.Count;
                row["labelWhenOrdered"] = ShotLabel(actor, target);
                QueueNatural(15);
                var order = new UnitAttack(target) { IsSingleAttack = true };
                actor.Commands.Run(order);
                yield return Until("the order to start", () => order.IsStarted || order.IsFinished, 10);
                row["startedBeforeTheMove"] = order.IsStarted && !order.IsActed;
                PlaceTarget(actor, target, 35d);
                double began = Now();
                yield return Until("the order to end", () => order.IsFinished || Now() > began + 6d, 30);
                CancelNatural();
                row["result"] = order.Result.ToString();
                row["shots"] = ShotRows(observer.Shots.Skip(before), plain);
                row["grit"] = Grit(actor);
                row["armed"] = LiveDeadeye(actor, intent).Length;
                row["round"] = ReachRounds(gun);
                row["standardActionUsed"] = actor.CombatState.Cooldown.StandardAction > 0f;
                Expect((bool)row["startedBeforeTheMove"], "the target did not move during the order");
                if (!armed) Expect(Line((JArray)row["shots"]) == "ordinary-6", "the shot at a target that moved was " + Line((JArray)row["shots"]));
                else Expect(!row["shots"].Any() && (int)row["grit"] == 1 && (int)row["armed"] == 1 && (string)row["round"] == "loaded" && !(bool)row["standardActionUsed"], "a shot that became too dear cost something");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // True Grit for Deadeye takes 1 grit off each shot, and still needs 1 grit in the pool.
            {
                JObject row = Row2(rows, "true grit");
                UnitEntityData actor = PriceDuel("PriceTrueGrit", 50d, 1, null, out UnitEntityData target);
                actor.Descriptor.AddFact(Blueprint<BlueprintFeature>("trueGrit"));
                ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                yield return GameSeconds(0.5);
                Fight(actor, target);
                foreach (var one in new[] { Tuple.Create(30d, 0), Tuple.Create(50d, 1) })
                {
                    PlaceTarget(actor, target, one.Item1);
                    SetGrit(actor, grit, 1);
                    JObject side = Row2(row, one.Item1 + " ft");
                    foreach (object wait in DeadeyeArm(actor, deadeye, intent, Row2(side, "deadeye"))) yield return wait;
                    side["label"] = ShotLabel(actor, target);
                    int before = observer.Shots.Count;
                    foreach (object wait in Shoot(actor, target, pistol, 15, Row2(side, "shot"), singleAttack: true)) yield return wait;
                    side["shots"] = ShotRows(observer.Shots.Skip(before), (int)BrokenNumbers(actor, target, pistol)["attack"]);
                    side["price"] = 1 - Grit(actor);
                    Expect((int)side["price"] == one.Item2 && (string)side["shots"][0]["defense"] == "touch", "True Grit at " + one.Item1 + " ft: " + side["price"] + " grit");
                }
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }
        }

        // ---- GS07-F: saves ----

        /// <summary>Two companions with a pistol each: one armed now, one with the state that older saves hold, which was paid for when armed.</summary>
        private IEnumerator<object> DeadeyeSaveArmed()
        {
            BlueprintAbility deadeye = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff intent = Blueprint<BlueprintBuff>("buff"), paid = Blueprint<BlueprintBuff>("paidBuff");
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            foreach (bool now in new[] { true, false })
            {
                UnitEntityData unit = StarterCompanion(Near(2f, now ? 0f : 2f));
                unit.IsBrainActive = false;
                unit.Descriptor.CustomName = now ? "KMG Armed" : "KMG Paid";
                unit.Descriptor.Stats.Wisdom.BaseValue = 20;
                Level(unit, Blueprint<BlueprintCharacterClass>("class"), null, 1);
                SetRounds(Equip(unit, Firearm("Pistol")), true);
                SetGrit(unit, grit, 3);
            }
            yield return GameSeconds(0.5);
            UnitEntityData armed = Named("KMG Armed"), older = Named("KMG Paid");
            foreach (object wait in DeadeyeArm(armed, deadeye, intent, Row2(Record, "deadeye"))) yield return wait;
            older.Descriptor.AddBuff(paid, older, TimeSpan.FromSeconds(6));
            yield return GameSeconds(1);
            Game.Instance.IsPaused = true;
            Record["armed"] = SavedDeadeye(armed);
            Record["paid"] = SavedDeadeye(older);
            Expect((int)Record["armed"]["unpaid"] == 1 && (int)Record["armed"]["paid"] == 0 && (int)Record["armed"]["grit"] == 3 && (int)Record["paid"]["paid"] == 1 && (int)Record["paid"]["unpaid"] == 0, "the two states to save were not prepared");
        }

        private static UnitEntityData Named(string name) => Game.Instance.Player.AllCharacters.Single(unit => unit.Descriptor.CustomName == name);

        private JObject SavedDeadeye(UnitEntityData unit)
        {
            Buff[] unpaid = LiveDeadeye(unit, Blueprint<BlueprintBuff>("buff")), paid = LiveDeadeye(unit, Blueprint<BlueprintBuff>("paidBuff"));
            return new JObject
            {
                ["unpaid"] = unpaid.Length, ["paid"] = paid.Length, ["grit"] = Grit(unit), ["secondsLeft"] = unpaid.Concat(paid).Select(buff => (double?)Math.Round(buff.TimeLeft.TotalSeconds, 2)).FirstOrDefault(),
                ["cancelOffered"] = unit.Descriptor.Abilities.GetAbility(CancelDeadeye()) != null, ["canArm"] = Available(unit, Blueprint<BlueprintAbility>("ability"))
            };
        }

        /// <summary>After a load both states are what was saved. The older one fires within its two increments for nothing; the new one pays.</summary>
        private IEnumerator<object> DeadeyeSaveLoaded()
        {
            BlueprintBuff intent = Blueprint<BlueprintBuff>("buff"), paid = Blueprint<BlueprintBuff>("paidBuff");
            Game.Instance.IsPaused = true;
            UnitEntityData armed = Named("KMG Armed"), older = Named("KMG Paid");
            Record["armed"] = SavedDeadeye(armed);
            Record["paid"] = SavedDeadeye(older);
            Expect((int)Record["armed"]["unpaid"] == 1 && (int)Record["armed"]["grit"] == 3 && (bool)Record["armed"]["cancelOffered"] && !(bool)Record["armed"]["canArm"] && (double)Record["armed"]["secondsLeft"] > 0d && (double)Record["armed"]["secondsLeft"] <= 5.1d,
                "the armed state changed in the save");
            Expect((int)Record["paid"]["paid"] == 1 && (int)Record["paid"]["unpaid"] == 0 && !(bool)Record["paid"]["canArm"] && (double)Record["paid"]["secondsLeft"] <= 5.1d, "the older paid state changed in the save");
            if (!ClearLine(54d / FeetPerMeter, true, out Vector3 from, out Vector3 to) && !ClearLine(54d / FeetPerMeter, false, out from, out to)) throw new InvalidOperationException("no lane of 50 ft");
            observer.ArmedState = intent;
            foreach (UnitEntityData unit in new[] { armed, older })
            {
                bool legacy = ReferenceEquals(unit, older);
                JObject row = Row2(Record, legacy ? "paid shot" : "armed shot");
                unit.IsBrainActive = false;
                unit.Position = from;
                UnitEntityData target = SpawnHostile(unit, to);
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.Dexterity.BaseValue = 10;
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                target.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, ModifierDescriptor.NaturalArmor);
                observer.Shooters.Add(unit);
                // The game's clock stands still from here to the roll, so the state can't run out first.
                PlaceTarget(unit, target, 50d);
                var far = new UnitAttack(target);
                far.Init(unit);
                row["reachFeet"] = Math.Round(ReachCommandWatch.EdgeFeet(far), 2);
                row["labelAt50"] = ShotLabel(unit, target);
                PlaceTarget(unit, target, 30d);
                row["labelAt30"] = ShotLabel(unit, target);
                ItemEntityWeapon pistol = unit.Body.PrimaryHand.MaybeWeapon;
                ShootByRule(unit, target, pistol, 15, row);
                row["left"] = LiveDeadeye(unit, intent).Length + LiveDeadeye(unit, paid).Length;
                Expect(row["roll"] != null && (string)row["roll"]["selected"] == "touch" && (int)row["left"] == 0 && (int)row["gritAfter"] - (int)row["gritBefore"] == (legacy ? 0 : -1), (legacy ? "the older paid state" : "the armed state") + " after the load: wrong defense, price or use");
                Expect(Close((double)row["reachFeet"], legacy ? 40d : 100d, 0.05), "the reach after the load is " + row["reachFeet"] + " ft");
                observer.Shooters.Remove(unit);
                foreach (object wait in EndDuel(target)) yield return wait;
            }
            Game.Instance.IsPaused = true;
        }

        /// <summary>Saved again after both were used: neither comes back.</summary>
        private IEnumerator<object> DeadeyeSaveSpent()
        {
            foreach (var one in new[] { Tuple.Create("KMG Armed", 2), Tuple.Create("KMG Paid", 3) })
            {
                JObject row = SavedDeadeye(Named(one.Item1));
                Record[one.Item1] = row;
                Expect((int)row["unpaid"] == 0 && (int)row["paid"] == 0 && (int)row["grit"] == one.Item2 && !(bool)row["cancelOffered"] && (bool)row["canArm"], one.Item1 + ": a used Deadeye came back, or the grit changed");
            }
            yield return null;
        }
    }
}
