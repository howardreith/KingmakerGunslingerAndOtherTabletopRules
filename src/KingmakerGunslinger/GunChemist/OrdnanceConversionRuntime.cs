using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerGunslinger.Blueprints;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Kingmaker adapter for the converted bomb discoveries: the alchemical packet of a converted infusion and its direct
    /// or splash riders, using the exact native rider buffs. Saves and buffs run under a context classified by the native
    /// bomb ability (its descriptors, so immunities match the thrown bomb), carrying the infusion's DC and the creator's
    /// Alchemist level; the damage itself is a plain packet, so bomb-only bonuses never apply to ordnance.
    /// </summary>
    internal static class OrdnanceConversionRuntime
    {
        private static readonly FieldInfo ParamsField = typeof(MechanicsContext).GetField("m_Params",
            BindingFlags.Instance | BindingFlags.NonPublic);

        private static Natives _natives;

        private sealed class Natives
        {
            internal readonly Dictionary<int, BlueprintScriptableObject> Abilities = new Dictionary<int, BlueprintScriptableObject>();
            internal readonly Dictionary<int, BlueprintBuff> RiderBuffs = new Dictionary<int, BlueprintBuff>();
            internal BlueprintBuff Dazzled, Entangled, Glued, Choking;
            internal BlueprintScriptableObject DispellingAbility;
        }

        /// <summary>Resolves every native blueprint the conversions use; a missing one fails Gun Chemist start closed.</summary>
        internal static void Configure(LibraryScriptableObject library, RegistrationJournal changes)
        {
            if (library == null) throw new ArgumentNullException("library");
            if (ParamsField == null) throw new InvalidOperationException("MechanicsContext.m_Params is unavailable.");
            var natives = new Natives();
            foreach (OrdnanceConversion conversion in OrdnanceConversionCatalog.All)
            {
                natives.Abilities[conversion.Code] = BlueprintLibraryLookup.RequireExact<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>(
                    library, conversion.NativeAbilityGuid, "native " + conversion.Title + " ability");
                if (conversion.RiderBuffGuid != null)
                    natives.RiderBuffs[conversion.Code] = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                        conversion.RiderBuffGuid, "native " + conversion.Title + " rider");
            }
            natives.DispellingAbility = BlueprintLibraryLookup.RequireExact<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>(
                library, OrdnanceConversionCatalog.Dispelling.NativeAbilityGuid, "native Dispelling Bomb ability");
            natives.Dazzled = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                OrdnanceConversionCatalog.DazzledBuffGuid, "native Dazzled (Blinding Bomb splash)");
            natives.Entangled = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                OrdnanceConversionCatalog.EntangledBuffGuid, "native Tanglefoot entangle");
            natives.Glued = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                OrdnanceConversionCatalog.GluedBuffGuid, "native Tanglefoot glue");
            natives.Choking = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                OrdnanceConversionCatalog.ChokingBuffGuid, "native Choking Bomb nausea");
            changes.Assign(_natives, value => _natives = value, natives);
        }

        internal static bool Configured { get { return _natives != null; } }

        internal static OrdnanceAlignment AlignmentOf(UnitEntityData unit)
        {
            if (unit == null || unit.Descriptor == null || unit.Descriptor.Alignment == null) return OrdnanceAlignment.Other;
            Alignment value = unit.Descriptor.Alignment.Value;
            if (value.HasComponent(AlignmentComponent.Good)) return OrdnanceAlignment.Good;
            if (value.HasComponent(AlignmentComponent.Evil)) return OrdnanceAlignment.Evil;
            return OrdnanceAlignment.Other;
        }

        /// <summary>
        /// The damage packet of one conversion with a pre-rolled amount (resistance and immunity apply once). The engine
        /// deals the pre-rolled amount and never adds <paramref name="bonus"/> to it; its combat log prints that bonus
        /// beside the dice, and " / 2" for <paramref name="halved"/>, so the printed formula explains the amount.
        /// </summary>
        internal static BaseDamage Packet(OrdnanceConversion conversion, int dice, int bonus, bool halved, int amount)
        {
            var description = new DamageTypeDescription();
            switch (conversion.Damage)
            {
                case OrdnanceDamageKind.Acid:
                    description.Type = DamageType.Energy;
                    description.Energy = DamageEnergyType.Acid;
                    break;
                case OrdnanceDamageKind.Force:
                    description.Type = DamageType.Force;
                    break;
                case OrdnanceDamageKind.Holy:
                    description.Type = DamageType.Energy;
                    description.Energy = DamageEnergyType.Divine;
                    description.Common.Alignment = DamageAlignment.Good;
                    break;
                default:
                    description.Type = DamageType.Energy;
                    description.Energy = DamageEnergyType.Fire;
                    break;
            }
            BaseDamage packet = description.CreateDamage(new DiceFormula(Math.Max(0, dice), DieType(conversion)), 0);
            return Explain(packet, bonus, halved, amount);
        }

        /// <summary>Fixes a packet's amount and describes how it came about, without changing what is dealt.</summary>
        internal static T Explain<T>(T packet, int bonus, bool halved, int amount) where T : BaseDamage
        {
            packet.PreRolledValue = Math.Max(0, amount);
            if (bonus != 0) packet.AddBonus(bonus);
            packet.Half = halved;
            packet.AlreadyHalved = halved;
            return packet;
        }

        internal static DiceType DieType(OrdnanceConversion conversion)
        {
            return conversion.DieSides == 4 ? DiceType.D4 : DiceType.D6;
        }

        internal static int RollDice(OrdnanceConversion conversion, int dice)
        {
            int rolled = 0;
            for (int index = 0; index < dice; index++)
                rolled += conversion.DieSides == 4 ? RulebookEvent.Dice.D4 : RulebookEvent.Dice.D6;
            return rolled;
        }

        /// <summary>
        /// The direct hit of a converted infusion: its packet (or none, for a discovery that exchanges it) and its direct
        /// rider. Returns the damage applied and a log summary.
        /// </summary>
        internal static int DeliverDirect(UnitEntityData wielder, UnitEntityData target, OrdnanceInfusionRecord record,
            out int rolled, out int total, out string summary, out DispelOutcome outcome, out string rider)
        {
            OrdnanceConversion conversion = OrdnanceConversionCatalog.For(record.ModifierCode);
            rolled = conversion.DealsAlchemicalDamage ? RollDice(conversion, record.Dice) : 0;
            OrdnanceAlignment alignment = AlignmentOf(target);
            total = OrdnanceConversionDamage.Direct(conversion, rolled, record.DamageBonus, alignment, record.RiderFlags);
            int applied = 0;
            if (total > 0)
                applied = Rulebook.Trigger(new RuleDealDamage(wielder, target,
                    new DamageBundle(Packet(conversion, record.Dice, record.DamageBonus,
                        OrdnanceConversionDamage.Halves(conversion, alignment), total))) { Modifier = 1f }).Damage;
            rider = conversion.Direct == OrdnanceDirectRider.None ? "none" :
                DirectRider(conversion, wielder, target, record, alignment);
            bool dispelling = OrdnanceRiderFlags.Has(record.RiderFlags, OrdnanceRiderFlags.DispellingBomb);
            outcome = dispelling ? DispelOutcome.Unavailable : DispelOutcome.None;
            string dispel = dispelling && _natives != null
                ? Dispel(RiderContext(wielder, target, _natives.DispellingAbility, record), wielder, target, record.AlchemistLevel,
                    record.CreatorId, out outcome)
                : "none";
            summary = "conversion=" + conversion.Key + ";damage=" + (dispelling ? "exchanged" : conversion.Damage.ToString()) +
                ";alignment=" + alignment + ";rider=" + rider + ";dispel=" + dispel;
            return applied;
        }

        /// <summary>
        /// One splash recipient of a converted infusion (the scatter or Dragon's Breath area branch): the minimum amount of
        /// its damage, scaled for Holy, and its splash rider. Precise Bomb leaves non-enemies out entirely.
        /// </summary>
        internal static string DeliverSplash(UnitEntityData wielder, UnitEntityData target, OrdnanceInfusionRecord record)
        {
            int amount, applied;
            return DeliverSplash(wielder, target, record, out amount, out applied);
        }

        /// <summary>The splash branch with its computed amount and the damage actually applied (for a cone's own line).</summary>
        internal static string DeliverSplash(UnitEntityData wielder, UnitEntityData target, OrdnanceInfusionRecord record,
            out int amount, out int applied)
        {
            amount = 0;
            applied = 0;
            if (!PreciseOrdnancePolicy.ReceivesSplash(record.RiderFlags, IsEnemy(wielder, target)))
                return target.CharacterName + "=precise-excluded";
            OrdnanceConversion conversion = OrdnanceConversionCatalog.For(record.ModifierCode);
            OrdnanceAlignment alignment = AlignmentOf(target);
            amount = OrdnanceConversionDamage.Splash(conversion, record.MinimumDamage, alignment, record.RiderFlags);
            if (amount > 0)
                applied = Rulebook.Trigger(new RuleDealDamage(wielder, target,
                    new DamageBundle(Packet(conversion, 0, record.MinimumDamage,
                        OrdnanceConversionDamage.Halves(conversion, alignment), amount))) { Modifier = 1f }).Damage;
            string rider = conversion.Splash == OrdnanceSplashRider.None ? string.Empty :
                ":" + SplashRider(conversion, wielder, target, record);
            return target.CharacterName + "=" + applied + rider;
        }

        internal static bool IsEnemy(UnitEntityData wielder, UnitEntityData target)
        {
            return wielder != null && target != null && wielder.IsEnemy(target);
        }

        private static string DirectRider(OrdnanceConversion conversion, UnitEntityData wielder, UnitEntityData target,
            OrdnanceInfusionRecord record, OrdnanceAlignment alignment)
        {
            Natives natives = _natives;
            if (natives == null) return "unconfigured";
            MechanicsContext context = RiderContext(wielder, target, natives.Abilities[conversion.Code], record);
            BlueprintBuff buff;
            natives.RiderBuffs.TryGetValue(conversion.Code, out buff);
            int rounds = OrdnanceConversionCatalog.RiderRoundsFor(conversion, record.Dice);
            switch (conversion.Direct)
            {
                case OrdnanceDirectRider.DelayedAcid:
                    return Apply(target, buff, context, rounds);
                case OrdnanceDirectRider.ProneOnFailedReflex:
                    if (Saved(context, target, SavingThrowType.Reflex, record.SaveDc)) return "saved";
                    if (!target.CanBeKnockedOff()) return "cannot-be-knocked-prone";
                    target.Descriptor.State.Prone.ShouldBeActive = true;
                    EventBus.RaiseEvent(delegate(IKnockOffHandler handler) { handler.HandleKnockOff(wielder, target); });
                    return "prone";
                case OrdnanceDirectRider.StaggerEvilOnFailedFortitude:
                    if (!HolyOrdnanceRules.StaggerApplies(alignment)) return "not-evil";
                    return Saved(context, target, SavingThrowType.Fortitude, record.SaveDc) ? "saved" :
                        Apply(target, buff, context, rounds);
                case OrdnanceDirectRider.BlindOnFailedFortitude:
                    return Saved(context, target, SavingThrowType.Fortitude, record.SaveDc) ? "saved" :
                        Apply(target, buff, context, rounds);
                case OrdnanceDirectRider.GlueOnFailedReflex:
                    if (Saved(context, target, SavingThrowType.Reflex, record.SaveDc)) return "saved";
                    return Apply(target, natives.Entangled, context, rounds) + "+" + Apply(target, buff, context, rounds);
                case OrdnanceDirectRider.NauseaOnFailedFortitude:
                    return Saved(context, target, SavingThrowType.Fortitude, record.SaveDc) ? "saved" :
                        Apply(target, buff, context, rounds);
                case OrdnanceDirectRider.CurseOnFailedWill:
                    return Saved(context, target, SavingThrowType.Will, record.SaveDc) ? "saved" :
                        Apply(target, buff, context, rounds);
                case OrdnanceDirectRider.Burning:
                    return Apply(target, buff, context, rounds);
                default:
                    return "none";
            }
        }

        private static string SplashRider(OrdnanceConversion conversion, UnitEntityData wielder, UnitEntityData target,
            OrdnanceInfusionRecord record)
        {
            Natives natives = _natives;
            if (natives == null) return "unconfigured";
            MechanicsContext context = RiderContext(wielder, target, natives.Abilities[conversion.Code], record);
            switch (conversion.Splash)
            {
                case OrdnanceSplashRider.DazzleOnFailedReflex:
                    return Saved(context, target, SavingThrowType.Reflex, record.SaveDc) ? "saved" :
                        Apply(target, natives.Dazzled, context, OrdnanceConversionCatalog.OneMinuteRounds);
                case OrdnanceSplashRider.EntangleOnFailedReflex:
                    return Saved(context, target, SavingThrowType.Reflex, record.SaveDc) ? "saved" :
                        Apply(target, natives.Entangled, context, OrdnanceConversionCatalog.OneMinuteRounds);
                case OrdnanceSplashRider.NauseaOnFailedFortitude:
                    return Saved(context, target, SavingThrowType.Fortitude, record.SaveDc) ? "saved" :
                        Apply(target, natives.Choking, context, Math.Max(1, record.Dice));
                default:
                    return "none";
            }
        }

        private static MechanicsContext RiderContext(UnitEntityData wielder, UnitEntityData target,
            BlueprintScriptableObject nativeAbility, OrdnanceInfusionRecord record)
        {
            var context = new MechanicsContext(wielder, target.Descriptor, nativeAbility, null, new TargetWrapper(target));
            ParamsField.SetValue(context, new AbilityParams { DC = record.SaveDc, CasterLevel = record.AlchemistLevel });
            return context;
        }

        private static bool Saved(MechanicsContext context, UnitEntityData target, SavingThrowType type, int dc)
        {
            var save = new RuleSavingThrow(target, type, dc) { Reason = context };
            return Rulebook.Trigger(save).IsPassed;
        }

        /// <summary>Applies a native rider buff for the given rounds (0 = permanent); reports whether it took hold.</summary>
        private static string Apply(UnitEntityData target, BlueprintBuff buff, MechanicsContext context, int rounds)
        {
            if (buff == null) return "no-buff";
            TimeSpan? duration = rounds > 0
                ? TimeSpan.FromSeconds(rounds * OrdnanceLifetimePolicy.SecondsPerRound)
                : (TimeSpan?)null;
            Buff applied = target.Descriptor.AddBuff(buff, context, duration);
            return applied == null ? buff.name + ":refused" : buff.name + ":" + (rounds > 0 ? rounds + "r" : "permanent");
        }

        /// <summary>
        /// Targeted dispel with one check (review F3): one d20 through native dice for the hit, tested against each eligible
        /// spell effect in descending caster-level order; each removal uses the native rule's no-roll branch (as the
        /// Nalfeshnee's targeted dispel does), and only an effect actually gone ends the dispel.
        /// </summary>
        private static string Dispel(MechanicsContext context, UnitEntityData wielder, UnitEntityData target, int casterLevel,
            string dispellerId, out DispelOutcome outcome)
        {
            Buff[] ordered = target.Buffs.Enumerable
                .Where(buff => buff != null && TargetedDispelPolicy.IsCandidate(buff.IsFromSpell, buff.IsNotDispelable))
                .OrderByDescending(buff => buff.Context.Params.CasterLevel).ToArray();
            var roll = new RuleRollDice(wielder, new DiceFormula(1, DiceType.D20)) { Reason = context };
            int d20 = Rulebook.Trigger(roll).Result;
            // The dispeller is the infusion's creator (the Alchemist level of the check), also for a transferred infusion.
            bool[] own = ordered.Select(buff => buff.Context.MaybeCaster != null &&
                string.Equals(buff.Context.MaybeCaster.UniqueId, dispellerId, StringComparison.Ordinal)).ToArray();
            int removed = TargetedDispelPolicy.Resolve(casterLevel, d20,
                ordered.Select(buff => buff.Context.Params.CasterLevel).ToArray(), own,
                index => RemoveOne(context, wielder, target, ordered[index]));
            outcome = removed >= 0 ? DispelOutcome.Removed :
                ordered.Length == 0 ? DispelOutcome.NoEligibleEffect : DispelOutcome.Failed;
            return "d20=" + d20 + ";check=" + (casterLevel + d20) + ";eligible=" + ordered.Length + ";own=" +
                own.Count(value => value) + ";removed=" + (removed < 0 ? "none" : ordered[removed].Blueprint.name + "@cl" +
                ordered[removed].Context.Params.CasterLevel + (own[removed] ? ":own" : string.Empty));
        }

        private static bool RemoveOne(MechanicsContext context, UnitEntityData wielder, UnitEntityData target, Buff buff)
        {
            if (!IsLiveCandidate(target, buff)) return false;
            var dispel = new RuleDispelMagic(wielder, target, buff, RuleDispelMagic.CheckType.None, StatType.Unknown)
            {
                Reason = context
            };
            Rulebook.Trigger(dispel);
            return !IsLiveCandidate(target, buff);
        }

        private static bool IsLiveCandidate(UnitEntityData target, Buff buff)
        {
            return target != null && buff != null && !buff.IsNotDispelable && buff.IsFromSpell &&
                target.Buffs.Enumerable.Any(value => ReferenceEquals(value, buff));
        }
    }

    /// <summary>
    /// Swarms (mission section 4): the base weapon damage of an attack carrying a live infusion is not reduced by the
    /// native swarm weapon resistance. Every other attack, and every other protection, is untouched.
    /// </summary>
    [Harmony12.HarmonyPatch(typeof(Kingmaker.UnitLogic.FactLogic.SwarmDamageResistance), "OnEventAboutToTrigger")]
    internal static class GunChemistSwarmDamagePatch
    {
        private static bool Prefix(RuleCalculateDamage evt)
        {
            try
            {
                RuleAttackRoll roll = evt == null || evt.ParentRule == null ? null : evt.ParentRule.AttackRoll;
                bool live = roll != null && GunChemistRuntime.LiveProvenanceOf(roll.RuleAttackWithWeapon) != null;
                if (!OrdnanceSwarmPolicy.BypassesSwarmWeaponResistance(live)) return true;
                GunChemistRuntime.Log("delivery.swarm-full-damage", "target=" +
                    (evt.Target == null ? "<null>" : evt.Target.CharacterName) + ";the live infused attack ignores swarm " +
                    "weapon resistance");
                return false;
            }
            catch (Exception exception)
            {
                GunChemistRuntime.Failure("delivery.swarm-check-failed", "The swarm rule could not be evaluated; the " +
                    "native swarm resistance applies.", exception);
                return true;
            }
        }
    }
}

