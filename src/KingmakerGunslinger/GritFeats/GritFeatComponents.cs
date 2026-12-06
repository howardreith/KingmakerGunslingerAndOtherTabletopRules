using System;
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
using Newtonsoft.Json;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// Amateur Gunslinger's grit, on the one shared grit resource (no parallel pool). It applies only while the unit has
    /// no class grit: it adds the resource if absent (and removes only what it added), caps it at the Wisdom modifier
    /// (minimum 1) plus Extra Grit, and after a successful rest sets the pool to its starting value (1 plus 2 per Extra
    /// Grit) instead of the class's reset to maximum. Grit is regained normally up to the cap.
    /// </summary>
    public sealed class AmateurGritComponent : OwnedGameLogicComponent<UnitDescriptor>,
        IResourceAmountBonusHandler, IUnitSubscriber, IRestFinishedHandler, IGlobalSubscriber
    {
        public BlueprintAbilityResource Resource;
        public BlueprintUnitFact[] ClassGritFacts = new BlueprintUnitFact[0];
        public BlueprintFeature ExtraGrit;

        [JsonProperty]
        private bool m_AddedResource;

        private bool HasClassGrit
        {
            get { return Owner != null && ClassGritFacts.Any(fact => fact != null && Owner.HasFact(fact)); }
        }

        private int ExtraGritRanks
        {
            get { return Owner == null || ExtraGrit == null ? 0 : Owner.Progression.Features.GetRank(ExtraGrit); }
        }

        public override void OnFactActivate()
        {
            if (Owner == null || Resource == null || IsReapplying) return;
            if (!Owner.Resources.ContainsResource(Resource))
            {
                Owner.Resources.Add(Resource, false);
                m_AddedResource = true;
                if (!HasClassGrit) Owner.Resources.Restore(Resource, GritFeatPolicy.AmateurStartingGrit(ExtraGritRanks));
            }
        }

        public override void OnFactDeactivate()
        {
            if (Owner == null || Resource == null || IsReapplying) return;
            if (m_AddedResource && !HasClassGrit) Owner.Resources.Remove(Resource);
            m_AddedResource = false;
        }

        public void CalculateMaxResourceAmount(BlueprintAbilityResource resource, ref int bonus)
        {
            if (Fact == null || !Fact.Active || Resource == null || resource != Resource || Owner == null || HasClassGrit)
                return;
            // The resource base is 1; add the Wisdom modifier above that floor, as class grit does.
            int modifier = Math.Max(1, Owner.Stats.Wisdom.Bonus);
            bonus += modifier - 1;
        }

        public void HandleRestFinished(RestStatus status)
        {
            if (status == null || (status.Result & RestResult.Success) == 0 || Owner == null || Resource == null ||
                HasClassGrit || !Owner.Resources.ContainsResource(Resource)) return;
            int start = GritFeatPolicy.AmateurStartingGrit(ExtraGritRanks);
            int current = Owner.Resources.GetResourceAmount(Resource);
            if (current > start) Owner.Resources.Spend(Resource, current - start);
            else if (current < start) Owner.Resources.Restore(Resource, start - current);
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

    /// <summary>Requires grit: a class grit feature or Amateur Gunslinger (by fact identity).</summary>
    public sealed class PrerequisiteGritSource : Prerequisite
    {
        public BlueprintUnitFact[] Sources = new BlueprintUnitFact[0];

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            return unit != null && Sources.Any(source => source != null && unit.HasFact(source));
        }

        public override string GetUIText()
        {
            return "Grit (the grit class feature or Amateur Gunslinger)";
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
            return "Taken again only with Gunslinger levels";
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
            return "Grit feat (Gunslinger bonus feat or general feat)";
        }
    }
}
