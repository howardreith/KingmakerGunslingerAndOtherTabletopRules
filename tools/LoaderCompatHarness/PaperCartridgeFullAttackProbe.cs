using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Automatic Paper Cartridge reloads in a real full attack. A level-11 Gunslinger with one loaded early pistol, a free
    /// hand, Rapid Reload, Use Paper Cartridges and auto-use Reload Firearm gets one ordinary full-attack order, which the
    /// engine starts and runs. Only the d20 faces are chosen. Every reload commit is recorded with the shots made before it.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static UnitEntityData paperShooter;
        private static Func<int> paperShots;
        private static Func<JObject> paperStock;
        private static JArray paperCommits;

        // Runs inside the product's reload, so a fault of this recorder is written down and never thrown.
        private static void PaperCommit(UnitDescriptor __0, object __3, object __5, int __6, object __result)
        {
            if (paperShooter == null || __0 == null || !ReferenceEquals(__0.Unit, paperShooter)) return;
            var line = new JObject();
            paperCommits.Add(line);
            try { line.Merge(PaperCommitLine(__3, __5, __6, __result)); }
            catch (Exception exception) { line["recorderFault"] = exception.ToString(); }
        }

        private static JObject PaperCommitLine(object availability, object demand, int purpose, object result)
        {
            object plan = Member(availability, "Plan");
            return new JObject
            {
                ["action"] = plan == null ? null : Member(plan, "Action").ToString(),
                ["loadingHand"] = Member(availability, "HandDecision").ToString(),
                ["afterShots"] = paperShots(), ["frame"] = Time.frameCount, ["boundToOrder"] = demand != null,
                ["occasion"] = demand == null ? Enum.GetName(Product("KingmakerGunslinger.GunChemist.ReloadOccasion"), purpose) : Member(Member(demand, "Step"), "Occasion").ToString(),
                ["status"] = result == null ? null : Member(result, "Status").ToString(), ["ammunition"] = paperStock()
            };
        }

        private sealed class PaperCase
        {
            internal string Name;
            internal int Cartridges = 10, Shots, Reloads;
            internal bool AutoUse = true, KillAfterFirst, CancelAfterFirst;
            internal int[] Naturals = { 19, 19, 19 };
            internal string Condition = "Normal";
        }

        private IEnumerator<object> PaperCartridgeFullAttack()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["paperFullAttack"] = rows;
            var silenced = SilenceOthers();
            var hook = Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.PaperFullAttack");
            var commit = Product("KingmakerGunslinger.Reloading.ReloadTestMusketRuntime").GetMethods(Any)
                .Single(method => method.Name == "Commit" && method.GetParameters().Length == 7);
            hook.Patch(commit, null, new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("PaperCommit", Any)));
            try
            {
                foreach (PaperCase item in new[]
                {
                    new PaperCase { Name = "threeShots", Shots = 3, Reloads = 2 },
                    new PaperCase { Name = "autoUseOff", AutoUse = false, Shots = 1 },
                    new PaperCase { Name = "lastCartridge", Cartridges = 1, Shots = 2, Reloads = 1 },
                    new PaperCase { Name = "misfireBreaksPistol", Naturals = new[] { 19, 1, 19 }, Shots = 2, Reloads = 1, Condition = "Broken" },
                    new PaperCase { Name = "targetKilled", KillAfterFirst = true, Shots = 1 },
                    new PaperCase { Name = "orderCancelled", CancelAfterFirst = true }
                })
                {
                    PaperCase one = item;
                    foreach (object wait in Round2Step(one.Name, rows, () => PaperFullAttackCase(one, from, to, rows))) yield return wait;
                    Expect(rows[one.Name + "Fault"] == null, one.Name + ": " + rows[one.Name + "Fault"]);
                }
            }
            finally
            {
                paperShooter = null;
                hook.Unpatch(commit, Harmony12.HarmonyPatchType.Postfix, hook.Id);
                Restore(silenced);
            }
        }

        private IEnumerable<object> PaperFullAttackCase(PaperCase item, Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows[item.Name] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("PaperFullAttack", from, to, out UnitEntityData target, out ItemEntityWeapon pistol,
                out ItemEntityWeapon spare, 11);
            actor.Body.SecondaryHand.RemoveItem(false);
            spare.Dispose();
            AddFeat(actor, RapidReloadPistolChoice);
            PaperMode(actor, true);
            if (item.AutoUse) AutoUseReload(actor); else actor.AutoUseAbility = null;
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("[reload]");
            try
            {
                // Loose powder and balls are in reach, so that a fallback to them would show.
                ammunition.Exactly(5, 5, item.Cartridges);
                SetRounds(pistol, true);
                Fight(actor, target);
                yield return GameSeconds(0.3);
                int before = observer.Shots.Count, made = 0, presses = 0;
                paperCommits = new JArray();
                paperShots = () => observer.Shots.Count - before;
                paperStock = ammunition.Counts;
                paperShooter = actor;
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                actor.Commands.InterruptAll(true);
                JObject stock = ammunition.Counts();
                row["distanceFeet"] = Math.Round(actor.DistanceTo(target) * FeetPerMeter, 1);
                row["hostile"] = target.IsEnemy(actor);
                row["gameMode"] = Game.Instance.CurrentMode.ToString();
                row["turnBasedCombat"] = TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
                row["authorizedToFire"] = (bool)Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("MayFire", Any)
                    .Invoke(null, new object[] { actor });
                row["before"] = new JObject { ["weapon"] = FullState(pistol), ["ammunition"] = stock };
                var command = new UnitAttack(target) { ForceFullAttack = true };
                QueueNatural(item.Naturals[0]);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until(item.Name, () =>
                {
                    int now = observer.Shots.Count - before;
                    if (now != made)
                    {
                        made = now;
                        if (now == 1 && item.KillAfterFirst)
                        {
                            target.Descriptor.State.Immortality.Release();
                            target.Descriptor.Damage = target.Descriptor.Stats.HitPoints.ModifiedValue +
                                target.Descriptor.Stats.Constitution.ModifiedValue + 100;
                        }
                        if (now < item.Naturals.Length) QueueNatural(item.Naturals[now]);
                    }
                    if (item.CancelAfterFirst && made > 0 && !command.IsFinished)
                    {
                        // The game ignores a cancel while the shot's animation plays (UnitCommand.IsInterruptible), so the player's
                        // Stop is pressed again until the game takes it. Nothing may be fired, reloaded or spent after that.
                        actor.Commands.InterruptAll(true);
                        presses++;
                        if (command.IsFinished) row["cancel"] = new JObject { ["presses"] = presses, ["shots"] = observer.Shots.Count - before,
                            ["reloads"] = paperCommits.Count, ["ammunition"] = ammunition.Counts(), ["result"] = command.Result.ToString() };
                    }
                    return command.IsFinished || Now() > started + 14d;
                }, 60);
                row["commandStarted"] = command.IsStarted;
                row["commandFinished"] = command.IsFinished;
                row["commandResult"] = command.Result.ToString();
                row["plannedAttacks"] = command.AllAttacks.Count;
                row["cooldownsWhenOrderEnded"] = new JObject { ["standard"] = actor.CombatState.Cooldown.StandardAction,
                    ["move"] = actor.CombatState.Cooldown.MoveAction, ["swift"] = actor.CombatState.Cooldown.SwiftAction };
                row["shotsWhenOrderEnded"] = observer.Shots.Count - before;
                // Late effects of the ended order would show here. Reloads outside the order are kept apart.
                yield return GameSeconds(2.0);
                CancelNatural();
                paperShooter = null;
                row["commits"] = paperCommits;
                row["shots"] = new JArray(observer.Shots.Skip(before).Select(shot => new JObject
                {
                    ["hand"] = Hand(actor, shot.Key.Weapon), ["samePistol"] = ReferenceEquals(shot.Key.Weapon, pistol),
                    ["sameTarget"] = ReferenceEquals(shot.Key.Target, target), ["natural"] = (int)shot.Key.Roll,
                    ["result"] = shot.Key.Result.ToString()
                }));
                row["after"] = new JObject { ["weapon"] = FullState(pistol), ["ammunition"] = ammunition.Counts() };
                row["targetDead"] = target.Descriptor.State.IsDead;
                row["productLog"] = log.Lines;
                JudgePaperCase(item, row);
            }
            finally
            {
                paperShooter = null;
                CancelNatural();
                log.Dispose();
                ammunition.Dispose();
                if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                pistol.Dispose();
                ReleaseWitness(actor, target);
            }
            yield return GameSeconds(0.3);
        }

        private void JudgePaperCase(PaperCase item, JObject row)
        {
            var shots = (JArray)row["shots"];
            JObject[] commits = ((JArray)row["commits"]).OfType<JObject>().ToArray();
            JObject[] inline = commits.Where(value => (bool)value["boundToOrder"]).ToArray();
            JObject[] later = commits.Where(value => !(bool)value["boundToOrder"]).ToArray();
            Func<string, int> spent = kind => (int)row["before"]["ammunition"][kind] - (int)row["after"]["ammunition"][kind];
            Action<bool, string> check = (passed, text) => Expect(passed, item.Name + ": " + text);
            check((bool)row["hostile"] && (bool)row["authorizedToFire"] && (bool)row["commandStarted"] && (int)row["plannedAttacks"] == 3,
                "the engine did not start a three-attack order by an authorized shooter on an enemy");
            check((bool)row["commandFinished"], "the order did not end");
            int expectedShots = item.Shots, expectedReloads = item.Reloads, expectedRounds = 0;
            if (item.CancelAfterFirst)
            {
                JToken cancel = row["cancel"];
                check(cancel != null, "the game never took the cancel");
                if (cancel == null) return;
                expectedShots = (int)cancel["shots"];
                expectedReloads = (int)cancel["reloads"];
                // Taken before the third shot; a reload already made stays in the pistol and stays paid.
                check(expectedShots < 3 && (expectedReloads == expectedShots || expectedReloads == expectedShots - 1) &&
                    (string)cancel["result"] == "Interrupt" && JToken.DeepEquals(cancel["ammunition"], row["after"]["ammunition"]),
                    "the cancel did not stop the order at once: " + cancel.ToString(Newtonsoft.Json.Formatting.None));
                expectedRounds = expectedReloads == expectedShots ? 1 : 0;
            }
            check(shots.Count == expectedShots && (int)row["shotsWhenOrderEnded"] == expectedShots, "expected " + expectedShots + " shots, saw " + shots.Count);
            check(shots.All(shot => (bool)shot["samePistol"] && (bool)shot["sameTarget"] && (string)shot["hand"] == "primary"),
                "a shot came from another hand, pistol or target");
            // shot, reload, shot, reload, shot: the n-th reload of the order follows exactly n shots and takes one cartridge.
            check(inline.Length == expectedReloads && inline.Select((value, index) => (string)value["status"] == "Loaded" &&
                (string)value["occasion"] == "Inline" && (string)value["action"] == "Free" && (string)value["loadingHand"] == "FreeHand" && (int)value["afterShots"] == index + 1 &&
                (int)value["ammunition"]["paperCartridges"] == item.Cartridges - index - 1).All(ok => ok),
                "expected " + expectedReloads + " free reloads between shots, one cartridge each: " + row["commits"].ToString(Newtonsoft.Json.Formatting.None));
            check(later.Length == 0, "a reload was made outside the order: " + row["commits"].ToString(Newtonsoft.Json.Formatting.None));
            check(spent("paperCartridges") == expectedReloads && spent("blackPowder") == 0 && spent("leadBalls") == 0,
                "cartridges spent " + spent("paperCartridges") + ", powder " + spent("blackPowder") + ", balls " + spent("leadBalls"));
            JToken state = row["after"]["weapon"];
            check((int?)state["loadedRounds"] == expectedRounds && (string)state["condition"] == item.Condition,
                "the pistol ended as " + state.ToString(Newtonsoft.Json.Formatting.None));
            if (item.KillAfterFirst) check((bool)row["targetDead"], "the target did not die");
        }
    }
}
