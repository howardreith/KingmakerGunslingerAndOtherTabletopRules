using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using Newtonsoft.Json;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>The installed getter adds seven feet of Huge owner reach to
    /// each private 15-foot melee type. Values at or below ten feet instead
    /// pass through its four-foot allowance, so the type cannot represent an
    /// effective 15 feet alone. Correct only these four owned melee items;
    /// rock, bow, Ettin and every campaign weapon keep native range.</summary>
    [HarmonyPatch(typeof(ItemEntityWeapon), "get_AttackRange")]
    internal static class SummonSprint29HugeMeleeReach
    {
        private static void Postfix(ItemEntityWeapon __instance,
            ref Feet __result)
        {
            UnitEntityData owner = __instance?.Wielder?.Unit;
            // Reading a blueprint's name allocates, and every range query of
            // every wielder comes here. The names decide for these two only.
            string guid = owner?.Blueprint?.AssetGuid;
            if (guid != SummonReachRepresentation4.CloudGiantOwner &&
                guid != SummonReachRepresentation4.StormGiantOwner) return;
            string item = __instance?.Blueprint?.name;
            if (owner?.Blueprint == null || item == null) return;
            ModContext context;
            if (!ModContext.TryGet(out context) ||
                context.FeatureModules?.Active?.ExpandedSummoning != true)
                return;
            string unit = owner.Blueprint.name;
            bool cloud = unit == "KMG_Summoning_Unit_CloudGiant" &&
                (item == "KMG_Summoning_Giant_Sprint29_CloudMorningstar4d6" ||
                 item == "KMG_Summoning_Giant_CloudSlam2d6");
            bool storm = unit == "KMG_Summoning_Unit_StormGiant" &&
                (item == "KMG_Summoning_Giant_Sprint29_StormGreatsword4d6" ||
                 item == "KMG_Summoning_Giant_Sprint29_StormSlam2d6");
            if (cloud || storm) __result = new Feet(15);
        }
    }

    /// <summary>Exact project rock accuracy and live damage, plus the alternate
    /// slam's plain Strength contribution. Manufactured weapons retain their
    /// ordinary native two-handed calculation.</summary>
    [Serializable]
    public sealed class SummonGiantRockAttack :
        RuleInitiatorLogicComponent<RuleCalculateWeaponStats>,
        IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>
    {
        public BlueprintUnit OwningBlueprint;
        public BlueprintItemWeapon Rock;
        public BlueprintItemWeapon Slam;

        public void OnEventAboutToTrigger(
            RuleCalculateAttackBonusWithoutTarget evt)
        {
            UnitEntityData owner = Owner == null ? null : Owner.Unit;
            if (evt == null || owner == null ||
                !ReferenceEquals(owner.Blueprint, OwningBlueprint) ||
                !ReferenceEquals(evt.Initiator, owner) || evt.Weapon == null ||
                !ReferenceEquals(evt.Weapon.Blueprint, Rock))
                return;
            evt.AddBonus(GiantHumanoidRulesPolicy.RacialRockAttackBonus, Fact);
        }

        public void OnEventDidTrigger(
            RuleCalculateAttackBonusWithoutTarget evt) { }

        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            UnitEntityData owner = Owner == null ? null : Owner.Unit;
            if (evt == null || owner == null || evt.Target == null ||
                !ReferenceEquals(owner.Blueprint, OwningBlueprint) ||
                !ReferenceEquals(evt.Initiator, owner) || evt.Weapon == null ||
                !ReferenceEquals(evt.Weapon.Blueprint, Rock))
                return;
            string key = SummonGiantFullAttackSequence.GiantKey(owner);
            if (key == null) return;
            float edgeMeters = Math.Max(0f, owner.DistanceTo(evt.Target) -
                owner.Corpulence - evt.Target.Corpulence);
            int penalty = GiantHumanoidRulesPolicy.RockRangePenalty(
                GiantHumanoidRulesPolicy.RockRangeIncrementFeet(key),
                edgeMeters);
            if (penalty != 0) evt.AddBonus(penalty, Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }

        public override void OnEventAboutToTrigger(
            RuleCalculateWeaponStats evt) { }

        public override void OnEventDidTrigger(
            RuleCalculateWeaponStats evt)
        {
            UnitEntityData owner = Owner == null ? null : Owner.Unit;
            if (evt == null || owner == null ||
                !ReferenceEquals(owner.Blueprint, OwningBlueprint) ||
                !ReferenceEquals(evt.Initiator, owner) || evt.Weapon == null ||
                evt.DamageDescription == null ||
                evt.DamageDescription.Count == 0)
                return;
            bool rock = ReferenceEquals(evt.Weapon.Blueprint, Rock);
            bool slam = ReferenceEquals(evt.Weapon.Blueprint, Slam);
            if (!rock && !slam) return;
            int strength = owner.Descriptor.Stats.Strength.Bonus;
            int native = evt.DamageBonusStat == StatType.Strength ?
                (strength > 0 ?
                    (int)(strength * evt.DamageBonusStatMultiplier) :
                    strength) : 0;
            int desired = rock ?
                GiantHumanoidRulesPolicy.OneAndHalfStrength(strength) :
                strength;
            int correction = desired - native;
            if (correction == 0) return;
            var row = evt.DamageDescription[0];
            row.Bonus += correction;
            evt.DamageDescription[0] = row;
        }
    }

    /// <summary>Storm's printed composite longbow is rated for +14 Strength.
    /// Native bow damage follows current Strength; this exact owner clamps
    /// the contribution to the weapon's fixed rating and leaves masterwork
    /// accuracy, feat damage and every other bow alone.</summary>
    [Serializable]
    public sealed class SummonStormCompositeBowRating :
        RuleInitiatorLogicComponent<RuleCalculateWeaponStats>,
        IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>
    {
        public BlueprintUnit OwningBlueprint;
        public BlueprintItemWeapon Bow;
        public int StrengthRating;

        public void OnEventAboutToTrigger(
            RuleCalculateAttackBonusWithoutTarget evt)
        {
            UnitEntityData owner = Owner == null ? null : Owner.Unit;
            if (evt == null || owner == null || Fact == null || !Fact.Active ||
                !ReferenceEquals(owner.Blueprint, OwningBlueprint) ||
                !ReferenceEquals(evt.Initiator, owner) || evt.Weapon == null ||
                !ReferenceEquals(evt.Weapon.Blueprint, Bow) ||
                StrengthRating < 0) return;
            // A fixed-rating composite bow never increases its printed
            // damage when Strength rises. A weakened archer still incurs
            // the native tabletop -2 attack penalty below the rating.
            if (owner.Descriptor.Stats.Strength.Bonus < StrengthRating)
                evt.AddBonus(-2, Fact);
        }

        public void OnEventDidTrigger(
            RuleCalculateAttackBonusWithoutTarget evt) { }

        public override void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { }

        public override void OnEventDidTrigger(RuleCalculateWeaponStats evt)
        {
            UnitEntityData owner = Owner == null ? null : Owner.Unit;
            if (evt == null || owner == null || Fact == null || !Fact.Active ||
                !ReferenceEquals(owner.Blueprint, OwningBlueprint) ||
                !ReferenceEquals(evt.Initiator, owner) || evt.Weapon == null ||
                !ReferenceEquals(evt.Weapon.Blueprint, Bow) ||
                evt.DamageDescription == null || evt.DamageDescription.Count == 0 ||
                StrengthRating < 0 || evt.DamageBonusStat != StatType.Strength)
                return;
            int strength = owner.Descriptor.Stats.Strength.Bonus;
            int native = strength > 0 ?
                (int)(strength * evt.DamageBonusStatMultiplier) : strength;
            int desired = Math.Min(strength, StrengthRating);
            int correction = desired - native;
            if (correction == 0) return;
            var row = evt.DamageDescription[0];
            row.Bonus += correction;
            evt.DamageDescription[0] = row;
        }
    }

    /// <summary>Only Ettin's own second arm receives full Strength damage.
    /// The unit's full-attack list is governed separately, so this does not
    /// duplicate a standard action, opportunity attack or ranged command.</summary>
    [Serializable]
    public sealed class SummonEttinOffhandStrength :
        RuleInitiatorLogicComponent<RuleCalculateWeaponStats>
    {
        public BlueprintUnit OwningBlueprint;
        public BlueprintItemWeapon OffhandFlail;
        public BlueprintItemWeapon OffhandJavelin;

        public override void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { }

        public override void OnEventDidTrigger(RuleCalculateWeaponStats evt)
        {
            UnitEntityData owner = Owner == null ? null : Owner.Unit;
            if (evt == null || owner == null || Fact == null || !Fact.Active ||
                !ReferenceEquals(owner.Blueprint, OwningBlueprint) ||
                !ReferenceEquals(evt.Initiator, owner) || evt.Weapon == null ||
                (!ReferenceEquals(evt.Weapon.Blueprint, OffhandFlail) &&
                 !ReferenceEquals(evt.Weapon.Blueprint, OffhandJavelin)) ||
                evt.DamageDescription == null || evt.DamageDescription.Count == 0 ||
                evt.DamageBonusStat != StatType.Strength)
                return;
            int strength = owner.Descriptor.Stats.Strength.Bonus;
            int native = strength > 0 ?
                (int)(strength * evt.DamageBonusStatMultiplier) : strength;
            int correction = strength - native;
            if (correction == 0) return;
            var row = evt.DamageDescription[0];
            row.Bonus += correction;
            evt.DamageDescription[0] = row;
        }
    }

    /// <summary>Kingmaker applies its ordinary -6/-10 two-weapon penalties
    /// to this Ettin's paired one-handed flails and thrown javelins. Superior
    /// Two-Weapon Fighting removes those penalties for the exact active
    /// private pair. A lost hand or unrelated item receives no correction.</summary>
    [Serializable]
    public sealed class SummonEttinSuperiorTwoWeaponAccuracy :
        RuleInitiatorLogicComponent<RuleCalculateAttackBonusWithoutTarget>
    {
        public BlueprintUnit OwningBlueprint;
        public BlueprintItemWeapon MainFlail;
        public BlueprintItemWeapon OffhandFlail;
        public BlueprintItemWeapon MainJavelin;
        public BlueprintItemWeapon OffhandJavelin;

        public override void OnEventAboutToTrigger(
            RuleCalculateAttackBonusWithoutTarget evt)
        {
            UnitEntityData owner = Owner == null ? null : Owner.Unit;
            if (evt == null || owner == null || Fact == null || !Fact.Active ||
                !ReferenceEquals(owner.Blueprint, OwningBlueprint) ||
                !ReferenceEquals(evt.Initiator, owner) ||
                owner.Body == null || evt.Weapon == null)
                return;
            ItemEntityWeapon main = owner.Body.PrimaryHand == null ? null :
                owner.Body.PrimaryHand.MaybeWeapon;
            ItemEntityWeapon off = owner.Body.SecondaryHand == null ? null :
                owner.Body.SecondaryHand.MaybeWeapon;
            // Native Disarm temporarily disables the primary hand without
            // removing its item. The paired correction belongs only to two
            // usable weapons; leave the remaining arm to native accounting.
            if (owner.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance
                    .SystemMechanics.DisarmMainHandBuff) != null)
                return;
            bool flails = main != null && off != null &&
                ReferenceEquals(main.Blueprint, MainFlail) &&
                ReferenceEquals(off.Blueprint, OffhandFlail);
            bool javelins = main != null && off != null &&
                ReferenceEquals(main.Blueprint, MainJavelin) &&
                ReferenceEquals(off.Blueprint, OffhandJavelin);
            if (!flails && !javelins) return;
            if (ReferenceEquals(evt.Weapon, main)) evt.AddBonus(6, Fact);
            else if (ReferenceEquals(evt.Weapon, off)) evt.AddBonus(10, Fact);
        }

        public override void OnEventDidTrigger(
            RuleCalculateAttackBonusWithoutTarget evt) { }
    }

    /// <summary>Ettin's superior two-weapon routine is a full attack only.
    /// Each equipped arm gets its own normal BAB pair with no ordinary TWF
    /// penalties. A thrown javelin set gets one attack per arm. Missing arms
    /// or one disarmed hand fall back to the weapon that remains equipped.</summary>
    [HarmonyPatch(typeof(UnitAttack), "CreateFullAttack")]
    internal static class SummonEttinFullAttackSequence
    {
        private static void Postfix(UnitAttack __instance,
            List<AttackHandInfo> __result)
        {
            UnitEntityData owner = __instance == null ? null :
                __instance.Executor;
            if (owner == null || owner.Blueprint == null || __result == null ||
                __instance.IsCharge || owner.Blueprint.name !=
                    "KMG_Summoning_Unit_Ettin" || owner.Body == null)
                return;
            ItemEntityWeapon main = owner.Body.PrimaryHand == null ? null :
                owner.Body.PrimaryHand.MaybeWeapon;
            ItemEntityWeapon off = owner.Body.SecondaryHand == null ? null :
                owner.Body.SecondaryHand.MaybeWeapon;
            bool mainDisarmed = owner.Descriptor.Buffs.GetBuff(
                BlueprintRoot.Instance.SystemMechanics.DisarmMainHandBuff)
                != null;
            bool mainFlail = main != null && main.Blueprint != null &&
                !mainDisarmed &&
                main.Blueprint.name ==
                    "KMG_Summoning_Giant_Sprint29_EttinMainFlail2d6";
            bool mainJavelin = main != null && main.Blueprint != null &&
                !mainDisarmed &&
                main.Blueprint.name ==
                    "KMG_Summoning_Giant_Sprint29_EttinMainJavelin1d8";
            bool offFlail = off != null && off.Blueprint != null &&
                off.Blueprint.name ==
                    "KMG_Summoning_Giant_Sprint29_EttinOffFlail2d6";
            bool offJavelin = off != null && off.Blueprint != null &&
                off.Blueprint.name ==
                    "KMG_Summoning_Giant_Sprint29_EttinOffJavelin1d8";
            if (!mainFlail && !mainJavelin && !offFlail && !offJavelin)
                return;
            __result.Clear();
            if (mainFlail || mainJavelin)
            {
                __result.Add(new AttackHandInfo(owner.Body.PrimaryHand, 0, 0));
                if (mainFlail)
                    __result.Add(new AttackHandInfo(owner.Body.PrimaryHand,
                        -5, 1));
            }
            if (offFlail || offJavelin)
            {
                __result.Add(new AttackHandInfo(owner.Body.SecondaryHand, 0, 0));
                if (offFlail)
                    __result.Add(new AttackHandInfo(owner.Body.SecondaryHand,
                        -5, 1));
            }
        }
    }

    /// <summary>Only the three project giant units have their native full
    /// attack list adjusted. An armed or rock-wielding giant does not also
    /// swing its two-slam alternative. Stone prepares a second rock through
    /// its printed Quick Draw routine; Hill and Fire throw one.</summary>
    [HarmonyPatch(typeof(UnitAttack), "CreateFullAttack")]
    internal static class SummonGiantFullAttackSequence
    {
        private static void Postfix(UnitAttack __instance,
            List<AttackHandInfo> __result)
        {
            if (__instance == null || __result == null) return;
            UnitEntityData owner = __instance.Executor;
            string key = GiantKey(owner);
            if (key == null || owner.Body == null ||
                owner.Body.PrimaryHand == null)
                return;
            ItemEntityWeapon active = owner.Body.PrimaryHand.MaybeWeapon;
            if (active == null || active.Blueprint == null) return;
            bool isSlam = active.Blueprint.name ==
                "KMG_Summoning_Giant_Slam1d8" ||
                active.Blueprint.name == "KMG_Summoning_Giant_CloudSlam2d6" ||
                active.Blueprint.name ==
                    "KMG_Summoning_Giant_Sprint29_StormSlam2d6";
            if (isSlam) return;
            // The engine equips EmptyHandWeapon as the secondary natural
            // hand even beside a manufactured primary. The adult giants'
            // slam pair is an alternative routine, never an extra offhand
            // attack with morningstar, greatsword, bow or rock.
            if (key == GiantHumanoidRulesPolicy.Cloud ||
                key == GiantHumanoidRulesPolicy.Storm)
            {
                ItemEntityWeapon secondary = owner.Body.SecondaryHand == null
                    ? null : owner.Body.SecondaryHand.MaybeWeapon;
                string expected = key == GiantHumanoidRulesPolicy.Cloud
                    ? "KMG_Summoning_Giant_CloudSlam2d6"
                    : "KMG_Summoning_Giant_Sprint29_StormSlam2d6";
                if (secondary != null && secondary.Blueprint != null &&
                    secondary.Blueprint.name == expected)
                    __result.RemoveAll(info => info != null &&
                        ReferenceEquals(info.Hand, owner.Body.SecondaryHand));
            }
            var limbs = owner.Body.AdditionalLimbs;
            if (limbs != null)
                __result.RemoveAll(info => info != null &&
                    limbs.Contains(info.Hand));
            bool rock = active.Blueprint.name ==
                "KMG_Summoning_Giant_" +
                    (key == GiantHumanoidRulesPolicy.Hill ? "Hill" :
                     key == GiantHumanoidRulesPolicy.Stone ? "Stone" :
                     key == GiantHumanoidRulesPolicy.Fire ? "Fire" :
                     "Cloud") + (key == GiantHumanoidRulesPolicy.Cloud ?
                         "Rock2d6" : "Rock1d8");
            if (!rock) return;
            var shots = __result.Where(info => info != null &&
                ReferenceEquals(info.Hand, owner.Body.PrimaryHand)).ToArray();
            if (shots.Length == 0) return;
            // A charge and a single attack never gain a second throw.
            if (__instance.IsCharge) return;
            int allowed = GiantHumanoidRulesPolicy.RockFullAttackCount(key);
            if (shots.Length > allowed)
            {
                foreach (AttackHandInfo extra in shots.Skip(allowed))
                    __result.Remove(extra);
            }
            else if (allowed == 2 && shots.Length == 1)
            {
                AttackHandInfo first = shots[0];
                __result.Add(new AttackHandInfo(first.Hand,
                    first.AttackBonusPenalty + 5,
                    first.AttackNumber + 1));
            }
        }

        internal static string GiantKey(UnitEntityData owner)
        {
            string name = owner == null || owner.Blueprint == null ?
                null : owner.Blueprint.name;
            if (name == "KMG_Summoning_Unit_HillGiant")
                return GiantHumanoidRulesPolicy.Hill;
            if (name == "KMG_Summoning_Unit_StoneGiant")
                return GiantHumanoidRulesPolicy.Stone;
            if (name == "KMG_Summoning_Unit_FireGiant")
                return GiantHumanoidRulesPolicy.Fire;
            if (name == "KMG_Summoning_Unit_CloudGiant")
                return GiantHumanoidRulesPolicy.Cloud;
            if (name == "KMG_Summoning_Unit_StormGiant")
                return GiantHumanoidRulesPolicy.Storm;
            return null;
        }
    }

    /// <summary>Kingmaker's AttackRange is a hard UnitAttack approach radius.
    /// For only the three exact project rocks, keep its displayed 120/180-foot
    /// increment but let native command/LOS acquisition reach five increments.
    /// The exact-owner rule handler above applies -2 for each later increment.
    /// All other weapons retain the installed engine's range convention.</summary>
    [HarmonyPatch(typeof(UnitAttack), "GetApproachRadius")]
    internal static class SummonGiantRockMaximumRange
    {
        private static void Postfix(UnitAttack __instance, ref float __result)
        {
            UnitEntityData owner = __instance == null ? null :
                __instance.Executor;
            string key = SummonGiantFullAttackSequence.GiantKey(owner);
            if (key == null || key == GiantHumanoidRulesPolicy.Storm ||
                owner.Body == null ||
                owner.Body.PrimaryHand == null) return;
            ItemEntityWeapon active = owner.Body.PrimaryHand.MaybeWeapon;
            string token = key == GiantHumanoidRulesPolicy.Hill ? "Hill" :
                key == GiantHumanoidRulesPolicy.Stone ? "Stone" :
                key == GiantHumanoidRulesPolicy.Fire ? "Fire" : "Cloud";
            if (active == null || active.Blueprint == null ||
                active.Blueprint.name !=
                    "KMG_Summoning_Giant_" + token +
                        (key == GiantHumanoidRulesPolicy.Cloud ?
                            "Rock2d6" : "Rock1d8"))
                return;
            UnitEntityData target = __instance.Target;
            if (target == null) return;
            // ItemEntityWeapon.AttackRange adds the engine's four-foot
            // allowance to the BlueprintWeaponType range. Replace that
            // allowance for these three exact rocks so the fifth printed
            // increment is the actual command boundary.
            __result = owner.Corpulence + target.Corpulence +
                new Feet(GiantHumanoidRulesPolicy.
                    RockMaximumRangeFeet(key)).Meters;
        }
    }

    /// <summary>Save-owned record of this unit's one rock catch attempt per round.</summary>
    [Serializable]
    public sealed class UnitPartSummonGiantRockCatch : UnitPart
    {
        // Native UnitPart serialization preserves the spent round across a
        // Working-save reload of this exact summon. No global actor state is kept.
        [JsonProperty] private long _lastRound = long.MinValue;

        internal bool TrySpend(long round)
        {
            lock (this)
            {
                if (_lastRound == round) return false;
                _lastRound = round;
                return true;
            }
        }

        internal long LastRound { get { return _lastRound; } }
    }

    /// <summary>A target-side, once-per-round automatic defensive choice.
    /// The native attack has already rolled but has not resolved weapon
    /// damage. Only a would-hit legal rock can prompt a native Reflex save;
    /// on success the stored attack result becomes a miss before damage.</summary>
    [Serializable]
    public sealed class SummonGiantRockCatch :
        OwnedGameLogicComponent<UnitDescriptor>,
        ITargetRulebookHandler<RuleAttackRoll>
    {
        private static readonly FieldInfo ResultField =
            typeof(RuleAttackRoll).GetField("<Result>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly object Sync = new object();
        private static readonly List<string> Outcomes = new List<string>();

        public BlueprintUnit OwningBlueprint;
        public bool ImprovedStoneCatch;

        internal static IReadOnlyList<string> ObservedOutcomes
        { get { lock (Sync) { return Outcomes.ToArray(); } } }
        internal static void ClearOutcomes()
        { lock (Sync) { Outcomes.Clear(); } }

        public void OnEventAboutToTrigger(RuleAttackRoll evt) { }

        public void OnEventDidTrigger(RuleAttackRoll evt)
        {
            UnitEntityData target = Owner == null ? null : Owner.Unit;
            if (evt == null || target == null ||
                !ReferenceEquals(target.Blueprint, OwningBlueprint) ||
                !ReferenceEquals(evt.Target, target) || !evt.IsHit ||
                evt.IsTargetFlatFooted || target.Descriptor.State.IsHelpless ||
                evt.Weapon == null || evt.Weapon.Blueprint == null ||
                !IsEligibleRock(evt.Weapon.Blueprint) ||
                evt.Initiator == null || target.Memory == null ||
                !target.Memory.ContainsVisible(evt.Initiator) ||
                ReferenceEquals(evt.Initiator, target) ||
                ResultField == null)
                return;
            Size size;
            if (!ProjectileSize(evt.Initiator, out size)) return;
            long round = ContextActionUngulateTrample.CurrentRound();
            if (!target.Ensure<UnitPartSummonGiantRockCatch>()
                .TrySpend(round)) return;
            int enhancement = Math.Max(0,
                GameHelper.GetItemEnhancementBonus(evt.Weapon));
            int dc = GiantHumanoidRulesPolicy.CatchDifficultyClass(
                size.ToString(), enhancement);
            // The +4 is only on Stone's catch check; no Reflex save changes.
            var save = new RuleSavingThrow(target, SavingThrowType.Reflex,
                dc - (ImprovedStoneCatch ?
                    GiantHumanoidRulesPolicy.StoneRockCatchBonus : 0));
            Rulebook.Trigger(save);
            if (save.IsPassed)
                ResultField.SetValue(evt, AttackResult.Miss);
            lock (Sync)
            {
                if (Outcomes.Count >= 128) Outcomes.RemoveAt(0);
                Outcomes.Add(target.UniqueId + ":round=" + round +
                    ";dc=" + dc + ";stone=" + ImprovedStoneCatch +
                    ";save=" + save.IsPassed + ";result=" + evt.Result);
            }
        }

        private static bool IsEligibleRock(BlueprintItemWeapon weapon)
        {
            if (weapon == null || weapon.Type == null ||
                !weapon.IsNatural || weapon.AttackType != AttackType.Ranged)
                return false;
            string type = weapon.Type.name;
            return type == "RockThrow" ||
                type == "KMG_Summoning_Giant_HillRockType" ||
                type == "KMG_Summoning_Giant_StoneRockType" ||
                type == "KMG_Summoning_Giant_FireRockType" ||
                type == "KMG_Summoning_Giant_CloudRockType";
        }

        private static bool ProjectileSize(UnitEntityData thrower, out Size size)
        {
            size = Size.Small;
            if (thrower == null || thrower.Descriptor == null) return false;
            switch (thrower.Descriptor.State.Size)
            {
                case Size.Large: size = Size.Small; return true;
                case Size.Huge: size = Size.Medium; return true;
                case Size.Gargantuan: size = Size.Large; return true;
                default: return false;
            }
        }
    }
}
