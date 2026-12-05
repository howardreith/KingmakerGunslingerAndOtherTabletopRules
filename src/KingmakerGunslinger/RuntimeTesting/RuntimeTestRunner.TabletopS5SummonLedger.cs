using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.EntitySystem.Stats;
using KingmakerGunslinger.Spells.Teleportation;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Tabletop follow-up Sprint 5: summon attribution shared by the four review
    // phases (locomotion, flyers, Babau, crowd hover). A phase snapshots the
    // units present at intake and, after each cell and at the end, settles every
    // mod summon created since: its own and those its caster summoned are
    // retired; another summoner's are preserved; one whose summoner cannot be
    // established is recorded and fails restoration without being deleted.
    internal sealed partial class RuntimeTestRunner
    {
        private sealed class S5SummonLedger
        {
            private readonly HashSet<UnitEntityData> _intake;
            private readonly UnitEntityData _caster;
            private readonly object _world;
            internal readonly JArray Settlements = new JArray();
            internal int RetiredSurvivors { get; private set; }
            internal int Ambiguous { get; private set; }
            internal int Preserved { get; private set; }
            internal int Retired { get; private set; }

            internal S5SummonLedger(UnitEntityData caster)
            {
                _caster = caster;
                // The loaded area's state object: a reload of the same map is another world.
                _world = Game.Instance.State.LoadedAreaState;
                // Every unit, in play or not, and those still queued for creation
                // (read, not advanced), belongs to the intake.
                _intake = new HashSet<UnitEntityData>(S5AllUnits());
            }

            /// <summary>Whether the world the phase started in is still the loaded one; cleanup touches nothing otherwise.</summary>
            internal bool SameWorld { get { return Game.Instance != null && Game.Instance.State != null && ReferenceEquals(Game.Instance.State.LoadedAreaState, _world); } }

            internal bool Holds { get { return TabletopS5SummonOwnershipPolicy.RestorationHolds(RetiredSurvivors, Ambiguous); } }

            internal TabletopS5SummonOwnership Classify(UnitEntityData unit, ICollection<UnitEntityData> owned)
            {
                UnitEntityData summoner = S5Summoner(unit);
                return TabletopS5SummonOwnershipPolicy.Classify(_intake.Contains(unit), owned.Contains(unit),
                    unit.Blueprint == null ? null : unit.Blueprint.name, summoner != null, ReferenceEquals(summoner, _caster));
            }

            internal JObject Settle(ExpandedSummoningCorrectionFixture fixture, ICollection<UnitEntityData> owned, string stage)
            {
                // Settlement refuses in any other world (another area, or the same map
                // reloaded): the fixture's units are not there, and nothing is touched.
                if (!SameWorld)
                    throw new InvalidOperationException("The loaded world changed during the phase; the summon ledger does not settle in another world.");
                var retire = new List<UnitEntityData>();
                var row = new JObject { ["stage"] = stage };
                var retired = new JArray(); var preserved = new JArray(); var ambiguous = new JArray();
                // Every unit, in play or not, and the creation queue (read, not advanced).
                foreach (UnitEntityData unit in S5AllUnits())
                {
                    if (unit == null || unit.Destroyed) continue;
                    TabletopS5SummonOwnership ownership = Classify(unit, owned);
                    if (ownership == TabletopS5SummonOwnership.Unrelated) continue;
                    var entry = S5UnitEntry(unit, ownership);
                    if (TabletopS5SummonOwnershipPolicy.Retires(ownership)) { retire.Add(unit); retired.Add(entry); }
                    else if (ownership == TabletopS5SummonOwnership.Foreign) preserved.Add(entry);
                    else ambiguous.Add(entry);
                }
                if (retire.Count > 0) DisposeExpandedSummoningUnits(fixture.Created, retire);
                int survivors = retire.Count(unit => !unit.Destroyed);
                Retired += retire.Count; Preserved += preserved.Count; Ambiguous += ambiguous.Count; RetiredSurvivors += survivors;
                row["retired"] = retired; row["preserved"] = preserved; row["ambiguous"] = ambiguous; row["retiredSurvivors"] = survivors;
                Settlements.Add(row);
                return row;
            }

            internal JObject Summary()
            {
                return new JObject { ["retired"] = Retired, ["preserved"] = Preserved, ["ambiguous"] = Ambiguous,
                    ["retiredSurvivors"] = RetiredSurvivors, ["holds"] = Holds, ["settlements"] = Settlements };
            }
        }

        // Every unit of the state (EntityPool.All, which includes units out of
        // play) and every unit still in the native creation queue, read without
        // advancing it.
        private static List<UnitEntityData> S5AllUnits()
        {
            var units = new List<UnitEntityData>(Game.Instance.State.Units.All);
            foreach (var entry in Game.Instance.EntityCreator.CreationQueue)
            {
                var unit = entry.Entity as UnitEntityData;
                if (unit != null && !units.Contains(unit)) units.Add(unit);
            }
            return units;
        }

        // A phase's full admission: its own predicate (native Default, no
        // narrative overlay) and no desktop modal and no ability selected other
        // than one the phase itself installed.
        private static Func<bool> S5Admission(Func<bool> phase, Func<AbilityData, bool> installed = null)
        {
            return () =>
            {
                if (phase != null && !phase()) return false;
                if (TeleportationConfirmationSurface.UnrelatedModalShown()) return false;
                AbilityData selected = Game.Instance.SelectedAbilityHandler == null ? null : Game.Instance.SelectedAbilityHandler.Ability;
                return selected == null || (installed != null && installed(selected));
            };
        }

        // The summon's native appearance: seen running, then gone within 0.25 s of
        // the buff's own end time (timing consistent with expiry; an early removal
        // inside that window is not distinguished), and the material dissolve value
        // at or below 0.02 with a drawn skinned body (an enabled, active renderer).
        private IEnumerable<int> S5AwaitAppearance(UnitEntityData unit, JObject cast)
        {
            Buff appear = S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff);
            cast["appearanceSeen"] = appear != null;
            TimeSpan expected = appear == null ? TimeSpan.Zero : appear.EndTime, started = Game.Instance.Player.GameTime;
            DateTime deadline = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < deadline && S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null) yield return 0;
            TimeSpan ended = Game.Instance.Player.GameTime;
            cast["appearanceEndedAfterSeconds"] = Math.Round((ended - started).TotalSeconds, 2);
            cast["appearanceEndOffsetSeconds"] = appear == null || expected == TimeSpan.MaxValue ? (double?)null : Math.Round((ended - expected).TotalSeconds, 3);
            cast["appearanceEndedNaturally"] = appear != null && expected != TimeSpan.MaxValue &&
                S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) == null && Math.Abs((ended - expected).TotalSeconds) <= .25;
            foreach (int step in R6Seconds(1f)) yield return step;
            DateTime settle = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < settle && S7MaxDissolve(unit) > .02f) yield return 0;
            cast["dissolveSettled"] = S5Drawn(unit) && S7MaxDissolve(unit) <= .02f;
        }

        // The unit's view has an enabled skinned renderer active in the hierarchy.
        private static bool S5Drawn(UnitEntityData unit)
        {
            return unit != null && !unit.Destroyed && unit.View != null &&
                unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Any(value => value.enabled && value.gameObject.activeInHierarchy);
        }

        // Every command a phase issues is preceded by this: lost admission refuses
        // before anything is issued.
        private static void S5Admit(Func<bool> admitted, string what)
        {
            if (admitted != null && !admitted()) throw new InvalidOperationException("The admitted context was lost before " + what + "; no command is issued.");
        }

        // The shared hostile's intake state: buffs it carries, ability damage and
        // drain. Reset removes what a phase added and restores the rest; Readback
        // reports both directions.
        private sealed class S5HostileIntake
        {
            private readonly UnitEntityData _unit;
            private readonly HashSet<Buff> _buffs;
            private readonly Dictionary<StatType, int[]> _attributes;
            internal S5HostileIntake(UnitEntityData unit)
            {
                _unit = unit;
                _buffs = new HashSet<Buff>(unit.Descriptor.Buffs.Enumerable);
                _attributes = unit.Descriptor.Stats.Attributes.ToDictionary(stat => stat.Type, stat => new[] { stat.Damage, stat.Drain });
            }

            internal JObject Reset()
            {
                var removed = new JArray(); var restored = new JArray();
                foreach (Buff buff in _unit.Descriptor.Buffs.Enumerable.Where(buff => !_buffs.Contains(buff)).ToArray()) { removed.Add(buff.Blueprint.name); buff.Remove(); }
                foreach (ModifiableValueAttributeStat stat in _unit.Descriptor.Stats.Attributes)
                {
                    int[] intake;
                    if (!_attributes.TryGetValue(stat.Type, out intake)) continue;
                    if (stat.Damage != intake[0] || stat.Drain != intake[1]) { restored.Add(stat.Type.ToString()); stat.Damage = intake[0]; stat.Drain = intake[1]; }
                }
                _unit.Descriptor.Damage = 0;
                return new JObject { ["removedBuffs"] = removed, ["restoredAttributes"] = restored };
            }

            internal JObject Readback()
            {
                bool live = !_unit.Destroyed && !_unit.Descriptor.State.IsDead;
                var present = live ? new HashSet<Buff>(_unit.Descriptor.Buffs.Enumerable) : new HashSet<Buff>();
                int added = present.Count(buff => !_buffs.Contains(buff)), missing = _buffs.Count(buff => !present.Contains(buff));
                bool attributes = live && _unit.Descriptor.Stats.Attributes.All(stat =>
                    _attributes.ContainsKey(stat.Type) && stat.Damage == _attributes[stat.Type][0] && stat.Drain == _attributes[stat.Type][1]);
                return new JObject { ["live"] = live, ["damage"] = live ? (int?)_unit.Descriptor.Damage : null, ["addedBuffs"] = added,
                    ["missingIntakeBuffs"] = missing, ["abilityDamageRestored"] = attributes,
                    ["holds"] = live && _unit.Descriptor.Damage == 0 && added == 0 && missing == 0 && attributes };
            }
        }

        // The unit's native summoner record; a unit not linked to its caster
        // records itself, which establishes no summoner.
        private static UnitEntityData S5Summoner(UnitEntityData unit)
        {
            var part = unit == null ? null : unit.Get<UnitPartSummonedMonster>();
            UnitEntityData summoner = part == null ? null : part.Summoner;
            return ReferenceEquals(summoner, unit) ? null : summoner;
        }

        private static JObject S5UnitEntry(UnitEntityData unit, TabletopS5SummonOwnership ownership)
        {
            UnitEntityData summoner = S5Summoner(unit);
            return new JObject { ["id"] = unit.UniqueId, ["blueprint"] = unit.Blueprint == null ? null : unit.Blueprint.name,
                ["summoner"] = summoner == null ? null : summoner.UniqueId, ["ownership"] = ownership.ToString() };
        }

        // A published summon cast through its registered execution ability as a
        // native UnitUseAbility on the caster's own queue (caster level 20, as
        // S7NaturalSummon does). Whatever happens, including the iterator being
        // abandoned mid-cast, its finally stops an unfinished cast (the command
        // interrupted and its execution process detached, so it cannot deliver
        // after the census) and adds to `into` every new unit of the expected
        // blueprint whose native summoner is this caster. Nothing is registered.
        private IEnumerable<int> S5Cast(ExpandedSummoningCorrectionFixture fixture, UnitEntityData caster, string key, JObject row,
            List<UnitEntityData> into, Func<bool> admitted)
        {
            if (admitted != null && !admitted()) throw new InvalidOperationException("The admitted context was lost before casting " + key + ".");
            SummonVariantSpec variant = ExpandedSummoningOwnTierVariant(key, SummonMultiplicity.One);
            BlueprintAbility ability = ResolveExpandedSummoningExecution(fixture.Blueprints, variant, null);
            BlueprintUnit expected = fixture.Blueprints.OfType<BlueprintUnit>().Single(value => value.name ==
                ExpandedSummoningInternalName(ExpandedSummoningIdentityCatalog.UnitSymbol(variant.Creature)));
            var before = new HashSet<UnitEntityData>(S5AllUnits());
            // The cast's own cleanup touches nothing in another world either.
            object world = Game.Instance.State.LoadedAreaState;
            Ability existing = caster.Descriptor.Abilities.GetAbility(ability);
            Ability granted = null, used = existing;
            AbilityParams prior = null;
            row["caster"] = caster.UniqueId; row["ability"] = ability.name; row["borrowed"] = existing != null;
            UnitUseAbility command = null;
            try
            {
                // Inside the try: a grant whose activation throws is still released.
                if (existing == null) { granted = caster.Descriptor.AddFact(ability) as Ability; used = granted; }
                row["granted"] = granted != null;
                prior = used == null ? null : used.OverrideParams;
                if (used == null) throw new InvalidOperationException("The published summon could not be granted to " + caster.CharacterName + ": " + key);
                used.OverrideParams = new AbilityParams { CasterLevel = 20, SpellLevel = variant.ParentTier };
                command = new UnitUseAbility(new AbilityData(used), new TargetWrapper(caster.Position));
                row["castUtc"] = DateTime.UtcNow.ToString("o"); row["castGameSeconds"] = Game.Instance.Player.GameTime.TotalSeconds;
                caster.Commands.Run(command);
                DateTime deadline = DateTime.UtcNow.AddSeconds(25);
                while (DateTime.UtcNow < deadline && !(command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded))) yield return 0;
            }
            finally
            {
                // Each cleanup step is isolated: a step that throws is recorded and
                // the rest, the census last, still run.
                var cleanup = new JArray(); row["cleanupErrors"] = cleanup;
                bool sameWorld = Game.Instance != null && Game.Instance.State != null && ReferenceEquals(Game.Instance.State.LoadedAreaState, world);
                if (!sameWorld) cleanup.Add("world:changed");
                Action<string, Action> step = (name, action) => { if (!sameWorld) return; try { action(); } catch (Exception error) { cleanup.Add(name + ":" + error.Message); } };
                if (command != null)
                {
                    UnitUseAbility mine = command;
                    step("stop", () =>
                    {
                        AbilityExecutionProcess process = mine.ExecutionProcess;
                        row["stoppedUnfinished"] = !mine.IsFinished || (process != null && !process.IsEnded);
                        if (process != null && !process.IsEnded) process.Detach();
                    });
                    step("interrupt", () => { if (!mine.IsFinished) caster.Commands.InterruptAll(value => ReferenceEquals(value, mine)); });
                    step("queue", () => caster.Commands.RemoveFinishedAndUpdateQueue());
                    step("result", () => { row["commandResult"] = mine.Result.ToString(); row["commandFinished"] = mine.IsFinished; });
                }
                step("params", () => { if (used != null) used.OverrideParams = prior; });
                step("grant", () =>
                {
                    Ability present = caster.Descriptor.Abilities.GetAbility(ability);
                    // Release only what this cast added (also when AddFact threw after inserting it).
                    if (present != null && (ReferenceEquals(present, granted) || (existing == null && granted == null))) caster.Descriptor.Abilities.RemoveFact(present);
                });
                step("census", () =>
                {
                    var fresh = S5AllUnits().Where(value => value != null && !before.Contains(value) && ReferenceEquals(value.Blueprint, expected)).ToList();
                    var mineUnits = fresh.Where(value => ReferenceEquals(S5Summoner(value), caster)).ToList();
                    into.AddRange(mineUnits);
                    row["spawned"] = new JArray(mineUnits.Select(unit => unit.UniqueId));
                    row["otherNewSameBlueprint"] = new JArray(fresh.Except(mineUnits).Select(unit => S5UnitEntry(unit, TabletopS5SummonOwnership.Unrelated)));
                });
            }
        }

        // The fixture's own summon for a review cell: the cast must succeed and
        // produce exactly one unit whose native summoner is the fixture's caster;
        // only that unit is registered. A same-blueprint unit summoned by anyone
        // else is never claimed. On refusal any unit the cast did produce stays
        // in `into` (unregistered) and the phase's ledger retires it as
        // attributable.
        private IEnumerable<int> S5NaturalSummon(ExpandedSummoningCorrectionFixture fixture, string key, JObject row, List<UnitEntityData> into,
            Func<bool> admitted)
        {
            var produced = new List<UnitEntityData>();
            try
            {
                foreach (int step in S5Cast(fixture, fixture.Caster, key, row, produced, admitted)) yield return step;
            }
            finally { into.AddRange(produced); }
            bool success = (string)row["commandResult"] == UnitCommand.ResultType.Success.ToString() && (bool?)row["commandFinished"] == true &&
                (bool?)row["stoppedUnfinished"] != true && ((JArray)row["cleanupErrors"]).Count == 0;
            if (!success || produced.Count != 1)
                throw new InvalidOperationException("The published summon did not complete with one creature of the fixture's caster: " + key +
                    " result=" + row["commandResult"] + " produced=" + produced.Count);
            // Not added to fixture.Created: only the phase's ledger retires it, and the
            // shared fixture teardown (which disposes everything in that list) never
            // reaches a summon the ledger refused to retire.
        }

        // Attribution controls through the same ledger a phase settles with:
        // (1) an independent actor's summon of a subject's blueprint survives
        // settlement; (2) a unit the fixture's caster summoned but never
        // registered (a cast that produced its unit and then failed) is retired;
        // (3) a mod summon with no summoner record is recorded as ambiguous and
        // left in place. The control then retires its own units explicitly.
        private IEnumerable<int> S5AttributionControl(ExpandedSummoningCorrectionFixture fixture, UnitEntityData independent, string key,
            List<UnitEntityData> owned, JObject record, Vector3 at, Func<bool> admitted)
        {
            var control = new JObject(); record["attributionControl"] = control;
            var ledger = new S5SummonLedger(fixture.Caster);
            var foreign = new List<UnitEntityData>(); var attributable = new List<UnitEntityData>();
            UnitEntityData orphan = null;
            bool independentBrain = independent.IsBrainActive;
            try
            {
                var foreignCast = new JObject(); control["foreignCast"] = foreignCast;
                foreach (int step in S5Cast(fixture, independent, key, foreignCast, foreign, admitted)) yield return step;
                foreach (UnitEntityData unit in foreign) Sprint28SetBrainActivePreservingActions(unit, false);
                var ownCast = new JObject(); control["unregisteredOwnCast"] = ownCast;
                foreach (int step in S5Cast(fixture, fixture.Caster, key, ownCast, attributable, admitted)) yield return step;
                BlueprintUnit blueprint = attributable.Concat(foreign).Select(unit => unit.Blueprint).FirstOrDefault();
                if (blueprint != null)
                {
                    if (admitted != null && !admitted()) throw new InvalidOperationException("The admitted context was lost before the orphan control unit.");
                    orphan = Game.Instance.EntityCreator.SpawnUnit(blueprint, at, Quaternion.identity, fixture.Scene);
                }
                // The engine creates it on its own ticks; the queue is never advanced here.
                if (orphan != null) foreach (int step in R6Wait(3)) yield return step;
                control["orphanSummonerRecord"] = orphan == null ? null : (JToken)(S5Summoner(orphan) != null);
                JObject settled = ledger.Settle(fixture, owned, "attribution-control");
                control["settlement"] = settled;
                bool foreignKept = foreign.Count == 1 && !foreign[0].Destroyed &&
                    ((JArray)settled["preserved"]).Any(entry => (string)entry["id"] == foreign[0].UniqueId);
                bool attributedRetired = attributable.Count == 1 && attributable[0].Destroyed &&
                    ((JArray)settled["retired"]).Any(entry => (string)entry["id"] == attributable[0].UniqueId && (string)entry["ownership"] == "Attributable");
                bool orphanKept = orphan != null && !orphan.Destroyed && S5Summoner(orphan) == null &&
                    ((JArray)settled["ambiguous"]).Any(entry => (string)entry["id"] == orphan.UniqueId) && !ledger.Holds;
                control["foreignPreserved"] = foreignKept; control["attributableRetired"] = attributedRetired; control["ambiguousRecordedAndKept"] = orphanKept;
                bool castsClean = ((JArray)foreignCast["cleanupErrors"]).Count == 0 && ((JArray)ownCast["cleanupErrors"]).Count == 0;
                control["castsCleanedUp"] = castsClean;
                Sprint25Check("s5-summon-attribution-control", foreignKept && attributedRetired && orphanKept && castsClean,
                    new JObject { ["foreignPreserved"] = foreignKept, ["attributableRetired"] = attributedRetired, ["ambiguousRecordedAndKept"] = orphanKept,
                        ["settlement"] = settled },
                    "Through the phase's own settlement: another actor's summon of the same blueprint is preserved, the fixture caster's unregistered summon is retired as attributable, and a same-blueprint unit with no summoner record is recorded as ambiguous, fails the ledger and is left in place.");
            }
            finally
            {
                // The control's own units, known by identity (each cast fills its list
                // even when abandoned), are retired here.
                var cleanup = foreign.Concat(attributable).Concat(new[] { orphan }).ToList();
                // Nothing of another world is touched.
                var left = ledger.SameWorld ? cleanup.Where(unit => unit != null && !unit.Destroyed).ToArray() : new UnitEntityData[0];
                foreach (UnitEntityData unit in left) { unit.Commands.InterruptAll(command => true); if (unit.CombatState.IsInCombat) unit.CombatState.LeaveCombat(); }
                if (left.Length > 0) DisposeExpandedSummoningUnits(fixture.Created, left);
                if (ledger.SameWorld && !independent.Destroyed) Sprint28SetBrainActivePreservingActions(independent, independentBrain);
                control["controlUnitsLeft"] = cleanup.Count(unit => unit != null && !unit.Destroyed);
            }
        }
    }
}
