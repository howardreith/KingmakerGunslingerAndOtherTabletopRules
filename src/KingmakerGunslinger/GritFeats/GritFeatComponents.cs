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

        // Set when this fact adds the pool; the published starting amount is applied once the native level-up that
        // granted it has fully committed (character creation can leave the new pool full).
        [JsonProperty]
        private bool m_StartPending;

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
                m_StartPending = true;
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

        /// <summary>After the granting level-up commits: the pool holds exactly the published starting amount.</summary>
        internal void ApplyPendingStart()
        {
            if (!m_StartPending || Owner == null || Resource == null) return;
            m_StartPending = false;
            if (HasClassGrit || !Owner.Resources.ContainsResource(Resource)) return;
            int start = GritFeatPolicy.AmateurStartingGrit(ExtraGritRanks);
            int current = Owner.Resources.GetResourceAmount(Resource);
            if (current > start) Owner.Resources.Spend(Resource, current - start);
            else if (current < start) Owner.Resources.Restore(Resource, start - current);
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

    /// <summary>
    /// Amateur Gunslinger's trade for Extra Grit, on the trade option's own feature (Extra Grit itself comes from the
    /// same feature's AddFacts, as one more rank of any Extra Grit already owned). When the trade is applied it
    /// surrenders the Amateur-sourced benefits: Amateur Gunslinger (and so its grit source) and the deed chosen through
    /// Amateur Gunslinger's selection, unless something else also grants that deed (the owned class levels'
    /// progression entries with archetype changes, or a later grant that overwrote the deed's recorded source).
    ///
    /// <para>Engine facts this relies on (decompiled 2.1.7b): the trade is applied by SelectFeature during level-up.
    /// LevelUpController.UpdatePreview rebuilds the preview from the committed unit and replays the remaining actions
    /// whenever a selection is undone, so unselecting the trade restores Amateur ownership before commit; after commit
    /// Kingmaker has no unlevel, and Player.RespecCompanion builds a new unit from level 0. Selection history
    /// (UnitProgressionData.m_Selections) is kept as history: TryRestoreSelectedFeatures re-adds only the native
    /// AllowedForRestoreFeatures list. Deeds have Ranks 1, so a deed granted by both Amateur and the class is one
    /// Feature; it is removed only when Amateur was its only source.</para>
    /// </summary>
    public sealed class AmateurGunslingerTrade : OwnedGameLogicComponent<UnitDescriptor>
    {
        public BlueprintFeatureSelection Amateur;

        public override void OnFactActivate()
        {
            if (Owner == null || Amateur == null || IsReapplying) return;
            Feature amateur = Owner.Progression.Features.Enumerable.FirstOrDefault(feature => feature.Blueprint == Amateur);
            if (amateur == null) return;
            var chosen = Owner.Progression.GetSelectionData(Amateur).SelectionsByLevel.Values
                .SelectMany(features => features).Where(feature => feature != null).Distinct().ToList();
            var removed = new List<string>();
            foreach (BlueprintFeature deed in chosen)
            {
                Feature owned = Owner.Progression.Features.Enumerable.FirstOrDefault(feature => feature.Blueprint == deed);
                if (owned == null) continue;
                bool another = GritFeatPolicy.AmateurDeedHasAnotherSource(!ReferenceEquals(owned.Source, amateur.Source),
                    GrantedByOwnedClassLevels(Owner, deed));
                if (GritFeatPolicy.AmateurTrade(true, 0, another).KeepsChosenDeed) continue;
                Owner.Progression.Features.RemoveFact(owned);
                removed.Add(deed.name);
            }
            Owner.Progression.Features.RemoveFact(amateur);
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Info("grit-feats", "amateur.traded", "unit=" + Owner.CharacterName + ";removedDeeds=" +
                    string.Join(",", removed.ToArray()));
        }

        private static bool GrantedByOwnedClassLevels(UnitDescriptor unit, BlueprintFeature deed)
        {
            foreach (ClassData data in unit.Progression.Classes)
            {
                if (data == null || data.CharacterClass == null || data.CharacterClass.Progression == null) continue;
                ProgressionData progression = unit.Progression.SureProgressionData(data.CharacterClass.Progression);
                if (progression.LevelEntries.Any(entry => entry != null && entry.Level <= data.Level &&
                    entry.Features.Contains(deed))) return true;
            }
            return false;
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

    /// <summary>
    /// Both Amateur trade options require Amateur Gunslinger. Once the trade has been applied in the level-up preview
    /// Amateur Gunslinger is gone, so the options also accept the applied trade: the selection screen then still lets
    /// the player switch to keeping it (the switch unselects first, which rebuilds the preview with Amateur Gunslinger).
    /// </summary>
    public sealed class PrerequisiteAmateurTradeChoice : Prerequisite
    {
        public BlueprintUnitFact Amateur;
        public BlueprintUnitFact Trade;

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            return unit != null && (Amateur != null && unit.HasFact(Amateur) || Trade != null && unit.HasFact(Trade));
        }

        public override string GetUIText()
        {
            return "Amateur Gunslinger";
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

    /// <summary>Applies Amateur Gunslinger's published starting grit once the native level-up has fully committed.</summary>
    [Harmony12.HarmonyPatch(typeof(LevelUpController), "Commit")]
    internal static class AmateurStartingGritAfterCommit
    {
        private static void Postfix(LevelUpController __instance)
        {
            try
            {
                UnitDescriptor unit = __instance == null ? null : __instance.Unit;
                if (unit == null) return;
                foreach (Feature feature in unit.Progression.Features.Enumerable.ToArray())
                    feature.CallComponents<AmateurGritComponent>(component => component.ApplyPendingStart());
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("grit-feats", "amateur.start-after-commit-failed",
                        "Amateur Gunslinger's starting grit could not be applied after level-up.", exception);
            }
        }
    }
}
