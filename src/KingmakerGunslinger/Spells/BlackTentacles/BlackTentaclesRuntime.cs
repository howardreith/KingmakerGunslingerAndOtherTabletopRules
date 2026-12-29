using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Development;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Summoning;
using TurnBased.Controllers;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>Connects the encounter pass to Kingmaker: native areas, buffs, rules and commands.</summary>
    internal static class BlackTentaclesRuntime
    {
        private sealed class EntityStore : ITentacleStore
        {
            private readonly FreeformData _data;
            internal EntityStore(FreeformData data) { _data = data; }
            public bool Has(string key) { return _data.HasValue(key); }
            public int Get(string key) { return _data[key]; }
            public void Set(string key, int value) { _data[key] = value; }
            public void Clear(string key) { _data.ClearValue(key); }
        }

        private static readonly FieldInfo CasterReference = typeof(MechanicsContext)
            .GetField("m_CasterReference", BindingFlags.Instance | BindingFlags.NonPublic);
        // Process-only: which area objects this session has already ticked. A field it has not seen but that has
        // already rolled was restored from a save or a stashed area.
        private static readonly ConditionalWeakTable<AreaEffectEntityData, object> Seen =
            new ConditionalWeakTable<AreaEffectEntityData, object>();
        // Areas whose view could not be built. They are not tried again on every tick.
        private static readonly ConditionalWeakTable<AreaEffectEntityData, object> Undrawn =
            new ConditionalWeakTable<AreaEffectEntityData, object>();
        private static readonly ConditionalWeakTable<AreaEffectEntityData, TentacleTerrainRefusals> TerrainRefusals =
            new ConditionalWeakTable<AreaEffectEntityData, TentacleTerrainRefusals>();
        private static bool s_faultReported;

        private static BlackTentaclesBlueprintSet s_blueprints;

        internal static BlackTentaclesBlueprintSet Blueprints
        {
            get { return s_blueprints; }
            set { s_blueprints = value; Fields.Forget(); BlackTentaclesControl.ForgetAbilities(); }
        }

        internal static void VerifyContract()
        {
            if (CasterReference == null || CasterReference.FieldType != typeof(UnitReference))
                throw new MissingFieldException(typeof(MechanicsContext).FullName, "m_CasterReference");
            BlackTentaclesControl.VerifyContract();
        }

        internal static bool IsField(AreaEffectEntityData area)
        {
            return area != null && Blueprints != null && ReferenceEquals(area.Blueprint, Blueprints.Area);
        }

        internal static TentacleField FieldOf(AreaEffectEntityData area)
        {
            return new TentacleField(area.UniqueId, new EntityStore(area.FreeformData));
        }

        /// <summary>Whether this creature may try to escape now. In combat the action cost alone decides.</summary>
        internal static bool MayStruggle(UnitEntityData unit)
        {
            return TentacleAttempts.May(new EntityStore(unit.FreeformData), Game.Instance.TimeController.GameTime.Ticks, unit.IsInCombat);
        }

        // The engine keeps every loaded area in one set: cast, restored, taken from a stash, ended and unloaded alike. An area never
        // changes its blueprint, so the fields among them stay the same until that set itself changes.
        private static readonly SetSelection<AreaEffectEntityData> Fields = new SetSelection<AreaEffectEntityData>(IsField);

        private static HashSet<AreaEffectEntityData> LoadedAreas()
        {
            return Blueprints == null || Game.Instance == null || Game.Instance.State == null ? null : Game.Instance.State.AreaEffects.All;
        }

        /// <summary>Every loaded field, in the engine's order. The array is shared: read it, never write to it.</summary>
        internal static AreaEffectEntityData[] ActiveAreas() { return Fields.Of(LoadedAreas()); }

        /// <summary>Whether the area has any field at all. Asked on every step of every creature.</summary>
        internal static bool AnyField() { return Fields.Any(LoadedAreas()); }

        /// <summary>The restraint on this creature and the field that owns it, or null.</summary>
        internal static Buff HoldOn(UnitEntityData unit, out AreaEffectEntityData area)
        {
            area = null;
            // Only a field that is still loaded can hold anyone, so without one there is no buff to look for.
            if (unit == null || Blueprints == null || unit.Descriptor == null || !AnyField()) return null;
            List<Fact> facts = unit.Buffs.RawFacts;
            for (int i = 0; i < facts.Count; i++)
            {
                if (!ReferenceEquals(facts[i].Blueprint, Blueprints.Held)) continue;
                var buff = (Buff)facts[i];
                if (string.IsNullOrEmpty(buff.SourceAreaEffectId)) continue;
                AreaEffectEntityData source = Game.Instance.State.AreaEffects[buff.SourceAreaEffectId];
                if (!IsField(source) || source.IsEnded || !FieldOf(source).Holds(unit.UniqueId)) continue;
                area = source;
                return buff;
            }
            return null;
        }

        /// <summary>The first such buff, in the engine's order, of the given area or of any. The engine's own list builds two objects for each walk.</summary>
        private static Buff Find(UnitEntityData unit, BlueprintBuff blueprint, string area)
        {
            List<Fact> facts = unit.Buffs.RawFacts;
            for (int i = 0; i < facts.Count; i++)
            {
                if (!ReferenceEquals(facts[i].Blueprint, blueprint)) continue;
                var buff = (Buff)facts[i];
                if (area == null || buff.SourceAreaEffectId == area) return buff;
            }
            return null;
        }

        internal static void Tick() { Run(ActiveAreas(), true); }

        /// <summary>The last moment at which a round held for a turn that has meanwhile been lost can still be resolved.</summary>
        internal static void BeforeTimeAdvances()
        {
            AreaEffectEntityData[] areas = ActiveAreas();
            foreach (AreaEffectEntityData area in areas)
            {
                if (!area.FreeformData.HasValue(TentacleField.WithheldKey)) continue;
                Run(areas, false);
                return;
            }
        }

        private static void Run(AreaEffectEntityData[] areas, bool ordinary)
        {
            if (areas.Length == 0) return;
            World world = null;
            try
            {
                world = World.Open(areas);
                if (ordinary) { world.OpenViews(); TentacleEncounter.Step(world); }
                else if (!TentacleEncounter.BeforeTimeAdvances(world)) return;
                world.ReconcileTerrain();
                world.ReconcileControl();
                world.ReconcileViews();
                if (ordinary) { world.ForgetOldAttempts(); world.StruggleAutomatically(); }
            }
            catch (Exception exception)
            {
                if (s_faultReported) return;
                s_faultReported = true;
                Report("encounter.failed",
                    "Black Tentacles could not resolve a moment of its field; the field stays until its time runs out.", exception);
            }
            finally { if (world != null) world.Close(); }
        }

        internal static void Report(string code, string message, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Failure("black-tentacles", code, message, exception);
        }

        // Who cast each field, kept for as long as the process runs. The engine forgets a creature that is removed for good.
        private static readonly ConditionalWeakTable<AreaEffectEntityData, UnitEntityData> Casters =
            new ConditionalWeakTable<AreaEffectEntityData, UnitEntityData>();

        /// <summary>
        /// The creature that cast the field, also after it has been removed from the game, or null when nothing names one. The
        /// area's context keeps the caster itself as its owner, and a save writes it out there in full when it exists nowhere else.
        /// </summary>
        private static UnitEntityData CasterOf(AreaEffectEntityData area)
        {
            UnitEntityData caster = area.Context.MaybeCaster, known;
            bool remembered = Casters.TryGetValue(area, out known);
            if (caster == null) return remembered ? known : null;
            if (remembered && ReferenceEquals(known, caster)) return caster;
            if (remembered) Casters.Remove(area);
            Casters.Add(area, caster);
            return caster;
        }

        /// <summary>
        /// The same creature, ready to be the initiator of a rule: the attack stays its own, and nobody takes its place. The engine
        /// prepares the creatures of an area after loading, but not one that was read back with its field only.
        /// </summary>
        internal static UnitEntityData Attacker(AreaEffectEntityData area)
        {
            UnitEntityData caster = CasterOf(area);
            if (caster != null && !caster.IsInState && caster.CombatState == null) caster.PostLoad();
            return caster;
        }

        /// <summary>
        /// Whether the tentacles can reach this creature where it stands: inside the circle by its body, on the same storey, with
        /// nothing solid in between. Flight affects the ground penalty only. Null while the engine is still building the creature.
        /// </summary>
        internal static bool? Reaches(AreaEffectEntityData area, UnitEntityData unit)
        {
            if (area.View == null || area.View.Shape == null) return null;
            if (!unit.IsInGame) return false;
            if (unit.View == null) return null;
            if (unit.Descriptor.State.IsDead) return false;
            if (!area.View.Shape.Contains(unit.Position, unit.View.Corpulence) ||
                UnitCommand.CommandTargetUntargetable(area, unit)) return false;
            UnityEngine.Vector3 centre = area.View.transform.position;
            return !BlackTentaclesGround.Blocked(centre, unit.Position) && BlackTentaclesGround.SameStorey(centre, unit.Position);
        }

        /// <summary>The number a held creature must reach to break free now, or 0.</summary>
        internal static int EscapeDefenseOf(UnitEntityData unit)
        {
            AreaEffectEntityData area;
            return HoldOn(unit, out area) == null ? 0 : BlackTentaclesRules.EscapeDefense(FieldOf(area).CasterLevel);
        }

        /// <summary>
        /// Creatures no grapple can hold: general maneuver immunity, an effect that makes grapples fail (Freedom of Movement),
        /// and protection from being held in place. The game's data does not make swarms and incorporeal creatures immune to
        /// grapples, though the rules do. They are known by the engine's own swarm and incorporeal damage rules.
        /// </summary>
        internal static bool CannotBeHeld(UnitEntityData unit)
        {
            return unit.Descriptor.State.HasCondition(UnitCondition.ImmuneToCombatManeuvers) ||
                Components<SwarmDamageResistance>(unit).Any() || Components<SwarmAoeVulnerability>(unit).Any() || Components<AddIncorporealDamageDivisor>(unit).Any() ||
                unit.Descriptor.State.HasConditionImmunity(UnitCondition.CantMove) ||
                Components<ManeuverImmunity>(unit).Any(value => value.Type == CombatManeuver.Grapple || value.Type == CombatManeuver.None);
        }

        /// <summary>Everything active on a creature. Its effects, its features (race, type, class) and its other facts are separate collections.</summary>
        private static IEnumerable<T> Components<T>(UnitEntityData unit) where T : class
        {
            return unit.Buffs.SelectFactComponents<T>().Concat(unit.Logic.SelectFactComponents<T>())
                .Concat(unit.Descriptor.Progression.Features.SelectFactComponents<T>());
        }

        // Set only while this spell asks for a creature's CMD; read by BlackTentaclesDefensePatch.
        internal static RuleCalculateCMD DefenseInProgress { get; private set; }

        internal static int Defense(AreaEffectEntityData area, UnitEntityData unit, bool held)
        {
            var rule = new RuleCalculateCMD(Attacker(area), unit, CombatManeuver.Grapple) { Reason = area.Context };
            if (held && unit.Descriptor.State.HasCondition(UnitCondition.Invisible))
                rule.AddBonus(BlackTentaclesRules.InvisibleDefenseBonus, null);
            DefenseInProgress = rule;
            try { return Rulebook.Trigger(rule).Result; }
            finally { DefenseInProgress = null; }
        }

        private static void Say(string message)
        {
            NativeCombatLog.Publish("black-tentacles", "combat-log", message, "resolved");
        }

        /// <summary>The paid attempt. The engine charges the command; this decides and rolls exactly one check.</summary>
        internal static TentacleStruggle Struggle(UnitEntityData victim, Ability grantedBy)
        {
            AreaEffectEntityData area;
            Buff hold = HoldOn(victim, out area);
            // A command given against an earlier hold carries that hold's ability, which no longer exists.
            if (hold == null || grantedBy == null || !victim.Descriptor.Abilities.Enumerable.Contains(grantedBy)) return null;
            TentacleField field = FieldOf(area);
            if (!MayStruggle(victim)) return null;
            TentacleAttempts.Record(new EntityStore(victim.FreeformData), Game.Instance.TimeController.GameTime.Ticks);
            int defense = BlackTentaclesRules.EscapeDefense(field.CasterLevel);
            var result = new TentacleStruggle { Defense = defense, Generation = field.HoldOf(victim.UniqueId) };
            if (CannotBeHeld(victim))
            {
                result.Automatic = result.Success = true;
                Say(victim.CharacterName + " slips free of the Black Tentacles.");
            }
            else
            {
                result.ManeuverBonus = Rulebook.Trigger(
                    new RuleCalculateCMB(victim, victim, CombatManeuver.Grapple) { Reason = hold }).Result;
                int mobilityFaces = ReadMobility(victim, defense, hold, out result.MobilityBonus);
                result.Method = BlackTentaclesRules.ChooseEscape(
                    BlackTentaclesRules.ManeuverFaces(result.ManeuverBonus, defense), mobilityFaces);
                if (result.Method == TentacleEscapeMethod.Mobility)
                {
                    RuleSkillCheck check = MobilityCheck(victim, defense, hold);
                    Rulebook.Trigger(check);
                    result.Natural = check.D20;
                    result.Total = check.RollResult;
                    result.Success = check.IsPassed;
                }
                else
                {
                    var check = new RuleBreakTentacleHold(victim) { Reason = hold };
                    Rulebook.Trigger(check);
                    result.Natural = check.Roll;
                    result.Total = result.Natural + result.ManeuverBonus;
                    result.Success = BlackTentaclesRules.ManeuverSucceeds(result.Natural, result.ManeuverBonus, defense);
                }
                Say(victim.CharacterName +
                    (result.Success ? " breaks free of the Black Tentacles (" : " fails to break free of the Black Tentacles (") +
                    (result.Method == TentacleEscapeMethod.Mobility ? "Mobility " : "grapple ") + result.Natural + " + " +
                    (result.Total - result.Natural) + " = " + result.Total + " against " + defense + ").");
            }
            if (result.Success)
            {
                World world = World.Open(new[] { area });
                try { TentacleEncounter.Release(world, field, victim.UniqueId, TentacleRelease.Escaped); }
                finally { world.Close(); }
            }
            return result;
        }

        private static RuleSkillCheck MobilityCheck(UnitEntityData victim, int defense, Buff hold)
        {
            RuleSkillCheck check = OutsiderEscapeArtist.BreakFreeCheck(victim, StatType.SkillMobility, defense);
            check.IgnoreDifficultyBonusToDC = true;
            check.Reason = hold;
            return check;
        }

        /// <summary>
        /// The Mobility check's real chance, without rolling it. Effects add to a skill check as it is announced, so a
        /// scratch check is announced, read and closed. It never reaches the step that rolls, logs or spends anything.
        /// </summary>
        private static int ReadMobility(UnitEntityData victim, int defense, Buff hold, out int bonus)
        {
            RuleSkillCheck scratch = MobilityCheck(victim, defense, hold);
            try
            {
                RulebookEventBus.OnEventAboutToTrigger(scratch);
                bonus = victim.Stats.SkillMobility.ModifiedValue + (int)scratch.Bonus;
                return BlackTentaclesRules.SkillFaces(bonus, scratch.SuccessBonus, scratch.Take10ForSuccess, scratch.EnsureSuccess, defense);
            }
            finally { scratch.OnDidTrigger(); } // removes any temporary modifier the announcement attached
        }

        /// <summary>Drops this creature's Break Free commands that have not acted: they cost nothing and roll nothing.</summary>
        internal static void CancelStruggles(UnitEntityData unit)
        {
            if (unit == null || unit.Commands == null || Blueprints == null) return;
            MountedEscape.Forget(unit);
            Func<UnitCommand, bool> stale = command =>
            {
                var use = command as UnitUseAbility;
                return use != null && !use.IsActed && !use.IsFinished && ReferenceEquals(use.Spell.Blueprint, Blueprints.BreakFree);
            };
            foreach (UnitCommand queued in unit.Commands.Queue.Where(stale).ToArray()) unit.Commands.Queue.Remove(queued);
            foreach (UnitCommand command in unit.Commands.Raw.Where(stale).ToArray()) command.Interrupt();
            if (stale(unit.Commands.PreviousCommand)) unit.Commands.PreviousCommand.Interrupt();
        }

        private sealed class World : ITentacleWorld
        {
            private readonly Dictionary<string, AreaEffectEntityData> _areas =
                new Dictionary<string, AreaEffectEntityData>(StringComparer.Ordinal);
            private readonly Dictionary<string, UnitEntityData> _units = new Dictionary<string, UnitEntityData>(StringComparer.Ordinal);
            // Side by side: a field and its area, a creature's name and the creature.
            private readonly List<TentacleField> _fields = new List<TentacleField>();
            private readonly List<AreaEffectEntityData> _fieldAreas = new List<AreaEffectEntityData>();
            private readonly List<string> _creatures = new List<string>();
            private readonly List<UnitEntityData> _bodies = new List<UnitEntityData>();
            private readonly List<UnitEntityData> _chosen = new List<UnitEntityData>(), _owners = new List<UnitEntityData>();

            // Every tick with a field reads the whole area anew, into the lists of an earlier tick. A rule can start another pass or a
            // release inside this one; that one opens its own world. Closing drops every creature and area, also after a failure.
            private static readonly Stack<World> Idle = new Stack<World>();

            private World() { }

            internal static World Open(AreaEffectEntityData[] areas)
            {
                World world = Idle.Count == 0 ? new World() : Idle.Pop();
                try { world.Read(areas); }
                catch { world.Close(); throw; }
                return world;
            }

            internal void Close()
            {
                _areas.Clear(); _units.Clear(); _fields.Clear(); _fieldAreas.Clear(); _creatures.Clear(); _bodies.Clear(); _chosen.Clear(); _owners.Clear();
                Idle.Push(this);
            }

            private void Read(AreaEffectEntityData[] areas)
            {
                foreach (AreaEffectEntityData area in areas)
                {
                    TentacleField field = FieldOf(area);
                    if (!field.Started) continue;
                    // Nobody left to make the attack, as no save of this game leaves it: the field lets go and ends, as the engine's own do.
                    if (CasterOf(area) == null && !area.IsEnded)
                    {
                        Report("encounter.no-caster", "A Black Tentacles field without any record of its caster has ended.", null);
                        area.ForceEnd();
                    }
                    _areas[area.UniqueId] = area;
                    _fields.Add(field);
                    _fieldAreas.Add(area);
                }
                // A party member who is taken out of play leaves the engine's list, and must still be let go.
                foreach (UnitEntityData unit in Game.Instance.State.Units) Add(unit);
                foreach (UnitEntityData unit in Game.Instance.Player.AllCrossSceneUnits) Add(unit);
            }

            private void Add(UnitEntityData unit)
            {
                if (unit == null || unit.Descriptor == null || string.IsNullOrEmpty(unit.UniqueId) || _units.ContainsKey(unit.UniqueId)) return;
                _units.Add(unit.UniqueId, unit);
                _creatures.Add(unit.UniqueId);
                _bodies.Add(unit);
            }

            public long Now { get { return Game.Instance.TimeController.GameTime.Ticks; } }
            public IReadOnlyList<TentacleField> Fields { get { return _fields; } }
            public IReadOnlyList<string> Creatures { get { return _creatures; } }

            public bool Ended(TentacleField field)
            {
                AreaEffectEntityData area = _areas[field.Id];
                return area.IsEnded || area.Destroyed || area.ShouldBeDestroyed;
            }

            public void End(TentacleField field) { _areas[field.Id].ForceEnd(); }

            public bool TakeRestored(TentacleField field)
            {
                AreaEffectEntityData area = _areas[field.Id];
                object seen;
                if (Seen.TryGetValue(area, out seen)) return false;
                Seen.Add(area, null);
                return field.Round >= 0;
            }

            public TentacleCasterTurn CasterTurn(TentacleField field, out long expectedTurn)
            {
                expectedTurn = long.MaxValue;
                if (!CombatController.IsInTurnBasedCombat()) return TentacleCasterTurn.NoInitiative;
                UnitEntityData caster = _areas[field.Id].Context.MaybeCaster;
                CombatController combat = Game.Instance.TurnBasedCombatController;
                if (caster == null || !caster.IsInCombat || caster.Descriptor.State.IsDead || !combat.SortedUnits.Contains(caster))
                    return TentacleCasterTurn.NoInitiative;
                // As CombatController.TickTime computes it: one float sum since the fight began, then whole milliseconds. The
                // cooldowns have already been reduced this tick, so the last prediction before a turn is that turn's game time.
                float elapsed = combat.TimeSinceStart, turnAt = elapsed + Math.Max(0f, caster.GetTimeToNextTurn());
                expectedTurn = Now - TimeSpan.FromSeconds(elapsed).Ticks + TimeSpan.FromSeconds(turnAt).Ticks;
                TurnController turn = combat.CurrentTurn;
                if (turn != null && ReferenceEquals(turn.Unit, caster) && turn.Status != TurnController.TurnStatus.Delayed)
                    return TentacleCasterTurn.Acting;
                // CombatController.ChooseNextUnit passes over these, so the clock would not stop for them.
                return combat.IsSurprised(caster) || !Game.Instance.Player.Group.IsEnemy(caster) && !caster.IsVisibleForPlayer
                    ? TentacleCasterTurn.NoInitiative : TentacleCasterTurn.Waiting;
            }

            public bool? Inside(TentacleField field, string id) { return Reaches(_areas[field.Id], _units[id]); }

            public int RollD20() { return RulebookEvent.Dice.D20; }

            public bool Check(TentacleField field, string id, int die, bool maintaining)
            {
                UnitEntityData unit = _units[id];
                if (CannotBeHeld(unit))
                {
                    Say(unit.CharacterName + " is immune to the Black Tentacles' grapple.");
                    return false;
                }
                int bonus = maintaining ? BlackTentaclesRules.MaintainBonus(field.CasterLevel)
                    : BlackTentaclesRules.CatchBonus(field.CasterLevel);
                int defense = Defense(_areas[field.Id], unit, maintaining);
                bool success = BlackTentaclesRules.ManeuverSucceeds(die, bonus, defense);
                string verb = success ? maintaining ? "tighten around " : "grab " : maintaining ? "lose hold of " : "miss ";
                Say("Black Tentacles " + verb + unit.CharacterName + " (" + die + " + " + bonus + " = " + (die + bonus) +
                    " against CMD " + defense + ").");
                return success;
            }

            public bool Restrained(TentacleField field, string id) { return Find(_units[id], Blueprints.Held, field.Id) != null; }

            private static IEnumerable<Buff> Holds(TentacleField field, UnitEntityData unit)
            {
                return unit.Buffs.Enumerable.Where(buff =>
                    ReferenceEquals(buff.Blueprint, Blueprints.Held) && buff.SourceAreaEffectId == field.Id);
            }

            public bool Grab(TentacleField field, string id, int generation)
            {
                UnitEntityData unit = _units[id];
                AreaEffectEntityData area = _areas[field.Id];
                BlackTentaclesControl.OfferAgain(unit, Blueprints.BreakFree, Blueprints.KeepStruggling);
                if (Attach(Blueprints.Held, unit, area) == null) return false;
                BlackTentaclesView view = BlackTentaclesView.For(area);
                if (view != null) view.Close(unit, false);
                return true;
            }

            public void Tighten(TentacleField field, string id)
            {
                BlackTentaclesView view = BlackTentaclesView.For(_areas[field.Id]);
                if (view != null) view.Squeeze(_units[id]);
            }

            public void Release(TentacleField field, string id, TentacleRelease reason)
            {
                UnitEntityData unit = _units[id];
                foreach (Buff buff in Holds(field, unit).ToArray()) buff.Remove();
                BlackTentaclesView view = BlackTentaclesView.For(_areas[field.Id]);
                if (view != null) view.Loosen(unit);
            }

            public void Damage(TentacleField field, string id)
            {
                AreaEffectEntityData area = _areas[field.Id];
                MechanicsContext context = area.Context;
                // Direct damage is the game's untyped magic: physical damage reduction and energy resistance do not apply.
                var damage = new DirectDamage(new DiceFormula(1, DiceType.D6), BlackTentaclesRules.DamageBonus)
                {
                    EmpowerBonus = context.HasMetamagic(Metamagic.Empower) ? 1.5f : 1f,
                    Maximized = context.HasMetamagic(Metamagic.Maximize)
                };
                context.TriggerRule(new RuleDealDamage(Attacker(area), _units[id], damage)
                {
                    Reason = context, SourceAbility = context.SourceAbility, SourceArea = area.Blueprint
                });
            }

            public bool Alive(string id)
            {
                UnitEntityData unit = _units[id];
                // The engine marks a death a moment after the damage, so a fatal total counts at once.
                return unit.IsInState && !unit.Descriptor.State.IsDead && unit.HPLeft > -unit.Stats.Constitution.ModifiedValue;
            }

            private static Buff Attach(BlueprintBuff blueprint, UnitEntityData unit, AreaEffectEntityData area)
            {
                Buff buff = unit.Descriptor.AddBuff(blueprint, area.Context, null);
                if (buff == null) return null;
                buff.SourceAreaEffectId = area.UniqueId;
                // A dispel ends the field, not its grip on one creature.
                buff.IsNotDispelable = true;
                // CloneFor names the bearer as caster when the original one is gone.
                CasterReference.SetValue(buff.Context, CasterReference.GetValue(area.Context));
                return buff;
            }

            internal void OpenViews()
            {
                for (int f = 0; f < _fields.Count; f++)
                {
                    TentacleField field = _fields[f];
                    AreaEffectEntityData area = _fieldAreas[f];
                    object failed;
                    if (Ended(field) || BlackTentaclesView.For(area) != null || Undrawn.TryGetValue(area, out failed)) continue;
                    try
                    {
                        BlackTentaclesView.Ensure(area, field.Round < 0, HeldBy(field, false));
                    }
                    catch (Exception exception)
                    {
                        Undrawn.Add(area, null);
                        Report("view.failed", "The tentacles could not be drawn; the spell's rules are unaffected.", exception);
                    }
                }
            }

            /// <summary>
            /// The picture follows the holds, whatever ended or began them: exactly the creatures held now look held. A release
            /// shows at once through its own call; this catches a hold that another effect removed and a creature that is gone.
            /// </summary>
            internal void ReconcileViews()
            {
                for (int f = 0; f < _fields.Count; f++)
                {
                    BlackTentaclesView view = BlackTentaclesView.For(_fieldAreas[f]);
                    if (view != null) view.Show(HeldBy(_fields[f], true));
                }
            }

            /// <summary>Whom the field holds, optionally only where the restraint is still there. Valid until the next question.</summary>
            private List<UnitEntityData> HeldBy(TentacleField field, bool restrained)
            {
                _chosen.Clear();
                foreach (UnitEntityData unit in _bodies)
                    if (field.Holds(unit.UniqueId) && (!restrained || Find(unit, Blueprints.Held, field.Id) != null)) _chosen.Add(unit);
                return _chosen;
            }

            /// <summary>Whoever still owns a field can see how long it lasts and dismiss it. One status serves all of a caster's fields.</summary>
            internal void ReconcileControl()
            {
                _owners.Clear();
                foreach (AreaEffectEntityData area in _fieldAreas) _owners.Add(area.IsEnded ? null : area.Context.MaybeCaster);
                foreach (UnitEntityData unit in _bodies)
                {
                    long end = 0;
                    for (int f = 0; f < _fields.Count; f++)
                        if (ReferenceEquals(_owners[f], unit) && unit.IsInState && !unit.Descriptor.State.IsDead && !Ended(_fields[f]) &&
                            _fields[f].Deadline > Now && BlackTentaclesControl.Owns(unit, _fieldAreas[f])) end = Math.Max(end, _fields[f].Deadline);
                    Buff shown = Find(unit, Blueprints.Control, null);
                    // A save can come from a game with or without Call of the Wild. Its "Dismiss Spell" replaces this spell's own command.
                    var shared = BlackTentaclesControl.SharedDismissal;
                    bool own = unit.Descriptor.Abilities.GetAbility(Blueprints.Dismiss) != null;
                    bool wanted = end != 0 && (shared == null || unit.Descriptor.Abilities.GetAbility(shared) == null);
                    if (own && !wanted) unit.Descriptor.RemoveFact(Blueprints.Dismiss);
                    if (end == 0) { if (shown != null) shown.Remove(); continue; }
                    if (shown == null || Math.Abs(shown.EndTime.Ticks - end) >= TimeSpan.TicksPerSecond || shared == null && !own)
                    {
                        if (shown != null) shown.Remove();
                        if (wanted) BlackTentaclesControl.OfferAgain(unit, Blueprints.Dismiss, null);
                        shown = unit.Descriptor.AddBuff(Blueprints.Control, unit, TimeSpan.FromTicks(end - Now));
                        if (shown != null) shown.IsNotDispelable = true;
                    }
                    // A blueprint can be installed without the corresponding feature on this caster.
                    // The control buff owns the fallback's lifetime even across save, dispel and death.
                    if (shared != null && shown != null && wanted && unit.Descriptor.Abilities.GetAbility(Blueprints.Dismiss) == null)
                    {
                        BlackTentaclesControl.OfferAgain(unit, Blueprints.Dismiss, null);
                        unit.Descriptor.AddFact(Blueprints.Dismiss);
                    }
                }
            }

            internal void ForgetOldAttempts()
            {
                foreach (UnitEntityData unit in _bodies)
                    if (unit.FreeformData.HasValue(TentacleAttempts.Known)) TentacleAttempts.Forget(new EntityStore(unit.FreeformData), Now);
            }

            internal void StruggleAutomatically()
            {
                if (Game.Instance.IsPaused) return;
                bool turns = CombatController.IsInTurnBasedCombat();
                if (turns && !MountedEscape.Installed) return;
                // Everyone is chosen before the first order is given.
                _chosen.Clear();
                foreach (UnitEntityData unit in _bodies)
                    foreach (TentacleField field in _fields)
                        if (!Ended(field) && field.Holds(unit.UniqueId)) { _chosen.Add(unit); break; }
                foreach (UnitEntityData unit in _chosen)
                    if (!MountedEscape.Handle(unit, turns) && !turns) BlackTentaclesControl.StruggleAutomatically(unit);
            }

            // Only the terrain buff carries Ground. Checking the spell itself would miss the immunity.
            // Neither this probe nor a failed application changes membership, CMD, or an existing hold.
            private static bool RejectsGroundBuff(UnitEntityData unit, AreaEffectEntityData area)
            {
                var terrain = new MechanicsContext(CasterOf(area), unit.Descriptor, Blueprints.Terrain, area.Context, new TargetWrapper(unit));
                return SummonDescriptorImmunity.IsImmune(unit, terrain);
            }

            /// <summary>One difficult-terrain contribution per field and resident, separate from every hold.</summary>
            internal void ReconcileTerrain()
            {
                for (int i = 0; i < _creatures.Count; i++)
                {
                    string id = _creatures[i];
                    UnitEntityData unit = _bodies[i];
                    bool any = Find(unit, Blueprints.Terrain, null) != null;
                    for (int f = 0; f < _fields.Count; f++)
                    {
                        TentacleField field = _fields[f];
                        Buff own = any ? Find(unit, Blueprints.Terrain, field.Id) : null;
                        // Active Wings of Air and Feather Step can begin or end without moving. Check even
                        // while this field owns a slow. Never drop membership or the hold for a terrain change.
                        bool needed = !Ended(field) && field.IsResident(id) &&
                            !unit.Descriptor.State.HasConditionImmunity(UnitCondition.DifficultTerrain);
                        AreaEffectEntityData area = _fieldAreas[f];
                        TentacleTerrainRefusals refused;
                        TerrainRefusals.TryGetValue(area, out refused);
                        if (!needed || own != null)
                        {
                            if (refused != null) refused.Forget(id);
                            if (!needed && own != null) own.Remove();
                            continue;
                        }
                        if (refused != null && refused.AlreadyRefused(id, field.Round)) continue;
                        if (RejectsGroundBuff(unit, area)) continue;
                        if (Attach(Blueprints.Terrain, unit, area) == null)
                            TerrainRefusals.GetOrCreateValue(area).Refused(id, field.Round);
                    }
                }
            }
        }
    }

    /// <summary>What one paid attempt did, for the combat log and the observers.</summary>
    internal sealed class TentacleStruggle
    {
        internal TentacleEscapeMethod Method;
        internal int ManeuverBonus, MobilityBonus, Defense, Natural, Total, Generation;
        internal bool Automatic, Success;
    }

    /// <summary>The victim's own maneuver roll, so effects on that creature's d20 rolls apply normally.</summary>
    internal sealed class RuleBreakTentacleHold : RulebookEvent
    {
        internal int Roll { get; private set; }
        internal RuleBreakTentacleHold(UnitEntityData victim) : base(victim) { }
        public override void OnTrigger(RulebookEventContext context) { Roll = Dice.D20; }
    }

    // Every native area has updated its position and membership before any field is resolved.
    [HarmonyPatch(typeof(AreaEffectsController), "Tick")]
    internal static class BlackTentaclesTickPatch
    {
        private static void Postfix()
        {
            if (BlackTentaclesRuntime.Blueprints != null) BlackTentaclesRuntime.Tick();
        }
    }

    // Everything that moves game time in a loaded area: the ordinary tick, real time and turn-based alike, and a skip.
    // The tick runs before the areas in every frame and not at all while the game is paused.
    [HarmonyPatch(typeof(TimeController), "Tick")]
    internal static class BlackTentaclesClockPatch
    {
        private static void Prefix() { if (BlackTentaclesRuntime.Blueprints != null) BlackTentaclesRuntime.BeforeTimeAdvances(); }
    }

    [HarmonyPatch(typeof(Game), "AdvanceGameTime")]
    internal static class BlackTentaclesSkipPatch
    {
        private static void Prefix() { if (BlackTentaclesRuntime.Blueprints != null) BlackTentaclesRuntime.BeforeTimeAdvances(); }
    }

    // The engine ends a spell area when its caster dies or disappears. This field keeps its own deadline.
    [HarmonyPatch(typeof(AreaEffectEntityData), "EndEffectIfNecessary")]
    internal static class BlackTentaclesLifetimePatch
    {
        private static bool Prefix(AreaEffectEntityData __instance) { return !BlackTentaclesRuntime.IsField(__instance); }
    }

    // The engine calls a target flat-footed when it has not noticed the rule's initiator. The tentacles are in plain
    // view wherever their caster stands, so only the creature's own state counts: helpless, stunned, denied Dexterity,
    // or still waiting for its first turn of a fight.
    [HarmonyPatch(typeof(RuleCheckTargetFlatFooted), "OnTrigger")]
    internal static class BlackTentaclesDefensePatch
    {
        private static void Prefix(RuleCheckTargetFlatFooted __instance)
        {
            RuleCalculateCMD rule = BlackTentaclesRuntime.DefenseInProgress;
            if (rule == null || !ReferenceEquals(rule.Target, __instance.Target) ||
                !ReferenceEquals(rule.Initiator, __instance.Initiator)) return;
            __instance.IgnoreVisibility = true;
            __instance.IgnoreConcealment = true;
            if (__instance.Target.IsInCombat && !__instance.Target.CombatState.CanActInCombat) __instance.ForceFlatFooted = true;
        }
    }
}
