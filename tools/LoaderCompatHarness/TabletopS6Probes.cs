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
            // An aborted probe can still have a cast in flight: own whatever it summoned and cancel exactly its command,
            // then end the suspended script (its finally blocks return any ability loan) before the named restorations.
            Cast[] pending = casts.ToArray();
            releases.Add(new KeyValuePair<string, Action>("in-flight casts", () =>
            {
                foreach (Cast cast in pending)
                {
                    foreach (UnitEntityData unit in cast.All) if (!created.Contains(unit)) created.Add(unit);
                    StopCast(cast);
                }
            }));
            releases.Add(new KeyValuePair<string, Action>("probe script", () => script.Dispose()));
            CleanupReport first = ProbeCleanup.RunAll(releases);
            releases.Clear();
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
            CleanupReport rest = ProbeCleanup.RunAll(releases);
            first.Attempted.AddRange(rest.Attempted);
            first.Failures.AddRange(rest.Failures);
            return first;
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
            return life == null || life.EndTime == TimeSpan.MaxValue ? (double?)null : (life.EndTime - Game.Instance.Player.GameTime).TotalSeconds;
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
            internal readonly List<UnitEntityData> All = new List<UnitEntityData>();
        }

        /// <summary>
        /// Ends a cast's native work exactly: the command is interrupted if it is still running, and its execution
        /// process, which outlives the command, is detached if it has not ended. Nothing else is touched.
        /// </summary>
        private void StopCast(Cast cast)
        {
            UnitUseAbility command = cast.Command;
            if (command == null) return;
            if (!command.IsFinished) { main.Commands.InterruptAll(c => ReferenceEquals(c, command)); main.Commands.RemoveFinishedAndUpdateQueue(); }
            if (command.ExecutionProcess != null && !command.ExecutionProcess.IsEnded) command.ExecutionProcess.Detach();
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
                if (execution == null || !(ReferenceEquals(evt.Context, execution) || ReferenceEquals(evt.Context.SourceAbilityContext, execution))) continue;
                // Owned from the rule event onward, every one of them: a second summon from one cast is a problem, not unowned.
                if (cast.Summoned == null) cast.Summoned = evt.SummonedUnit;
                if (!cast.All.Contains(evt.SummonedUnit)) cast.All.Add(evt.SummonedUnit);
                if (!created.Contains(evt.SummonedUnit)) created.Add(evt.SummonedUnit);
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
                    yield return null;
                }
                StopCast(cast);
                RestoreNow(loan);
                yield return null;
                if (cast.Summoned != null && !into.Contains(cast.Summoned)) into.Add(cast.Summoned);
                row["result"] = cast.Command.Result.ToString();
                row["summoned"] = cast.Summoned == null ? null : cast.Summoned.UniqueId;
                row["summonCount"] = cast.All.Count;
                if (cast.Summoned == null || cast.Command.Result != Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success)
                    problems.Add(ability.name + ": the cast did not complete with a summon (" + cast.Command.Result + ")");
                if (cast.All.Count > 1) problems.Add(ability.name + ": one cast produced " + cast.All.Count + " summons");
            }
            finally
            {
                // An exception or a disposed script stops the cast's native work before its loan returns.
                try { StopCast(cast); } catch (Exception exception) { problems.Add("stop cast: " + exception.GetType().Name + ": " + exception.Message); }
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
            // An unsettled unit stays owned, so Release tries again.
            foreach (UnitEntityData unit in list.Where(u => u.Destroyed)) created.Remove(unit);
        }

        /// <summary>
        /// The live product presentation on a Salamander view: the attachment's own Live contract (its owned mesh on the body
        /// renderer, native actions unchanged, not released), the body renderer enabled and active, and the body mesh the
        /// one this view owns by name (KMG_SalamanderHuman_&lt;view instance id&gt;_Mesh). Present in v0.0.202 and v0.0.203.
        /// </summary>
        protected bool SalamanderLive(UnitEntityData unit)
        {
            if (unit == null || unit.Destroyed || unit.View == null) return false;
            MonoBehaviour attachment = unit.View.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Assembly == product && c.GetType().Name == "SalamanderHumanVisualAttachment");
            if (attachment == null || !attachment.enabled) return false;
            PropertyInfo live = attachment.GetType().GetProperty("Live", Any), body = attachment.GetType().GetProperty("Body", Any);
            var renderer = body == null ? null : body.GetValue(attachment, null) as SkinnedMeshRenderer;
            return live != null && (bool)live.GetValue(attachment, null) && renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy &&
                renderer.sharedMesh != null && renderer.sharedMesh.name == TabletopS6Measures.SalamanderOwnedPrefix + unit.View.GetInstanceID() + "_Mesh";
        }

        /// <summary>
        /// A named member (property, or field) of the product attachment on a Salamander view; null where the view, the
        /// attachment or the member is absent. The trail members (TrailFolds, AppliedFrame, DriverStopped) exist in v0.0.203
        /// and not in v0.0.202, so their absence identifies a build without the trail.
        /// </summary>
        protected object AttachmentMember(UnitEntityData unit, string name)
        {
            if (unit == null || unit.Destroyed || unit.View == null) return null;
            MonoBehaviour attachment = unit.View.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Assembly == product && c.GetType().Name == "SalamanderHumanVisualAttachment");
            if (attachment == null) return null;
            PropertyInfo property = attachment.GetType().GetProperty(name, Any);
            if (property != null) return property.GetValue(attachment, null);
            FieldInfo field = attachment.GetType().GetField(name, Any);
            return field == null ? null : field.GetValue(attachment);
        }

        protected int? TrailFolds(UnitEntityData unit)
        {
            object value = AttachmentMember(unit, "TrailFolds");
            return value == null ? (int?)null : Convert.ToInt32(value);
        }

        /// <summary>
        /// Exact objects that must not outlive a summoned Salamander, captured as soon as its presentation settles: its view's
        /// root GameObject, and the attachment's own resource set as the product itself enumerates it for cleanup
        /// (CaptureOwnedResources, present in v0.0.202 and v0.0.203: mesh, paint, owned materials, tail root and bones,
        /// player, clip, tail action and owned animation set). Native shared assets are not in either set. Null when the
        /// attachment's own enumeration is unavailable, which the caller reports.
        /// </summary>
        protected List<UnityEngine.Object> OwnedSnapshot(UnitEntityData unit)
        {
            if (unit == null || unit.Destroyed || unit.View == null) return null;
            MonoBehaviour attachment = unit.View.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Assembly == product && c.GetType().Name == "SalamanderHumanVisualAttachment");
            MethodInfo capture = attachment == null ? null : attachment.GetType().GetMethod("CaptureOwnedResources", Any, null, Type.EmptyTypes, null);
            if (capture == null) return null;
            var owned = new List<UnityEngine.Object> { unit.View.gameObject };
            foreach (UnityEngine.Object value in (UnityEngine.Object[])capture.Invoke(attachment, null))
                if (value != null && !owned.Contains(value)) owned.Add(value);
            return owned;
        }
    }

    /// <summary>
    /// kmgS6Lifecycle (Tabletop S6, VER-03 persistence). Mode "cast": in the fixture save the main character casts the
    /// product's SM V Salamander (caster level 6) and SM V Babau (caster level 20) as native commands; a same-blueprint
    /// Salamander is spawned without any summoner (the engine's own faction switch to the party, brain off) and a native
    /// buff is placed on the main character as independently owned controls. Each participant is named, the game is
    /// saved through Game.SaveGame, and the process ends. Mode "reload" (a fresh process loading that save): the summons
    /// keep their summoner, their native lifetime ends exactly as saved (each name carries its saved end), and live
    /// product presentation re-attaches; game time then runs to each summon's native expiry, judged against the saved
    /// end. The independent Salamander (alive, live presentation) and the main character's buff (identified by its saved
    /// end) must survive both expiries, the Babau the Salamander's, both summons must stay gone, and the only product
    /// Salamander mesh left must be the survivor's own.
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

        private static long EndTicks(UnitEntityData unit)
        {
            // A permanent (TimeSpan.MaxValue) or already expired lifetime is no native lifetime for this probe.
            Buff life = BuffOf(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
            if (life == null || life.EndTime == TimeSpan.MaxValue || life.EndTime <= Game.Instance.Player.GameTime) return 0;
            return life.EndTime.Ticks;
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
            if (buff == null || buff.EndTime == TimeSpan.MaxValue) { problems.Add("cast: the independent buff was not applied with a finite end"); yield break; }
            Hold("independent buff", () => { if (main.Descriptor.Buffs.RawFacts.Contains(buff)) main.Descriptor.Buffs.RemoveFact(buff); });

            foreach (object step in Until(() => AppearDone(salamander) && AppearDone(babau) && SalamanderLive(salamander) && SalamanderLive(independent), 20f)) yield return step;
            result["independentIsEnemyOfMain"] = main.IsEnemy(independent);
            long salamanderEnd = EndTicks(salamander), babauEnd = EndTicks(babau), buffEnd = buff.EndTime.Ticks;
            var before = new JObject { ["salamander"] = State(salamander), ["babau"] = State(babau), ["independent"] = State(independent),
                ["salamanderLive"] = SalamanderLive(salamander), ["independentLive"] = SalamanderLive(independent),
                ["salamanderEndSeconds"] = Math.Round(TimeSpan.FromTicks(salamanderEnd).TotalSeconds, 3), ["babauEndSeconds"] = Math.Round(TimeSpan.FromTicks(babauEnd).TotalSeconds, 3),
                ["independentBuffEndSeconds"] = Math.Round(TimeSpan.FromTicks(buffEnd).TotalSeconds, 3), ["gameSeconds"] = Math.Round(Now, 3),
                ["independentBuff"] = main.Descriptor.Buffs.RawFacts.Contains(buff), ["saveAllowed"] = Game.Instance.SaveManager.IsSaveAllowed() };
            result["beforeSave"] = before;
            if (!SalamanderLive(salamander) || !SalamanderLive(independent)) problems.Add("cast: a Salamander's product presentation is not live");
            if (!AppearDone(salamander) || !AppearDone(babau)) problems.Add("cast: a summon's appearance did not complete");
            if (SummonerOf(salamander) != main || SummonerOf(babau) != main) problems.Add("cast: a summon does not record the main character as its summoner");
            if (salamanderEnd <= 0 || babauEnd <= 0) problems.Add("cast: a summon has no native lifetime");
            if (independent.Get<UnitPartSummonedMonster>() != null) problems.Add("cast: the independent Salamander has a summoner part");
            if (independent.Descriptor.State.IsDead) problems.Add("cast: the independent Salamander is dead");
            if (main.IsEnemy(independent)) problems.Add("cast: the independent Salamander is hostile to the party");
            if (!Game.Instance.SaveManager.IsSaveAllowed()) problems.Add("cast: native save admission refused");
            if (problems.Count > 0) yield break;

            // Each name carries the absolute end the fresh process must find unchanged: the summons' native lifetime ends,
            // and on the independent Salamander the end of the main character's independent buff (its identity).
            salamander.Descriptor.CustomName = TabletopS6Measures.EncodeName(Names[0], salamanderEnd);
            babau.Descriptor.CustomName = TabletopS6Measures.EncodeName(Names[1], babauEnd);
            independent.Descriptor.CustomName = TabletopS6Measures.EncodeName(Names[2], buffEnd);
            bool saved = false;
            Game.Instance.SaveGame(Game.Instance.SaveManager.CreateNewSave(SaveLabel), () => saved = true);
            foreach (object step in Until(() => saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess, 120f)) yield return step;
            bool finished = saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess;
            result["afterSave"] = new JObject { ["finished"] = finished, ["salamander"] = State(salamander), ["babau"] = State(babau), ["independent"] = State(independent) };
            if (!finished) problems.Add("cast: the save did not finish");
            // The running process ends with this launch; the owned units and the buff are released with the probe.
        }

        private static UnitEntityData Named(string prefix, out long ticks)
        {
            ticks = 0;
            foreach (UnitEntityData unit in Game.Instance.State.Units)
            {
                long value;
                if (unit != null && !unit.Destroyed && TabletopS6Measures.TryDecodeName(unit.Descriptor.CustomName, prefix, out value)) { ticks = value; return unit; }
            }
            return null;
        }

        private Buff IndependentBuff(BlueprintBuff blueprint, long endTicks)
        {
            return blueprint == null ? null : main.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => ReferenceEquals(b.Blueprint, blueprint) && b.EndTime.Ticks == endTicks);
        }

        /// <summary>The very buff instance found at load is still on the main character, unchanged in its end.</summary>
        private bool BuffHeld(Buff buff, long endTicks)
        {
            return buff != null && main.Descriptor.Buffs.RawFacts.Contains(buff) && buff.EndTime.Ticks == endTicks;
        }

        private bool IndependentAlive(UnitEntityData independent)
        {
            return Present(independent) && !independent.Descriptor.State.IsDead && SalamanderLive(independent);
        }

        private IEnumerable<object> Reload()
        {
            long salamanderEndTicks, babauEndTicks, buffEndTicks;
            UnitEntityData salamander = Named(Names[0], out salamanderEndTicks), babau = Named(Names[1], out babauEndTicks), independent = Named(Names[2], out buffEndTicks);
            result["found"] = new JArray(salamander != null, babau != null, independent != null);
            // Owned from identification: whatever is still present when the probe ends (an early exit included) is released.
            foreach (UnitEntityData unit in new[] { salamander, babau, independent }) if (unit != null && !created.Contains(unit)) created.Add(unit);
            if (salamander == null || babau == null || independent == null) { problems.Add("reload: a named participant is missing"); yield break; }
            var buffBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(IndependentBuffGuid);
            Buff buff = IndependentBuff(buffBlueprint, buffEndTicks);
            if (buff != null) Hold("independent buff", () => { if (main.Descriptor.Buffs.RawFacts.Contains(buff)) main.Descriptor.Buffs.RemoveFact(buff); });
            Wake(independent);
            foreach (object step in Until(() => SalamanderLive(salamander) && SalamanderLive(independent) && babau.View != null, 20f)) yield return step;

            double savedSalamanderEnd = TimeSpan.FromTicks(salamanderEndTicks).TotalSeconds, savedBabauEnd = TimeSpan.FromTicks(babauEndTicks).TotalSeconds;
            double loadedSalamanderEnd = EndTicks(salamander) > 0 ? TimeSpan.FromTicks(EndTicks(salamander)).TotalSeconds : double.NaN;
            double loadedBabauEnd = EndTicks(babau) > 0 ? TimeSpan.FromTicks(EndTicks(babau)).TotalSeconds : double.NaN;
            var atLoad = new JObject { ["salamander"] = State(salamander), ["babau"] = State(babau), ["independent"] = State(independent),
                ["salamanderLive"] = SalamanderLive(salamander), ["independentLive"] = SalamanderLive(independent), ["independentBuff"] = buff != null,
                ["gameSeconds"] = Math.Round(Now, 3), ["savedSalamanderEnd"] = Math.Round(savedSalamanderEnd, 3), ["loadedSalamanderEnd"] = double.IsNaN(loadedSalamanderEnd) ? null : (JToken)Math.Round(loadedSalamanderEnd, 3),
                ["savedBabauEnd"] = Math.Round(savedBabauEnd, 3), ["loadedBabauEnd"] = double.IsNaN(loadedBabauEnd) ? null : (JToken)Math.Round(loadedBabauEnd, 3) };
            result["atLoad"] = atLoad;
            if (buff == null) problems.Add("reload: the independent buff (by its saved end) did not survive the load");
            if (SummonerOf(salamander) != main || SummonerOf(babau) != main) problems.Add("reload: a summon lost its summoner record");
            if (independent.Get<UnitPartSummonedMonster>() != null) problems.Add("reload: the independent Salamander gained a summoner part");
            if (!SalamanderLive(salamander)) problems.Add("reload: the summoned Salamander's product presentation is not live after the load");
            if (!IndependentAlive(independent)) problems.Add("reload: the independent Salamander is not alive with live presentation after the load");
            string salamanderContinuity = TabletopS6Measures.LifetimeContinuity(salamanderEndTicks, EndTicks(salamander), TimeSpan.TicksPerSecond / 10);
            string babauContinuity = TabletopS6Measures.LifetimeContinuity(babauEndTicks, EndTicks(babau), TimeSpan.TicksPerSecond / 10);
            if (salamanderContinuity != null) problems.Add("reload: Salamander " + salamanderContinuity);
            if (babauContinuity != null) problems.Add("reload: Babau " + babauContinuity);
            if (problems.Count > 0) yield break;

            // Expiry is judged against the end written into the save, not against a value read after the load.
            double start = Now, salamanderEnd = savedSalamanderEnd - start, babauEnd = savedBabauEnd - start;
            double salamanderRemoved = -1, babauRemoved = -1;
            JObject atSalamanderExpiry = null;
            float realDeadline = Time.realtimeSinceStartup + (float)babauEnd + 120f;
            while (Time.realtimeSinceStartup < realDeadline && (salamanderRemoved < 0 || babauRemoved < 0) && Now - start < babauEnd + 30)
            {
                double t = Now - start;
                if (salamanderRemoved < 0 && !Present(salamander))
                {
                    salamanderRemoved = t;
                    atSalamanderExpiry = new JObject { ["t"] = Math.Round(t, 2), ["babau"] = State(babau), ["independent"] = State(independent),
                        ["independentAlive"] = IndependentAlive(independent), ["independentBuff"] = BuffHeld(buff, buffEndTicks) };
                }
                if (babauRemoved < 0 && !Present(babau)) babauRemoved = t;
                yield return null;
            }
            foreach (object step in RealSeconds(2f)) yield return step;
            Mesh[] ownedMeshes = Resources.FindObjectsOfTypeAll(typeof(Mesh)).OfType<Mesh>().Where(m => TabletopS6Measures.OwnedKind(m.name) == "Mesh").ToArray();
            SkinnedMeshRenderer survivorBody = independent.View == null ? null : independent.View.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r != null && ownedMeshes.Contains(r.sharedMesh));
            bool ownedMatchesSurvivor = ownedMeshes.Length == 1 && survivorBody != null && ReferenceEquals(survivorBody.sharedMesh, ownedMeshes[0]);
            bool summonsGone = !Present(salamander) && !Present(babau);
            result["expiry"] = new JObject
            {
                ["salamanderLifetimeEnd"] = Math.Round(salamanderEnd, 2), ["salamanderRemovedAt"] = Math.Round(salamanderRemoved, 2),
                ["babauLifetimeEnd"] = Math.Round(babauEnd, 2), ["babauRemovedAt"] = Math.Round(babauRemoved, 2),
                ["atSalamanderExpiry"] = atSalamanderExpiry,
                ["afterBoth"] = new JObject { ["independent"] = State(independent), ["independentAlive"] = IndependentAlive(independent),
                    ["independentBuff"] = BuffHeld(buff, buffEndTicks), ["summonsGone"] = summonsGone,
                    ["ownedSalamanderMeshes"] = new JArray(ownedMeshes.Select(m => (object)m.name).ToArray()), ["ownedMeshIsSurvivors"] = ownedMatchesSurvivor }
            };
            string salamanderVerdict = TabletopS6Measures.ExpiryVerdict(salamanderEnd, salamanderRemoved, 1, 15);
            string babauVerdict = TabletopS6Measures.ExpiryVerdict(babauEnd, babauRemoved, 1, 15);
            if (salamanderVerdict != null) problems.Add("reload: Salamander " + salamanderVerdict);
            if (babauVerdict != null) problems.Add("reload: Babau " + babauVerdict);
            if (atSalamanderExpiry == null || !(bool)atSalamanderExpiry["babau"]["present"] || (bool)atSalamanderExpiry["babau"]["dead"]) problems.Add("reload: the Babau did not survive the Salamander's expiry");
            if (atSalamanderExpiry != null && (!(bool)atSalamanderExpiry["independentAlive"] || !(bool)atSalamanderExpiry["independentBuff"])) problems.Add("reload: an independent control did not survive the Salamander's expiry");
            if (!summonsGone) problems.Add("reload: a summon is present again after its expiry");
            if (!IndependentAlive(independent)) problems.Add("reload: the independent Salamander is not alive with live presentation after the expiries");
            if (!BuffHeld(buff, buffEndTicks)) problems.Add("reload: the independent buff instance found at load did not survive the expiries");
            if (!ownedMatchesSurvivor) problems.Add("reload: product Salamander meshes are not exactly the surviving Salamander's own");
        }
    }

    /// <summary>
    /// kmgS6PresentationCost (Tabletop S6, VER-03 performance). Mode "route": eight product Salamanders summoned by the
    /// main character (caster level 20, brains off) move as one group along a fixed navmesh route under a fixed camera,
    /// three repeats of an idle window and an out-and-back; every frame's unscaled time and each unit's first motion after
    /// its command are recorded; the formation must settle and every leg's commands must be accepted, finish without failing,
    /// progress toward their targets and arrive within the bound. Mode "cycles": ten cycles of three Salamanders summoned at
    /// caster level 5, each still holding at least eight seconds of lifetime when an out-and-back is commanded that every
    /// one must complete, then left to their native expiry; the exact units and owned objects captured before the despawn
    /// must all be gone after it, with an object and memory census before the first cycle and after each despawn.
    /// Frame-rate caps (vSync, target frame rate) are lifted only inside the measurement and restored. No video or
    /// screenshot is written. Verdicts against the pre-registered thresholds are computed offline; this probe fails only
    /// when its own procedure fails (a missing summon, a route too short, a unit that never expired).
    /// </summary>
    internal sealed class TabletopS6PresentationCostProbe : TabletopS6ProbeBase
    {
        private const int GroupSize = 8, Repeats = 3, Cycles = 10, CycleGroup = 3, CycleCasterLevel = 6;
        // Arrival bound for a commanded slot (just over one 1.4 m slot spacing; the first round's worst leg was 1.12 m);
        // the lifetime every cycle summon must have left when moved (more than the two 8 s leg allowances); the out-leg
        // progress each must make; the bounded wait for native view teardown after removal; and the trail driver's
        // minimum applied frames over the timed route on a build that has the trail.
        private const double ArrivalBound = 1.5, MinimumLifetimeAtMove = 17.0, MinimumCycleProgress = 1.5;
        private const float TeardownSettleSeconds = 10f;
        private const int MinimumAppliedFrames = 30, FixedWidth = 1280, FixedHeight = 720;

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
            foreach (object step in Until(() => into.All(u => AppearDone(u) && SalamanderLive(u)), 20f)) yield return step;
            if (into.Count != count || !into.All(u => AppearDone(u) && SalamanderLive(u))) problems.Add("a summoned Salamander did not appear with live product presentation");
            foreach (UnitEntityData unit in into) { SetBrain(unit, false); Wake(unit); }
        }

        private static UnitMoveTo Command(UnitEntityData unit, Vector3 to, List<string> refused)
        {
            var move = new UnitMoveTo(to, .3f);
            move.Init(unit);
            if (move.CanStart) unit.Commands.Run(move);
            else refused.Add(unit.UniqueId);
            return move;
        }

        /// <summary>
        /// A move that did not finish. The native result is recorded (Results) but not required to be Success: in a crowded
        /// group a unit whose exact slot point is occupied by a neighbour ends its move without Success while standing within
        /// the arrival bound (seen on the v0.0.202 baseline, 3-6 of 8 formation commands); arrival is gated by distance.
        /// </summary>
        private static bool Failed(UnitMoveTo move)
        {
            return !move.IsFinished;
        }

        private static JObject Results(IEnumerable<UnitMoveTo> moves)
        {
            var counts = new JObject();
            foreach (IGrouping<string, UnitMoveTo> group in moves.GroupBy(m => m.IsFinished ? m.Result.ToString() : "Unfinished").OrderBy(g => g.Key, StringComparer.Ordinal))
                counts[group.Key] = group.Count();
            return counts;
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

            // A settled start (untimed setup): every unit's formation command accepted and finished, and every unit within the
            // arrival bound. A unit still outside it is sent to its slot again, up to three attempts in all: an intermittent
            // native pathfinding exception (UnitMovementAgent.OnPathComplete) can strand one unit on the prior stable build.
            var refused = new List<string>();
            var attempts = new JArray();
            double homeError = double.MaxValue;
            bool homeFinished = false;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                int[] outside = Enumerable.Range(0, units.Count).Where(i => Vector3.Distance(units[i].Position, start + slots[i]) > (attempt == 0 ? -1f : (float)ArrivalBound)).ToArray();
                if (outside.Length == 0) break;
                UnitMoveTo[] home = outside.Select(i => Command(units[i], start + slots[i], refused)).ToArray();
                foreach (object step in Until(() => home.All(m => m.IsFinished), 30f)) yield return step;
                homeFinished = home.All(m => m.IsFinished);
                homeError = units.Select((u, i) => (double)Vector3.Distance(u.Position, start + slots[i])).Max();
                attempts.Add(new JObject { ["sent"] = outside.Length, ["finished"] = home.Count(m => m.IsFinished), ["results"] = Results(home), ["arrivalErrorMax"] = Math.Round(homeError, 3) });
                if (!homeFinished) break;
            }
            result["formation"] = new JObject { ["refused"] = refused.Count, ["attempts"] = attempts, ["arrivalErrorMax"] = Math.Round(homeError, 3) };
            if (refused.Count > 0 || !homeFinished || homeError > ArrivalBound)
            { problems.Add("route: the formation did not settle (refused " + refused.Count + ", error " + Math.Round(homeError, 2) + " m, attempts " + attempts.Count + ")"); yield break; }

            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            if (rig == null) { problems.Add("route: the native camera rig is unavailable"); yield break; }
            Vector3 previous = rig.GetPosition();
            Hold("camera", () => rig.ScrollToImmediately(previous));
            rig.ScrollToImmediately((start + end) / 2f);
            // A fixed camera: the native controller applies live mouse-wheel zoom and edge/keyboard scroll every tick, and
            // the host is driven over a remote session (one second-round baseline launch ran zoomed in to FOV 10). The
            // controller's own FixCamera guard stops scroll, zoom and shake for the windows; the zoom is forced to its
            // zoomed-out end; both are restored afterwards, and each window checks the camera did not change.
            CameraZoom zoom = rig.CameraZoom;
            CountingGuard fix = Game.Instance.CameraController == null ? null : Game.Instance.CameraController.FixCamera;
            Camera view = rig.Camera;
            FieldInfo[] zoomFields = new[] { "m_PlayerScrollPosition", "m_GameScrollPosition", "m_ScrollPosition", "m_SmoothScrollPosition" }
                .Select(n => typeof(CameraZoom).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic)).ToArray();
            if (zoom == null || fix == null || view == null || zoomFields.Any(f => f == null))
            { problems.Add("route: the native camera zoom, its camera or the FixCamera guard is unavailable"); yield break; }
            object[] zoomBefore = zoomFields.Select(f => f.GetValue(zoom)).ToArray();
            float fovBefore = view.fieldOfView;
            result["cameraBefore"] = new JObject { ["fov"] = Math.Round(fovBefore, 2), ["normalizedZoom"] = Math.Round(zoom.CurrentNormalizePosition, 3),
                ["fovMin"] = zoom.FovMin, ["fovMax"] = zoom.FovMax, ["fixGuard"] = fix.GuardCount };
            fix.Value = true;
            Hold("camera zoom", () =>
            {
                fix.Value = false;
                for (int i = 0; i < zoomFields.Length; i++) zoomFields[i].SetValue(zoom, zoomBefore[i]);
                view.fieldOfView = fovBefore;
            });
            zoom.ForceSetZoomValue(0f);
            LiftFrameCaps();
            // A fixed render resolution: the host's display (a remote session) changes size between launches, so the
            // measured frames would otherwise render at whatever size the display offers. Restored after the windows.
            int priorWidth = Screen.width, priorHeight = Screen.height;
            bool priorFull = Screen.fullScreen;
            result["resolutionBefore"] = priorWidth + "x" + priorHeight;
            Hold("resolution", () => Screen.SetResolution(priorWidth, priorHeight, priorFull));
            Screen.SetResolution(FixedWidth, FixedHeight, true);
            foreach (object step in Until(() => Screen.width == FixedWidth && Screen.height == FixedHeight, 5f)) yield return step;
            if (Screen.width != FixedWidth || Screen.height != FixedHeight)
            { problems.Add("route: the fixed " + FixedWidth + "x" + FixedHeight + " resolution was not applied (" + Screen.width + "x" + Screen.height + ")"); yield break; }
            foreach (object step in Frames(60)) yield return step;
            result["displayAtStart"] = Display();
            float fixedFov = view.fieldOfView;
            Vector3 fixedPosition = view.transform.position;
            Quaternion fixedRotation = view.transform.rotation;
            // Every sampled frame is checked against the fixed camera (field of view, position, rotation, guard held); a window
            // with any differing frame is recorded. A camera change is unmatched evidence, not a product failure: it is
            // recorded apart from the probe's problems, and the analyzer refuses the launch as invalid.
            var cameraChanges = new List<string>();
            int driftFrames = 0;
            Func<bool> cameraMoved = () => !fix.Value || view.fieldOfView != fixedFov || view.transform.position != fixedPosition || view.transform.rotation != fixedRotation;
            Action<string> checkCamera = window =>
            {
                if (cameraMoved()) driftFrames++;
                if (driftFrames > 0)
                    cameraChanges.Add(window + ": " + driftFrames + " frame(s) differed; now fov " + Math.Round(view.fieldOfView, 2) + ", moved " +
                        Math.Round(Vector3.Distance(view.transform.position, fixedPosition), 3) + " m, guard " + fix.Value);
                driftFrames = 0;
            };

            // Raw samples go into preallocated buffers during the timed windows and are summarized only after the last one.
            // The first frame of each idle window, which carries the harness's own preceding work, is discarded. A leg's
            // moving window opens at the first frame on which any unit has progressed toward its target (so the command
            // start delay is first-motion latency, not moving-frame time) and closes when every command has finished.
            var trailBuild = AttachmentMember(units[0], "TrailFolds") != null;
            int[] gaitBefore = units.Select(u => { object v = AttachmentMember(u, "GaitFrames"); return v == null ? -1 : Convert.ToInt32(v); }).ToArray();
            var idleBuffers = new double[Repeats][];
            var idleCounts = new int[Repeats];
            var movingBuffers = new double[Repeats][];
            var movingCounts = new int[Repeats];
            var latencyMsAll = new double[Repeats][];
            var latencyFramesAll = new double[Repeats][];
            var latencyCounts = new int[Repeats];
            var legRows = new List<JObject>();
            for (int r = 0; r < Repeats; r++)
            {
                idleBuffers[r] = new double[2000];
                movingBuffers[r] = new double[8000];
                latencyMsAll[r] = new double[2 * GroupSize];
                latencyFramesAll[r] = new double[2 * GroupSize];
            }
            for (int r = 0; r < Repeats; r++)
            {
                double[] idle = idleBuffers[r], moving = movingBuffers[r];
                float idleUntil = Time.realtimeSinceStartup + 3f;
                bool first = true;
                while (Time.realtimeSinceStartup < idleUntil)
                {
                    yield return null;
                    if (cameraMoved()) driftFrames++;
                    if (first) { first = false; continue; }
                    if (idleCounts[r] < idle.Length) idle[idleCounts[r]++] = Time.unscaledDeltaTime * 1000.0;
                }
                checkCamera("repeat " + r + " idle");
                for (int leg = 0; leg < 2; leg++)
                {
                    Vector3 target = leg == 0 ? end : start;
                    var fromX = new double[units.Count]; var fromZ = new double[units.Count];
                    var goalX = new double[units.Count]; var goalZ = new double[units.Count];
                    for (int i = 0; i < units.Count; i++)
                    {
                        Vector3 at = units[i].Position, goal = target + slots[i];
                        fromX[i] = at.x; fromZ[i] = at.z; goalX[i] = goal.x; goalZ[i] = goal.z;
                    }
                    var legRefused = new List<string>();
                    float issued = Time.realtimeSinceStartup;
                    UnitMoveTo[] moves = units.Select((u, i) => Command(u, target + slots[i], legRefused)).ToArray();
                    var moved = new float[units.Count];
                    var movedFrame = new int[units.Count];
                    for (int i = 0; i < units.Count; i++) moved[i] = -1;
                    int frames = 0, legSamples = 0, unfinished = moves.Length;
                    bool windowOpen = false;
                    float deadline = issued + 30f;
                    while (Time.realtimeSinceStartup < deadline && unfinished > 0)
                    {
                        yield return null;
                        frames++;
                        if (cameraMoved()) driftFrames++;
                        if (windowOpen && movingCounts[r] < moving.Length) { moving[movingCounts[r]++] = Time.unscaledDeltaTime * 1000.0; legSamples++; }
                        unfinished = 0;
                        for (int i = 0; i < units.Count; i++)
                        {
                            if (!moves[i].IsFinished) unfinished++;
                            if (moved[i] >= 0) continue;
                            Vector3 at = units[i].Position;
                            if (TabletopS6Measures.ProgressToward(fromX[i], fromZ[i], at.x, at.z, goalX[i], goalZ[i]) > 0.05)
                            { moved[i] = Time.realtimeSinceStartup - issued; movedFrame[i] = frames; windowOpen = true; }
                        }
                    }
                    checkCamera("repeat " + r + " leg " + leg);
                    for (int i = 0; i < units.Count; i++)
                        if (moved[i] >= 0 && latencyCounts[r] < latencyMsAll[r].Length)
                        { latencyMsAll[r][latencyCounts[r]] = moved[i] * 1000.0; latencyFramesAll[r][latencyCounts[r]] = movedFrame[i]; latencyCounts[r]++; }
                    double error = units.Select((u, i) => (double)Vector3.Distance(u.Position, target + slots[i])).Max();
                    int movedCount = moved.Count(m => m >= 0);
                    legRows.Add(new JObject { ["repeat"] = r, ["leg"] = leg, ["seconds"] = Math.Round(Time.realtimeSinceStartup - issued, 3), ["frames"] = frames,
                        ["movingSamples"] = legSamples, ["refused"] = legRefused.Count, ["finished"] = moves.Count(m => m.IsFinished), ["failed"] = moves.Count(Failed), ["results"] = Results(moves),
                        ["moved"] = movedCount, ["arrivalErrorMax"] = Math.Round(error, 3) });
                    if (legRefused.Count > 0) problems.Add("route: repeat " + r + " leg " + leg + " had a refused command");
                    if (moves.Any(Failed)) problems.Add("route: repeat " + r + " leg " + leg + " had a command that did not finish");
                    if (movedCount != units.Count) problems.Add("route: repeat " + r + " leg " + leg + " had a unit that never progressed toward its target");
                    if (legSamples == 0) problems.Add("route: repeat " + r + " leg " + leg + " recorded no moving frames");
                    if (error > ArrivalBound) problems.Add("route: repeat " + r + " leg " + leg + " arrival error " + Math.Round(error, 2) + " m exceeds " + ArrivalBound + " m");
                }
            }
            result["displayAtEnd"] = Display();
            result["cameraChanges"] = new JArray(cameraChanges.Cast<object>().ToArray());
            RestoreNow("frame caps");
            RestoreNow("resolution");
            RestoreNow("camera zoom");
            RestoreNow("camera");
            var repeats = new JArray(); result["repeats"] = repeats;
            for (int r = 0; r < Repeats; r++)
            {
                double[] idle = idleBuffers[r].Take(idleCounts[r]).ToArray(), moving = movingBuffers[r].Take(movingCounts[r]).ToArray();
                repeats.Add(new JObject
                {
                    ["idleFrameMs"] = Stats(idle), ["movingFrameMs"] = Stats(moving),
                    ["firstMotionMs"] = Stats(latencyMsAll[r].Take(latencyCounts[r])), ["firstMotionFrames"] = Stats(latencyFramesAll[r].Take(latencyCounts[r])),
                    ["legs"] = new JArray(legRows.Where(l => (int)l["repeat"] == r).Cast<object>().ToArray()),
                    ["movingFrameMsRaw"] = new JArray(moving.Select(v => (object)Math.Round(v, 2)).ToArray())
                });
            }
            // On a build with the trail (v0.0.203), the driver must still be running and must have applied frames during the
            // timed route; a build without it (v0.0.202) has no such members and is recorded as such.
            int[] gaitDelta = units.Select((u, i) => { object v = AttachmentMember(u, "GaitFrames"); return v == null || gaitBefore[i] < 0 ? -1 : Convert.ToInt32(v) - gaitBefore[i]; }).ToArray();
            var trail = new JObject { ["trailBuild"] = trailBuild, ["gaitFrames"] = new JArray(gaitDelta.Cast<object>().ToArray()) };
            result["trail"] = trail;
            if (trailBuild)
            {
                int now = Time.frameCount;
                bool[] stopped = units.Select(u => { object v = AttachmentMember(u, "DriverStopped"); return v == null || Convert.ToBoolean(v); }).ToArray();
                int[] appliedAge = units.Select(u => { object v = AttachmentMember(u, "AppliedFrame"); return v == null ? int.MaxValue : now - Convert.ToInt32(v); }).ToArray();
                double[] travel = units.Select(u => { object v = AttachmentMember(u, "TrailPeakTravel"); return v == null ? 0.0 : Convert.ToDouble(v); }).ToArray();
                trail["driverStopped"] = new JArray(stopped.Cast<object>().ToArray());
                trail["appliedFrameAge"] = new JArray(appliedAge.Cast<object>().ToArray());
                trail["peakTravel"] = new JArray(travel.Select(v => (object)Math.Round(v, 2)).ToArray());
                trail["folds"] = new JArray(units.Select(u => { int? folds = TrailFolds(u); return folds.HasValue ? (object)folds.Value : null; }).ToArray());
                if (stopped.Any(s => s)) problems.Add("route: a Salamander's trail driver stopped");
                if (gaitDelta.Any(n => n < MinimumAppliedFrames)) problems.Add("route: a Salamander's trail driver ran fewer than " + MinimumAppliedFrames + " frames during the route");
                if (appliedAge.Any(a => a > 5)) problems.Add("route: a Salamander's trail has not been applied in the last five frames");
                if (travel.Any(t => t < 3.0)) problems.Add("route: a Salamander's trail laid less than 3 m");
            }
            result["liveAtEnd"] = units.Count(SalamanderLive);
            if (units.Count(SalamanderLive) != GroupSize) problems.Add("route: a Salamander's product presentation was not live at the end");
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
                foreach (object step in Summon(CycleGroup, CycleCasterLevel, units, casts)) yield return step;
                if (problems.Count > 0 || units.Count != CycleGroup) { problems.Add("cycle " + c + ": expected " + CycleGroup + " summons with live presentation"); yield break; }
                double?[] lifetimes = units.Select(u => Present(u) ? Remaining(u) : null).ToArray();
                cycle["lifetimes"] = new JArray(lifetimes.Select(v => (object)(v.HasValue ? Math.Round(v.Value, 2) : (double?)null)).ToArray());
                string workload = TabletopS6Measures.WorkloadVerdict(lifetimes, CycleGroup, MinimumLifetimeAtMove);
                if (workload != null) { problems.Add("cycle " + c + ": " + workload); yield break; }
                // Exact identities captured as soon as the presentation settled, before any movement: the units, each one's
                // native lifetime end, and every object that must not outlive them (so one detached during movement counts).
                string[] ids = units.Select(u => u.UniqueId).ToArray();
                double[] ends = units.Select(u => Now + Remaining(u).Value).ToArray();
                var snapshot = new List<UnityEngine.Object>();
                foreach (UnitEntityData unit in units)
                {
                    List<UnityEngine.Object> owned = OwnedSnapshot(unit);
                    if (owned == null) { problems.Add("cycle " + c + ": a Salamander's owned resources could not be enumerated"); yield break; }
                    snapshot.AddRange(owned);
                }
                // A commanded out-and-back so each trail lays and folds; every unit must accept, progress and return.
                Vector3[] from = units.Select(u => u.Position).ToArray();
                Vector3[] goals = from.Select(p => Spot(p, forward * 3f)).ToArray();
                var refused = new List<string>();
                var outProgress = new double[units.Count];
                UnitMoveTo[] outward = units.Select((u, i) => Command(u, goals[i], refused)).ToArray();
                foreach (object step in Until(() =>
                {
                    for (int i = 0; i < units.Count; i++)
                        outProgress[i] = Math.Max(outProgress[i], TabletopS6Measures.ProgressToward(from[i].x, from[i].z, units[i].Position.x, units[i].Position.z, goals[i].x, goals[i].z));
                    return outward.All(m => m.IsFinished);
                }, 8f)) yield return step;
                UnitMoveTo[] back = units.Select((u, i) => Command(u, from[i], refused)).ToArray();
                foreach (object step in Until(() => back.All(m => m.IsFinished), 8f)) yield return step;
                double returnError = units.Select((u, i) => (double)Vector3.Distance(u.Position, from[i])).Max();
                cycle["movement"] = new JObject { ["refused"] = refused.Count, ["outFinished"] = outward.Count(m => m.IsFinished), ["backFinished"] = back.Count(m => m.IsFinished),
                    ["failed"] = outward.Count(Failed) + back.Count(Failed), ["results"] = Results(outward.Concat(back)), ["outProgress"] = new JArray(outProgress.Select(v => (object)Math.Round(v, 2)).ToArray()),
                    ["returnErrorMax"] = Math.Round(returnError, 3), ["allPresent"] = units.All(Present),
                    ["trailFolds"] = new JArray(units.Select(u => { int? folds = TrailFolds(u); return folds.HasValue ? (object)folds.Value : null; }).ToArray()) };
                if (refused.Count > 0 || !outward.All(m => m.IsFinished) || !back.All(m => m.IsFinished) || outward.Any(Failed) || back.Any(Failed) ||
                    outProgress.Any(v => v < MinimumCycleProgress) || returnError > ArrivalBound || !units.All(Present))
                { problems.Add("cycle " + c + ": the out-and-back did not complete for every summon"); yield break; }

                int snapshotCount = snapshot.Count;
                // Each removal is judged against that unit's own native end with the lifecycle window [end - 1 s, end + 15 s].
                var removedAt = new double[units.Count];
                for (int i = 0; i < units.Count; i++) removedAt[i] = -1;
                float expiryDeadline = Time.realtimeSinceStartup + 60f;
                while (Time.realtimeSinceStartup < expiryDeadline && removedAt.Any(t => t < 0))
                {
                    for (int i = 0; i < units.Count; i++) if (removedAt[i] < 0 && !Present(units[i])) removedAt[i] = Now;
                    if (removedAt.Any(t => t < 0)) yield return null;
                }
                string[] verdicts = units.Select((u, i) => TabletopS6Measures.ExpiryVerdict(ends[i], removedAt[i], 1, 15)).ToArray();
                cycle["expiry"] = new JArray(units.Select((u, i) => (object)new JObject { ["end"] = Math.Round(ends[i], 2), ["removedAt"] = Math.Round(removedAt[i], 2),
                    ["verdict"] = verdicts[i] }).ToArray());
                if (verdicts.Any(v => v != null)) { problems.Add("cycle " + c + ": " + string.Join("; ", verdicts.Where(v => v != null).ToArray())); yield break; }
                foreach (UnitEntityData unit in units) created.Remove(unit);
                // Native teardown destroys the view after its fade (scaled time); wait, bounded, for the captured objects to go.
                float settleStart = Time.realtimeSinceStartup;
                foreach (object step in Until(() => snapshot.All(o => o == null), TeardownSettleSeconds)) yield return step;
                double settled = Math.Round(Time.realtimeSinceStartup - settleStart, 2);
                foreach (object step in RealSeconds(1f)) yield return step;
                UnityEngine.Object[] alive = snapshot.Where(o => o != null).ToArray();
                var unitIds = new HashSet<string>(Game.Instance.State.Units.Select(u => u.UniqueId));
                int unitSurvivors = ids.Count(unitIds.Contains);
                cycle["identity"] = new JObject { ["snapshotObjects"] = snapshotCount, ["survivingObjects"] = alive.Length, ["survivingUnits"] = unitSurvivors,
                    ["settleSeconds"] = settled, ["survivors"] = new JArray(alive.Take(10).Select(o => (object)(o.GetType().Name + ":" + o.name)).ToArray()) };
                snapshot.Clear();
                if (alive.Length > 0 || unitSurvivors > 0) problems.Add("cycle " + c + ": " + alive.Length + " owned objects and " + unitSurvivors + " units outlived the despawn");
                cycle["census"] = Census();
            }
        }
    }
}
