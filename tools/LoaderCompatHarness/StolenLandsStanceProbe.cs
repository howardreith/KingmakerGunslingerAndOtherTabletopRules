using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R1: a Barbarian 8 / Stalwart Defender 2 who meets every requirement, entering and leaving Defensive Stance and Rage with
    /// the game's own abilities, in both orders, with and without the defensive power. What gives the two immunities, and which
    /// buff object it is, is read as each ability starts or ends, a round later and at the end. Nothing is added by hand.
    /// </summary>
    internal sealed partial class StolenLandsDazeProbe
    {
        private const string BarbarianClass = "f7d7eb166b3dd594fb330d085df41853", DefenderClass = "d5917881586ff1d4d96d5b7cebda9464", RagePowers = "28710502f46848d48b3f0d6132817c4e",
            DefensivePowers = "2cd91c501bda80b47ac2df0d51b02973", RageAbility = "df6a2cce8e3a9bd4592fb1968b83f730", StanceAbility = "be68c660b41bc9247bcab727b10d2cd1",
            Tired = "e6f2fc5d73d88064583cb828801212f4", UrbanBarbarian = "28f179bf6d325fecec769cebc560abbd";

        private readonly ConditionalWeakTable<object, string> names = new ConditionalWeakTable<object, string>();
        private int named;

        private IEnumerator<object> StanceScript()
        {
            Record["facts"] = facts;
            List<UnitEntityData> foes = Targets(1, 4, true, out Func<bool> ready);
            yield return Until("the target", ready, 30);
            foreach (bool urban in HasProduct ? new[] { false, true } : new[] { false })
                foreach (bool power in new[] { true, false })
                {
                    string kind = (urban ? "te." : string.Empty) + "fortitude." + (power ? "bothPowers." : "ragePowerOnly.");
                    UnitEntityData unit = Defender(urban, power, kind);
                    yield return Until("the defender", () => unit.IsInState && unit.View != null, 30);
                    unit.IsBrainActive = false;
                    yield return GameSeconds(1);
                    Fact(kind + "powersOnly", Immune(unit));
                    foreach (bool rageFirst in new[] { false, true })
                        foreach (bool rageLeaves in new[] { false, true })
                        {
                            string name = kind + (rageFirst ? "rageThenStance." : "stanceThenRage.") + (rageLeaves ? "rageEndsFirst." : "stanceEndsFirst.");
                            ActivatableAbility rage = Mode(unit, RageAbility), stance = Mode(unit, StanceAbility);
                            Refresh(unit);
                            Engage(unit, foes[0]);
                            ActivatableAbility first = rageFirst ? rage : stance, second = rageFirst ? stance : rage;
                            first.IsOn = true;
                            yield return Until(name + "the first ability to start", () => first.IsRunning, 15);
                            Fact(name + "1.firstStarts", Immune(unit) + Running(rage, stance));
                            second.IsOn = true;
                            yield return Until(name + "the second ability to start", () => second.IsRunning, 15);
                            Fact(name + "2.secondStarts", Immune(unit) + Running(rage, stance));
                            yield return GameSeconds(1);
                            ActivatableAbility leaving = rageLeaves ? rage : stance, staying = rageLeaves ? stance : rage;
                            string leavingBuff = leaving.Blueprint.Buff.AssetGuid;
                            leaving.IsOn = false;
                            yield return Until(name + "the first ability to end", () => !leaving.IsRunning && !Raging(unit, leavingBuff, urban), 20);
                            Fact(name + "3.oneEnds", Immune(unit) + Running(rage, stance));
                            yield return GameSeconds(6.5);
                            Fact(name + "4.aRoundLater", Immune(unit) + Running(rage, stance));
                            staying.IsOn = false;
                            string stayingBuff = staying.Blueprint.Buff.AssetGuid;
                            yield return Until(name + "the second ability to end", () => !staying.IsRunning && !Raging(unit, stayingBuff, urban), 20);
                            Fact(name + "5.bothEnded", Immune(unit) + Running(rage, stance));
                            if (!power) Expect(!Protected(unit), new JObject { ["as"] = "stance", ["pair"] = name }, "an immunity outlives both abilities");
                        }
                    if (power && !urban)
                    {
                        // Increased Damage Reduction, in the damage and on the sheet.
                        unit.Descriptor.AddFact(Find<BlueprintUnitFact>(IncreasedReduction));
                        foreach (bool on in Provided ? new[] { true, false } : new[] { true })
                        {
                            Option("FixStalwartDefenderIncreasedDR", on);
                            string name = (on ? string.Empty : "off.") + "reduction.";
                            Refresh(unit);
                            Engage(unit, foes[0]);
                            ActivatableAbility stance = Mode(unit, StanceAbility);
                            Fact(name + "noStance", Reduced(unit, foes[0]));
                            stance.IsOn = true;
                            yield return Until("the stance for the reduction", () => stance.IsRunning, 15);
                            Fact(name + "stance", Reduced(unit, foes[0]));
                            stance.IsOn = false;
                            yield return Until("the end of the stance for the reduction", () => !stance.IsRunning && On(unit, stance.Blueprint.Buff) == null, 20);
                            Fact(name + "stanceEnded", Reduced(unit, foes[0]));
                        }
                        Option("FixStalwartDefenderIncreasedDR", true);
                    }
                    spawned.Remove(unit);
                    Remove(unit);
                }
        }

        private UnitEntityData Defender(bool urban, bool power, string kind)
        {
            UnitEntityData unit = Fresh(new Vector3(-2f, 0f, -2f));
            unit.Descriptor.Stats.Constitution.BaseValue = 16;
            unit.Descriptor.Stats.Strength.BaseValue = 16;
            foreach (string feat in new[] { "97e216dbb46ae3c4faef90cf6bbe6fd5", "d09b20029e9abfe4480b356c92095623", "54ee847996c25cd4ba8773d7b8555174" }) unit.Descriptor.AddFact(Find<BlueprintUnitFact>(feat));
            LevelAs(unit, Find<BlueprintCharacterClass>(BarbarianClass), 1, 8, urban ? UrbanBarbarian : null, null);
            var defender = Find<BlueprintCharacterClass>(DefenderClass);
            Fact(kind + "legal.class", string.Join(", ", defender.ComponentsArray.OfType<Prerequisite>().Select(one => one.GetType().Name + " " + one.Check(null, unit.Descriptor, null)).ToArray()));
            LevelAs(unit, defender, 1, 2, null, null);
            var ragePower = Find<BlueprintFeature>(RageFortitude);
            var stancePower = Find<BlueprintFeature>(StanceFortitude);
            Fact(kind + "legal.powers", "rage power offered " + Find<BlueprintFeatureSelection>(RagePowers).AllFeatures.Contains(ragePower) + ", met " + ragePower.ComponentsArray.OfType<Prerequisite>().All(one => one.Check(null, unit.Descriptor, null)) +
                "; defensive power offered " + Find<BlueprintFeatureSelection>(DefensivePowers).AllFeatures.Contains(stancePower) + ", met " + stancePower.ComponentsArray.OfType<Prerequisite>().All(one => one.Check(null, unit.Descriptor, null)));
            Fact(kind + "legal.levels", string.Join(", ", unit.Descriptor.Progression.Classes.Select(one => one.CharacterClass.name + " " + one.Level).ToArray()));
            unit.Descriptor.AddFact(ragePower);
            if (power) unit.Descriptor.AddFact(stancePower);
            return unit;
        }

        /// <summary>A living creature of the game's own player blueprint, without class or race yet.</summary>
        private UnitEntityData Fresh(Vector3 offset)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter, main.Position + offset, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            spawned.Add(unit);
            unit.Descriptor.State.Immortality.Retain();
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            unit.IsBrainActive = false;
            return unit;
        }

        private static void LevelAs(UnitEntityData unit, BlueprintCharacterClass characterClass, int from, int to, string archetype, BlueprintRace race)
        {
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            for (int level = from; level <= to; level++)
            {
                bool start = unit.Descriptor.Progression.CharacterLevel == 0;
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, start ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (start && race != null && !controller.SelectRace(race)) throw new InvalidOperationException("the level-up controller refused " + race.name);
                    if (!controller.SelectClass(characterClass, false)) throw new InvalidOperationException("the level-up controller refused " + characterClass.name);
                    if (archetype != null && level == 1)
                    {
                        BlueprintArchetype wanted = characterClass.Archetypes.Single(one => one.AssetGuid == archetype || one.name == archetype);
                        if (!controller.AddArchetype(wanted)) throw new InvalidOperationException("the level-up controller refused " + wanted.name);
                    }
                    controller.ApplyClassMechanics();
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally { controller.Cancel(); }
            }
        }

        private static ActivatableAbility Mode(UnitEntityData unit, string guid)
        {
            ActivatableAbility mode = unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(one => one.Blueprint.AssetGuid == guid);
            if (mode == null) throw new InvalidOperationException("the class did not give " + guid);
            return mode;
        }

        private static void Refresh(UnitEntityData unit)
        {
            foreach (Buff buff in unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => buff.Blueprint.AssetGuid == Tired).ToArray()) buff.Remove();
            foreach (ActivatableAbility mode in unit.Descriptor.ActivatableAbilities.Enumerable)
                foreach (ActivatableAbilityResourceLogic cost in mode.Blueprint.ComponentsArray.OfType<ActivatableAbilityResourceLogic>().Where(cost => cost.RequiredResource != null))
                {
                    if (!unit.Descriptor.Resources.ContainsResource(cost.RequiredResource)) unit.Descriptor.Resources.Add(cost.RequiredResource, true);
                    unit.Descriptor.Resources.Restore(cost.RequiredResource, 50);
                }
            unit.CombatState.Cooldown.StandardAction = unit.CombatState.Cooldown.MoveAction = unit.CombatState.Cooldown.SwiftAction = 0f;
        }

        private static void Engage(UnitEntityData unit, UnitEntityData foe)
        {
            foreach (UnitEntityData one in new[] { unit, foe })
            {
                UnitEntityData other = one == unit ? foe : unit;
                if (!one.Memory.Contains(other)) one.Memory.Add(other);
                one.CombatState.JoinCombat();
            }
        }

        private static bool Raging(UnitEntityData unit, string guid, bool urban)
        {
            return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(buff => buff.Blueprint.AssetGuid == guid || urban && guid == Rage && buff.Blueprint.AssetGuid == ControlledRage);
        }

        private static string Running(ActivatableAbility rage, ActivatableAbility stance) => "; rage " + (rage.IsRunning ? "on" : "off") + ", stance " + (stance.IsRunning ? "on" : "off");

        private static bool Protected(UnitEntityData unit) => unit.Descriptor.State.HasConditionImmunity(UnitCondition.Sickened) || unit.Descriptor.State.HasConditionImmunity(UnitCondition.Nauseated);

        /// <summary>Both immunities and every fact that gives one, a buff with its own number and what it came from.</summary>
        private string Immune(UnitEntityData unit)
        {
            IEnumerable<string> sources = unit.Descriptor.Progression.Features.Enumerable.Cast<Fact>().Concat(unit.Descriptor.Buffs.RawFacts)
                .Where(fact => fact.Blueprint.ComponentsArray.OfType<AddConditionImmunity>().Any(one => one.Condition == UnitCondition.Sickened || one.Condition == UnitCondition.Nauseated))
                .Select(fact =>
                {
                    var buff = fact as Buff;
                    return fact.Blueprint.name + (buff == null ? string.Empty : " no. " + Named(buff) + " from " + (buff.Context?.ParentContext?.AssociatedBlueprint?.name ?? buff.Context?.AssociatedBlueprint?.name ?? "nothing"));
                });
            return "sickened " + unit.Descriptor.State.HasConditionImmunity(UnitCondition.Sickened) + ", nauseated " + unit.Descriptor.State.HasConditionImmunity(UnitCondition.Nauseated) +
                "; given by " + (sources.Any() ? string.Join(" + ", sources.ToArray()) : "nothing");
        }

        private string Named(object one) => names.GetValue(one, key => (++named).ToString());
    }
}
