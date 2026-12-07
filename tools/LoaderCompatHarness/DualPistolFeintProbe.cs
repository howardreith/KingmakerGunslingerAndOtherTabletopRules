using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Utility;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Twirling feint eligibility, defense and per-performer effects (R1-F11, R1-F12), natively: trained versus
    /// untrained Perception defense, a native animal and a native mindless undead, an invisible performer, the 30-foot
    /// boundary, and two performers feinting one target before either attacks. Records the native Bluff check's DC and
    /// roll, targetability, grit before and after, and the target's feint effects by performer.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class BluffObserver : IGlobalRulebookHandler<RuleSkillCheck>
        {
            internal readonly List<RuleSkillCheck> Checks = new List<RuleSkillCheck>();
            public void OnEventAboutToTrigger(RuleSkillCheck evt) { }
            public void OnEventDidTrigger(RuleSkillCheck evt) { if (evt != null && evt.StatType == StatType.CheckBluff) Checks.Add(evt); }
        }

        private UnitEntityData FeintPerformer(string label, Vector3 position)
        {
            UnitEntityData actor = Gunslinger(label, position, 1, 20);
            actor.IsBrainActive = false;
            Equip(actor, Firearm("Pistol"));
            AddFeat(actor, DazzlingDisplayFeature);
            AddFeat(actor, WeaponFocusParametrized, PistolFocusParam());
            AddFeat(actor, GunTwirlingFeat);
            actor.Descriptor.Stats.SkillPersuasion.AddModifier(200, (GameLogicComponent)null, ModifierDescriptor.None);
            return actor;
        }

        /// <summary>The unit <see cref="NativeHostile"/> produced (null if none).</summary>
        private UnitEntityData nativeHostileResult;

        /// <summary>
        /// Waits (bounded, 30 frames) until a spawned unit has joined the game state. SpawnUnit only queues a new unit; the
        /// engine's entity-creation controller adds it to the state on a later tick of its own.
        /// </summary>
        private IEnumerable<object> UntilInState(UnitEntityData unit)
        {
            int first = Time.frameCount;
            yield return Until("a spawned unit to join the game state", () => unit.IsInState || Time.frameCount > first + 30, 10);
        }

        /// <summary>
        /// A disposable hostile copy of the first native unit matching the predicate (its creature type and stats kept), in
        /// <see cref="nativeHostileResult"/>. A unit is checked, used or removed only after the engine has added it to the game
        /// state (the engine interrupts every command aimed at a unit outside the state, and removing a still-queued unit
        /// disposed it before the queue later added it, which is what earlier runs did).
        /// </summary>
        private IEnumerable<object> NativeHostile(UnitEntityData enemyOf, Vector3 position, Func<BlueprintUnit, bool> match, JObject row, string key,
            string typeFallbackFact = null, bool typeFallback = false)
        {
            nativeHostileResult = null;
            BlueprintUnit[] sources = ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(b => b != null && match(b))
                .OrderBy(b => b.AssetGuid, StringComparer.Ordinal).Take(8).ToArray();
            var tried = new JArray();
            row[key + "CandidatesTried"] = tried;
            if (sources.Length == 0) yield break;
            // One ordinary disposable hostile supplies a faction hostile to the performer; it is removed once in the state.
            UnitEntityData reference = SpawnHostile(enemyOf, position + Vector3.right * 30f);
            foreach (object w in UntilInState(reference)) yield return w;
            BlueprintFaction hostileFaction = reference.Blueprint.Faction;
            if (reference.IsInState) { RemoveWitness(reference); spawned.Remove(reference); observer.Units.Remove(reference); }
            foreach (BlueprintUnit source in sources)
            {
                BlueprintUnit clone = UnityEngine.Object.Instantiate(source);
                clone.name = "KmgLoaderCompat_Native_" + (++unitIndex);
                clone.Faction = hostileFaction;
                clones.Add(clone);
                UnitEntityData unit = null;
                try { unit = Game.Instance.EntityCreator.SpawnUnit(clone, position, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState); }
                catch (Exception exception) { tried.Add(source.name + ":throws " + exception.GetType().Name); }
                if (unit == null) { tried.Add(source.name + ":null"); continue; }
                foreach (object w in UntilInState(unit)) yield return w;
                if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
                if (!unit.IsInState || !unit.IsInGame)
                {
                    tried.Add(source.name + ":inState=" + unit.IsInState + ";inGame=" + unit.IsInGame);
                    // Only a unit the engine has added is removed here; one it never added is left to the step's cleanup.
                    if (unit.IsInState) RemoveWitness(unit); else spawned.Add(unit);
                    continue;
                }
                tried.Add(source.name + ":used");
                row[key + "Blueprint"] = source.name;
                spawned.Add(unit);
                unit.Descriptor.State.Immortality.Retain();
                unit.IsBrainActive = false;
                row[key + "Intelligence"] = unit.Descriptor.Stats.Intelligence.ModifiedValue;
                row[key + "Type"] = unit.Blueprint.Type == null ? null : unit.Blueprint.Type.name;
                nativeHostileResult = unit;
                yield break;
            }
            row[key + "Blueprint"] = null;
            if (!typeFallback) yield break;
            // Fallback: no native copy joined the game state. The ordinary disposable hostile is used instead, carrying the
            // matched native unit's creature type and Intelligence, and the native creature-type fact that unit's progression
            // gives it (none for a goblin).
            BlueprintUnit model = sources[0];
            UnitEntityData stand = SpawnHostile(enemyOf, position);
            foreach (object w in UntilInState(stand)) yield return w;
            stand.IsBrainActive = false;
            stand.Descriptor.Stats.Intelligence.BaseValue = model.Intelligence;
            if (typeFallbackFact != null)
            {
                var fact = ResourcesLibrary.GetBlueprints<BlueprintFeature>().FirstOrDefault(f => f != null && f.name == typeFallbackFact);
                row[key + "TypeFactAdded"] = fact == null ? null : fact.name;
                if (fact != null) stand.Descriptor.AddFact(fact);
            }
            row[key + "Blueprint"] = "hostile copy typed as " + model.name;
            row[key + "ModelType"] = model.Type == null ? null : model.Type.name;
            row[key + "Intelligence"] = stand.Descriptor.Stats.Intelligence.ModifiedValue;
            row[key + "Type"] = model.Type == null ? null : model.Type.name;
            nativeHostileResult = stand;
        }

        private IEnumerable<object> FeintAttempt(UnitEntityData actor, UnitEntityData target, BluffObserver bluff, JObject row)
        {
            var ability = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(GunTwirlingFeintAbility);
            var buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(GunTwirlingFeintTarget);
            var data = new AbilityData(actor.Descriptor.Abilities.GetAbility(ability));
            row["distanceFeet"] = Math.Round(actor.DistanceTo(target) * FeetPerMeter, 1);
            row["canTarget"] = data.CanTarget(new TargetWrapper(target));
            // A unit joining an ongoing combat can be held waiting for initiative; wait until it can act.
            actor.CombatState.Cooldown.Initiative = 0f;
            yield return Until("feint performer able to act", () => actor.CombatState.CanActInCombat, 10);
            row["performerCanActInCombat"] = actor.CombatState.CanActInCombat;
            row["gritBefore"] = GritOf(actor);
            int checks = bluff.Checks.Count;
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            UnitUseAbility use = Use(actor, ability, target, row);
            double started = Now();
            yield return Until("feint attempt", () => use.IsFinished || Now() > started + 8, 30);
            yield return GameSeconds(0.3);
            row["command"] = use.Result.ToString();
            row["commandStarted"] = use.IsStarted;
            row["commandActed"] = use.IsActed;
            row["commandFinished"] = use.IsFinished;
            row["performerQueue"] = new JArray(actor.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? ":finished" : ":running")));
            row["performerInCombat"] = actor.IsInCombat;
            row["targetInCombat"] = target.IsInCombat;
            row["partyInCombat"] = Game.Instance.Player.IsInCombat;
            row["performerCanAct"] = actor.Descriptor.State.CanAct;
            row["targetAlive"] = !target.Descriptor.State.IsDead;
            row["canTargetAfter"] = data.CanTarget(new TargetWrapper(target));
            row["gritAfter"] = GritOf(actor);
            RuleSkillCheck check = bluff.Checks.Skip(checks).LastOrDefault();
            row["bluffDc"] = check == null ? (JToken)null : check.DC;
            row["bluffRoll"] = check == null ? (JToken)null : check.RollResult;
            row["feintEffectsByPerformer"] = target.Descriptor.Buffs.RawFacts.Count(b => b.Blueprint == buff && b.MaybeContext != null && b.MaybeContext.MaybeCaster == actor);
        }

        private IEnumerator<object> DualPistolFeint()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["feint"] = rows;
            var silenced = SilenceOthers();
            var bluff = new BluffObserver();
            IDisposable subscription = EventBus.Subscribe(bluff);
            try
            {
                Vector3 dir = (to - from).normalized;
                // Trained versus untrained Perception defense, same target stats otherwise.
                foreach (int ranks in new[] { 0, 8 })
                {
                    var row = new JObject();
                    rows[ranks == 0 ? "untrainedPerception" : "trainedPerception"] = row;
                    UnitEntityData actor = FeintPerformer("FeintPerformer", from);
                    UnitEntityData target = SpawnHostile(actor, from + dir * 4f);
                    target.IsBrainActive = false;
                    target.Descriptor.Stats.SkillPerception.BaseValue = ranks;
                    target.Descriptor.Stats.SkillPerception.AddModifier(10, (GameLogicComponent)null, ModifierDescriptor.Competence);
                    row["targetPerception"] = target.Descriptor.Stats.SkillPerception.ModifiedValue;
                    row["targetBab"] = target.Descriptor.Stats.BaseAttackBonus.ModifiedValue;
                    row["targetWisdomBonus"] = target.Descriptor.Stats.Wisdom.Bonus;
                    Fight(actor, target);
                    yield return GameSeconds(0.3);
                    foreach (object w in FeintAttempt(actor, target, bluff, row)) yield return w;
                    ReleaseWitness(actor, target);
                }
                // An invisible performer the target cannot see.
                {
                    var row = new JObject();
                    rows["invisiblePerformer"] = row;
                    UnitEntityData actor = FeintPerformer("FeintPerformer", from);
                    UnitEntityData target = SpawnHostile(actor, from + dir * 4f);
                    target.IsBrainActive = false;
                    var invisibility = ResourcesLibrary.GetBlueprints<BlueprintBuff>().FirstOrDefault(b => b != null && b.name == "InvisibilityBuff");
                    row["invisibilityBuff"] = invisibility == null ? null : invisibility.name;
                    if (invisibility != null) actor.Descriptor.AddBuff(invisibility, actor, TimeSpan.FromMinutes(1));
                    Fight(actor, target);
                    yield return GameSeconds(0.3);
                    row["targetCanSeePerformer"] = target.HasLOS(actor) && !actor.Descriptor.State.HasCondition(UnitCondition.Invisible);
                    foreach (object w in FeintAttempt(actor, target, bluff, row)) yield return w;
                    ReleaseWitness(actor, target);
                }
                // The 30-foot boundary.
                foreach (float feet in new[] { 28f, 32f, 35f })
                {
                    var row = new JObject();
                    rows["range" + feet + "ft"] = row;
                    UnitEntityData actor = FeintPerformer("FeintPerformer", from);
                    UnitEntityData target = SpawnHostile(actor, from + dir * (float)(feet / FeetPerMeter));
                    target.IsBrainActive = false;
                    target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    Fight(actor, target);
                    yield return GameSeconds(0.4);
                    // Both units immobile: delivery happens from this distance or not at all.
                    actor.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    row["edgeDistanceFeet"] = Math.Round((actor.DistanceTo(target) - actor.View.Corpulence - target.View.Corpulence) * FeetPerMeter, 1);
                    foreach (object w in FeintAttempt(actor, target, bluff, row)) yield return w;
                    actor.Descriptor.State.RemoveCondition(UnitCondition.CantMove);
                    ReleaseWitness(actor, target);
                }
                // Two performers feint one target before either attacks; each keeps its own effect.
                {
                    var row = new JObject();
                    rows["twoPerformers"] = row;
                    UnitEntityData first = FeintPerformer("FeintPerformerA", from);
                    UnitEntityData second = FeintPerformer("FeintPerformerB", from + Vector3.Cross(dir, Vector3.up).normalized * 2.5f);
                    UnitEntityData target = SpawnHostile(first, from + dir * 4f);
                    target.IsBrainActive = false;
                    
                    Fight(first, target);
                    Fight(second, target);
                    yield return GameSeconds(0.4);
                    var a = new JObject(); row["first"] = a;
                    foreach (object w in FeintAttempt(first, target, bluff, a)) yield return w;
                    var b = new JObject(); row["second"] = b;
                    foreach (object w in FeintAttempt(second, target, bluff, b)) yield return w;
                    var buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(GunTwirlingFeintTarget);
                    row["effectsOnTarget"] = target.Descriptor.Buffs.RawFacts.Count(f => f.Blueprint == buff);
                    row["firstStillHasOwnEffect"] = target.Descriptor.Buffs.RawFacts.Any(f => f.Blueprint == buff && f.MaybeContext != null && f.MaybeContext.MaybeCaster == first);
                    row["secondHasOwnEffect"] = target.Descriptor.Buffs.RawFacts.Any(f => f.Blueprint == buff && f.MaybeContext != null && f.MaybeContext.MaybeCaster == second);
                    RemoveWitness(second); spawned.Remove(second); observer.Units.Remove(second);
                    ReleaseWitness(first, target);
                }
                // Provider-owned feint feats (Call of the Wild), only when that provider is installed.
                foreach (var provider in new[] { new { Name = "providerGreaterFeint", Guid = "7a5c5d9cfe254079816b9731186c8808" },
                    new { Name = "providerImprovedFeint", Guid = "c83ab6231c1b43eb8edb05835aa7789b" },
                    new { Name = "providerRangedFeint", Guid = "71abadf0e9824858ad2a5ca5728483a3" },
                    new { Name = "noProviderFeatShotControl", Guid = "" } })
                {
                    var feat = string.IsNullOrEmpty(provider.Guid) ? null : ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(provider.Guid);
                    if (!string.IsNullOrEmpty(provider.Guid) && feat == null) { rows[provider.Name] = "provider absent"; continue; }
                    var row = new JObject();
                    rows[provider.Name] = row;
                    UnitEntityData actor = FeintPerformer("FeintPerformer", from);
                    UnitEntityData target = SpawnHostile(actor, from + dir * 4f);
                    target.IsBrainActive = false;
                    target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                    if (feat != null) actor.Descriptor.Progression.Features.AddFeature(feat);
                    Fight(actor, target);
                    yield return GameSeconds(0.3);
                    foreach (object w in FeintAttempt(actor, target, bluff, row)) yield return w;
                    row["standardCooldownAfter"] = Math.Round(actor.CombatState.Cooldown.StandardAction, 2);
                    row["moveCooldownAfter"] = Math.Round(actor.CombatState.Cooldown.MoveAction, 2);
                    var greaterBuff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("3cd99aa7f380453bbfe7f97e9db747d8");
                    row["greaterFeintBuffOnTarget"] = greaterBuff != null && target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == greaterBuff);
                    if (provider.Name == "providerRangedFeint" || provider.Name == "noProviderFeatShotControl")
                    {
                        var feintBuff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(GunTwirlingFeintTarget);
                        ItemEntityWeapon pistol = actor.Body.PrimaryHand.MaybeWeapon;
                        if (pistol != null) SetRounds(pistol, true);
                        row["effectBeforeShot"] = target.Descriptor.Buffs.RawFacts.Count(b => b.Blueprint == feintBuff);
                        actor.CombatState.Cooldown.StandardAction = 0f;
                        var shot = new UnitAttack(target) { IsSingleAttack = true };
                        shot.IgnoreCooldown(null);
                        actor.Commands.Run(shot);
                        double started = Now();
                        yield return Until("feint shot", () => shot.IsFinished || Now() > started + 8, 30);
                        yield return GameSeconds(0.4);
                        row["effectAfterShot"] = target.Descriptor.Buffs.RawFacts.Count(b => b.Blueprint == feintBuff);
                    }
                    ReleaseWitness(actor, target);
                }
                // Last: the animal and mindless cases (an earlier run lost party combat after the animal case).
                // A native animal and a native mindless undead.
                foreach (var kind in new[] { "animal", "mindlessUndead" })
                {
                    var row = new JObject();
                    rows[kind] = row;
                    UnitEntityData actor = FeintPerformer("FeintPerformer", from);
                    Func<BlueprintUnit, bool> kindMatch = kind == "animal"
                        ? (Func<BlueprintUnit, bool>)(b => b.Type != null && (b.Type.name == "Boar" || b.Type.name == "Bear" || b.Type.name == "Dog" || b.Type.name == "Wolf") &&
                            b.name.IndexOf("Summon", StringComparison.OrdinalIgnoreCase) < 0 && b.name.IndexOf("Companion", StringComparison.OrdinalIgnoreCase) < 0 &&
                            b.name.IndexOf("Pet", StringComparison.Ordinal) < 0)
                        : (b => b.AssetGuid == "ccc5faf34b4788b429b9dacbfbcfdc43");
                    foreach (object w in NativeHostile(actor, from + dir * 4f, kindMatch, row, "target")) yield return w;
                    UnitEntityData target = nativeHostileResult;
                    row["unitTypesSeen"] = new JArray(ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(u => u != null && u.Type != null)
                        .Select(u => u.Type.name).Distinct().OrderBy(n => n).Take(40));
                    if (target != null)
                    {
                        Fight(actor, target);
                        yield return GameSeconds(0.3);
                        foreach (object w in FeintAttempt(actor, target, bluff, row)) yield return w;
                    }
                    ReleaseWitness(actor, target ?? actor);
                }
            }
            finally
            {
                subscription.Dispose();
                Restore(silenced);
            }
        }
    }
}
