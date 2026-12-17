using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Explosions;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Scatter;
using UnityEngine;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Flare and Dragon's Breath resolution (mission section 5) and the routes they must not take. The shooter's cartridge
    /// DC is 15 plus Cartridge Savant for a Gun Chemist, capped at 22; Savant never raises an ordnance DC.
    /// </summary>
    internal static class CartridgeResolutionRuntime
    {
        internal const string BlindGuid = "0ec36e7596a4928489d2049e1e1c76a7"; // native Blind
        internal const string DazzledGuid = "df6d1025da07524429afbae248845ecc"; // native DazzledBuff
        internal const string DragonsBreathRouteReason =
            "Fire a Dragon's Breath Cartridge with the Dragon's Breath action.";
        internal const string ConeRefusedForFlare = "A Flare Cartridge can only be fired at a single target.";

        private static long _flareShots, _flareHalved, _dragonsBreathCones, _dragonsBreathMisfires;
        internal static long FlareShots { get { return System.Threading.Interlocked.Read(ref _flareShots); } }
        internal static long FlareHalved { get { return System.Threading.Interlocked.Read(ref _flareHalved); } }
        internal static long DragonsBreathCones { get { return System.Threading.Interlocked.Read(ref _dragonsBreathCones); } }
        internal static long DragonsBreathMisfires { get { return System.Threading.Interlocked.Read(ref _dragonsBreathMisfires); } }
        internal static string LastResolution { get; private set; }

        // ---- Identity queries ----

        /// <summary>The loaded profile of the exact item, or null when it is empty or unknown.</summary>
        internal static ReloadAmmunitionProfile LoadedProfile(ItemEntityWeapon weapon)
        {
            if (weapon == null || !FirearmRuntimeState.IsConfigured) return null;
            FirearmItemStateSnapshot snapshot;
            string rejection;
            if (!FirearmRuntimeState.Service.TryGetExisting(weapon, out snapshot, out rejection)) return null;
            FirearmState state = snapshot.Repository.State;
            if (state.IsEmpty || state.LoadedAmmunition == null) return null;
            ReloadAmmunitionProfile profile;
            return ReloadAmmunitionProfileCatalog.TryResolve(state.LoadedAmmunition, out profile) ? profile : null;
        }

        internal static bool HoldsDragonsBreath(ItemEntityWeapon weapon)
        {
            ReloadAmmunitionProfile profile = LoadedProfile(weapon);
            return profile != null && profile.SourceKind == ReloadAmmunitionSourceKind.DragonsBreathCartridge;
        }

        /// <summary>Why an ordinary scatter (cone) shot is refused for this loaded item, or null.</summary>
        internal static string ScatterRefusal(ItemEntityWeapon weapon)
        {
            ReloadAmmunitionProfile profile = LoadedProfile(weapon);
            if (profile == null) return null;
            if (profile.SourceKind == ReloadAmmunitionSourceKind.FlareCartridge) return ConeRefusedForFlare;
            if (profile.SourceKind == ReloadAmmunitionSourceKind.DragonsBreathCartridge) return DragonsBreathRouteReason;
            return null;
        }

        /// <summary>Why Dead Shot is refused for this loaded item, or null (any alchemical cartridge).</summary>
        internal static string DeadShotRefusal(ItemEntityWeapon weapon)
        {
            ReloadAmmunitionProfile profile = LoadedProfile(weapon);
            if (profile == null || !profile.IsAlchemicalCartridge) return null;
            return profile.SourceKind == ReloadAmmunitionSourceKind.DragonsBreathCartridge
                ? DragonsBreathRouteReason : "Dead Shot requires loose ammunition or a Paper Cartridge.";
        }

        internal static int CartridgeDc(UnitEntityData shooter)
        {
            UnitDescriptor descriptor = shooter == null ? null : shooter.Descriptor;
            bool chemist = GunChemistRuntime.IsGunChemist(descriptor);
            int level = GunChemistRuntime.AlchemistLevel(descriptor);
            return OrdnanceRules.CartridgeDc(Math.Max(0, level), chemist && level >= 1);
        }

        // ---- Flare ----

        private static readonly object Gate = new object();
        private static readonly ConditionalWeakTable<RuleAttackWithWeapon, FlareShot> FlareShots_ =
            new ConditionalWeakTable<RuleAttackWithWeapon, FlareShot>();

        private sealed class FlareShot
        {
            internal UnitEntityData Shooter;
            internal int Dc;
            internal bool Halved;
            internal string ItemName;
        }

        /// <summary>At the discharge of a Flare round: the attack owns its Flare resolution (shooter and cartridge DC).</summary>
        internal static void RegisterDischarge(RuleAttackRoll attackRoll, ItemEntityWeapon weapon, AmmunitionId fired)
        {
            if (attackRoll == null || fired == null ||
                fired != ReloadAmmunitionProfileCatalog.FlareCartridge.LoadedAmmunition) return;
            RuleAttackWithWeapon attack = attackRoll.RuleAttackWithWeapon;
            if (attack == null) return;
            System.Threading.Interlocked.Increment(ref _flareShots);
            lock (Gate)
            {
                FlareShots_.Remove(attack);
                FlareShots_.Add(attack, new FlareShot { Shooter = attackRoll.Initiator, Dc = CartridgeDc(attackRoll.Initiator),
                    ItemName = weapon == null ? null : weapon.Name });
            }
        }

        /// <summary>Resolve prefix: a hit's normal attack damage is halved once, before it is dealt.</summary>
        internal static void BeforeResolve(RuleAttackWithWeaponResolve resolve)
        {
            RuleAttackWithWeapon attack = resolve == null ? null : resolve.AttackWithWeapon;
            if (attack == null) return;
            FlareShot shot;
            lock (Gate) { if (!FlareShots_.TryGetValue(attack, out shot)) return; }
            RuleAttackRoll roll = attack.AttackRoll;
            if (shot.Halved || roll == null || !FlareRules.HalvesBaseDamage(roll.IsHit) || resolve.Damage == null) return;
            foreach (BaseDamage damage in resolve.Damage.DamageBundle) damage.Half = true;
            shot.Halved = true;
            System.Threading.Interlocked.Increment(ref _flareHalved);
        }

        /// <summary>Resolve postfix: the direct target's Fortitude save and the 20-foot burst, once per distinct creature.</summary>
        internal static void AfterResolve(RuleAttackWithWeaponResolve resolve)
        {
            RuleAttackWithWeapon attack = resolve == null ? null : resolve.AttackWithWeapon;
            if (attack == null) return;
            FlareShot shot;
            lock (Gate)
            {
                if (!FlareShots_.TryGetValue(attack, out shot)) return;
                FlareShots_.Remove(attack);
            }
            RuleAttackRoll roll = attack.AttackRoll;
            bool hit = roll != null && roll.IsHit;
            UnitEntityData direct = resolve.Target ?? attack.Target;
            if (!hit || direct == null)
            {
                GunChemistRuntime.Log("flare.miss", "shooter=" + Name(shot.Shooter) + ";no condition and no burst");
                return;
            }
            var lines = new List<string>();
            bool directSaved = Save(direct, SavingThrowType.Fortitude, shot.Dc, shot.Shooter);
            FlareTargetOutcome directOutcome = FlareRules.DirectTarget(true, directSaved);
            lines.Add(Name(direct) + "=" + directOutcome + Apply(direct, directOutcome, shot.Shooter));
            Vector3 impact = direct.Position;
            float radius = FlareRules.BurstRadiusFeet * 0.3048f;
            foreach (UnitEntityData unit in Game.Instance.State.Units.ToArray())
            {
                if (unit == null || ReferenceEquals(unit, direct) || !unit.IsInGame || unit.Descriptor.State.IsDead ||
                    Vector3.Distance(unit.Position, impact) > radius) continue;
                bool saved = Save(unit, SavingThrowType.Fortitude, shot.Dc, shot.Shooter);
                FlareTargetOutcome outcome = FlareRules.BurstCreature(true, false, saved);
                lines.Add(Name(unit) + "=" + outcome + Apply(unit, outcome, shot.Shooter));
            }
            LastResolution = "flare;dc=" + shot.Dc + ";" + string.Join(",", lines.ToArray());
            NativeCombatLog.Publish("gun-chemist", "flare-log.failed", PlayerCombatLogLine.Compose(
                "{0}'s Flare Cartridge bursts against {1} (Fortitude DC " + shot.Dc + ").", Name(shot.Shooter), Name(direct)),
                "The Flare Cartridge resolved, but its combat-log line failed.");
            GunChemistRuntime.Log("flare.resolved", LastResolution);
        }

        private static string Apply(UnitEntityData unit, FlareTargetOutcome outcome, UnitEntityData caster)
        {
            string guid = outcome == FlareTargetOutcome.Blinded ? BlindGuid :
                outcome == FlareTargetOutcome.Dazzled ? DazzledGuid : null;
            if (guid == null) return string.Empty;
            BlueprintBuff buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(guid);
            if (buff == null) return ":buff-unavailable";
            // The native condition buff itself decides immunity (its own descriptors); the caster context adds none.
            var added = unit.Descriptor.AddBuff(buff, caster, TimeSpan.FromSeconds(FlareRules.ConditionRounds *
                OrdnanceLifetimePolicy.SecondsPerRound));
            return added == null ? ":immune-or-refused" : string.Empty;
        }

        private static bool Save(UnitEntityData unit, SavingThrowType type, int dc, UnitEntityData initiator)
        {
            RuleSavingThrow save = Rulebook.Trigger(new RuleSavingThrow(unit, type, dc));
            return save.IsPassed;
        }

        // ---- Dragon's Breath ----

        private static readonly NativeScatterConeTargetResolver ConeTargets = new NativeScatterConeTargetResolver();
        private static readonly FirearmMisfireService Misfires = new FirearmMisfireService();
        private static readonly FirearmMisfireConditionService Conditions = new FirearmMisfireConditionService();
        private static readonly FirearmExplosionService Explosions = new FirearmExplosionService();

        /// <summary>Null when the Dragon's Breath action may be used now; otherwise the player-facing reason.</summary>
        internal static string DragonsBreathRefusal(UnitDescriptor caster, out ExactEquippedFirearmContext firearm)
        {
            firearm = null;
            string reason;
            if (caster == null || !ExactEquippedFirearmResolver.TryResolveSelected(caster, out firearm, out reason))
                return "Equip a blunderbuss.";
            if (firearm.Definition.Kind != FirearmKind.Blunderbuss || !firearm.Definition.IsScatter)
                return "Dragon's Breath needs a Blunderbuss.";
            if (firearm.EffectiveCondition == FirearmCondition.Wrecked) return "The Blunderbuss is Wrecked.";
            if (!HoldsDragonsBreath(firearm.Weapon)) return "Load a Dragon's Breath Cartridge first.";
            if (!Firing.FirearmUseEligibility.MayFire(caster.Unit))
                return Firing.FirearmUsePolicy.DeniedMessage(caster.CharacterName, firearm.Weapon.Name);
            return null;
        }

        /// <summary>
        /// The order-time refusal (availability and the queued-order check before the command acts, so nothing is charged
        /// and no presentation runs): the Dragon's Breath refusal, then the wielder's one live infused discharge this round.
        /// Execution keeps its own backstop.
        /// </summary>
        internal static string DragonsBreathOrderRefusal(UnitDescriptor caster)
        {
            ExactEquippedFirearmContext firearm;
            string refusal = DragonsBreathRefusal(caster, out firearm);
            if (refusal != null) return refusal;
            OrdnanceDischargeEvaluation ordnance = GunChemistRuntime.EvaluateShot(caster.Unit, firearm.Weapon);
            return ordnance != null && ordnance.Decision == OrdnanceDischargeDecision.WithheldRoundAllowance
                ? Name(caster.Unit) + " already fired an infused shot this round." : null;
        }

        /// <summary>The queued-order check: a Dragon's Breath order that can no longer act is cancelled before it is charged.</summary>
        internal static string OrderInvalidReason(Kingmaker.UnitLogic.Abilities.AbilityData spell)
        {
            if (spell == null || spell.Caster == null || !AlchemicalCartridgeRuntime.IsDragonsBreathCone(spell.Blueprint))
                return null;
            return DragonsBreathOrderRefusal(spell.Caster) == null ? null : "dragons-breath-refused";
        }

        /// <summary>
        /// One committed Dragon's Breath discharge toward the aimed point: the round is expended once, one shared pair of d6
        /// is rolled, either raw 1 misfires through the existing condition and explosion pipeline (no cone); otherwise each
        /// creature in the native 15-foot cone saves once (Reflex, cartridge DC) for half of the shared cartridge packet. A
        /// live infusion on the item adds the minimum ordnance to each creature separately. An empty cone still expends.
        /// </summary>
        internal static void Execute(UnitEntityData caster, Vector3 aimedPoint)
        {
            if (caster == null) throw new ArgumentNullException("caster");
            ExactEquippedFirearmContext firearm;
            string refusal = DragonsBreathRefusal(caster.Descriptor, out firearm);
            if (refusal != null) throw new InvalidOperationException("Dragon's Breath is unavailable: " + refusal);
            UnitEntityData[] targets = ConeTargets.Resolve(caster, aimedPoint).Where(unit => unit != null &&
                !ReferenceEquals(unit, caster)).Distinct().ToArray();
            ItemEntityWeapon weapon = firearm.Weapon;
            OrdnanceDischargeEvaluation ordnance = GunChemistRuntime.EvaluateShot(caster, weapon);
            if (ordnance != null && ordnance.Decision == OrdnanceDischargeDecision.WithheldRoundAllowance)
            {
                GunChemistRuntime.Withheld(caster, weapon);
                return;
            }
            FirearmState before = firearm.Firearm.Repository.State;
            var after = new FirearmState(before.SchemaVersion, 0, null, before.Condition);
            Transition(weapon, before, after);
            OrdnanceInfusionRecord infusion = ordnance == null ? null : GunChemistRuntime.CommitConeShot(caster, weapon, ordnance);
            System.Threading.Interlocked.Increment(ref _dragonsBreathCones);
            int savant = DragonsBreathRules.SavantDamageBonus(GunChemistRuntime.IsGunChemist(caster.Descriptor),
                GunChemistRuntime.AlchemistLevel(caster.Descriptor), GunChemistRuntime.IntelligenceModifier(caster.Descriptor));
            var roll = new DragonsBreathRoll(RulebookEvent.Dice.D6, RulebookEvent.Dice.D6, savant);
            int dc = CartridgeDc(caster);
            if (roll.Misfire)
            {
                System.Threading.Interlocked.Increment(ref _dragonsBreathMisfires);
                Misfire(caster, firearm, after, infusion);
                LastResolution = "dragons-breath;faces=" + roll.FirstFace + "," + roll.SecondFace + ";misfire;targets=" + targets.Length;
                NativeCombatLog.Publish("gun-chemist", "dragons-breath-log.failed", PlayerCombatLogLine.Compose(
                    "{0}'s Dragon's Breath misfires (rolled " + roll.FirstFace + " and " + roll.SecondFace + ").", Name(caster)),
                    "Dragon's Breath misfired, but its combat-log line failed.");
                GunChemistRuntime.Log("dragons-breath.misfire", LastResolution);
                return;
            }
            Audio.FirearmSoundRuntime.TryPostCommittedDischarge(FirearmKind.Blunderbuss, caster, "dragons-breath");
            OrdnanceCue.Cone(caster, weapon, aimedPoint);
            var lines = new List<string>();
            foreach (UnitEntityData target in targets)
            {
                bool saved = Save(target, SavingThrowType.Reflex, dc, caster);
                int cartridge = DragonsBreathRules.CartridgeAfterSave(roll, saved);
                int dealtCartridge = Deal(caster, target, cartridge);
                // The ordnance portion is the discovery-aware splash branch (its damage kind, Holy scaling, exchanged
                // damage, splash rider and Precise Bomb); the cartridge's own save and targeting stay separate (review F1).
                int ordnanceAmount = 0, dealtOrdnance = 0;
                string splash = infusion == null ? null :
                    OrdnanceConversionRuntime.DeliverSplash(caster, target, infusion, out ordnanceAmount, out dealtOrdnance);
                lines.Add(Name(target) + ":saved=" + saved + ":cartridge=" + cartridge + "/" + dealtCartridge +
                    (infusion == null ? string.Empty : ":ordnance=" + ordnanceAmount + "/" + dealtOrdnance +
                        ":splash=" + splash.Replace(",", ";")));
            }
            LastResolution = "dragons-breath;faces=" + roll.FirstFace + "," + roll.SecondFace + ";savant=" + savant +
                ";packet=" + roll.CartridgeDamage + ";dc=" + dc + ";infused=" + (infusion != null) + ";targets=" +
                targets.Length + ";" + string.Join(",", lines.ToArray());
            NativeCombatLog.Publish("gun-chemist", "dragons-breath-log.failed", PlayerCombatLogLine.Compose(
                "{0}'s Dragon's Breath roars for " + roll.CartridgeDamage + " fire (rolled " + roll.FirstFace + " and " +
                roll.SecondFace + (savant > 0 ? " +" + savant : string.Empty) + "; Reflex DC " + dc + " halves).", Name(caster)),
                "Dragon's Breath resolved, but its combat-log line failed.");
            GunChemistRuntime.Log("dragons-breath.resolved", LastResolution);
        }

        private static int Deal(UnitEntityData caster, UnitEntityData target, int amount)
        {
            if (amount <= 0) return 0;
            // Nonmagical fire in place of the weapon hit: no attack roll, so no critical, precision or weapon packet.
            var packet = new EnergyDamage(new DiceFormula(0, DiceType.D6), DamageEnergyType.Fire) { PreRolledValue = amount };
            RuleDealDamage damage = Rulebook.Trigger(new RuleDealDamage(caster, target, new DamageBundle(packet)) { Modifier = 1f });
            return damage.Damage;
        }

        /// <summary>The die misfire uses the existing condition and explosion pipeline exactly once.</summary>
        private static void Misfire(UnitEntityData caster, ExactEquippedFirearmContext firearm, FirearmState expected,
            OrdnanceInfusionRecord infusion)
        {
            FirearmMisfireConditionDecision condition = Conditions.Evaluate(firearm.Definition,
                Misfires.Evaluate(1, 1, false), expected, firearm.EffectiveCondition);
            if (condition.ChangesCondition)
            {
                FirearmItemStateSnapshot commit = Transition(firearm.Weapon, expected, condition.After);
                Firing.BrokenSequenceSuppressionRuntime.OnCommittedDegradation(caster, firearm.Weapon);
                FirearmConditionTopNotification.PublishAfterCommittedDegradation(caster.CharacterName,
                    commit.ItemDisplayName, condition.Before.Condition, condition.After.Condition, "dragon's breath misfire");
            }
            FirearmExplosionDecision explosion = Explosions.Evaluate(condition);
            if (explosion.ShouldApply)
            {
                // The explosion pipeline correlates by attack roll; the cone has none, so one unfired roll and its weapon
                // attack name the exact wielder and item for this single misfire.
                var source = new RuleAttackWithWeapon(caster, caster, firearm.Weapon, 0);
                // The committed infusion goes with the misfire's consequences (a transferred non-chemist contribution).
                GunChemistRuntime.MarkLiveProvenance(source, infusion);
                var correlation = new RuleAttackRoll(caster, caster, firearm.Weapon, 0) { RuleAttackWithWeapon = source };
                FirearmExplosionRuntime.Apply(correlation, firearm.Weapon, caster,
                    firearm.Firearm.Repository.RepositoryIdentity, firearm.Definition.MisfireBurstRadiusFeet,
                    firearm.Firearm.ItemDisplayName);
            }
        }

        private static FirearmItemStateSnapshot Transition(ItemEntityWeapon weapon, FirearmState expected, FirearmState replacement)
        {
            return FirearmRuntimeState.Service.Transition(weapon, current =>
            {
                if (current != expected) throw new InvalidOperationException("The Blunderbuss changed during Dragon's Breath.");
                return replacement;
            });
        }

        private static string Name(UnitEntityData unit) { return unit == null ? "Someone" : unit.CharacterName; }
    }
}
