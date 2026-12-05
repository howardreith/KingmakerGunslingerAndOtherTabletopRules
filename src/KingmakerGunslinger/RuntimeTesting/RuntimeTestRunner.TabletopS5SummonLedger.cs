using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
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
            private readonly BlueprintArea _area;
            internal readonly JArray Settlements = new JArray();
            internal int RetiredSurvivors { get; private set; }
            internal int Ambiguous { get; private set; }
            internal int Preserved { get; private set; }
            internal int Retired { get; private set; }

            internal S5SummonLedger(UnitEntityData caster)
            {
                _caster = caster;
                _area = Game.Instance.CurrentlyLoadedArea;
                // Units already queued for creation before the phase belong to the intake.
                Game.Instance.EntityCreator.Tick();
                _intake = new HashSet<UnitEntityData>(Game.Instance.State.Units);
            }

            internal bool Holds { get { return TabletopS5SummonOwnershipPolicy.RestorationHolds(RetiredSurvivors, Ambiguous); } }

            internal TabletopS5SummonOwnership Classify(UnitEntityData unit, ICollection<UnitEntityData> owned)
            {
                UnitEntityData summoner = S5Summoner(unit);
                return TabletopS5SummonOwnershipPolicy.Classify(_intake.Contains(unit), owned.Contains(unit),
                    unit.Blueprint == null ? null : unit.Blueprint.name, summoner != null, ReferenceEquals(summoner, _caster));
            }

            internal JObject Settle(ExpandedSummoningCorrectionFixture fixture, ICollection<UnitEntityData> owned, string stage)
            {
                // Settlement refuses in any other area: the fixture's units are not
                // there, and nothing of that world is touched.
                if (!ReferenceEquals(Game.Instance.CurrentlyLoadedArea, _area))
                    throw new InvalidOperationException("The loaded area changed during the phase; the summon ledger does not settle in another area.");
                // Units still in the native creation queue are counted too.
                Game.Instance.EntityCreator.Tick();
                var retire = new List<UnitEntityData>();
                var row = new JObject { ["stage"] = stage };
                var retired = new JArray(); var preserved = new JArray(); var ambiguous = new JArray();
                foreach (UnitEntityData unit in Game.Instance.State.Units.ToArray())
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

        // Every command a phase issues is preceded by this: lost admission refuses
        // before anything is issued.
        private static void S5Admit(Func<bool> admitted, string what)
        {
            if (admitted != null && !admitted()) throw new InvalidOperationException("The admitted context was lost before " + what + "; no command is issued.");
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
            Game.Instance.EntityCreator.Tick();
            var before = new HashSet<UnitEntityData>(Game.Instance.State.Units);
            Ability existing = caster.Descriptor.Abilities.GetAbility(ability);
            Ability granted = existing == null ? caster.Descriptor.AddFact(ability) as Ability : null;
            Ability used = existing ?? granted;
            AbilityParams prior = used == null ? null : used.OverrideParams;
            row["caster"] = caster.UniqueId; row["ability"] = ability.name; row["borrowed"] = existing != null; row["granted"] = granted != null;
            UnitUseAbility command = null;
            try
            {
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
                if (command != null)
                {
                    AbilityExecutionProcess process = command.ExecutionProcess;
                    bool unfinished = !command.IsFinished || (process != null && !process.IsEnded);
                    row["stoppedUnfinished"] = unfinished;
                    if (process != null && !process.IsEnded) process.Detach();
                    if (!command.IsFinished) { UnitUseAbility mine = command; caster.Commands.InterruptAll(value => ReferenceEquals(value, mine)); }
                    caster.Commands.RemoveFinishedAndUpdateQueue();
                    row["commandResult"] = command.Result.ToString(); row["commandFinished"] = command.IsFinished;
                }
                if (used != null) used.OverrideParams = prior;
                if (granted != null && ReferenceEquals(caster.Descriptor.Abilities.GetAbility(ability), granted)) caster.Descriptor.Abilities.RemoveFact(granted);
                Game.Instance.EntityCreator.Tick();
                var fresh = Game.Instance.State.Units.Where(value => value != null && !before.Contains(value) && ReferenceEquals(value.Blueprint, expected)).ToList();
                var mineUnits = fresh.Where(value => ReferenceEquals(S5Summoner(value), caster)).ToList();
                into.AddRange(mineUnits);
                row["spawned"] = new JArray(mineUnits.Select(unit => unit.UniqueId));
                row["otherNewSameBlueprint"] = new JArray(fresh.Except(mineUnits).Select(unit => S5UnitEntry(unit, TabletopS5SummonOwnership.Unrelated)));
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
                (bool?)row["stoppedUnfinished"] != true;
            if (!success || produced.Count != 1)
                throw new InvalidOperationException("The published summon did not complete with one creature of the fixture's caster: " + key +
                    " result=" + row["commandResult"] + " produced=" + produced.Count);
            fixture.Created.Add(produced[0]);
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
                    Game.Instance.EntityCreator.Tick();
                }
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
                Sprint25Check("s5-summon-attribution-control", foreignKept && attributedRetired && orphanKept,
                    new JObject { ["foreignPreserved"] = foreignKept, ["attributableRetired"] = attributedRetired, ["ambiguousRecordedAndKept"] = orphanKept,
                        ["settlement"] = settled },
                    "Through the phase's own settlement: another actor's summon of the same blueprint is preserved, the fixture caster's unregistered summon is retired as attributable, and a same-blueprint unit with no summoner record is recorded as ambiguous, fails the ledger and is left in place.");
            }
            finally
            {
                // The control's own units, known by identity (each cast fills its list
                // even when abandoned), are retired here.
                var cleanup = foreign.Concat(attributable).Concat(new[] { orphan }).ToList();
                var left = cleanup.Where(unit => unit != null && !unit.Destroyed).ToArray();
                foreach (UnitEntityData unit in left) { unit.Commands.InterruptAll(command => true); if (unit.CombatState.IsInCombat) unit.CombatState.LeaveCombat(); }
                if (left.Length > 0) DisposeExpandedSummoningUnits(fixture.Created, left);
                if (!independent.Destroyed) Sprint28SetBrainActivePreservingActions(independent, independentBrain);
                control["controlUnitsLeft"] = cleanup.Count(unit => unit != null && !unit.Destroyed);
            }
        }
    }
}
