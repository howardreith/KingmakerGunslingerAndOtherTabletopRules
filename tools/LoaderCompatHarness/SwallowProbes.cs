using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.View;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Sprint 6 checkpoint C3a (VER-02, G3): swallow/engulf lifecycle of the Purple Worm (single-link hold promoted to
    /// swallow whole) and the Giant Flytrap (multi-link hold promoted to engulf), on the accepted C2a R1 product.
    ///
    /// Every principal relationship is made the ordinary way: the swallower is summoned through the product's own
    /// execution ability, a real eligible bite (the engine's RuleAttackWithWeapon) establishes the hold, and the
    /// product's own later-round maintain promotes it (MaintainLink "swallowed:"). Nothing inserts parts, payloads or
    /// records, and SwallowHeld / native Swallow are never called by the probe.
    ///
    /// Disclosed setup: holder BAB 100 (hit, grapple, maintain), victims' HP raised, appear buffs removed, brains off,
    /// units woken, navmesh placement. Medium DefaultPlayerCharacter spawns are swallow/engulf-eligible; a Large horse is
    /// engulf-ineligible and stays held. Maintain results and swallow callbacks are recorded by the read-only
    /// HoldLifecycleObserver (launch condition observeHoldLifecycle).
    ///
    /// Modes: "victims" (promotion, payload rounds, victim death with consequence checks, Flytrap mixed case and its
    /// expiry), "holders" (Worm holder death, Flytrap combat-traits carrier removal, a repeated terminal), "save"
    /// (an active Worm swallow and an active Flytrap engulf with a held sibling through a native save), and "reload"
    /// (the fresh process loading that save).
    /// </summary>
    internal sealed class SwallowProbe : IOwnedProbe
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string UnrelatedBuffGuid = "b175001b42b1a02479881b72fe132116";
        internal const string SaveLabel = "ver02c3a";

        private readonly string mode;
        private readonly JObject result = new JObject();
        private readonly List<string> problems = new List<string>();
        private readonly IEnumerator<object> script;
        private readonly List<UnitEntityData> created = new List<UnitEntityData>();
        private readonly List<UnitEntityData> awakeAdded = new List<UnitEntityData>();
        private string verdict;
        private Assembly product;
        private Type runner, linkPart, links, grabType, limbs;
        private Vector3 wormSpot, trapSpot;
        private bool promotionOk;
        private DominationTrace dominationObserver;
        private Action restoreReachAbility;
        private Action verifyReachAbilityRestored;

        public SwallowProbe(string mode) { this.mode = mode; result["mode"] = mode; script = Run().GetEnumerator(); }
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
            return ProbeCleanup.RunAll(new[]
            {
                new KeyValuePair<string, Action>("domination rule observer", EndDominationObservation),
                new KeyValuePair<string, Action>("Impatience observer", EndImpatienceObservation),
                new KeyValuePair<string, Action>("reach combat observer", EndReachCombatObservation),
                new KeyValuePair<string, Action>("temporary reach spell", RestoreReachAbility),
                new KeyValuePair<string, Action>("standard early-exit cleanup witness", () => verifyReachAbilityRestored?.Invoke()),
                new KeyValuePair<string, Action>("awake registrations", () => { foreach (UnitEntityData u in awakeAdded) Game.Instance.State.AwakeUnits.Remove(u); awakeAdded.Clear(); }),
                new KeyValuePair<string, Action>("disposable units", () => { foreach (UnitEntityData u in created.Where(u => u != null && !u.Destroyed).ToArray()) u.Destroy(); created.Clear(); })
            });
        }

        private IEnumerable<object> Run()
        {
            product = ProductProbes.Entry().Assembly;
            runner = product.GetType("KingmakerGunslinger.RuntimeTesting.RuntimeTestRunner", true);
            linkPart = product.GetType("KingmakerGunslinger.Summoning.UnitPartSummonGrappleLinks", true);
            links = product.GetType("KingmakerGunslinger.Summoning.SummonGrappleLinks", true);
            grabType = product.GetType("KingmakerGunslinger.Summoning.SummonGrabComponent", true);
            limbs = product.GetType("KingmakerGunslinger.Summoning.SummonLimbs", true);
            if (!HoldLifecycleObserver.Installed) { problems.Add("the hold lifecycle observer is not installed (launch condition observeHoldLifecycle)"); yield break; }
            result["area"] = Game.Instance.CurrentlyLoadedArea == null ? null : Game.Instance.CurrentlyLoadedArea.name;
            result["turnBased"] = TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            Vector3 right = Quaternion.Euler(0, main.Orientation + 90f, 0) * Vector3.forward;
            wormSpot = ObstacleAnalyzer.TraceAlongNavmesh(main.Position, main.Position - right * 7f);
            trapSpot = ObstacleAnalyzer.TraceAlongNavmesh(main.Position, main.Position + right * 7f);
            bool paused = Game.Instance.IsPaused;
            try
            {
                IEnumerable<object> body = mode == "victims" ? Victims() : mode == "holders" ? Holders() : mode == "save" ? Save() : mode == "reload" ? Reload() :
                    mode == "reach" ? Reach(false) : mode == "reach-close" ? Reach(true) :
                    mode == "reach-quickened" ? Reach(true, true) :
                    mode == "standard-cleanup-grant" ? ObserveStandardOwnerCleanup(false) :
                    mode == "standard-cleanup-existing" ? ObserveStandardOwnerCleanup(true) :
                    mode == "activeExpiry" ? ActiveExpiry() : mode == "saveCadence" ? SaveCadence() :
                    mode == "c3bLifecycle" ? C3bLifecycle() : mode == "c3bSave" ? C3bSave() : mode == "c3bReload" ? C3bReload() :
                    mode == "c3cMulti" ? C3cMulti() : mode == "c3cReload" ? C3cReload() : null;
                if (body == null) { problems.Add("unknown mode " + mode); yield break; }
                foreach (object step in body) yield return step;
            }
            finally { Game.Instance.IsPaused = paused; }
        }

        // ---------------------------------------------------------------- fixture

        private sealed class Rel
        {
            internal string Name;
            internal UnitEntityData Holder;
            internal UnitEntityData[] Targets;
            internal ItemEntityWeapon[] Weapons;
            internal object Grab;
            internal BlueprintBuff HoldBuff, HeldBuff, SwallowedBuff, TraitsBuff;
            internal bool Multi;
            /// <summary>Observer sequence number when this relationship's setup began (its observation window).</summary>
            internal int Since;
        }

        private UnitEntityData Summon(string key) { return Summon(key, false); }

        private UnitEntityData Summon(string key, bool keepBrain)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            Type multiplicity = product.GetType("KingmakerGunslinger.Summoning.SummonMultiplicity", true);
            object variant = runner.GetMethod("ExpandedSummoningOwnTierVariant", Any).Invoke(null, new[] { key, Enum.Parse(multiplicity, "One") });
            object evidence = Activator.CreateInstance(runner.GetNestedType("ExpandedSummoningMechanicalEvidence", Any), true);
            var library = (LibraryScriptableObject)product.GetType("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", true).GetProperty("Library", Any).GetValue(null, null);
            var units = (UnitEntityData[])runner.GetMethods(Any).Single(m => m.Name == "CastExpandedSummoningVariant" && m.GetParameters().Length == 5)
                .Invoke(null, new object[] { library.GetAllBlueprints().ToArray(), main, variant, null, evidence });
            UnitEntityData unit = units.Length == 1 ? units[0] : null;
            if (unit == null) return null;
            created.Add(unit);
            runner.GetMethod("RemoveExpandedSummoningAppearanceBuffs", Any).Invoke(null, new object[] { unit });
            if (!keepBrain) runner.GetMethod("SetExpandedSummoningBrainActive", Any).Invoke(null, new object[] { unit, false });
            Wake(unit);
            return unit;
        }

        private UnitEntityData SpawnMedium(Vector3 at)
        {
            UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter, at, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            if (unit == null) return null;
            created.Add(unit);
            Game.Instance.EntityCreator.Tick();
            unit.Descriptor.Stats.HitPoints.BaseValue = 100000;
            runner.GetMethod("SetExpandedSummoningBrainActive", Any).Invoke(null, new object[] { unit, false });
            Wake(unit);
            return unit;
        }

        private void Wake(UnitEntityData unit)
        {
            unit.Wake(900f);
            if (!Game.Instance.State.AwakeUnits.Contains(unit)) { Game.Instance.State.AwakeUnits.Add(unit); awakeAdded.Add(unit); }
        }

        private void Place(UnitEntityData unit, Vector3 position) { runner.GetMethod("PlaceExpandedSummoningUnit", Any).Invoke(null, new object[] { unit, position }); }

        private ItemEntityWeapon[] GrabWeapons(UnitEntityData holder, object grab)
        {
            var list = new List<ItemEntityWeapon>();
            MethodInfo isGrabLimb = grabType.GetMethod("IsGrabLimb", Any);
            var primary = (ItemEntityWeapon)limbs.GetMethod("PrimaryWeapon", Any).Invoke(null, new object[] { holder });
            if (primary != null && (bool)isGrabLimb.Invoke(grab, new object[] { holder, primary })) list.Add(primary);
            if (holder.Body.AdditionalLimbs != null)
                foreach (var slot in holder.Body.AdditionalLimbs)
                    if (slot != null && slot.MaybeWeapon != null && (bool)isGrabLimb.Invoke(grab, new object[] { holder, slot.MaybeWeapon })) list.Add(slot.MaybeWeapon);
            return list.ToArray();
        }

        private Buff TraitsOf(UnitEntityData holder)
        {
            return holder.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => b.Blueprint != null && b.Blueprint.ComponentsArray != null &&
                b.Blueprint.ComponentsArray.Any(c => c.GetType().Name == "SummonSwallowLifecycleComponent"));
        }

        /// <summary>
        /// A swallower holding its victims. kinds[i] is "medium" (swallow/engulf-eligible) or "horse" (Large, engulf-ineligible
        /// for the Flytrap). Holds come from real bites on distinct grab limbs.
        /// </summary>
        private IEnumerable<object> Establish(string name, string key, Vector3 spot, string[] kinds, Action<Rel> done)
        {
            int since = LastSeq;
            UnitEntityData holder = Summon(key);
            if (holder == null) { problems.Add(name + ": " + key + " not summoned"); yield break; }
            Place(holder, spot);
            holder.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            yield return null;
            object grab = grabType.GetMethod("Find", Any).Invoke(null, new object[] { holder });
            if (grab == null) { problems.Add(name + ": no grab component"); yield break; }
            var r = new Rel
            {
                Name = name, Since = since, Holder = holder, Grab = grab, Multi = (bool)grabType.GetProperty("MultiLink", Any).GetValue(grab, null),
                HoldBuff = (BlueprintBuff)grabType.GetField("HoldBuff").GetValue(grab),
                HeldBuff = (BlueprintBuff)grabType.GetField("GrappledBuff").GetValue(grab),
                SwallowedBuff = (BlueprintBuff)grabType.GetField("SwallowedBuff").GetValue(grab),
                Weapons = GrabWeapons(holder, grab)
            };
            r.TraitsBuff = TraitsOf(holder)?.Blueprint;
            var targets = new List<UnitEntityData>();
            for (int index = 0; index < kinds.Length; index++)
            {
                float angle = holder.Orientation + (kinds.Length == 1 ? 0f : index == 0 ? -40f : 40f);
                Vector3 at = ObstacleAnalyzer.TraceAlongNavmesh(holder.Position, holder.Position + Quaternion.Euler(0, angle, 0) * Vector3.forward * (key == "purple-worm" || key == "tyrannosaurus" ? 4.0f : key == "crocodile" ? 1.0f : 3.0f));
                UnitEntityData t;
                if (kinds[index] == "horse")
                {
                    t = Summon("horse");
                    if (t != null) { t.Descriptor.Stats.HitPoints.BaseValue = 100000; Place(t, at); }
                }
                else t = SpawnMedium(at);
                if (t == null) { problems.Add(name + ": victim " + index + " not created"); yield break; }
                targets.Add(t);
            }
            r.Targets = targets.ToArray();
            yield return null;
            var eligibility = new JArray();
            MethodInfo swallowSize = grabType.GetMethod("IsSwallowSizeAllowed", Any);
            foreach (UnitEntityData t in r.Targets)
                eligibility.Add(new JObject { ["id"] = t.UniqueId, ["size"] = t.Descriptor.State.Size.ToString(),
                    ["swallowSizeAllowed"] = (bool)swallowSize.Invoke(grab, new object[] { holder, t }) });
            result["eligibility." + name] = eligibility;
            for (int index = 0; index < r.Targets.Length; index++)
                for (int attack = 0; attack < 6 && !IsHeld(r, index) && !IsSwallowed(r, index); attack++)
                {
                    Rulebook.Trigger(new RuleAttackWithWeapon(holder, r.Targets[index], r.Weapons[index], 0));
                    yield return null;
                }
            result["established." + name] = State(r);
            for (int index = 0; index < r.Targets.Length; index++)
                if (!IsHeld(r, index)) { problems.Add(name + ": hold " + index + " was not established by the bite"); yield break; }
            done(r);
        }

        /// <summary>Lets the product's own later-round maintain promote every eligible victim (bounded by game time).</summary>
        private IEnumerable<object> AwaitPromotion(Rel r, int[] eligible, string name) { return AwaitPromotion(r, eligible, name, false); }

        /// <summary>
        /// True when the last promotion attempt ended in an ordinary failed maintain: the product's exact result
        /// "released" (a failed grapple check), for this attempt's holder and one of its eligible targets, inside this
        /// attempt's observation window. Invalid-owner/target releases ("released:invalid-...") are not ordinary.
        /// </summary>
        private bool lastPromotionOrdinaryRelease;

        /// <summary>Explicit setup budget: additional setups allowed per probe after an ordinary failed maintain.</summary>
        private const int PromotionRetryBudget = 2;

        private static bool IsOrdinaryFailedMaintain(JObject e, UnitEntityData holder, IEnumerable<string> targets, int since) =>
            (string)e["what"] == "MaintainLink" && (int)e["seq"] > since && (string)e["owner"] == holder.UniqueId &&
            targets.Contains((string)e["target"]) && (string)e["result"] == "released";

        private IEnumerable<object> AwaitPromotion(Rel r, int[] eligible, string name, bool tolerateOrdinaryRelease)
        {
            int seq = LastSeq;
            string[] ids = eligible.Select(i => r.Targets[i].UniqueId).ToArray();
            foreach (object step in SettleGameTime(1.0, 45f, () => eligible.All(i => IsSwallowed(r, i)) ||
                HoldLifecycleObserver.Events.Any(e => IsOrdinaryFailedMaintain(e, r.Holder, ids, seq)))) yield return step;
            JArray maintain = Events(seq, e => (string)e["what"] == "MaintainLink" && (string)e["owner"] == r.Holder.UniqueId);
            var attempt = new JObject { ["window.sinceSeq"] = seq, ["maintain"] = maintain, ["state"] = State(r),
                ["nativeSwallow"] = Events(seq, e => (string)e["what"] == "native.Swallow" && (string)e["owner"] == r.Holder.UniqueId) };
            result["promotion." + name] = attempt;
            ((JArray)(result["promotionAttempts." + name] ?? (result["promotionAttempts." + name] = new JArray()))).Add(attempt);
            promotionOk = eligible.All(i => IsSwallowed(r, i));
            lastPromotionOrdinaryRelease = maintain.OfType<JObject>().Any(e => IsOrdinaryFailedMaintain(e, r.Holder, ids, seq));
            attempt["promoted"] = promotionOk;
            attempt["ordinaryFailedMaintain"] = lastPromotionOrdinaryRelease;
            if (!promotionOk && tolerateOrdinaryRelease && lastPromotionOrdinaryRelease) yield break;
            foreach (int i in eligible)
                if (!IsSwallowed(r, i))
                    problems.Add(name + ": victim " + i + " was not promoted by the maintain path (maintain trace: " + maintain.ToString(Formatting.None) + ")");
        }

        private Buff AddUnrelated(UnitEntityData unit)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(UnrelatedBuffGuid);
            return blueprint == null ? null : unit.Descriptor.Buffs.AddBuff(blueprint, unit, TimeSpan.FromMinutes(30));
        }

        private static IEnumerable<object> SettleGameTime(double gameSeconds, float wallBudget, Func<bool> done)
        {
            TimeSpan start = Game.Instance.TimeController.GameTime;
            float until = Time.realtimeSinceStartup + wallBudget;
            while (Time.realtimeSinceStartup < until)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                if ((Game.Instance.TimeController.GameTime - start).TotalSeconds >= gameSeconds && done()) break;
                yield return null;
            }
            Game.Instance.IsPaused = true;
        }

        private static int LastSeq => HoldLifecycleObserver.Events.Count == 0 ? 0 : (int)HoldLifecycleObserver.Events.Last()["seq"];
        private static JArray Events(int seq, Func<JObject, bool> filter) =>
            new JArray(HoldLifecycleObserver.Events.Where(e => (int)e["seq"] > seq && filter(e)).Cast<object>().ToArray());

        // ---------------------------------------------------------------- observation

        private bool IsHeld(Rel r, int i)
        {
            UnitEntityData t = r.Targets[i];
            if (!r.Multi)
            {
                UnitPartGrappleInitiator init = r.Holder.Get<UnitPartGrappleInitiator>();
                UnitPartGrappleTarget held = t.Get<UnitPartGrappleTarget>();
                return init != null && held != null && ReferenceEquals(init.Target.Value, t) && ReferenceEquals(held.Initiator.Value, r.Holder);
            }
            return t.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => ReferenceEquals(b.Blueprint, r.HeldBuff) && b.Context != null && ReferenceEquals(b.Context.MaybeCaster, r.Holder));
        }

        private bool IsSwallowed(Rel r, int i)
        {
            UnitEntityData t = r.Targets[i];
            UnitPartSwallowWhole whole = r.Holder.Get<UnitPartSwallowWhole>();
            UnitPartSwallowed part = t.Get<UnitPartSwallowed>();
            return whole != null && whole.SwallowedUnits.Any(u => ReferenceEquals(u.Value, t)) && part != null && ReferenceEquals(part.Swallower.Value, r.Holder);
        }

        private IList<string> RawLinks(UnitEntityData holder)
        {
            if (holder.Destroyed) return null;
            object part = typeof(UnitDescriptor).GetMethods().Single(m => m.Name == "Get" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
                .MakeGenericMethod(linkPart).Invoke(holder.Descriptor, null);
            return part == null ? null : (IList<string>)linkPart.GetField("_links", Any).GetValue(part);
        }

        private JObject State(Rel r)
        {
            UnitEntityData h = r.Holder;
            UnitPartSwallowWhole whole = h.Destroyed ? null : h.Get<UnitPartSwallowWhole>();
            var reconciled = h.Destroyed ? new object[0] : ((IEnumerable)links.GetMethod("Reconcile", Any).Invoke(null, new object[] { h })).Cast<object>()
                .Select(x => (object)(x.GetType().GetProperty("TargetId").GetValue(x, null) + "|engulfed=" + x.GetType().GetProperty("Engulfed").GetValue(x, null))).ToArray();
            MethodInfo occupant = links.GetMethod("OccupantOf", Any);
            var s = new JObject
            {
                ["holder"] = h.UniqueId, ["holderDead"] = h.Descriptor.State.IsDead, ["holderDestroyed"] = h.Destroyed,
                ["native.swallowedUnits"] = whole == null ? null : new JArray(whole.SwallowedUnits.Select(u => (object)u.Value?.UniqueId).ToArray()),
                ["raw.links"] = RawLinks(h) == null ? null : new JArray(RawLinks(h).Cast<object>().ToArray()),
                ["live.reconciled"] = new JArray(reconciled),
                ["live.heldCount"] = h.Destroyed || r.Grab == null ? -1 : (int)grabType.GetMethod("HeldCount", Any).Invoke(r.Grab, new object[] { h }),
                ["occupancy"] = h.Destroyed ? null : new JArray(r.Weapons.Take(Math.Max(1, r.Targets.Length)).Select(w => (object)((occupant.Invoke(null, new object[] { h, w }) as UnitEntityData)?.UniqueId)).ToArray()),
                ["holdBuff"] = !h.Destroyed && h.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => ReferenceEquals(b.Blueprint, r.HoldBuff)),
                ["traitsBuff"] = !h.Destroyed && TraitsOf(h) != null,
                ["initiatorPart"] = !h.Destroyed && h.Get<UnitPartGrappleInitiator>() != null,
                ["gameSeconds"] = Game.Instance.TimeController.GameTime.TotalSeconds
            };
            var ts = new JArray();
            foreach (UnitEntityData t in r.Targets)
            {
                UnitState st = t.Descriptor.State;
                UnitPartSwallowed sw = t.Get<UnitPartSwallowed>();
                Buff payload = r.SwallowedBuff == null ? null : t.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => ReferenceEquals(b.Blueprint, r.SwallowedBuff));
                ts.Add(new JObject
                {
                    ["id"] = t.UniqueId, ["dead"] = st.IsDead, ["destroyed"] = t.Destroyed,
                    ["native.swallowedPart"] = sw != null, ["native.swallower"] = sw?.Swallower.Value?.UniqueId, ["native.shouldBeFree"] = sw != null && sw.ShouldBeFree,
                    ["payload"] = payload == null ? null : new JObject { ["blueprint"] = payload.Blueprint.name, ["caster"] = payload.Context?.MaybeCaster?.UniqueId,
                        ["roundNumber"] = payload.RoundNumber, ["active"] = payload.Active },
                    ["heldBuff"] = t.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => ReferenceEquals(b.Blueprint, r.HeldBuff)),
                    ["targetPart"] = t.Get<UnitPartGrappleTarget>() != null,
                    ["untargetable"] = (bool)st.IsUntargetable,
                    ["cantMove"] = st.HasCondition(UnitCondition.CantMove), ["cantAct"] = st.HasCondition(UnitCondition.CantAct),
                    ["entangled"] = st.HasCondition(UnitCondition.Entangled), ["prone"] = st.HasCondition(UnitCondition.Prone),
                    ["canMoveFlag"] = st.CanMove, ["canActFlag"] = st.CanAct,
                    ["damage"] = t.Descriptor.Damage,
                    ["buffs"] = new JArray(t.Descriptor.Buffs.RawFacts.OfType<Buff>().Select(b => (object)b.Blueprint.name).ToArray())
                });
            }
            s["targets"] = ts;
            return s;
        }

        private JObject T(JObject s, int i) => (JObject)((JArray)s["targets"])[i];

        private void ExpectSwallowed(Rel r, int i, string name)
        {
            JObject s = State(r), t = T(s, i);
            string id = r.Targets[i].UniqueId;
            if (!IsSwallowed(r, i)) problems.Add(name + ": victim " + i + " is not in a reciprocal native swallow");
            if (t["payload"].Type == JTokenType.Null || (string)t["payload"]["caster"] != r.Holder.UniqueId) problems.Add(name + ": victim " + i + " lacks the owned payload: " + t.ToString(Formatting.None));
            if (!(bool)t["cantMove"] || !(bool)t["cantAct"] || !(bool)t["untargetable"]) problems.Add(name + ": victim " + i + " lacks the swallowed constraints");
            if ((bool)t["heldBuff"] || (bool)t["targetPart"]) problems.Add(name + ": victim " + i + " still carries the superseded held state");
            var raw = s["raw.links"] as JArray ?? new JArray();
            if (raw.Count(l => ((string)l).StartsWith(id + "|", StringComparison.Ordinal) && ((string)l).Split('|')[4] == "1") != 1) problems.Add(name + ": victim " + i + " has no single raw Engulfed record: " + raw);
            if (!((JArray)s["live.reconciled"]).Any(l => ((string)l) == id + "|engulfed=True")) problems.Add(name + ": victim " + i + " is not a live engulfed link");
            var occ = s["occupancy"] as JArray;
            if (occ == null || (string)occ[i] != id) problems.Add(name + ": victim " + i + "'s establishing mouth is not occupied by it");
        }

        private void ExpectHeld(Rel r, int i, string name)
        {
            JObject s = State(r), t = T(s, i);
            string id = r.Targets[i].UniqueId;
            if (!IsHeld(r, i)) problems.Add(name + ": target " + i + " is not held");
            if (IsSwallowed(r, i)) problems.Add(name + ": target " + i + " was swallowed");
            if (!(bool)t["cantMove"]) problems.Add(name + ": target " + i + " lacks CantMove");
            var occ = s["occupancy"] as JArray;
            if (occ == null || (string)occ[i] != id) problems.Add(name + ": target " + i + "'s mouth is not occupied by it");
        }

        /// <summary>A released victim: no reciprocal swallow, no payload or held state, and (if alive) its capabilities back.</summary>
        private void ExpectFreed(Rel r, int i, string name)
        {
            JObject s = State(r), t = T(s, i);
            if (IsSwallowed(r, i) || (bool)t["native.swallowedPart"] || (s["native.swallowedUnits"] as JArray ?? new JArray()).Any(v => (string)v == r.Targets[i].UniqueId))
                problems.Add(name + ": victim " + i + " still has a native swallow relationship: " + t.ToString(Formatting.None));
            if (t["payload"].Type != JTokenType.Null) problems.Add(name + ": victim " + i + " keeps the swallowed payload");
            if ((bool)t["heldBuff"] || (bool)t["targetPart"]) problems.Add(name + ": victim " + i + " keeps a held state");
            if ((s["live.reconciled"] as JArray ?? new JArray()).Any(l => ((string)l).StartsWith(r.Targets[i].UniqueId + "|", StringComparison.Ordinal))) problems.Add(name + ": victim " + i + " still answers as a live link");
            if (!(bool)t["dead"] && ((bool)t["cantMove"] || (bool)t["cantAct"] || (bool)t["untargetable"] || (bool)t["entangled"]))
                problems.Add(name + ": living victim " + i + " is still constrained: " + t.ToString(Formatting.None));
        }

        /// <summary>No renewed relationship or continuing payload damage across bounded engine rounds.</summary>
        private IEnumerable<object> ExpectQuiet(Rel r, int[] survivors, string name, JObject row)
        {
            int[] damage = survivors.Select(i => r.Targets[i].Descriptor.Damage).ToArray();
            TimeSpan start = Game.Instance.TimeController.GameTime;
            foreach (object step in SettleGameTime(13.0, 40f, () => true)) yield return step;
            row["quiet.gameSeconds"] = (Game.Instance.TimeController.GameTime - start).TotalSeconds;
            row["quiet.after"] = State(r);
            for (int k = 0; k < survivors.Length; k++)
            {
                int i = survivors[k];
                if (r.Targets[i].Descriptor.Damage != damage[k]) problems.Add(name + ": released victim " + i + " took damage over the following rounds");
                ExpectFreed(r, i, name + ".quiet");
            }
            if ((double)row["quiet.gameSeconds"] < 12.0) problems.Add(name + ": fewer than two rounds of game time passed in the quiet check");
        }

        // ---------------------------------------------------------------- victims

        private IEnumerable<object> Victims()
        {
            var cases = new JObject();
            result["cases"] = cases;
            Rel control = null;
            foreach (object step in EstablishControl(x => control = x)) yield return step;
            if (control == null) yield break;

            // Worm: promotion, payload rounds, then the swallowed victim's death.
            Rel w = null;
            foreach (object step in Establish("wormVictim", "purple-worm", wormSpot, new[] { "medium" }, x => w = x)) yield return step;
            if (w == null) yield break;
            foreach (object step in AwaitPromotion(w, new[] { 0 }, "wormVictim")) yield return step;
            if (!promotionOk) yield break;
            ExpectSwallowed(w, 0, "wormVictim.promoted");
            var row = new JObject { ["promoted"] = State(w) };
            cases["wormVictimDeath"] = row;
            int dmg = w.Targets[0].Descriptor.Damage;
            foreach (object step in SettleGameTime(7.0, 30f, () => true)) yield return step;
            row["afterPayloadRound"] = State(w);
            row["payloadDamage"] = w.Targets[0].Descriptor.Damage - dmg;
            if ((int)row["payloadDamage"] <= 0) problems.Add("wormVictim: no payload damage in a real round");
            int seq = LastSeq;
            GameHelper.KillUnit(w.Targets[0]);
            foreach (object step in SettleGameTime(7.0, 30f, () => true)) yield return step;
            row["afterVictimDeath"] = State(w);
            row["callbacks"] = Events(seq, e => ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("swallow.", StringComparison.Ordinal) || (string)e["what"] == "MaintainLink");
            // Consequence: can the worm's mouth take a new victim through a real bite?
            UnitEntityData fresh = SpawnMedium(ObstacleAnalyzer.TraceAlongNavmesh(w.Holder.Position, w.Holder.Position + w.Holder.OrientationDirection * 4f));
            int bites = 0;
            for (; bites < 4; bites++)
            {
                Rulebook.Trigger(new RuleAttackWithWeapon(w.Holder, fresh, w.Weapons[0], 0));
                yield return null;
                if (fresh.Get<UnitPartGrappleTarget>() != null) break;
            }
            row["reuse"] = new JObject { ["bites"] = bites, ["newTargetHeld"] = fresh.Get<UnitPartGrappleTarget>() != null, ["state"] = State(w) };
            ExpectFreed(w, 0, "wormVictimDeath");
            if (fresh.Get<UnitPartGrappleTarget>() == null) problems.Add("wormVictimDeath: the worm's freed mouth could not take a new victim (reuse failed)");
            ExpectHeld(control, 0, "wormVictimDeath.control");

            // Flytrap mixed: an engulfed Medium victim on one mouth and a held Large horse on another; the engulfed victim dies.
            Rel f = null;
            foreach (object step in Establish("trapMixed", "giant-flytrap", trapSpot, new[] { "medium", "horse" }, x => f = x)) yield return step;
            if (f == null) yield break;
            Buff unrelated = AddUnrelated(f.Targets[1]);
            foreach (object step in AwaitPromotion(f, new[] { 0 }, "trapMixed")) yield return step;
            if (!promotionOk) yield break;
            ExpectSwallowed(f, 0, "trapMixed.promoted");
            ExpectHeld(f, 1, "trapMixed.promoted.sibling");
            row = new JObject { ["promoted"] = State(f) };
            cases["trapEngulfedVictimDeath"] = row;
            dmg = f.Targets[0].Descriptor.Damage;
            foreach (object step in SettleGameTime(7.0, 30f, () => true)) yield return step;
            row["afterPayloadRound"] = State(f);
            row["payloadDamage"] = f.Targets[0].Descriptor.Damage - dmg;
            if ((int)row["payloadDamage"] <= 0) problems.Add("trapMixed: no payload damage in a real round");
            ExpectHeld(f, 1, "trapMixed.afterRound.sibling");
            seq = LastSeq;
            GameHelper.KillUnit(f.Targets[0]);
            foreach (object step in SettleGameTime(7.0, 30f, () => true)) yield return step;
            row["afterVictimDeath"] = State(f);
            row["callbacks"] = Events(seq, e => ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("swallow.", StringComparison.Ordinal) || (string)e["what"] == "MaintainLink");
            ExpectFreed(f, 0, "trapEngulfedVictimDeath");
            ExpectHeld(f, 1, "trapEngulfedVictimDeath.sibling");
            if (unrelated == null || !f.Targets[1].Descriptor.Buffs.RawFacts.Contains(unrelated)) problems.Add("trapEngulfedVictimDeath: the sibling's unrelated effect was not kept");
            UnitEntityData third = SpawnMedium(ObstacleAnalyzer.TraceAlongNavmesh(f.Holder.Position, f.Holder.Position + f.Holder.OrientationDirection * 3f));
            int bites2 = 0;
            for (; bites2 < 4; bites2++)
            {
                Rulebook.Trigger(new RuleAttackWithWeapon(f.Holder, third, f.Weapons[0], 0));
                yield return null;
                if (third.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => ReferenceEquals(b.Blueprint, f.HeldBuff))) break;
            }
            bool thirdHeld = third.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => ReferenceEquals(b.Blueprint, f.HeldBuff));
            row["reuse"] = new JObject { ["bites"] = bites2, ["newTargetHeld"] = thirdHeld, ["state"] = State(f) };
            if (!thirdHeld) problems.Add("trapEngulfedVictimDeath: the freed mouth could not take a new victim (reuse failed)");
            ExpectHeld(control, 0, "trapEngulfedVictimDeath.control");

            // Flytrap holder-wide: accelerated summon expiry (shortened deadline, explicit native UpdateNextEvent/Tick).
            row = new JObject { ["before"] = State(f) };
            cases["trapExpiry"] = row;
            seq = LastSeq;
            Buff marker = f.Holder.Descriptor.Buffs.Enumerable.First(b => ReferenceEquals(b.Blueprint, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff));
            typeof(Buff).GetProperty("EndTime", Any).SetValue(marker, Game.Instance.TimeController.GameTime - TimeSpan.FromMilliseconds(1), null);
            f.Holder.Descriptor.Buffs.UpdateNextEvent();
            f.Holder.Descriptor.Buffs.Tick();
            foreach (object step in SettleGameTime(1.0, 20f, () => f.Holder.Destroyed && !IsHeld(f, 1))) yield return step;
            row["after"] = State(f);
            row["callbacks"] = Events(seq, e => ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("swallow.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("SummonHoldComponent.", StringComparison.Ordinal));
            if (!f.Holder.Destroyed) problems.Add("trapExpiry: the holder was not destroyed");
            ExpectFreed(f, 1, "trapExpiry");
            ExpectHeld(control, 0, "trapExpiry.control");
            cases["controlFinal"] = State(control);
        }

        private IEnumerable<object> EstablishControl(Action<Rel> done)
        {
            Rel c = null;
            foreach (object step in Establish("control", "crocodile", Game.Instance.Player.MainCharacter.Value.Position, new[] { "medium" }, x => c = x)) yield return step;
            if (c != null) AddUnrelated(c.Targets[0]);
            done(c);
        }

        // ---------------------------------------------------------------- holders

        private IEnumerable<object> Holders()
        {
            var cases = new JObject();
            result["cases"] = cases;
            Rel control = null;
            foreach (object step in EstablishControl(x => control = x)) yield return step;
            if (control == null) yield break;

            // Worm holder death with an active swallow.
            Rel w = null;
            foreach (object step in Establish("wormHolder", "purple-worm", wormSpot, new[] { "medium" }, x => w = x)) yield return step;
            if (w == null) yield break;
            Buff unrelated = AddUnrelated(w.Targets[0]);
            foreach (object step in AwaitPromotion(w, new[] { 0 }, "wormHolder")) yield return step;
            if (!promotionOk) yield break;
            ExpectSwallowed(w, 0, "wormHolder.promoted");
            var row = new JObject { ["before"] = State(w) };
            cases["wormHolderDeath"] = row;
            int seq = LastSeq;
            GameHelper.KillUnit(w.Holder);
            foreach (object step in SettleGameTime(1.0, 20f, () => !IsSwallowed(w, 0))) yield return step;
            row["after"] = State(w);
            row["callbacks"] = Events(seq, e => ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("swallow.", StringComparison.Ordinal));
            ExpectFreed(w, 0, "wormHolderDeath");
            if (unrelated == null || !w.Targets[0].Descriptor.Buffs.RawFacts.Contains(unrelated)) problems.Add("wormHolderDeath: the freed victim's unrelated effect was not kept");
            foreach (object step in ExpectQuiet(w, new[] { 0 }, "wormHolderDeath", row)) yield return step;
            ExpectHeld(control, 0, "wormHolderDeath.control");

            // A repeated terminal on the ended relationship: the dead worm's own expiry deadline passes natively.
            row = new JObject { ["before"] = State(w) };
            cases["repeatedTerminal"] = row;
            Buff marker = w.Holder.Descriptor.Buffs.Enumerable.FirstOrDefault(b => ReferenceEquals(b.Blueprint, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff));
            if (marker != null)
            {
                typeof(Buff).GetProperty("EndTime", Any).SetValue(marker, Game.Instance.TimeController.GameTime - TimeSpan.FromMilliseconds(1), null);
                w.Holder.Descriptor.Buffs.UpdateNextEvent();
                w.Holder.Descriptor.Buffs.Tick();
            }
            foreach (object step in SettleGameTime(2.0, 20f, () => true)) yield return step;
            row["markerPresent"] = marker != null;
            row["after"] = State(w);
            ExpectFreed(w, 0, "repeatedTerminal");
            ExpectHeld(control, 0, "repeatedTerminal.control");

            // Flytrap: genuine removal of the combat-traits carrier that owns the swallow lifecycle (engulfed + held sibling).
            Rel f = null;
            foreach (object step in Establish("trapCarrier", "giant-flytrap", trapSpot, new[] { "medium", "horse" }, x => f = x)) yield return step;
            if (f == null) yield break;
            foreach (object step in AwaitPromotion(f, new[] { 0 }, "trapCarrier")) yield return step;
            if (!promotionOk) yield break;
            ExpectSwallowed(f, 0, "trapCarrier.promoted");
            ExpectHeld(f, 1, "trapCarrier.promoted.sibling");
            row = new JObject { ["before"] = State(f) };
            cases["trapCarrierRemoval"] = row;
            seq = LastSeq;
            Buff traits = TraitsOf(f.Holder);
            row["carrier"] = traits == null ? null : traits.Blueprint.name;
            f.Holder.Descriptor.Buffs.RemoveFact(traits);
            row["immediately"] = State(f);
            foreach (object step in SettleGameTime(7.0, 30f, () => true)) yield return step;
            row["afterRound"] = State(f);
            row["callbacks"] = Events(seq, e => true);
            row["holderAlive"] = !f.Holder.Descriptor.State.IsDead && !f.Holder.Destroyed;
            ExpectFreed(f, 0, "trapCarrierRemoval.engulfed");
            ExpectFreed(f, 1, "trapCarrierRemoval.held");
            foreach (object step in ExpectQuiet(f, new[] { 0, 1 }, "trapCarrierRemoval", row)) yield return step;
            ExpectHeld(control, 0, "trapCarrierRemoval.control");
            cases["controlFinal"] = State(control);
        }

        // ---------------------------------------------------------------- save

        private IEnumerable<object> Save()
        {
            var cases = new JObject();
            result["cases"] = cases;
            Rel w = null, f = null;
            foreach (object step in Establish("wormSave", "purple-worm", wormSpot, new[] { "medium" }, x => w = x)) yield return step;
            foreach (object step in Establish("trapSave", "giant-flytrap", trapSpot, new[] { "medium", "horse" }, x => f = x)) yield return step;
            if (w == null || f == null) yield break;
            int[] none = new int[0];
            foreach (object step in AwaitPromotion(w, new[] { 0 }, "wormSave")) yield return step;
            foreach (object step in AwaitPromotion(f, new[] { 0 }, "trapSave")) yield return step;
            if (problems.Count > 0) yield break;
            Game.Instance.IsPaused = true;
            yield return null;
            ExpectSwallowed(w, 0, "save.before"); ExpectSwallowed(f, 0, "save.before"); ExpectHeld(f, 1, "save.before.sibling");
            bool allowed = Game.Instance.SaveManager.IsSaveAllowed();
            var row = new JObject { ["saveAllowed"] = allowed, ["inCombat"] = Game.Instance.Player.IsInCombat, ["worm"] = State(w), ["trap"] = State(f) };
            cases["beforeSave"] = row;
            if (!allowed) { problems.Add("save: native save admission refused the save"); yield break; }
            if (problems.Count > 0) yield break;
            w.Holder.Descriptor.CustomName = "KMG_C3a_Worm"; w.Targets[0].Descriptor.CustomName = "KMG_C3a_WormVictim";
            f.Holder.Descriptor.CustomName = "KMG_C3a_Trap"; f.Targets[0].Descriptor.CustomName = "KMG_C3a_TrapVictim"; f.Targets[1].Descriptor.CustomName = "KMG_C3a_TrapHeld";
            foreach (UnitEntityData u in new[] { w.Holder, f.Holder }.Concat(w.Targets).Concat(f.Targets)) { created.Remove(u); awakeAdded.Remove(u); }
            int seq = LastSeq;
            TimeSpan clock = Game.Instance.TimeController.GameTime;
            bool saved = false;
            Game.Instance.SaveGame(Game.Instance.SaveManager.CreateNewSave(SaveLabel), () => saved = true);
            float until = Time.realtimeSinceStartup + 120f;
            while ((!saved || Game.Instance.SaveManager.CommitInProgress || LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < until)
                yield return null;
            bool finished = saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess;
            var after = new JObject { ["completed"] = saved, ["finished"] = finished, ["gameClockUnchanged"] = Game.Instance.TimeController.GameTime == clock,
                ["worm"] = State(w), ["trap"] = State(f), ["callbacks"] = Events(seq, e => true) };
            cases["afterSave"] = after;
            if (!finished) { problems.Add("save: the native save did not finish (callback " + saved + ", commit " + Game.Instance.SaveManager.CommitInProgress + ", loading " + LoadingProcess.Instance.IsLoadingInProcess + ")"); yield break; }
            // The accepted policy: a permitted save keeps the ongoing relationship in the running session.
            ExpectSwallowed(w, 0, "save.after");
            ExpectSwallowed(f, 0, "save.after");
            ExpectHeld(f, 1, "save.after.sibling");
        }

        // ---------------------------------------------------------------- C3a R1: active engulf expiry

        /// <summary>
        /// A mixed Flytrap relationship (a living victim engulfed through the real maintain path and a living
        /// engulf-ineligible held sibling) expires through the native deadline/tick path while both are active.
        /// </summary>
        private IEnumerable<object> ActiveExpiry()
        {
            var cases = new JObject();
            result["cases"] = cases;
            Rel control = null;
            foreach (object step in EstablishControl(x => control = x)) yield return step;
            if (control == null) yield break;
            Rel f = null;
            foreach (object step in Establish("activeExpiry", "giant-flytrap", trapSpot, new[] { "medium", "horse" }, x => f = x)) yield return step;
            if (f == null) yield break;
            Buff unrelatedVictim = AddUnrelated(f.Targets[0]);
            Buff unrelatedSibling = AddUnrelated(f.Targets[1]);
            foreach (object step in AwaitPromotion(f, new[] { 0 }, "activeExpiry")) yield return step;
            if (!promotionOk) yield break;
            Game.Instance.IsPaused = true;
            yield return null;
            int before = problems.Count;
            ExpectSwallowed(f, 0, "activeExpiry.precondition");
            ExpectHeld(f, 1, "activeExpiry.precondition.sibling");
            ExpectHeld(control, 0, "activeExpiry.precondition.control");
            if ((bool)T(State(f), 0)["dead"] || (bool)T(State(f), 1)["dead"]) problems.Add("activeExpiry: a victim is not alive before the expiry");
            var row = new JObject { ["before"] = State(f), ["control"] = State(control) };
            cases["activeEngulfExpiry"] = row;
            if (problems.Count > before) yield break;
            int seq = LastSeq;
            Buff marker = f.Holder.Descriptor.Buffs.Enumerable.First(b => ReferenceEquals(b.Blueprint, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff));
            typeof(Buff).GetProperty("EndTime", Any).SetValue(marker, Game.Instance.TimeController.GameTime - TimeSpan.FromMilliseconds(1), null);
            f.Holder.Descriptor.Buffs.UpdateNextEvent();
            f.Holder.Descriptor.Buffs.Tick();
            row["markerAttachedAfterTick"] = f.Holder.Descriptor.Buffs.RawFacts.Contains(marker);
            foreach (object step in SettleGameTime(1.0, 25f, () => f.Holder.Destroyed && !IsSwallowed(f, 0) && !IsHeld(f, 1))) yield return step;
            row["after"] = State(f);
            row["callbacks"] = Events(seq, e => true);
            if (!f.Holder.Destroyed) problems.Add("activeEngulfExpiry: the holder was not destroyed");
            ExpectFreed(f, 0, "activeEngulfExpiry.engulfed");
            ExpectFreed(f, 1, "activeEngulfExpiry.held");
            foreach (object step in ExpectQuiet(f, new[] { 0, 1 }, "activeEngulfExpiry", row)) yield return step;
            if (unrelatedVictim == null || !f.Targets[0].Descriptor.Buffs.RawFacts.Contains(unrelatedVictim)) problems.Add("activeEngulfExpiry: the engulfed victim's unrelated effect was not kept");
            if (unrelatedSibling == null || !f.Targets[1].Descriptor.Buffs.RawFacts.Contains(unrelatedSibling)) problems.Add("activeEngulfExpiry: the sibling's unrelated effect was not kept");
            ExpectHeld(control, 0, "activeEngulfExpiry.control");
            cases["controlFinal"] = State(control);
        }

        // ---------------------------------------------------------------- C3a R1: payload cadence through a save, then two real terminals

        private static readonly PropertyInfo BuffNextTick = typeof(Buff).GetProperty("NextTickTime", Any);
        private static readonly PropertyInfo BuffTickTime = typeof(Buff).GetProperty("TickTime", Any);

        private Buff PayloadOf(Rel r, int i) => r.SwallowedBuff == null ? null :
            r.Targets[i].Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => ReferenceEquals(b.Blueprint, r.SwallowedBuff));

        private JObject PayloadRound(Rel r, int i)
        {
            Buff p = PayloadOf(r, i);
            if (p == null) return null;
            return new JObject
            {
                ["instance"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p), ["roundNumber"] = p.RoundNumber,
                ["nextTickTicks"] = ((TimeSpan)BuffNextTick.GetValue(p, null)).Ticks, ["tickTimeTicks"] = ((TimeSpan)BuffTickTime.GetValue(p, null)).Ticks,
                ["caster"] = p.Context?.MaybeCaster?.UniqueId, ["active"] = p.Active, ["damage"] = r.Targets[i].Descriptor.Damage
            };
        }

        private IEnumerable<object> SaveCadence()
        {
            var cases = new JObject();
            result["cases"] = cases;
            Rel control = null;
            foreach (object step in EstablishControl(x => control = x)) yield return step;
            if (control == null) yield break;
            Buff controlUnrelated = control.Targets[0].Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => b.Blueprint.AssetGuid == UnrelatedBuffGuid);
            Rel w = null, f = null;
            foreach (object step in Establish("cadenceWorm", "purple-worm", wormSpot, new[] { "medium" }, x => w = x)) yield return step;
            foreach (object step in Establish("cadenceTrap", "giant-flytrap", trapSpot, new[] { "medium", "horse" }, x => f = x)) yield return step;
            if (w == null || f == null) yield break;
            foreach (object step in AwaitPromotion(w, new[] { 0 }, "cadenceWorm")) yield return step;
            if (!promotionOk) yield break;
            foreach (object step in AwaitPromotion(f, new[] { 0 }, "cadenceTrap")) yield return step;
            if (!promotionOk) yield break;
            // Age each payload through at least one real periodic round.
            foreach (object step in SettleGameTime(1.0, 30f, () => PayloadOf(w, 0)?.RoundNumber >= 1 && PayloadOf(f, 0)?.RoundNumber >= 1)) yield return step;
            Game.Instance.IsPaused = true;
            yield return null;
            JObject pw = PayloadRound(w, 0), pf = PayloadRound(f, 0);
            JObject sw = State(w), sf = State(f);
            var row = new JObject { ["wormPayload"] = pw, ["trapPayload"] = pf, ["worm"] = sw, ["trap"] = sf, ["control"] = State(control),
                ["gameSeconds"] = Game.Instance.TimeController.GameTime.TotalSeconds };
            cases["beforeSave"] = row;
            int before = problems.Count;
            if (pw == null || (int)pw["roundNumber"] < 1 || pf == null || (int)pf["roundNumber"] < 1) problems.Add("cadence: a payload did not age through a real round: " + row.ToString(Formatting.None));
            if (pw != null && (long)pw["tickTimeTicks"] >= TimeSpan.MaxValue.Ticks) problems.Add("cadence: the worm payload has no native round schedule");
            if (pf != null && (long)pf["tickTimeTicks"] >= TimeSpan.MaxValue.Ticks) problems.Add("cadence: the flytrap payload has no native round schedule");
            ExpectSwallowed(w, 0, "cadence.beforeSave"); ExpectSwallowed(f, 0, "cadence.beforeSave"); ExpectHeld(f, 1, "cadence.beforeSave.sibling");
            bool allowed = Game.Instance.SaveManager.IsSaveAllowed();
            row["saveAllowed"] = allowed;
            if (!allowed) problems.Add("cadence: native save admission refused");
            if (problems.Count > before) yield break;

            int seq = LastSeq;
            TimeSpan clock = Game.Instance.TimeController.GameTime;
            bool saved = false;
            Game.Instance.SaveGame(Game.Instance.SaveManager.CreateNewSave("ver02c3ar1"), () => saved = true);
            float until = Time.realtimeSinceStartup + 120f;
            while ((!saved || Game.Instance.SaveManager.CommitInProgress || LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < until)
                yield return null;
            bool finished = saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess;
            JObject pw2 = PayloadRound(w, 0), pf2 = PayloadRound(f, 0);
            var after = new JObject { ["callbackReceived"] = saved, ["commitInProgress"] = Game.Instance.SaveManager.CommitInProgress,
                ["loadingInProgress"] = LoadingProcess.Instance.IsLoadingInProcess, ["gameClockUnchanged"] = Game.Instance.TimeController.GameTime == clock,
                ["wormPayload"] = pw2, ["trapPayload"] = pf2, ["worm"] = State(w), ["trap"] = State(f), ["callbacks"] = Events(seq, e => true) };
            cases["afterSave"] = after;
            if (!finished) { problems.Add("cadence: the save did not finish (callback " + saved + ", commit " + Game.Instance.SaveManager.CommitInProgress + ", loading " + LoadingProcess.Instance.IsLoadingInProcess + ")"); yield break; }
            if (Game.Instance.TimeController.GameTime != clock) problems.Add("cadence: the paused save changed the game clock");
            foreach (var pair in new[] { new { b = pw, a = pw2, n = "worm" }, new { b = pf, a = pf2, n = "flytrap" } })
            {
                if (pair.a == null) { problems.Add("cadence: the " + pair.n + " payload is gone after the save"); continue; }
                foreach (string key in new[] { "instance", "roundNumber", "nextTickTicks", "tickTimeTicks", "caster", "damage" })
                    if (!JToken.DeepEquals(pair.b[key], pair.a[key])) problems.Add("cadence: the save changed the " + pair.n + " payload " + key + " (" + pair.b[key] + " -> " + pair.a[key] + ")");
            }
            if (!JToken.DeepEquals(sw["raw.links"], ((JObject)after["worm"])["raw.links"]) || !JToken.DeepEquals(sf["raw.links"], ((JObject)after["trap"])["raw.links"])) problems.Add("cadence: the save changed raw records");
            if (!JToken.DeepEquals(sw["occupancy"], ((JObject)after["worm"])["occupancy"]) || !JToken.DeepEquals(sf["occupancy"], ((JObject)after["trap"])["occupancy"])) problems.Add("cadence: the save changed mouth occupancy");
            ExpectSwallowed(w, 0, "cadence.afterSave"); ExpectSwallowed(f, 0, "cadence.afterSave"); ExpectHeld(f, 1, "cadence.afterSave.sibling");
            if (controlUnrelated == null || !control.Targets[0].Descriptor.Buffs.RawFacts.Contains(controlUnrelated)) problems.Add("cadence: the control's unrelated effect was not kept through the save");
            if (problems.Count > before) yield break;

            // The same running game resumes: the next genuine payload round, on the pre-save schedule.
            long target = Math.Max((long)pw["nextTickTicks"], (long)pf["nextTickTicks"]) + TimeSpan.FromSeconds(0.5).Ticks;
            int seqRound = LastSeq;
            foreach (object step in SettleGameTime(0.0, 30f, () => Game.Instance.TimeController.GameTime.Ticks >= target)) yield return step;
            JObject pw3 = PayloadRound(w, 0), pf3 = PayloadRound(f, 0);
            JArray outcomes = Events(seqRound, e => (string)e["what"] == "MaintainLink" || ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("SummonHoldComponent.", StringComparison.Ordinal));
            var next = new JObject { ["wormPayload"] = pw3, ["trapPayload"] = pf3, ["worm"] = State(w), ["trap"] = State(f), ["outcomes"] = outcomes };
            cases["nextPayloadRound"] = next;
            foreach (var pair in new[] { new { b = pw, a = pw3, r = w, n = "worm" }, new { b = pf, a = pf3, r = f, n = "flytrap" } })
            {
                bool escaped = outcomes.OfType<JObject>().Any(e => (string)e["what"] == "native.SpitOut" && (string)e["owner"] == pair.r.Holder.UniqueId && e["all"].Type == JTokenType.Boolean && !(bool)e["all"]);
                if (pair.a == null)
                {
                    if (escaped) { next[pair.n + "LegitimateEscape"] = true; continue; }
                    problems.Add("cadence: the " + pair.n + " payload disappeared after the save without a traced escape");
                    continue;
                }
                if ((int)pair.a["roundNumber"] != (int)pair.b["roundNumber"] + 1) problems.Add("cadence: the " + pair.n + " payload RoundNumber " + pair.a["roundNumber"] + ", expected " + ((int)pair.b["roundNumber"] + 1));
                if ((long)pair.a["nextTickTicks"] != (long)pair.b["nextTickTicks"] + (long)pair.b["tickTimeTicks"]) problems.Add("cadence: the " + pair.n + " payload next tick is not the pre-save schedule plus one interval");
                if ((int)pair.a["instance"] != (int)pair.b["instance"]) problems.Add("cadence: the " + pair.n + " payload instance changed (restart)");
                if ((int)pair.a["damage"] <= (int)pair.b["damage"]) problems.Add("cadence: the " + pair.n + " payload dealt no damage in its next round");
            }
            // The held sibling: a legitimate maintain release is recorded; an untraced disappearance fails.
            if (!IsHeld(f, 1))
            {
                bool traced = outcomes.OfType<JObject>().Any(e => ((string)e["what"] == "MaintainLink" && ((string)e["result"] ?? "").StartsWith("released", StringComparison.Ordinal)) ||
                    ((string)e["what"] == "SummonHoldComponent.ReleaseLink" && (string)e["target"] == f.Targets[1].UniqueId));
                next["siblingReleasedLegitimately"] = traced;
                if (!traced) problems.Add("cadence: the held sibling disappeared after the save without a traced release");
            }
            ExpectHeld(control, 0, "cadence.nextRound.control");
            if (problems.Count > before) yield break;

            // Two real terminals on the post-save worm: remove its combat-traits carrier (holder alive), then expire it natively.
            var terminals = new JObject();
            cases["wormTerminals"] = terminals;
            Buff traits = TraitsOf(w.Holder);
            terminals["carrier"] = traits == null ? null : traits.Blueprint.name;
            if (traits == null) { problems.Add("terminals: the worm has no swallow carrier"); yield break; }
            seq = LastSeq;
            w.Holder.Descriptor.Buffs.RemoveFact(traits);
            terminals["first.immediately"] = State(w);
            terminals["first.carrierGone"] = TraitsOf(w.Holder) == null;
            terminals["first.holderAlive"] = !w.Holder.Descriptor.State.IsDead && !w.Holder.Destroyed;
            terminals["first.callbacks"] = Events(seq, e => true);
            if (!(bool)terminals["first.carrierGone"]) problems.Add("terminals: the carrier removal did not occur");
            if (!(bool)terminals["first.holderAlive"]) problems.Add("terminals: the holder did not stay alive through the carrier removal");
            ExpectFreed(w, 0, "terminals.carrierRemoval");
            int victimDamage = w.Targets[0].Descriptor.Damage;
            seq = LastSeq;
            Buff marker = w.Holder.Descriptor.Buffs.Enumerable.FirstOrDefault(b => ReferenceEquals(b.Blueprint, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff));
            terminals["second.markerPresent"] = marker != null;
            if (marker == null) { problems.Add("terminals: the living worm has no summon buff to expire"); yield break; }
            typeof(Buff).GetProperty("EndTime", Any).SetValue(marker, Game.Instance.TimeController.GameTime - TimeSpan.FromMilliseconds(1), null);
            w.Holder.Descriptor.Buffs.UpdateNextEvent();
            w.Holder.Descriptor.Buffs.Tick();
            foreach (object step in SettleGameTime(1.0, 25f, () => w.Holder.Destroyed)) yield return step;
            terminals["second.holderDestroyed"] = w.Holder.Destroyed;
            terminals["second.callbacks"] = Events(seq, e => true);
            if (!w.Holder.Destroyed) problems.Add("terminals: the worm's native expiry did not destroy it");
            foreach (object step in ExpectQuiet(w, new[] { 0 }, "terminals.afterExpiry", terminals)) yield return step;
            if (w.Targets[0].Descriptor.Damage != victimDamage) problems.Add("terminals: the freed worm victim took damage after the second terminal");
            ExpectHeld(control, 0, "terminals.control");
            if (controlUnrelated == null || !control.Targets[0].Descriptor.Buffs.RawFacts.Contains(controlUnrelated)) problems.Add("terminals: the control's unrelated effect was not kept");
            cases["controlFinal"] = State(control);
        }

        // ---------------------------------------------------------------- C3b: Dire Crocodile and Tyrannosaurus

        internal static readonly string[] C3bNames = { "KMG_C3b_Croc", "KMG_C3b_CrocVictim", "KMG_C3b_Rex", "KMG_C3b_RexVictim" };

        /// <summary>The Tyrannosaurus' configured Bleeding Critical buff (read from its own component), for attribution.</summary>
        private BlueprintBuff BleedOf(UnitEntityData rex)
        {
            foreach (var fact in rex.Descriptor.Progression.Features.Enumerable.Cast<Kingmaker.Blueprints.Facts.Fact>().Concat(rex.Descriptor.Buffs.RawFacts.Cast<Kingmaker.Blueprints.Facts.Fact>()))
                foreach (var component in fact.Blueprint.ComponentsArray ?? new BlueprintComponent[0])
                    if (component.GetType().Name == "TyrannosaurusBleedingCritical")
                        return component.GetType().GetField("Bleed", Any)?.GetValue(component) as BlueprintBuff;
            return null;
        }

        private int promotionRetries;

        /// <summary>The crocodile control: still held, or released by a traced legitimate maintain result for that exact holder and target.</summary>
        private void ExpectControl(Rel control, string name)
        {
            if (IsHeld(control, 0)) { ExpectHeld(control, 0, name); return; }
            bool traced = HoldLifecycleObserver.Events.Any(e => IsOrdinaryFailedMaintain(e, control.Holder, new[] { control.Targets[0].UniqueId }, control.Since));
            ((JArray)(result["controlOutcomes"] ?? (result["controlOutcomes"] = new JArray()))).Add(name +
                ": not held; ordinary failed maintain traced " + traced + "; the control is no longer an active ownership witness");
            if (!traced) problems.Add(name + ": the control relationship ended without a traced ordinary failed maintain");
        }

        private static bool HasBuff(UnitEntityData unit, BlueprintBuff blueprint) =>
            blueprint != null && unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => ReferenceEquals(b.Blueprint, blueprint));

        /// <summary>A promoted swallow for one consumer; for the Tyrannosaurus a noncritical (bleed-free) principal setup.</summary>
        private IEnumerable<object> EstablishSwallow(string name, string key, Vector3 spot, Action<Rel> done)
        {
            Rel chosen = null;
            var attempts = (JArray)(result["setup." + name] ?? (result["setup." + name] = new JArray()));
            for (int attempt = 0; attempt < 3 && chosen == null; attempt++)
            {
                Rel r = null;
                foreach (object step in Establish(name, key, spot, new[] { "medium" }, x => r = x)) yield return step;
                if (r == null) yield break;
                BlueprintBuff bleed = key == "tyrannosaurus" ? BleedOf(r.Holder) : null;
                bool bled = HasBuff(r.Targets[0], bleed);
                attempts.Add(new JObject { ["attempt"] = attempt, ["bleedBlueprint"] = bleed?.name, ["establishingBiteCausedBleed"] = bled });
                if (key == "tyrannosaurus" && bleed == null) { problems.Add(name + ": the Tyrannosaurus' Bleeding Critical buff was not found"); yield break; }
                if (bled)
                {
                    // A critical establishing bite: discard this victim and holder and use a fresh noncritical setup.
                    r.Targets[0].Destroy(); r.Holder.Destroy();
                    continue;
                }
                chosen = r;
            }
            if (chosen == null) { problems.Add(name + ": no noncritical establishing bite in three setups"); yield break; }
            foreach (object step in AwaitPromotion(chosen, new[] { 0 }, name, true)) yield return step;
            if (!promotionOk && lastPromotionOrdinaryRelease && promotionRetries < PromotionRetryBudget)
            {
                // An ordinary failed maintain before promotion (a game outcome, recorded): a fresh setup, within the
                // probe-wide budget. Every attempt's trace stays under promotionAttempts.<name> and setup.<name>.
                promotionRetries++;
                ((JArray)(result["legitimateReleasesBeforePromotion"] ?? (result["legitimateReleasesBeforePromotion"] = new JArray()))).Add(name + ": " + result["promotion." + name]["maintain"].ToString(Formatting.None));
                chosen.Targets[0].Destroy(); chosen.Holder.Destroy();
                foreach (object step in EstablishSwallow(name, key, spot, done)) yield return step;
                yield break;
            }
            if (!promotionOk) { problems.Add(name + ": victim was not promoted (" + result["promotion." + name]["maintain"].ToString(Formatting.None) + ")"); yield break; }
            JArray maintain = (JArray)result["promotion." + name]["maintain"];
            bool selectedSwallow = maintain.OfType<JObject>().Any(e => ((string)e["result"] ?? "").StartsWith("swallowed:", StringComparison.Ordinal));
            result["selection." + name] = new JObject { ["selectedSwallow"] = selectedSwallow, ["maintain"] = maintain };
            if (!selectedSwallow) { problems.Add(name + ": the maintain path did not select swallow for the eligible victim"); yield break; }
            ExpectSwallowed(chosen, 0, name + ".promoted");
            BlueprintBuff b2 = key == "tyrannosaurus" ? BleedOf(chosen.Holder) : null;
            if (b2 != null && HasBuff(chosen.Targets[0], b2)) problems.Add(name + ": bleed is present on the principal victim (attribution would be ambiguous)");
            done(chosen);
        }

        private IEnumerable<object> C3bLifecycle()
        {
            var cases = new JObject();
            result["cases"] = cases;
            Rel control = null;
            foreach (object step in EstablishControl(x => control = x)) yield return step;
            if (control == null) yield break;
            Buff controlUnrelated = control.Targets[0].Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => b.Blueprint.AssetGuid == UnrelatedBuffGuid);
            Rel d = null, t = null;
            foreach (object step in EstablishSwallow("croc", "dire-crocodile", wormSpot, x => d = x)) yield return step;
            if (d == null) yield break;
            foreach (object step in EstablishSwallow("rex", "tyrannosaurus", trapSpot, x => t = x)) yield return step;
            if (t == null) yield break;
            Buff unrelatedRex = AddUnrelated(t.Targets[0]);
            // Age both payloads through a real periodic round.
            foreach (object step in SettleGameTime(1.0, 30f, () => PayloadOf(d, 0)?.RoundNumber >= 1 && PayloadOf(t, 0)?.RoundNumber >= 1)) yield return step;
            Game.Instance.IsPaused = true;
            yield return null;
            JObject pd = PayloadRound(d, 0), pt = PayloadRound(t, 0);
            JObject sd = State(d), st = State(t);
            var row = new JObject { ["crocPayload"] = pd, ["rexPayload"] = pt, ["croc"] = sd, ["rex"] = st, ["control"] = State(control),
                ["gameSeconds"] = Game.Instance.TimeController.GameTime.TotalSeconds };
            cases["beforeSave"] = row;
            int before = problems.Count;
            if (pd == null || (int)pd["roundNumber"] < 1 || pt == null || (int)pt["roundNumber"] < 1) problems.Add("cadence: a payload did not age through a real round");
            if ((string)pd?["caster"] != d.Holder.UniqueId || (string)pt?["caster"] != t.Holder.UniqueId) problems.Add("cadence: a payload's caster is not its holder");
            ExpectSwallowed(d, 0, "cadence.beforeSave"); ExpectSwallowed(t, 0, "cadence.beforeSave");
            bool allowed = Game.Instance.SaveManager.IsSaveAllowed();
            row["saveAllowed"] = allowed;
            if (!allowed) problems.Add("cadence: native save admission refused");
            if (problems.Count > before) yield break;
            int seq = LastSeq;
            TimeSpan clock = Game.Instance.TimeController.GameTime;
            bool saved = false;
            Game.Instance.SaveGame(Game.Instance.SaveManager.CreateNewSave("ver02c3bcadence"), () => saved = true);
            float until = Time.realtimeSinceStartup + 120f;
            while ((!saved || Game.Instance.SaveManager.CommitInProgress || LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < until)
                yield return null;
            bool finished = saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess;
            JObject pd2 = PayloadRound(d, 0), pt2 = PayloadRound(t, 0);
            var after = new JObject { ["callbackReceived"] = saved, ["commitInProgress"] = Game.Instance.SaveManager.CommitInProgress, ["loadingInProgress"] = LoadingProcess.Instance.IsLoadingInProcess,
                ["gameClockUnchanged"] = Game.Instance.TimeController.GameTime == clock, ["crocPayload"] = pd2, ["rexPayload"] = pt2, ["croc"] = State(d), ["rex"] = State(t), ["callbacks"] = Events(seq, e => true) };
            cases["afterSave"] = after;
            if (!finished) { problems.Add("cadence: the save did not finish"); yield break; }
            if (Game.Instance.TimeController.GameTime != clock) problems.Add("cadence: the paused save changed the game clock");
            foreach (var pair in new[] { new { b = pd, a = pd2, n = "croc" }, new { b = pt, a = pt2, n = "rex" } })
            {
                if (pair.a == null) { problems.Add("cadence: the " + pair.n + " payload is gone after the save"); continue; }
                foreach (string key in new[] { "instance", "roundNumber", "nextTickTicks", "tickTimeTicks", "caster", "damage" })
                    if (!JToken.DeepEquals(pair.b[key], pair.a[key])) problems.Add("cadence: the save changed the " + pair.n + " payload " + key);
            }
            if (!JToken.DeepEquals(sd["raw.links"], ((JObject)after["croc"])["raw.links"]) || !JToken.DeepEquals(st["raw.links"], ((JObject)after["rex"])["raw.links"])) problems.Add("cadence: the save changed raw records");
            if (!JToken.DeepEquals(sd["occupancy"], ((JObject)after["croc"])["occupancy"]) || !JToken.DeepEquals(st["occupancy"], ((JObject)after["rex"])["occupancy"])) problems.Add("cadence: the save changed occupancy");
            ExpectSwallowed(d, 0, "cadence.afterSave"); ExpectSwallowed(t, 0, "cadence.afterSave");
            if (controlUnrelated == null || !control.Targets[0].Descriptor.Buffs.RawFacts.Contains(controlUnrelated)) problems.Add("cadence: the control's unrelated effect was lost");
            if (unrelatedRex == null || !t.Targets[0].Descriptor.Buffs.RawFacts.Contains(unrelatedRex)) problems.Add("cadence: the rex victim's unrelated effect was lost");
            if (problems.Count > before) yield break;
            long target = Math.Max((long)pd["nextTickTicks"], (long)pt["nextTickTicks"]) + TimeSpan.FromSeconds(0.5).Ticks;
            int seqRound = LastSeq;
            foreach (object step in SettleGameTime(0.0, 30f, () => Game.Instance.TimeController.GameTime.Ticks >= target)) yield return step;
            JObject pd3 = PayloadRound(d, 0), pt3 = PayloadRound(t, 0);
            cases["nextPayloadRound"] = new JObject { ["crocPayload"] = pd3, ["rexPayload"] = pt3, ["croc"] = State(d), ["rex"] = State(t),
                ["events"] = Events(seqRound, e => true) };
            foreach (var pair in new[] { new { b = pd, a = pd3, n = "croc" }, new { b = pt, a = pt3, n = "rex" } })
            {
                if (pair.a == null) { problems.Add("cadence: the " + pair.n + " payload disappeared before its next round"); continue; }
                if ((int)pair.a["roundNumber"] != (int)pair.b["roundNumber"] + 1) problems.Add("cadence: the " + pair.n + " payload round " + pair.a["roundNumber"] + ", expected " + ((int)pair.b["roundNumber"] + 1));
                if ((long)pair.a["nextTickTicks"] != (long)pair.b["nextTickTicks"] + (long)pair.b["tickTimeTicks"]) problems.Add("cadence: the " + pair.n + " payload is off the pre-save schedule");
                if ((int)pair.a["instance"] != (int)pair.b["instance"]) problems.Add("cadence: the " + pair.n + " payload instance changed");
                if ((int)pair.a["damage"] <= (int)pair.b["damage"]) problems.Add("cadence: the " + pair.n + " payload dealt no damage in its next round");
            }
            BlueprintBuff bleed = BleedOf(t.Holder);
            cases["nextPayloadRound"]["rexVictimBleed"] = HasBuff(t.Targets[0], bleed);
            if (HasBuff(t.Targets[0], bleed)) problems.Add("cadence: bleed appeared on the rex victim; its damage is not attributable to the swallowed payload");
            ExpectControl(control, "cadence.control");
            if (problems.Count > before) yield break;

            // Real native escape on the Dire Crocodile victim; the Tyrannosaurus swallow is the ownership control.
            // Disclosed fixture adjustment: the swallowed victim's Athletics is raised so that the native break-free check
            // (UnitSwallowWholeController -> UnitPartSwallowed.TryToBreakFree -> TryBreakFree) can succeed. Nothing sets
            // ShouldBeFree, calls Free or removes the payload.
            var escape = new JObject();
            cases["crocEscape"] = escape;
            UnitEntityData victim = d.Targets[0];
            escape["athleticsBefore"] = (int)victim.Descriptor.Stats.SkillAthletics.ModifiedValue;
            victim.Descriptor.Stats.SkillAthletics.BaseValue = 300;
            escape["athleticsSet"] = (int)victim.Descriptor.Stats.SkillAthletics.ModifiedValue;
            int dmgBefore = victim.Descriptor.Damage;
            seq = LastSeq;
            foreach (object step in SettleGameTime(0.0, 30f, () => !IsSwallowed(d, 0))) yield return step;
            JArray events = Events(seq, e => true);
            escape["events"] = events;
            // Native escape: the controller's SpitOut(all: false) frees the units marked free by their own break-free
            // check, by calling Free(unit) itself. So the matched chain is SpitOut(false) by this holder, then Free of
            // this victim by this holder, then this victim's UnitPartSwallowed.OnRemove. A spit-out of all, the
            // victim-death handler, or a Free without a preceding SpitOut(false) is a different cause.
            JObject spit = events.OfType<JObject>().FirstOrDefault(e => (string)e["what"] == "native.SpitOut" && (string)e["owner"] == d.Holder.UniqueId && e["all"].Type == JTokenType.Boolean && !(bool)e["all"]);
            bool spitFree = spit != null;
            int spitSeq = spit == null ? int.MaxValue : (int)spit["seq"];
            bool freeAfterSpit = events.OfType<JObject>().Any(e => (string)e["what"] == "native.Free" && (string)e["owner"] == d.Holder.UniqueId && (string)e["unit"] == victim.UniqueId && (int)e["seq"] > spitSeq);
            bool exactRemove = events.OfType<JObject>().Any(e => (string)e["what"] == "native.UnitPartSwallowed.OnRemove" && (string)e["unit"] == victim.UniqueId && (string)e["swallower"] == d.Holder.UniqueId && (int)e["seq"] > spitSeq);
            bool otherCause = events.OfType<JObject>().Any(e => ((string)e["what"] == "native.SpitOut" && (string)e["owner"] == d.Holder.UniqueId && e["all"].Type == JTokenType.Boolean && (bool)e["all"]) ||
                ((string)e["what"] == "native.Free" && (string)e["owner"] == d.Holder.UniqueId && (int)e["seq"] < spitSeq) || ((string)e["what"] == "swallow.HandleUnitDeath" && (string)e["owner"] == d.Holder.UniqueId));
            exactRemove = exactRemove && freeAfterSpit;
            escape["nativeSpitOutFreeOnly"] = spitFree; escape["exactVictimRemoval"] = exactRemove; escape["otherReleaseCause"] = otherCause;
            escape["after"] = State(d);
            if (!spitFree || !exactRemove || otherCause) problems.Add("crocEscape: the release is not a matched native escape of this victim from this holder (" + events.ToString(Formatting.None) + ")");
            ExpectFreed(d, 0, "crocEscape");
            ExpectSwallowed(t, 0, "crocEscape.rexControl");
            foreach (object step in ExpectQuiet(d, new[] { 0 }, "crocEscape", escape)) yield return step;
            escape["damageBeforeAfterQuiet"] = new JArray(dmgBefore, victim.Descriptor.Damage);
            UnitEntityData fresh = SpawnMedium(ObstacleAnalyzer.TraceAlongNavmesh(d.Holder.Position, d.Holder.Position + d.Holder.OrientationDirection * 3f));
            int bites = 0;
            for (; bites < 4 && fresh.Get<UnitPartGrappleTarget>() == null; bites++)
            {
                Rulebook.Trigger(new RuleAttackWithWeapon(d.Holder, fresh, d.Weapons[0], 0));
                yield return null;
            }
            escape["reuse"] = new JObject { ["bites"] = bites, ["newTargetHeld"] = fresh.Get<UnitPartGrappleTarget>() != null };
            if (fresh.Get<UnitPartGrappleTarget>() == null) problems.Add("crocEscape: the freed mouth could not take a new victim within four bites");
            ExpectSwallowed(t, 0, "crocEscape.rexControl.afterReuse");
            ExpectControl(control, "crocEscape.control");

            // Exact victim-death release and mouth reuse on the Tyrannosaurus.
            var death = new JObject { ["before"] = State(t) };
            cases["rexVictimDeath"] = death;
            seq = LastSeq;
            GameHelper.KillUnit(t.Targets[0]);
            foreach (object step in SettleGameTime(1.0, 20f, () => !IsSwallowed(t, 0))) yield return step;
            death["after"] = State(t);
            death["events"] = Events(seq, e => ((string)e["what"]).StartsWith("swallow.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal));
            ExpectFreed(t, 0, "rexVictimDeath");
            if (unrelatedRex == null || !t.Targets[0].Descriptor.Buffs.RawFacts.Contains(unrelatedRex))
                death["unrelatedAfterDeath"] = "removed by the death purge (not StayOnDeath)";
            UnitEntityData fresh2 = SpawnMedium(ObstacleAnalyzer.TraceAlongNavmesh(t.Holder.Position, t.Holder.Position + t.Holder.OrientationDirection * 4f));
            int bites2 = 0;
            for (; bites2 < 4 && fresh2.Get<UnitPartGrappleTarget>() == null; bites2++)
            {
                Rulebook.Trigger(new RuleAttackWithWeapon(t.Holder, fresh2, t.Weapons[0], 0));
                yield return null;
            }
            death["reuse"] = new JObject { ["bites"] = bites2, ["newTargetHeld"] = fresh2.Get<UnitPartGrappleTarget>() != null };
            if (fresh2.Get<UnitPartGrappleTarget>() == null) problems.Add("rexVictimDeath: the freed mouth could not take a new victim within four bites");
            ExpectControl(control, "rexVictimDeath.control");
            if (controlUnrelated == null || !control.Targets[0].Descriptor.Buffs.RawFacts.Contains(controlUnrelated)) problems.Add("c3b: the control's unrelated effect was lost");
            cases["controlFinal"] = State(control);
        }

        private IEnumerable<object> C3bSave()
        {
            var cases = new JObject();
            result["cases"] = cases;
            Rel d = null, t = null;
            foreach (object step in EstablishSwallow("croc", "dire-crocodile", wormSpot, x => d = x)) yield return step;
            if (d == null) yield break;
            foreach (object step in EstablishSwallow("rex", "tyrannosaurus", trapSpot, x => t = x)) yield return step;
            if (t == null) yield break;
            Game.Instance.IsPaused = true;
            yield return null;
            int before = problems.Count;
            ExpectSwallowed(d, 0, "save.before"); ExpectSwallowed(t, 0, "save.before");
            bool allowed = Game.Instance.SaveManager.IsSaveAllowed();
            cases["beforeSave"] = new JObject { ["saveAllowed"] = allowed, ["croc"] = State(d), ["rex"] = State(t), ["crocPayload"] = PayloadRound(d, 0), ["rexPayload"] = PayloadRound(t, 0) };
            if (!allowed) problems.Add("save: native save admission refused");
            if (problems.Count > before) yield break;
            d.Holder.Descriptor.CustomName = C3bNames[0]; d.Targets[0].Descriptor.CustomName = C3bNames[1];
            t.Holder.Descriptor.CustomName = C3bNames[2]; t.Targets[0].Descriptor.CustomName = C3bNames[3];
            foreach (UnitEntityData u in new[] { d.Holder, d.Targets[0], t.Holder, t.Targets[0] }) { created.Remove(u); awakeAdded.Remove(u); }
            TimeSpan clock = Game.Instance.TimeController.GameTime;
            bool saved = false;
            Game.Instance.SaveGame(Game.Instance.SaveManager.CreateNewSave("ver02c3b"), () => saved = true);
            float until = Time.realtimeSinceStartup + 120f;
            while ((!saved || Game.Instance.SaveManager.CommitInProgress || LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < until)
                yield return null;
            bool finished = saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess;
            cases["afterSave"] = new JObject { ["finished"] = finished, ["gameClockUnchanged"] = Game.Instance.TimeController.GameTime == clock, ["croc"] = State(d), ["rex"] = State(t) };
            if (!finished) { problems.Add("save: the save did not finish"); yield break; }
            ExpectSwallowed(d, 0, "save.after"); ExpectSwallowed(t, 0, "save.after");
            if (problems.Count > before) yield break;

            // Active-swallow holder terminal: the Dire Crocodile's native expiry while its victim is swallowed; the
            // Tyrannosaurus swallow is the ownership control. (The written save already holds both, alive.)
            var expiry = new JObject { ["before"] = State(d) };
            cases["crocActiveExpiry"] = expiry;
            int seq = LastSeq;
            Buff marker = d.Holder.Descriptor.Buffs.Enumerable.First(b => ReferenceEquals(b.Blueprint, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff));
            typeof(Buff).GetProperty("EndTime", Any).SetValue(marker, Game.Instance.TimeController.GameTime - TimeSpan.FromMilliseconds(1), null);
            d.Holder.Descriptor.Buffs.UpdateNextEvent();
            d.Holder.Descriptor.Buffs.Tick();
            foreach (object step in SettleGameTime(1.0, 25f, () => d.Holder.Destroyed && !IsSwallowed(d, 0))) yield return step;
            expiry["after"] = State(d);
            expiry["events"] = Events(seq, e => ((string)e["what"]).StartsWith("swallow.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal));
            if (!d.Holder.Destroyed) problems.Add("crocActiveExpiry: the holder was not destroyed");
            ExpectFreed(d, 0, "crocActiveExpiry");
            ExpectSwallowed(t, 0, "crocActiveExpiry.rexControl");
            foreach (object step in ExpectQuiet(d, new[] { 0 }, "crocActiveExpiry", expiry)) yield return step;
            ExpectSwallowed(t, 0, "crocActiveExpiry.rexControl.afterQuiet");
            created.Add(d.Targets[0]); created.Add(t.Holder); created.Add(t.Targets[0]);
        }

        private IEnumerable<object> C3bReload()
        {
            UnitEntityData[] units = C3bNames.Select(n => Game.Instance.State.Units.FirstOrDefault(u => u.Descriptor.CustomName == n)).ToArray();
            result["found"] = new JArray(units.Select(u => (object)(u != null)).ToArray());
            if (units.Any(u => u == null)) { problems.Add("reload: a named unit is missing"); yield break; }
            created.AddRange(units);
            foreach (UnitEntityData u in units) Wake(u);
            var row = new JObject();
            result["reload"] = row;
            row["atLoad"] = Snapshot(units);
            CheckReset(units, "reload.atLoad");
            int[] damage = units.Select(u => u.Descriptor.Damage).ToArray();
            TimeSpan start = Game.Instance.TimeController.GameTime;
            foreach (object step in SettleGameTime(13.0, 40f, () => true)) yield return step;
            row["gameSeconds"] = (Game.Instance.TimeController.GameTime - start).TotalSeconds;
            row["afterRounds"] = Snapshot(units);
            if ((double)row["gameSeconds"] < 12.0) problems.Add("reload: fewer than two rounds of game time passed");
            for (int i = 0; i < units.Length; i++) if (units[i].Descriptor.Damage != damage[i]) problems.Add("reload: " + C3bNames[i] + " took damage after the reset");
            CheckReset(units, "reload.afterRounds");
        }

        /// <summary>
        /// Establish then promote (all of <paramref name="eligible"/>), with a fresh setup only after an ordinary failed
        /// maintain, within <see cref="PromotionRetryBudget"/>. Every attempt's evidence is kept.
        /// </summary>
        private IEnumerable<object> EstablishPromoted(string name, string key, Vector3 spot, string[] kinds, int[] eligible, Action<Rel> done)
        {
            var attempts = (JArray)(result["setupAttempts." + name] ?? (result["setupAttempts." + name] = new JArray()));
            while (true)
            {
                Rel r = null;
                foreach (object step in Establish(name, key, spot, kinds, x => r = x)) yield return step;
                if (r == null) yield break;
                var row = new JObject { ["attempt"] = attempts.Count, ["holder"] = r.Holder.UniqueId,
                    ["targets"] = new JArray(r.Targets.Select(t => (object)t.UniqueId).ToArray()),
                    ["eligibility"] = result["eligibility." + name]?.DeepClone(), ["established"] = result["established." + name]?.DeepClone() };
                attempts.Add(row);
                foreach (object step in AwaitPromotion(r, eligible, name, true)) yield return step;
                row["promoted"] = promotionOk; row["ordinaryFailedMaintain"] = lastPromotionOrdinaryRelease;
                if (promotionOk) { done(r); yield break; }
                if (!lastPromotionOrdinaryRelease) { problems.Add(name + ": not promoted (" + result["promotion." + name]["maintain"].ToString(Formatting.None) + ")"); yield break; }
                if (promotionRetries >= PromotionRetryBudget) { problems.Add(name + ": ordinary failed maintain with the retry budget exhausted"); yield break; }
                promotionRetries++;
                foreach (UnitEntityData t in r.Targets) t.Destroy();
                r.Holder.Destroy();
            }
        }

        /// <summary>Each grab limb's identity and its current occupant, keyed by the weapon item, not a list index.</summary>
        private JArray Mouths(Rel r, ItemEntityWeapon[] mouths)
        {
            MethodInfo occupant = links.GetMethod("OccupantOf", Any);
            return new JArray(mouths.Select(w => (object)new JObject { ["limb"] = LimbId(r.Holder, w), ["blueprint"] = w.Blueprint.name,
                ["occupant"] = r.Holder.Destroyed ? null : (occupant.Invoke(null, new object[] { r.Holder, w }) as UnitEntityData)?.UniqueId }).ToArray());
        }

        /// <summary>A stable limb identity on its holder: the body slot that carries the weapon item (by reference).</summary>
        private static string LimbId(UnitEntityData holder, ItemEntityWeapon w)
        {
            if (ReferenceEquals(holder.Body.PrimaryHand.MaybeWeapon, w)) return "primaryHand";
            if (holder.Body.AdditionalLimbs != null)
                for (int k = 0; k < holder.Body.AdditionalLimbs.Count; k++)
                    if (ReferenceEquals(holder.Body.AdditionalLimbs[k].MaybeWeapon, w)) return "additionalLimb" + k;
            return "unslotted:" + w.Blueprint.name;
        }

        private string OccupantIn(JArray mouths, Rel r, ItemEntityWeapon w) =>
            (string)mouths.OfType<JObject>().First(m => (string)m["limb"] == LimbId(r.Holder, w))["occupant"];

        // ---------------------------------------------------------------- C3c: two engulfed victims in one Giant Flytrap

        internal static readonly string[] C3cNames = { "KMG_C3c_Trap", "KMG_C3c_VictimB", "KMG_C3c_VictimC" };

        /// <summary>
        /// One Flytrap with two living engulfed victims (A, B) promoted through the real maintain path on different
        /// mouths; A dies (exact removal, B preserved and continuing); A's mouth takes C through a real bite and
        /// promotion; B and C go through a finished native save with paused-state preservation and the next payload
        /// round; then the Flytrap dies with both engulfed. A Purple Worm swallow is the independent ownership control.
        /// </summary>
        private IEnumerable<object> C3cMulti()
        {
            var cases = new JObject();
            result["cases"] = cases;
            // Independent ownership control: a Purple Worm swallow (a native swallow needs no per-round maintain).
            Rel control = null;
            foreach (object step in EstablishPromoted("control", "purple-worm", wormSpot, new[] { "medium" }, new[] { 0 }, x => control = x)) yield return step;
            if (control == null) yield break;
            Buff controlUnrelated = AddUnrelated(control.Targets[0]);

            // A and B: two Medium victims on two different mouths of one Flytrap, both engulfed.
            Rel f = null;
            foreach (object step in EstablishPromoted("multi", "giant-flytrap", trapSpot, new[] { "medium", "medium" }, new[] { 0, 1 }, x => f = x)) yield return step;
            if (f == null) yield break;
            ItemEntityWeapon mouthA = f.Weapons[0], mouthB = f.Weapons[1];
            if (ReferenceEquals(mouthA, mouthB)) { problems.Add("multi: A and B were bitten by the same limb"); yield break; }
            Buff unrelatedB = AddUnrelated(f.Targets[1]);
            Game.Instance.IsPaused = true;
            yield return null;
            int before = problems.Count;
            JObject two = State(f);
            two["mouths"] = Mouths(f, new[] { mouthA, mouthB });
            cases["twoEngulfed"] = two;
            ExpectSwallowed(f, 0, "multi.A"); ExpectSwallowed(f, 1, "multi.B");
            var list = two["native.swallowedUnits"] as JArray ?? new JArray();
            if (list.Count != 2 || !list.Any(v => (string)v == f.Targets[0].UniqueId) || !list.Any(v => (string)v == f.Targets[1].UniqueId))
                problems.Add("multi: the Flytrap's native swallowed list does not hold exactly A and B: " + list);
            if (OccupantIn((JArray)two["mouths"], f, mouthA) != f.Targets[0].UniqueId || OccupantIn((JArray)two["mouths"], f, mouthB) != f.Targets[1].UniqueId)
                problems.Add("multi: A and B do not occupy their own distinct mouths: " + two["mouths"].ToString(Formatting.None));
            if ((((JArray)two["raw.links"]) ?? new JArray()).Count(l => ((string)l).Split('|')[4] == "1") != 2) problems.Add("multi: not exactly two raw Engulfed records");
            ExpectSwallowed(control, 0, "multi.control");
            if (problems.Count > before) yield break;

            // A dies inside: exact removal; B preserved on the same Flytrap and continuing.
            JObject bBefore = PayloadRound(f, 1);
            var death = new JObject { ["before"] = two, ["bPayload"] = bBefore };
            cases["victimADeath"] = death;
            int seq = LastSeq;
            GameHelper.KillUnit(f.Targets[0]);
            foreach (object step in SettleGameTime(0.0, 10f, () => !IsSwallowed(f, 0))) yield return step;
            JObject afterA = State(f);
            afterA["mouths"] = Mouths(f, new[] { mouthA, mouthB });
            death["after"] = afterA;
            death["events"] = Events(seq, e => ((string)e["what"]).StartsWith("swallow.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal));
            death["bPayloadAfter"] = PayloadRound(f, 1);
            ExpectFreed(f, 0, "victimADeath.A");
            if (OccupantIn((JArray)afterA["mouths"], f, mouthA) != null) problems.Add("victimADeath: A's mouth is not available");
            if (OccupantIn((JArray)afterA["mouths"], f, mouthB) != f.Targets[1].UniqueId) problems.Add("victimADeath: B's mouth changed");
            var listA = afterA["native.swallowedUnits"] as JArray ?? new JArray();
            if (listA.Count != 1 || (string)listA[0] != f.Targets[1].UniqueId) problems.Add("victimADeath: the native list does not hold exactly B: " + listA);
            ExpectSwallowed(f, 1, "victimADeath.B");
            JObject bAfter = (JObject)death["bPayloadAfter"];
            if (bAfter == null || (int)bAfter["instance"] != (int)bBefore["instance"] || (string)bAfter["caster"] != f.Holder.UniqueId)
                problems.Add("victimADeath: B's payload instance or ownership changed");
            if (bAfter != null && (int)bAfter["roundNumber"] < (int)bBefore["roundNumber"]) problems.Add("victimADeath: B's payload round was reset");
            ExpectSwallowed(control, 0, "victimADeath.control");
            if (problems.Count > before) yield break;
            // B's next genuine payload round: on its schedule, same instance, new damage.
            JObject bRef = PayloadRound(f, 1);
            long bTarget = (long)bRef["nextTickTicks"] + TimeSpan.FromSeconds(0.5).Ticks;
            foreach (object step in SettleGameTime(0.0, 20f, () => Game.Instance.TimeController.GameTime.Ticks >= bTarget)) yield return step;
            JObject bNext = PayloadRound(f, 1);
            death["bNextRound"] = bNext;
            if (bNext == null || (int)bNext["roundNumber"] != (int)bRef["roundNumber"] + 1 || (long)bNext["nextTickTicks"] != (long)bRef["nextTickTicks"] + (long)bRef["tickTimeTicks"] ||
                (int)bNext["instance"] != (int)bRef["instance"] || (int)bNext["damage"] <= (int)bRef["damage"])
                problems.Add("victimADeath: B's payload did not continue on its schedule: " + bRef + " -> " + bNext);
            if (problems.Count > before) yield break;

            // A's freed mouth takes C through a real bite; C is promoted through the real maintain path.
            UnitEntityData c = SpawnMedium(ObstacleAnalyzer.TraceAlongNavmesh(f.Holder.Position, f.Holder.Position + Quaternion.Euler(0, f.Holder.Orientation - 60f, 0) * Vector3.forward * 2.5f));
            // C is bitten with A's freed limb; index 2 of the helper arrays is C on mouthA (the mapping is asserted by limb below).
            f.Targets = new[] { f.Targets[0], f.Targets[1], c };
            f.Weapons = new[] { mouthA, mouthB, mouthA };
            var reuse = new JObject();
            cases["mouthReuse"] = reuse;
            int bites = 0;
            for (; bites < 4 && !IsHeld(f, 2); bites++)
            {
                Rulebook.Trigger(new RuleAttackWithWeapon(f.Holder, c, f.Weapons[2], 0));
                yield return null;
            }
            reuse["bites"] = bites;
            reuse["held"] = IsHeld(f, 2);
            if (!IsHeld(f, 2)) { problems.Add("mouthReuse: A's freed mouth did not take C within four bites"); yield break; }
            foreach (object step in AwaitPromotion(f, new[] { 2 }, "reuseC")) yield return step;
            if (!promotionOk) yield break;
            Game.Instance.IsPaused = true;
            yield return null;
            JObject bc = State(f);
            bc["mouths"] = Mouths(f, new[] { mouthA, mouthB });
            reuse["state"] = bc;
            ExpectSwallowed(f, 1, "mouthReuse.B"); ExpectSwallowed(f, 2, "mouthReuse.C");
            var list2 = bc["native.swallowedUnits"] as JArray ?? new JArray();
            if (list2.Count != 2 || !list2.Any(v => (string)v == f.Targets[1].UniqueId) || !list2.Any(v => (string)v == c.UniqueId))
                problems.Add("mouthReuse: the Flytrap does not own exactly B and C: " + list2);
            if (OccupantIn((JArray)bc["mouths"], f, mouthA) != c.UniqueId || OccupantIn((JArray)bc["mouths"], f, mouthB) != f.Targets[1].UniqueId)
                problems.Add("mouthReuse: C is not on A's former mouth, or B moved: " + bc["mouths"].ToString(Formatting.None));
            if ((((JArray)bc["raw.links"]) ?? new JArray()).Count(l => ((string)l).Split('|')[4] == "1") != 2) problems.Add("mouthReuse: not exactly two raw Engulfed records");
            ExpectSwallowed(control, 0, "mouthReuse.control");
            if (problems.Count > before) yield break;

            // B and C through a finished native save, then their next payload rounds.
            foreach (object step in SettleGameTime(1.0, 30f, () => PayloadOf(f, 2)?.RoundNumber >= 1 && PayloadOf(f, 1)?.RoundNumber >= 1)) yield return step;
            Game.Instance.IsPaused = true;
            yield return null;
            JObject pb = PayloadRound(f, 1), pc = PayloadRound(f, 2), s0 = State(f);
            s0["mouths"] = Mouths(f, new[] { mouthA, mouthB });
            var save = new JObject { ["bPayload"] = pb, ["cPayload"] = pc, ["state"] = s0 };
            cases["save"] = save;
            bool allowed = Game.Instance.SaveManager.IsSaveAllowed();
            save["saveAllowed"] = allowed;
            if (!allowed) { problems.Add("save: native save admission refused"); yield break; }
            f.Holder.Descriptor.CustomName = C3cNames[0]; f.Targets[1].Descriptor.CustomName = C3cNames[1]; c.Descriptor.CustomName = C3cNames[2];
            foreach (UnitEntityData u in new[] { f.Holder, f.Targets[1], c }) { created.Remove(u); awakeAdded.Remove(u); }
            TimeSpan clock = Game.Instance.TimeController.GameTime;
            bool saved = false;
            Game.Instance.SaveGame(Game.Instance.SaveManager.CreateNewSave("ver02c3c"), () => saved = true);
            float until = Time.realtimeSinceStartup + 120f;
            while ((!saved || Game.Instance.SaveManager.CommitInProgress || LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < until)
                yield return null;
            bool finished = saved && !Game.Instance.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess;
            JObject pb2 = PayloadRound(f, 1), pc2 = PayloadRound(f, 2), s1 = State(f);
            s1["mouths"] = Mouths(f, new[] { mouthA, mouthB });
            save["after"] = new JObject { ["callbackReceived"] = saved, ["finished"] = finished, ["gameClockUnchanged"] = Game.Instance.TimeController.GameTime == clock,
                ["bPayload"] = pb2, ["cPayload"] = pc2, ["state"] = s1 };
            if (!finished) { problems.Add("save: the save did not finish"); yield break; }
            if (Game.Instance.TimeController.GameTime != clock) problems.Add("save: the paused save changed the game clock");
            foreach (var pair in new[] { new { b = pb, a = pb2, n = "B" }, new { b = pc, a = pc2, n = "C" } })
                foreach (string key in new[] { "instance", "roundNumber", "nextTickTicks", "tickTimeTicks", "caster", "damage" })
                    if (pair.a == null || !JToken.DeepEquals(pair.b[key], pair.a[key])) problems.Add("save: the save changed " + pair.n + "'s payload " + key);
            foreach (string key in new[] { "native.swallowedUnits", "raw.links", "live.reconciled", "mouths" })
                if (!JToken.DeepEquals(s0[key], s1[key])) problems.Add("save: the save changed " + key);
            ExpectSwallowed(f, 1, "save.B"); ExpectSwallowed(f, 2, "save.C");
            if (unrelatedB == null || !f.Targets[1].Descriptor.Buffs.RawFacts.Contains(unrelatedB)) problems.Add("save: B's unrelated effect was lost");
            if (problems.Count > before) yield break;
            long next = Math.Max((long)pb["nextTickTicks"], (long)pc["nextTickTicks"]) + TimeSpan.FromSeconds(0.5).Ticks;
            foreach (object step in SettleGameTime(0.0, 30f, () => Game.Instance.TimeController.GameTime.Ticks >= next)) yield return step;
            JObject pb3 = PayloadRound(f, 1), pc3 = PayloadRound(f, 2);
            save["nextRound"] = new JObject { ["bPayload"] = pb3, ["cPayload"] = pc3 };
            foreach (var pair in new[] { new { b = pb, a = pb3, n = "B" }, new { b = pc, a = pc3, n = "C" } })
                if (pair.a == null || (int)pair.a["roundNumber"] != (int)pair.b["roundNumber"] + 1 || (long)pair.a["nextTickTicks"] != (long)pair.b["nextTickTicks"] + (long)pair.b["tickTimeTicks"] ||
                    (int)pair.a["instance"] != (int)pair.b["instance"] || (int)pair.a["damage"] <= (int)pair.b["damage"])
                    problems.Add("save: " + pair.n + "'s payload did not continue on the retained schedule");
            ExpectSwallowed(control, 0, "save.control");
            if (problems.Count > before) yield break;

            // The living Flytrap dies with both B and C engulfed.
            Game.Instance.IsPaused = true;
            yield return null;
            ExpectSwallowed(f, 1, "holderDeath.precondition.B"); ExpectSwallowed(f, 2, "holderDeath.precondition.C");
            if (problems.Count > before) yield break;
            var hd = new JObject { ["before"] = State(f) };
            ((JObject)hd["before"])["mouths"] = Mouths(f, new[] { mouthA, mouthB });
            cases["holderDeath"] = hd;
            seq = LastSeq;
            TimeSpan killedAt = Game.Instance.TimeController.GameTime;
            GameHelper.KillUnit(f.Holder);
            foreach (object step in SettleGameTime(0.0, 20f, () => !IsSwallowed(f, 1) && !IsSwallowed(f, 2))) yield return step;
            hd["releaseGameSeconds"] = (Game.Instance.TimeController.GameTime - killedAt).TotalSeconds;
            hd["released"] = !IsSwallowed(f, 1) && !IsSwallowed(f, 2);
            hd["after"] = State(f);
            hd["events"] = Events(seq, e => ((string)e["what"]).StartsWith("swallow.", StringComparison.Ordinal) || ((string)e["what"]).StartsWith("native.", StringComparison.Ordinal));
            ExpectFreed(f, 1, "holderDeath.B"); ExpectFreed(f, 2, "holderDeath.C");
            foreach (object step in ExpectQuiet(f, new[] { 1, 2 }, "holderDeath", hd)) yield return step;
            ExpectSwallowed(control, 0, "holderDeath.control");
            if (controlUnrelated == null || !control.Targets[0].Descriptor.Buffs.RawFacts.Contains(controlUnrelated)) problems.Add("holderDeath: the control's unrelated effect was lost");
            if (unrelatedB == null || !f.Targets[1].Descriptor.Buffs.RawFacts.Contains(unrelatedB)) problems.Add("holderDeath: B's unrelated effect was lost");
            hd["controlFinal"] = State(control);
            created.Add(f.Holder); created.Add(f.Targets[1]); created.Add(c);
        }

        private IEnumerable<object> C3cReload()
        {
            UnitEntityData[] units = C3cNames.Select(n => Game.Instance.State.Units.FirstOrDefault(u => u.Descriptor.CustomName == n)).ToArray();
            result["found"] = new JArray(units.Select(u => (object)(u != null)).ToArray());
            if (units.Any(u => u == null)) { problems.Add("reload: a named participant is missing"); yield break; }
            created.AddRange(units);
            foreach (UnitEntityData u in units) Wake(u);
            var row = new JObject();
            result["reload"] = row;
            row["atLoad"] = Snapshot(units);
            CheckReset(units, "reload.atLoad");
            int[] damage = units.Select(u => u.Descriptor.Damage).ToArray();
            TimeSpan start = Game.Instance.TimeController.GameTime;
            foreach (object step in SettleGameTime(13.0, 40f, () => true)) yield return step;
            row["gameSeconds"] = (Game.Instance.TimeController.GameTime - start).TotalSeconds;
            row["afterRounds"] = Snapshot(units);
            if ((double)row["gameSeconds"] < 12.0) problems.Add("reload: fewer than two rounds of game time passed");
            for (int i = 0; i < units.Length; i++) if (units[i].Descriptor.Damage != damage[i]) problems.Add("reload: " + C3cNames[i] + " took damage after the reset");
            CheckReset(units, "reload.afterRounds");
        }

        // ---------------------------------------------------------------- reach (ordinary route)

        /// <summary>
        /// Ordinary route for the G3 save boundary: the Purple Worm's own AI grabs a humanoid in its native hostile faction;
        /// a player-controllable disposable Wizard queues a prepared Quickened Dominate Person while the enemy is held.
        /// The ordinary combat exit and maintain edges are observed separately before seeking native save admission.
        /// The older Standard lane uses the main character and a temporary grant/parameters for diagnosis.
        /// </summary>
        private IEnumerable<object> Reach(bool closeGeometry, bool quickened = false)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var steps = new JArray();
            result["sequence"] = steps;
            UnitEntityData worm = Summon("purple-worm", true);
            if (worm == null) { problems.Add("reach: the worm was not summoned"); yield break; }
            // Left where the summon spell placed it, near the caster (as the accepted C2a G1 route).
            worm.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            steps.Add("summoned purple worm (brain active: " + worm.IsBrainActive + ")");
            var dominate = NativeDominationSpell();
            if (dominate == null) { problems.Add("reach: native DominatePerson not found"); yield break; }
            if (quickened)
            {
                impatienceRemovals = new DeedLifecycleProbe.RemovalReader();
                result["impatienceRemovals"] = impatienceRemovals.Rows;
                EventBus.Subscribe(impatienceRemovals);
            }
            UnitEntityData caster = main;
            AbilityData prepared = null;
            if (quickened)
            {
                caster = SpawnMedium(ObstacleAnalyzer.TraceAlongNavmesh(main.Position,
                    main.Position + Vector3.Cross(Vector3.up, main.OrientationDirection) * 1.3f));
                if (caster == null) { problems.Add("reach: could not create a disposable wizard"); yield break; }
                prepared = PrepareQuickenedDomination(caster, dominate, out Feature quicken);
                result["quickenedSpell"] = new JObject
                {
                    ["caster"] = caster.UniqueId, ["book"] = prepared.Spellbook.Blueprint.AssetGuid,
                    ["spell"] = dominate.AssetGuid, ["level"] = prepared.SpellLevel,
                    ["bookCasterLevel"] = prepared.Spellbook.CasterLevel,
                    ["action"] = prepared.ActionType.ToString(),
                    ["slotBefore"] = prepared.ParamSpellSlot.Available,
                    ["knownOnBook"] = prepared.Spellbook.IsKnown(dominate),
                    ["baseSpellLevel"] = 5,
                    ["metamagicCost"] = Metamagic.Quicken.DefaultCost(),
                    ["quickenFeat"] = quicken.Blueprint.AssetGuid,
                    ["quickenFeatName"] = quicken.Blueprint.name,
                    ["quickenFeatOwner"] = quicken.Owner.Unit.UniqueId,
                    ["quickenCollectedForSpell"] = true
                };
            }
            Ability granted = quickened ? null : RegisterStandardReachAbility(main, dominate);
            object grab = grabType.GetMethod("Find", Any).Invoke(null, new object[] { worm });
            UnitEntityData hostile = null;
            Vector3 at = ObstacleAnalyzer.TraceAlongNavmesh(worm.Position, worm.Position + worm.OrientationDirection * 4f);
            if (closeGeometry)
            {
                // Set up a bite in the caster's immediate lane. Let the game advance the
                // worm, the attack, the maintain check and the spell command itself.
                Vector3 forward = main.OrientationDirection;
                Place(worm, ObstacleAnalyzer.TraceAlongNavmesh(main.Position, main.Position + forward * 2f));
                at = ObstacleAnalyzer.TraceAlongNavmesh(main.Position, main.Position + forward * 4f);
                result["lane"] = new JObject
                {
                    ["casterToWorm"] = Vector3.Distance(caster.Position, worm.Position),
                    ["casterToHostileSpawn"] = Vector3.Distance(caster.Position, at),
                    ["wormToHostileSpawn"] = Vector3.Distance(worm.Position, at)
                };
            }
            foreach (BlueprintUnit candidate in ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintUnit>()
                .Where(u => u.Faction != null && !u.Faction.Peaceful && u.Faction.AttackFactions != null && u.Faction.AttackFactions.Contains(main.Blueprint.Faction) &&
                    u.Size == Kingmaker.Enums.Size.Medium && !u.name.StartsWith("KMG_", StringComparison.Ordinal))
                .OrderBy(u => u.name.IndexOf("Bandit", StringComparison.OrdinalIgnoreCase) >= 0 ? 0 : 1).ThenBy(u => u.AssetGuid).Take(25))
            {
                UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(candidate, at, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                if (unit == null) continue;
                Game.Instance.EntityCreator.Tick();
                bool ok = unit.IsEnemy(main) && unit.IsEnemy(worm) &&
                    (prepared ?? new AbilityData(granted)).CanTarget(new Kingmaker.Utility.TargetWrapper(unit)) &&
                    (bool)grabType.GetMethod("IsSwallowSizeAllowed", Any).Invoke(grab, new object[] { worm, unit });
                if (ok) { hostile = unit; break; }
                unit.Destroy();
            }
            if (hostile == null) { problems.Add("reach: no eligible native hostile humanoid"); yield break; }
            created.Add(hostile);
            hostile.Descriptor.Stats.HitPoints.BaseValue = 100000;
            runner.GetMethod("SetExpandedSummoningBrainActive", Any).Invoke(null, new object[] { hostile, false });
            Wake(hostile);
            var r = new Rel { Name = "reach", Holder = worm, Targets = new[] { hostile }, Grab = grab, Multi = false,
                HoldBuff = (BlueprintBuff)grabType.GetField("HoldBuff").GetValue(grab), HeldBuff = (BlueprintBuff)grabType.GetField("GrappledBuff").GetValue(grab),
                SwallowedBuff = (BlueprintBuff)grabType.GetField("SwallowedBuff").GetValue(grab), Weapons = GrabWeapons(worm, grab) };
            result["hostile"] = new JObject { ["blueprint"] = hostile.Blueprint.name, ["faction"] = hostile.Descriptor.Faction.name, ["size"] = hostile.Descriptor.State.Size.ToString() };
            steps.Add("spawned native hostile " + hostile.Blueprint.name + " (unmodified faction " + hostile.Descriptor.Faction.name + ")");
            int seq = LastSeq;
            foreach (object step in SettleGameTime(0.0, 90f, () => IsHeld(r, 0) || IsSwallowed(r, 0))) yield return step;
            result["atHold"] = new JObject { ["state"] = State(r), ["inCombat"] = Game.Instance.Player.IsInCombat, ["saveAllowed"] = Game.Instance.SaveManager.IsSaveAllowed(),
                ["events"] = Events(seq, e => true) };
            if (!IsHeld(r, 0)) { problems.Add("reach: the worm's own AI did not hold the hostile (swallowed early: " + IsSwallowed(r, 0) + ")"); yield break; }
            if (!Game.Instance.Player.IsInCombat || Game.Instance.SaveManager.IsSaveAllowed()) problems.Add("reach: at the hold the party was not in combat with saving refused");
            int timelineStart = LastSeq;
            HoldLifecycleObserver.ReachHolder = worm.UniqueId;
            HoldLifecycleObserver.ReachTarget = hostile.UniqueId;
            steps.Add("worm AI bite established the hold; saving refused in combat");
            var attempts = new JArray();
            result["dominate"] = attempts;
            Kingmaker.UnitLogic.Commands.UnitUseAbility command = null;
            for (int attempt = 0; attempt < (closeGeometry ? 1 : 3) &&
                (closeGeometry ? hostile.IsEnemy(main) : hostile.Descriptor.Faction != main.Descriptor.Faction) &&
                !IsSwallowed(r, 0); attempt++)
            {
                if (!quickened)
                    granted.OverrideParams = new AbilityParams { CasterLevel = 20, SpellLevel = 4, DC = 100 };
                var ability = prepared ?? new AbilityData(granted);
                var target = new Kingmaker.Utility.TargetWrapper(hostile);
                var observation = new JObject
                {
                    ["attempt"] = attempt, ["targetableWhenIssued"] = ability.CanTarget(target),
                    ["distanceWhenIssued"] = Vector3.Distance(caster.Position, hostile.Position),
                    ["heldWhenIssued"] = IsHeld(r, 0), ["caster"] = caster.UniqueId,
                    ["directlyControllable"] = caster.IsDirectlyControllable, ["inGame"] = caster.IsInGame,
                    ["availableWhenIssued"] = ability.IsAvailable
                };
                if (quickened && (!caster.IsDirectlyControllable || !caster.IsInGame ||
                    !ability.IsAvailable || !ability.CanTarget(target) || !prepared.ParamSpellSlot.Available))
                {
                    attempts.Add(observation);
                    problems.Add("reach: the caster or Quickened preparation did not meet native command eligibility");
                    yield break;
                }
                command = new Kingmaker.UnitLogic.Commands.UnitUseAbility(ability, target);
                if (!quickened) command.IgnoreCooldown(TimeSpan.Zero);
                if (quickened)
                {
                    dominationObserver = new DominationTrace(caster, hostile, dominate);
                    observation["nativeRules"] = dominationObserver.Evidence;
                    EventBus.Subscribe(dominationObserver);
                }
                try
                {
                    caster.Commands.Run(command);
                    foreach (object step in SettleGameTime(0.0, 20f, () => command.IsFinished)) yield return step;
                }
                finally { EndDominationObservation(); }
                observation["result"] = command.Result.ToString();
                observation["finished"] = command.IsFinished;
                observation["hostileFaction"] = hostile.Descriptor.Faction.name;
                observation["stillEnemy"] = hostile.IsEnemy(main);
                observation["distance"] = Vector3.Distance(caster.Position, hostile.Position);
                observation["swallowedAlready"] = IsSwallowed(r, 0);
                if (quickened) observation["slotAfter"] = prepared.ParamSpellSlot.Available;
                attempts.Add(observation);
            }
            RestoreReachAbility();
            bool dominated = closeGeometry
                ? command != null && command.IsFinished &&
                    command.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success &&
                    !hostile.IsEnemy(main) && (!quickened || !prepared.ParamSpellSlot.Available)
                : hostile.Descriptor.Faction == main.Descriptor.Faction;
            if (closeGeometry)
                result["afterDominateAttempt"] = new JObject
                {
                    ["state"] = State(r),
                    ["inCombat"] = Game.Instance.Player.IsInCombat,
                    ["saveAllowed"] = Game.Instance.SaveManager.IsSaveAllowed(),
                    ["victimImpatience"] = ReachImpatience(hostile)
                };
            if (!dominated) { problems.Add("reach: Dominate Person did not take the held enemy before the swallow (" + attempts.ToString(Formatting.None) + ")"); yield break; }
            steps.Add((quickened ? "disposable wizard" : "main character") +
                " cast native Dominate Person on the held enemy (" + command.Result + ")");
            foreach (object step in SettleGameTime(0.0, 60f, () => IsSwallowed(r, 0) && !Game.Instance.Player.IsInCombat && Game.Instance.SaveManager.IsSaveAllowed())) yield return step;
            Game.Instance.IsPaused = true;
            yield return null;
            bool allowed = Game.Instance.SaveManager.IsSaveAllowed();
            result["beforeSave"] = new JObject { ["state"] = State(r), ["inCombat"] = Game.Instance.Player.IsInCombat, ["saveAllowed"] = allowed,
                ["maintain"] = Events(seq, e => (string)e["what"] == "MaintainLink" || (string)e["what"] == "native.Swallow"),
                ["victimImpatienceBeforeControl"] = ReachImpatience(hostile) };
            if (!IsSwallowed(r, 0)) { problems.Add("reach: the worm's maintain did not swallow the dominated victim within the budget"); yield break; }
            if (!allowed) { problems.Add("reach: native save admission refused with the swallow active"); yield break; }
            JArray edges = Events(timelineStart, e => (string)e["owner"] == worm.UniqueId &&
                (string)e["unit"] == hostile.UniqueId &&
                ((string)e["what"] == "player.CombatChanged" || (string)e["what"] == "native.Swallow"));
            result["nativeEdges"] = edges;
            bool ordered = SwallowSaveTerminal.CombatExitPrecedesSwallow(edges.Select(edge =>
                (string)edge["what"] == "native.Swallow" ? SwallowReachEdge.Swallowed :
                    (bool)edge["to"] ? SwallowReachEdge.CombatEntered : SwallowReachEdge.CombatExited));
            result["outOfCombatAtMatchedSwallow"] = ordered;
            if (quickened && (!ordered || Game.Instance.Player.IsInCombat || HoldLifecycleObserver.Dropped != 0))
                problems.Add("reach: the selected promotion did not follow the native out-of-combat route");
            string order = ordered ? "combat-exit-before-swallow" : "required-combat-exit-order-missing";
            result["combatAndSwallowOrder"] = order;
            steps.Add("native admission permits saving after both edges: " + order);
            ExpectSwallowed(r, 0, "reach.beforeSave");
            Buff originalPayload = PayloadOf(r, 0);
            UnitEntityData controlUnit = closeGeometry ? SpawnMedium(main.Position - main.OrientationDirection) : main;
            if (controlUnit == null) { problems.Add("reach: independent save control could not spawn"); yield break; }
            Buff independentMarker = closeGeometry ? AddUnrelated(controlUnit) : null;
            if (quickened)
            {
                // A unit that has nothing to do with the worm gets the same buff, by its own hand as the game gives it. Then the
                // same paused wait as around a save, without one.
                var ticking = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintBuff>().Single(value => value.name == "ImpatienceTickingBuff");
                controlUnit.Descriptor.AddBuff(ticking, controlUnit, (TimeSpan?)null);
                result["impatienceBeforeWait"] = ImpatienceMoment(r, hostile, controlUnit);
                TimeSpan waitClock = Game.Instance.TimeController.GameTime;
                float waited = Time.realtimeSinceStartup + 15f;
                while (Time.realtimeSinceStartup < waited) yield return null;
                result["impatienceAfterWaitWithoutSave"] = ImpatienceMoment(r, hostile, controlUnit);
                if (Game.Instance.TimeController.GameTime != waitClock) problems.Add("reach: the game clock moved during the paused wait");
            }
            var control = controlUnit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => buff.Blueprint.name != "ImpatienceTickingBuff").ToArray();
            result["beforeSave"]["victimImpatienceAtDispatch"] = ReachImpatience(hostile);
            bool payloadActiveAtDispatch = originalPayload != null && originalPayload.Active;
            result["beforeSave"]["payloadActiveAtDispatch"] = payloadActiveAtDispatch;
            seq = LastSeq;
            TimeSpan clock = Game.Instance.TimeController.GameTime;
            bool saved = false;
            Game.Instance.SaveGame(Game.Instance.SaveManager.CreateNewSave("ver02c3areach"), () => saved = true);
            float until = Time.realtimeSinceStartup + 120f;
            while (!SwallowSaveTerminal.Complete(saved, Game.Instance.SaveManager.CommitInProgress,
                LoadingProcess.Instance.IsLoadingInProcess) && Time.realtimeSinceStartup < until)
                yield return null;
            bool commitPending = Game.Instance.SaveManager.CommitInProgress;
            bool loadPending = LoadingProcess.Instance.IsLoadingInProcess;
            bool completed = SwallowSaveTerminal.Complete(saved, commitPending, loadPending);
            result["afterSave"] = new JObject { ["completed"] = completed, ["callbackReceived"] = saved,
                ["commitPending"] = commitPending, ["loadPending"] = loadPending,
                ["gameClockUnchanged"] = Game.Instance.TimeController.GameTime == clock, ["state"] = State(r),
                ["callbacks"] = Events(seq, e => true), ["victimImpatience"] = ReachImpatience(hostile) };
            if (!completed) { problems.Add("reach: the native save did not complete before its deadline"); yield break; }
            if (Game.Instance.TimeController.GameTime != clock) problems.Add("reach: the game clock changed during the paused save");
            ExpectSwallowed(r, 0, "reach.afterSave");
            Buff savedPayload = PayloadOf(r, 0);
            result["originalPayloadRetained"] = originalPayload != null &&
                ReferenceEquals(originalPayload, savedPayload);
            result["activeOwnedPayloadRetained"] = SwallowSaveTerminal.ActivePayloadPreserved(payloadActiveAtDispatch,
                savedPayload != null && savedPayload.Active, (bool)result["originalPayloadRetained"],
                ReferenceEquals(savedPayload?.Context?.MaybeCaster, worm));
            result["foreignBuffsRetained"] = control.All(buff => controlUnit.Descriptor.Buffs.RawFacts.Contains(buff));
            result["foreignBuffCountBeforeSave"] = control.Length;
            if (closeGeometry && (!(bool)result["activeOwnedPayloadRetained"] ||
                independentMarker == null || !independentMarker.Active ||
                !(bool)result["foreignBuffsRetained"]))
                problems.Add("reach: the live payload or the independent pre-save buff control was not preserved");
            if (quickened)
            {
                result["impatienceAfterSave"] = ImpatienceMoment(r, hostile, controlUnit);
                Game.Instance.IsPaused = false;
                foreach (object step in SettleGameTime(3.0, 30f, () => true)) yield return step;
                Game.Instance.IsPaused = true;
                result["impatienceThreeSecondsLater"] = ImpatienceMoment(r, hostile, controlUnit);
                result["impatienceRemovals"] = impatienceRemovals.Rows;
            }
            independentMarker?.Remove();
        }

        private DeedLifecycleProbe.RemovalReader impatienceRemovals;

        private void EndImpatienceObservation()
        {
            if (impatienceRemovals == null) return;
            EventBus.Unsubscribe(impatienceRemovals);
            impatienceRemovals = null;
        }

        /// <summary>Both units' own copies, with the hold, the worm's payload and the domination at the same moment.</summary>
        private JObject ImpatienceMoment(Rel r, UnitEntityData victim, UnitEntityData unrelated)
        {
            return new JObject
            {
                ["gameSeconds"] = Game.Instance.TimeController.GameTime.TotalSeconds, ["inCombat"] = Game.Instance.Player.IsInCombat,
                ["victim"] = ReachImpatience(victim), ["unrelated"] = ReachImpatience(unrelated), ["victimFaction"] = victim.Descriptor.Faction.name,
                ["dominated"] = new JArray(victim.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => buff.Blueprint.name.IndexOf("Dominate", StringComparison.Ordinal) >= 0).Select(buff => buff.Blueprint.name).ToArray()),
                ["state"] = State(r)
            };
        }

        private static BlueprintAbility NativeDominationSpell() => ResourcesLibrary.LibraryObject.GetAllBlueprints()
            .OfType<BlueprintAbility>().FirstOrDefault(blueprint => blueprint.name == "DominatePerson");

        private Ability RegisterStandardReachAbility(UnitEntityData actor, BlueprintAbility spell)
        {
            var ownership = new SwallowTemporaryAbility<Ability, AbilityParams>(
                () => actor.Descriptor.Abilities.GetAbility(spell),
                () =>
                {
                    actor.Descriptor.AddFact(spell);
                    return actor.Descriptor.Abilities.GetAbility(spell);
                }, ability => actor.Descriptor.RemoveFact(ability),
                ability => ability.OverrideParams, (ability, parameters) => ability.OverrideParams = parameters);
            restoreReachAbility = ownership.Release;
            return ownership.Ability;
        }

        private IEnumerable<object> ObserveStandardOwnerCleanup(bool preexisting)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            UnitEntityData actor = SpawnMedium(main.Position - main.OrientationDirection);
            BlueprintAbility spell = NativeDominationSpell();
            if (actor == null || spell == null || actor.Descriptor.Abilities.GetAbility(spell) != null)
            {
                problems.Add("Standard cleanup: the disposable starting spell state differed");
                yield break;
            }

            Ability priorAbility = null;
            AbilityParams prior = null;
            if (preexisting)
            {
                actor.Descriptor.AddFact(spell);
                priorAbility = actor.Descriptor.Abilities.GetAbility(spell);
                if (priorAbility == null) { problems.Add("Standard cleanup: missing existing ability"); yield break; }
                prior = new AbilityParams { CasterLevel = 4, SpellLevel = 1, DC = 15 };
                priorAbility.OverrideParams = prior;
            }

            Ability ability = RegisterStandardReachAbility(actor, spell);
            var temporary = new AbilityParams { CasterLevel = 20, SpellLevel = 4, DC = 100 };
            ability.OverrideParams = temporary;
            bool noHold = actor.Get<UnitPartGrappleTarget>() == null && actor.Get<UnitPartGrappleInitiator>() == null;
            result["beforeEarlyExit"] = new JObject
            {
                ["actor"] = actor.UniqueId, ["spell"] = spell.AssetGuid, ["case"] = preexisting ? "existing" : "temporary",
                ["hasAcquiredAbility"] = ReferenceEquals(actor.Descriptor.Abilities.GetAbility(spell), ability),
                ["hasTemporaryParameters"] = ReferenceEquals(ability.OverrideParams, temporary), ["noHold"] = noHold
            };
            if (!noHold) problems.Add("Standard cleanup: an unrelated hold is active");

            // Let ProbeSlot terminate this owner normally. This witness runs after the registered
            // cleanup and before unit destruction. It observes state and never supplies cleanup.
            verifyReachAbilityRestored = () =>
            {
                Ability after = actor.Descriptor.Abilities.GetAbility(spell);
                bool expectedAbility = ReferenceEquals(after, priorAbility);
                bool expectedParameters = !preexisting || (after != null && ReferenceEquals(after.OverrideParams, prior));
                result["afterOwnerRelease"] = new JObject
                {
                    ["temporaryGrantAbsent"] = !preexisting && after == null,
                    ["originalAbilityRetained"] = preexisting && expectedAbility,
                    ["originalParametersRetained"] = preexisting && expectedParameters
                };
                if (!expectedAbility || !expectedParameters)
                    throw new InvalidOperationException("The Standard probe's registered cleanup did not restore its actual ability state.");
            };
        }

        private static JArray ReachImpatience(UnitEntityData victim)
        {
            return new JArray(victim.Descriptor.Buffs.RawFacts.OfType<Buff>()
                .Where(buff => buff.Blueprint.name == "ImpatienceTickingBuff").Select(buff => new JObject
                {
                    ["victim"] = victim.UniqueId, ["buff"] = buff.Blueprint.AssetGuid,
                    ["instance"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(buff),
                    ["active"] = buff.Active, ["caster"] = buff.Context?.MaybeCaster?.UniqueId,
                    ["endGameSeconds"] = buff.EndTime.TotalSeconds
                }));
        }

        private void RestoreReachAbility()
        {
            restoreReachAbility?.Invoke();
            restoreReachAbility = null;
        }

        private static void EndReachCombatObservation()
        {
            HoldLifecycleObserver.ReachHolder = HoldLifecycleObserver.ReachTarget = null;
        }

        private void EndDominationObservation()
        {
            if (dominationObserver == null) return;
            EventBus.Unsubscribe(dominationObserver);
            dominationObserver = null;
        }

        private sealed class DominationTrace :
            IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleSpellResistanceCheck>
        {
            private readonly UnitEntityData caster;
            private readonly UnitEntityData target;
            private readonly BlueprintAbility spell;
            internal readonly JArray Evidence = new JArray();

            internal DominationTrace(UnitEntityData caster, UnitEntityData target, BlueprintAbility spell)
            {
                this.caster = caster;
                this.target = target;
                this.spell = spell;
            }

            public void OnEventAboutToTrigger(RuleSavingThrow rule) { }
            public void OnEventDidTrigger(RuleSavingThrow rule)
            {
                var context = rule.Reason?.Context;
                if (!ReferenceEquals(rule.Initiator, target) ||
                    !ReferenceEquals(context?.MaybeCaster, caster) ||
                    !ReferenceEquals(context?.SourceAbility, spell)) return;
                Evidence.Add(new JObject
                {
                    ["type"] = rule.Type.ToString(), ["dc"] = rule.DifficultyClass,
                    ["passed"] = rule.IsPassed, ["d20"] = rule.D20.Value,
                    ["total"] = rule.RollResult
                });
            }

            public void OnEventAboutToTrigger(RuleSpellResistanceCheck rule) { }
            public void OnEventDidTrigger(RuleSpellResistanceCheck rule)
            {
                if (!ReferenceEquals(rule.Target, target) ||
                    !ReferenceEquals(rule.Context?.MaybeCaster, caster) ||
                    !ReferenceEquals(rule.Ability, spell)) return;
                Evidence.Add(new JObject
                {
                    ["type"] = "spell-resistance", ["immune"] = rule.TargetIsImmune,
                    ["resisted"] = rule.IsSpellResisted, ["resistance"] = rule.SpellResistance
                });
            }
        }

        private static AbilityData PrepareQuickenedDomination(UnitEntityData caster, BlueprintAbility spell, out Feature quicken)
        {
            var wizard = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("ba34257984f4c41408ce1dc2004e342e");
            if (wizard == null || (spell.AvailableMetamagic & Metamagic.Quicken) == 0)
                throw new InvalidOperationException("The installed spell does not admit native Wizard Quicken.");
            caster.Stats.Intelligence.BaseValue = 50;
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            for (int level = 1; level <= 17; level++)
            {
                var controller = LevelUpController.StartWithoutAssigningStaticInstance(
                    caster.Descriptor, false, null, null, level == 1
                        ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(wizard, false))
                        throw new InvalidOperationException("The disposable Wizard could not select level " + level);
                    controller.ApplyClassMechanics();
                    apply.Invoke(controller, new object[] { caster.Descriptor });
                }
                finally { controller.Cancel(); }
            }

            Spellbook book = caster.Descriptor.GetSpellbook(wizard);
            int wizardLevel = caster.Descriptor.Progression.GetClassLevel(wizard);
            if (book == null || wizardLevel != 17)
                throw new InvalidOperationException("The disposable Wizard is missing its level-17 class or book.");
            int spellLevel = book.Blueprint.SpellList.SpellsByLevel.Single(row =>
                row.Spells.Contains(spell)).SpellLevel;
            if (spellLevel != 5)
                throw new InvalidOperationException("Native Wizard Dominate Person appeared at level " + spellLevel);

            // Detached class-mechanics fixtures do not run the spellbook/UI
            // setup from a player level-up. Initialize the existing book to the
            // observed class level and let the native book admit the actual slot.
            while (book.CasterLevel < wizardLevel) book.AddCasterLevel();
            book.UpdateAllSlotsSize(false);
            book.AddKnown(spellLevel, spell, true);
            book.Rest();
            BlueprintFeature feat = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>()
                .Where(feature => feature.Groups.Contains(FeatureGroup.Feat) &&
                    feature.GetComponent<AddMetamagicFeat>()?.Metamagic == Metamagic.Quicken)
                .Single();
            Feature ownedQuicken = caster.Descriptor.Progression.Features.Enumerable
                .SingleOrDefault(feature => ReferenceEquals(feature.Blueprint, feat));
            if (ownedQuicken == null) ownedQuicken = (Feature)caster.Descriptor.AddFact(feat);
            var options = Rulebook.Trigger(new RuleCollectMetamagic(book, spell));
            if (ownedQuicken == null || !ReferenceEquals(ownedQuicken.Owner.Unit, caster) ||
                !options.KnownMetamagics.Contains(ownedQuicken) || !options.SpellMetamagics.Contains(ownedQuicken))
                throw new InvalidOperationException("The native Wizard lacks owned, spell-specific Quicken eligibility.");
            quicken = ownedQuicken;
            var metamagic = new MetamagicData { SpellLevelCost = Metamagic.Quicken.DefaultCost() };
            metamagic.Add(Metamagic.Quicken);
            var prepared = new AbilityData(spell, book) { MetamagicData = metamagic };
            if (!book.Memorize(prepared, null))
                throw new InvalidOperationException("The native Wizard book rejected Quickened Dominate Person.");
            book.Rest();
            int slotLevel = spellLevel + metamagic.SpellLevelCost;
            var slot = book.GetMemorizedSpells(slotLevel).Single(value => value != null && value.Available &&
                value.Spell != null && ReferenceEquals(value.Spell.Blueprint, spell) &&
                value.Spell.HasMetamagic(Metamagic.Quicken));
            slot.Spell.ParamSpellSlot = slot;
            if (slot.Spell.ActionType != Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Swift)
                throw new InvalidOperationException("The prepared spell did not become a native Swift command.");
            return slot.Spell;
        }

        // ---------------------------------------------------------------- reload

        private IEnumerable<object> Reload()
        {
            var names = new[] { "KMG_C3a_Worm", "KMG_C3a_WormVictim", "KMG_C3a_Trap", "KMG_C3a_TrapVictim", "KMG_C3a_TrapHeld" };
            UnitEntityData[] units = names.Select(n => Game.Instance.State.Units.FirstOrDefault(u => u.Descriptor.CustomName == n)).ToArray();
            result["found"] = new JArray(units.Select(u => (object)(u != null)).ToArray());
            if (units.Any(u => u == null)) { problems.Add("reload: a named unit is missing"); yield break; }
            created.AddRange(units);
            foreach (UnitEntityData u in units) Wake(u);
            var row = new JObject();
            result["reload"] = row;
            row["atLoad"] = Snapshot(units);
            CheckReset(units, "reload.atLoad");
            int[] damage = units.Select(u => u.Descriptor.Damage).ToArray();
            TimeSpan start = Game.Instance.TimeController.GameTime;
            foreach (object step in SettleGameTime(13.0, 40f, () => true)) yield return step;
            row["gameSeconds"] = (Game.Instance.TimeController.GameTime - start).TotalSeconds;
            row["afterRounds"] = Snapshot(units);
            if ((double)row["gameSeconds"] < 12.0) problems.Add("reload: fewer than two rounds of game time passed");
            for (int i = 0; i < units.Length; i++) if (units[i].Descriptor.Damage != damage[i]) problems.Add("reload: " + names[i] + " took damage after the reset");
            CheckReset(units, "reload.afterRounds");
        }

        private static JArray Snapshot(UnitEntityData[] units)
        {
            return new JArray(units.Select(u => (object)new JObject
            {
                ["id"] = u.UniqueId, ["name"] = u.Descriptor.CustomName,
                ["swallowWhole"] = u.Get<UnitPartSwallowWhole>() == null ? null : new JArray(u.Get<UnitPartSwallowWhole>().SwallowedUnits.Select(r => (object)r.Value?.UniqueId).ToArray()),
                ["swallowed"] = u.Get<UnitPartSwallowed>() != null, ["targetPart"] = u.Get<UnitPartGrappleTarget>() != null, ["initiatorPart"] = u.Get<UnitPartGrappleInitiator>() != null,
                ["untargetable"] = (bool)u.Descriptor.State.IsUntargetable,
                ["cantMove"] = u.Descriptor.State.HasCondition(UnitCondition.CantMove), ["cantAct"] = u.Descriptor.State.HasCondition(UnitCondition.CantAct),
                ["buffs"] = new JArray(u.Descriptor.Buffs.RawFacts.OfType<Buff>().Select(b => (object)b.Blueprint.name).ToArray()),
                ["damage"] = u.Descriptor.Damage
            }).ToArray());
        }

        private void CheckReset(UnitEntityData[] units, string name)
        {
            foreach (UnitEntityData u in units)
            {
                bool residue = (u.Get<UnitPartSwallowWhole>() != null && u.Get<UnitPartSwallowWhole>().SwallowedUnits.Count != 0) || u.Get<UnitPartSwallowed>() != null ||
                    u.Get<UnitPartGrappleTarget>() != null || u.Get<UnitPartGrappleInitiator>() != null || (bool)u.Descriptor.State.IsUntargetable ||
                    u.Descriptor.State.HasCondition(UnitCondition.CantMove) || u.Descriptor.State.HasCondition(UnitCondition.CantAct) ||
                    u.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => b.Blueprint.name.Contains("Swallowed") || b.Blueprint.name.Contains("Engulfed") ||
                        b.Blueprint.name.EndsWith("Grapple_Hold", StringComparison.Ordinal) || b.Blueprint.name.EndsWith("Grapple_MultiHold", StringComparison.Ordinal) ||
                        b.Blueprint.name.EndsWith("Grapple_Grappled", StringComparison.Ordinal) || b.Blueprint.name.EndsWith("Grapple_MultiHeld", StringComparison.Ordinal));
                IList<string> raw = u.Blueprint.name.StartsWith("KMG_Summoning_Unit_", StringComparison.Ordinal) ? RawLinks(u) : null;
                if (residue || (raw != null && raw.Count != 0)) problems.Add(name + ": " + u.Descriptor.CustomName + " is not reset");
            }
        }
    }
}
