using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Automatic Paper Cartridge reloads in a real full attack. A level-11 Gunslinger with one loaded early pistol, a free
    /// hand, Rapid Reload, Use Paper Cartridges and auto-use Reload Firearm gets one ordinary full-attack order, which the
    /// engine starts and runs. The test chooses the d20 faces; in two controls it also kills the target or presses Stop after
    /// the first shot. Every shot, reload commit and action charge of the shooter is recorded with the order it belongs to.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static UnitEntityData paperShooter;
        private static Func<int> paperShots;
        private static Func<JObject> paperStock;
        private static JArray paperCommits, paperCharges;
        private static UnitAttack paperOrder;
        private static Dictionary<RuleAttackWithWeapon, KeyValuePair<UnitAttack, int>> paperAttacks;
        private ProductLogTap paperLog;
        private UnitEntityData[] paperUnits;
        private bool paperBreakRelease, paperBreakReader, paperForgetOne;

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
                ["afterShots"] = paperShots(), ["frame"] = Time.frameCount,
                ["ofThisOrder"] = demand != null && paperOrder != null && ReferenceEquals(Member(demand, "Command"), paperOrder),
                ["forAttackIndex"] = demand == null ? null : (JToken)(int)Member(Member(demand, "Step"), "_ordinal"),
                ["occasion"] = demand == null ? Enum.GetName(Product("KingmakerGunslinger.GunChemist.ReloadOccasion"), purpose) : Member(Member(demand, "Step"), "Occasion").ToString(),
                ["status"] = result == null ? null : Member(result, "Status").ToString(), ["ammunition"] = paperStock()
            };
        }

        // The engine's own trigger of one attack of an order: which order, and which of its planned attacks.
        private static void PaperAttackTriggered(UnitAttack __instance)
        {
            if (paperShooter != null && ReferenceEquals(__instance.Executor, paperShooter) && __instance.LastAttackRule != null)
                paperAttacks[__instance.LastAttackRule] = new KeyValuePair<UnitAttack, int>(__instance, __instance.GetAttackIndex());
        }

        private static JArray PaperCooldowns()
        {
            var cooldown = paperShooter.CombatState.Cooldown;
            return new JArray(cooldown.StandardAction, cooldown.MoveAction, cooldown.SwiftAction);
        }

        // The engine's own payment for a command of the shooter.
        private static void PaperChargeBefore(UnitCommand __0, out JObject __state)
        {
            __state = paperShooter == null || !ReferenceEquals(__0.Executor, paperShooter) ? null : new JObject
            {
                ["command"] = __0.GetType().Name, ["ofThisOrder"] = ReferenceEquals(__0, paperOrder), ["type"] = __0.Type.ToString(),
                ["inCombat"] = paperShooter.IsInCombat, ["ignoresCooldown"] = __0.IsIgnoreCooldown, ["secondsSinceStart"] = __0.TimeSinceStart,
                ["before"] = PaperCooldowns()
            };
        }

        private static void PaperChargeAfter(JObject __state)
        {
            if (__state == null) return;
            __state["after"] = PaperCooldowns();
            paperCharges.Add(__state);
        }

        private static IEnumerable<KeyValuePair<MethodInfo, string[]>> PaperReaders()
        {
            yield return new KeyValuePair<MethodInfo, string[]>(Product("KingmakerGunslinger.Reloading.ReloadTestMusketRuntime").GetMethods(Any)
                .Single(method => method.Name == "Commit" && method.GetParameters().Length == 7), new[] { null, "PaperCommit" });
            yield return new KeyValuePair<MethodInfo, string[]>(typeof(UnitAttack).GetMethod("TriggerAttackRule", Any), new[] { null, "PaperAttackTriggered" });
            yield return new KeyValuePair<MethodInfo, string[]>(typeof(UnitActionController).GetMethod("UpdateCooldowns", Any), new[] { "PaperChargeBefore", "PaperChargeAfter" });
        }

        private const string PaperHook = "KmgLoaderCompatHarness.PaperFullAttack";

        private static bool PaperReadersAttached()
        {
            var hook = Harmony12.HarmonyInstance.Create(PaperHook);
            var patched = new HashSet<MethodBase>(hook.GetPatchedMethods());
            return PaperReaders().Any(reader => patched.Contains(reader.Key) && hook.GetPatchInfo(reader.Key).Owners.Contains(PaperHook));
        }

        private sealed class PaperCase
        {
            internal string Name;
            internal int Cartridges = 10, Shots, Reloads;
            internal bool AutoUse = true, KillAfterFirst, CancelAfterFirst;
            internal int[] Naturals = { 19, 19, 19 };
            internal string Condition = "Normal", Result = "Success";
        }

        private IEnumerator<object> PaperCartridgeFullAttack()
        {
            var rows = new JObject();
            Record["paperFullAttack"] = rows;
            return PaperCases(tentacles, rows, new[]
            {
                new PaperCase { Name = "threeShots", Shots = 3, Reloads = 2 },
                new PaperCase { Name = "autoUseOff", AutoUse = false, Shots = 1 },
                new PaperCase { Name = "lastCartridge", Cartridges = 1, Shots = 2, Reloads = 1 },
                new PaperCase { Name = "misfireBreaksPistol", Naturals = new[] { 19, 1, 19 }, Shots = 2, Reloads = 1, Condition = "Broken" },
                new PaperCase { Name = "targetKilledByTheTest", KillAfterFirst = true, Shots = 1, Result = "Interrupt" },
                new PaperCase { Name = "orderCancelledByTheTest", CancelAfterFirst = true, Result = "Interrupt" }
            });
        }

        // Everything taken from the game is held by the owner before it is taken, each on its own. So it is given back on every way out,
        // also when the harness abandons the script between two steps, and a release that fails is reported and stops no other.
        private IEnumerator<object> PaperCases(OwnedResources owned, JObject rows, PaperCase[] cases)
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = new List<UnitEntityData>();
            var hook = Harmony12.HarmonyInstance.Create(PaperHook);
            var readers = PaperReaders().ToArray();
            using (owned.Hold("silenced brains", () =>
            {
                // The control: one creature is forgotten and nothing is said. Only the comparison afterwards can see it.
                if (paperForgetOne) silenced.RemoveAt(0);
                Restore(silenced);
            }))
            using (owned.Hold("commit reader", () =>
            {
                hook.Unpatch(readers[0].Key, Harmony12.HarmonyPatchType.All, PaperHook);
                if (paperBreakReader) throw new InvalidOperationException("not expected by the test");
            }))
            using (owned.Hold("attack reader", () => hook.Unpatch(readers[1].Key, Harmony12.HarmonyPatchType.All, PaperHook)))
            using (owned.Hold("charge reader", () => hook.Unpatch(readers[2].Key, Harmony12.HarmonyPatchType.All, PaperHook)))
            {
                SilenceOthers(silenced);
                Func<string, Harmony12.HarmonyMethod> reader = name => name == null ? null : new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod(name, Any));
                foreach (var one in readers) hook.Patch(one.Key, reader(one.Value[0]), reader(one.Value[1]));
                foreach (PaperCase item in cases)
                {
                    PaperCase one = item;
                    foreach (object wait in Round2Step(one.Name, rows, () => PaperFullAttackCase(owned, one, from, to, rows))) yield return wait;
                    Expect(rows[one.Name + "Fault"] == null, one.Name + ": " + rows[one.Name + "Fault"]);
                }
            }
        }

        private IEnumerable<object> PaperFullAttackCase(OwnedResources owned, PaperCase item, Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows[item.Name] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = null, target = null;
            ItemEntityWeapon pistol = null, spare = null;
            AmmunitionScope ammunition = null;
            ProductLogTap log = null;
            using (owned.Hold("shooter and target", () => { if (actor != null && target != null) ReleaseWitness(actor, target); }))
            using (owned.Hold("pistol", () =>
            {
                if (pistol == null) return;
                if (ReferenceEquals(actor.Body.PrimaryHand.MaybeItem, pistol)) actor.Body.PrimaryHand.RemoveItem(false);
                pistol.Dispose();
            }))
            using (owned.Hold("product log", () => { if (log != null) log.Dispose(); }))
            using (owned.Hold("a release that is made to fail", () => { if (paperBreakRelease) throw new InvalidOperationException("made to fail by the test"); }))
            using (owned.Hold("ammunition", () => { if (ammunition != null) ammunition.Dispose(); }))
            using (owned.Hold("forced roll and readers' target", () => { paperShooter = null; paperOrder = null; CancelNatural(); }))
            {
                actor = DualWitness("PaperFullAttack", from, to, out target, out pistol, out spare, 11);
                paperUnits = new[] { actor, target };
                actor.Body.SecondaryHand.RemoveItem(false);
                spare.Dispose();
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                if (item.AutoUse) AutoUseReload(actor); else actor.AutoUseAbility = null;
                ammunition = new AmmunitionScope();
                log = paperLog = new ProductLogTap("[reload]");
                // Loose powder and balls are in reach, so that a fallback to them would show.
                ammunition.Exactly(5, 5, item.Cartridges);
                SetRounds(pistol, true);
                Fight(actor, target);
                yield return GameSeconds(0.3);
                int before = observer.Shots.Count, made = 0, presses = 0;
                paperCommits = new JArray();
                paperCharges = new JArray();
                paperAttacks = new Dictionary<RuleAttackWithWeapon, KeyValuePair<UnitAttack, int>>();
                paperShots = () => observer.Shots.Count - before;
                paperStock = ammunition.Counts;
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
                paperOrder = command;
                paperShooter = actor;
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
                            // Not a kill by the shot: the test takes the protection away and sets lethal damage.
                            target.Descriptor.State.Immortality.Release();
                            target.Descriptor.Damage = target.Descriptor.Stats.HitPoints.ModifiedValue +
                                target.Descriptor.Stats.Constitution.ModifiedValue + 100;
                            row["forcedByTheTest"] = "lethal damage set on the target after the first roll";
                        }
                        if (now < item.Naturals.Length) QueueNatural(item.Naturals[now]);
                    }
                    if (item.CancelAfterFirst && made > 0 && !command.IsFinished)
                    {
                        // The game ignores a cancel while the shot's animation plays (UnitCommand.IsInterruptible), so the player's
                        // Stop is given again each frame until the game takes it. Nothing may be fired, reloaded or spent after that.
                        actor.Commands.InterruptAll(true);
                        presses++;
                        row["forcedByTheTest"] = "the order is interrupted each frame after the first roll";
                        if (command.IsFinished) row["cancel"] = new JObject { ["presses"] = presses, ["shots"] = observer.Shots.Count - before,
                            ["reloads"] = paperCommits.Count, ["ammunition"] = ammunition.Counts(), ["result"] = command.Result.ToString() };
                    }
                    return command.IsFinished || Now() > started + 14d;
                }, 60);
                row["commandStarted"] = command.IsStarted;
                row["commandFinished"] = command.IsFinished;
                row["commandResult"] = command.Result.ToString();
                row["plannedAttacks"] = command.AllAttacks.Count;
                row["attackIndexWhenOrderEnded"] = command.GetAttackIndex();
                row["cooldownsWhenOrderEnded"] = PaperCooldowns();
                row["shotsWhenOrderEnded"] = observer.Shots.Count - before;
                // Late effects of the ended order would show here. Reloads and payments outside the order are kept apart.
                yield return GameSeconds(2.0);
                CancelNatural();
                paperShooter = null;
                row["commits"] = paperCommits;
                row["charges"] = paperCharges;
                row["shots"] = new JArray(observer.Shots.Skip(before).Select(shot =>
                {
                    RuleAttackWithWeapon rule = shot.Key.RuleAttackWithWeapon;
                    KeyValuePair<UnitAttack, int> attack = rule != null && paperAttacks.ContainsKey(rule) ? paperAttacks[rule] : default(KeyValuePair<UnitAttack, int>);
                    return new JObject
                    {
                        ["hand"] = Hand(actor, shot.Key.Weapon), ["samePistol"] = ReferenceEquals(shot.Key.Weapon, pistol),
                        ["sameTarget"] = ReferenceEquals(shot.Key.Target, target), ["natural"] = (int)shot.Key.Roll,
                        ["ofThisOrder"] = attack.Key != null && ReferenceEquals(attack.Key, command),
                        ["attackIndex"] = attack.Key == null ? null : (JToken)attack.Value, ["result"] = shot.Key.Result.ToString()
                    };
                }));
                row["after"] = new JObject { ["weapon"] = FullState(pistol), ["ammunition"] = ammunition.Counts() };
                row["targetDead"] = target.Descriptor.State.IsDead;
                row["productLog"] = log.Lines;
                foreach (string fault in PaperFaults(item, row)) findings.Add(item.Name + ": " + fault);
                if (item.Name == "threeShots") row["alteredCopies"] = PaperAlteredCopies(item, row);
            }
            yield return GameSeconds(0.3);
        }

        /// <summary>
        /// The same verdict on altered copies of the recorded three-shot row, each with one thing wrong. These are made by the test, not
        /// by the game. Every one has to be refused.
        /// </summary>
        private JObject PaperAlteredCopies(PaperCase item, JObject row)
        {
            var copies = new JObject();
            foreach (var change in new Dictionary<string, Action<JObject>>
            {
                ["the order is never paid for"] = copy => copy["charges"] = new JArray(),
                ["the payment leaves the cooldown as it was"] = copy => copy["charges"][0]["after"] = copy["charges"][0]["before"].DeepClone(),
                ["a second action is paid"] = copy => ((JArray)copy["charges"]).Add(copy["charges"][0].DeepClone()),
                ["the second attack is made twice, the third never"] = copy => copy["shots"][2]["attackIndex"] = 1,
                ["a shot belongs to another order"] = copy => copy["shots"][1]["ofThisOrder"] = false,
                ["a reload belongs to another order"] = copy => copy["commits"][1]["ofThisOrder"] = false,
                ["a reload is made for the wrong attack"] = copy => copy["commits"][1]["forAttackIndex"] = 1,
                ["the order does not succeed"] = copy => copy["commandResult"] = "Interrupt"
            })
            {
                var copy = (JObject)row.DeepClone();
                change.Value(copy);
                string[] faults = PaperFaults(item, copy).ToArray();
                copies[change.Key] = new JArray(faults);
                Expect(faults.Length != 0, "the verdict accepts a copy in which " + change.Key);
            }
            return copies;
        }

        private static List<string> PaperFaults(PaperCase item, JObject row)
        {
            var faults = new List<string>();
            var shots = (JArray)row["shots"];
            JObject[] commits = ((JArray)row["commits"]).OfType<JObject>().ToArray();
            JObject[] own = commits.Where(value => (bool)value["ofThisOrder"]).ToArray();
            JObject[] other = commits.Where(value => !(bool)value["ofThisOrder"]).ToArray();
            var charges = (JArray)row["charges"];
            Func<string, int> spent = kind => (int)row["before"]["ammunition"][kind] - (int)row["after"]["ammunition"][kind];
            Func<JToken, string> line = value => value.ToString(Newtonsoft.Json.Formatting.None);
            Action<bool, string> check = (passed, text) => { if (!passed) faults.Add(text); };
            check((bool)row["hostile"] && (bool)row["authorizedToFire"] && (bool)row["commandStarted"] && (int)row["plannedAttacks"] == 3,
                "the engine did not start a three-attack order by an authorized shooter on an enemy");
            check((bool)row["commandFinished"] && (string)row["commandResult"] == item.Result, "the order ended as " + row["commandResult"] + ", expected " + item.Result);
            int expectedShots = item.Shots, expectedReloads = item.Reloads, expectedRounds = 0;
            if (item.CancelAfterFirst)
            {
                JToken cancel = row["cancel"];
                check(cancel != null, "the game never took the cancel");
                if (cancel == null) return faults;
                expectedShots = (int)cancel["shots"];
                expectedReloads = (int)cancel["reloads"];
                // Taken before the third shot; a reload already made stays in the pistol and stays paid.
                check(expectedShots < 3 && (expectedReloads == expectedShots || expectedReloads == expectedShots - 1) &&
                    (string)cancel["result"] == "Interrupt" && JToken.DeepEquals(cancel["ammunition"], row["after"]["ammunition"]),
                    "the cancel did not stop the order at once: " + line(cancel));
                expectedRounds = expectedReloads == expectedShots ? 1 : 0;
            }
            check(shots.Count == expectedShots && (int)row["shotsWhenOrderEnded"] == expectedShots, "expected " + expectedShots + " shots, saw " + shots.Count);
            check(shots.All(shot => (bool)shot["samePistol"] && (bool)shot["sameTarget"] && (string)shot["hand"] == "primary"),
                "a shot came from another hand, pistol or target");
            check(shots.Select((shot, index) => (bool)shot["ofThisOrder"] && (int?)shot["attackIndex"] == index).All(ok => ok) &&
                (int)row["attackIndexWhenOrderEnded"] == expectedShots, "the shots are not the order's planned attacks, each once and in turn: " + line(shots));
            // shot, reload, shot, reload, shot: the n-th reload of the order follows exactly n shots, is for the next attack and takes one cartridge.
            check(own.Length == expectedReloads && own.Select((value, index) => (string)value["status"] == "Loaded" &&
                (string)value["occasion"] == "Inline" && (string)value["action"] == "Free" && (string)value["loadingHand"] == "FreeHand" &&
                (int)value["afterShots"] == index + 1 && (int?)value["forAttackIndex"] == index + 1 &&
                (int)value["ammunition"]["paperCartridges"] == item.Cartridges - index - 1).All(ok => ok),
                "expected " + expectedReloads + " free reloads of this order between its shots, one cartridge each: " + line(row["commits"]));
            check(other.Length == 0, "a reload was made outside the order: " + line(row["commits"]));
            // The engine charges a command once, when it acts: a full attack in real time costs the six seconds of a standard action.
            check(charges.Count == 1 && charges.All(value => (bool)value["ofThisOrder"] && (string)value["type"] == "Standard" && (bool)value["inCombat"] &&
                !(bool)value["ignoresCooldown"] && (float)value["before"][0] < 0.001f &&
                Math.Abs((float)value["after"][0] - (6f - (float)value["secondsSinceStart"])) < 0.001f &&
                JToken.DeepEquals(value["before"][1], value["after"][1]) && JToken.DeepEquals(value["before"][2], value["after"][2])),
                "the shooter did not pay for exactly this one order: " + line(charges));
            check(spent("paperCartridges") == expectedReloads && spent("blackPowder") == 0 && spent("leadBalls") == 0,
                "cartridges spent " + spent("paperCartridges") + ", powder " + spent("blackPowder") + ", balls " + spent("leadBalls"));
            JToken state = row["after"]["weapon"];
            check((int?)state["loadedRounds"] == expectedRounds && (string)state["condition"] == item.Condition, "the pistol ended as " + line(state));
            if (item.KillAfterFirst) check((bool)row["targetDead"], "the target did not die");
            return faults;
        }

        /// <summary>
        /// The script above, abandoned after its first shot as the harness does on a timeout: once as it is, and once with a release that is
        /// made to fail. Each time everything it held has to be given back, and the failing release has to be reported. The step can also ask
        /// for a failure that this check does not expect: "timeout" abandons this check as well, while the script still waits, and "release"
        /// adds it to the failure that is expected. Either way the harness itself has to report it and may start no further step.
        /// </summary>
        private IEnumerator<object> PaperCartridgeAbandoned()
        {
            const string expectedFailure = "a release that is made to fail: InvalidOperationException: made to fail by the test";
            string fault;
            if (!ids.TryGetValue("fault", out fault)) fault = null;
            if (fault != null && fault != "timeout" && fault != "release" && fault != "kept") throw new InvalidOperationException("unknown fault " + fault);
            var rows = new JObject();
            Record["paperAbandoned"] = rows;
            foreach (bool breakRelease in fault == null ? new[] { false, true } : new[] { fault == "release" })
            {
                var row = new JObject();
                rows[fault != null ? "unexpected failure, " + fault : breakRelease ? "one release made to fail" : "abandoned"] = row;
                var owned = new OwnedResources();
                AmmunitionScope stock = new AmmunitionScope();
                JObject before = stock.Counts();
                UnitEntityData[] awake = Game.Instance.State.Units.Where(unit => unit != null && unit.IsBrainActive).ToArray();
                paperUnits = null;
                row["awakeBefore"] = awake.Length;
                row["ammunitionBefore"] = before;
                Func<JObject> state = () => new JObject
                {
                    ["ammunition"] = stock.Counts(), ["readersAttached"] = PaperReadersAttached(), ["awake"] = awake.Count(unit => unit.IsBrainActive),
                    ["held"] = owned.Count, ["shooterFollowed"] = paperShooter != null,
                    ["unitsLeft"] = (paperUnits ?? new UnitEntityData[0]).Count(unit => spawned.Contains(unit) || Game.Instance.State.Units.Contains(unit)),
                    ["forcedRollLeft"] = ProductStatic("KingmakerGunslinger.Misfires.FirearmMisfireRuntime", "PendingForcedNaturalRoll") != null
                };
                Func<JToken, bool> givenBack = now => JToken.DeepEquals(now["ammunition"], before) && !(bool)now["readersAttached"] && (int)now["awake"] == awake.Length &&
                    (int)now["held"] == 0 && !(bool)now["shooterFollowed"] && (int)now["unitsLeft"] == 0 && !(bool)now["forcedRollLeft"];
                IEnumerator<object> script = PaperCases(owned, new JObject(), new[] { new PaperCase { Name = "threeShots", Shots = 3, Reloads = 2 } });
                List<string> failures = null, unexpected = null;
                try
                {
                    bool more;
                    while (more = script.MoveNext())
                    {
                        // The script waits for its whole order at once, so its wait also has to end at the first shot.
                        Func<bool> waits = pending;
                        if (waits != null) pending = () => paperShooter != null && paperShots() > 0 || waits();
                        yield return script.Current;
                        if (paperShooter != null && paperShots() > 0) break;
                    }
                    JObject held = state();
                    held["stillRunning"] = more;
                    held["shots"] = paperShots();
                    row["whenAbandoned"] = held;
                    paperBreakRelease = breakRelease;
                    paperBreakReader = fault == "timeout" || fault == "release";
                    paperForgetOne = fault == "kept";
                    // The harness ends this check here, at the time limit of its step.
                    if (fault == "timeout") yield return Until("the time limit of the step", () => false, 3600);
                }
                finally
                {
                    // Also the way out if this check itself is abandoned. What is not expected goes to the owner that the harness releases.
                    unexpected = ProbeCleanup.EndNested(ref script, owned, tentacles, breakRelease ? expectedFailure : null, out failures);
                    paperBreakRelease = paperBreakReader = paperForgetOne = false;
                    row["report"] = new JObject { ["failures"] = new JArray(failures.Cast<object>().ToArray()), ["unexpected"] = new JArray(unexpected.Cast<object>().ToArray()) };
                    if (fault == "timeout" || fault == "release")
                    {
                        string rest;
                        try
                        {
                            row["afterRelease"] = state();
                            rest = givenBack(row["afterRelease"]) ? "everything was given back all the same" : "something was not given back";
                        }
                        catch (Exception exception) { rest = "the state cannot be read: " + exception.Message; }
                        tentacles.Report("control: " + rest);
                    }
                }
                // Nothing more is done with a game in which something may be left.
                if (unexpected.Count != 0) throw new InvalidOperationException("the abandoned script could not give everything back: " + string.Join("; ", unexpected.ToArray()));
                int lines = paperLog.Lines.Count;
                Debug.Log("[KMG] [reload] line of the abandonment check; no reader may be left to note it");
                yield return GameSeconds(0.5);
                string left;
                try
                {
                    JObject after = state();
                    after["logLinesNoted"] = paperLog.Lines.Count - lines;
                    row["after"] = after;
                    left = givenBack(after) && (int)after["logLinesNoted"] == 0 ? null : "something was not given back: " + after.ToString(Newtonsoft.Json.Formatting.None);
                }
                catch (Exception exception) { left = "the state cannot be read: " + exception.Message; }
                // No release said so, but something is left or nobody knows. That is a failed release as well: the harness stops here.
                if (left != null)
                {
                    tentacles.Report("control: " + left);
                    throw new InvalidOperationException(rows.Properties().Last().Name + ": " + left);
                }
                JToken then = row["whenAbandoned"];
                string name = breakRelease ? "one release made to fail: " : "abandoned: ";
                Expect((bool)then["stillRunning"] && (int)then["shots"] == 1 && (bool)then["readersAttached"] && (int)then["awake"] == 0 && awake.Length > 0 &&
                    (int)then["ammunition"]["paperCartridges"] == 10 && !JToken.DeepEquals(then["ammunition"], before) && (int)then["unitsLeft"] == 2,
                    name + "the script did not hold everything when it was abandoned");
                Expect(breakRelease ? failures.Count == 1 && failures[0] == expectedFailure : failures.Count == 0,
                    name + "the clean-up reported " + row["report"].ToString(Newtonsoft.Json.Formatting.None));
            }
        }
    }
}
