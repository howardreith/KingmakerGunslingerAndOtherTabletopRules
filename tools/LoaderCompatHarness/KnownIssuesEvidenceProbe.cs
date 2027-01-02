using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Enums;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Observations for known issues that need a decision or only a check. Each script records values and judges its own
    /// fixture; it does not say what the right rule is.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>Every other creature stands still until this is given back. The way back exists before the first one is touched.</summary>
        private IDisposable QuietArea()
        {
            var silenced = new List<UnitEntityData>();
            IDisposable held = tentacles.Hold("silenced brains", () => Restore(silenced));
            try { SilenceOthers(silenced); }
            catch { held.Dispose(); throw; }
            return held;
        }

        /// <summary>At the end of the block these leave the fight, whatever ended it.</summary>
        private IDisposable HoldFight(Func<IEnumerable<UnitEntityData>> units)
        {
            return tentacles.Hold("the fight", () =>
            {
                foreach (UnitEntityData unit in units().Where(unit => unit != null)) unit.CombatState.LeaveCombat();
                Game.Instance.Player.UpdateIsInCombat();
            });
        }

        /// <summary>Everyone leaves the fight and stays out of it: the game itself keeps such units out of combat (IsIgnoredByCombat).</summary>
        private IEnumerable<object> EndFight(string what, List<UnitEntityData> kept)
        {
            Game game = Game.Instance;
            foreach (UnitEntityData unit in kept) unit.Descriptor.State.IsIgnoredByCombat.Retain();
            yield return Until("the end of the fight before " + what, () =>
            {
                foreach (UnitEntityData unit in game.State.Units.Where(unit => unit.CombatState.IsInCombat).ToArray()) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                return !game.Player.IsInCombat;
            }, 20);
        }

        /// <summary>A player's attack order, through the same calls as a click. After a misfire only such an order makes the character shoot on.</summary>
        private static UnitCommand PlayerAttack(UnitEntityData actor, UnitEntityData target, Action<UnitCommand> ready = null)
        {
            Type orders = Product("KingmakerGunslinger.Firing.NativeFirearmAttackOrder");
            var command = (UnitCommand)orders.GetMethod("CreateAttack", Any).Invoke(null, new object[] { actor, target });
            if (command == null) return null;
            if (ready != null) ready(command);
            object invocation = orders.GetMethod("BeginInput", Any).Invoke(null, null);
            orders.GetMethod("Submit", Any).Invoke(null, new[] { actor.Commands, command, invocation });
            orders.GetMethod("CompleteInput", Any).Invoke(null, new[] { invocation });
            orders.GetMethod("EndInput", Any).Invoke(null, new[] { invocation });
            return command;
        }

        // ---- a script that is ended on purpose ----

        private static class KnownIssueWatch { internal static JObject Before, AtFault; }

        /// <summary>"setup": the script throws right after it silenced the others. "timeout": an active case waits without an end.</summary>
        private string KnownIssueFault { get { string value; return ids.TryGetValue("fault", out value) ? value : null; } }

        private JObject KnownIssueState()
        {
            Game game = Game.Instance;
            UnitEntityData main = game.Player.MainCharacter.Value;
            System.Reflection.FieldInfo listeners = typeof(Application).GetField("s_LogCallbackHandler", Any);
            if (listeners == null) throw new MissingFieldException("Application", "s_LogCallbackHandler");
            var log = (Delegate)listeners.GetValue(null);
            UnitEntityData[] units = game.State.Units.Where(unit => unit != null).ToArray();
            return new JObject
            {
                ["ammunition"] = new AmmunitionScope().Counts(), ["partyInCombat"] = game.Player.IsInCombat, ["logReaders"] = log == null ? 0 : log.GetInvocationList().Count(one => one.Target is ProductLogTap),
                ["hands"] = new JArray(main.Body.PrimaryHand.MaybeItem?.Blueprint.name, main.Body.SecondaryHand.MaybeItem?.Blueprint.name), ["baseAttack"] = main.Stats.BaseAttackBonus.BaseValue,
                ["otherAttackBonus"] = main.Stats.AdditionalAttackBonus.BaseValue, ["autoUse"] = main.AutoUseAbility?.Blueprint?.name,
                ["facts"] = new JArray(main.Descriptor.Abilities.RawFacts.Cast<Kingmaker.Blueprints.Facts.Fact>().Concat(main.Descriptor.Progression.Features.RawFacts).Concat(main.Descriptor.ActivatableAbilities.RawFacts)
                    .Select(fact => fact.Blueprint.name).OrderBy(name => name, StringComparer.Ordinal).Cast<object>().ToArray()),
                ["units"] = new JArray(units.Select(unit => unit.UniqueId).Concat(game.EntityCreator.CreationQueue.Where(entry => entry.Entity != null).Select(entry => entry.Entity.UniqueId)).Distinct().Cast<object>().ToArray()),
                ["silenced"] = new JArray(units.Where(unit => !unit.IsBrainActive).Select(unit => unit.UniqueId).Cast<object>().ToArray())
            };
        }

        /// <summary>The step after a script that was ended on purpose: everything it had changed has to be as before.</summary>
        private IEnumerator<object> KnownIssueLeft()
        {
            JObject before = KnownIssueWatch.Before, dirty = KnownIssueWatch.AtFault, now = KnownIssueState();
            Record["before"] = before;
            Record["atFault"] = dirty;
            Record["now"] = now;
            Expect(before != null && dirty != null, "the fault was not reached");
            if (before == null || dirty == null) yield break;
            Record["changedAtTheFault"] = new JArray(dirty.Properties().Where(one => !JToken.DeepEquals(one.Value, before[one.Name])).Select(one => (object)one.Name).ToArray());
            foreach (string changed in Id("changed").Split(',')) Expect(!JToken.DeepEquals(before[changed], dirty[changed]), changed + " had not changed at the fault, so this shows nothing");
            foreach (JProperty one in now.Properties())
            {
                // Guests of this area may walk out meanwhile, so only what is new counts.
                if (one.Name == "units" || one.Name == "silenced") Expect(!one.Value.Select(id => (string)id).Except(before[one.Name].Select(id => (string)id)).Any(), one.Name + " left behind");
                else Expect(JToken.DeepEquals(one.Value, before[one.Name]), one.Name + ": " + before[one.Name].ToString(Newtonsoft.Json.Formatting.None) + " -> " + one.Value.ToString(Newtonsoft.Json.Formatting.None));
            }
        }

        // ---- saving ----

        /// <summary>
        /// One save in a pause. It is over only when the game has called back and neither writes nor loads, at the same game time. A save
        /// that is not over in time, or during which the clock moved, ends the script: nothing that follows could be trusted.
        /// </summary>
        private static IEnumerable<object> SaveAndConfirm(string name, JObject row, double seconds = 90d, Func<bool> writing = null, Func<TimeSpan> clock = null)
        {
            Game game = Game.Instance;
            writing = writing ?? (() => game.SaveManager.CommitInProgress);
            clock = clock ?? (() => game.TimeController.GameTime);
            if (!game.IsPaused || !game.SaveManager.IsSaveAllowed()) throw new InvalidOperationException(name + ": the game is not paused or refuses a save");
            TimeSpan started = clock();
            bool called = false;
            game.SaveGame(game.SaveManager.CreateNewSave(name), () => called = true);
            float deadline = Time.realtimeSinceStartup + (float)seconds;
            while (!SwallowSaveTerminal.Complete(called, writing(), LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < deadline) yield return null;
            bool over = SwallowSaveTerminal.Complete(called, writing(), LoadingProcess.Instance.IsLoadingInProcess);
            row["calledBack"] = called;
            row["stillWriting"] = writing();
            row["stillLoading"] = LoadingProcess.Instance.IsLoadingInProcess;
            row["clockUnchanged"] = clock() == started;
            row["confirmed"] = over && (bool)row["clockUnchanged"];
            if ((bool)row["confirmed"]) yield break;
            // The game still finishes its own file before anything is given back.
            deadline = Time.realtimeSinceStartup + 60f;
            while (!SwallowSaveTerminal.Complete(called, game.SaveManager.CommitInProgress, LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < deadline) yield return null;
            row["gameFinishedLater"] = SwallowSaveTerminal.Complete(called, game.SaveManager.CommitInProgress, LoadingProcess.Instance.IsLoadingInProcess);
            throw new InvalidOperationException(name + ": the save was not confirmed: " + row.ToString(Newtonsoft.Json.Formatting.None));
        }

        /// <summary>Two saves that only differ in what the reader is told. Neither may be taken for a finished one.</summary>
        private IEnumerable<object> SaveReaderControls()
        {
            var rows = new JObject();
            Record["saveReaderControls"] = rows;
            int reads = 0;
            foreach (string fault in new[] { "stillWriting", "clockMoved" })
            {
                var row = new JObject();
                rows[fault] = row;
                bool followed = false;
                foreach (object wait in Round2Step(fault, rows, () => Followed(SaveAndConfirm("kis07a-" + fault, row, fault == "stillWriting" ? 8d : 90d,
                    fault == "stillWriting" ? () => true : (Func<bool>)null, fault == "clockMoved" ? () => TimeSpan.FromSeconds(reads++) : (Func<TimeSpan>)null), () => followed = true))) yield return wait;
                row["theNextStepRan"] = followed;
                Expect(rows[fault + "Fault"] != null && !followed && (bool?)row["confirmed"] == false && (bool?)row["gameFinishedLater"] == true, fault + ": a save that was not confirmed did not stop the script: " + row.ToString(Newtonsoft.Json.Formatting.None));
            }
        }

        private static IEnumerable<object> Followed(IEnumerable<object> steps, Action next)
        {
            foreach (object wait in steps) yield return wait;
            next();
        }

        // ---- S07-A ----

        /// <summary>
        /// The game's own Impatience buff on two ordinary bandits, with no summon, swallow or spell anywhere: one save, and
        /// the same wait without a save before it. The buff's owner is the bandit's own ImpatienceTickingFeature, which adds one
        /// more copy at every initiative roll (the buff stacks) and removes the newest one when a save turns the unit off. So
        /// both the rolls and the copies are counted: each save has to cost exactly one copy.
        /// </summary>
        private sealed class InitiativeReader : IGlobalRulebookHandler<RuleInitiativeRoll>
        {
            internal readonly Dictionary<UnitEntityData, int> Rolls = new Dictionary<UnitEntityData, int>();
            public void OnEventAboutToTrigger(RuleInitiativeRoll evt) { }
            public void OnEventDidTrigger(RuleInitiativeRoll evt) { if (Rolls.ContainsKey(evt.Initiator)) Rolls[evt.Initiator]++; }
        }

        private IEnumerator<object> ImpatienceAfterSave()
        {
            Game game = Game.Instance;
            UnitEntityData main = game.Player.MainCharacter.Value;
            using (QuietArea())
            using (HoldNewUnits("the bandits"))
            {
            BlueprintUnit source = ResourcesLibrary.GetBlueprints<BlueprintUnit>().Single(unit => unit.name == "CR7_BanditFighterRangedLevel8");
            var bandits = new List<UnitEntityData>();
            var initiative = new InitiativeReader();
            foreach (float side in new[] { 3f, 5f })
            {
                UnitEntityData unit = game.EntityCreator.SpawnUnit(source, Near(side, 2f), Quaternion.identity, game.State.LoadedAreaState.MainState);
                spawned.Add(unit);
                bandits.Add(unit);
                initiative.Rolls[unit] = 0;
            }
            using (HoldFight(() => bandits.Concat(new[] { main })))
            using (tentacles.Hold("initiative reader", () => EventBus.Unsubscribe(initiative)))
            {
                EventBus.Subscribe(initiative);
                Func<string, string, int[]> read = (when, what) => ((JArray)Record[when]).Select(row => (int)row[what]).ToArray();
                yield return Until("both bandits in the area", () => bandits.All(unit => unit.IsInState && unit.Descriptor.IsTurnedOn), 20);
                foreach (UnitEntityData unit in bandits) { unit.IsBrainActive = false; unit.Commands.InterruptAll(true); }
                Record["feature"] = bandits.All(unit => unit.Descriptor.Progression.Features.Enumerable.Any(fact => fact.Blueprint.name == "ImpatienceTickingFeature"));
                Record["beforeCombat"] = Impatience(bandits, initiative);
                foreach (UnitEntityData unit in bandits) Fight(main, unit);
                game.Player.UpdateIsInCombat();
                yield return GameSeconds(0.5);
                Record["inCombat"] = Impatience(bandits, initiative);
                // Every fighter leaves together, as at the end of a fight; the game refuses a save in combat. The bandits still see the
                // party, so they are kept out of combat until the saves are made: otherwise the fight would start again at once.
                foreach (object wait in EndFight("the save", bandits)) yield return wait;
                Record["afterCombat"] = Impatience(bandits, initiative);
                yield return GameSeconds(4);
                Record["afterWaitWithoutSave"] = Impatience(bandits, initiative);
                Expect(read("afterCombat", "initiativeRolls").SequenceEqual(read("afterWaitWithoutSave", "initiativeRolls")), "the fight started again during the quiet seconds");
                yield return Until("the pause and the game's leave to save", () =>
                {
                    if (!game.IsPaused) game.IsPaused = true;
                    return game.IsPaused && game.SaveManager.IsSaveAllowed();
                }, 20);
                Buff[] newest = bandits.Select(unit => ImpatienceCopies(unit).LastOrDefault()).ToArray();
                var removals = new RemovalReader { Unit = bandits[0] };
                using (tentacles.Hold("removal reader", () => EventBus.Unsubscribe(removals)))
                {
                    EventBus.Subscribe(removals);
                    var saves = new JObject();
                    Record["saves"] = saves;
                    foreach (string name in new[] { "kis07a", "kis07a2" })
                    {
                        saves[name] = new JObject();
                        removals.Rows = new JArray();
                        foreach (object wait in SaveAndConfirm(name, (JObject)saves[name])) yield return wait;
                        saves[name]["removedFromTheFirst"] = removals.Rows;
                        if (name == "kis07a")
                        {
                            Record["afterSave"] = Impatience(bandits, initiative);
                            Record["newestCopyGone"] = bandits.Select((unit, index) => newest[index] != null && !ImpatienceCopies(unit).Contains(newest[index])).All(gone => gone);
                        }
                        // A second save in the same pause: the feature still points at the copy it has already removed.
                        else Record["afterSecondSave"] = Impatience(bandits, initiative);
                    }
                }
                foreach (object wait in SaveReaderControls()) yield return wait;
                foreach (UnitEntityData unit in bandits) unit.Descriptor.State.IsIgnoredByCombat.Release();
                yield return GameSeconds(1);
                foreach (UnitEntityData unit in bandits) Fight(main, unit);
                yield return GameSeconds(0.5);
                Record["nextFight"] = Impatience(bandits, initiative);
                Expect((bool)Record["feature"], "the bandits do not carry the game's Impatience feature");
                int[] before = read("afterWaitWithoutSave", "copies");
                Expect(read("beforeCombat", "copies").All(count => count == 0), "a bandit had the buff before the fight");
                Expect(before.All(count => count > 0) && before.SequenceEqual(read("afterWaitWithoutSave", "initiativeRolls")), "the bandits do not have one copy for each initiative roll");
                Expect(read("afterSave", "copies").SequenceEqual(before.Select(count => count - 1)) &&
                    read("afterSave", "initiativeRolls").SequenceEqual(read("afterWaitWithoutSave", "initiativeRolls")), "the save did not cost each bandit exactly one copy");
                Expect((bool)Record["newestCopyGone"], "the copy that is gone is not the newest one");
            }
            }
        }

        /// <summary>Who takes a buff away, by the calls on the stack at that moment.</summary>
        internal sealed class RemovalReader : IUnitBuffHandler
        {
            internal UnitEntityData Unit;
            internal Func<Buff, bool> Wanted = buff => buff.Blueprint.name == "ImpatienceTickingBuff";
            internal JArray Rows = new JArray();
            public void HandleBuffDidAdded(Buff buff) { }
            public void HandleBuffDidRemoved(Buff buff)
            {
                if (buff?.Owner?.Unit == null || Unit != null && !ReferenceEquals(buff.Owner.Unit, Unit) || !Wanted(buff)) return;
                Rows.Add(new JObject
                {
                    ["unit"] = buff.Owner.Unit.UniqueId, ["buff"] = buff.Blueprint.name, ["instance"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(buff),
                    ["gameSeconds"] = Math.Round(Now(), 3), ["permanent"] = buff.IsPermanent,
                    ["calls"] = new JArray(new System.Diagnostics.StackTrace(1, false).GetFrames().Select(frame => frame.GetMethod()).Where(method => method?.DeclaringType != null)
                        .Select(method => (object)(method.DeclaringType.Name + "." + method.Name)).Take(14).ToArray())
                });
            }
        }

        private static Buff[] ImpatienceCopies(UnitEntityData unit)
        {
            return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value => value.Blueprint.name == "ImpatienceTickingBuff").ToArray();
        }

        private static JArray Impatience(IEnumerable<UnitEntityData> units, InitiativeReader initiative)
        {
            return new JArray(units.Select(unit =>
            {
                Buff[] copies = ImpatienceCopies(unit);
                return new JObject
                {
                    ["unit"] = unit.UniqueId, ["copies"] = copies.Length, ["initiativeRolls"] = initiative.Rolls[unit],
                    ["allOwn"] = copies.All(buff => ReferenceEquals(buff.Context?.MaybeCaster, unit)), ["hiddenInUi"] = copies.Length == 0 ? null : (JToken)copies[0].Blueprint.IsHiddenInUI,
                    ["stacking"] = copies.Length == 0 ? null : copies[0].Blueprint.Stacking.ToString(), ["inCombat"] = unit.CombatState.IsInCombat
                };
            }));
        }

        // ---- S07-D ----

        private sealed class BreathReader : IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleDealDamage>, IUnitConditionsChanged, IUnitBuffHandler
        {
            internal Dictionary<UnitEntityData, JObject> Rows = new Dictionary<UnitEntityData, JObject>();
            private void Note(UnitEntityData unit, string key, string what)
            {
                JObject row;
                if (unit == null || !Rows.TryGetValue(unit, out row)) return;
                if (row[key] == null) row[key] = new JArray();
                ((JArray)row[key]).Add(what);
            }

            public void HandleUnitConditionsChanged(UnitEntityData unit, UnitCondition condition) =>
                Note(unit, "conditionChanges", condition + "=" + unit.Descriptor.State.HasCondition(condition));
            public void HandleBuffDidAdded(Buff buff) => Note(buff.Owner?.Unit, "buffsAdded", buff.Blueprint.name);
            public void HandleBuffDidRemoved(Buff buff) => Note(buff.Owner?.Unit, "buffsRemoved", buff.Blueprint.name);
            public void OnEventAboutToTrigger(RuleSavingThrow evt) { }
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            private static void Add(JObject row, string key, int value) { row[key] = ((int?)row[key] ?? 0) + value; }

            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                JObject row;
                if (Rows.TryGetValue(evt.Initiator, out row)) { Add(row, "saves:" + evt.Type, 1); row["dc"] = evt.DifficultyClass; row["savePassed"] = evt.IsPassed; }
            }

            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                JObject row;
                if (Rows.TryGetValue(evt.Target, out row)) { Add(row, "damageEvents", 1); Add(row, "damage", evt.Damage); }
            }
        }

        /// <summary>Every summoned mephit breath over an enemy, an ally of the breather and an ally outside the cone.</summary>
        private IEnumerator<object> MephitBreathSaves()
        {
            var rows = new JObject();
            Record["breaths"] = rows;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 ahead = (to - from).normalized;
            // The cone asks the game's sight lines, not its projectile path: take a direction where nothing stands between.
            for (int turn = 0; turn < 8; turn++)
            {
                Vector3 way = Quaternion.Euler(0f, 45f * turn, 0f) * (to - from).normalized, eye = Vector3.up * 1.6f;
                Vector3 across = Vector3.Cross(way, Vector3.up).normalized;
                if (new[] { way * 3.5f, way * 2.2f + across * 0.5f, way * 2.2f - across * 0.7f }.Any(at =>
                    Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(from + eye, from + at + eye))) continue;
                ahead = way;
                Record["turnedFromTheLane"] = 45 * turn;
                break;
            }
            Vector3 side = Vector3.Cross(ahead, Vector3.up).normalized;
            using (QuietArea())
            using (HoldNewUnits("the breather and its targets"))
            {
            UnitEntityData breather = SpawnFriendly("MephitBreather", from);
            UnitEntityData enemy = SpawnHostile(breather, from + ahead * 2.2f + side * 0.5f);
            UnitEntityData ally = SpawnFriendly("MephitAlly", from + ahead * 2.2f - side * 0.7f);
            UnitEntityData outside = SpawnFriendly("MephitOutside", from - ahead * 2.5f);
            var units = new Dictionary<string, UnitEntityData> { ["enemy"] = enemy, ["allyInCone"] = ally, ["allyOutside"] = outside, ["breather"] = breather };
            foreach (UnitEntityData unit in units.Values) unit.IsBrainActive = false;
            foreach (UnitEntityData unit in new[] { enemy, ally, outside }) unit.Descriptor.State.AddCondition(UnitCondition.CantMove);
            var reader = new BreathReader();
            // The control: an effect that answers any saving throw of its bearer, built from the game's own parts.
            BlueprintBuff answer = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeShakenBuff), rider = null;
            using (tentacles.Hold("the effect that answers a save", () => { if (rider != null) UnityEngine.Object.DestroyImmediate(rider); }))
            using (tentacles.Hold("save reader", () => EventBus.Unsubscribe(reader)))
            {
                rider = SaveAnswer(answer);
                EventBus.Subscribe(reader);
                yield return GameSeconds(0.4);
                // A breath of 1d4 that is halved by a save can leave nothing. Each is repeated until the enemy took some damage.
                const int most = 8;
                BlueprintAbility[] breaths = Blueprints<BlueprintAbility>("breaths");
                var log = ((Kingmaker.UI.Log.LogDataManager)typeof(Kingmaker.UI.Log.BattleLogView).GetField("m_LogDataList", Any).GetValue(null)).GetChannelData((int)Kingmaker.UI.Log.LogChannel.Combat);
                foreach (var pass in breaths.Select(value => new { Breath = value, Answered = false }).Concat(new[] { new { Breath = breaths[0], Answered = true } }))
                for (int attempt = 1; attempt <= most; attempt++)
                {
                    BlueprintAbility breath = pass.Breath;
                    var row = new JObject();
                    rows[breath.name + (pass.Answered ? " with an effect that answers saves " : " ") + attempt] = row;
                    if (!breather.Descriptor.HasFact(breath)) breather.Descriptor.AddFact(breath);
                    foreach (UnitEntityData unit in units.Values)
                    {
                        unit.Descriptor.Damage = 0;
                        foreach (Buff buff in unit.Descriptor.Buffs.RawFacts.OfType<Buff>().ToArray()) buff.Remove();
                        if (pass.Answered) unit.Descriptor.AddBuff(rider, unit, TimeSpan.FromMinutes(1));
                    }
                    var prior = new HashSet<Kingmaker.UI.Log.LogItemData>(log);
                    var before = units.ToDictionary(pair => pair.Key, pair => pair.Value.Descriptor.Buffs.RawFacts.Count);
                    reader.Rows = units.ToDictionary(pair => pair.Value, pair => new JObject());
                    var cone = breath.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityDeliverProjectile>();
                    Vector3 way = (enemy.Position - breather.Position).normalized, launch = breather.EyePosition + way * breather.Corpulence;
                    foreach (string name in new[] { "enemy", "allyInCone", "allyOutside" })
                    {
                        UnitEntityData unit = units[name];
                        row["placing:" + name] = new JObject
                        {
                            ["distance"] = Math.Round(breather.DistanceTo(unit), 2), ["enemyOfBreather"] = unit.IsEnemy(breather), ["inArea"] = unit.IsInState,
                            ["sightBlocked"] = Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(launch, unit.EyePosition),
                            ["insideTheCone"] = cone == null ? null : (JToken)cone.WouldTargetPointCone(launch, unit.EyePosition, unit.View.Corpulence, way.To2D(), 15.Feet().Meters)
                        };
                    }
                    row["breatherCanAct"] = breather.Descriptor.State.CanAct;
                    UnitUseAbility command = Use(breather, breath, enemy, row);
                    yield return Finished(command);
                    yield return GameSeconds(1);
                    row.Merge(Used(command));
                    row["logLines"] = new JArray(log.Where(line => !prior.Contains(line)).Select(line => (object)System.Text.RegularExpressions.Regex.Replace(line.Msg ?? "", "<[^>]*>", "")).ToArray());
                    foreach (KeyValuePair<string, UnitEntityData> pair in units)
                    {
                        JObject seen = reader.Rows[pair.Value];
                        seen["newBuffs"] = new JArray(pair.Value.Descriptor.Buffs.RawFacts.OfType<Buff>().Skip(before[pair.Key]).Select(buff => (object)buff.Blueprint.name).ToArray());
                        row[pair.Key] = seen;
                    }
                    Expect((int?)row["enemy"]["saves:Reflex"] == 1, breath.name + ": the enemy in the cone did not roll one Reflex save");
                    Expect((int?)row["allyInCone"]["saves:Reflex"] == 1, breath.name + ": the ally in the cone did not roll one Reflex save");
                    Expect(row["allyOutside"]["saves:Reflex"] == null, breath.name + ": the ally outside the cone rolled a save");
                    foreach (string friend in new[] { "allyInCone", "allyOutside", "breather" })
                    {
                        bool answers = pass.Answered && friend == "allyInCone";
                        Expect(row[friend]["damageEvents"] == null, breath.name + ": " + friend + " was damaged");
                        Expect(answers ? row[friend]["newBuffs"].Any(name => (string)name == answer.name) : !row[friend]["newBuffs"].Any() && row[friend]["conditionChanges"] == null,
                            breath.name + ": " + friend + (answers ? "'s effect did not answer the save, so the reader shows nothing" : " was changed"));
                    }
                    breather.Descriptor.RemoveFact(breath);
                    if (pass.Answered || (int?)row["enemy"]["damage"] > 0) break;
                    Expect(attempt < most, breath.name + ": the enemy took no damage in " + most + " breaths");
                }
            }
            }
        }

        private const string NativeShakenBuff = "25ec6cb6ab1845c48a95f9c20b034220";

        /// <summary>A buff with the game's own saving-throw trigger, which gives its bearer another effect for a round.</summary>
        private static BlueprintBuff SaveAnswer(BlueprintBuff given)
        {
            var apply = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionApplyBuff>();
            apply.Buff = given;
            apply.DurationValue = new Kingmaker.UnitLogic.Mechanics.ContextDurationValue { Rate = Kingmaker.UnitLogic.Mechanics.DurationRate.Rounds, DiceType = DiceType.Zero, DiceCountValue = 0, BonusValue = 1 };
            var trigger = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.Mechanics.Components.AddInitiatorSavingThrowTrigger>();
            trigger.Action = new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { apply } };
            var buff = ScriptableObject.CreateInstance<BlueprintBuff>();
            buff.name = "KmgLoaderCompat_SaveAnswer";
            buff.FxOnStart = new Kingmaker.ResourceLinks.PrefabLink();
            buff.FxOnRemove = new Kingmaker.ResourceLinks.PrefabLink();
            buff.ComponentsArray = new BlueprintComponent[] { trigger };
            return buff;
        }

        // ---- S05-A ----

        /// <summary>The names the game shows for a learned feat with a chosen weapon: two firearms and one ordinary weapon.</summary>
        private IEnumerator<object> FirearmFeatNames()
        {
            UnitEntityData unit = SpawnFriendly("FeatNames", Near(3f, 3f));
            yield return GameSeconds(0.2);
            var rows = new JArray();
            Record["names"] = rows;
            string[] wanted = { "WeaponFocus", "WeaponFocusGreater", "WeaponSpecialization", "WeaponSpecializationGreater", "PointBlankMaster", "ImprovedCritical", "WeaponMasteryParametrized" };
            foreach (BlueprintParametrizedFeature feat in ResourcesLibrary.GetBlueprints<BlueprintParametrizedFeature>().Where(value => wanted.Contains(value.name)).OrderBy(value => value.name, StringComparer.Ordinal))
            {
                var choices = new List<KeyValuePair<string, FeatureParam>> { new KeyValuePair<string, FeatureParam>("Longbow", new FeatureParam(WeaponCategory.Longbow)) };
                foreach (BlueprintFeature firearm in Blueprints<BlueprintFeature>("choices")) choices.Add(new KeyValuePair<string, FeatureParam>(firearm.name, new FeatureParam(firearm)));
                foreach (KeyValuePair<string, FeatureParam> choice in choices)
                {
                    var fact = (Feature)unit.Descriptor.Progression.Features.AddFeature(feat, null);
                    fact.Param = choice.Value;
                    IFeatureSelectionItem item = feat.Items == null ? null : feat.Items.FirstOrDefault(value => value.Param != null && value.Param == choice.Value);
                    rows.Add(new JObject
                    {
                        ["feat"] = feat.name, ["choice"] = choice.Key, ["factName"] = fact.Name,
                        ["choiceItemName"] = item == null ? null : ((Kingmaker.UI.IUIDataProvider)item).Name, ["feature"] = feat.Name
                    });
                    unit.Descriptor.Progression.Features.RemoveFact(fact);
                }
            }
            Expect(rows.Count > 0, "no feat with a chosen weapon was found");
        }

        // ---- S05-C ----

        private sealed class GritDeed
        {
            internal string Name, Choice;
            internal int Cost;
        }

        /// <summary>
        /// What the button counts and allows for deeds that need grit, and what using them really does. A level-20 Musket Master
        /// holds every deed. Each row has everything else the deed needs: a Broken gun to clear, a bleeding target in reach, an empty
        /// gun with powder and ball. Each deed is repeated with its own True Grit choice.
        /// </summary>
        private IEnumerator<object> GritCounters()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JArray();
            Record["deeds"] = rows;
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            BlueprintBuff bleeding = Blueprint<BlueprintBuff>("bleed");
            var ammunition = new AmmunitionScope();
            UnitEntityData actor = null, target = null;
            using (QuietArea())
            using (HoldNewUnits("the Gunslinger and the target"))
            using (HoldFight(() => new[] { actor, target }))
            using (tentacles.Hold("ammunition", ammunition.Dispose))
            using (tentacles.Hold("chosen rolls", CancelNatural))
            {
                actor = Gunslinger("GritCounters", from, 20, 20, Blueprint<BlueprintArchetype>("archetype"));
                target = SpawnHostile(actor, from + (to - from).normalized * 1.35f);
                actor.IsBrainActive = target.IsBrainActive = false;
                observer.Shooters.Add(actor);
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                Fight(actor, target);
                yield return GameSeconds(0.5);
                Record["maximumGrit"] = Grit(actor);
                Record["distanceMeters"] = Math.Round(actor.DistanceTo(target), 3);
                var ownBuffs = new HashSet<BlueprintBuff>(actor.Descriptor.Buffs.RawFacts.OfType<Buff>().Select(buff => buff.Blueprint));
                var targetBuffs = new HashSet<BlueprintBuff>(target.Descriptor.Buffs.RawFacts.OfType<Buff>().Select(buff => buff.Blueprint));
                foreach (GritDeed item in new[]
                {
                    new GritDeed { Name = "steadyAim", Choice = "SteadyAim" }, new GritDeed { Name = "quickClear", Choice = "QuickClear" }, new GritDeed { Name = "utilityShot", Choice = "StopBleeding" },
                    new GritDeed { Name = "startlingShot", Choice = "StartlingShot" }, new GritDeed { Name = "lightningReload", Choice = "LightningReload" },
                    new GritDeed { Name = "deadeye", Choice = "Deadeye", Cost = 1 }, new GritDeed { Name = "dodge", Choice = "GunslingersDodge", Cost = 1 }, new GritDeed { Name = "stunningShot", Choice = "StunningShot", Cost = 2 }
                })
                {
                    BlueprintAbility ability = Blueprint<BlueprintAbility>(item.Name);
                    BlueprintFeature choice = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Single(value => value.name == "KMG_TrueGrit_" + item.Choice);
                    bool added = actor.Descriptor.Abilities.GetAbility(ability) == null;
                    if (added) actor.Descriptor.AddFact(ability);
                    foreach (bool chosen in new[] { false, true })
                    {
                        if (chosen) actor.Descriptor.AddFact(choice);
                        // Lightning Reload's two controls: a loaded gun, and an empty one without powder and ball.
                        string[] situations = item.Name == "lightningReload" && !chosen ? new[] { "", "loaded", "no ammunition" } : new[] { "" };
                        foreach (string situation in situations)
                        foreach (int amount in situation != "" ? new[] { 5 } : item.Cost == 2 ? new[] { 0, 1, 2, 5 } : new[] { 0, 1, 5 })
                        {
                            var row = new JObject { ["deed"] = item.Name, ["trueGrit"] = chosen, ["situation"] = situation, ["gritSet"] = amount, ["ordinaryCost"] = item.Cost, ["fixtureGrantedTheDeed"] = added };
                            rows.Add(row);
                            actor.Commands.InterruptAll(true);
                            foreach (Buff buff in actor.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value => !ownBuffs.Contains(value.Blueprint)).ToArray()) buff.Remove();
                            foreach (Buff buff in target.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value => !targetBuffs.Contains(value.Blueprint)).ToArray()) buff.Remove();
                            target.Descriptor.Damage = 0;
                            ItemEntityWeapon weapon = Equip(actor, Firearm("Musket"));
                            SetRounds(weapon, item.Name != "lightningReload" || situation == "loaded");
                            if (item.Name == "quickClear") WriteCondition(weapon, "Broken");
                            // Stop Bleeding takes the Gunslinger or an ally, never an enemy.
                            UnitEntityData aimed = ability.CanTargetSelf && !ability.CanTargetEnemies ? actor : target;
                            if (item.Name == "utilityShot") aimed.Descriptor.AddBuff(bleeding, actor, TimeSpan.FromMinutes(5));
                            int supply = situation == "no ammunition" ? 0 : 5;
                            ammunition.Exactly(supply, supply, 0);
                            actor.Descriptor.Resources.Restore(grit, 100);
                            int full = Grit(actor);
                            if (full > amount) actor.Descriptor.Resources.Spend(grit, full - amount);
                            yield return GameSeconds(0.3);
                            var data = new AbilityData(actor.Descriptor.Abilities.GetAbility(ability));
                            row["gritBefore"] = Grit(actor);
                            // The same call as the action bar's button makes each time it is drawn and when it is clicked.
                            var button = new Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility { Ability = data, Unit = actor };
                            try { row["counterShown"] = button.GetResource(); } catch (Exception exception) { row["counterFault"] = exception.GetType().Name + ": " + exception.Message; }
                            try { row["buttonCanBeUsed"] = button.IsPossibleActive; } catch (Exception exception) { row["buttonFault"] = exception.GetType().Name + ": " + exception.Message; }
                            row["buttonAllows"] = data.IsAvailable;
                            row["reason"] = data.IsAvailable ? null : data.GetUnavailableReason();
                            row["deedsOwnRuleAllows"] = ability.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.Base.IAbilityAvailabilityProvider>().Where(rule => rule.GetType().Name != "GritAbilityResourceUiLogic").All(rule => rule.IsAvailableFor(data));
                            row["weaponBefore"] = FullState(weapon);
                            row["ammunitionBefore"] = ammunition.Counts();
                            row["targetBleeds"] = aimed.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(buff => ReferenceEquals(buff.Blueprint, bleeding));
                            actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = actor.CombatState.Cooldown.SwiftAction = 0f;
                            // The order is given also where the button is grey: what the deed itself then does is the second observation.
                            var command = new UnitUseAbility(data, new TargetWrapper(aimed));
                            command.IgnoreCooldown(null);
                            actor.Commands.Run(command);
                            yield return Finished(command);
                            yield return GameSeconds(0.3);
                            row.Merge(Used(command));
                            row["gritAfterTheDeed"] = Grit(actor);
                            row["weaponAfter"] = FullState(weapon);
                            row["ammunitionAfter"] = ammunition.Counts();
                            row["newBuffsOnActor"] = NewBuffs(actor, ownBuffs);
                            row["newBuffsOnTarget"] = NewBuffs(target, targetBuffs);
                            bool armed = row["newBuffsOnActor"].Any(name => ((string)name).IndexOf(item.Choice, StringComparison.Ordinal) >= 0);
                            bool emptied = (int)row["weaponAfter"]["loadedRounds"] == 0;
                            bool effect = item.Name == "quickClear" ? (string)row["weaponAfter"]["condition"] == "Normal" :
                                item.Name == "utilityShot" ? emptied && !aimed.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(buff => ReferenceEquals(buff.Blueprint, bleeding)) :
                                item.Name == "startlingShot" ? emptied && row["newBuffsOnTarget"].Any() :
                                item.Name == "lightningReload" ? !emptied && (int)row["weaponBefore"]["loadedRounds"] == 0 && (int)row["ammunitionAfter"]["leadBalls"] == supply - 1 :
                                item.Name == "dodge" ? row["newBuffsOnActor"].Any() : armed;
                            row["tookEffect"] = effect;
                            if (item.Name == "stunningShot" && effect)
                            {
                                var shot = new JObject();
                                row["shot"] = shot;
                                foreach (object wait in Shoot(actor, target, weapon, 19, shot, singleAttack: true)) yield return wait;
                                row["newBuffsOnTarget"] = NewBuffs(target, targetBuffs);
                            }
                            row["gritSpent"] = amount - Grit(actor);
                            string title = item.Name + (chosen ? " with True Grit" : "") + (situation == "" ? "" : ", " + situation) + " at " + amount;
                            Expect((int)row["gritBefore"] == amount, title + ": the fixture did not reach this grit");
                            bool wanted = situation == "" && amount >= Math.Max(1, item.Cost);
                            if (wanted || situation != "") Expect(effect == wanted && (bool)row["buttonAllows"] == wanted, title + ": " + (wanted ? "the deed did nothing" : "the deed worked") + ", so the row is no control");
                        }
                        if (chosen) actor.Descriptor.RemoveFact(choice);
                    }
                    if (added) actor.Descriptor.RemoveFact(ability);
                }
                // Stop Bleeding for an ally: the order is taken up to the ability's own reach, and the deed asks for 5 ft between the centers.
                var allies = new JArray();
                Record["stopBleedingForAnAlly"] = allies;
                BlueprintAbility stop = Blueprint<BlueprintAbility>("utilityShot");
                actor.Descriptor.AddFact(stop);
                foreach (float meters in new[] { 1.4f, 2f, 2.4f })
                {
                    var row = new JObject { ["metersBetweenCenters"] = meters };
                    allies.Add(row);
                    using (HoldNewUnits("the bleeding ally"))
                    {
                        UnitEntityData ally = SpawnFriendly("BleedingAlly", from - (to - from).normalized * meters);
                        ally.IsBrainActive = false;
                        yield return GameSeconds(0.5);
                        ally.Descriptor.AddBuff(bleeding, actor, TimeSpan.FromMinutes(5));
                        ItemEntityWeapon weapon = Equip(actor, Firearm("Musket"));
                        SetRounds(weapon, true);
                        actor.Descriptor.Resources.Restore(grit, 100);
                        actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                        yield return GameSeconds(0.3);
                        var data = new AbilityData(actor.Descriptor.Abilities.GetAbility(stop));
                        row["reachOfTheOrderMeters"] = Math.Round(data.GetApproachDistance(ally), 3);
                        row["distanceWhenOrdered"] = Math.Round(actor.DistanceTo(ally), 3);
                        row["buttonAllows"] = data.IsAvailable;
                        row["targetAccepted"] = data.CanTarget(new TargetWrapper(ally));
                        var command = new UnitUseAbility(data, new TargetWrapper(ally));
                        command.IgnoreCooldown(null);
                        actor.Commands.Run(command);
                        double began = Now();
                        yield return Until("Stop Bleeding for an ally", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded) || Now() > began + 9, 40);
                        yield return GameSeconds(0.3);
                        row.Merge(Used(command));
                        row["distanceAfter"] = Math.Round(actor.DistanceTo(ally), 3);
                        row["weaponAfter"] = FullState(weapon);
                        row["stillBleeds"] = ally.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(buff => ReferenceEquals(buff.Blueprint, bleeding));
                        actor.Commands.InterruptAll(true);
                    }
                }
                actor.Descriptor.RemoveFact(stop);
                Expect(!(bool)allies[0]["stillBleeds"] && (int)allies[0]["weaponAfter"]["loadedRounds"] == 0, "Stop Bleeding did not work on an ally within 5 ft, so the other rows mean nothing");
            }
        }

        private static JArray NewBuffs(UnitEntityData unit, HashSet<BlueprintBuff> before) =>
            new JArray(unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => !before.Contains(buff.Blueprint)).Select(buff => (object)buff.Blueprint.name).ToArray());

        // ---- S08-E ----

        private static void WriteCondition(ItemEntityWeapon weapon, string condition, bool loaded = true)
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object lead = ProductStatic("KingmakerGunslinger.Firearms.FirearmStateTokenCatalog", "DiagnosticLeadBall");
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            loaded &= condition != "Wrecked";
            object state = stateType.GetConstructors(Any).Single(constructor => constructor.GetParameters().Length == 4)
                .Invoke(new[] { schema, loaded ? 1 : 0, loaded ? lead : null, Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), condition) });
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            service.GetType().GetMethods(Any).Single(method => method.Name == "Set" && method.GetParameters().Length == 2).Invoke(service, new[] { (object)weapon, state });
        }

        private static int MisfireUpTo(ItemEntityWeapon weapon, string condition)
        {
            var read = new object[] { weapon, null };
            if (!(bool)Product("KingmakerGunslinger.Actions.ExactEquippedFirearmResolver").GetMethods(Any).Single(method => method.Name == "TryReadFirearmDefinition" && method.GetParameters().Length == 2).Invoke(null, read))
                throw new InvalidOperationException(weapon.Blueprint.name + " has no firearm definition");
            return (int)Product("KingmakerGunslinger.Misfires.EffectiveFirearmMisfirePolicy").GetMethods(Any).Single(method => method.Name == "Evaluate" && method.GetParameters().Length == 4)
                .Invoke(null, new[] { Member(read[1], "MisfireValue"), Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), condition), false, weapon });
        }

        /// <summary>One ordered attack with the gun exactly as it is; a shot that is not made is an outcome too.</summary>
        private IEnumerable<object> OneOrderedShot(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon weapon, int natural, JObject row)
        {
            actor.Commands.InterruptAll(true);
            actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
            row["natural"] = natural;
            row["before"] = FullState(weapon);
            row["attackBonus"] = Rulebook.Trigger(new RuleCalculateAttackBonus(actor, target, weapon, 0)).Result;
            row["damage"] = new JArray(Rulebook.Trigger(new RuleCalculateWeaponStats(actor, weapon, null)).DamageDescription.Select(value => (object)(value.Dice + "+" + value.Bonus)).ToArray());
            int shots = observer.Shots.Count;
            QueueNatural(natural);
            UnitCommand command = PlayerAttack(actor, target, made =>
            {
                if (made is UnitAttack attack) attack.IsSingleAttack = true;
                made.IgnoreCooldown(null);
            });
            row["orderedAs"] = command == null ? "no order was made" : command.GetType().Name;
            if (command == null) { CancelNatural(); row["order"] = "refused"; row["rolls"] = 0; row["after"] = FullState(weapon); yield break; }
            double started = Now();
            yield return Until("a shot with " + weapon.Blueprint.name, () => command.IsFinished || Now() > started + 9, 40);
            CancelNatural();
            actor.Commands.InterruptAll(true);
            yield return GameSeconds(0.2);
            row["order"] = command.Result.ToString();
            row["rolls"] = observer.Shots.Count - shots;
            row["roll"] = observer.Shots.Count == shots ? null : observer.Shots[shots].Value.DeepClone();
            row["after"] = FullState(weapon);
        }

        private IEnumerable<object> OneReload(UnitEntityData actor, ItemEntityWeapon weapon, AmmunitionScope ammunition, JObject row)
        {
            ammunition.Exactly(5, 5, 0);
            actor.Commands.InterruptAll(true);
            actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            row["before"] = FullState(weapon);
            row["buttonAllows"] = Available(actor, reload);
            UnitUseAbility command = Use(actor, reload, actor, row);
            yield return Finished(command);
            yield return GameSeconds(0.3);
            row.Merge(Used(command));
            row["after"] = FullState(weapon);
            row["ammunitionAfter"] = ammunition.Counts();
        }

        /// <summary>
        /// Every firearm family through its real life: sound, broken by a real misfire, repaired with a Gunsmith's Kit, wrecked by a second
        /// misfire. In each state the widest misfiring roll and the next one are shot, and a reload is tried.
        /// </summary>
        private IEnumerator<object> BrokenFirearmFamilies()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 ahead = (to - from).normalized;
            var rows = new JObject();
            Record["families"] = rows;
            var ammunition = new AmmunitionScope();
            var inventory = Game.Instance.Player.Inventory;
            var kit = (Kingmaker.Blueprints.Items.BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            int kits = inventory.Count(kit);
            UnitEntityData actor = null, target = null;
            using (QuietArea())
            using (HoldNewUnits("the Gunslinger"))
            using (HoldFight(() => new[] { actor, target }))
            using (tentacles.Hold("ammunition and kits", () =>
            {
                ammunition.Dispose();
                int now = inventory.Count(kit);
                if (now > kits) inventory.Remove(kit, now - kits); else if (now < kits) inventory.Add(kit, kits - now);
            }))
            using (tentacles.Hold("chosen rolls", CancelNatural))
            {
                actor = Gunslinger("BrokenFamilies", from, 5, 14);
                actor.IsBrainActive = false;
                observer.Shooters.Add(actor);
                // The two advanced ones are registered for old saves only; the fixture gives the proficiency nobody is offered.
                foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss", "AdvancedRevolver", "AdvancedRifle" })
                {
                    var row = new JObject { ["offeredInPlay"] = !kind.StartsWith("Advanced") };
                    rows[kind] = row;
                    ItemEntityWeapon weapon = Equip(actor, Firearm(kind));
                    row["blueprint"] = weapon.Blueprint.name;
                    row["proficient"] = actor.Descriptor.Proficiencies.Contains(weapon.Blueprint.Category);
                    row["misfiresUpTo"] = new JObject { ["Normal"] = MisfireUpTo(weapon, "Normal"), ["Broken"] = MisfireUpTo(weapon, "Broken") };
                    int sound = MisfireUpTo(weapon, "Normal"), broken = MisfireUpTo(weapon, "Broken");
                    using (HoldNewUnits("the first target"))
                    {
                        target = SpawnHostile(actor, from + ahead * 2.5f);
                        target.IsBrainActive = false;
                        target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                        target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                        Fight(actor, target);
                        yield return GameSeconds(0.4);
                        WriteCondition(weapon, "Normal");
                        foreach (object wait in OneOrderedShot(actor, target, weapon, sound + 1, Child(row, "sound, just above"))) yield return wait;
                        foreach (object wait in OneReload(actor, weapon, ammunition, Child(row, "sound, reload"))) yield return wait;
                        foreach (object wait in OneOrderedShot(actor, target, weapon, sound, Child(row, "sound, misfire"))) yield return wait;
                        foreach (object wait in OneReload(actor, weapon, ammunition, Child(row, "Broken, reload"))) yield return wait;
                        foreach (object wait in OneOrderedShot(actor, target, weapon, broken + 1, Child(row, "Broken, just above"))) yield return wait;
                        target.CombatState.LeaveCombat();
                        actor.CombatState.LeaveCombat();
                    }
                    target = null;
                    // The kit asks for the end of the fight.
                    foreach (object wait in EndFight("the repair of " + kind, new List<UnitEntityData>())) yield return wait;
                    JObject repaired = Child(row, "repair");
                    if (inventory.Count(kit) == 0) inventory.Add(kit, 1);
                    int kitsBefore = inventory.Count(kit);
                    repaired["before"] = FullState(weapon);
                    repaired["inCombat"] = Game.Instance.Player.IsInCombat;
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    UnitUseAbility repair = Use(actor, (BlueprintAbility)ProductStatic(Bootstrap, "RepairTestMusketAbility"), actor, repaired);
                    double began = Now();
                    yield return Until("the repair of " + kind, () => repair.IsFinished && (repair.ExecutionProcess == null || repair.ExecutionProcess.IsEnded) || Now() > began + 16, 40);
                    yield return GameSeconds(0.4);
                    repaired.Merge(Used(repair));
                    repaired["after"] = FullState(weapon);
                    repaired["kitsUsed"] = kitsBefore - inventory.Count(kit);
                    using (HoldNewUnits("the second target"))
                    {
                        target = SpawnHostile(actor, from + ahead * 2.5f);
                        target.IsBrainActive = false;
                        target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                        target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                        Fight(actor, target);
                        yield return GameSeconds(0.4);
                        foreach (object wait in OneReload(actor, weapon, ammunition, Child(row, "repaired, reload"))) yield return wait;
                        foreach (object wait in OneOrderedShot(actor, target, weapon, sound + 1, Child(row, "repaired, just above"))) yield return wait;
                        WriteCondition(weapon, "Broken");
                        foreach (object wait in OneOrderedShot(actor, target, weapon, broken, Child(row, "Broken, misfire"))) yield return wait;
                        if ((string)FullState(weapon)["condition"] != "Wrecked") { row["wreckedBy"] = "the fixture"; WriteCondition(weapon, "Wrecked"); }
                        else row["wreckedBy"] = "the second misfire";
                        foreach (object wait in OneReload(actor, weapon, ammunition, Child(row, "Wrecked, reload"))) yield return wait;
                        foreach (object wait in OneOrderedShot(actor, target, weapon, 19, Child(row, "Wrecked, attack"))) yield return wait;
                        target.CombatState.LeaveCombat();
                        actor.CombatState.LeaveCombat();
                    }
                    target = null;
                    Game.Instance.Player.UpdateIsInCombat();
                    if (!(bool)row["offeredInPlay"]) continue;
                    Func<string, string, string> after = (step, field) => (string)row[step]["after"][field];
                    Expect((int)row["sound, just above"]["rolls"] == 1 && after("sound, just above", "condition") == "Normal", kind + ": a roll just above its range misfired");
                    Expect(after("sound, misfire", "condition") == "Broken", kind + ": its highest misfiring roll did not break it");
                    Expect((int)row["Broken, just above"]["rolls"] == 1 && after("Broken, just above", "condition") == "Broken", kind + ": Broken, a roll just above its range misfired");
                    Expect(after("repair", "condition") == "Normal" && (string)repaired["commandResult"] == "Success", kind + ": the kit did not repair it");
                    Expect(JToken.DeepEquals(row["repaired, just above"]["attackBonus"], row["sound, just above"]["attackBonus"]) && JToken.DeepEquals(row["repaired, just above"]["damage"], row["sound, just above"]["damage"]) &&
                        after("repaired, just above", "condition") == "Normal", kind + ": the repaired gun differs from the sound one");
                    Expect((int)row["Wrecked, attack"]["rolls"] == 0 && after("Wrecked, reload", "loadedRounds") == "0", kind + ": a Wrecked gun was shot or loaded");
                }
            }
        }

        private static JObject Child(JObject row, string name)
        {
            var child = new JObject();
            row[name] = child;
            return child;
        }
    }
}
