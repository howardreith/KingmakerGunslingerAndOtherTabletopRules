using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Development;
using TurnBased.Controllers;

namespace KingmakerGunslinger.ElementalRaces
{
    public enum ElementalFiresightConcealmentKind
    {
        None = 0,
        Fire = 1,
        Smoke = 2,
        FogMistOrCloud = 3
    }

    /// <summary>
    /// Explicit semantic ownership marker for project-created concealment.
    /// Firesight never infers fire or smoke from a name, descriptor, visual,
    /// ability parent, or another mod's blueprint.
    /// </summary>
    [Serializable]
    public sealed class ElementalFiresightConcealmentSource :
        BlueprintComponent
    {
        public ElementalFiresightConcealmentKind Kind;
    }

    [Serializable]
    public sealed class ElementalBlazingAuraAbilityLogic :
        AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        public BlueprintRace Ifrit;
        public BlueprintBuff ScorchingWeaponsMarker;
        public BlueprintBuff Aura;

        public bool IsAvailableFor(AbilityData ability)
        {
            UnitEntityData caster = ability == null || ability.Caster == null
                ? null : ability.Caster.Unit;
            return IsExactIfrit(caster) && ScorchingWeaponsMarker != null &&
                Aura != null && LiveFacts.Has(caster.Descriptor.Buffs, ScorchingWeaponsMarker) &&
                !LiveFacts.Has(caster.Descriptor.Buffs, Aura) &&
                IsOwnersTurn(caster);
        }

        public string GetReason()
        {
            return "Use Blazing Aura on your turn while Scorching Weapons is active.";
        }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(
            AbilityExecutionContext context, TargetWrapper target)
        {
            if (context == null || context.Caster == null ||
                !IsAvailableFor(context.Ability))
                throw new InvalidOperationException(
                    "Blazing Aura prerequisites changed before execution.");

            Buff applied = context.Caster.Descriptor.Buffs.AddBuff(Aura,
                context, TimeSpan.FromSeconds(6d));
            if (applied == null || !ReferenceEquals(
                    context.Caster.Descriptor.Buffs.GetBuff(Aura), applied))
            {
                if (applied != null)
                    context.Caster.Descriptor.Buffs.RemoveFact(applied);
                throw new InvalidOperationException(
                    "Kingmaker rejected the Blazing Aura round marker.");
            }
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }

        private bool IsExactIfrit(UnitEntityData caster)
        {
            return caster != null && caster.Descriptor != null &&
                caster.Descriptor.Progression != null && Ifrit != null &&
                ReferenceEquals(caster.Descriptor.Progression.Race, Ifrit);
        }

        internal static bool IsOwnersTurn(UnitEntityData caster)
        {
            if (caster == null) return false;
            if (!CombatController.IsInTurnBasedCombat()) return true;
            CombatController controller = Game.Instance == null ? null :
                Game.Instance.TurnBasedCombatController;
            return controller != null && controller.CurrentTurn != null &&
                ReferenceEquals(controller.CurrentTurn.Unit, caster);
        }
    }

    internal static class ElementalBlazingAuraRuntime
    {
        private static readonly ConditionalWeakTable<object, object>
            ClaimedTurns = new ConditionalWeakTable<object, object>();
        private static readonly object ClaimMarker = new object();

        internal static void HandleTurnStarted(TurnController turn)
        {
            if (turn != null)
                HandleCreatureTurnStarted(turn.Unit, turn);
        }

        // The object identity is the exact TurnController in production. The
        // separate parameter keeps save-free guarded tests off combat-global
        // controller state while exercising this same damage and dedupe path.
        internal static RuleDealDamage[] HandleCreatureTurnStarted(
            UnitEntityData creature, object turnIdentity)
        {
            if (turnIdentity == null || !TryClaim(turnIdentity) ||
                !IsLiveCreature(creature) || Game.Instance == null ||
                Game.Instance.State == null ||
                Game.Instance.State.Units == null) return Array.Empty<RuleDealDamage>();
            ElementalFeatBlueprintSet blueprints =
                BlueprintBootstrap.ElementalFeats;
            if (blueprints == null) return Array.Empty<RuleDealDamage>();
            BlueprintBuff aura = blueprints.RequireSymbol<BlueprintBuff>(
                ElementalRaceIdentityCatalog.BlazingAuraBuff);

            // Damage can add or remove units, so the owners are listed before any of it. Most turns find none.
            List<UnitEntityData> owners = null;
            foreach (UnitEntityData unit in Game.Instance.State.Units.All)
            {
                if (ReferenceEquals(unit, creature) || !IsLiveCreature(unit) ||
                    !LiveFacts.Has(unit.Descriptor.Buffs, aura)) continue;
                if (owners == null) owners = new List<UnitEntityData>();
                owners.Add(unit);
            }
            if (owners == null) return Array.Empty<RuleDealDamage>();
            var applied = new List<RuleDealDamage>();
            foreach (UnitEntityData owner in owners)
            {
                // Asked again here: an earlier owner's damage may have ended this aura or moved someone.
                if (!LiveFacts.Has(owner.Descriptor.Buffs, aura) ||
                    !ElementalFeatPolicy.BlazingAuraIsAdjacent(
                        owner.DistanceTo(creature), owner.Corpulence,
                        creature.Corpulence)) continue;

                var packet = new EnergyDamage(
                    new DiceFormula(1, DiceType.D6), DamageEnergyType.Fire);
                var damage = new RuleDealDamage(owner, creature,
                    new DamageBundle(packet))
                {
                    DisablePrecisionDamage = true
                };
                Rulebook.Trigger(damage);
                applied.Add(damage);
            }
            return applied.ToArray();
        }

        private static bool IsLiveCreature(UnitEntityData unit)
        {
            return unit != null && unit.Descriptor != null &&
                unit.Descriptor.State != null && unit.IsInGame &&
                !unit.Destroyed && !unit.IsDetached && unit.IsTurnedOn &&
                unit.Descriptor.State.IsConscious &&
                !unit.Descriptor.State.IsDead;
        }

        private static bool TryClaim(object turnIdentity)
        {
            lock (ClaimedTurns)
            {
                object ignored;
                if (ClaimedTurns.TryGetValue(turnIdentity, out ignored))
                    return false;
                ClaimedTurns.Add(turnIdentity, ClaimMarker);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(TurnController), "Prepare", new Type[0])]
    internal static class ElementalBlazingAuraTurnPreparePatch
    {
        private static void Postfix(TurnController __instance)
        {
            try { ElementalBlazingAuraRuntime.HandleTurnStarted(__instance); }
            catch (Exception)
            {
                // Fail closed: a turn-start observer must not interrupt combat.
            }
        }
    }

    /// <summary>Reads what conceals one target, for Firesight and Cloud Gazer. Nothing is kept between checks.</summary>
    internal static class ElementalConcealmentSources
    {
        private static readonly Type NativeInvisibilityComponent =
            typeof(Kingmaker.Designers.Mechanics.Buffs.BuffInvisibility);
        private const string NativeDarknessStatusBuff =
            "64737e33d1d185b4194798e9abee76ca";

        internal static bool CanSee(UnitEntityData attacker)
        {
            if (attacker.Descriptor == null || attacker.Descriptor.State == null ||
                attacker.Descriptor.State.HasCondition(UnitCondition.Blindness)) return false;
            if (attacker.Descriptor.Buffs == null) return true;
            var facts = attacker.Descriptor.Buffs.RawFacts;
            for (int index = 0; index < facts.Count; index++)
            {
                var buff = facts[index] as Buff;
                if (buff != null && buff.Active && buff.Blueprint != null &&
                    string.Equals(buff.Blueprint.AssetGuid, NativeDarknessStatusBuff,
                        StringComparison.Ordinal)) return false;
            }
            return true;
        }

        /// <summary>One pass over the target's active buffs, which ends at the first one that settles the answer.</summary>
        internal static ElementalConcealmentTally Read(UnitEntityData target, Concealment concealment,
            Func<string, bool> isNativeSource, Func<ElementalFiresightConcealmentKind, bool> isProjectSource)
        {
            var tally = new ElementalConcealmentTally();
            if (target.Descriptor == null || target.Descriptor.Buffs == null) return tally;
            var facts = target.Descriptor.Buffs.RawFacts;
            for (int index = 0; index < facts.Count; index++)
            {
                var buff = facts[index] as Buff;
                if (buff == null || !buff.Active || buff.Blueprint == null ||
                    buff.Blueprint.ComponentsArray == null) continue;
                bool invisible = false, conceals = false, matches = false;
                int markers = 0;
                var kind = ElementalFiresightConcealmentKind.None;
                foreach (BlueprintComponent component in buff.Blueprint.ComponentsArray)
                {
                    if (component == null) continue;
                    if (component.GetType() == NativeInvisibilityComponent) invisible = true;
                    var source = component as AddConcealment;
                    if (source != null)
                    {
                        conceals = true;
                        matches = matches || source.Concealment == concealment;
                    }
                    var marker = component as ElementalFiresightConcealmentSource;
                    if (marker == null) continue;
                    markers++;
                    kind = marker.Kind;
                }
                // Two markers on one buff are ambiguous, so they prove nothing.
                bool qualifies = conceals && matches && markers < 2 &&
                    (isNativeSource(buff.Blueprint.AssetGuid) || markers == 1 && isProjectSource(kind));
                if (tally.Add(invisible, conceals, qualifies)) break;
            }
            return tally;
        }
    }

    internal static class ElementalFiresightRuntime
    {
        private static readonly Func<string, bool> IsNativeSource =
            ElementalFeatPolicy.IsExactNativeFiresightConcealmentGuid;
        private static readonly Func<ElementalFiresightConcealmentKind, bool> IsProjectSource = kind =>
            kind == ElementalFiresightConcealmentKind.Fire ||
            kind == ElementalFiresightConcealmentKind.Smoke;

        internal static bool ShouldBypass(RuleConcealmentCheck check,
            bool nativeResult)
        {
            // A check that already passed can gain nothing. Every creature but a feat owner leaves before any buff is read.
            if (nativeResult) return false;
            RulebookEventContext context = Rulebook.CurrentContext;
            RuleAttackRoll attack = context == null ? null :
                context.LastEvent<RuleAttackRoll>();
            bool exact = attack != null && check != null &&
                ReferenceEquals(attack.ConcealmentCheck, check) &&
                attack.Initiator != null && attack.Target != null;
            if (!exact) return false;

            ElementalFeatBlueprintSet blueprints =
                BlueprintBootstrap.ElementalFeats;
            BlueprintFeature firesight = blueprints == null ? null :
                blueprints.RequireFeature(ElementalFeatId.Firesight);
            UnitEntityData attacker = attack.Initiator;
            if (firesight == null || attacker.Descriptor == null ||
                !attacker.Descriptor.HasFact(firesight) ||
                !ElementalConcealmentSources.CanSee(attacker)) return false;
            ElementalConcealmentTally sources = ElementalConcealmentSources.Read(attack.Target,
                check.Concealment, IsNativeSource, IsProjectSource);
            return ElementalFeatPolicy.FiresightCanBypass(true, exact, true, true,
                sources.Invisible, sources.Qualifying, sources.Unrelated);
        }
    }

    [HarmonyPatch(typeof(RuleConcealmentCheck), "get_Success")]
    internal static class ElementalFiresightConcealmentPatch
    {
        private static void Postfix(RuleConcealmentCheck __instance,
            ref bool __result)
        {
            try
            {
                if (ElementalFiresightRuntime.ShouldBypass(__instance,
                        __result))
                    __result = true;
            }
            catch (Exception)
            {
                // Fail closed to the exact native concealment result.
            }
        }
    }
}
