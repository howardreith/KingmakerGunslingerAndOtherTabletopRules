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
                    if (cast.Summoned != null && !created.Contains(cast.Summoned)) created.Add(cast.Summoned);
                    if (cast.Command != null && !cast.Command.IsFinished)
                    {
                        UnitUseAbility command = cast.Command;
                        main.Commands.InterruptAll(c => ReferenceEquals(c, command));
                        main.Commands.RemoveFinishedAndUpdateQueue();
                    }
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

        /// <summary>The product trail's fold count on a Salamander view (v0.0.203 presentation); null where the build has none.</summary>
        protected int? TrailFolds(UnitEntityData unit)
        {
            if (unit == null || unit.Destroyed || unit.View == null) return null;
            MonoBehaviour attachment = unit.View.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Assembly == product && c.GetType().Name == "SalamanderHumanVisualAttachment");
            if (attachment == null) return null;
            PropertyInfo property = attachment.GetType().GetProperty("TrailFolds", Any);
            if (property != null) return Convert.ToInt32(property.GetValue(attachment, null));
            FieldInfo field = attachment.GetType().GetField("TrailFolds", Any) ?? attachment.GetType().GetField("<TrailFolds>k__BackingField", Any);
            return field == null ? (int?)null : Convert.ToInt32(field.GetValue(attachment));
        }

        /// <summary>
        /// Exact objects that must not outlive a summoned Salamander, captured before it despawns: every GameObject in its
        /// view hierarchy, and the attachment's own resource set as the product itself enumerates it for cleanup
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
            var owned = new List<UnityEngine.Object>();
            foreach (Transform t in unit.View.GetComponentsInChildren<Transform>(true)) owned.Add(t.gameObject);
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
            Buff life = BuffOf(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
            return life == null ? 0 : life.EndTime.Ticks;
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
            string salamanderContinuity = TabletopS6Measures.LifetimeContinuity(savedSalamanderEnd, loadedSalamanderEnd, 0.1);
            string babauContinuity = TabletopS6Measures.LifetimeContinuity(savedBabauEnd, loadedBabauEnd, 0.1);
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
                        ["independentAlive"] = IndependentAlive(independent), ["independentBuff"] = IndependentBuff(buffBlueprint, buffEndTicks) != null };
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
                    ["independentBuff"] = IndependentBuff(buffBlueprint, buffEndTicks) != null, ["summonsGone"] = summonsGone,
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
            if (IndependentBuff(buffBlueprint, buffEndTicks) == null) problems.Add("reload: the independent buff did not survive the expiries");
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
        private const int GroupSize = 8, Repeats = 3, Cycles = 10, CycleGroup = 3, CycleCasterLevel = 5;
        // Arrival bound for a commanded slot (just over one 1.4 m slot spacing; the first round's worst leg was 1.12 m),
        // the lifetime every cycle summon must have left when moved, and the out-leg progress each must make.
        private const double ArrivalBound = 1.5, MinimumLifetimeAtMove = 8.0, MinimumCycleProgress = 1.5;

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

        private static bool Failed(UnitMoveTo move)
        {
            return move.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Fail || move.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Interrupt;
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

            // A settled start: every unit's formation command accepted, finished without failing, and within the arrival bound.
            var refused = new List<string>();
            UnitMoveTo[] home = units.Select((u, i) => Command(u, start + slots[i], refused)).ToArray();
            foreach (object step in Until(() => home.All(m => m.IsFinished), 30f)) yield return step;
            double homeError = units.Select((u, i) => (double)Vector3.Distance(u.Position, start + slots[i])).Max();
            result["formation"] = new JObject { ["refused"] = refused.Count, ["finished"] = home.Count(m => m.IsFinished), ["failed"] = home.Count(Failed), ["arrivalErrorMax"] = Math.Round(homeError, 3) };
            if (refused.Count > 0 || !home.All(m => m.IsFinished) || home.Any(Failed) || homeError > ArrivalBound)
            { problems.Add("route: the formation did not settle (refused " + refused.Count + ", error " + Math.Round(homeError, 2) + " m)"); yield break; }

            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            if (rig == null) { problems.Add("route: the native camera rig is unavailable"); yield break; }
            Vector3 previous = rig.GetPosition();
            Hold("camera", () => rig.ScrollToImmediately(previous));
            rig.ScrollToImmediately((start + end) / 2f);
            LiftFrameCaps();
            foreach (object step in Frames(60)) yield return step;
            result["displayAtStart"] = Display();

            // Raw samples are buffered during the timed windows and summarized only after the last one. The first frame of
            // each window, which carries the harness's own preceding work (command setup, bookkeeping), is discarded.
            var repeatsRaw = new List<KeyValuePair<List<double>, List<double>>>();
            var legRows = new List<JObject>();
            var latencyMsAll = new List<List<double>>();
            var latencyFramesAll = new List<List<double>>();
            for (int r = 0; r < Repeats; r++)
            {
                var idle = new List<double>(400);
                var moving = new List<double>(1200);
                var latencyMs = new List<double>(2 * GroupSize);
                var latencyFrames = new List<double>(2 * GroupSize);
                float idleUntil = Time.realtimeSinceStartup + 3f;
                bool first = true;
                while (Time.realtimeSinceStartup < idleUntil) { yield return null; if (first) first = false; else idle.Add(Time.unscaledDeltaTime * 1000.0); }
                for (int leg = 0; leg < 2; leg++)
                {
                    Vector3 target = leg == 0 ? end : start;
                    Vector3[] from = units.Select(u => u.Position).ToArray();
                    var legRefused = new List<string>();
                    float issued = Time.realtimeSinceStartup;
                    UnitMoveTo[] moves = units.Select((u, i) => Command(u, target + slots[i], legRefused)).ToArray();
                    var moved = new float?[units.Count];
                    var movedFrame = new int?[units.Count];
                    int frames = 0;
                    float deadline = issued + 30f;
                    while (Time.realtimeSinceStartup < deadline && !moves.All(m => m.IsFinished))
                    {
                        yield return null;
                        frames++;
                        if (frames > 1) moving.Add(Time.unscaledDeltaTime * 1000.0);
                        for (int i = 0; i < units.Count; i++)
                        {
                            if (moved[i].HasValue) continue;
                            Vector3 goal = target + slots[i], at = units[i].Position;
                            if (TabletopS6Measures.ProgressToward(from[i].x, from[i].z, at.x, at.z, goal.x, goal.z) > 0.05) { moved[i] = Time.realtimeSinceStartup - issued; movedFrame[i] = frames; }
                        }
                    }
                    foreach (int i in Enumerable.Range(0, units.Count).Where(i => moved[i].HasValue))
                    { latencyMs.Add(moved[i].Value * 1000.0); latencyFrames.Add(movedFrame[i].Value); }
                    double error = units.Select((u, i) => (double)Vector3.Distance(u.Position, target + slots[i])).Max();
                    legRows.Add(new JObject { ["repeat"] = r, ["leg"] = leg, ["seconds"] = Math.Round(Time.realtimeSinceStartup - issued, 3), ["frames"] = frames,
                        ["refused"] = legRefused.Count, ["finished"] = moves.Count(m => m.IsFinished), ["failed"] = moves.Count(Failed), ["moved"] = moved.Count(m => m.HasValue),
                        ["arrivalErrorMax"] = Math.Round(error, 3) });
                    if (legRefused.Count > 0) problems.Add("route: repeat " + r + " leg " + leg + " had a refused command");
                    if (!moves.All(m => m.IsFinished)) problems.Add("route: repeat " + r + " leg " + leg + " did not finish");
                    if (moves.Any(Failed)) problems.Add("route: repeat " + r + " leg " + leg + " had a failed or interrupted command");
                    if (moved.Any(m => !m.HasValue)) problems.Add("route: repeat " + r + " leg " + leg + " had a unit that never progressed toward its target");
                    if (error > ArrivalBound) problems.Add("route: repeat " + r + " leg " + leg + " arrival error " + Math.Round(error, 2) + " m exceeds " + ArrivalBound + " m");
                }
                repeatsRaw.Add(new KeyValuePair<List<double>, List<double>>(idle, moving));
                latencyMsAll.Add(latencyMs); latencyFramesAll.Add(latencyFrames);
            }
            result["displayAtEnd"] = Display();
            RestoreNow("frame caps");
            RestoreNow("camera");
            var repeats = new JArray(); result["repeats"] = repeats;
            for (int r = 0; r < Repeats; r++)
            {
                repeats.Add(new JObject
                {
                    ["idleFrameMs"] = Stats(repeatsRaw[r].Key), ["movingFrameMs"] = Stats(repeatsRaw[r].Value),
                    ["firstMotionMs"] = Stats(latencyMsAll[r]), ["firstMotionFrames"] = Stats(latencyFramesAll[r]),
                    ["legs"] = new JArray(legRows.Where(l => (int)l["repeat"] == r).Cast<object>().ToArray()),
                    ["movingFrameMsRaw"] = new JArray(repeatsRaw[r].Value.Select(v => (object)Math.Round(v, 2)).ToArray())
                });
            }
            result["liveAtEnd"] = units.Count(SalamanderLive);
            result["trailFoldsAtEnd"] = new JArray(units.Select(u => { int? folds = TrailFolds(u); return folds.HasValue ? (object)folds.Value : null; }).ToArray());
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
                    ["failed"] = outward.Count(Failed) + back.Count(Failed), ["outProgress"] = new JArray(outProgress.Select(v => (object)Math.Round(v, 2)).ToArray()),
                    ["returnErrorMax"] = Math.Round(returnError, 3), ["allPresent"] = units.All(Present),
                    ["trailFolds"] = new JArray(units.Select(u => { int? folds = TrailFolds(u); return folds.HasValue ? (object)folds.Value : null; }).ToArray()) };
                if (refused.Count > 0 || !outward.All(m => m.IsFinished) || !back.All(m => m.IsFinished) || outward.Any(Failed) || back.Any(Failed) ||
                    outProgress.Any(v => v < MinimumCycleProgress) || returnError > ArrivalBound || !units.All(Present))
                { problems.Add("cycle " + c + ": the out-and-back did not complete for every summon"); yield break; }

                // Exact identities captured before the despawn: the units and every object that must not outlive them.
                string[] ids = units.Select(u => u.UniqueId).ToArray();
                var snapshot = new List<UnityEngine.Object>();
                foreach (UnitEntityData unit in units)
                {
                    List<UnityEngine.Object> owned = OwnedSnapshot(unit);
                    if (owned == null) { problems.Add("cycle " + c + ": a Salamander's owned resources could not be enumerated"); yield break; }
                    snapshot.AddRange(owned);
                }
                int snapshotCount = snapshot.Count;
                double start = Now;
                foreach (object step in Until(() => units.All(u => !Present(u)), 40f)) yield return step;
                cycle["expiredAfterGameSeconds"] = Math.Round(Now - start, 2);
                string[] lingering = units.Where(Present).Select(u => u.UniqueId).ToArray();
                if (lingering.Length > 0) { problems.Add("cycle " + c + ": summons did not expire: " + string.Join(",", lingering)); yield break; }
                foreach (UnitEntityData unit in units) created.Remove(unit);
                foreach (object step in RealSeconds(2f)) yield return step;
                int survivors = snapshot.Count(o => o != null);
                var unitIds = new HashSet<string>(Game.Instance.State.Units.Select(u => u.UniqueId));
                int unitSurvivors = ids.Count(unitIds.Contains);
                snapshot.Clear();
                cycle["identity"] = new JObject { ["snapshotObjects"] = snapshotCount, ["survivingObjects"] = survivors, ["survivingUnits"] = unitSurvivors };
                if (survivors > 0 || unitSurvivors > 0) problems.Add("cycle " + c + ": " + survivors + " owned objects and " + unitSurvivors + " units outlived the despawn");
                cycle["census"] = Census();
            }
        }
    }
}
