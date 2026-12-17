using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerGunslinger.Bootstrap;
using Newtonsoft.Json;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// Retired Amateur Gunslinger's grit-pool record. Amateur Gunslinger (no longer offered) added the shared grit
    /// resource for a character without class grit and recorded that here. The component now grants and restores
    /// nothing; it survives only so a legacy save's record deserializes and the pool Amateur added is removed with the
    /// retired feat, never a pool the class grit feature owns.
    /// </summary>
    public sealed class AmateurGritComponent : OwnedGameLogicComponent<UnitDescriptor>
    {
        public BlueprintAbilityResource Resource;
        public BlueprintUnitFact[] ClassGritFacts = new BlueprintUnitFact[0];

        [JsonProperty]
        private bool m_AddedResource;

        // Released field, kept so legacy component data deserializes; nothing reads it.
#pragma warning disable 0414
        [JsonProperty]
        private bool m_StartPending;
#pragma warning restore 0414

        /// <summary>Whether this retired fact recorded adding the grit pool (read by AmateurRetirement).</summary>
        internal bool AddedResource { get { return m_AddedResource; } }

        private bool HasClassGrit
        {
            get { return Owner != null && ClassGritFacts.Any(fact => fact != null && Owner.HasFact(fact)); }
        }

        public override void OnFactDeactivate()
        {
            if (Owner == null || Resource == null || IsReapplying) return;
            if (m_AddedResource && !HasClassGrit && Owner.Resources.ContainsResource(Resource))
                Owner.Resources.Remove(Resource);
            m_AddedResource = false;
            m_StartPending = false;
        }
    }

    /// <summary>Extra Grit: +2 maximum grit per rank. Class grit starts each day at its maximum, so +2 starting too.</summary>
    public sealed class ExtraGritBonus : OwnedGameLogicComponent<UnitDescriptor>, IResourceAmountBonusHandler, IUnitSubscriber
    {
        public BlueprintAbilityResource Resource;

        public void CalculateMaxResourceAmount(BlueprintAbilityResource resource, ref int bonus)
        {
            if (Fact == null || !Fact.Active || Resource == null || resource != Resource) return;
            bonus += GritFeatPolicy.ExtraGritPerRank * Math.Max(1, Fact.GetRank());
        }
    }

    /// <summary>
    /// Requires the grit class feature, by fact identity (a Gunslinger's Grit or the Mysterious Stranger's alternate
    /// grit). Owning it counts at zero grit points.
    /// </summary>
    public sealed class PrerequisiteGritSource : Prerequisite
    {
        public BlueprintUnitFact[] Sources = new BlueprintUnitFact[0];

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            return unit != null && Sources.Any(source => source != null && unit.HasFact(source));
        }

        public override string GetUIText()
        {
            return "Grit (class feature)";
        }
    }

    /// <summary>Extra Grit can be taken again only by a character with Gunslinger levels.</summary>
    public sealed class PrerequisiteExtraGritRepeat : Prerequisite
    {
        public BlueprintFeature ExtraGrit;
        public BlueprintCharacterClass GunslingerClass;

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null || ExtraGrit == null) return false;
            int ranks = unit.Progression.Features.GetRank(ExtraGrit);
            bool levels = GunslingerClass != null && (unit.Progression.GetClassLevel(GunslingerClass) > 0 ||
                (state != null && state.SelectedClass == GunslingerClass));
            return GritFeatPolicy.MayTakeExtraGrit(true, ranks, levels);
        }

        public override string GetUIText()
        {
            return "At least 1 gunslinger level to take this feat again";
        }
    }

    /// <summary>
    /// Grit feats are offered in the native combat feat selection only for a Gunslinger bonus feat (the Gunslinger's
    /// bonus feats use that selection and accept grit feats); a Fighter or other class's combat bonus feat does not
    /// offer them. Other selections (the general feat) are unaffected.
    /// </summary>
    public sealed class PrerequisiteGritFeatRoute : Prerequisite
    {
        public BlueprintFeatureSelection CombatFeatSelection;
        public BlueprintCharacterClass GunslingerClass;

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (selectionState == null || CombatFeatSelection == null ||
                !ReferenceEquals(selectionState.Selection, CombatFeatSelection)) return true;
            return state != null && GunslingerClass != null && ReferenceEquals(state.SelectedClass, GunslingerClass);
        }

        public override string GetUIText()
        {
            return "Choose as a general feat or a gunslinger bonus feat";
        }
    }
}
