using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Shared Tabletop follow-up Sprint 6 (VER-03) mechanics: the product summon cast as one native UnitUseAbility from
    /// the main character, unit readbacks, and the owned-resource bookkeeping both Sprint 6 probes use. The harness, not
    /// the product, observes; nothing here calls product code except the product's own published blueprints (and, for
    /// commanded motion, the brain switch every earlier review used). It runs unchanged on any product package that
    /// carries those blueprints, so the released v0.0.202 and v0.0.203 packages are compared with the same harness bytes.
    /// </summary>
    internal abstract class TabletopS6ProbeBase : IOwnedProbe, IGlobalRulebookHandler<RuleSummonUnit>
    {
        protected const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        internal const string SalamanderUnit = "f8fb103168d74b4c93182437e5d2b4e4";
        internal const string SalamanderSummon = "52a73ddd5ca840bc8c556417f749c558";   // SM V Salamander (one)
        internal const string BabauUnit = "1512476cf6674704b6b0bcc3b67b48d9";
        internal const string BabauSummon = "acf735743c194cb1bb4b160b91bd628d";        // SM V Babau (one)
        protected const string IndependentBuffGuid = "b175001b42b1a02479881b72fe132116";  // the native buff the G4 probe used as an unrelated effect

        protected readonly string mode;
        protected readonly JObject result = new JObject();
        protected readonly List<string> problems = new List<string>();
        private readonly IEnumerator<object> script;
        private string verdict;

        // Owned: units this probe created and still owns, awake registrations it added, and named restorations.
        protected readonly List<UnitEntityData> created = new List<UnitEntityData>();
        private readonly List<UnitEntityData> awakeAdded = new List<UnitEntityData>();
        private readonly List<KeyValuePair<string, Action>> restorations = new List<KeyValuePair<string, Action>>();
        private bool subscribed;

        protected Assembly product;
        protected Type runner;
        protected LibraryScriptableObject library;
        protected UnitEntityData main;
        protected Vector3 origin, forward, right;

        protected TabletopS6ProbeBase(string mode)
        {
            this.mode = mode;
            result["mode"] = mode;
            script = Run().GetEnumerator();
        }

        public object Result => result;

        public string Poll()
        {
            if (verdict != null) return verdict;
            bool more;
            try { more = script.MoveNext(); }
            catch (Exception exception) { problems.Add("probe exception: " + exception); more = false; }
            if (more) return null;
            result["problems"] = new JArray(problems.Cast<object>().ToArray());
            verdict = problems.Count == 0 ? string.Empty : string.Join(" | ", problems.ToArray());
            return verdict;
        }

        public CleanupReport Release(string testFailure)
        {
            var releases = new List<KeyValuePair<string, Action>>();
            // Named restorations in reverse order of acquisition, then the units and awake registrations.
            for (int i = restorations.Count - 1; i >= 0; i--) releases.Add(restorations[i]);
            restorations.Clear();
            releases.Add(new KeyValuePair<string, Action>("rule subscription", Unsubscribe));
            releases.Add(new KeyValuePair<string, Action>("awake registrations", () =>
            {
                foreach (UnitEntityData unit in awakeAdded) Game.Instance.State.AwakeUnits.Remove(unit);
                awakeAdded.Clear();
            }));
            releases.Add(new KeyValuePair<string, Action>("owned units", () =>
            {
                foreach (UnitEntityData unit in created.Where(u => u != null && !u.Destroyed).ToArray()) unit.Destroy();
                created.Clear();
            }));
            return ProbeCleanup.RunAll(releases);
        }

        /// <summary>Holds one named restoration until Release (or an earlier explicit RestoreNow).</summary>
        protected void Hold(string name, Action restore) { restorations.Add(new KeyValuePair<string, Action>(name, restore)); }

        protected void RestoreNow(string name)
        {
            int index = restorations.FindLastIndex(entry => entry.Key == name);
            if (index < 0) return;
            Action restore = restorations[index].Value;
            restorations.RemoveAt(index);
            try { restore(); }
            catch (Exception exception) { problems.Add("restore " + name + ": " + exception.GetType().Name + ": " + exception.Message); }
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            EventBus.Unsubscribe(this);
        }

        private IEnumerable<object> Run()
        {
            product = ProductProbes.Entry().Assembly;
            runner = product.GetType("KingmakerGunslinger.RuntimeTesting.RuntimeTestRunner", true);
            library = (LibraryScriptableObject)product.GetType("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", true).GetProperty("Library", Any).GetValue(null, null);
            result["productVersion"] = ProductProbes.Entry().Info.Version;
            result["area"] = Game.Instance.CurrentlyLoadedArea == null ? null : Game.Instance.CurrentlyLoadedArea.name;
            result["turnBased"] = TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
            main = Game.Instance.Player.MainCharacter.Value;
            origin = main.Position;
            forward = Quaternion.Euler(0, main.Orientation, 0) * Vector3.forward;
            right = Quaternion.Euler(0, main.Orientation + 90f, 0) * Vector3.forward;
            bool paused = Game.Instance.IsPaused;
            Hold("pause", () => Game.Instance.IsPaused = paused);
            Game.Instance.IsPaused = false;
            EventBus.Subscribe(this);
            subscribed = true;
            foreach (object step in Body()) yield return step;
        }

        protected abstract IEnumerable<object> Body();

        // ---------------------------------------------------------------- blueprints and readbacks

        protected T Blueprint<T>(string guid) where T : BlueprintScriptableObject
        {
            return library.GetAllBlueprints().OfType<T>().FirstOrDefault(b => b.AssetGuid == guid);
        }

        protected Vector3 Spot(Vector3 from, Vector3 offset) { return ObstacleAnalyzer.TraceAlongNavmesh(from, from + offset); }

        protected void Wake(UnitEntityData unit)
        {
            unit.Wake(900f);
            if (!Game.Instance.State.AwakeUnits.Contains(unit)) { Game.Instance.State.AwakeUnits.Add(unit); awakeAdded.Add(unit); }
        }

        protected void SetBrain(UnitEntityData unit, bool active)
        {
            runner.GetMethod("SetExpandedSummoningBrainActive", Any).Invoke(null, new object[] { unit, active });
        }

        protected static bool Present(UnitEntityData unit)
        {
            return unit != null && !unit.Destroyed && Game.Instance.State.Units.Contains(unit);
        }

        protected static Buff BuffOf(UnitEntityData unit, BlueprintScriptableObject blueprint)
        {
            return unit == null || unit.Destroyed || blueprint == null ? null :
                unit.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => ReferenceEquals(b.Blueprint, blueprint));
        }

        protected static bool AppearDone(UnitEntityData unit)
        {
            return Present(unit) && unit.View != null && BuffOf(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) == null;
        }

        /// <summary>Seconds of native summon lifetime left, from the SummonedUnitBuff's own end time; null without one.</summary>
        protected static double? Remaining(UnitEntityData unit)
        {
            Buff life = BuffOf(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
            return life == null ? (double?)null : (life.EndTime - Game.Instance.Player.GameTime).TotalSeconds;
        }

        protected static UnitEntityData SummonerOf(UnitEntityData unit)
        {
            UnitPartSummonedMonster part = unit == null || unit.Destroyed ? null : unit.Get<UnitPartSummonedMonster>();
            return part == null ? null : part.Summoner;
        }

        /// <summary>Type names of the product's components on the unit's view (and its children).</summary>
        protected string[] ProductComponents(UnitEntityData unit)
        {
            if (unit == null || unit.Destroyed || unit.View == null) return new string[0];
            return unit.View.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null && c.GetType().Assembly == product)
                .Select(c => c.GetType().Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        protected bool SalamanderAttached(UnitEntityData unit)
        {
            return ProductComponents(unit).Contains("SalamanderHumanVisualAttachment");
        }

        protected static string[] ProductTextures(UnitEntityData unit)
        {
            if (unit == null || unit.Destroyed || unit.View == null) return new string[0];
            return unit.View.GetComponentsInChildren<Renderer>(true).Where(r => r != null).SelectMany(r => r.sharedMaterials)
                .Where(m => m != null && m.HasProperty("_MainTex") && m.mainTexture != null && m.mainTexture.name.StartsWith("KMG_", StringComparison.Ordinal))
                .Select(m => m.mainTexture.name).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        protected JObject State(UnitEntityData unit)
        {
            if (unit == null) return new JObject { ["exists"] = false };
            UnitEntityData summoner = SummonerOf(unit);
            double? remaining = Remaining(unit);
            return new JObject
            {
                ["id"] = unit.UniqueId, ["name"] = unit.Destroyed ? null : unit.Descriptor.CustomName,
                ["blueprint"] = unit.Blueprint == null ? null : unit.Blueprint.AssetGuid,
                ["present"] = Present(unit), ["destroyed"] = unit.Destroyed, ["dead"] = !unit.Destroyed && unit.Descriptor.State.IsDead,
                ["view"] = !unit.Destroyed && unit.View != null,
                ["summonerIsMain"] = summoner != null && ReferenceEquals(summoner, main), ["hasSummonerPart"] = !unit.Destroyed && unit.Get<UnitPartSummonedMonster>() != null,
                ["appearing"] = BuffOf(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null,
                ["lifetimeRemaining"] = remaining.HasValue ? Math.Round(remaining.Value, 2) : (double?)null,
                ["productComponents"] = new JArray(ProductComponents(unit).Cast<object>().ToArray()),
                ["productTextures"] = new JArray(ProductTextures(unit).Cast<object>().ToArray()),
                ["position"] = unit.Destroyed ? null : new JArray(Math.Round(unit.Position.x, 2), Math.Round(unit.Position.y, 2), Math.Round(unit.Position.z, 2))
            };
        }

        protected static double Now => Game.Instance.Player.GameTime.TotalSeconds;

        protected static IEnumerable<object> Frames(int count) { for (int i = 0; i < count; i++) yield return null; }

        protected static IEnumerable<object> RealSeconds(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        protected static IEnumerable<object> Until(Func<bool> done, float realSeconds)
        {
            float until = Time.realtimeSinceStartup + realSeconds;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
        }

        // ---------------------------------------------------------------- the owned summon cast

        private sealed class Cast
        {
            internal UnitUseAbility Command;
            internal UnitEntityData Summoned;
        }

        private readonly List<Cast> casts = new List<Cast>();
        private int castSerial;

        public void OnEventAboutToTrigger(RuleSummonUnit evt) { }

        public void OnEventDidTrigger(RuleSummonUnit evt)
        {
            if (evt == null || evt.SummonedUnit == null || evt.Context == null) return;
            foreach (Cast cast in casts)
            {
                AbilityExecutionContext execution = cast.Command == null || cast.Command.ExecutionProcess == null ? null : cast.Command.ExecutionProcess.Context;
                if (execution != null && cast.Summoned == null && (ReferenceEquals(evt.Context, execution) || ReferenceEquals(evt.Context.SourceAbilityContext, execution)))
                    cast.Summoned = evt.SummonedUnit;
            }
        }

        /// <summary>
        /// One cast of the product's published summon from the main character at the given caster level, as one native
        /// UnitUseAbility at a navmesh point. The ability is borrowed (its parameters restored) or temporarily granted
        /// (removed by instance) only for the cast. The summon it produced is owned from the rule event onward and
        /// added to <paramref name="into"/>; a cast without a summon is a problem.
        /// </summary>
        protected IEnumerable<object> CastSummon(BlueprintAbility ability, int casterLevel, Vector3 point, JObject row, List<UnitEntityData> into)
        {
            Ability existing = main.Descriptor.Abilities.GetAbility(ability);
            Ability granted = existing == null ? main.Descriptor.AddFact(ability) as Ability : null;
            Ability used = existing ?? granted;
            row["ability"] = ability.name; row["casterLevel"] = casterLevel; row["borrowed"] = existing != null;
            if (used == null) { problems.Add(ability.name + ": the summon could not be granted"); yield break; }
            AbilityParams prior = used.OverrideParams;
            string loan = "summon loan " + ability.name + "#" + (++castSerial);
            Hold(loan, () =>
            {
                used.OverrideParams = prior;
                if (granted != null && ReferenceEquals(main.Descriptor.Abilities.GetAbility(ability), granted)) main.Descriptor.Abilities.RemoveFact(granted);
            });
            used.OverrideParams = new AbilityParams { CasterLevel = casterLevel, SpellLevel = 5 };
            var cast = new Cast { Command = new UnitUseAbility(new AbilityData(used), new TargetWrapper(point)) };
            casts.Add(cast);
            try
            {
                main.Commands.Run(cast.Command);
                float deadline = Time.realtimeSinceStartup + 30f;
                while (Time.realtimeSinceStartup < deadline && !(cast.Command.IsFinished && (cast.Command.ExecutionProcess == null || cast.Command.ExecutionProcess.IsEnded)))
                {
                    if (cast.Summoned != null && !into.Contains(cast.Summoned)) { into.Add(cast.Summoned); created.Add(cast.Summoned); }
                    yield return null;
                }
                if (!cast.Command.IsFinished) { main.Commands.InterruptAll(c => ReferenceEquals(c, cast.Command)); main.Commands.RemoveFinishedAndUpdateQueue(); }
                RestoreNow(loan);
                yield return null;
                if (cast.Summoned != null && !into.Contains(cast.Summoned)) { into.Add(cast.Summoned); created.Add(cast.Summoned); }
                row["result"] = cast.Command.Result.ToString();
                row["summoned"] = cast.Summoned == null ? null : cast.Summoned.UniqueId;
                if (cast.Summoned == null || cast.Command.Result != Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success)
                    problems.Add(ability.name + ": the cast did not complete with a summon (" + cast.Command.Result + ")");
            }
            finally
            {
                RestoreNow(loan);
                casts.Remove(cast);
            }
        }

        /// <summary>Requests destruction of owned units and waits (bounded) for the engine to settle each one.</summary>
        protected IEnumerable<object> DestroyOwned(IEnumerable<UnitEntityData> units, JObject row, string field)
        {
            UnitEntityData[] list = units.Where(u => u != null).ToArray();
            foreach (UnitEntityData unit in list) if (!unit.Destroyed) unit.Destroy();
            foreach (object step in Until(() => list.All(u => u.Destroyed), 5f)) yield return step;
            string[] unsettled = list.Where(u => !u.Destroyed).Select(u => u.UniqueId).ToArray();
            row[field] = new JArray(unsettled.Cast<object>().ToArray());
            if (unsettled.Length > 0) problems.Add(field + ": owned units not destroyed: " + string.Join(",", unsettled));
            foreach (UnitEntityData unit in list) created.Remove(unit);
        }
    }

    /// <summary>
    /// kmgS6Lifecycle (Tabletop S6, VER-03 persistence). Mode "cast": in the fixture save the main character casts the
    /// product's SM V Salamander (caster level 6) and SM V Babau (caster level 20) as native commands; a same-blueprint
    /// Salamander is spawned without any summoner (the engine's own faction switch to the party, brain off) and a native
    /// buff is placed on the main character as independently owned controls. Each participant is named, the game is
    /// saved through Game.SaveGame, and the process ends. Mode "reload" (a fresh process loading that save): the summons
    /// keep their summoner and native lifetimes and the product presentation re-attaches; game time then runs to each
    /// summon's native expiry. The independent Salamander, its presentation and the main character's buff must survive
    /// both expiries; the Babau must survive the Salamander's.
    /// </summary>
    internal sealed class TabletopS6LifecycleProbe : TabletopS6ProbeBase
    {
        internal const string SaveLabel = "tts6life";
        internal static readonly string[] Names = { "KMG_S6_Salamander", "KMG_S6_Babau", "KMG_S6_IndependentSalamander" };

        public TabletopS6LifecycleProbe(string mode) : base(mode) { }

        protected override IEnumerable<object> Body()
        {
            if (mode == "cast") return CastAndSave();
            if (mode == "reload") return Reload();
            problems.Add("unknown mode " + mode);
            return new object[0];
        }

        private IEnumerable<object> CastAndSave()
        {
            var salamanderAbility = Blueprint<BlueprintAbility>(SalamanderSummon);
            var babauAbility = Blueprint<BlueprintAbility>(BabauSummon);
            var salamanderBlueprint = Blueprint<BlueprintUnit>(SalamanderUnit);
            var buffBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(IndependentBuffGuid);
            if (salamanderAbility == null || babauAbility == null || salamanderBlueprint == null || buffBlueprint == null)
            { problems.Add("a product summon, the Salamander unit or the native buff is missing"); yield break; }

            var summons = new List<UnitEntityData>();
            var castSalamander = new JObject(); result["castSalamander"] = castSalamander;
            foreach (object step in CastSummon(salamanderAbility, 6, Spot(origin, forward * 3f), castSalamander, summons)) yield return step;
            var castBabau = new JObject(); result["castBabau"] = castBabau;
            foreach (object step in CastSummon(babauAbility, 20, Spot(origin, right * 3f), castBabau, summons)) yield return step;
            UnitEntityData salamander = summons.FirstOrDefault(u => u.Blueprint == salamanderBlueprint);
            UnitEntityData babau = summons.FirstOrDefault(u => u.Blueprint != null && u.Blueprint.AssetGuid == BabauUnit);
            if (salamander == null || babau == null) { problems.Add("cast: a summon is missing"); yield break; }

            UnitEntityData independent = Game.Instance.EntityCreator.SpawnUnit(salamanderBlueprint, Spot(origin, -forward * 3f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            if (independent == null) { problems.Add("cast: the independent Salamander was not spawned"); yield break; }
            created.Add(independent);
            independent.Descriptor.SwitchFactions(main.Descriptor.Faction, false);
            SetBrain(independent, false);
            Wake(independent);
            Buff buff = main.Descriptor.Buffs.AddBuff(buffBlueprint, main, TimeSpan.FromMinutes(30));
            if (buff == null) { problems.Add("cast: the independent buff was not applied"); yield break; }
            Hold("independent buff", () => { if (main.Descriptor.Buffs.RawFacts.Contains(buff)) main.Descriptor.Buffs.RemoveFact(buff); });

            foreach (object step in Until(() => AppearDone(salamander) && AppearDone(babau) && SalamanderAttached(salamander) && SalamanderAttached(independent), 20f)) yield return step;
            result["independentIsEnemyOfMain"] = main.IsEnemy(independent);
            var before = new JObject { ["salamander"] = State(salamander), ["babau"] = State(babau), ["independent"] = State(independent),
                ["independentBuff"] = main.Descriptor.Buffs.RawFacts.Contains(buff), ["saveAllowed"] = Game.Instance.SaveManager.IsSaveAllowed() };
            result["beforeSave"] = before;
            if (!SalamanderAttached(salamander) || !SalamanderAttached(independent)) problems.Add("cast: a Salamander's product presentation did not attach");
            if (!AppearDone(salamander) || !AppearDone(babau)) problems.Add("cast: a summon's appearance did not complete");
            if (SummonerOf(salamander) != main || SummonerOf(babau) != main) problems.Add("cast: a summon does not record the main character as its summoner");
            if (independent.Get<UnitPartSummonedMonster>() != null) problems.Add("cast: the independent Salamander has a summoner part");
            if (main.IsEnemy(independent)) problems.Add("cast: the independent Salamander is hostile to the party");
            if (!Game.Instance.SaveManager.IsSaveAllowed()) problems.Add("cast: native save admission refused");
            if (problems.Count > 0) yield break;

            salamander.Descriptor.CustomName = Names[0]; babau.Descriptor.CustomName = Names[1]; independent.Descriptor.CustomName = Names[2];
            bool saved = false;
            Game.Instance.SaveGame(Game.Instance.SaveManager.CreateNewSave(SaveLabel), () => saved = true);
            foreach (object step in Until(() => saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess, 120f)) yield return step;
            bool finished = saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess;
            result["afterSave"] = new JObject { ["finished"] = finished, ["salamander"] = State(salamander), ["babau"] = State(babau), ["independent"] = State(independent) };
            if (!finished) problems.Add("cast: the save did not finish");
            // The running process ends with this launch; the owned units and the buff are released with the probe.
        }

        private IEnumerable<object> Reload()
        {
            UnitEntityData[] units = Names.Select(n => Game.Instance.State.Units.FirstOrDefault(u => u.Descriptor.CustomName == n)).ToArray();
            result["found"] = new JArray(units.Select(u => (object)(u != null)).ToArray());
            if (units.Any(u => u == null)) { problems.Add("reload: a named participant is missing"); yield break; }
            UnitEntityData salamander = units[0], babau = units[1], independent = units[2];
            // The summons belong to the native lifetime; only the independent Salamander and the buff are this probe's to release.
            created.Add(independent);
            var buffBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(IndependentBuffGuid);
            Buff buff = BuffOf(main, buffBlueprint);
            if (buff != null) Hold("independent buff", () => { if (main.Descriptor.Buffs.RawFacts.Contains(buff)) main.Descriptor.Buffs.RemoveFact(buff); });
            Wake(independent);
            foreach (object step in Until(() => SalamanderAttached(salamander) && SalamanderAttached(independent) && salamander.View != null && babau.View != null, 20f)) yield return step;
            var atLoad = new JObject { ["salamander"] = State(salamander), ["babau"] = State(babau), ["independent"] = State(independent), ["independentBuff"] = buff != null };
            result["atLoad"] = atLoad;
            if (buff == null) problems.Add("reload: the independent buff did not survive the load");
            if (SummonerOf(salamander) != main || SummonerOf(babau) != main) problems.Add("reload: a summon lost its summoner record");
            if (independent.Get<UnitPartSummonedMonster>() != null) problems.Add("reload: the independent Salamander gained a summoner part");
            if (!SalamanderAttached(salamander) || !SalamanderAttached(independent)) problems.Add("reload: a Salamander's product presentation did not re-attach");
            double? salamanderLeft = Remaining(salamander), babauLeft = Remaining(babau);
            if (!salamanderLeft.HasValue || !babauLeft.HasValue || salamanderLeft <= 0 || babauLeft <= 0) { problems.Add("reload: a summon lost its native lifetime"); yield break; }

            double start = Now, salamanderEnd = salamanderLeft.Value, babauEnd = babauLeft.Value;
            double salamanderRemoved = -1, babauRemoved = -1;
            JObject atSalamanderExpiry = null;
            float realDeadline = Time.realtimeSinceStartup + (float)babauEnd + 120f;
            while (Time.realtimeSinceStartup < realDeadline && (salamanderRemoved < 0 || babauRemoved < 0) && Now - start < babauEnd + 30)
            {
                double t = Now - start;
                if (salamanderRemoved < 0 && !Present(salamander))
                {
                    salamanderRemoved = t;
                    atSalamanderExpiry = new JObject { ["t"] = Math.Round(t, 2), ["babau"] = State(babau), ["independent"] = State(independent), ["independentBuff"] = BuffOf(main, buffBlueprint) != null };
                }
                if (babauRemoved < 0 && !Present(babau)) babauRemoved = t;
                yield return null;
            }
            foreach (object step in RealSeconds(2f)) yield return step;
            result["expiry"] = new JObject
            {
                ["salamanderLifetimeEnd"] = Math.Round(salamanderEnd, 2), ["salamanderRemovedAt"] = Math.Round(salamanderRemoved, 2),
                ["babauLifetimeEnd"] = Math.Round(babauEnd, 2), ["babauRemovedAt"] = Math.Round(babauRemoved, 2),
                ["atSalamanderExpiry"] = atSalamanderExpiry,
                ["afterBoth"] = new JObject { ["independent"] = State(independent), ["independentBuff"] = BuffOf(main, buffBlueprint) != null,
                    ["ownedSalamanderViews"] = OwnedSalamanderViews() }
            };
            string salamanderVerdict = TabletopS6Measures.ExpiryVerdict(salamanderEnd, salamanderRemoved, 1, 15);
            string babauVerdict = TabletopS6Measures.ExpiryVerdict(babauEnd, babauRemoved, 1, 15);
            if (salamanderVerdict != null) problems.Add("reload: Salamander " + salamanderVerdict);
            if (babauVerdict != null) problems.Add("reload: Babau " + babauVerdict);
            if (atSalamanderExpiry == null || !(bool)atSalamanderExpiry["babau"]["present"]) problems.Add("reload: the Babau did not survive the Salamander's expiry");
            if (!Present(independent) || !SalamanderAttached(independent)) problems.Add("reload: the independent Salamander or its presentation did not survive the expiries");
            if (BuffOf(main, buffBlueprint) == null) problems.Add("reload: the independent buff did not survive the expiries");
            if (OwnedSalamanderViews() != 1) problems.Add("reload: product Salamander view resources do not match the one surviving Salamander");
            // A named summon this fixture's cast produced that is somehow still present is the probe's to release.
            foreach (UnitEntityData summon in new[] { salamander, babau }) if (Present(summon) && !created.Contains(summon)) created.Add(summon);
        }

        /// <summary>Distinct product-owned Salamander view ids among loaded objects (one per attached view).</summary>
        private static int OwnedSalamanderViews()
        {
            return Resources.FindObjectsOfTypeAll(typeof(Mesh)).Select(o => o.name)
                .Where(n => TabletopS6Measures.OwnedKind(n) == "Mesh").Distinct(StringComparer.Ordinal).Count();
        }
    }

    /// <summary>
    /// kmgS6PresentationCost (Tabletop S6, VER-03 performance). Mode "route": eight product Salamanders summoned by the
    /// main character (caster level 20, brains off) move as one group along a fixed navmesh route under a fixed camera,
    /// three repeats of an idle window and an out-and-back; every frame's unscaled time and each unit's first motion after
    /// its command are recorded. Mode "cycles": ten cycles of three Salamanders summoned at caster level 2, moved briefly,
    /// and left to their native expiry, with an object and memory census before the first cycle and after each despawn.
    /// Frame-rate caps (vSync, target frame rate) are lifted only inside the measurement and restored. No video or
    /// screenshot is written. Verdicts against the pre-registered thresholds are computed offline; this probe fails only
    /// when its own procedure fails (a missing summon, a route too short, a unit that never expired).
    /// </summary>
    internal sealed class TabletopS6PresentationCostProbe : TabletopS6ProbeBase
    {
        private const int GroupSize = 8, Repeats = 3, Cycles = 10, CycleGroup = 3;

        public TabletopS6PresentationCostProbe(string mode) : base(mode) { }

        protected override IEnumerable<object> Body()
        {
            if (mode == "route") return Route();
            if (mode == "cycles") return CycleRun();
            problems.Add("unknown mode " + mode);
            return new object[0];
        }

        private void LiftFrameCaps()
        {
            int vsync = QualitySettings.vSyncCount, target = Application.targetFrameRate;
            result["frameCapsBefore"] = new JObject { ["vSyncCount"] = vsync, ["targetFrameRate"] = target };
            Hold("frame caps", () => { QualitySettings.vSyncCount = vsync; Application.targetFrameRate = target; });
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        private JObject Display()
        {
            Camera camera = Camera.main;
            return new JObject
            {
                ["screen"] = Screen.width + "x" + Screen.height, ["fullScreen"] = Screen.fullScreen, ["quality"] = QualitySettings.GetQualityLevel(),
                ["vSyncCount"] = QualitySettings.vSyncCount, ["targetFrameRate"] = Application.targetFrameRate,
                ["cameraPosition"] = camera == null ? null : new JArray(Math.Round(camera.transform.position.x, 2), Math.Round(camera.transform.position.y, 2), Math.Round(camera.transform.position.z, 2)),
                ["cameraEuler"] = camera == null ? null : new JArray(Math.Round(camera.transform.eulerAngles.x, 1), Math.Round(camera.transform.eulerAngles.y, 1), Math.Round(camera.transform.eulerAngles.z, 1)),
                ["cameraFov"] = camera == null ? (double?)null : Math.Round(camera.fieldOfView, 2)
            };
        }

        private static JObject Stats(IEnumerable<double> values)
        {
            TabletopS6Measures.Summary s = TabletopS6Measures.Summarize(values);
            return new JObject { ["count"] = s.Count, ["mean"] = Math.Round(s.Mean, 3), ["median"] = Math.Round(s.Median, 3), ["p95"] = Math.Round(s.P95, 3),
                ["p99"] = Math.Round(s.P99, 3), ["max"] = Math.Round(s.Max, 3), ["min"] = Math.Round(s.Min, 3) };
        }

        private IEnumerable<object> Summon(int count, int casterLevel, List<UnitEntityData> into, JArray rows)
        {
            var ability = Blueprint<BlueprintAbility>(SalamanderSummon);
            if (ability == null) { problems.Add("the product Salamander summon is missing"); yield break; }
            for (int i = 0; i < count; i++)
            {
                var row = new JObject(); rows.Add(row);
                Vector3 point = Spot(origin, forward * 3f + right * ((i % 4) - 1.5f) * 1.2f);
                foreach (object step in CastSummon(ability, casterLevel, point, row, into)) yield return step;
            }
            foreach (object step in Until(() => into.All(u => AppearDone(u) && SalamanderAttached(u)), 20f)) yield return step;
            if (!into.All(u => AppearDone(u) && SalamanderAttached(u))) problems.Add("a summoned Salamander did not appear with its product presentation");
            foreach (UnitEntityData unit in into) { SetBrain(unit, false); Wake(unit); }
        }

        private static UnitMoveTo Command(UnitEntityData unit, Vector3 to)
        {
            var move = new UnitMoveTo(to, .3f);
            move.Init(unit);
            if (move.CanStart) unit.Commands.Run(move);
            return move;
        }

        private IEnumerable<object> Route()
        {
            var units = new List<UnitEntityData>();
            var casts = new JArray(); result["casts"] = casts;
            foreach (object step in Summon(GroupSize, 20, units, casts)) yield return step;
            if (problems.Count > 0 || units.Count != GroupSize) { problems.Add("route: expected " + GroupSize + " summons, got " + units.Count); yield break; }

            // The group forms two rows ahead of each line, so the main character (behind the start) is never in a slot.
            const float rowDepth = 1.4f;
            Vector3 start = Spot(origin, forward * 2.5f);
            Vector3 far = ObstacleAnalyzer.TraceAlongNavmesh(start, start + forward * (7f + rowDepth));
            float length = Mathf.Max(0f, Vector3.Distance(start, far) - rowDepth);
            Vector3 end = start + forward * length;
            result["route"] = new JObject { ["start"] = new JArray(Math.Round(start.x, 2), Math.Round(start.y, 2), Math.Round(start.z, 2)),
                ["end"] = new JArray(Math.Round(end.x, 2), Math.Round(end.y, 2), Math.Round(end.z, 2)), ["meters"] = Math.Round(length, 2) };
            if (length < 4) { problems.Add("route: the navmesh route is only " + Math.Round(length, 2) + " m"); yield break; }
            Vector3[] slots = Enumerable.Range(0, GroupSize).Select(i => right * (((i % 4) - 1.5f) * 1.4f) + forward * ((i / 4) * rowDepth)).ToArray();

            UnitMoveTo[] home = units.Select((u, i) => Command(u, start + slots[i])).ToArray();
            foreach (object step in Until(() => home.All(m => m.IsFinished), 30f)) yield return step;

            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            if (rig == null) { problems.Add("route: the native camera rig is unavailable"); yield break; }
            Vector3 previous = rig.GetPosition();
            Hold("camera", () => rig.ScrollToImmediately(previous));
            rig.ScrollToImmediately((start + end) / 2f);
            LiftFrameCaps();
            foreach (object step in Frames(60)) yield return step;
            result["displayAtStart"] = Display();

            var repeats = new JArray(); result["repeats"] = repeats;
            for (int r = 0; r < Repeats; r++)
            {
                var repeat = new JObject(); repeats.Add(repeat);
                var idle = new List<double>();
                float idleUntil = Time.realtimeSinceStartup + 3f;
                while (Time.realtimeSinceStartup < idleUntil) { yield return null; idle.Add(Time.unscaledDeltaTime * 1000.0); }
                repeat["idleFrameMs"] = Stats(idle);
                var moving = new List<double>();
                var latencyMs = new List<double>();
                var latencyFrames = new List<double>();
                var legs = new JArray(); repeat["legs"] = legs;
                for (int leg = 0; leg < 2; leg++)
                {
                    Vector3 target = leg == 0 ? end : start;
                    Vector3[] from = units.Select(u => u.Position).ToArray();
                    float issued = Time.realtimeSinceStartup;
                    UnitMoveTo[] moves = units.Select((u, i) => Command(u, target + slots[i])).ToArray();
                    var moved = new float?[units.Count];
                    var movedFrame = new int?[units.Count];
                    int frames = 0;
                    float deadline = issued + 30f;
                    while (Time.realtimeSinceStartup < deadline && !moves.All(m => m.IsFinished))
                    {
                        yield return null;
                        frames++;
                        moving.Add(Time.unscaledDeltaTime * 1000.0);
                        for (int i = 0; i < units.Count; i++)
                        {
                            if (moved[i].HasValue) continue;
                            Vector3 d = units[i].Position - from[i]; d.y = 0;
                            if (d.magnitude > 0.05f) { moved[i] = Time.realtimeSinceStartup - issued; movedFrame[i] = frames; }
                        }
                    }
                    foreach (int i in Enumerable.Range(0, units.Count).Where(i => moved[i].HasValue))
                    { latencyMs.Add(moved[i].Value * 1000.0); latencyFrames.Add(movedFrame[i].Value); }
                    legs.Add(new JObject { ["seconds"] = Math.Round(Time.realtimeSinceStartup - issued, 3), ["frames"] = frames,
                        ["finished"] = moves.Count(m => m.IsFinished), ["moved"] = moved.Count(m => m.HasValue),
                        ["arrivalErrorMax"] = Math.Round(units.Select((u, i) => (double)Vector3.Distance(u.Position, target + slots[i])).Max(), 3) });
                    if (!moves.All(m => m.IsFinished)) problems.Add("route: repeat " + r + " leg " + leg + " did not finish");
                    if (moved.Any(m => !m.HasValue)) problems.Add("route: repeat " + r + " leg " + leg + " had a unit that never moved");
                }
                repeat["movingFrameMs"] = Stats(moving);
                repeat["firstMotionMs"] = Stats(latencyMs);
                repeat["firstMotionFrames"] = Stats(latencyFrames);
                repeat["movingFrameMsRaw"] = new JArray(moving.Select(v => (object)Math.Round(v, 2)).ToArray());
            }
            result["displayAtEnd"] = Display();
            result["attachedAtEnd"] = units.Count(SalamanderAttached);
            RestoreNow("frame caps");
            RestoreNow("camera");
            var teardown = new JObject(); result["teardown"] = teardown;
            foreach (object step in DestroyOwned(units, teardown, "unsettled")) yield return step;
        }

        // Built by hand: the game's JSON defaults serialize dictionaries as arrays, so JObject.FromObject refuses them.
        private static JObject Counts(Dictionary<string, int> counts)
        {
            var value = new JObject();
            foreach (KeyValuePair<string, int> entry in counts.OrderBy(e => e.Key, StringComparer.Ordinal)) value[entry.Key] = entry.Value;
            return value;
        }

        private JObject Census()
        {
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(UnityEngine.Object));
            var byType = new Dictionary<string, int>(StringComparer.Ordinal);
            var owned = new Dictionary<string, int>(StringComparer.Ordinal);
            var productBehaviours = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (UnityEngine.Object item in all)
            {
                if (item == null) continue;
                Type type = item.GetType();
                if (type == typeof(GameObject) || type == typeof(Mesh) || type == typeof(Material) || type == typeof(Texture2D) || type.Name == "AnimationClip")
                    byType[type.Name] = (byType.TryGetValue(type.Name, out int n) ? n : 0) + 1;
                string kind = TabletopS6Measures.OwnedKind(item.name);
                if (kind != null) owned[type.Name + ":" + kind] = (owned.TryGetValue(type.Name + ":" + kind, out int k) ? k : 0) + 1;
                if (type.Assembly == product && item is MonoBehaviour)
                    productBehaviours[type.Name] = (productBehaviours.TryGetValue(type.Name, out int p) ? p : 0) + 1;
            }
            var census = new JObject
            {
                ["objects"] = all.Length, ["units"] = Game.Instance.State.Units.Count(),
                ["byType"] = Counts(byType), ["salamanderOwned"] = Counts(owned), ["productBehaviours"] = Counts(productBehaviours),
                ["managedBytes"] = GC.GetTotalMemory(true)
            };
            Type profiler = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEngine.Profiling.Profiler", false)).FirstOrDefault(t => t != null);
            foreach (string name in new[] { "GetMonoUsedSizeLong", "GetTotalAllocatedMemoryLong", "GetTotalReservedMemoryLong" })
            {
                MethodInfo method = profiler == null ? null : profiler.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                object measured = method == null ? null : method.Invoke(null, null);
                census[name] = measured is long ? (JToken)(long)measured : null;
            }
            return census;
        }

        private IEnumerable<object> CycleRun()
        {
            var cycles = new JArray(); result["cycles"] = cycles;
            foreach (object step in RealSeconds(2f)) yield return step;
            result["censusBefore"] = Census();
            for (int c = 0; c < Cycles; c++)
            {
                var cycle = new JObject { ["index"] = c }; cycles.Add(cycle);
                var units = new List<UnitEntityData>();
                var casts = new JArray(); cycle["casts"] = casts;
                foreach (object step in Summon(CycleGroup, 2, units, casts)) yield return step;
                if (units.Count != CycleGroup) { problems.Add("cycle " + c + ": expected " + CycleGroup + " summons"); yield break; }
                cycle["lifetimes"] = new JArray(units.Select(u => (object)(Remaining(u).HasValue ? Math.Round(Remaining(u).Value, 2) : (double?)null)).ToArray());
                // A short commanded out-and-back so each trail lays and folds.
                Vector3[] from = units.Select(u => u.Position).ToArray();
                UnitMoveTo[] outward = units.Select((u, i) => Command(u, Spot(from[i], forward * 3f))).ToArray();
                foreach (object step in Until(() => outward.All(m => m.IsFinished), 8f)) yield return step;
                UnitMoveTo[] back = units.Select((u, i) => Command(u, from[i])).ToArray();
                foreach (object step in Until(() => back.All(m => m.IsFinished), 8f)) yield return step;
                double start = Now;
                foreach (object step in Until(() => units.All(u => !Present(u)), 40f)) yield return step;
                cycle["expiredAfterGameSeconds"] = Math.Round(Now - start, 2);
                string[] lingering = units.Where(Present).Select(u => u.UniqueId).ToArray();
                if (lingering.Length > 0) { problems.Add("cycle " + c + ": summons did not expire: " + string.Join(",", lingering)); yield break; }
                foreach (UnitEntityData unit in units) created.Remove(unit);
                foreach (object step in RealSeconds(2f)) yield return step;
                cycle["census"] = Census();
            }
        }
    }
}
