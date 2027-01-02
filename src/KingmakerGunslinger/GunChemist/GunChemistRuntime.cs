using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Kingmaker adapter for the Gun Chemist's alchemical ordnance: character queries, the item-owned infusion carrier,
    /// the infused-reload participant, and the per-shot snapshot that the resolved attack delivers once.
    /// </summary>
    internal static class GunChemistRuntime
    {
        private static GunChemistBlueprintSet _set;
        private static long _infusedReloads, _liveDischarges, _withheld, _deliveries, _consumedWithoutHit;
        private static string _lastDelivery;

        /// <summary>Read-only observation counters for diagnostics and native evidence.</summary>
        internal static long InfusedReloads { get { return System.Threading.Interlocked.Read(ref _infusedReloads); } }
        internal static long LiveDischarges { get { return System.Threading.Interlocked.Read(ref _liveDischarges); } }
        internal static long WithheldShots { get { return System.Threading.Interlocked.Read(ref _withheld); } }
        internal static long Deliveries { get { return System.Threading.Interlocked.Read(ref _deliveries); } }
        internal static long ConsumedWithoutHit { get { return System.Threading.Interlocked.Read(ref _consumedWithoutHit); } }
        internal static string LastDelivery { get { return _lastDelivery; } }

        internal static GunChemistBlueprintSet Blueprints { get { return _set; } }

        internal static void Configure(GunChemistBlueprintSet set)
        {
            if (set == null) throw new ArgumentNullException("set");
            if (_set != null && !ReferenceEquals(_set, set))
                throw new InvalidOperationException("Gun Chemist runtime was already configured in this process.");
            set.Registration.Assign(_set, previous => _set = previous, set);
        }

        // ---- Character queries ----

        /// <summary>The permanent Gun Chemist class grant (Alchemical Ordnance), independent of uses left.</summary>
        internal static bool IsClearMisfire(Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility ability)
        {
            GunChemistBlueprintSet set = _set;
            return ability != null && set != null && ReferenceEquals(ability, set.ClearMisfire);
        }

        internal static bool IsGunChemist(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            return unit != null && set != null && unit.HasFact(set.Ordnance);
        }

        internal static int AlchemistLevel(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            return unit == null || set == null || unit.Progression == null ? 0 :
                unit.Progression.GetClassLevel(set.AlchemistClass);
        }

        internal static int IntelligenceModifier(UnitDescriptor unit)
        {
            return unit == null || unit.Stats == null ? 0 : unit.Stats.Intelligence.Bonus;
        }

        internal static int UsesRemaining(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            if (!IsGunChemist(unit)) return 0;
            return Math.Max(0, unit.Resources.GetResourceAmount(set.Resource));
        }

        internal static decimal GameSeconds()
        {
            Game game = Game.Instance;
            return game == null || game.TimeController == null ? 0L :
                game.TimeController.GameTime.Ticks / (decimal)TimeSpan.TicksPerSecond;
        }

        // ---- Intent ----

        internal static ActivatableAbility IntentToggle(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            if (unit == null || set == null || unit.ActivatableAbilities == null) return null;
            ActivatableAbility[] matches = unit.ActivatableAbilities.Enumerable
                .Where(value => value != null && ReferenceEquals(value.Blueprint, set.InfuseNextReload)).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        internal static bool IntentArmed(UnitDescriptor unit)
        {
            try
            {
                ActivatableAbility toggle = IntentToggle(unit);
                return toggle != null && toggle.IsOn;
            }
            catch (Exception)
            {
                // A partially hydrated unit never spends ordnance.
                return false;
            }
        }

        internal static void ReconcileModes(UnitDescriptor unit, bool legacy = false)
        {
            if (_set == null || unit == null || unit.ActivatableAbilities == null) return;
            var basic = IntentToggle(unit);
            var full = FullAttackToggle(unit);
            bool empty = legacy || !IsGunChemist(unit) || UsesRemaining(unit) == 0;
            if (full != null && full.IsOn && (empty || !HasFastOrdnance(unit)))
            {
                full.IsOn = false;
                if (!legacy && UsesRemaining(unit) == 0)
                    Log("fast-ordnance.full-attack-exhausted", "unit=" + unit.CharacterName);
            }
            if (basic != null && basic.IsOn && (empty || (full != null && full.IsOn))) basic.IsOn = false;
        }

        internal static ReloadOccasion Occasion(UnitDescriptor caster, ItemEntityWeapon weapon, AbilityData ability,
            Kingmaker.UnitLogic.Abilities.AbilityExecutionContext context = null)
        {
            return Firing.EmptyFirearmAttackCommandPatch.Purpose(context, caster, weapon, ability);
        }

        private static InfusionMode Preference(UnitDescriptor unit)
        {
            return InfuseFullAttackArmed(unit) ? InfusionMode.FullAttack :
                IntentArmed(unit) ? InfusionMode.NextReload : InfusionMode.None;
        }

        // Both callers supply the earned full order before its first step. A previous
        // command's spent allowance can never start a new Fast Ordnance chain.
        internal static Firing.OrdnanceBudget Budget(UnitEntityData actor, ItemEntityWeapon main, ItemEntityWeapon off)
        {
            if (_set == null) return default(Firing.OrdnanceBudget);
            return new Firing.OrdnanceBudget(PreviewLayer(main) != null, PreviewLayer(off) != null,
                UsedAllowance(actor), HasFastOrdnance(actor.Descriptor), false, Preference(actor.Descriptor),
                UsesRemaining(actor.Descriptor), Purchased(actor.Descriptor))
            {
                PrimarySecondPaid = SecondRoundInfused(main), SecondarySecondPaid = SecondRoundInfused(off)
            };
        }

        /// <summary>Whether the round that stays in a double-barreled firearm after its next shot is infused.</summary>
        private static bool SecondRoundInfused(ItemEntityWeapon weapon)
        {
            return LiveInfusions(weapon) > (PreviewLayer(weapon) != null ? 1 : 0);
        }

        /// <summary>The live infusions of this firearm's loaded rounds. Reads only.</summary>
        internal static int LiveInfusions(ItemEntityWeapon weapon)
        {
            if (_set == null || weapon == null) return 0;
            return Carrier.All.Count(barrel => barrel.Layers(weapon).Length != 0 &&
                !Firearms.FirearmRuntimeState.IsBarrelEmpty(weapon, barrel.Barrel) && Preview(barrel, weapon) != null);
        }

        internal static bool InfusedShotSpent(UnitEntityData wielder) { return _set != null && UsedAllowance(wielder); }

        /// <summary>The infusion of one named barrel, decided before its shot (Fire Both Barrels).</summary>
        internal static OrdnanceDischargeEvaluation EvaluateBarrel(UnitEntityData wielder, ItemEntityWeapon weapon, int barrel)
        {
            if (_set == null || wielder == null || weapon == null) return null;
            DropRespeccedCreatorLayer(weapon);
            return OrdnanceInfusionService.Evaluate(Carrier.Of(barrel), weapon, GameSeconds(), UsedAllowance(wielder), false);
        }

        // Tooltip forecast for an explicit reload of an empty firearm. It reads the
        // same purchase window and pool as PrepareReload and changes neither.
        internal static bool NextReloadBuys(UnitEntityData actor)
        {
            if (_set == null || actor == null || !IsGunChemist(actor.Descriptor)) return false;
            return Firing.OrdnanceBudget.NextReloadBuys(Budget(actor, null, null));
        }

        /// <summary>
        /// Whether a single shot made right after an automatic reload would be allowed: the reload may buy an infusion, and
        /// one infused shot a round is the wielder's limit. Reads only.
        /// </summary>
        internal static bool CanFireAfterAutomaticReload(UnitEntityData actor)
        {
            return !NextReloadBuys(actor) || !UsedAllowance(actor);
        }

        // Attack preparation only. Explicit reload commands are allowed
        // to load and hold a paid round regardless of the firing marker.
        internal static bool CanFireAfterReload(Kingmaker.UnitLogic.Commands.UnitAttack command)
        {
            if (!UsedAllowance(command.Executor)) return true;
            var budget = Budget(command.Executor, null, null);
            budget.Repeat = MayRepeat(command, ActiveSequence(command, command.Target));
            return budget.TryShot(true, false, command.GetAttackIndex());
        }

        internal static bool CanFirePlanned(Kingmaker.UnitLogic.Commands.UnitAttack attack, ItemEntityWeapon item)
        {
            var sequence = ActiveSequence(attack, attack.Target);
            return PreviewLayer(item) == null || !UsedAllowance(attack.Executor) ||
                MayRepeat(attack, sequence);
        }

        /// <summary>
        /// Prepares the reload of one exact item by this caster. Any leftover layer on an empty item is dropped first (it
        /// cannot describe a round that is no longer there). Returns the participant to pass to the reload transaction, or
        /// null for an ordinary reload.
        /// </summary>
        internal static GunChemistReloadPlan PrepareReload(UnitDescriptor caster, ItemEntityWeapon weapon, Firearms.FirearmState before,
            ReloadOccasion occasion, Firing.AttackReload demand)
        {
            GunChemistBlueprintSet set = _set;
            if (set == null || caster == null || weapon == null) return GunChemistReloadPlan.Ordinary;
            bool dropped = false;
            foreach (Carrier barrel in Carrier.All)
                dropped |= OrdnanceInfusionService.DropStaleLayerBeforeLoad(barrel, weapon, before.IsBarrelEmpty(barrel.Barrel));
            if (dropped)
                Log("reload.stale-layer-dropped", "item=" + weapon.Blueprint.name +
                    ";a leftover infusion layer on an empty firearm was dropped before loading");
            if (demand != null && !demand.Valid(caster.Unit, weapon))
                return GunChemistReloadPlan.Ordinary;
            var mode = Preference(caster);
            var fullAttack = demand != null && occasion == ReloadOccasion.Inline ? demand.Command : null;
            // AttackReload.Valid already checked command, target, ordinal, hand,
            // weapon and supplies. Basic does not require the Fast tracker.
            bool fast = HasFastOrdnance(caster);
            bool currentStep = fullAttack != null && fullAttack.IsFullAttack &&
                (!fast || ActiveSequence(fullAttack, fullAttack.Target) != null);
            bool viaFullAttack = fullAttack != null;
            if (viaFullAttack && (!ReferenceEquals(fullAttack.PlannedAttack.Weapon, weapon) ||
                !Firing.DualFirearmAttackRuntime.AutoUseReload(caster.Unit))) return GunChemistReloadPlan.Ordinary;
            bool buy = InfuseFullAttackPolicy.ShouldBuy(mode, occasion, fast, currentStep, Purchased(caster));
            if (mode != InfusionMode.None && IsGunChemist(caster))
                Log("reload.infusion-decision", "unit=" + caster.Unit.UniqueId + ";occasion=" + occasion +
                    ";mode=" + mode + ";buy=" + buy + ";purchased=" + Purchased(caster) +
                    ";fired=" + UsedAllowance(caster.Unit) + ";target=" + fullAttack?.Target?.UniqueId);
            OrdnanceReloadChoice choice = OrdnanceReloadPolicy.Decide(IsGunChemist(caster), buy, UsesRemaining(caster));
            if (choice != OrdnanceReloadChoice.Infuse)
                return new GunChemistReloadPlan(choice, null, caster, viaFullAttack ? fullAttack : null);
            OrdnanceInfusionRecord record = OrdnanceInfusionRecord.Create(caster.Unit.UniqueId, AlchemistLevel(caster),
                IntelligenceModifier(caster), ArmedModifier(caster), RiderFlagsOf(caster), GameSeconds(),
                OrdnanceBombBonusRuntime.Capture(caster));
            return new GunChemistReloadPlan(choice, new OrdnanceInfusionAttachment(Carrier.Of(before.BarrelToLoad), weapon, record,
                new Uses(caster), caster.Unit), caster, viaFullAttack ? fullAttack : null);
        }

        // Called after both the ammunition and ordnance participants have settled.
        internal static void AfterReload(GunChemistReloadPlan plan, FirearmReloadResult result)
        {
            if (plan == null || plan.Caster == null || plan.Choice == OrdnanceReloadChoice.Ordinary) return;
            // The first paid reload starts the shared purchase window even if a prior
            // load already fired. Full purchases never move an active deadline.
            if (plan.Attachment != null && result != null && result.Succeeded && result.AttachmentCommitted &&
                !Purchased(plan.Caster))
                plan.Caster.Ensure<UnitPartOrdnancePreference>().PurchaseUntilTicks =
                    Game.Instance.TimeController.GameTime.Ticks + TimeSpan.FromSeconds(OrdnanceLifetimePolicy.SecondsPerRound).Ticks;
            if (plan.FullAttack != null) AfterFullAttackReload(plan, result);
            else if (plan.Attachment != null && result != null && result.Succeeded && result.AttachmentCommitted)
            {
                System.Threading.Interlocked.Increment(ref _infusedReloads);
                Log("reload.infused", "unit=" + plan.Caster.CharacterName + ";usesLeft=" + UsesRemaining(plan.Caster) +
                    ";" + plan.Attachment.Record);
            }
            if (!OrdnanceReloadPolicy.IntentRemainsArmed(plan.Choice, UsesRemaining(plan.Caster)))
                ReconcileModes(plan.Caster);
        }

        // The modifier is captured on the item at reload time.
        internal static int ArmedModifier(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            if (set == null || unit == null || unit.ActivatableAbilities == null) return OrdnanceModifierCodes.Unmodified;
            var armed = new System.Collections.Generic.List<int>();
            foreach (ActivatableAbility ability in unit.ActivatableAbilities.Enumerable)
            {
                int code;
                if (ability != null && ability.IsOn && set.ModifierCodes.TryGetValue(ability.Blueprint, out code))
                    armed.Add(code);
            }
            return StarredModifierPolicy.Applied(armed.ToArray());
        }

        /// <summary>The non-starred discoveries captured with an infusion: Precise Bomb (owned) and Dispelling Bomb (armed,
        /// and compatible with the armed starred modifier).</summary>
        internal static int RiderFlagsOf(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            if (unit == null || set == null) return OrdnanceRiderFlags.None;
            int flags = set.PreciseBomb != null && unit.HasFact(set.PreciseBomb) ? OrdnanceRiderFlags.PreciseBomb : 0;
            int armed = ArmedModifier(unit);
            if (DispellingArmed(unit) && (armed == OrdnanceModifierCodes.Unmodified || DispellingCompatibility.Compatible(armed)))
                flags |= OrdnanceRiderFlags.DispellingBomb;
            return flags;
        }

        internal static bool DispellingArmed(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            return unit != null && set != null && set.DispellingToggle != null && unit.ActivatableAbilities != null &&
                unit.ActivatableAbilities.Enumerable.Any(value => value != null && value.IsOn &&
                    ReferenceEquals(value.Blueprint, set.DispellingToggle));
        }

        /// <summary>The code a starred toggle arms, or -1 for any other activatable.</summary>
        internal static int ModifierCodeOf(ActivatableAbility ability)
        {
            GunChemistBlueprintSet set = _set;
            int code;
            return ability != null && set != null && set.ModifierCodes.TryGetValue(ability.Blueprint, out code) ? code : -1;
        }

        /// <summary>
        /// Starred modifiers exclude each other: switching one on switches every other one off at once. Dispelling Bomb is
        /// independent (review F2): it stays armed with a compatible starred modifier, and it and an incompatible one (Acid,
        /// Explosive, Exploding Bullet) switch each other off.
        /// </summary>
        internal static void OnModifierToggleChanged(ActivatableAbility ability)
        {
            GunChemistBlueprintSet set = _set;
            if (ability == null || ability.Owner == null || set == null) return;
            if (!ability.IsOn) return;
            InfusionMode switchOff = InfusionModePolicy.OtherModeToSwitchOff(
                ReferenceEquals(ability.Blueprint, set.InfuseNextReload),
                set.InfuseFullAttack != null && ReferenceEquals(ability.Blueprint, set.InfuseFullAttack));
            ActivatableAbility otherMode = switchOff == InfusionMode.FullAttack ? FullAttackToggle(ability.Owner) :
                switchOff == InfusionMode.NextReload ? IntentToggle(ability.Owner) : null;
            if (otherMode != null && otherMode.IsOn) otherMode.IsOn = false;
            if (switchOff != InfusionMode.None)
            {
                if (UsesRemaining(ability.Owner) < 1) ability.IsOn = false;
                else ability.Owner.Ensure<UnitPartOrdnancePreference>().Persistent = true;
                return;
            }
            bool isDispelling = set.DispellingToggle != null && ReferenceEquals(ability.Blueprint, set.DispellingToggle);
            int code = ModifierCodeOf(ability);
            if (!isDispelling && code < 0) return;
            foreach (ActivatableAbility other in ability.Owner.ActivatableAbilities.Enumerable.ToArray())
            {
                if (ReferenceEquals(other, ability) || !other.IsOn) continue;
                int otherCode = ModifierCodeOf(other);
                bool otherDispelling = set.DispellingToggle != null && ReferenceEquals(other.Blueprint, set.DispellingToggle);
                if (isDispelling && otherCode >= 0 && !DispellingCompatibility.Compatible(otherCode)) other.IsOn = false;
                else if (!isDispelling && otherCode >= 0) other.IsOn = false;
                else if (!isDispelling && otherDispelling && !DispellingCompatibility.Compatible(code)) other.IsOn = false;
            }
        }

        // ---- Discharge ----

        private static readonly object Gate = new object();
        private static readonly ConditionalWeakTable<RuleAttackWithWeapon, ShotSnapshot> Shots =
            new ConditionalWeakTable<RuleAttackWithWeapon, ShotSnapshot>();
        /// <summary>
        /// Live-infusion provenance per weapon attack: which committed infusion a discharge's attacks carry. It is kept
        /// apart from <see cref="Shots"/> (the one direct delivery a resolved hit makes), so a scatter base attack or an
        /// explosion correlation can name its infusion without ever receiving a direct packet.
        /// </summary>
        private static readonly ConditionalWeakTable<RuleAttackWithWeapon, OrdnanceInfusionRecord> Provenance =
            new ConditionalWeakTable<RuleAttackWithWeapon, OrdnanceInfusionRecord>();
        private static long _transferredContributions;
        internal static long TransferredContributions { get { return System.Threading.Interlocked.Read(ref _transferredContributions); } }
        private static readonly ConditionalWeakTable<ItemEntity, object> InvalidReported =
            new ConditionalWeakTable<ItemEntity, object>();

        private sealed class ShotSnapshot
        {
            internal OrdnanceInfusionRecord Record;
            internal UnitEntityData Wielder;
            internal string ItemName;
        }

        /// <summary>
        /// Evaluated at the attack roll, before the round is consumed. A shot the round allowance forbids is withheld: the
        /// caller forces a miss without consuming the round, so the item stays loaded and infused.
        /// </summary>
        internal static OrdnanceDischargeEvaluation EvaluateShot(UnitEntityData wielder, ItemEntityWeapon weapon)
        {
            if (_set == null || wielder == null || weapon == null) return null;
            DropRespeccedCreatorLayer(weapon);
            OrdnanceDischargeEvaluation evaluation = OrdnanceInfusionService.Evaluate(Carrier.Next(weapon), weapon,
                GameSeconds(), UsedAllowance(wielder), false);
            if (evaluation.InvalidMetadata && !InvalidReported.TryGetValue(weapon, out _))
            {
                InvalidReported.Add(weapon, new object());
                Log("discharge.invalid-layer", "item=" + weapon.Blueprint.name + ";" + evaluation.Read.Reason +
                    ";the base load fires ordinarily and the layer is dropped");
            }
            return evaluation;
        }

        // ---- Creator respec (mission section 4, Lifetime) ----

        private static long _respecInvalidations;
        /// <summary>Infusion layers dropped because their creator was respecced out of Gun Chemist.</summary>
        internal static long RespecInvalidations { get { return System.Threading.Interlocked.Read(ref _respecInvalidations); } }

        /// <summary>The creator by identity among the player's characters (active party or temporarily absent), or null.</summary>
        private static UnitEntityData FindCreator(string creatorId)
        {
            Kingmaker.Player player = Game.Instance == null ? null : Game.Instance.Player;
            if (player == null || string.IsNullOrEmpty(creatorId)) return null;
            return player.AllCharacters.FirstOrDefault(unit => unit != null &&
                string.Equals(unit.UniqueId, creatorId, StringComparison.Ordinal));
        }

        /// <summary>
        /// A layer whose creator is a known character who is no longer a Gun Chemist (respecced out of the class) is stale:
        /// only the alchemical layer is dropped, with no refund, and the base load stays. A creator who is temporarily absent
        /// from the active party is still found and still a Gun Chemist, so the layer stays; an unknown creator keeps it too.
        /// </summary>
        private static void DropRespeccedCreatorLayer(ItemEntityWeapon weapon)
        {
            foreach (Carrier barrel in Carrier.All) DropRespeccedCreatorLayer(weapon, barrel);
        }

        private static void DropRespeccedCreatorLayer(ItemEntityWeapon weapon, Carrier carrier)
        {
            OrdnanceCarrierRead read = carrier.Read(weapon);
            if (read.Status != OrdnanceCarrierStatus.Present || read.Record == null) return;
            UnitEntityData creator = FindCreator(read.Record.CreatorId);
            if (OrdnanceCreatorPolicy.LayerStaysValid(creator != null, creator != null && IsGunChemist(creator.Descriptor)))
                return;
            carrier.Remove(weapon);
            System.Threading.Interlocked.Increment(ref _respecInvalidations);
            Log("infusion.creator-respecced", "item=" + weapon.Blueprint.name + ";creator=" + read.Record.CreatorId +
                ";the creator is no longer a Gun Chemist: the layer is dropped, the base load stays");
        }

        /// <summary>
        /// A completed respec of this character: if it is no longer a Gun Chemist, every infusion layer it created on the
        /// party's items is dropped (no refund; base loads stay). Items elsewhere are checked when they are next evaluated.
        /// </summary>
        internal static int AfterCreatorRespec(UnitEntityData unit)
        {
            if (_set == null || unit == null || IsGunChemist(unit.Descriptor)) return 0;
            Kingmaker.Player player = Game.Instance == null ? null : Game.Instance.Player;
            if (player == null || player.Inventory == null) return 0;
            int dropped = 0;
            foreach (ItemEntityWeapon weapon in player.Inventory.Items.OfType<ItemEntityWeapon>().ToArray())
            foreach (Carrier barrel in Carrier.All)
            {
                OrdnanceCarrierRead read = barrel.Read(weapon);
                if (read.Status != OrdnanceCarrierStatus.Present || read.Record == null ||
                    !string.Equals(read.Record.CreatorId, unit.UniqueId, StringComparison.Ordinal)) continue;
                barrel.Remove(weapon);
                dropped++;
            }
            if (dropped > 0)
            {
                System.Threading.Interlocked.Add(ref _respecInvalidations, dropped);
                Log("infusion.creator-respecced", "unit=" + unit.CharacterName + ";dropped=" + dropped +
                    ";respecced out of Gun Chemist: its infusion layers were dropped, base loads stay");
            }
            return dropped;
        }

        /// <summary>A wrecked firearm holds no round, so no infusion either.</summary>
        internal static void DropLostInfusions(ItemEntityWeapon weapon)
        {
            if (_set == null || weapon == null) return;
            foreach (Carrier barrel in Carrier.All) barrel.Remove(weapon);
        }

        internal static void Withheld(UnitEntityData wielder, ItemEntityWeapon weapon)
        {
            System.Threading.Interlocked.Increment(ref _withheld);
            string name = wielder == null ? "This character" : wielder.CharacterName;
            Log("discharge.withheld-round-allowance", "unit=" + name + ";item=" + (weapon == null ? "<null>" : weapon.Blueprint.name));
        }

        /// <summary>The round fired: moves a live infusion from the item to this exact attack and uses the allowance.</summary>
        internal static OrdnanceInfusionRecord CommitShot(RuleAttackRoll attackRoll, ItemEntityWeapon weapon,
            OrdnanceDischargeEvaluation evaluation)
        {
            if (evaluation == null || attackRoll == null || weapon == null) return null;
            OrdnanceInfusionRecord record = OrdnanceInfusionService.CommitFiredShot(evaluation.Carrier, weapon, evaluation);
            if (evaluation.Decision == OrdnanceDischargeDecision.ExpiredLayerDropped)
                Log("discharge.expired-layer-dropped", "item=" + weapon.Blueprint.name + ";no refund");
            if (record == null) return null;
            System.Threading.Interlocked.Increment(ref _liveDischarges);
            bool allowanceUsedBefore = UsedAllowance(attackRoll.Initiator);
            UseAllowance(attackRoll.Initiator);
            AdvanceChain(attackRoll, allowanceUsedBefore);
            RuleAttackWithWeapon attack = attackRoll.RuleAttackWithWeapon;
            if (attack == null)
            {
                Log("discharge.no-weapon-attack", "item=" + weapon.Blueprint.name +
                    ";the infusion was spent with a shot that had no weapon attack to deliver it");
                return record;
            }
            lock (Gate)
            {
                Shots.Remove(attack);
                Shots.Add(attack, new ShotSnapshot { Record = record, Wielder = attackRoll.Initiator, ItemName = weapon.Name });
            }
            MarkLiveProvenance(attack, record);
            Log("discharge.live", "unit=" + attackRoll.Initiator.CharacterName + ";item=" + weapon.Blueprint.name + ";" + record);
            return record;
        }

        /// <summary>Observe without consuming or dropping layers, opening chains or reserving an allowance.</summary>
        internal static bool HasExpiredLayer(ItemEntityWeapon weapon)
        {
            if (_set == null || weapon == null) return false;
            var read = Carrier.Next(weapon).Read(weapon);
            return read.Status == OrdnanceCarrierStatus.Present && read.Record != null &&
                read.Record.IsExpiredAt(GameSeconds());
        }

        internal static OrdnanceInfusionRecord PreviewLayer(ItemEntityWeapon weapon)
        {
            return _set == null || weapon == null ? null : Preview(Carrier.Next(weapon), weapon);
        }

        private static OrdnanceInfusionRecord Preview(Carrier barrel, ItemEntityWeapon weapon)
        {
            var read = barrel.Read(weapon);
            if (read.Status != OrdnanceCarrierStatus.Present || read.Record == null ||
                read.Record.IsExpiredAt(GameSeconds())) return null;
            var creator = FindCreator(read.Record.CreatorId);
            return OrdnanceCreatorPolicy.LayerStaysValid(creator != null, creator != null && IsGunChemist(creator.Descriptor))
                ? read.Record : null;
        }

        /// <summary>The live-ordnance misfire threshold adjustment for this wielder and loaded round.</summary>
        internal static int MisfireAdjustment(UnitEntityData wielder, OrdnanceInfusionRecord live,
            Firearms.AmmunitionId fired, Firearms.FirearmKind kind)
        {
            UnitDescriptor descriptor = wielder == null ? null : wielder.Descriptor;
            Ammunition.ReloadAmmunitionProfile profile;
            int ammunition = fired != null && Ammunition.ReloadAmmunitionProfileCatalog.TryResolve(fired, out profile)
                ? profile.MisfireModifierFor(kind) : 0;
            return OrdnanceMisfirePolicy.Adjustment(live != null, IsGunChemist(descriptor),
                HasChemicalStability(descriptor), ammunition);
        }

        /// <summary>Chemical Stability (a later discovery in this effort); false until it is registered.</summary>
        internal static bool HasChemicalStability(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            return unit != null && set != null && set.ChemicalStability != null && unit.HasFact(set.ChemicalStability);
        }

        /// <summary>
        /// Adds one ordnance-sized fire packet (the record's dice plus its creator's Intelligence, rolled with the engine's
        /// dice) to one creature's explosion bundle when the exploding shot carried live ordnance and its wielder is not a
        /// Gun Chemist. No contribution on a routine miss, a non-explosive misfire, or for a Gun Chemist wielder.
        /// </summary>
        internal static void AddTransferredExplosionContribution(RuleAttackRoll attackRoll, UnitEntityData wielder,
            DamageBundle bundle)
        {
            OrdnanceInfusionRecord live = LiveProvenanceOf(attackRoll == null ? null : attackRoll.RuleAttackWithWeapon);
            if (bundle == null || !OrdnanceMisfirePolicy.AddsExplosionContribution(live != null,
                    IsGunChemist(wielder == null ? null : wielder.Descriptor), true)) return;
            int rolled = 0;
            for (int index = 0; index < live.Dice; index++) rolled += RulebookEvent.Dice.D6;
            int total = rolled + live.DamageBonus;
            if (total <= 0) return;
            bundle.Add(OrdnanceConversionRuntime.Explain(new EnergyDamage(new DiceFormula(live.Dice, DiceType.D6), DamageEnergyType.Fire),
                live.DamageBonus, false, total));
            System.Threading.Interlocked.Increment(ref _transferredContributions);
            Log("explosion.transferred-ordnance", "wielder=" + Name(wielder) + ";dice=" + live.Dice + "d6+" + live.DamageBonus +
                ";total=" + total);
        }

        /// <summary>Attaches an already committed infusion (Dead Shot's one discharge) to its one delivery attack, so the
        /// resolve postfix delivers it exactly once on a hit.</summary>
        internal static void AttachToAttack(RuleAttackWithWeapon attack, OrdnanceInfusionRecord record,
            UnitEntityData wielder, string itemName)
        {
            if (attack == null || record == null) return;
            lock (Gate)
            {
                Shots.Remove(attack);
                Shots.Add(attack, new ShotSnapshot { Record = record, Wielder = wielder, ItemName = itemName });
            }
            MarkLiveProvenance(attack, record);
        }

        /// <summary>Records that this weapon attack belongs to a discharge carrying the committed infusion (no delivery).</summary>
        internal static void MarkLiveProvenance(RuleAttackWithWeapon attack, OrdnanceInfusionRecord record)
        {
            if (attack == null || record == null) return;
            lock (Gate)
            {
                Provenance.Remove(attack);
                Provenance.Add(attack, record);
            }
        }

        /// <summary>The committed infusion a weapon attack's discharge carried, if any (survives the direct delivery).</summary>
        internal static OrdnanceInfusionRecord LiveProvenanceOf(RuleAttackWithWeapon attack)
        {
            if (attack == null) return null;
            OrdnanceInfusionRecord record;
            lock (Gate) return Provenance.TryGetValue(attack, out record) ? record : null;
        }

        internal static void CommitDeadShot(UnitEntityData wielder, ItemEntityWeapon weapon,
            OrdnanceDischargeEvaluation evaluation)
        {
            if (evaluation == null) return;
            if (evaluation.Decision != OrdnanceDischargeDecision.LiveDischarge)
            {
                OrdnanceInfusionService.CommitFiredShot(evaluation.Carrier, weapon, evaluation);
                return;
            }
            if (UsedAllowance(wielder))
                throw new InvalidOperationException("The Dead Shot allowance changed while preparing delivery.");
            // The existing context also works for a transferred layer whose creator is away.
            // Never charge the creator again, change the saved encoding or restart its clock.
            var infusion = ((Carrier)evaluation.Carrier).Blueprint;
            var layer = weapon.Enchantments.Single(e => e != null && ReferenceEquals(e.Blueprint, infusion));
            var context = layer.ParentContext;
            var deadline = layer.EndTime;
            OrdnanceInfusionService.CommitPaidLayer(evaluation.Carrier, weapon, evaluation,
                () => {
                    var restored = weapon.AddEnchantment(infusion, context, null);
                    if (restored == null) throw new InvalidOperationException("The original layer could not be restored.");
                    restored.EndTime = deadline;
                },
                () => {
                    UseAllowance(wielder);
                    if (!UsedAllowance(wielder))
                        throw new InvalidOperationException("The Dead Shot allowance was refused.");
                },
                () => {
                    var buffs = wielder.Descriptor.Buffs;
                    foreach (var marker in buffs.RawFacts.OfType<Buff>()
                        .Where(b => ReferenceEquals(b.Blueprint, _set.RoundMarker)).ToArray())
                        buffs.RemoveFact(marker);
                    if (UsedAllowance(wielder))
                        throw new InvalidOperationException("The Dead Shot allowance could not be restored.");
                });
            System.Threading.Interlocked.Increment(ref _liveDischarges);
        }

        /// <summary>
        /// A cone discharge (Dragon's Breath) has no weapon attack: a live infusion moves straight to the cone's resolution,
        /// using the wielder's round allowance, and the caller adds the minimum ordnance to each creature once.
        /// </summary>
        internal static OrdnanceInfusionRecord CommitConeShot(UnitEntityData wielder, ItemEntityWeapon weapon,
            OrdnanceDischargeEvaluation evaluation)
        {
            if (evaluation == null || wielder == null || weapon == null) return null;
            OrdnanceInfusionRecord record = OrdnanceInfusionService.CommitFiredShot(evaluation.Carrier, weapon, evaluation);
            if (record == null) return null;
            System.Threading.Interlocked.Increment(ref _liveDischarges);
            UseAllowance(wielder);
            Log("discharge.live-cone", "unit=" + wielder.CharacterName + ";item=" + weapon.Blueprint.name + ";" + record);
            return record;
        }

        /// <summary>
        /// Why a live infused discharge from this item must wait (the wielder's one live discharge this round was made), or
        /// null. Asked before an action is spent, so a withheld shot keeps its round and its infusion.
        /// </summary>
        internal static string AllowanceRefusal(UnitEntityData wielder, ItemEntityWeapon weapon)
        {
            // Availability checks are observations. Only the actual discharge path may remove a stale layer.
            return UsedAllowance(wielder) && PreviewLayer(weapon) != null
                ? Name(wielder) + " already fired an infused shot this round." : null;
        }

        /// <summary>The minimum ordnance once to each distinct creature (scatter splash branch), outside any attack roll.</summary>
        internal static void DeliverAreaMinimum(UnitEntityData wielder, OrdnanceInfusionRecord record,
            System.Collections.Generic.IEnumerable<UnitEntityData> creatures, string route)
        {
            if (record == null || creatures == null) return;
            int minimum = record.MinimumDamage;
            var seen = new System.Collections.Generic.HashSet<UnitEntityData>();
            var lines = new System.Collections.Generic.List<string>();
            foreach (UnitEntityData target in creatures)
            {
                if (target == null || !seen.Add(target)) continue;
                lines.Add(OrdnanceConversionRuntime.DeliverSplash(wielder, target, record));
            }
            System.Threading.Interlocked.Increment(ref _deliveries);
            _lastDelivery = route + ";minimum=" + minimum + ";modifier=" + record.ModifierCode + ";riders=" +
                record.RiderFlags + ";" + string.Join(",", lines.ToArray());
            Log("delivery.area-minimum", "unit=" + Name(wielder) + ";" + _lastDelivery);
        }

        /// <summary>The resolve postfix: the shot's weapon damage (if it hit) was applied; deliver its own snapshot once.</summary>
        internal static void AfterResolve(RuleAttackWithWeaponResolve resolve)
        {
            RuleAttackWithWeapon attack = resolve == null ? null : resolve.AttackWithWeapon;
            if (attack == null) return;
            ShotSnapshot shot;
            lock (Gate)
            {
                if (!Shots.TryGetValue(attack, out shot)) return;
                Shots.Remove(attack);
            }
            RuleAttackRoll roll = attack.AttackRoll;
            // A misfire forces the attack roll to fail (FirearmMisfireRuntime.AfterIsSuccessRoll), so IsHit already
            // excludes it; Stranger's Fortune keeps the native result and therefore a genuine hit.
            bool hit = roll != null && roll.IsHit;
            const bool misfired = false;
            UnitEntityData target = resolve.Target ?? attack.Target;
            if (!OrdnanceDeliveryPolicy.DeliversDirectPacket(hit, misfired) || target == null)
            {
                System.Threading.Interlocked.Increment(ref _consumedWithoutHit);
                Log("delivery.consumed-no-hit", "unit=" + Name(shot.Wielder) + ";hit=" + hit +
                    ";the infusion and the round are spent");
                return;
            }
            OrdnanceInfusionRecord record = shot.Record;
            // One packet carries dice + Intelligence: the dice are rolled with the engine's dice and the total is
            // pre-rolled, so resistance and immunity apply once to the whole
            // packet. It carries no attack roll, so it is never multiplied by a critical or Vital Strike. A converted
            // discovery changes its damage and adds its direct rider.
            int rolled, total;
            DispelOutcome dispel;
            string conversion, rider;
            int applied = OrdnanceConversionRuntime.DeliverDirect(shot.Wielder ?? attack.Initiator, target, record,
                out rolled, out total, out conversion, out dispel, out rider);
            int gear = total > 0 ? OrdnanceBombBonusRuntime.DeliverDirect(shot.Wielder ?? attack.Initiator, target, record) : 0;
            int previousImpacts = OrdnanceCue.Impacts;
            OrdnanceCue.Impact(target, record, applied, dispel);
            Firing.FirearmAttackPreview.RecordContact(roll, target, applied,
                OrdnanceCue.Impacts == previousImpacts + 1 ? OrdnanceCue.Last : null);
            NativeCombatLog.Publish("gun-chemist", "delivery-log.failed",
                OrdnancePresentation.ConvertedDelivery(Name(shot.Wielder), target.CharacterName, shot.ItemName,
                    OrdnanceConversionCatalog.For(record.ModifierCode), record.Dice, record.DamageBonus, applied, dispel, rider, gear),
                "Alchemical ordnance was delivered, but its combat-log line failed.");
            System.Threading.Interlocked.Increment(ref _deliveries);
            _lastDelivery = "creator=" + record.CreatorId + ";target=" + target.UniqueId + ";dice=" + record.Dice +
                ";bonus=" + record.DamageBonus + ";rolled=" + rolled + ";total=" + total + ";applied=" + applied +
                ";gear=" + gear + ";" + conversion;
            ExplodingBulletSplash(shot, record, target);
            Log("delivery.applied", "unit=" + Name(shot.Wielder) + ";target=" + target.CharacterName + ";dice=" +
                record.Dice + "d" + OrdnanceConversionCatalog.For(record.ModifierCode).DieSides + "+" + record.DamageBonus + ";rolled=" + rolled + ";total=" + total + ";applied=" + applied +
                ";targetHpAfter=" + target.HPLeft);
        }

        /// <summary>Exploding Bullet: the direct hit splashes each other adjacent creature once, Reflex half.</summary>
        private static void ExplodingBulletSplash(ShotSnapshot shot, OrdnanceInfusionRecord record, UnitEntityData target)
        {
            if (!ExplodingBulletRules.Splashes(record.ModifierCode, true)) return;
            var lines = new System.Collections.Generic.List<string>();
            foreach (UnitEntityData other in Game.Instance.State.Units.ToArray())
            {
                if (other == null || !other.IsInGame || other.Descriptor.State.IsDead) continue;
                double edge = UrbanBarbarian.CrowdControlComponent.EdgeDistance(target, other);
                if (!ExplodingBulletRules.IsRecipient(ReferenceEquals(other, target), edge)) continue;
                if (!PreciseOrdnancePolicy.ReceivesSplash(record.RiderFlags,
                        OrdnanceConversionRuntime.IsEnemy(shot.Wielder, other)))
                {
                    lines.Add(other.CharacterName + ":precise-excluded");
                    continue;
                }
                RuleSavingThrow save = Rulebook.Trigger(new RuleSavingThrow(other, Kingmaker.EntitySystem.Stats.SavingThrowType.Reflex,
                    record.SaveDc));
                int amount = ExplodingBulletRules.SplashDamage(record.MinimumDamage, save.IsPassed);
                int applied = 0;
                if (amount > 0)
                {
                    EnergyDamage packet = OrdnanceConversionRuntime.Explain(new EnergyDamage(new DiceFormula(0, DiceType.D6),
                        DamageEnergyType.Fire), record.MinimumDamage, save.IsPassed, amount);
                    applied = Rulebook.Trigger(new RuleDealDamage(shot.Wielder, other, new DamageBundle(packet)) { Modifier = 1f }).Damage;
                }
                lines.Add(other.CharacterName + ":saved=" + save.IsPassed + ":amount=" + amount + ":applied=" + applied);
            }
            _lastDelivery += ";explodingBullet=" + string.Join(",", lines.ToArray());
            Log("delivery.exploding-bullet", "target=" + target.CharacterName + ";dc=" + record.SaveDc + ";" +
                string.Join(",", lines.ToArray()));
        }

        // ---- Fast Ordnance (E6) ----

        // Track every Fast Ordnance command from its start. A paid second item can repeat without any reload
        // or toggle, so its target history must not depend on having claimed the automatic infusion intent.
        private sealed class FullAttackSequence
        {
            internal UnitEntityData Target;
            internal bool TargetUnconsciousAtStart;
            internal UnitEntityData Actor;
            internal int LiveShots;
        }

        private static readonly ConditionalWeakTable<Kingmaker.UnitLogic.Commands.UnitAttack, FullAttackSequence> Sequences =
            new ConditionalWeakTable<Kingmaker.UnitLogic.Commands.UnitAttack, FullAttackSequence>();
        private static long _sequenceBoundaries;
        private static string _lastBoundary;
        internal static long SequenceBoundaries { get { return System.Threading.Interlocked.Read(ref _sequenceBoundaries); } }
        internal static string LastBoundary { get { return _lastBoundary; } }

        private static FullAttackSequence ActiveSequence(Kingmaker.UnitLogic.Commands.UnitAttack command, UnitEntityData target)
        {
            FullAttackSequence sequence;
            if (command == null || !command.IsStarted || command.IsFinished || !command.IsFullAttack ||
                !Sequences.TryGetValue(command, out sequence) || !ReferenceEquals(command.Executor, sequence.Actor) ||
                !ReferenceEquals(command.Target, target)) return null;

            // The native target may be absent or dead between actions. Neither a gap
            // nor an old roll closes the command. Only a current valid step can use it.
            bool replaced = !ReferenceEquals(sequence.Target, target);
            bool present = target != null && !target.Destroyed && target.IsInGame && target.Descriptor != null;
            var state = present ? target.Descriptor.State : null;
            bool unconscious = state != null && state.IsUnconscious;
            var boundary = FastOrdnanceRules.BoundaryOf(false, present, state == null || state.IsDead,
                unconscious && (replaced || !sequence.TargetUnconsciousAtStart), present && command.IsUnitEnoughClose);
            if (boundary != SequenceBoundary.None || !command.Executor.CanAttack(target)) return null;
            if (replaced)
            {
                System.Threading.Interlocked.Increment(ref _sequenceBoundaries);
                _lastBoundary = SequenceBoundary.TargetReplaced + ";previous=" + sequence.Target?.UniqueId +
                    ";current=" + target.UniqueId;
                Log("fast-ordnance.sequence-boundary", "unit=" + command.Executor.UniqueId +
                    ";command=" + RuntimeHelpers.GetHashCode(command) + ";boundary=" + _lastBoundary);
                sequence.Target = target;
                sequence.TargetUnconsciousAtStart = unconscious;
            }
            return sequence;
        }

        internal static void ObserveTarget(Kingmaker.UnitLogic.Commands.UnitAttack command)
        {
            ActiveSequence(command, command.Target);
        }

        private static bool MayRepeat(Kingmaker.UnitLogic.Commands.UnitAttack command, FullAttackSequence sequence)
        {
            return sequence != null && command != null && command.Executor != null &&
                FastOrdnanceRules.ContinuesChain(HasFastOrdnance(command.Executor.Descriptor), command.IsFullAttack,
                    sequence.LiveShots > 0, ReferenceEquals(sequence.Target, command.Target), !command.IsFinished);
        }

        private static long _chainsOpened, _chainShots, _fullAttackInfusions;
        internal static long ChainsOpened { get { return System.Threading.Interlocked.Read(ref _chainsOpened); } }
        internal static long ChainShots { get { return System.Threading.Interlocked.Read(ref _chainShots); } }
        internal static long FullAttackInfusions { get { return System.Threading.Interlocked.Read(ref _fullAttackInfusions); } }

        internal static bool HasFastOrdnance(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            return unit != null && set != null && set.FastOrdnance != null && unit.HasFact(set.FastOrdnance);
        }

        internal static ActivatableAbility FullAttackToggle(UnitDescriptor unit)
        {
            GunChemistBlueprintSet set = _set;
            if (unit == null || set == null || set.InfuseFullAttack == null || unit.ActivatableAbilities == null) return null;
            ActivatableAbility[] matches = unit.ActivatableAbilities.Enumerable
                .Where(value => value != null && ReferenceEquals(value.Blueprint, set.InfuseFullAttack)).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        internal static bool InfuseFullAttackArmed(UnitDescriptor unit)
        {
            try
            {
                ActivatableAbility toggle = FullAttackToggle(unit);
                return toggle != null && toggle.IsOn;
            }
            catch (Exception) { return false; }
        }

        /// <summary>The genuine full attack whose current attack rule this roll belongs to, or null.</summary>
        internal static Kingmaker.UnitLogic.Commands.UnitAttack FullAttackOf(RuleAttackRoll roll)
        {
            RuleAttackWithWeapon attack = roll == null ? null : roll.RuleAttackWithWeapon;
            UnitEntityData unit = roll == null ? null : roll.Initiator;
            if (attack == null || unit == null || unit.Commands == null) return null;
            return unit.Commands.Raw.OfType<Kingmaker.UnitLogic.Commands.UnitAttack>().FirstOrDefault(command =>
                command != null && command.IsFullAttack && ReferenceEquals(command.LastAttackRule, attack));
        }

        /// <summary>The ordinary-attack evaluation: the round allowance, relaxed only inside this full attack's open chain.</summary>
        internal static OrdnanceDischargeEvaluation EvaluateShot(UnitEntityData wielder, ItemEntityWeapon weapon,
            RuleAttackRoll roll)
        {
            if (_set == null || wielder == null || weapon == null) return null;
            DropRespeccedCreatorLayer(weapon);
            var command = FullAttackOf(roll);
            var sequence = command == null ? null : ActiveSequence(command, roll.Target);
            OrdnanceDischargeEvaluation evaluation = OrdnanceInfusionService.Evaluate(Carrier.Next(weapon), weapon,
                GameSeconds(), UsedAllowance(wielder), MayRepeat(command, sequence));
            if (evaluation.InvalidMetadata && !InvalidReported.TryGetValue(weapon, out _))
            {
                InvalidReported.Add(weapon, new object());
                Log("discharge.invalid-layer", "item=" + weapon.Blueprint.name + ";" + evaluation.Read.Reason +
                    ";the base load fires ordinarily and the layer is dropped");
            }
            return evaluation;
        }

        /// <summary>Opens or advances the Fast Ordnance chain for a committed live discharge of a genuine full attack.</summary>
        private static void AdvanceChain(RuleAttackRoll roll, bool allowanceUsedBefore)
        {
            Kingmaker.UnitLogic.Commands.UnitAttack command = FullAttackOf(roll);
            var sequence = ActiveSequence(command, roll.Target);
            if (sequence == null || !ReferenceEquals(command.Executor, roll.Initiator)) return;
            if (sequence.LiveShots > 0)
            {
                sequence.LiveShots++;
                System.Threading.Interlocked.Increment(ref _chainShots);
                Log("fast-ordnance.chain-shot", "unit=" + Name(roll.Initiator) + ";shot=" + sequence.LiveShots);
                return;
            }
            if (!FastOrdnanceRules.OpensChain(HasFastOrdnance(roll.Initiator.Descriptor), true, false, allowanceUsedBefore))
                return;
            sequence.LiveShots = 1;
            System.Threading.Interlocked.Increment(ref _chainsOpened);
            Log("fast-ordnance.chain-opened", "unit=" + Name(roll.Initiator) + ";target=" + Name(roll.Target));
        }

        private static void AfterFullAttackReload(GunChemistReloadPlan plan, FirearmReloadResult result)
        {
            bool committed = result != null && result.Succeeded && plan.Attachment != null && result.AttachmentCommitted;
            if (committed)
            {
                System.Threading.Interlocked.Increment(ref _fullAttackInfusions);
                if (UsesRemaining(plan.Caster) == 0)
                    System.Threading.Interlocked.Increment(ref _fullAttackExhaustions);
                Log("fast-ordnance.full-attack-reload", "unit=" + plan.Caster.CharacterName + ";usesLeft=" +
                    UsesRemaining(plan.Caster) + ";" + plan.Attachment.Record);
            }
        }

        private static long _fullAttackArms, _fullAttackExhaustions;
        internal static long FullAttackExhaustions { get { return System.Threading.Interlocked.Read(ref _fullAttackExhaustions); } }
        internal static long FullAttackArms { get { return System.Threading.Interlocked.Read(ref _fullAttackArms); } }

        /// <summary>
        /// Track the started command independently of the current mode. Each reload reads the live
        /// preference, so switching it back on can never reopen a sequence that has ended.
        /// </summary>
        internal static void OnFullAttackInitialized(Kingmaker.UnitLogic.Commands.UnitAttack command)
        {
            // The native command plans its attacks at Init (also for a queued or previewed command) and again in OnStart.
            // Track the started command once. A queued or simulated command has no sequence.
            if (command == null || !command.IsStarted || !command.IsFullAttack || command.Executor == null) return;
            UnitDescriptor caster = command.Executor.Descriptor;
            if (!HasFastOrdnance(caster)) return;
            bool armed = InfuseFullAttackArmed(caster);
            UnitEntityData target = command.Target;
            lock (Gate)
            {
                FullAttackSequence existing;
                if (Sequences.TryGetValue(command, out existing)) return;
                Sequences.Add(command, new FullAttackSequence
                {
                    Actor = command.Executor, Target = target,
                    TargetUnconsciousAtStart = target != null && target.Descriptor != null && target.Descriptor.State.IsUnconscious
                });
            }
            if (!armed) return;
            System.Threading.Interlocked.Increment(ref _fullAttackArms);
            Log("fast-ordnance.full-attack-armed", "unit=" + Name(command.Executor) + ";planned=" + command.AllAttacks.Count);
        }

        // End only this command. The native activatables keep the character's preferences.
        internal static void OnFullAttackEnded(Kingmaker.UnitLogic.Commands.UnitAttack command)
        {
            if (command == null) return;
            bool tracked;
            lock (Gate) tracked = Sequences.Remove(command);
            if (tracked) Log("fast-ordnance.full-attack-ended", "unit=" + Name(command.Executor) +
                ";command=" + RuntimeHelpers.GetHashCode(command));
            if (command.Executor != null && IsGunChemist(command.Executor.Descriptor))
                ReconcileModes(command.Executor.Descriptor);
        }

        // ---- Round allowance ----

        private static bool Purchased(UnitDescriptor caster)
        {
            var part = caster?.Get<UnitPartOrdnancePreference>();
            return part != null && part.PurchaseUntilTicks > 0 && Game.Instance?.TimeController != null &&
                Game.Instance.TimeController.GameTime.Ticks < part.PurchaseUntilTicks;
        }

        internal static Buff ShotMarker(UnitEntityData wielder)
        {
            var set = _set;
            return wielder == null || set == null ? null : wielder.Descriptor.Buffs.RawFacts
                .OfType<Buff>().FirstOrDefault(fact => ReferenceEquals(fact.Blueprint, set.RoundMarker));
        }

        internal static bool UsedAllowance(UnitEntityData wielder) => ShotMarker(wielder) != null;

        private static void UseAllowance(UnitEntityData wielder)
        {
            GunChemistBlueprintSet set = _set;
            if (wielder == null || set == null || UsedAllowance(wielder)) return;
            // A fresh context: the bookkeeping marker inherits no descriptor a target could be immune to.
            var context = new MechanicsContext(wielder, wielder.Descriptor, set.RoundMarker, null, new TargetWrapper(wielder));
            Buff marker = wielder.Descriptor.Buffs.AddBuff(set.RoundMarker, context,
                TimeSpan.FromSeconds(OrdnanceLifetimePolicy.SecondsPerRound));
            if (marker == null)
                Failure("discharge.round-marker-rejected", "The infused shot fired; its round marker was refused.", null);
        }

        // ---- Helpers ----

        private static string Name(UnitEntityData unit) { return unit == null ? "Someone" : unit.CharacterName; }

        internal static void Log(string code, string message)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("gun-chemist", code, message);
        }

        internal static void Failure(string code, string message, Exception exception)
        {
            ModContext context;
            if (!ModContext.TryGet(out context)) return;
            if (exception == null) context.Logger.Warning("gun-chemist", code, message);
            else context.Logger.Failure("gun-chemist", code, message, exception);
        }

        /// <summary>The creator's daily ordnance resource.</summary>
        private sealed class Uses : IOrdnanceUses
        {
            private readonly UnitDescriptor _unit;
            internal Uses(UnitDescriptor unit) { _unit = unit; }
            public int Remaining { get { return UsesRemaining(_unit); } }
            public void Spend(int amount) { OrdnancePoolSettlement.Debit(_unit, amount); }
            public void Restore(int amount) { _unit.Resources.Restore(_set.Resource, amount); }
        }

        /// <summary>
        /// Stores the record as one hidden temporary enchantment on the exact item: the native serialized EndTime is the
        /// expiry (the engine's item-enchantment controller removes it then), the parent context's caster reference is the
        /// creator, and its serialized integer rank and shared-value slots hold the codec's values.
        /// </summary>
        internal sealed class Carrier : IOrdnanceInfusionCarrier
        {
            /// <summary>The only barrel of a single-barreled firearm, and the first of a double-barreled one.</summary>
            internal static readonly Carrier Instance = new Carrier(0);
            /// <summary>The second barrel has an enchantment of its own, so neither layer can describe the other round.</summary>
            internal static readonly Carrier Second = new Carrier(1);
            private static readonly Carrier[] Both = { Instance, Second };
            private static readonly Carrier[] Single = { Instance };

            private Carrier(int barrel) { Barrel = barrel; }

            internal int Barrel { get; private set; }

            internal static Carrier[] All { get { return Firearms.DoubleBarreledFirearms.SecondBarrelInfusion == null ? Single : Both; } }

            internal static Carrier Of(int barrel) { return barrel == 1 ? Second : Instance; }

            /// <summary>The barrel that fires next. An item without any layer needs no look at its loads.</summary>
            internal static Carrier Next(ItemEntityWeapon weapon)
            {
                return weapon == null || _set == null || Firearms.DoubleBarreledFirearms.SecondBarrelInfusion == null ||
                    Instance.Layers(weapon).Length == 0 && Second.Layers(weapon).Length == 0
                    ? Instance : Of(Firearms.FirearmRuntimeState.NextBarrel(weapon));
            }

            internal BlueprintWeaponEnchantment Blueprint
            {
                get { return Barrel == 0 ? _set.Infusion : Firearms.DoubleBarreledFirearms.SecondBarrelInfusion; }
            }

            private static readonly AbilityRankType[] Ranks = {
                AbilityRankType.Default, AbilityRankType.DamageDice, AbilityRankType.DamageBonus,
                AbilityRankType.ProjectilesCount, AbilityRankType.DamageDiceAlternative, AbilityRankType.StatBonus,
                AbilityRankType.SpeedBonus };
            private static readonly AbilitySharedValue[] Shared = {
                AbilitySharedValue.Damage, AbilitySharedValue.Heal, AbilitySharedValue.Duration };
            private static readonly FieldInfo CasterReference = typeof(MechanicsContext).GetField("m_CasterReference",
                BindingFlags.Instance | BindingFlags.NonPublic);

            public OrdnanceCarrierRead Read(object item)
            {
                ItemEntity entity = item as ItemEntity;
                if (entity == null || _set == null) return OrdnanceCarrierRead.Absent;
                ItemEnchantment[] layers = Layers(entity);
                if (layers.Length == 0) return OrdnanceCarrierRead.Absent;
                if (layers.Length != 1) return OrdnanceCarrierRead.Invalid(layers.Length + " infusion layers on one item.");
                MechanicsContext context = layers[0].ParentContext;
                if (context == null) return OrdnanceCarrierRead.Invalid("The infusion layer lost its context.");
                var slots = new int[OrdnanceInfusionRecordCodec.SlotCount];
                for (int index = 0; index < Ranks.Length; index++) slots[index] = context[Ranks[index]];
                for (int index = 0; index < Shared.Length; index++) slots[Ranks.Length + index] = context[Shared[index]];
                string rejection;
                OrdnanceInfusionRecord record = OrdnanceInfusionRecordCodec.TryDecode(CreatorId(context), slots, out rejection);
                if (record == null) return OrdnanceCarrierRead.Invalid(rejection);
                if (layers[0].EndTime != record.Deadline)
                    return OrdnanceCarrierRead.Invalid("The infusion's native expiry disagrees with its record.");
                return OrdnanceCarrierRead.Present(record);
            }

            public void Attach(object item, OrdnanceInfusionRecord record, object creatorUnit)
            {
                ItemEntity entity = item as ItemEntity;
                if (entity == null) throw new ArgumentException("The infusion needs an exact item.", "item");
                if (record == null) throw new ArgumentNullException("record");
                UnitEntityData creator = creatorUnit as UnitEntityData;
                if (creator == null || !string.Equals(creator.UniqueId, record.CreatorId, StringComparison.Ordinal))
                    throw new InvalidOperationException("The infusion's creator is not the exact reloading character.");
                var context = new MechanicsContext(creator, creator.Descriptor, Blueprint, null,
                    new TargetWrapper(creator));
                int[] slots = OrdnanceInfusionRecordCodec.Encode(record);
                for (int index = 0; index < Ranks.Length; index++) context[Ranks[index]] = slots[index];
                for (int index = 0; index < Shared.Length; index++) context[Shared[index]] = slots[Ranks.Length + index];
                ItemEnchantment added = entity.AddEnchantment(Blueprint, context, null);
                if (added == null) throw new InvalidOperationException("Kingmaker refused the infusion layer.");
                added.EndTime = record.Deadline;
            }

            public void Remove(object item)
            {
                ItemEntity entity = item as ItemEntity;
                if (entity == null) return;
                foreach (ItemEnchantment layer in Layers(entity)) entity.RemoveEnchantment(layer);
            }

            internal ItemEnchantment[] Layers(ItemEntity entity)
            {
                BlueprintItemEnchantment blueprint = Blueprint;
                if (blueprint == null) return new ItemEnchantment[0];
                return entity.Enchantments.Where(value => value != null && ReferenceEquals(value.Blueprint, blueprint))
                    .ToArray();
            }

            private static string CreatorId(MechanicsContext context)
            {
                if (CasterReference == null) return null;
                object reference = CasterReference.GetValue(context);
                if (reference == null) return null;
                PropertyInfo uniqueId = reference.GetType().GetProperty("UniqueId",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return uniqueId == null ? null : uniqueId.GetValue(reference, null) as string;
            }
        }
    }

    internal sealed class GunChemistReloadPlan
    {
        internal static readonly GunChemistReloadPlan Ordinary =
            new GunChemistReloadPlan(OrdnanceReloadChoice.Ordinary, null, null);

        internal GunChemistReloadPlan(OrdnanceReloadChoice choice, OrdnanceInfusionAttachment attachment,
            UnitDescriptor caster, Kingmaker.UnitLogic.Commands.UnitAttack fullAttack = null)
        {
            Choice = choice;
            Attachment = attachment;
            Caster = caster;
            FullAttack = fullAttack;
        }

        /// <summary>The full attack whose own reload Infuse Full Attack infuses (null outside inline reloads).</summary>
        internal Kingmaker.UnitLogic.Commands.UnitAttack FullAttack { get; private set; }

        internal OrdnanceReloadChoice Choice { get; private set; }
        internal OrdnanceInfusionAttachment Attachment { get; private set; }
        internal UnitDescriptor Caster { get; private set; }
    }
}
