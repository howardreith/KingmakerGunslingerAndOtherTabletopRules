using System;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.Deeds
{
    internal static class LightningReloadRuntime
    {
        private static readonly LightningReloadService Policy =
            new LightningReloadService();

        internal static LightningReloadAvailability Evaluate(UnitDescriptor caster,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            BlueprintBuff usedMarker)
        {
            return Evaluate(caster, blackPowder, leadBall, usedMarker, false);
        }

        /// <param name="assumeEmpty">Plan ahead: evaluate as if the target's loaded rounds were already fired.</param>
        internal static LightningReloadAvailability Evaluate(UnitDescriptor caster,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            BlueprintBuff usedMarker, bool assumeEmpty)
        {
            return Evaluate(caster, null, blackPowder, leadBall, usedMarker, assumeEmpty);
        }

        /// <param name="item">The exact held pistol to load, or null to choose as Reload Firearm does (the selected
        /// pistol, otherwise an empty usable one, main hand first). The once-per-round marker is the unit's, shared by
        /// both pistols.</param>
        internal static LightningReloadAvailability Evaluate(UnitDescriptor caster, ItemEntityWeapon item,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            BlueprintBuff usedMarker, bool assumeEmpty)
        {
            return Evaluate(caster, item, blackPowder, leadBall, usedMarker, assumeEmpty, null);
        }

        /// <param name="priced">The ordinary reload of this same item under the same assumption, when the caller's own
        /// decision has just evaluated it and nothing has happened since; otherwise null.</param>
        internal static LightningReloadAvailability Evaluate(UnitDescriptor caster, ItemEntityWeapon item,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            BlueprintBuff usedMarker, bool assumeEmpty, ReloadTestMusketAvailability priced)
        {
            ExactEquippedFirearmContext firearm;
            string reason;
            bool exact = item != null
                ? ExactEquippedFirearmResolver.TryResolveItem(caster, item, out firearm, out reason)
                : ExactEquippedFirearmResolver.TryResolveActionTarget(caster,
                    candidate => (assumeEmpty || ReloadTestMusketRuntime.NeedsRound(candidate.Firearm)) &&
                        candidate.EffectiveCondition != FirearmCondition.Wrecked,
                    out firearm, out reason);
            FirearmState state = !exact ? FirearmState.CreateEmpty() : assumeEmpty
                ? new FirearmState(firearm.Firearm.Repository.State.SchemaVersion, 0, null, firearm.EffectiveCondition)
                : firearm.Firearm.Repository.State;
            int capacity = exact ? firearm.Firearm.Definition.Capacity : 1;
            KingmakerReloadAmmunitionInventory inventory = null;
            FirearmReloadPlan reloadPlan = null;
            bool ammunition = false;
            Game game = Game.Instance;
            if (exact && blackPowder != null && leadBall != null && game != null &&
                game.Player != null && game.Player.Inventory != null)
            {
                inventory = new KingmakerReloadAmmunitionInventory(
                    game.Player.Inventory, blackPowder, leadBall,
                    BlueprintBootstrap.BasicAmmunition.PaperCartridge, caster);
                ReloadTestMusketAvailability normal = priced ?? ReloadTestMusketRuntime.EvaluateItem(
                    caster, firearm.Weapon, blackPowder, leadBall, assumeEmpty);
                reloadPlan = normal.Plan;
                ammunition = normal.IsAvailable;
            }
            bool used = caster != null && usedMarker != null &&
                BuffScan.First(caster.Buffs, usedMarker) != null;
            LightningReloadDecision decision = Policy.Evaluate(
                new LightningReloadRequest(exact,
                    exact ? firearm.EffectiveCondition : state.Condition,
                    state.LoadedRounds, capacity, ReadGrit(caster), ammunition,
                    used, ResolveAction(caster, exact ? firearm : null,
                        reloadPlan)));
            return new LightningReloadAvailability(decision,
                decision.IsAvailable ? firearm : null,
                decision.IsAvailable ? inventory : null,
                decision.IsAvailable ? reloadPlan : null);
        }

        internal static FirearmReloadResult Execute(UnitDescriptor caster,
            AbilityExecutionContext abilityContext, BlueprintItem blackPowder,
            BlueprintItem leadBall, BlueprintBuff usedMarker)
        {
            return Execute(caster, null, abilityContext, blackPowder, leadBall, usedMarker);
        }

        internal static FirearmReloadResult Execute(UnitDescriptor caster, ItemEntityWeapon item,
            AbilityExecutionContext abilityContext, BlueprintItem blackPowder,
            BlueprintItem leadBall, BlueprintBuff usedMarker)
        {
            return Execute(caster, item, abilityContext, blackPowder, leadBall, usedMarker, true);
        }

        /// <param name="provokeHolster">False when the caller already provoked (and waited for) the holster.</param>
        internal static FirearmReloadResult Execute(UnitDescriptor caster, ItemEntityWeapon item,
            AbilityExecutionContext abilityContext, BlueprintItem blackPowder,
            BlueprintItem leadBall, BlueprintBuff usedMarker, bool provokeHolster, Firing.AttackReload demand = null,
            GunChemist.ReloadOccasion? purpose = null)
        {
            if (caster == null || abilityContext == null || usedMarker == null)
                throw new ArgumentNullException("caster");
            LightningReloadAvailability availability = Evaluate(caster, item,
                blackPowder, leadBall, usedMarker, false);
            if (!availability.Decision.IsAvailable)
                throw new InvalidOperationException(
                    "Lightning Reload is unavailable: " +
                    availability.Decision.Status);

            // Lightning Reload's reload does not provoke; freeing the loading hand with Gun Twirling's holster does.
            ReloadTestMusketAvailability hands = ReloadTestMusketRuntime.EvaluateItem(caster,
                availability.Firearm.Weapon, blackPowder, leadBall);
            if (provokeHolster && hands.IsAvailable && hands.HandDecision == ReloadHandDecision.FreeHolsterAndDraw)
                FirearmHandlingProvocation.Provoke(caster.Unit, FirearmHandlingAction.Holster);
            if (demand != null && !demand.Valid(caster.Unit, availability.Firearm.Weapon))
                throw new InvalidOperationException("The initiating attack changed before Lightning Reload.");
            var occasion = purpose.HasValue ? purpose.Value : demand == null ? GunChemist.GunChemistRuntime.Occasion(caster,
                availability.Firearm.Weapon, abilityContext.Ability, abilityContext) : demand.Step.Occasion;
            if (occasion == GunChemist.ReloadOccasion.Cancelled)
                throw new InvalidOperationException("The Lightning Reload cast is no longer current.");
            caster.Buffs.AddBuff(usedMarker, abilityContext, null);
            Buff marker = caster.Buffs.RawFacts.OfType<Buff>().SingleOrDefault(
                value => ReferenceEquals(value.Blueprint, usedMarker));
            if (marker == null)
                throw new InvalidOperationException(
                    "Lightning Reload round marker was rejected.");
            try
            {
                var stateStore = new FirearmItemReloadStateStore(
                    FirearmRuntimeState.Service,
                    availability.Firearm.Weapon);
                FirearmStateRules rules = FirearmStateRules.CreateForDefinition(
                    availability.Firearm.Firearm.Definition);
                GunChemist.GunChemistReloadPlan ordnance = GunChemist.GunChemistRuntime.PrepareReload(
                    caster, availability.Firearm.Weapon, stateStore.Read(),
                    occasion, demand);
                FirearmReloadResult result = null;
                try
                {
                    result = new FirearmReloadTransactionService()
                        .TryReloadRounds(stateStore, availability.Inventory, rules,
                            availability.ReloadPlan.Profile, 1, Graveslinger.GhostbaneReload.Join(ordnance.Attachment,
                                caster, availability.Firearm.Weapon, stateStore.Read(), availability.ReloadPlan.Profile, availability.Inventory));
                }
                finally
                {
                    GunChemist.GunChemistRuntime.AfterReload(ordnance, result);
                }
                if (!result.Succeeded)
                {
                    caster.Buffs.RemoveFact(marker);
                    throw new InvalidOperationException(
                        "Lightning Reload became unavailable during delivery: " +
                        result.Status);
                }
                if (demand == null && !purpose.HasValue)
                    Firing.EmptyFirearmAttackCommandPatch.DeliveryEnded(abilityContext, availability.Firearm.Weapon, true);
                return result;
            }
            catch
            {
                caster.Buffs.RemoveFact(marker);
                throw;
            }
        }

        internal static FirearmReloadResult ExecuteInline(UnitEntityData caster,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            BlueprintBuff usedMarker)
        {
            return ExecuteInline(caster, null, blackPowder, leadBall, usedMarker);
        }

        /// <summary>Inline free Lightning Reload of the exact pistol a scheduled attack needs.</summary>
        internal static FirearmReloadResult ExecuteInline(UnitEntityData caster, ItemEntityWeapon item,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            BlueprintBuff usedMarker)
        {
            return ExecuteInline(caster, item, blackPowder, leadBall, usedMarker, true);
        }

        internal static FirearmReloadResult ExecuteInline(UnitEntityData caster, ItemEntityWeapon item,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            BlueprintBuff usedMarker, bool provokeHolster, Firing.AttackReload demand = null,
            GunChemist.ReloadOccasion? purpose = null)
        {
            if (caster == null || caster.Descriptor == null)
                throw new ArgumentNullException("caster");
            BlueprintAbility blueprint = BlueprintBootstrap.GunslingerClass == null
                ? null : BlueprintBootstrap.GunslingerClass.LightningReload.Ability;
            Kingmaker.UnitLogic.Abilities.Ability granted = blueprint == null
                ? null : caster.Descriptor.Abilities.GetAbility(blueprint);
            if (granted == null)
                throw new InvalidOperationException(
                    "Lightning Reload is not granted to the exact unit.");
            var data = new AbilityData(granted);
            var context = new AbilityExecutionContext(data, new AbilityParams(),
                new Kingmaker.Utility.TargetWrapper(caster), null);
            LightningReloadAvailability availability = Evaluate(caster.Descriptor, item,
                blackPowder, leadBall, usedMarker, false);
            if (!availability.Decision.IsAvailable ||
                availability.Decision.Action != LightningReloadAction.Free)
                throw new InvalidOperationException(
                    "Inline Lightning Reload is not currently legal and Free.");
            return Execute(caster.Descriptor, item, context, blackPowder, leadBall,
                usedMarker, provokeHolster, demand, purpose);
        }

        private static int ReadGrit(UnitDescriptor caster)
        {
            GunslingerClassBlueprintSet gunslinger = BlueprintBootstrap.GunslingerClass;
            if (caster == null || gunslinger == null) return 0;
            int current = caster.Resources.GetResourceAmount(gunslinger.Grit.Resource);
            // Planning a sequence counts grit the unit can regain during it; the live check at the shot reads the pool.
            if (FirearmHandlingCapabilities.PlanningWithRegainableGrit(caster)) current = Math.Max(1, current);
            return TrueGritRuntime.Evaluate(caster, TrueGritDeed.LightningReload,
                0, true).Available ? Math.Max(1, current) : current;
        }

        private static LightningReloadAction ResolveAction(UnitDescriptor caster,
            ExactEquippedFirearmContext firearm, FirearmReloadPlan plan)
        {
            // Any cartridge (Paper, Flare, Dragon's Breath) carries the one-step reload benefit.
            if (plan != null && plan.Profile.ReloadStepReduction > 0)
                return LightningReloadAction.Free;
            return firearm != null && RapidReloadRuntime.HasMatchingChoice(caster,
                firearm.Firearm.Definition.Kind)
                ? LightningReloadAction.Free : LightningReloadAction.Swift;
        }
    }
}
