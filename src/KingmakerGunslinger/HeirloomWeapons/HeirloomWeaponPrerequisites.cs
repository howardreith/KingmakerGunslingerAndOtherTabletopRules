using System;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerGunslinger.EasternWeapons;

namespace KingmakerGunslinger.HeirloomWeapons
{
    /// <summary>
    /// The character's own race, exactly as Favored Class gates its racial
    /// heirlooms (Elven Curve Blade: Elf). This is a KMG type on purpose:
    /// TweakOrTreatHeirloomResolver counts Favored Class's race prerequisite
    /// and the native PrerequisiteFeature across the same foreign list, so
    /// using either here would make its next reconciliation fail closed.
    /// </summary>
    [Serializable]
    public sealed class PrerequisiteHeirloomRace : Prerequisite
    {
        public BlueprintRace Race;

        public override bool Check(FeatureSelectionState selectionState,
            UnitDescriptor unit, LevelUpState state)
        {
            return Race != null && unit != null &&
                ReferenceEquals(unit.Progression.Race, Race);
        }

        public override string GetUIText()
        { return Race == null ? string.Empty : Race.Name; }
    }

    /// <summary>
    /// Katana proficiency in either form: the exotic category itself, or
    /// two-handed training. The native proficiency prerequisites see only the
    /// category, which broad martial training deliberately never grants.
    /// </summary>
    [Serializable]
    public sealed class PrerequisiteHeirloomKatanaProficiency : Prerequisite
    {
        public bool Proficient;

        public override bool Check(FeatureSelectionState selectionState,
            UnitDescriptor unit, LevelUpState state)
        {
            return unit != null &&
                EasternWeaponProficiencyRuntime.HasAnyKatanaTraining(unit) ==
                    Proficient;
        }

        public override string GetUIText()
        {
            // The native proficiency prerequisites' own localized wording.
            string heading = Proficient ?
                UIStrings.Instance.Tooltips.HasProficiencies :
                UIStrings.Instance.Tooltips.NoProficiencies;
            return heading + ":\n" + LocalizedTexts.Instance.Stats.GetText(
                EasternWeaponCategoryRuntime.Category(
                    EasternWeaponFamily.Katana));
        }
    }
}
