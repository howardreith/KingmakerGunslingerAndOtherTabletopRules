using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Brain;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Both Daze spells, cast by real units with the game's own ability command in a loaded save. It needs neither
    /// Tabletop Expansion nor Stolen Lands Fixes, so the same script also gives each mod's own behaviour. A natural roll
    /// is fixed by seeding the native generator as that saving throw starts; the rules themselves are untouched.
    /// "windows" in the step's values names what is expected: shared (both mods), own (Tabletop only), provider (SLF only).
    /// </summary>
    internal sealed partial class StolenLandsDazeProbe : ScreenProbe, IOwnedProbe
    {
        private const string LillendGuid = "71a8adf916b4409680023e853d28583b", WizardGuid = "ba34257984f4c41408ce1dc2004e342e";
        private const string StateFile = "kmg-stolen-lands-persisted.json";
        private const double Window = 60;

        private sealed class Actor
        {
            public string Name;
            public bool Own;
            public UnitEntityData Unit;
            public AbilityData Spell;
        }

        /// <summary>One immunity marker on one target, looked at in every frame.</summary>
        private sealed class Watched
        {
            public UnitEntityData Target;
            public Buff Marker;
            public double Applied, End, LastPresent, FirstAbsent = -1;
        }

        private sealed class Trace : IUnitBuffHandler, IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleSpellResistanceCheck>, IGlobalRulebookHandler<RuleApplyBuff>
        {
            public readonly JArray Rows = new JArray();
            public readonly HashSet<UnitEntityData> Units = new HashSet<UnitEntityData>();
            public readonly HashSet<string> Buffs = new HashSet<string>();
            public readonly Dictionary<UnitEntityData, Queue<int>> Naturals = new Dictionary<UnitEntityData, Queue<int>>();

            public void OnEventAboutToTrigger(RuleSavingThrow evt)
            {
                Queue<int> wanted;
                if (evt.Initiator != null && Naturals.TryGetValue(evt.Initiator, out wanted) && wanted.Count > 0) UnityEngine.Random.InitState(SeedFor(wanted.Dequeue()));
            }

            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                if (evt.Initiator == null || !Units.Contains(evt.Initiator)) return;
                Rows.Add(new JObject { ["kind"] = "save", ["unit"] = evt.Initiator.UniqueId, ["type"] = evt.Type.ToString(), ["natural"] = (int)evt.D20, ["dc"] = evt.DifficultyClass,
                    ["passed"] = evt.IsPassed, ["spell"] = evt.Reason?.Context?.SourceAbility?.AssetGuid, ["caster"] = evt.Reason?.Caster?.UniqueId, ["at"] = Now() });
            }

            /// <summary>Per target, whether its resistance holds against the next spells; one after another.</summary>
            public readonly Dictionary<UnitEntityData, Queue<bool>> Resists = new Dictionary<UnitEntityData, Queue<bool>>();

            public void OnEventAboutToTrigger(RuleSpellResistanceCheck evt)
            {
                Queue<bool> wanted;
                if (evt.Target != null && Resists.TryGetValue(evt.Target, out wanted) && wanted.Count > 0) evt.IgnoreSpellResistance = !wanted.Dequeue();
            }

            public void OnEventDidTrigger(RuleSpellResistanceCheck evt)
            {
                if (evt.Target == null || !Units.Contains(evt.Target)) return;
                Rows.Add(new JObject { ["kind"] = "resistance", ["unit"] = evt.Target.UniqueId, ["resistance"] = evt.SpellResistance, ["resisted"] = evt.IsSpellResisted,
                    ["spell"] = evt.Context?.SourceAbility?.AssetGuid, ["at"] = Now() });
            }

            public void OnEventAboutToTrigger(RuleApplyBuff evt) { }

            public void OnEventDidTrigger(RuleApplyBuff evt)
            {
                if (evt.Initiator == null || !Units.Contains(evt.Initiator) || !Buffs.Contains(evt.Blueprint.AssetGuid)) return;
                Rows.Add(new JObject { ["kind"] = "apply", ["unit"] = evt.Initiator.UniqueId, ["buff"] = evt.Blueprint.AssetGuid, ["applied"] = evt.AppliedBuff != null,
                    ["immune"] = evt.Immunity, ["caster"] = evt.Context?.MaybeCaster?.UniqueId, ["spell"] = evt.Context?.SourceAbility?.AssetGuid, ["at"] = Now() });
            }

            public void HandleBuffDidAdded(Buff buff) => Row("added", buff);
            public void HandleBuffDidRemoved(Buff buff) => Row("removed", buff);

            private void Row(string kind, Buff buff)
            {
                UnitEntityData unit = buff?.Owner?.Unit;
                if (unit == null || !Units.Contains(unit) || !Buffs.Contains(buff.Blueprint.AssetGuid)) return;
                Rows.Add(new JObject { ["kind"] = kind, ["unit"] = unit.UniqueId, ["buff"] = buff.Blueprint.AssetGuid, ["caster"] = buff.Context?.MaybeCaster?.UniqueId, ["at"] = Now() });
            }
        }

        private readonly string script;
        private readonly Dictionary<string, string> values;
        private readonly List<string> findings = new List<string>();
        private readonly List<UnitEntityData> spawned = new List<UnitEntityData>();
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly List<UnitEntityData> quieted = new List<UnitEntityData>();
        private readonly List<Watched> watched = new List<Watched>();
        private readonly Trace trace = new Trace();
        private readonly JArray cases = new JArray();
        private IEnumerator<object> routine;
        private Func<bool> pending;
        private string pendingName;
        private double pendingDeadline;
        private bool subscribed, keepUnits;
        private bool? turnBasedBefore;
        private BlueprintAbility nativeSpell, ownSpell;
        private BlueprintBuff nativeEffect, ownEffect, marker, ownMarker;
        private int places;
        private readonly Dictionary<string, bool> optionsBefore = new Dictionary<string, bool>();

        public StolenLandsDazeProbe(string directory, string label, string script, Dictionary<string, string> values) : base(directory, label)
        {
            this.script = script;
            this.values = values ?? new Dictionary<string, string>();
        }

        object IOwnedProbe.Result => Record;

        protected override string Step()
        {
            Sample();
            if (pending != null)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                bool done;
                try { done = pending(); }
                catch (Exception exception) { return Verdict(exception.ToString()); }
                if (!done && Time.realtimeSinceStartup < pendingDeadline) return null;
                if (!done) return Verdict("timed out waiting for " + pendingName);
                pending = null;
            }

            if (routine == null)
            {
                if (Game.Instance.Player.MainCharacter.Value == null) return "no main character; this probe needs a loaded save";
                Record["script"] = script;
                Record["expectedWindows"] = Windows;
                Record["cases"] = cases;
                Record["events"] = trace.Rows;
                Record["providerAtStart"] = StolenLandsObserver.ProviderState();
                nativeSpell = Find<BlueprintAbility>(StolenLandsObserver.NativeDaze);
                nativeEffect = Find<BlueprintBuff>(StolenLandsObserver.NativeBuff);
                ownSpell = ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.OwnDaze) as BlueprintAbility;
                ownEffect = ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.OwnBuff) as BlueprintBuff;
                ownMarker = ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.OwnImmunity) as BlueprintBuff;
                marker = ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.Marker) as BlueprintBuff;
                foreach (BlueprintBuff buff in new[] { nativeEffect, ownEffect, ownMarker, marker }.Where(buff => buff != null)) trace.Buffs.Add(buff.AssetGuid);
                EventBus.Subscribe(trace);
                subscribed = true;
                foreach (UnitEntityData unit in Game.Instance.State.Units.All.Where(unit => unit.IsBrainActive).ToArray())
                {
                    quieted.Add(unit);
                    unit.IsBrainActive = false;
                }
                switch (script)
                {
                    case "windows": routine = WindowsScript(); break;
                    case "queues": routine = QueuesScript(); break;
                    case "outcomes": routine = OutcomesScript(); break;
                    case "casterGone": routine = CasterGoneScript(); break;
                    case "turnBased": routine = TurnBasedScript(); break;
                    case "persistWrite": routine = PersistWriteScript(); break;
                    case "persistCheck": routine = PersistCheckScript(); break;
                    case "tables": routine = TablesScript(); break;
                    case "mechanics": routine = MechanicsScript(); break;
                    case "stance": routine = StanceScript(); break;
                    case "speed": routine = SpeedScript(); break;
                    case "compulsion": routine = CompulsionScript(); break;
                    case "charge": routine = ChargeScript(); break;
                    case "undead": routine = UndeadScript(); break;
                    case "magus": routine = MagusScript(); break;
                    default: return Verdict("unknown script " + script);
                }
            }

            try { return routine.MoveNext() ? null : Verdict(null); }
            catch (Exception exception) { return Verdict(exception.ToString()); }
        }

        private string Verdict(string fault)
        {
            Record["findings"] = new JArray(findings.Cast<object>().ToArray());
            return string.Join("; ", findings.Concat(new[] { fault }.Where(text => !string.IsNullOrEmpty(text))).ToArray());
        }

        public CleanupReport Release(string testFailure)
        {
            var releases = new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>("script", () => ProbeCleanup.EndScript(ref routine)),
                new KeyValuePair<string, Action>("events", () => { if (subscribed) EventBus.Unsubscribe(trace); subscribed = false; }),
                new KeyValuePair<string, Action>("pause", () => Game.Instance.IsPaused = true)
            };
            releases.Add(new KeyValuePair<string, Action>("options", () =>
            {
                Record["providerAtEnd"] = StolenLandsObserver.ProviderState();
                foreach (var option in optionsBefore) StolenLandsObserver.Option(option.Key, option.Value);
            }));
            if (turnBasedBefore.HasValue) releases.Add(new KeyValuePair<string, Action>("turn-based setting", RestoreTurnBased));
            if (!keepUnits) releases.Add(new KeyValuePair<string, Action>("units", () => UnitRemoval.Remove(spawned, unit => true, Remove, Registrations)));
            releases.Add(new KeyValuePair<string, Action>("quiet units", () => Quieting.Undo(quieted.Where(unit => !unit.Destroyed), unit => unit.IsBrainActive = true)));
            releases.Add(new KeyValuePair<string, Action>("fixture blueprints", () => { foreach (UnityEngine.Object one in created) UnityEngine.Object.DestroyImmediate(one); }));
            return ProbeCleanup.RunAll(releases);
        }

        // ---- what the profile expects ----

        private string Windows => values.TryGetValue("windows", out string named) ? named : "shared";
        private bool HasOwn => Windows != "provider";
        private static bool Provided => StolenLandsObserver.Provider()?.Active == true;

        /// <summary>Sets one of the other mod's options that it reads live, in memory only. The first value comes back at the end.</summary>
        private void Option(string name, bool value)
        {
            if (!Provided) return;
            bool before = StolenLandsObserver.Option(name, value);
            if (!optionsBefore.ContainsKey(name)) optionsBefore[name] = before;
        }

        /// <summary>Whether a window opened by one spell must refuse the other at targeting.</summary>
        private bool Refuses(bool firstOwn, bool secondOwn)
        {
            return Windows == "shared" || Windows == "own" && firstOwn && secondOwn || Windows == "provider" && !firstOwn && !secondOwn;
        }

        /// <summary>The marker a successful first cast leaves, if that spell has one in this profile.</summary>
        private BlueprintBuff MarkerOf(bool own) => own ? ownMarker : Windows == "own" ? null : marker;

        // ---- D5: each ordered pair, during and after the effect, to the natural end and past it ----

        private IEnumerator<object> WindowsScript()
        {
            List<Actor> actors = Casters(out Func<bool> ready);
            yield return Until("casters", ready, 30);
            Bind(actors);
            var pairs = Pairs(actors);
            List<UnitEntityData> targets = Targets(pairs.Count + 1, 4, true, out ready);
            yield return Until("targets", ready, 30);
            UnitEntityData spare = targets[pairs.Count];
            var rows = new List<JObject>();
            var marks = new List<Watched>();
            for (int index = 0; index < pairs.Count; index++)
            {
                Actor first = pairs[index][0], second = pairs[index][1];
                UnitEntityData target = targets[index];
                var row = new JObject { ["pair"] = first.Name + " then " + second.Name, ["target"] = target.UniqueId };
                cases.Add(row);
                rows.Add(row);
                int since = trace.Rows.Count;
                foreach (object wait in Cast(first, target, 2, row, "first")) yield return wait;
                BlueprintBuff expected = MarkerOf(first.Own);
                Expect(On(target, first.Own ? ownEffect : nativeEffect) != null, row, "the first cast did not daze its target");
                Expect(Saves(since, target) == 1, row, "the first cast made " + Saves(since, target) + " saving throws");
                row["dazedCondition"] = target.Descriptor.State.HasCondition(UnitCondition.Dazed);
                Expect((bool)row["dazedCondition"], row, "the first cast did not give the Dazed condition");
                Watched mark = Watch(target, expected);
                marks.Add(mark);
                if (mark != null) OneMinute(mark, since, row);
                Expect(mark != null == (expected != null), row, "the first cast's immunity marker is " + (mark == null ? "missing" : "unexpected"));
                row["during"] = Refusal(second, target, spare, row, "during the effect", Refuses(first.Own, second.Own));
                foreach (object wait in Attempt(first, second, target, row, "during")) yield return wait;
            }

            for (int index = 0; index < pairs.Count; index++)
            {
                Actor first = pairs[index][0], second = pairs[index][1];
                UnitEntityData target = targets[index];
                Watched mark = marks[index];
                JObject row = rows[index];
                if (mark == null) continue;
                yield return Until("the middle of the window", () => Now() >= mark.Applied + 35, 120);
                Expect(On(target, nativeEffect) == null && (ownEffect == null || On(target, ownEffect) == null), row, "the target is still dazed long after one round");
                row["after"] = Refusal(second, target, spare, row, "after the effect", Refuses(first.Own, second.Own));
                foreach (object wait in Attempt(first, second, target, row, "after")) yield return wait;
            }

            for (int index = 0; index < pairs.Count; index++)
            {
                Watched mark = marks[index];
                JObject row = rows[index];
                if (mark == null) continue;
                yield return Until("the natural end of the window", () => mark.FirstAbsent >= 0, 150);
                NaturalEnd(mark, row);
            }

            for (int index = 0; index < pairs.Count; index++)
            {
                if (marks[index] == null) continue;
                Actor second = pairs[index][1];
                UnitEntityData target = targets[index];
                JObject row = rows[index];
                // A legal standalone second cast can have opened its own later window; that is not this pair's to judge.
                if (!Refuses(pairs[index][0].Own, second.Own) && Markers(target).Count > 0) continue;
                row["eligibleAgain"] = second.Spell.CanTarget(new TargetWrapper(target));
                Expect((bool)row["eligibleAgain"], row, "the target is not eligible again after the window");
                foreach (object wait in Cast(second, target, 2, row, "recast")) yield return wait;
                Expect(On(target, second.Own ? ownEffect : nativeEffect) != null, row, "the cast after the window did not daze");
                Expect(Markers(target).Count == (MarkerOf(second.Own) == null ? 0 : 1), row, "the cast after the window left " + Markers(target).Count + " markers");
            }
        }

        private List<Actor[]> Pairs(List<Actor> actors)
        {
            Actor native = actors[0], otherNative = actors[1];
            var pairs = new List<Actor[]> { new[] { native, otherNative } };
            if (!HasOwn) return pairs;
            Actor own = actors[2], sibling = actors[3];
            pairs.Add(new[] { native, own });
            pairs.Add(new[] { own, native });
            pairs.Add(new[] { own, sibling });
            return pairs;
        }

        /// <summary>Targeting, and for the Lillend its own choice, without giving an order.</summary>
        private JObject Refusal(Actor second, UnitEntityData target, UnitEntityData spare, JObject row, string when, bool refused)
        {
            bool legal = second.Spell.CanTarget(new TargetWrapper(target)), other = second.Spell.CanTarget(new TargetWrapper(spare));
            float? score = second.Own ? Score(second, target) : (float?)null, spareScore = second.Own ? Score(second, spare) : (float?)null;
            Expect(legal == !refused, row, when + ": the second caster may target is " + legal);
            Expect(other, row, when + ": another valid target is refused too");
            if (refused && score.HasValue) Expect(score.Value == 0, row, when + ": the Lillend still chooses the target");
            return new JObject { ["at"] = Now(), ["canTarget"] = legal, ["otherTarget"] = other, ["aiScore"] = score, ["aiScoreOther"] = spareScore, ["markers"] = Describe(target) };
        }

        /// <summary>The order itself. Refused, it must leave no roll, no effect, no second marker and the first one's end as it was.</summary>
        private IEnumerable<object> Attempt(Actor first, Actor second, UnitEntityData target, JObject row, string when)
        {
            bool refused = Refuses(first.Own, second.Own);
            List<Buff> before = Markers(target);
            TimeSpan[] ends = before.Select(buff => buff.EndTime).ToArray();
            int since = trace.Rows.Count;
            foreach (object wait in Cast(second, target, 2, row, when + "Order")) yield return wait;
            List<Buff> after = Markers(target);
            if (refused)
            {
                Expect(Saves(since, target) == 0, row, when + ": the refused cast still made a saving throw");
                Expect(after.SequenceEqual(before) && after.Select(buff => buff.EndTime).SequenceEqual(ends), row, when + ": the refused cast changed the immunity marker");
            }
            else if (Windows == "own" && first.Own && !second.Own)
                // The private marker refuses the native effect itself, as released.
                Expect(Applied(since, target, StolenLandsObserver.NativeBuff) == 0 && after.SequenceEqual(before), row, when + ": the native effect passed the private immunity");
        }

        // ---- D6: two casts already on their way ----

        private IEnumerator<object> QueuesScript()
        {
            List<Actor> actors = Casters(out Func<bool> ready);
            yield return Until("casters", ready, 30);
            Bind(actors);
            var pairs = Pairs(actors);
            List<UnitEntityData> targets = Targets(pairs.Count * 6, 4, true, out ready);
            yield return Until("targets", ready, 30);
            int next = 0;
            foreach (Actor[] pair in pairs)
            {
                // As commands. Both are legal when given, and the second is on its way before either effect. A Lillend casts
                // faster than the wizard, so the later command can land first; whichever lands first owns the window. The
                // delay grows until the pair's own order has been seen too, or the first effect comes before the second command.
                Actor first = pair[0], second = pair[1];
                UnitEntityData target;
                bool inOrder = false, overlapped = false;
                foreach (double delay in new[] { 0.3, 0.6, 0.9 })
                {
                    target = targets[next++];
                    var tried = new JObject { ["pair"] = first.Name + " then " + second.Name, ["as"] = "two commands", ["delay"] = delay, ["target"] = target.UniqueId };
                    cases.Add(tried);
                    int from = trace.Rows.Count;
                    Naturals(target, 2, 2);
                    tried["firstLegalWhenGiven"] = first.Spell.CanTarget(new TargetWrapper(target));
                    UnitUseAbility one = Order(first, target);
                    yield return Until("the first command to start", () => one.IsStarted || one.IsFinished, 20);
                    yield return GameSeconds(delay);
                    tried["secondLegalWhenGiven"] = second.Spell.CanTarget(new TargetWrapper(target));
                    UnitUseAbility two = Order(second, target);
                    yield return Until("the second command to start", () => two.IsStarted || two.IsFinished, 20);
                    bool both = two.IsStarted && Applied(from, target, null) == 0;
                    tried["secondStartedBeforeEitherEffect"] = both;
                    yield return Until("both commands", () => Done(one) && Done(two), 40);
                    tried["first"] = Outcome(one);
                    tried["second"] = Outcome(two);
                    bool swapped = (string)tried["first"]["result"] != "Success" && (string)tried["second"]["result"] == "Success";
                    tried["landedFirst"] = swapped ? second.Name : first.Name;
                    OneWindow(swapped ? new[] { second, first } : pair, target, from, tried, 1);
                    overlapped |= both;
                    inOrder |= both && !swapped;
                    if (inOrder || !both) break;
                }
                var row = new JObject { ["pair"] = first.Name + " then " + second.Name, ["as"] = "two commands, summary", ["overlapped"] = overlapped, ["seenInOrder"] = inOrder };
                cases.Add(row);
                Expect(overlapped, row, "no pair of commands overlapped");
                int since;

                // Past the command: both casts are made in one frame, so targeting passed for both and only the spell's own
                // effect can still refuse. An integration check of that guard, not an order a player can give.
                target = targets[next++];
                row = new JObject { ["pair"] = first.Name + " then " + second.Name, ["as"] = "two casts in one frame", ["target"] = target.UniqueId };
                cases.Add(row);
                since = trace.Rows.Count;
                Naturals(target, 2, 2);
                RuleCastSpell castOne = Rulebook.Trigger(new RuleCastSpell(first.Spell, new TargetWrapper(target)));
                RuleCastSpell castTwo = Rulebook.Trigger(new RuleCastSpell(second.Spell, new TargetWrapper(target)));
                yield return Until("both casts", () => castOne.ExecutionProcess.IsEnded && castTwo.ExecutionProcess.IsEnded, 20);
                OneWindow(pair, target, since, row, null);
                row["savingThrows"] = Saves(since, target);
                Expect((int)row["savingThrows"] == 2, row, "the second cast did not reach the spell's own guard");

                // The first one saves, so the second is as good as a first.
                target = targets[next++];
                row = new JObject { ["pair"] = first.Name + " then " + second.Name, ["as"] = "the first is saved against", ["target"] = target.UniqueId };
                cases.Add(row);
                since = trace.Rows.Count;
                Naturals(target, 20, 2);
                castOne = Rulebook.Trigger(new RuleCastSpell(first.Spell, new TargetWrapper(target)));
                castTwo = Rulebook.Trigger(new RuleCastSpell(second.Spell, new TargetWrapper(target)));
                yield return Until("both casts", () => castOne.ExecutionProcess.IsEnded && castTwo.ExecutionProcess.IsEnded, 20);
                row["events"] = Since(since, target);
                row["markers"] = Describe(target);
                OnlySecond(second, target, since, row, new[] { true, false });

                // The first one is resisted: no saving throw, nothing left, and again the second is as good as a first.
                target = targets[next++];
                row = new JObject { ["pair"] = first.Name + " then " + second.Name, ["as"] = "the first is resisted", ["target"] = target.UniqueId };
                cases.Add(row);
                target.Descriptor.Ensure<UnitPartSpellResistance>().AddResistance(1000, null, null);
                trace.Resists[target] = new Queue<bool>(new[] { true, false });
                since = trace.Rows.Count;
                Naturals(target, 2);
                castOne = Rulebook.Trigger(new RuleCastSpell(first.Spell, new TargetWrapper(target)));
                castTwo = Rulebook.Trigger(new RuleCastSpell(second.Spell, new TargetWrapper(target)));
                yield return Until("both casts", () => castOne.ExecutionProcess.IsEnded && castTwo.ExecutionProcess.IsEnded, 20);
                row["events"] = Since(since, target);
                row["markers"] = Describe(target);
                bool[] resisted = trace.Rows.Skip(since).Where(token => (string)token["kind"] == "resistance" && (string)token["unit"] == target.UniqueId).Select(token => (bool)token["resisted"]).ToArray();
                row["resisted"] = new JArray(resisted.Cast<object>().ToArray());
                Expect(resisted.SequenceEqual(new[] { true, false }), row, "the resistance did not stop exactly the first cast");
                OnlySecond(second, target, since, row, new[] { false });
            }
        }

        private void OneWindow(Actor[] pair, UnitEntityData target, int since, JObject row, int? saves)
        {
            row["events"] = Since(since, target);
            row["markers"] = Describe(target);
            if (!Refuses(pair[0].Own, pair[1].Own)) return;
            Expect(Applied(since, target, null) == 1, row, Applied(since, target, null) + " daze effects were applied");
            List<Buff> markers = Markers(target);
            Expect(markers.Count == 1 && ReferenceEquals(markers[0].Blueprint, MarkerOf(pair[0].Own)), row, "the target does not carry exactly the first spell's marker");
            // The rule, not the "added" event: the Stolen Lands Fixes marker has no effect links, so the game throws after
            // adding it and before telling anyone.
            JToken[] given = trace.Rows.Skip(since).Where(token => (string)token["kind"] == "apply" && (string)token["unit"] == target.UniqueId && IsMarker((string)token["buff"]) && !(bool)token["immune"]).ToArray();
            Expect(given.Length == 1, row, "a marker was given " + given.Length + " times");
            Expect(markers.Count != 1 || given.Length == 0 || Math.Abs(markers[0].EndTime.TotalSeconds - (double)given[0]["at"] - Window) < 0.1,
                row, "the window does not end sixty seconds after the first effect");
            if (saves.HasValue) Expect(Saves(since, target) == saves.Value, row, Saves(since, target) + " saving throws were made");
        }

        /// <summary>After two casts of which only the second could work: its daze and its marker alone, behind the wanted saving throws.</summary>
        private void OnlySecond(Actor second, UnitEntityData target, int since, JObject row, bool[] passed)
        {
            bool[] saves = trace.Rows.Skip(since).Where(token => (string)token["kind"] == "save" && (string)token["unit"] == target.UniqueId).Select(token => (bool)token["passed"]).ToArray();
            row["savesPassed"] = new JArray(saves.Cast<object>().ToArray());
            Expect(saves.SequenceEqual(passed), row, "the saving throws were not the wanted ones");
            row["dazedCondition"] = target.Descriptor.State.HasCondition(UnitCondition.Dazed);
            Expect((bool)row["dazedCondition"] && On(target, second.Own ? ownEffect : nativeEffect) != null, row, "the second cast did not daze");
            List<Buff> markers = Markers(target);
            BlueprintBuff expected = MarkerOf(second.Own);
            Expect(expected == null ? markers.Count == 0 : markers.Count == 1 && ReferenceEquals(markers[0].Blueprint, expected) && markers[0].Context?.MaybeCaster == second.Unit, row, "the marker is not the second caster's alone");
            if (expected != null && markers.Count == 1) OneMinute(new Watched { Target = target, Marker = markers[0], End = markers[0].EndTime.TotalSeconds }, since, row);
        }

        /// <summary>The end of a window against the moment the game applied the marker, as the rule itself reported it.</summary>
        private void OneMinute(Watched mark, int since, JObject row)
        {
            JToken given = trace.Rows.Skip(since).LastOrDefault(token => (string)token["kind"] == "apply" && (string)token["unit"] == mark.Target.UniqueId && (string)token["buff"] == mark.Marker.Blueprint.AssetGuid && !(bool)token["immune"]);
            row["markerAppliedAt"] = given?["at"];
            row["markerEndsAt"] = mark.End;
            Expect(given != null && Math.Abs(mark.End - (double)given["at"] - Window) < 0.1, row, "the window does not last sixty seconds from the moment it was given");
        }

        private static bool IsMarker(string guid) => guid == StolenLandsObserver.Marker || guid == StolenLandsObserver.OwnImmunity;

        // ---- D4: who can be dazed, and what a cast that does not daze leaves ----

        private IEnumerator<object> OutcomesScript()
        {
            List<Actor> actors = Casters(out Func<bool> ready);
            yield return Until("casters", ready, 30);
            Bind(actors);
            foreach (Actor actor in actors.Where((one, index) => index == 0 || index == 2))
            {
                List<UnitEntityData> small = Targets(4, 4, true, out ready);
                yield return Until("targets", ready, 30);
                // The limit itself: humanoids of exactly four and exactly five Hit Dice.
                UnitEntityData four = Targets(1, 4, true, out ready, true)[0];
                yield return Until("a target of four Hit Dice", ready, 30);
                UnitEntityData strong = Targets(1, 5, true, out ready, true)[0];
                yield return Until("a target of five Hit Dice", ready, 30);
                UnitEntityData beast = Targets(1, 4, false, out ready)[0];
                yield return Until("a target that is no humanoid", ready, 30);

                var legality = new JObject { ["caster"] = actor.Name, ["as"] = "legality", ["lowerHitDice"] = actor.Spell.CanTarget(new TargetWrapper(small[0])), ["fourHitDice"] = actor.Spell.CanTarget(new TargetWrapper(four)),
                    ["fiveHitDice"] = actor.Spell.CanTarget(new TargetWrapper(strong)), ["notHumanoid"] = actor.Spell.CanTarget(new TargetWrapper(beast)),
                    ["targets"] = new JArray(new[] { small[0], four, strong, beast }.Select(one => (object)(one.Blueprint.name + ", " + one.Descriptor.Progression.CharacterLevel + " HD, humanoid " + Humanoid(one))).ToArray()) };
                cases.Add(legality);
                Expect((bool)legality["lowerHitDice"] && (bool)legality["fourHitDice"] && !(bool)legality["fiveHitDice"] && !(bool)legality["notHumanoid"], legality, "the legal targets changed");

                Expect(four.Descriptor.Progression.CharacterLevel == 4 && Humanoid(four) && strong.Descriptor.Progression.CharacterLevel == 5 && Humanoid(strong) && !Humanoid(beast) && beast.Descriptor.Progression.CharacterLevel <= 4, legality, "the targets are not what the case needs");

                // The limit stands in targeting only, in the game and in both mods: a cast that is made past it still takes hold.
                // That is recorded, not judged; what must hold is that a daze and its immunity come together.
                int past = trace.Rows.Count;
                Naturals(strong, 2);
                RuleCastSpell forced = Rulebook.Trigger(new RuleCastSpell(actor.Spell, new TargetWrapper(strong)));
                yield return Until("the cast past targeting", () => forced.ExecutionProcess.IsEnded, 20);
                trace.Naturals.Remove(strong);
                bool pastDazed = On(strong, actor.Own ? ownEffect : nativeEffect) != null;
                var pastRow = new JObject { ["caster"] = actor.Name, ["as"] = "a cast past targeting at five Hit Dice", ["dazed"] = pastDazed, ["markers"] = Describe(strong), ["events"] = Since(past, strong) };
                cases.Add(pastRow);
                Expect(Markers(strong).Count == (pastDazed && MarkerOf(actor.Own) != null ? 1 : 0), pastRow, "the daze and its immunity did not come together");

                var parameters = actor.Spell.CalculateParams();
                legality["casterLevel"] = parameters.CasterLevel;
                legality["dc"] = parameters.DC;

                foreach (string kind in new[] { "fails", "saves", "resists", "is immune to the effect" })
                {
                    UnitEntityData target = small[Array.IndexOf(new[] { "fails", "saves", "resists", "is immune to the effect" }, kind)];
                    var row = new JObject { ["caster"] = actor.Name, ["as"] = "the target " + kind, ["target"] = target.UniqueId };
                    cases.Add(row);
                    if (kind == "resists") target.Descriptor.Ensure<UnitPartSpellResistance>().AddResistance(1000, null, null);
                    if (kind == "is immune to the effect") target.Descriptor.AddFact(Immunity());
                    int since = trace.Rows.Count;
                    foreach (object wait in Cast(actor, target, kind == "saves" ? 20 : 2, row, "cast")) yield return wait;
                    row["events"] = Since(since, target);
                    row["markers"] = Describe(target);
                    bool dazed = On(target, actor.Own ? ownEffect : nativeEffect) != null;
                    // Only Stolen Lands Fixes gives its marker for a failed save alone; the private one follows the effect.
                    int markers = kind == "fails" || kind == "is immune to the effect" && !actor.Own ? MarkerOf(actor.Own) == null ? 0 : 1 : 0;
                    Expect(dazed == (kind == "fails"), row, "dazed is " + dazed);
                    Expect(Markers(target).Count == markers, row, Markers(target).Count + " markers, expected " + markers);
                    Expect(Saves(since, target) == (kind == "resists" ? 0 : 1), row, Saves(since, target) + " saving throws");
                }

                foreach (UnitEntityData unit in small.Concat(new[] { four, strong, beast })) { spawned.Remove(unit); Remove(unit); }
            }
        }

        /// <summary>As the spell itself asks: a creature with none of the other type facts that its target checks name.</summary>
        private bool Humanoid(UnitEntityData unit)
        {
            return !nativeSpell.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.TargetCheckers.AbilityTargetHasFact>().Where(check => check.Inverted).SelectMany(check => check.CheckedFacts)
                .Concat(nativeSpell.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.TargetCheckers.AbilityTargetHasNoFactUnless>().SelectMany(check => check.CheckedFacts))
                .Where(fact => !(fact is BlueprintBuff)).Any(fact => unit.Descriptor.HasFact(fact));
        }

        /// <summary>A fact that refuses both daze effects and nothing else. It exists only for this probe.</summary>
        private BlueprintFeature Immunity()
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KmgLoaderCompat_DazeEffectImmunity";
            created.Add(feature);
            feature.ComponentsArray = new[] { nativeEffect, ownEffect }.Where(buff => buff != null).Select(buff =>
            {
                var immunity = ScriptableObject.CreateInstance<SpecificBuffImmunity>();
                immunity.Buff = buff;
                created.Add(immunity);
                return (BlueprintComponent)immunity;
            }).ToArray();
            return feature;
        }

        // ---- D7: the Lillend leaves during its effect ----

        private IEnumerator<object> CasterGoneScript()
        {
            List<Actor> actors = Casters(out Func<bool> ready);
            yield return Until("casters", ready, 30);
            Bind(actors);
            List<UnitEntityData> targets = Targets(2, 4, true, out ready);
            yield return Until("targets", ready, 30);
            Actor native = actors[0], other = actors[1], own = actors[2], sibling = actors[3];
            var row = new JObject { ["as"] = "the Lillend leaves during its effect" };
            cases.Add(row);
            foreach (object wait in Cast(own, targets[0], 2, row, "lillend")) yield return wait;
            Watched mark = Watch(targets[0], ownMarker);
            Expect(On(targets[0], ownEffect) != null && mark != null, row, "the Lillend did not daze");
            // An unrelated daze: the game's own condition from another creature, past any spell.
            Buff unrelated = targets[1].Descriptor.AddBuff(nativeEffect, other.Unit, TimeSpan.FromSeconds(12));
            Expect(unrelated != null, row, "the unrelated daze was not applied");
            spawned.Remove(own.Unit);
            Remove(own.Unit);
            double left = Now();
            row["lillendLeftAt"] = left;
            yield return Until("the short effect to end with its caster", () => On(targets[0], ownEffect) == null, 15);
            row["effectGoneAt"] = Now();
            row["effectWouldHaveEndedAt"] = mark.Applied + 6;
            Expect(Now() < left + 1, row, "the effect stayed " + (Now() - left).ToString("0.00", CultureInfo.InvariantCulture) + " s after its caster left");
            Expect(Markers(targets[0]).Count == 1, row, "the immunity left with the Lillend");
            Expect(On(targets[1], nativeEffect) != null, row, "an unrelated daze ended too");
            Expect(sibling.Unit.IsInState && !sibling.Unit.Destroyed, row, "the other Lillend left too");
            row["refusal"] = Refusal(native, targets[0], targets[1], row, "after the Lillend left", Refuses(true, false));
            Expect(!sibling.Spell.CanTarget(new TargetWrapper(targets[0])), row, "the other Lillend may daze the target again at once");
            yield return Until("the natural end of the window", () => mark.FirstAbsent >= 0, 150);
            NaturalEnd(mark, row);
        }

        // ---- D6: in turn-based combat ----

        /// <summary>Asks for the end of the turn until it has ended; the game drops the request while the turn is still opening.</summary>
        private static bool TurnEnds(TurnController turn)
        {
            CombatController combat = Game.Instance.TurnBasedCombatController;
            if (turn == null || !ReferenceEquals(combat.CurrentTurn, turn)) return combat.CurrentTurn != null;
            if (!combat.WaitingForUI.Value && (turn.Status == TurnController.TurnStatus.Acting || turn.Status == TurnController.TurnStatus.Preparing)) turn.ForceToEnd(true);
            return false;
        }

        private IEnumerator<object> TurnBasedScript()
        {
            List<Actor> actors = Casters(out Func<bool> ready);
            yield return Until("casters", ready, 30);
            Bind(actors);
            List<UnitEntityData> targets = Targets(2, 4, true, out ready);
            yield return Until("targets", ready, 30);
            var mode = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
            turnBasedBefore = mode.CurrentValue;
            mode.CurrentValue = true;
            foreach (UnitEntityData unit in actors.Select(actor => actor.Unit).Concat(targets))
            {
                unit.CombatState.JoinCombat();
                foreach (UnitEntityData foe in actors.Select(actor => actor.Unit).Concat(targets).Where(foe => foe.IsEnemy(unit) && !unit.Memory.Contains(foe))) unit.Memory.Add(foe);
            }
            yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && Game.Instance.TurnBasedCombatController.CurrentTurn != null, 30);
            var order = new[] { actors[2], actors[0], actors[1], actors[3] };
            var row = new JObject { ["as"] = "turn-based", ["turns"] = new JArray() };
            cases.Add(row);
            UnitEntityData target = targets[0];
            Watched mark = null;
            int acted = 0, since = trace.Rows.Count;
            double deadline = Time.realtimeSinceStartup + 300;
            while (acted < 3 && Time.realtimeSinceStartup < deadline)
            {
                TurnController turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                Actor actor = turn == null ? null : actors.FirstOrDefault(one => ReferenceEquals(one.Unit, turn.Unit));
                // The Lillend opens the window; whoever comes later in this or the next round has to respect it.
                if (actor != null && (mark != null || ReferenceEquals(actor, order[0])))
                {
                    yield return Until("the turn", () => turn.Status == TurnController.TurnStatus.Acting || turn.Status == TurnController.TurnStatus.Preparing, 20);
                    var one = new JObject { ["caster"] = actor.Name, ["round"] = Game.Instance.TurnBasedCombatController.RoundNumber, ["at"] = Now(), ["canTarget"] = actor.Spell.CanTarget(new TargetWrapper(target)) };
                    ((JArray)row["turns"]).Add(one);
                    Naturals(target, 2);
                    var command = new UnitUseAbility(actor.Spell, new TargetWrapper(target));
                    actor.Unit.Commands.Run(command);
                    yield return Until("the turn's command", () => Done(command), 30);
                    one["result"] = Outcome(command);
                    if (mark == null)
                    {
                        mark = Watch(target, ownMarker);
                        Expect(mark != null && On(target, ownEffect) != null, row, "the Lillend did not daze on its turn");
                        if (mark == null) yield break;
                    }
                    else
                    {
                        acted++;
                        Expect((bool)one["canTarget"] == !Refuses(true, actor.Own), row, actor.Name + " may target is " + one["canTarget"]);
                    }
                }
                TurnController current = Game.Instance.TurnBasedCombatController.CurrentTurn;
                yield return Until("the next turn", () => TurnEnds(current), 30);
            }
            row["events"] = Since(since, target);
            Expect(acted == 3, row, "only " + acted + " later turns were taken");
            if (mark != null && Windows == "shared")
            {
                Expect(Applied(since, target, null) == 1 && Saves(since, target) == 1, row, "the target was dazed or rolled again within the window");
                List<Buff> left = Markers(target);
                Expect(left.Count == 0 ? mark.FirstAbsent >= mark.End : left.Count == 1 && ReferenceEquals(left[0], mark.Marker) && left[0].EndTime.TotalSeconds == mark.End, row, "the window was changed in turn-based combat");
            }
        }

        private void RestoreTurnBased()
        {
            foreach (UnitEntityData unit in Game.Instance.State.Units.All.Where(unit => unit.CombatState.IsInCombat).ToArray()) unit.CombatState.LeaveCombat();
            Game.Instance.Player.UpdateIsInCombat();
            Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = turnBasedBefore.Value;
        }

        // ---- D7: each marker through a save, a new process and its original end ----

        private IEnumerator<object> PersistWriteScript()
        {
            List<Actor> actors = Casters(out Func<bool> ready);
            yield return Until("casters", ready, 30);
            Bind(actors);
            List<UnitEntityData> targets = Targets(HasOwn ? 3 : 2, 4, true, out ready);
            yield return Until("targets", ready, 30);
            var state = new JObject { ["spare"] = targets[targets.Count - 1].UniqueId, ["actors"] = new JArray(actors.Select(actor => (object)new JObject { ["name"] = actor.Name, ["own"] = actor.Own, ["unit"] = actor.Unit.UniqueId }).ToArray()) };
            var written = new JArray();
            state["marks"] = written;
            // "marks": "own" saves only the Lillend's marker. A creature with the Stolen Lands Fixes marker cannot be loaded.
            foreach (Actor first in !HasOwn ? new[] { actors[0] } : values.ContainsKey("marks") && values["marks"] == "own" ? new[] { actors[2] } : new[] { actors[0], actors[2] })
            {
                UnitEntityData target = targets[written.Count];
                var row = new JObject { ["as"] = "before the save", ["caster"] = first.Name };
                cases.Add(row);
                foreach (object wait in Cast(first, target, 2, row, "cast")) yield return wait;
                Watched mark = Watch(target, MarkerOf(first.Own));
                Expect(mark != null || MarkerOf(first.Own) == null, row, "there is no marker to save");
                written.Add(new JObject { ["target"] = target.UniqueId, ["own"] = first.Own, ["buff"] = MarkerOf(first.Own)?.AssetGuid, ["caster"] = first.Unit.UniqueId, ["endTicks"] = mark?.Marker.EndTime.Ticks });
            }
            Game game = Game.Instance;
            yield return Until("the short effects to end", () => targets.All(target => On(target, nativeEffect) == null && (ownEffect == null || On(target, ownEffect) == null)), 20);
            yield return Until("a state that can be saved", () =>
            {
                foreach (UnitEntityData unit in game.State.Units.All.Where(unit => unit.CombatState.IsInCombat).ToArray()) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                return game.SaveManager.IsSaveAllowed();
            }, 20);
            bool saved = false;
            keepUnits = true;
            state["savedAt"] = Now();
            Record["state"] = state;
            game.SaveGame(game.SaveManager.CreateNewSave(values["save"]), () => saved = true);
            yield return Until("the save", () => saved && !game.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess, 90);
            File.WriteAllText(Path.Combine(ThornstepFixture.ProfileDir, StateFile), state.ToString());
        }

        private IEnumerator<object> PersistCheckScript()
        {
            // Written by an earlier launch of this session, or brought along with the save of another session.
            string path = new[] { ThornstepFixture.ProfileDir, Path.Combine(ThornstepFixture.ProfileDir, "Saved Games") }.Select(folder => Path.Combine(folder, StateFile)).First(File.Exists);
            JObject state = JObject.Parse(File.ReadAllText(path));
            Record["state"] = state;
            var actors = ((JArray)state["actors"]).Select(token => new Actor { Name = (string)token["name"], Own = (bool)token["own"], Unit = Loaded((string)token["unit"]) }).ToList();
            foreach (Actor actor in actors) spawned.Add(actor.Unit);
            Bind(actors);
            UnitEntityData spare = Loaded((string)state["spare"]);
            spawned.Add(spare);
            var marks = new List<Watched>();
            var rows = new List<JObject>();
            foreach (JToken token in (JArray)state["marks"])
            {
                UnitEntityData target = Loaded((string)token["target"]);
                spawned.Add(target);
                trace.Units.Add(target);
                target.IsBrainActive = false;
                var row = new JObject { ["as"] = "after the load", ["firstWasOwn"] = token["own"], ["at"] = Now(), ["markers"] = Describe(target) };
                cases.Add(row);
                rows.Add(row);
                Watched mark = token["buff"].Type == JTokenType.Null ? null : Watch(target, Find<BlueprintBuff>((string)token["buff"]));
                marks.Add(mark);
                if (token["buff"].Type == JTokenType.Null)
                {
                    // Without Stolen Lands Fixes the native spell leaves nothing behind.
                    Expect(Markers(target).Count == 0, row, "a marker appeared that was not saved");
                    continue;
                }
                Expect(mark != null && mark.Marker.EndTime.Ticks == (long)token["endTicks"] && mark.Marker.Context?.MaybeCaster?.UniqueId == (string)token["caster"] && Markers(target).Count == 1, row, "the marker did not come back with its source and end");
                if (mark == null) continue;
                row["remaining"] = mark.End - Now();
                foreach (Actor second in actors) row["refusal of " + second.Name] = Refusal(second, target, spare, row, "after the load", Refuses((bool)token["own"], second.Own));
            }
            for (int index = 0; index < marks.Count; index++)
            {
                Watched mark = marks[index];
                if (mark == null) continue;
                yield return Until("the natural end of the window", () => mark.FirstAbsent >= 0, 150);
                NaturalEnd(mark, rows[index]);
                Actor second = actors[HasOwn && !(bool)((JArray)state["marks"])[index]["own"] ? 2 : 0];
                foreach (object wait in Cast(second, mark.Target, 2, rows[index], "recast")) yield return wait;
                Expect(On(mark.Target, second.Own ? ownEffect : nativeEffect) != null, rows[index], "the cast after the window did not daze");
            }
        }

        private static UnitEntityData Loaded(string id)
        {
            UnitEntityData unit = Game.Instance.State.Units.All.FirstOrDefault(one => one.UniqueId == id);
            if (unit == null) throw new InvalidOperationException("the saved unit " + id + " did not come back");
            return unit;
        }

        // ---- units ----

        /// <summary>Two first-level wizards, who have the native cantrip by their class, and two summoned Lillends.</summary>
        private List<Actor> Casters(out Func<bool> ready)
        {
            var actors = new List<Actor>();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            for (int index = 0; index < 2; index++)
            {
                UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter, main.Position + new Vector3(-2f + index * 2f, 0f, -2f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                spawned.Add(unit);
                unit.Descriptor.State.Immortality.Retain();
                if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
                unit.Descriptor.Stats.Intelligence.BaseValue = 16;
                Level(unit, Find<BlueprintCharacterClass>(WizardGuid), 1);
                actors.Add(new Actor { Name = "wizard " + (index + 1), Unit = unit });
            }
            if (HasOwn)
                for (int index = 0; index < 2; index++)
                {
                    UnitEntityData unit = Rulebook.Trigger(new RuleSummonUnit(actors[0].Unit, Find<BlueprintUnit>(LillendGuid), main.Position + new Vector3(-3f + index * 4f, 0f, 2f), new Rounds(100), 7)).SummonedUnit;
                    spawned.Add(unit);
                    actors.Add(new Actor { Name = "lillend " + (index + 1), Own = true, Unit = unit });
                }
            double settled = Now() + 5;
            ready = () =>
            {
                foreach (Actor actor in actors) actor.Unit.IsBrainActive = false;
                return Now() >= settled && actors.All(actor => actor.Unit.IsInState && actor.Unit.View != null);
            };
            return actors;
        }

        private void Bind(List<Actor> actors)
        {
            var described = new JArray();
            foreach (Actor actor in actors)
            {
                Ability fact = actor.Unit.Descriptor.Abilities.GetAbility(actor.Own ? ownSpell : nativeSpell);
                if (fact == null) throw new InvalidOperationException(actor.Name + " does not have its Daze cantrip");
                actor.Spell = new AbilityData(fact);
                actor.Unit.IsBrainActive = false;
                described.Add(new JObject { ["name"] = actor.Name, ["unit"] = actor.Unit.UniqueId, ["blueprint"] = actor.Unit.Blueprint.name, ["spell"] = actor.Spell.Blueprint.AssetGuid, ["available"] = actor.Spell.IsAvailable });
            }
            Record["casters"] = described;
        }

        private static void Level(UnitEntityData unit, BlueprintCharacterClass characterClass, int levels)
        {
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            for (int level = 1; level <= levels; level++)
            {
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, level == 1 ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(characterClass, false)) throw new InvalidOperationException("the level-up controller refused " + characterClass.name);
                    controller.ApplyClassMechanics();
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally { controller.Cancel(); }
            }
        }

        /// <summary>
        /// Hostile creatures of the game's own data: bandits of at most four, or at least five, Hit Dice, or wolves. Their
        /// Will is set to zero so that the seeded roll decides.
        /// </summary>
        private List<UnitEntityData> Targets(int count, int hitDice, bool humanoid, out Func<bool> ready, bool exact = false)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            string wanted = humanoid ? "Bandit" : "Wolf";
            string[] names = exact ? new[] { "Bandit", "Mercenary", "Guard", "Barbarian" } : new[] { wanted };
            var found = new List<UnitEntityData>();
            foreach (BlueprintUnit blueprint in ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(unit => unit != null && names.Any(name => unit.name.IndexOf(name, StringComparison.Ordinal) >= 0) && unit.name.IndexOf("Summon", StringComparison.Ordinal) < 0)
                .OrderBy(unit => Array.FindIndex(names, name => unit.name.IndexOf(name, StringComparison.Ordinal) >= 0)).ThenBy(unit => unit.name.Length).ThenBy(unit => unit.AssetGuid, StringComparer.Ordinal))
            {
                while (found.Count < count)
                {
                    UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(blueprint, main.Position + new Vector3(-4f + places % 7 * 1.4f, 0f, 4f + places / 7 % 3 * 1.2f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                    if (unit == null) break;
                    int level = unit.Descriptor.Progression.CharacterLevel;
                    if (!unit.IsEnemy(main) || (exact ? level != hitDice || !Humanoid(unit) : hitDice == 4 ? level < 1 || level > 4 : level < 5) || unit.Descriptor.State.Size > Kingmaker.Enums.Size.Large)
                    {
                        Remove(unit);
                        break;
                    }
                    places++;
                    unit.IsBrainActive = false;
                    unit.Descriptor.State.Immortality.Retain();
                    unit.Descriptor.Stats.SaveWill.BaseValue -= unit.Descriptor.Stats.SaveWill.ModifiedValue;
                    spawned.Add(unit);
                    found.Add(unit);
                    trace.Units.Add(unit);
                }
                if (found.Count == count) break;
            }
            if (found.Count < count) throw new InvalidOperationException("only " + found.Count + " hostile " + wanted + " targets were found");
            double settled = Now() + 1;
            ready = () => Now() >= settled && found.All(unit => unit.IsInState && unit.View != null);
            return found;
        }

        private static void Remove(UnitEntityData unit)
        {
            unit.Commands.InterruptAll(true);
            if (unit.IsInState) unit.Destroy();
            else
            {
                // A unit disposed while the game still waits to create it would block every one after it.
                var queue = (System.Collections.IList)typeof(Kingmaker.Controllers.EntityCreationController).GetField("m_ToCreate", Any).GetValue(Game.Instance.EntityCreator);
                foreach (var entry in Game.Instance.EntityCreator.CreationQueue.Where(entry => ReferenceEquals(entry.Entity, unit)).ToArray()) queue.Remove(entry);
                unit.Dispose();
            }
            Game.Instance.EntityDestroyer.Tick();
        }

        private static ICollection<string> Registrations(UnitEntityData unit)
        {
            return Game.Instance.State.Units.All.Any(one => one.UniqueId == unit.UniqueId) ? new[] { "the game's unit registry" } : new string[0];
        }

        // ---- casting and reading ----

        private UnitUseAbility Order(Actor actor, UnitEntityData target)
        {
            actor.Unit.Commands.InterruptAll(true);
            actor.Unit.CombatState.Cooldown.StandardAction = 0f;
            actor.Unit.CombatState.Cooldown.MoveAction = 0f;
            var command = new UnitUseAbility(actor.Spell, new TargetWrapper(target));
            command.IgnoreCooldown(null);
            actor.Unit.Commands.Run(command);
            return command;
        }

        private IEnumerable<object> Cast(Actor actor, UnitEntityData target, int natural, JObject row, string name)
        {
            Naturals(target, natural);
            int since = trace.Rows.Count;
            UnitUseAbility command = Order(actor, target);
            yield return Until(name + " cast by " + actor.Name, () => Done(command), 30);
            JObject result = Outcome(command);
            result["caster"] = actor.Name;
            result["events"] = Since(since, target);
            row[name] = result;
            trace.Naturals.Remove(target);
        }

        private void Naturals(UnitEntityData target, params int[] naturals) => trace.Naturals[target] = new Queue<int>(naturals);

        private static bool Done(UnitUseAbility command) => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded);

        private static JObject Outcome(UnitUseAbility command)
        {
            return new JObject { ["result"] = command.Result.ToString(), ["started"] = command.IsStarted, ["acted"] = command.IsActed, ["resolved"] = command.ExecutionProcess != null, ["at"] = Now() };
        }

        private static float Score(Actor actor, UnitEntityData target)
        {
            var eligibility = (Kingmaker.Controllers.Brain.Blueprints.Considerations.Consideration)Find<BlueprintScriptableObject>(StolenLandsObserver.OwnEligibility);
            return eligibility.Score(new DecisionContext { Unit = actor.Unit, Target = new TargetInfo { Unit = target } });
        }

        private List<Buff> Markers(UnitEntityData target)
        {
            return target.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => marker != null && ReferenceEquals(buff.Blueprint, marker) || ownMarker != null && ReferenceEquals(buff.Blueprint, ownMarker)).ToList();
        }

        private JArray Describe(UnitEntityData target)
        {
            return new JArray(Markers(target).Select(buff => (object)new JObject { ["buff"] = buff.Blueprint.name, ["caster"] = buff.Context?.MaybeCaster?.UniqueId, ["end"] = buff.EndTime.TotalSeconds, ["remaining"] = Math.Round(buff.TimeLeft.TotalSeconds, 2) }).ToArray());
        }

        private static Buff On(UnitEntityData unit, BlueprintBuff blueprint)
        {
            return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(buff => ReferenceEquals(buff.Blueprint, blueprint));
        }

        private Watched Watch(UnitEntityData target, BlueprintBuff blueprint)
        {
            Buff buff = blueprint == null ? null : On(target, blueprint);
            if (buff == null) return null;
            var mark = new Watched { Target = target, Marker = buff, End = buff.EndTime.TotalSeconds, Applied = buff.EndTime.TotalSeconds - Window, LastPresent = Now() };
            watched.Add(mark);
            return mark;
        }

        private void Sample()
        {
            double now = Now();
            foreach (Watched mark in watched.Where(mark => mark.FirstAbsent < 0))
                if (mark.Target.Descriptor.Buffs.RawFacts.Contains(mark.Marker)) mark.LastPresent = now;
                else mark.FirstAbsent = now;
        }

        private void NaturalEnd(Watched mark, JObject row)
        {
            row["window"] = new JObject { ["applied"] = mark.Applied, ["end"] = mark.End, ["lastPresent"] = mark.LastPresent, ["firstAbsent"] = mark.FirstAbsent };
            Expect(mark.LastPresent >= mark.End - 1 && mark.FirstAbsent >= mark.End && mark.FirstAbsent <= mark.End + 1, row, "the window did not end at its original time");
        }

        private int Saves(int since, UnitEntityData target) => trace.Rows.Skip(since).Count(token => (string)token["kind"] == "save" && (string)token["unit"] == target.UniqueId && (string)token["type"] == "Will");

        /// <summary>Daze effects that really landed since then, of either spell or of the named one.</summary>
        private int Applied(int since, UnitEntityData target, string buff)
        {
            return trace.Rows.Skip(since).Count(token => (string)token["kind"] == "added" && (string)token["unit"] == target.UniqueId &&
                (buff == null ? (string)token["buff"] == StolenLandsObserver.NativeBuff || (string)token["buff"] == StolenLandsObserver.OwnBuff : (string)token["buff"] == buff));
        }

        private JArray Since(int since, UnitEntityData target) => new JArray(trace.Rows.Skip(since).Where(token => (string)token["unit"] == target.UniqueId).Select(token => (object)token.DeepClone()).ToArray());

        private static T Find<T>(string guid) where T : BlueprintScriptableObject
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint(guid) as T;
            if (blueprint == null) throw new InvalidOperationException(guid + " does not resolve to a " + typeof(T).Name);
            return blueprint;
        }

        private static double Now() => Game.Instance.TimeController.GameTime.TotalSeconds;

        private object Until(string name, Func<bool> condition, double realSeconds)
        {
            pending = condition;
            pendingName = name;
            pendingDeadline = Time.realtimeSinceStartup + realSeconds;
            return null;
        }

        private object GameSeconds(double seconds)
        {
            double end = Now() + seconds;
            return Until("game time", () => Now() >= end, seconds * 4 + 30);
        }

        private void Expect(bool condition, JObject row, string finding)
        {
            if (condition) return;
            finding = (string)(row["pair"] ?? row["caster"]) + " (" + (string)(row["as"] ?? "window") + "): " + finding;
            findings.Add(finding);
        }

        private static readonly Dictionary<int, int> Seeds = new Dictionary<int, int>();

        private static int SeedFor(int natural)
        {
            int seed;
            if (Seeds.TryGetValue(natural, out seed)) return seed;
            for (seed = 1; seed <= 100000; seed++)
            {
                UnityEngine.Random.InitState(seed);
                if (RulebookEvent.Dice.D20.Value == natural) return Seeds[natural] = seed;
            }
            throw new InvalidOperationException("no native seed gives " + natural);
        }
    }
}
