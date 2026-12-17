using System;
using System.Collections.Generic;
using System.Globalization;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerGunslinger.Presentation;
using UnityEngine;

namespace KingmakerGunslinger.Blueprints
{
    internal sealed class GunslingerClassBlueprintSet
    {
        internal GunslingerClassBlueprintSet(BlueprintCharacterClass characterClass,
            BlueprintProgression progression, BlueprintFeature proficiencies,
            ArchetypeProficiencyBlueprintSet archetypeProficiencies,
            BlueprintFeature[] deedTiers,
            BlueprintFeature gunsmithing,
            GritBlueprintSet grit, DeadeyeBlueprintSet deadeye,
            GunslingerDodgeBlueprintSet dodge, QuickClearBlueprintSet quickClear,
            NimbleBlueprintSet nimble, BlueprintFeature initiative,
            PistolWhipBlueprintSet pistolWhip, UtilityShotBlueprintSet utilityShot,
            GunTrainingBlueprintSet gunTraining, DeadShotBlueprintSet deadShot,
            StartlingShotBlueprintSet startlingShot,
            TargetingArmsBlueprintSet targetingArms,
            TargetingHeadBlueprintSet targetingHead,
            TargetingTorsoBlueprintSet targetingTorso,
            TargetingLegsBlueprintSet targetingLegs,
            BleedingWoundBlueprintSet bleedingWound,
            ExpertLoadingBlueprintSet expertLoading,
            LightningReloadBlueprintSet lightningReload,
            EvasiveBlueprintSet evasive, MenacingShotBlueprintSet menacingShot,
            SlingersLuckBlueprintSet slingersLuck, BlueprintFeature cheatDeath,
            DeathsShotBlueprintSet deathsShot,
            StunningShotBlueprintSet stunningShot, TrueGritBlueprintSet trueGrit)
        {
            CharacterClass = characterClass ?? throw new ArgumentNullException("characterClass");
            Progression = progression ?? throw new ArgumentNullException("progression");
            Proficiencies = proficiencies ?? throw new ArgumentNullException("proficiencies");
            ArchetypeProficiencies = archetypeProficiencies ??
                throw new ArgumentNullException("archetypeProficiencies");
            DeedTiers = deedTiers ?? throw new ArgumentNullException("deedTiers");
            Gunsmithing = gunsmithing ?? throw new ArgumentNullException("gunsmithing");
            Grit = grit ?? throw new ArgumentNullException("grit");
            Deadeye = deadeye ?? throw new ArgumentNullException("deadeye");
            Dodge = dodge ?? throw new ArgumentNullException("dodge");
            QuickClear = quickClear ?? throw new ArgumentNullException("quickClear");
            Nimble = nimble ?? throw new ArgumentNullException("nimble");
            Initiative = initiative ?? throw new ArgumentNullException("initiative");
            PistolWhip = pistolWhip ?? throw new ArgumentNullException("pistolWhip");
            UtilityShot = utilityShot ?? throw new ArgumentNullException("utilityShot");
            GunTraining = gunTraining ?? throw new ArgumentNullException("gunTraining");
            DeadShot = deadShot ?? throw new ArgumentNullException("deadShot");
            StartlingShot = startlingShot ??
                throw new ArgumentNullException("startlingShot");
            TargetingArms = targetingArms ??
                throw new ArgumentNullException("targetingArms");
            TargetingHead = targetingHead ??
                throw new ArgumentNullException("targetingHead");
            TargetingTorso = targetingTorso ??
                throw new ArgumentNullException("targetingTorso");
            TargetingLegs = targetingLegs ??
                throw new ArgumentNullException("targetingLegs");
            BleedingWound = bleedingWound ??
                throw new ArgumentNullException("bleedingWound");
            ExpertLoading = expertLoading ??
                throw new ArgumentNullException("expertLoading");
            LightningReload = lightningReload ??
                throw new ArgumentNullException("lightningReload");
            Evasive = evasive ?? throw new ArgumentNullException("evasive");
            MenacingShot = menacingShot ??
                throw new ArgumentNullException("menacingShot");
            SlingersLuck = slingersLuck ??
                throw new ArgumentNullException("slingersLuck");
            CheatDeath = cheatDeath ?? throw new ArgumentNullException("cheatDeath");
            DeathsShot = deathsShot ?? throw new ArgumentNullException("deathsShot");
            StunningShot = stunningShot ??
                throw new ArgumentNullException("stunningShot");
            TrueGrit = trueGrit ?? throw new ArgumentNullException("trueGrit");
        }
        internal BlueprintCharacterClass CharacterClass { get; private set; }
        internal BlueprintProgression Progression { get; private set; }
        internal BlueprintFeature Proficiencies { get; private set; }
        internal ArchetypeProficiencyBlueprintSet ArchetypeProficiencies
        { get; private set; }
        internal BlueprintFeature[] DeedTiers { get; private set; }
        internal BlueprintFeature Gunsmithing { get; private set; }
        internal GritBlueprintSet Grit { get; private set; }
        internal DeadeyeBlueprintSet Deadeye { get; private set; }
        internal GunslingerDodgeBlueprintSet Dodge { get; private set; }
        internal QuickClearBlueprintSet QuickClear { get; private set; }
        internal NimbleBlueprintSet Nimble { get; private set; }
        internal BlueprintFeature Initiative { get; private set; }
        internal PistolWhipBlueprintSet PistolWhip { get; private set; }
        internal UtilityShotBlueprintSet UtilityShot { get; private set; }
        internal GunTrainingBlueprintSet GunTraining { get; private set; }
        internal DeadShotBlueprintSet DeadShot { get; private set; }
        internal StartlingShotBlueprintSet StartlingShot { get; private set; }
        internal TargetingArmsBlueprintSet TargetingArms { get; private set; }
        internal TargetingHeadBlueprintSet TargetingHead { get; private set; }
        internal TargetingTorsoBlueprintSet TargetingTorso { get; private set; }
        internal TargetingLegsBlueprintSet TargetingLegs { get; private set; }
        internal BleedingWoundBlueprintSet BleedingWound { get; private set; }
        internal ExpertLoadingBlueprintSet ExpertLoading { get; private set; }
        internal LightningReloadBlueprintSet LightningReload { get; private set; }
        internal EvasiveBlueprintSet Evasive { get; private set; }
        internal MenacingShotBlueprintSet MenacingShot { get; private set; }
        internal SlingersLuckBlueprintSet SlingersLuck { get; private set; }
        internal BlueprintFeature CheatDeath { get; private set; }
        internal DeathsShotBlueprintSet DeathsShot { get; private set; }
        internal StunningShotBlueprintSet StunningShot { get; private set; }
        internal TrueGritBlueprintSet TrueGrit { get; private set; }
        internal MysteriousStrangerBlueprintSet MysteriousStranger { get; set; }
        internal PistoleroBlueprintSet Pistolero { get; set; }
        internal MusketMasterBlueprintSet MusketMaster { get; set; }
        internal int Count { get { return 5 + ArchetypeProficiencies.Count + Grit.Count + Deadeye.Count + Dodge.Count + QuickClear.Count + Nimble.Count + PistolWhip.Count + UtilityShot.Count + GunTraining.Count + DeadShot.Count + StartlingShot.Count + TargetingArms.Count + TargetingHead.Count + TargetingTorso.Count + TargetingLegs.Count + BleedingWound.Count + ExpertLoading.Count + LightningReload.Count + Evasive.Count + MenacingShot.Count + SlingersLuck.Count + DeathsShot.Count + StunningShot.Count + TrueGrit.Count + (MysteriousStranger == null ? 0 : MysteriousStranger.Count) + (Pistolero == null ? 0 : Pistolero.Count) + (MusketMaster == null ? 0 : MusketMaster.Count); } }
    }

    internal sealed class GunslingerClassCatalogPublication
    {
        private readonly BlueprintCharacterClass[] _previous;
        private readonly BlueprintCharacterClass[] _published;

        internal GunslingerClassCatalogPublication(BlueprintCharacterClass[] previous,
            BlueprintCharacterClass[] published)
        {
            _previous = previous;
            _published = published;
        }

        internal void Rollback()
        {
            BlueprintRoot root = BlueprintRoot.Instance;
            if (root == null || root.Progression == null ||
                !ReferenceEquals(root.Progression.CharacterClasses, _published))
                throw new InvalidOperationException(
                    "Gunslinger class catalog changed after publication; rollback refused.");
            root.Progression.CharacterClasses = _previous;
        }
    }

    internal static class GunslingerClassBlueprints
    {
        internal const string ClassSymbol = "KMG.Classes.GunslingerClass";
        internal const string ProgressionSymbol = "KMG.Classes.GunslingerProgression";
        internal const string ProficienciesSymbol = "KMG.Classes.GunslingerProficiencies";

        private const string FighterClassGuid = "48ac8db94d5de7645906c7d0ad3bcfbd";
        private const string AnimalClassGuid = "4cd1757a0eea7694ba5c933729a53920";
        private const string FullBaseAttackGuid = "b3057560ffff3514299e8b93e7648a9d";
        private const string GoodSaveGuid = "ff4662bde9e75f145853417313842751";
        private const string PoorSaveGuid = "dc0c7c1aba755c54f96c089cdf7d14a3";
        private const string SimpleWeaponGuid = "e70ecf1ed95ca2f40b754f1adb22bbdd";
        private const string MartialWeaponGuid = "203992ef5b35c864390b4e4a1e200629";
        private const string LightArmorGuid = "6d3728d4e9c9898458fe5e9532951132";
        private const string FighterBonusFeatSelectionGuid =
            "41c8486641f7d6d4283ca9dae4147a9f";

        internal static GunslingerClassBlueprintSet Register(
            LibraryScriptableObject library, BlueprintRegistry registry,
            BlueprintFeature firearmProficiency,
            FirearmScopedProficiencyBlueprintSet scopedProficiencies,
            BlueprintFeature legacyFirearmProficiency,
            BlueprintFeature gunsmithing,
            BlueprintItemWeapon startingPistol,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            BlueprintItem gunsmithKit)
        {
            if (library == null) throw new ArgumentNullException("library");
            if (registry == null) throw new ArgumentNullException("registry");
            if (firearmProficiency == null) throw new ArgumentNullException("firearmProficiency");
            if (scopedProficiencies == null)
                throw new ArgumentNullException("scopedProficiencies");
            if (legacyFirearmProficiency == null)
                throw new ArgumentNullException("legacyFirearmProficiency");
            if (gunsmithing == null) throw new ArgumentNullException("gunsmithing");
            if (startingPistol == null) throw new ArgumentNullException("startingPistol");
            if (blackPowder == null) throw new ArgumentNullException("blackPowder");
            if (leadBall == null) throw new ArgumentNullException("leadBall");
            if (gunsmithKit == null) throw new ArgumentNullException("gunsmithKit");

            BlueprintCharacterClass fighter = BlueprintLibraryLookup.RequireExact<BlueprintCharacterClass>(
                library, FighterClassGuid, "Gunslinger starting-gold source Fighter class");
            BlueprintCharacterClass animal = BlueprintLibraryLookup.RequireExact<BlueprintCharacterClass>(
                library, AnimalClassGuid, "native animal-companion class excluded like Fighter");
            BlueprintStatProgression fullBab = BlueprintLibraryLookup.RequireExact<BlueprintStatProgression>(
                library, FullBaseAttackGuid, "full base attack progression");
            BlueprintStatProgression goodSave = BlueprintLibraryLookup.RequireExact<BlueprintStatProgression>(
                library, GoodSaveGuid, "good save progression");
            BlueprintStatProgression poorSave = BlueprintLibraryLookup.RequireExact<BlueprintStatProgression>(
                library, PoorSaveGuid, "poor save progression");
            BlueprintFeature simple = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(
                library, SimpleWeaponGuid, "simple weapon proficiency");
            BlueprintFeature martial = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(
                library, MartialWeaponGuid, "martial weapon proficiency");
            BlueprintFeature lightArmor = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(
                library, LightArmorGuid, "light armor proficiency");
            BlueprintFeatureSelection bonusFeats =
                BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(
                    library, FighterBonusFeatSelectionGuid,
                    "native Fighter combat-feat selection");

            BlueprintFeature proficiencies = registry.Register<BlueprintFeature>(
                ProficienciesSymbol, () => CreateProficiencies(simple, martial,
                    lightArmor, firearmProficiency));
            ArchetypeProficiencyBlueprintSet archetypeProficiencies =
                ArchetypeProficiencyBlueprints.Register(registry, simple,
                    martial, lightArmor, scopedProficiencies);
            FirearmScopedProficiencyBlueprints.AttachScopeReconciliation(
                proficiencies, archetypeProficiencies, firearmProficiency,
                scopedProficiencies, legacyFirearmProficiency);
            BlueprintCharacterClass characterClass = registry.Register<BlueprintCharacterClass>(
                ClassSymbol, () => CreateClass(fighter, animal, fullBab, goodSave, poorSave,
                    startingPistol, blackPowder, leadBall, gunsmithKit));
            GritBlueprintSet grit = GritBlueprints.Register(registry, characterClass);
            DeadeyeBlueprintSet deadeye = DeadeyeBlueprints.Register(registry,
                grit.Resource);
            GunslingerDodgeBlueprintSet dodge =
                GunslingerDodgeBlueprints.Register(registry, grit.Resource);
            QuickClearBlueprintSet quickClear = QuickClearBlueprints.Register(registry);
            NimbleBlueprintSet nimble = NimbleBlueprints.Register(registry);
            BlueprintFeature initiative = GunslingerInitiativeBlueprints.Register(
                registry, grit.Resource);
            PistolWhipBlueprintSet pistolWhip = PistolWhipBlueprints.Register(
                registry, startingPistol);
            UtilityShotBlueprintSet utilityShot = UtilityShotBlueprints.Register(registry);
            GunTrainingBlueprintSet gunTraining = GunTrainingBlueprints.Register(registry);
            DeadShotBlueprintSet deadShot = DeadShotBlueprints.Register(registry);
            StartlingShotBlueprintSet startlingShot =
                StartlingShotBlueprints.Register(registry);
            TargetingArmsBlueprintSet targetingArms =
                TargetingArmsBlueprints.Register(registry);
            TargetingHeadBlueprintSet targetingHead =
                TargetingHeadBlueprints.Register(registry);
            TargetingTorsoBlueprintSet targetingTorso =
                TargetingTorsoBlueprints.Register(registry);
            TargetingLegsBlueprintSet targetingLegs =
                TargetingLegsBlueprints.Register(registry);
            BleedingWoundBlueprintSet bleedingWound =
                BleedingWoundBlueprints.Register(registry);
            ExpertLoadingBlueprintSet expertLoading =
                ExpertLoadingBlueprints.Register(registry);
            LightningReloadBlueprintSet lightningReload =
                LightningReloadBlueprints.Register(registry, blackPowder, leadBall);
            EvasiveBlueprintSet evasive = EvasiveBlueprints.Register(library,
                registry, grit.Resource, characterClass);
            MenacingShotBlueprintSet menacingShot =
                MenacingShotBlueprints.Register(library, registry);
            SlingersLuckBlueprintSet slingersLuck =
                SlingersLuckBlueprints.Register(registry, grit.Resource,
                    characterClass);
            BlueprintFeature cheatDeath = CheatDeathBlueprints.Register(registry,
                grit.Resource, characterClass);
            DeathsShotBlueprintSet deathsShot = DeathsShotBlueprints.Register(
                registry, grit.Resource, characterClass);
            StunningShotBlueprintSet stunningShot = StunningShotBlueprints.Register(
                library, registry, grit.Resource, characterClass);
            TrueGritBlueprintSet trueGrit = TrueGritBlueprints.Register(registry);
            BlueprintFeature[] deedTiers = DeedTierBlueprints.Register(registry);
            BlueprintProgression progression = registry.Register<BlueprintProgression>(
                ProgressionSymbol, () => CreateProgression());

            characterClass.Progression = progression;
            progression.Classes = new[] { characterClass };
            progression.LevelEntries = CreateLevelEntries(proficiencies, gunsmithing, grit.Feature,
                deadeye.Feature, dodge.Feature, quickClear.Feature, nimble.Features);
            progression.LevelEntries[2].Features.Add(initiative);
            progression.LevelEntries[2].Features.Add(pistolWhip.Feature);
            progression.LevelEntries[2].Features.Add(utilityShot.Feature);
            foreach (int level in Classes.BonusFeatProgression.Levels)
                progression.LevelEntries[level - 1].Features.Add(bonusFeats);
            foreach (int level in Classes.GunTrainingProgression.Levels)
                progression.LevelEntries[level - 1].Features.Add(gunTraining.Selection);
            progression.LevelEntries[6].Features.Add(deadShot.Feature);
            progression.LevelEntries[6].Features.Add(startlingShot.Feature);
            progression.LevelEntries[6].Features.Add(targetingArms.Feature);
            progression.LevelEntries[6].Features.Add(targetingHead.Feature);
            progression.LevelEntries[6].Features.Add(targetingTorso.Feature);
            progression.LevelEntries[6].Features.Add(targetingLegs.Feature);
            progression.LevelEntries[10].Features.Add(bleedingWound.Feature);
            progression.LevelEntries[10].Features.Add(expertLoading.Feature);
            progression.LevelEntries[10].Features.Add(lightningReload.Feature);
            progression.LevelEntries[14].Features.Add(evasive.Feature);
            progression.LevelEntries[14].Features.Add(menacingShot.Feature);
            progression.LevelEntries[14].Features.Add(slingersLuck.Feature);
            progression.LevelEntries[18].Features.Add(cheatDeath);
            progression.LevelEntries[18].Features.Add(deathsShot.Feature);
            progression.LevelEntries[18].Features.Add(stunningShot.Feature);
            progression.LevelEntries[19].Features.Add(trueGrit.Selection);
            progression.LevelEntries[19].Features.Add(trueGrit.Selection);
            BlueprintFeature[] individualDeeds = { deadeye.Feature, dodge.Feature,
                quickClear.Feature, deadShot.Feature, startlingShot.Feature,
                targetingArms.Feature, targetingHead.Feature, targetingTorso.Feature,
                targetingLegs.Feature, bleedingWound.Feature, expertLoading.Feature,
                lightningReload.Feature, evasive.Feature, menacingShot.Feature,
                slingersLuck.Feature, cheatDeath, deathsShot.Feature,
                stunningShot.Feature };
            foreach (BlueprintFeature deed in individualDeeds) deed.HideInUI = true;
            for (int index = 0; index < deedTiers.Length; index++)
                progression.LevelEntries[DeedTierBlueprints.Levels[index] - 1]
                    .Features.Add(deedTiers[index]);
            PlayerFacingPresentation.Apply(progression, characterClass.Icon);
            PlayerFacingPresentation.ConfigureTracks(progression,
                deedTiers, nimble.Features,
                Repeat(bonusFeats, Classes.BonusFeatProgression.Levels.Length),
                Repeat(gunTraining.Selection, Classes.GunTrainingProgression.Levels.Length));
            Validate(characterClass, progression, proficiencies, animal, fullBab, goodSave,
                poorSave, startingPistol, blackPowder, leadBall, gunsmithKit,
                simple, martial, lightArmor, firearmProficiency);
            var set = new GunslingerClassBlueprintSet(characterClass, progression,
                proficiencies, archetypeProficiencies, deedTiers, gunsmithing, grit,
                deadeye, dodge, quickClear, nimble, initiative,
                pistolWhip, utilityShot, gunTraining, deadShot, startlingShot,
                targetingArms, targetingHead, targetingTorso, targetingLegs, bleedingWound,
                expertLoading, lightningReload, evasive, menacingShot,
                slingersLuck, cheatDeath, deathsShot, stunningShot, trueGrit);
            set.MysteriousStranger = MysteriousStrangerBlueprints.Register(registry,
                characterClass, grit, quickClear.Feature, nimble.Features,
                gunTraining.Selection, bleedingWound.Feature);
            return set;
        }

        internal static GunslingerClassCatalogPublication Publish(
            BlueprintCharacterClass characterClass)
        {
            if (characterClass == null) throw new ArgumentNullException("characterClass");
            BlueprintRoot root = BlueprintRoot.Instance;
            if (root == null || root.Progression == null ||
                root.Progression.CharacterClasses == null)
                throw new InvalidOperationException(
                    "Kingmaker's character-class catalog is unavailable.");
            BlueprintCharacterClass[] previous = root.Progression.CharacterClasses;
            for (int index = 0; index < previous.Length; index++)
            {
                BlueprintCharacterClass existing = previous[index];
                if (existing == null)
                    throw new InvalidOperationException(
                        "Kingmaker's character-class catalog contains a null entry.");
                if (ReferenceEquals(existing, characterClass) ||
                    string.Equals(existing.AssetGuid, characterClass.AssetGuid,
                        StringComparison.Ordinal))
                    return new GunslingerClassCatalogPublication(previous, previous);
            }
            var published = new BlueprintCharacterClass[previous.Length + 1];
            int insertion = FindLocalizedInsertionIndex(previous, characterClass);
            Array.Copy(previous, 0, published, 0, insertion);
            published[insertion] = characterClass;
            Array.Copy(previous, insertion, published, insertion + 1,
                previous.Length - insertion);
            root.Progression.CharacterClasses = published;
            if (!ReferenceEquals(root.Progression.CharacterClasses, published) ||
                !ReferenceEquals(published[insertion], characterClass))
                throw new InvalidOperationException(
                    "Gunslinger character-class catalog publication could not be verified.");
            return new GunslingerClassCatalogPublication(previous, published);
        }

        internal static int FindLocalizedInsertionIndex(
            BlueprintCharacterClass[] existing, BlueprintCharacterClass candidate)
        {
            if (existing == null) throw new ArgumentNullException("existing");
            if (candidate == null) throw new ArgumentNullException("candidate");
            string candidateName = candidate.LocalizedName == null ? string.Empty :
                candidate.LocalizedName.ToString();
            CompareInfo comparer = CultureInfo.CurrentUICulture.CompareInfo;
            for (int index = 0; index < existing.Length; index++)
            {
                BlueprintCharacterClass value = existing[index];
                if (value == null) throw new InvalidOperationException(
                    "Kingmaker's character-class catalog contains a null entry.");
                string valueName = value.LocalizedName == null ? string.Empty :
                    value.LocalizedName.ToString();
                if (comparer.Compare(candidateName, valueName,
                    CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) < 0)
                    return index;
            }
            return existing.Length;
        }

        private static BlueprintFeatureBase[] Repeat(BlueprintFeatureBase feature,
            int count)
        {
            var result = new BlueprintFeatureBase[count];
            for (int index = 0; index < count; index++) result[index] = feature;
            return result;
        }

        private static BlueprintFeature CreateProficiencies(params BlueprintUnitFact[] facts)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_Gunslinger_Proficiencies";
            feature.Ranks = 1;
            feature.IsClassFeature = true;
            feature.HideInUI = false;
            var grant = ScriptableObject.CreateInstance<AddFacts>();
            grant.name = "$KMG_Gunslinger_ProficiencyFacts";
            grant.Facts = facts;
            grant.DoNotRestoreMissingFacts = false;
            feature.ComponentsArray = new BlueprintComponent[] { grant };
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.Gunslinger.Proficiencies.Name", "Gunslinger Proficiencies"),
                LocalizationService.Create("KMG.Gunslinger.Proficiencies.Description",
                    "Proficient with simple and martial weapons, firearms, and light armor."), null);
            return feature;
        }

        private static BlueprintCharacterClass CreateClass(BlueprintCharacterClass fighter,
            BlueprintCharacterClass animal,
            BlueprintStatProgression fullBab, BlueprintStatProgression goodSave,
            BlueprintStatProgression poorSave, BlueprintItemWeapon startingPistol,
            BlueprintItem blackPowder, BlueprintItem leadBall, BlueprintItem gunsmithKit)
        {
            // Supersedes the Sprint 60 fallback chain: fighter.Progression.Icon;
            // presentationIcon = startingPistol.Icon; approved native class and crossbow-compatible firearm sources.
            var presentationIcon = ProjectAssetIcons.RequireIcon("gunslinger-class");
            var result = ScriptableObject.CreateInstance<BlueprintCharacterClass>();
            result.name = "KMG_Gunslinger_Class";
            result.LocalizedName = LocalizationService.Create("KMG.Gunslinger.Class.Name", "Gunslinger");
            result.LocalizedDescription = LocalizationService.Create("KMG.Gunslinger.Class.Description",
                "A master of firearms who fights with grit, precision, and daring deeds.");
            result.m_Icon = presentationIcon;
            result.HitDie = DiceType.D10;
            result.BaseAttackBonus = fullBab;
            result.FortitudeSave = goodSave;
            result.ReflexSave = goodSave;
            result.WillSave = poorSave;
            result.SkillPoints = 4;
            result.ClassSkills = new[] { StatType.SkillMobility, StatType.SkillAthletics,
                StatType.SkillPersuasion, StatType.SkillThievery,
                StatType.SkillKnowledgeWorld, StatType.SkillLoreNature,
                StatType.SkillLoreReligion, StatType.SkillPerception };
            result.StartingGold = fighter.StartingGold;
            result.StartingItems = new BlueprintItem[]
                { startingPistol, blackPowder, leadBall, gunsmithKit };
            result.Archetypes = Array.Empty<BlueprintArchetype>();
            result.RecommendedAttributes = new[] { StatType.Dexterity, StatType.Wisdom };
            result.NotRecommendedAttributes = Array.Empty<StatType>();
            // Kingmaker offers and applies a class only when
            // BlueprintCharacterClass.MeetsPrerequisites passes, and that reads only
            // these Prerequisite components. Fighter and every other native player
            // class carry this one entry, which refuses any unit with Animal levels:
            // an animal companion. HideIfRestricted stays false, as on Fighter.
            var noAnimalLevels = ScriptableObject.CreateInstance<PrerequisiteNoClassLevel>();
            noAnimalLevels.name = "$KMG_Gunslinger_NoAnimalClassLevel";
            noAnimalLevels.CharacterClass = animal;
            noAnimalLevels.Group = Prerequisite.GroupType.All;
            result.ComponentsArray = new BlueprintComponent[] { noAnimalLevels };
            GunslingerClassAppearance.Apply(result);
            return result;
        }

        private static BlueprintProgression CreateProgression()
        {
            var result = ScriptableObject.CreateInstance<BlueprintProgression>();
            result.name = "KMG_Gunslinger_Progression";
            result.ComponentsArray = Array.Empty<BlueprintComponent>();
            result.UIDeterminatorsGroup = Array.Empty<BlueprintFeatureBase>();
            result.UIGroups = Array.Empty<UIGroup>();
            result.Archetypes = Array.Empty<BlueprintArchetype>();
            BlueprintUnitFactAccess.Resolve().Configure(result,
                LocalizationService.Create("KMG.Gunslinger.Progression.Name", "Gunslinger"),
                LocalizationService.Create("KMG.Gunslinger.Progression.Description",
                    "A gunslinger learns new deeds at 1st, 3rd, 7th, 11th, 15th and 19th levels and gains a bonus feat every four levels. At 20th level, choose two deeds for True Grit."), null);
            return result;
        }

        private static LevelEntry[] CreateLevelEntries(BlueprintFeature proficiencies,
            BlueprintFeature gunsmithing, BlueprintFeature grit, BlueprintFeature deadeye,
            BlueprintFeature dodge, BlueprintFeature quickClear,
            BlueprintFeature[] nimble)
        {
            var entries = new LevelEntry[20];
            for (int level = 1; level <= 20; level++)
            {
                var features = level == 1 ? new List<BlueprintFeatureBase>
                    { proficiencies, gunsmithing, grit, deadeye, dodge, quickClear } :
                    new List<BlueprintFeatureBase>();
                int nimbleIndex = level < 2 || (level - 2) % 4 != 0 ? -1 :
                    (level - 2) / 4;
                if (nimbleIndex >= 0 && nimbleIndex < nimble.Length)
                    features.Add(nimble[nimbleIndex]);
                entries[level - 1] = new LevelEntry { Level = level, Features = features };
            }
            return entries;
        }

        internal static void RequireNativePlayerClassEligibility(
            BlueprintCharacterClass characterClass, BlueprintCharacterClass animalClass)
        {
            if (characterClass == null) throw new ArgumentNullException("characterClass");
            if (animalClass == null) throw new ArgumentNullException("animalClass");
            BlueprintComponent[] components = characterClass.ComponentsArray;
            var exclusion = components.Length == 1 ?
                components[0] as PrerequisiteNoClassLevel : null;
            if (exclusion == null || !ReferenceEquals(exclusion.CharacterClass, animalClass) ||
                exclusion.Group != Prerequisite.GroupType.All)
                throw new InvalidOperationException(
                    "Gunslinger must carry exactly the native player-class Animal exclusion.");
        }

        private static void Validate(BlueprintCharacterClass characterClass,
            BlueprintProgression progression, BlueprintFeature proficiencies,
            BlueprintCharacterClass animal,
            BlueprintStatProgression fullBab, BlueprintStatProgression goodSave,
            BlueprintStatProgression poorSave, BlueprintItemWeapon startingPistol,
            BlueprintItem blackPowder, BlueprintItem leadBall, BlueprintItem gunsmithKit,
            params BlueprintUnitFact[] facts)
        {
            if (characterClass.HitDie != DiceType.D10 || characterClass.SkillPoints != 4 ||
                !ReferenceEquals(characterClass.BaseAttackBonus, fullBab) ||
                !ReferenceEquals(characterClass.FortitudeSave, goodSave) ||
                !ReferenceEquals(characterClass.ReflexSave, goodSave) ||
                !ReferenceEquals(characterClass.WillSave, poorSave) ||
                !ReferenceEquals(characterClass.Progression, progression) ||
                progression.Classes.Length != 1 ||
                !ReferenceEquals(progression.Classes[0], characterClass) ||
                progression.LevelEntries.Length != 20 ||
                characterClass.StartingItems.Length != 4 ||
                !ReferenceEquals(characterClass.StartingItems[0], startingPistol) ||
                !ReferenceEquals(characterClass.StartingItems[1], blackPowder) ||
                !ReferenceEquals(characterClass.StartingItems[2], leadBall) ||
                !ReferenceEquals(characterClass.StartingItems[3], gunsmithKit))
                throw new InvalidOperationException("Gunslinger class chassis references are incomplete.");
            RequireNativePlayerClassEligibility(characterClass, animal);
            AddFacts grant = (AddFacts)proficiencies.ComponentsArray[0];
            if (grant.Facts.Length != facts.Length)
                throw new InvalidOperationException("Gunslinger proficiency grant count changed.");
            for (int index = 0; index < facts.Length; index++)
                if (!ReferenceEquals(grant.Facts[index], facts[index]))
                    throw new InvalidOperationException("Gunslinger proficiency identity changed.");
            for (int index = 0; index < progression.LevelEntries.Length; index++)
                if (progression.LevelEntries[index].Level != index + 1)
                    throw new InvalidOperationException("Gunslinger progression level order changed.");
        }
    }
}
