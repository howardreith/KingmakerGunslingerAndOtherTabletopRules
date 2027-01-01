using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using KingmakerGunslinger.Summoning;
using UnityEngine;

namespace KingmakerGunslinger.Blueprints
{
    internal static partial class ExpandedSummoningSpecialBuilder
    {
        private static BlueprintAbility ConfigureLillendDaze32(LibraryScriptableObject library,
            IDictionary<string, BlueprintScriptableObject> bySymbol)
        {
            string symbol = Lillend32Prefix + "Daze";
            var spell = Require<BlueprintAbility>(bySymbol, symbol);
            var native = BlueprintLibraryLookup.RequireExact<BlueprintAbility>(library, StolenLandsDaze.NativeDazeGuid, "native Daze cantrip");
            ExpandedSummoningAbilityBuilder.CopyFields(native, spell);
            spell.name = InternalName(symbol); spell.Parent = null; spell.Type = AbilityType.Spell;
            spell.ActionType = UnitCommand.CommandType.Standard; spell.SetIsFullRoundAction(false);
            spell.SpellResistance = true;
            var nativeEffect = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library,
                StolenLandsDaze.NativeBuffGuid, "native Daze condition");
            var effect = Require<BlueprintBuff>(bySymbol, symbol + "Buff");
            CopyFields(nativeEffect, effect); effect.name = InternalName(symbol + "Buff");
            var activation = OwnDazeActivation32(nativeEffect);
            effect.ComponentsArray = ReplaceDonorParts32<AddFactContextActions>(nativeEffect.ComponentsArray, activation)
                .Concat(new BlueprintComponent[] { ScriptableObject.CreateInstance<RemoveBuffIfCasterIsMissing>(),
                    ScriptableObject.CreateInstance<FeyControlCasterCleanup32>() }).ToArray();
            var immunity = Require<BlueprintBuff>(bySymbol, symbol + "Immunity");
            immunity.name = InternalName(symbol + "Immunity"); immunity.Stacking = StackingType.Replace;
            var nativeBlock = ScriptableObject.CreateInstance<SpecificBuffImmunity>(); nativeBlock.Buff = nativeEffect;
            var privateBlock = ScriptableObject.CreateInstance<SpecificBuffImmunity>(); privateBlock.Buff = effect;
            immunity.ComponentsArray = new BlueprintComponent[] { nativeBlock, privateBlock };
            BlueprintUnitFactAccess.Resolve().Configure(immunity,
                LocalizationService.Create(symbol + ".Immunity.Name", "Daze Immunity"),
                LocalizationService.Create(symbol + ".Immunity.Description", "Immune to Daze for one minute after being affected."), spell.Icon);
            var immune = ScriptableObject.CreateInstance<ContextActionApplyBuff>();
            immune.Buff = immunity; immune.IsNotDispelable = true; immune.IsFromSpell = false;
            // Native ContextActionApplyBuff defaults AsChild=true. This marker
            // must outlive the one-round condition that creates it.
            immune.AsChild = false;
            immune.DurationValue = new ContextDurationValue { Rate = DurationRate.Minutes, BonusValue = Simple(1),
                DiceCountValue = Simple(0), DiceType = Kingmaker.RuleSystem.DiceType.Zero };
            // Only successful effect activation grants immunity. The native
            // RuleApplyBuff immunity component blocks later applications; it
            // does not remove this already active one-round condition.
            activation.Activated = new ActionList { Actions = activation.Activated.Actions.Concat(new GameAction[] { immune }).ToArray() };
            // The save and the one effect on a failed save are this spell's own.
            // Another mod may have rebuilt the native action tree by now, so none
            // of it is read or copied. The flags are the native application's.
            var apply = ScriptableObject.CreateInstance<ContextActionApplyBuff>();
            apply.Buff = effect; apply.Permanent = false; apply.UseDurationSeconds = false;
            apply.IsFromSpell = true; apply.IsNotDispelable = false; apply.ToCaster = false; apply.AsChild = false;
            apply.DurationValue = new ContextDurationValue { Rate = DurationRate.Rounds, BonusValue = Simple(1),
                DiceCountValue = Simple(0), DiceType = Kingmaker.RuleSystem.DiceType.Zero };
            var saved = ScriptableObject.CreateInstance<ContextActionConditionalSaved>();
            saved.Succeed = new ActionList { Actions = Array.Empty<GameAction>() };
            saved.Failed = new ActionList { Actions = new GameAction[] { apply } };
            var run = ScriptableObject.CreateInstance<AbilityEffectRunAction>();
            run.SavingThrowType = Kingmaker.EntitySystem.Stats.SavingThrowType.Will;
            run.Actions = new ActionList { Actions = new GameAction[] { saved } };
            var refuse = ScriptableObject.CreateInstance<AbilityTargetHasFact>();
            refuse.Inverted = true; refuse.CheckedFacts = new BlueprintUnitFact[] { immunity };
            // Targeting, descriptors and visuals still come from the native spell,
            // with whatever another mod has corrected there. That it is a cantrip
            // is this spell's own fact.
            spell.ComponentsArray = ReplaceDonorParts32<AbilityApplyEffect>(native.ComponentsArray.Where(value =>
                    !(value is SpellListComponent) && !(value is CantripComponent) && !StolenLandsDaze.IsMarkerRefusal(value)), run)
                .Concat(new BlueprintComponent[] { ScriptableObject.CreateInstance<CantripComponent>(), refuse }).ToArray();
            if (spell.GetComponents<CantripComponent>().Count() != 1 || !spell.SpellResistance ||
                spell.GetComponents<AbilityApplyEffect>().Count() != 1 || effect.GetComponents<AddFactContextActions>().Count() != 1)
                throw new InvalidOperationException("The private Lillend Daze is not one cantrip with one effect that spell resistance can stop.");
            // CopyFields also copies native target-checker caches. Rebuild
            // them after adding this private immunity restriction.
            AlternateSummoningAdapterBuilder.ResetComponentCaches(spell);
            BlueprintUnitFactAccess.Resolve().Configure(spell,
                LocalizationService.Create(symbol + ".Name", "Daze"),
                LocalizationService.Create(symbol + ".Description",
                    "A humanoid of 4 Hit Dice or fewer takes no actions for one round. Will negates; spell resistance applies. Once affected, the creature is immune to Daze for one minute."), spell.Icon);
            return spell;
        }

        /// <summary>
        /// Private copies of the donor's components, with one own component where the donor's first T stood. No donor T is
        /// cloned: an action tree can hold conditions, and the clone helper would share those with the donor.
        /// </summary>
        private static BlueprintComponent[] ReplaceDonorParts32<T>(IEnumerable<BlueprintComponent> donor, BlueprintComponent own)
            where T : BlueprintComponent
        {
            var result = new List<BlueprintComponent>();
            foreach (BlueprintComponent component in donor.Where(value => value != null))
                if (!(component is T)) result.Add(ExpandedSummoningAbilityBuilder.DeepCloneComponent(component));
                else if (!result.Contains(own)) result.Add(own);
            if (!result.Contains(own)) result.Add(own);
            return result.ToArray();
        }

        /// <summary>The native condition's visual on activation, and nothing else another mod may have put there.</summary>
        private static AddFactContextActions OwnDazeActivation32(BlueprintBuff nativeEffect)
        {
            var activation = ScriptableObject.CreateInstance<AddFactContextActions>();
            activation.Activated = new ActionList { Actions = nativeEffect.GetComponents<AddFactContextActions>()
                .SelectMany(value => value.Activated?.Actions ?? Array.Empty<GameAction>()).OfType<ContextActionSpawnFx>()
                .Select(value => (GameAction)ExpandedSummoningAbilityBuilder.DeepCloneComponentObject(value)).ToArray() };
            activation.Deactivated = new ActionList { Actions = Array.Empty<GameAction>() };
            activation.NewRound = new ActionList { Actions = Array.Empty<GameAction>() };
            return activation;
        }
    }
}
