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
        }

        /// <summary>Resolves every native blueprint the conversions use; a missing one fails Gun Chemist start closed.</summary>
        internal static void Configure(LibraryScriptableObject library)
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
            natives.Dazzled = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                OrdnanceConversionCatalog.DazzledBuffGuid, "native Dazzled (Blinding Bomb splash)");
            natives.Entangled = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                OrdnanceConversionCatalog.EntangledBuffGuid, "native Tanglefoot entangle");
            natives.Glued = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                OrdnanceConversionCatalog.GluedBuffGuid, "native Tanglefoot glue");
            natives.Choking = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                OrdnanceConversionCatalog.ChokingBuffGuid, "native Choking Bomb nausea");
            _natives = natives;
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

        /// <summary>The damage packet of one conversion with a pre-rolled amount (resistance and immunity apply once).</summary>
        internal static BaseDamage Packet(OrdnanceConversion conversion, int dice, int amount)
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
            packet.PreRolledValue = Math.Max(0, amount);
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
            out int rolled, out int total, out string summary)
        {
            OrdnanceConversion conversion = OrdnanceConversionCatalog.For(record.ModifierCode);
            rolled = conversion.DealsAlchemicalDamage ? RollDice(conversion, record.Dice) : 0;
            OrdnanceAlignment alignment = AlignmentOf(target);
            total = OrdnanceConversionDamage.Direct(conversion, rolled, record.DamageBonus, alignment);
            int applied = 0;
            if (total > 0)
                applied = Rulebook.Trigger(new RuleDealDamage(wielder, target,
                    new DamageBundle(Packet(conversion, record.Dice, total))) { Modifier = 1f }).Damage;
            string rider = conversion.Direct == OrdnanceDirectRider.None ? "none" :
                DirectRider(conversion, wielder, target, record, alignment);
            summary = "conversion=" + conversion.Key + ";damage=" + conversion.Damage + ";alignment=" + alignment +
                ";rider=" + rider;
            return applied;
        }

        /// <summary>
        /// One splash recipient of a converted infusion (the scatter or Dragon's Breath area branch): the minimum amount of
        /// its damage, scaled for Holy, and its splash rider. Precise Bomb leaves non-enemies out entirely.
        /// </summary>
        internal static string DeliverSplash(UnitEntityData wielder, UnitEntityData target, OrdnanceInfusionRecord record)
        {
            if (!PreciseOrdnancePolicy.ReceivesSplash(record.RiderFlags, IsEnemy(wielder, target)))
                return target.CharacterName + "=precise-excluded";
            OrdnanceConversion conversion = OrdnanceConversionCatalog.For(record.ModifierCode);
            int amount = OrdnanceConversionDamage.Splash(conversion, record.MinimumDamage, AlignmentOf(target));
            int applied = 0;
            if (amount > 0)
                applied = Rulebook.Trigger(new RuleDealDamage(wielder, target,
                    new DamageBundle(Packet(conversion, 0, amount))) { Modifier = 1f }).Damage;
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
                case OrdnanceDirectRider.TargetedDispel:
                    return Dispel(context, wielder, target);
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

        /// <summary>Targeted dispel: spell effects, highest caster level first, stopping at the first success.</summary>
        private static string Dispel(MechanicsContext context, UnitEntityData wielder, UnitEntityData target)
        {
            List<Buff> buffs = target.Buffs.Enumerable.ToList();
            buffs.Sort((left, right) => -left.Context.Params.CasterLevel.CompareTo(right.Context.Params.CasterLevel));
            int tried = 0;
            foreach (Buff buff in buffs)
            {
                if (!TargetedDispelPolicy.IsCandidate(buff.IsFromSpell, buff.IsNotDispelable)) continue;
                tried++;
                var rule = new RuleDispelMagic(wielder, target, buff, RuleDispelMagic.CheckType.CasterLevel, StatType.Unknown)
                {
                    Reason = context
                };
                if (Rulebook.Trigger(rule).Success)
                    return "dispelled=" + buff.Blueprint.name + ";tried=" + tried;
                AddDispelMagicFailedTrigger failed = buff.Blueprint.GetComponent<AddDispelMagicFailedTrigger>();
                if (failed != null) failed.OnDispelFailed(context, buff);
            }
            return "nothing-dispelled;tried=" + tried;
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

