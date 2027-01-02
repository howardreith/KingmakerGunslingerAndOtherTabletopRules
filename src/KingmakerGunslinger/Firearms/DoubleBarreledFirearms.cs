using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.GunChemist;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// What a double-barreled firearm needs on top of the released content: the saved states of two barrels, the infusion of
    /// the second barrel, and the free switch of the barrel that fires next. Registered once on the first update, before any
    /// save is loaded, in a registry of its own. If it fails, nothing else changes and no double-barreled firearm is offered.
    /// </summary>
    internal static class DoubleBarreledFirearms
    {
        internal const string SecondInfusionSymbol = "KMG.GunChemist.InfusionSecondBarrel";
        internal const string SwitchSymbol = "KMG.Firearms.SwitchBarrel";
        internal const string FireBothSymbol = "KMG.Firearms.FireBothBarrels";
        private const string Phase = "double-barreled-firearms";
        private static ModContext _context;
        private static Handler _handler;
        private static bool _attempted;

        internal static string Status { get; private set; } = "pending";
        internal static bool Ready { get { return Status == "ready"; } }
        internal static BlueprintWeaponEnchantment SecondBarrelInfusion { get; private set; }
        internal static BlueprintAbility SwitchBarrel { get; private set; }
        internal static BlueprintAbility FireBoth { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            EnsureRegistered();
        }

        /// <summary>Registers once. The crafting integration asks for it too, because it may list its firearms in the same update.</summary>
        internal static void EnsureRegistered()
        {
            if (_context == null || _attempted || !BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _attempted = true;
            _context.ModEntry.OnUpdate -= OnUpdate;
            if (BlueprintBootstrap.IsFailed)
            {
                Status = "blocked: core blueprint initialization failed";
                return;
            }
            LibraryScriptableObject library = BlueprintBootstrap.Library;
            try
            {
                var registry = new BlueprintRegistry(library,
                    BlueprintManifestGeneration.Shared.For(library, Path.GetDirectoryName(_context.Assembly.Location)), _context.Logger);
                try
                {
                    BlueprintWeaponEnchantment infusion = registry.Register(SecondInfusionSymbol,
                        () => GunChemistBlueprints.CreateInfusionEnchantment("KMG_GunChemist_InfusionSecondBarrel"));
                    BlueprintAbility change = registry.Register(SwitchSymbol, CreateSwitch);
                    BlueprintAbility both = registry.Register(FireBothSymbol, CreateFireBoth);
                    FirearmRuntimeState.Extend(released => FirearmStateTokenBlueprints.RegisterDoubleBarreled(registry, released));
                    DoubleBarreledFamily[] families = DoubleBarreledFamilies.Register(registry, library);
                    BlueprintAbility makeUp = Classes.GunTrainingMakeUp.Register(registry);
                    OwnedIconAssignments.ApplyLate(registry, DoubleBarreledCatalog.Kinds.Select(DoubleBarreledCatalog.ItemSymbol).Concat(new[] { SwitchSymbol, FireBothSymbol }).ToArray());
                    // After the icons, which the magic items share with the plain ones.
                    ProgressionWeaponBlueprintEntry[] magic = ProgressionWeaponBlueprints.RegisterDoubleBarreled(registry,
                        BlueprintBootstrap.ProgressionWeapons, families, _context.Logger);
                    foreach (DoubleBarreledFamily family in families)
                        family.Magic = magic.Where(value => value.Spec.Family == Acquisition.ProgressionWeaponCatalog.FamilyOf(family.Kind)).ToArray();
                    SecondBarrelInfusion = infusion;
                    SwitchBarrel = change;
                    FireBoth = both;
                    DoubleBarreledFamilies.Publish(families, _context.FeatureModules.Active.Gunslinger);
                    if (_context.FeatureModules.Active.Gunslinger) Classes.GunTrainingMakeUp.Publish(makeUp);
                    BlueprintBootstrap.ProgressionWeapons.Extend(magic.Where(value => value.OfferedByProgression).ToArray());
                    // Last, because these only add choices that two other mods offer. Without them the firearms still work.
                    Offer("favored-class", () => FavoredClass.FavoredClassBlueprints.RegisterDoubleBarreled(registry, library,
                        BlueprintBootstrap.GunslingerClass, BlueprintBootstrap.FavoredClassLeaves, families));
                    Offer("martial-performance", () => Compatibility.CustomWeaponMartialPerformancePublication.RegisterDoubleBarreled(
                        library, registry, families, _context.FeatureModules.Active.Gunslinger));
                }
                catch
                {
                    registry.RollbackAll();
                    throw;
                }
                _handler = new Handler();
                EventBus.Subscribe(_handler);
                Status = "ready";
                DoubleBarreledStock.Publish(library, DoubleBarreledFamilies.All, _context.FeatureModules.Active.Gunslinger, _context.Logger);
                _context.Logger.Info(Phase, "initialize.complete", Status);
            }
            catch (Exception exception)
            {
                Status = "failed: " + exception.GetType().Name;
                _context.Logger.Failure(Phase, "initialize.failed",
                    "Double-barreled firearms are not available. Every other firearm is unchanged.", exception);
            }
        }

        private static void Offer(string what, Action action)
        {
            try { action(); }
            catch (Exception exception)
            {
                _context.Logger.Failure(Phase, what + ".unavailable",
                    "The double-barreled firearms are missing from one list of choices. Nothing else changes.", exception);
            }
        }

        private static BlueprintAbility CreateSwitch()
        {
            var ability = ScriptableObject.CreateInstance<BlueprintAbility>();
            ability.name = "KMG_Firearms_SwitchBarrel_Ability";
            BlueprintUnitFactAccess.Resolve().Configure(ability,
                LocalizationService.Create("KMG.Firearms.SwitchBarrel.Name", "Switch Barrel"),
                LocalizationService.Create("KMG.Firearms.SwitchBarrel.Description",
                    "As a free action, choose the other loaded barrel of your double-barreled firearm to fire next. The rounds stay where they are. " +
                    "Otherwise, the round you loaded first fires first."),
                BlueprintBootstrap.ReloadTestMusketAbility.Icon);
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.CanTargetPoint = ability.CanTargetEnemies = ability.CanTargetFriends = false;
            ability.SpellResistance = false;
            ability.ActionType = UnitCommand.CommandType.Free;
            ability.SetIsFullRoundAction(false);
            ability.NeedEquipWeapons = true;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            ability.ActionBarAutoFillIgnored = false;
            ability.ResourceAssetIds = Array.Empty<string>();
            ability.LocalizedDuration = LocalizationService.Create("KMG.Firearms.SwitchBarrel.Duration", "Instantaneous");
            ability.LocalizedSavingThrow = LocalizationService.Create("KMG.Firearms.SwitchBarrel.Save", "None");
            var logic = ScriptableObject.CreateInstance<SwitchBarrelAbilityLogic>();
            logic.name = "$KMG_Firearms_SwitchBarrel";
            ability.ComponentsArray = new BlueprintComponent[] { logic };
            return ability;
        }

        internal static bool IsFireBoth(BlueprintAbility ability)
        {
            return !ReferenceEquals(ability, null) && ReferenceEquals(ability, FireBoth);
        }

        private static BlueprintAbility CreateFireBoth()
        {
            var ability = ScriptableObject.CreateInstance<BlueprintAbility>();
            ability.name = "KMG_Firearms_FireBothBarrels_Ability";
            BlueprintUnitFactAccess.Resolve().Configure(ability,
                LocalizationService.Create("KMG.Firearms.FireBothBarrels.Name", "Fire Both Barrels"),
                LocalizationService.Create("KMG.Firearms.FireBothBarrels.Description",
                    "As a standard action, fire both barrels of your double-barreled firearm at one enemy. Make two attack rolls, each with a –4 penalty. " +
                    "Each shot hits, scores a critical hit and deals damage on its own. Both rounds are used even if the first shot kills the target.\n\n" +
                    "If one or both shots misfire, the firearm breaks once. A broken firearm explodes once."),
                BlueprintBootstrap.ReloadTestMusketAbility.Icon);
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Weapon;
            ability.CanTargetEnemies = true;
            ability.CanTargetSelf = ability.CanTargetFriends = ability.CanTargetPoint = false;
            ability.SpellResistance = false;
            ability.NeedEquipWeapons = true;
            ability.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            ability.EffectOnAlly = AbilityEffectOnUnit.None;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Special;
            ability.ActionType = UnitCommand.CommandType.Standard;
            ability.SetIsFullRoundAction(false);
            ability.ActionBarAutoFillIgnored = false;
            ability.ResourceAssetIds = Array.Empty<string>();
            ability.LocalizedDuration = LocalizationService.Create("KMG.Firearms.FireBothBarrels.Duration", "Instantaneous");
            ability.LocalizedSavingThrow = LocalizationService.Create("KMG.Firearms.FireBothBarrels.Save", "None");
            var logic = ScriptableObject.CreateInstance<FireBothBarrelsAbilityLogic>();
            logic.name = "$KMG_Firearms_FireBothBarrels";
            ability.ComponentsArray = new BlueprintComponent[] { logic };
            return ability;
        }

        /// <summary>The held firearm whose barrel can be switched now: with two pistols, the one the player acts with.</summary>
        internal static bool TryTarget(UnitDescriptor unit, out ExactEquippedFirearmContext firearm)
        {
            string ignored;
            return ExactEquippedFirearmResolver.TryResolveActionTarget(unit, HasChoice, out firearm, out ignored) &&
                firearm != null && HasChoice(firearm);
        }

        private static bool HasChoice(ExactEquippedFirearmContext firearm)
        {
            FirearmBarrels barrels = firearm.Firearm.Repository.State.Barrels;
            return barrels != null && barrels.HasChoice;
        }

        internal static FirearmState Switch(UnitDescriptor unit)
        {
            ExactEquippedFirearmContext firearm;
            if (!TryTarget(unit, out firearm)) throw new InvalidOperationException(FirearmBarrelPresentation.OneChoice);
            FirearmState after = FirearmRuntimeState.Service.Transition(firearm.Weapon,
                state => FirearmStateMachine.SelectBarrel(state, 1 - state.NextBarrel)).Repository.State;
            NativeCombatLog.Publish("firearms", "switch-barrel-log.failed",
                PlayerCombatLogLine.Compose(FirearmBarrelPresentation.Switched(after.Barrels), firearm.Firearm.ItemDisplayName),
                "The barrel was switched, but its combat-log line failed.");
            return after;
        }

        private static bool HoldsDoubleBarrel(UnitDescriptor unit)
        {
            if (unit.Body == null) return false;
            return new[] { unit.Body.PrimaryHand, unit.Body.SecondaryHand }.Any(hand =>
            {
                FirearmDefinition definition;
                return hand != null && ExactEquippedFirearmResolver.TryReadFirearmDefinition(hand.MaybeWeapon, out definition) && definition.HasTwoBarrels;
            });
        }

        /// <summary>The unit has the two barrel actions exactly while it holds a double-barreled firearm.</summary>
        internal static void Refresh(UnitDescriptor unit)
        {
            if (unit == null || SwitchBarrel == null || unit.Body != null && unit.Body.IsPolymorphed) return;
            try
            {
                bool holds = HoldsDoubleBarrel(unit);
                foreach (BlueprintAbility action in new[] { SwitchBarrel, FireBoth })
                {
                    Ability fact = unit.Abilities.RawFacts.OfType<Ability>().FirstOrDefault(value => ReferenceEquals(value.Blueprint, action));
                    if (holds && fact == null) unit.AddFact(action);
                    else if (!holds && fact != null) unit.RemoveFact(fact);
                }
            }
            catch (Exception exception)
            {
                _context.Logger.Failure(Phase, "switch.refresh-failed", "The barrel actions could not be updated for this unit.", exception);
            }
        }

        private static void RefreshMakeUp(UnitDescriptor unit)
        {
            try { Classes.GunTrainingMakeUp.Refresh(unit); }
            catch (Exception exception)
            {
                _context.Logger.Failure(Phase, "make-up.refresh-failed", "The missed Gun Training choice could not be checked for this unit.", exception);
            }
        }

        private sealed class Handler : ILevelUpCompleteUIHandler, IUnitEquipmentHandler, IUnitActiveEquipmentSetHandler, IUnitBuffHandler, IAreaLoadingStagesHandler
        {
            public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
            {
                if (slot is HandSlot) Refresh(slot.Owner);
            }

            public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit) { Refresh(unit); }

            public void HandleBuffDidAdded(Kingmaker.UnitLogic.Buffs.Buff buff) { }

            public void HandleBuffDidRemoved(Kingmaker.UnitLogic.Buffs.Buff buff)
            {
                if (buff != null && buff.Blueprint != null && buff.Blueprint.ComponentsArray.Any(component => component is Kingmaker.UnitLogic.Buffs.Polymorph))
                    Refresh(buff.Owner);
            }

            public void OnAreaScenesLoaded() { }

            public void OnAreaLoadingComplete()
            {
                if (Game.Instance == null || Game.Instance.Player == null) return;
                foreach (UnitEntityData unit in Game.Instance.Player.AllCharacters)
                {
                    Refresh(unit.Descriptor);
                    RefreshMakeUp(unit.Descriptor);
                }
            }

            public void HandleLevelUpComplete(UnitEntityData unit, bool isChargen)
            {
                if (unit != null) RefreshMakeUp(unit.Descriptor);
            }
        }
    }

    [Serializable]
    public sealed class FireBothBarrelsAbilityLogic : AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        private Firing.FireBothRefusal _reason;

        public bool IsAvailableFor(AbilityData ability)
        {
            ExactEquippedFirearmContext ignored;
            _reason = Firing.FireBothRuntime.Evaluate(ability, out ignored);
            return _reason == Firing.FireBothRefusal.None;
        }

        public string GetReason() { return Firing.FireBothPolicy.Reason(_reason); }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            if (target == null || target.Unit == null) throw new InvalidOperationException("Fire Both Barrels needs one enemy.");
            Firing.FireBothRuntime.Execute(context, target.Unit);
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }

    [Serializable]
    public sealed class SwitchBarrelAbilityLogic : AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        public bool IsAvailableFor(AbilityData ability)
        {
            ExactEquippedFirearmContext ignored;
            return ability != null && ability.Caster != null && DoubleBarreledFirearms.TryTarget(ability.Caster, out ignored);
        }

        public string GetReason() { return FirearmBarrelPresentation.OneChoice; }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            if (context != null && context.Caster != null)
            {
                try { DoubleBarreledFirearms.Switch(context.Caster.Descriptor); }
                catch (Exception exception)
                {
                    ModContext mod;
                    if (ModContext.TryGet(out mod)) mod.Logger.Failure("double-barreled-firearms", "switch.failed",
                        "The barrel was not switched; both rounds stay as they were.", exception);
                }
            }
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
