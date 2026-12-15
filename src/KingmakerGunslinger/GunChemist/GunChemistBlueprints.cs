using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerGunslinger.Blueprints;
using UnityEngine;

namespace KingmakerGunslinger.GunChemist
{
    internal sealed class GunChemistBlueprintSet
    {
        internal RegistrationJournal Registration;
        internal BlueprintCharacterClass AlchemistClass;
        internal BlueprintArchetype Archetype;
        internal BlueprintFeature Ordnance;
        internal BlueprintAbilityResource Resource;
        internal BlueprintActivatableAbility InfuseNextReload;
        internal BlueprintBuff InfuseNextReloadBuff;
        internal BlueprintWeaponEnchantment Infusion;
        internal BlueprintBuff RoundMarker;
        internal BlueprintFeature PoolInitialized;
        internal BlueprintFeature CartridgeSavant;
    }

    /// <summary>
    /// The Gun Chemist's stable identities (manifest-backed symbols; GUIDs live only in blueprints/blueprints.json) and
    /// their construction. The archetype replaces only exact native identities read from the installed progression:
    /// Throw Anything at 1 and every Bomb rank (1, 3, ... 19). Kingmaker 2.1.7b has no Brew Potion or Swift Poisoning
    /// entry, so nothing else is removed here (intake census, docs/evidence/gun-chemist/).
    /// </summary>
    internal static class GunChemistBlueprints
    {
        internal const string ArchetypeSymbol = "KMG.GunChemist.Archetype";
        internal const string OrdnanceSymbol = "KMG.GunChemist.AlchemicalOrdnance.Feature";
        internal const string ResourceSymbol = "KMG.GunChemist.AlchemicalOrdnance.Resource";
        internal const string InfuseNextReloadSymbol = "KMG.GunChemist.InfuseNextReload.Ability";
        internal const string InfuseNextReloadBuffSymbol = "KMG.GunChemist.InfuseNextReload.Buff";
        internal const string InfusionSymbol = "KMG.GunChemist.Infusion.Enchantment";
        internal const string RoundMarkerSymbol = "KMG.GunChemist.LiveDischarge.RoundMarker";
        internal const string PoolInitializedSymbol = "KMG.GunChemist.AlchemicalOrdnance.Initialized";
        internal const string CartridgeSavantSymbol = "KMG.GunChemist.CartridgeSavant.Feature";

        internal static readonly string[] Symbols = {
            ArchetypeSymbol, OrdnanceSymbol, ResourceSymbol, InfuseNextReloadSymbol, InfuseNextReloadBuffSymbol,
            InfusionSymbol, RoundMarkerSymbol, PoolInitializedSymbol, CartridgeSavantSymbol };

        internal const string AlchemistClassGuid = "0937bec61c0dabc468428f496580c721";
        internal const string ThrowAnythingGuid = "65c538dcfd91930489ad3ab18ad9204b";
        internal const string BombsFeatureGuid = "c59b2f256f5a70a4d896568658315b7d";
        // Native Fast Bombs carries no Bomb prerequisite (only Alchemist 8 and not-Vivisectionist), so without this
        // exclusion a Gun Chemist could take it and gain the native bomb mode (and Call of the Wild's second mode).
        internal const string FastBombsFeatureGuid = "128c5fccec5ca724281a4907b1f0ac83";
        internal const string PoisonResistanceGuid = "c9022272c87bd66429176ce5c597989c";
        internal const string PoisonImmunityGuid = "202af59b918143a4ab7c33d72c8eb6d5";
        internal static readonly int[] SavantLevels = { 2, 5, 8, 11, 14, 17, 20 };
        internal static readonly int[] PoisonResistanceLevels = { 2, 5, 8 };
        internal const int PoisonImmunityLevel = 10;
        internal const string SavantName = "Cartridge Savant";
        internal const string SavantDescription =
            "At 2nd level, a Gun Chemist adds +1 to the save DC of alchemical cartridges they fire (Flare and Dragon's " +
            "Breath), increasing by 1 at 5th level and every three levels after (+7 at 20th), to a maximum DC of 22. They " +
            "also add their Intelligence bonus to the damage of a cartridge that replaces normal weapon damage (Dragon's " +
            "Breath), once per shot before saves. Neither benefit needs alchemical ordnance or applies to ordnance, Paper " +
            "Cartridges, loose ammunition or ordinary weapon damage. This replaces poison resistance and poison immunity.";
        // Interim donor until the owner-supplied alchemical-ordnance painting is bound (Gun Chemist art step).
        internal const string IconDonorGuid = "5fa0111ac60ed194db82d3110a9d0352"; // native BombStandart

        internal const string OrdnanceName = "Alchemical Ordnance";
        internal const string OrdnanceDescription =
            "A Gun Chemist can infuse a firearm's next load with alchemical ordnance. Arm Infuse Next Reload, then reload: " +
            "the reload costs no extra action and spends one daily use (Alchemist level + Intelligence modifier). The loaded " +
            "firearm keeps the infusion for a number of rounds equal to your Intelligence modifier, and at least until the end " +
            "of your next turn. On a hit, the shot deals an extra floor((Alchemist level + 1) / 2)d6 + Intelligence modifier " +
            "fire damage, which is never multiplied by a critical hit or Vital Strike. A miss or misfire wastes the infusion. " +
            "Only one infused shot can be fired per round. Ordinary shots need no ordnance. Alchemical Ordnance replaces " +
            "bombs and Throw Anything, and lets you fire firearms without the grit class feature.";
        internal const string InfuseName = "Infuse Next Reload";
        internal const string InfuseDescription =
            "When active, your next successful reload of a firearm also infuses that load with alchemical ordnance and spends " +
            "one use. The choice switches itself off once the infused reload is made. A firearm that is already loaded stays " +
            "ordinary; arming this never changes a load that is already there. Switching it off costs nothing.";

        internal static GunChemistBlueprintSet Register(LibraryScriptableObject library, BlueprintRegistry registry,
            BlueprintFeature firearmProficiency, BlueprintFeature gunsmithing, RegistrationJournal changes)
        {
            if (library == null) throw new ArgumentNullException("library");
            if (registry == null) throw new ArgumentNullException("registry");
            if (firearmProficiency == null) throw new ArgumentNullException("firearmProficiency");
            if (gunsmithing == null) throw new ArgumentNullException("gunsmithing");
            var set = new GunChemistBlueprintSet { Registration = changes };
            set.AlchemistClass = BlueprintLibraryLookup.RequireExact<BlueprintCharacterClass>(library,
                AlchemistClassGuid, "native Alchemist class");
            BlueprintFeature throwAnything = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                ThrowAnythingGuid, "native Throw Anything");
            BlueprintFeature bombs = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                BombsFeatureGuid, "native Alchemist bombs");
            BlueprintFeature poisonResistance = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                PoisonResistanceGuid, "native Poison Resistance");
            BlueprintFeature poisonImmunity = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                PoisonImmunityGuid, "native Poison Immunity");
            BlueprintScriptableObject donor;
            Sprite icon = library.BlueprintsByAssetId.TryGetValue(IconDonorGuid, out donor) && donor is BlueprintUnitFact
                ? ((BlueprintUnitFact)donor).Icon : null;
            RequireNativeReplacements(set.AlchemistClass, throwAnything, bombs, poisonResistance, poisonImmunity);

            set.Resource = registry.Register<BlueprintAbilityResource>(ResourceSymbol, () => CreateResource(icon));
            set.InfuseNextReloadBuff = registry.Register<BlueprintBuff>(InfuseNextReloadBuffSymbol,
                () => CreateHiddenBuff("KMG_GunChemist_InfuseNextReload_Buff", InfuseName, InfuseDescription));
            set.InfuseNextReload = registry.Register<BlueprintActivatableAbility>(InfuseNextReloadSymbol,
                () => CreateInfuseToggle(set.InfuseNextReloadBuff, icon));
            set.PoolInitialized = registry.Register<BlueprintFeature>(PoolInitializedSymbol, CreatePoolInitializedMarker);
            set.Ordnance = registry.Register<BlueprintFeature>(OrdnanceSymbol,
                () => CreateOrdnanceFeature(set.Resource, set.AlchemistClass, set.InfuseNextReload, set.PoolInitialized,
                    icon));
            set.Infusion = registry.Register<BlueprintWeaponEnchantment>(InfusionSymbol, CreateInfusionEnchantment);
            set.RoundMarker = registry.Register<BlueprintBuff>(RoundMarkerSymbol,
                () => CreateHiddenBuff("KMG_GunChemist_LiveDischarge_RoundMarker", "Infused Shot Fired",
                    "This character has fired its one infused shot this round."));
            set.CartridgeSavant = registry.Register<BlueprintFeature>(CartridgeSavantSymbol, () => CreateSavant(icon));
            set.Archetype = registry.Register<BlueprintArchetype>(ArchetypeSymbol,
                () => CreateArchetype(set.AlchemistClass, throwAnything, bombs, poisonResistance, poisonImmunity,
                    firearmProficiency, gunsmithing, set.Ordnance, set.CartridgeSavant, icon));
            ExcludeFromNativeFastBombs(library, set);
            Validate(set, throwAnything, bombs, poisonResistance, poisonImmunity, firearmProficiency, gunsmithing);
            return set;
        }

        /// <summary>The replacements must name features the installed progression actually grants at those levels.</summary>
        private static void RequireNativeReplacements(BlueprintCharacterClass alchemist, BlueprintFeature throwAnything,
            BlueprintFeature bombs, BlueprintFeature poisonResistance, BlueprintFeature poisonImmunity)
        {
            foreach (int level in PoisonResistanceLevels)
            {
                LevelEntry entry = alchemist.Progression.LevelEntries.SingleOrDefault(value => value.Level == level);
                if (entry == null || !entry.Features.Contains(poisonResistance))
                    throw new InvalidOperationException("The Alchemist progression has no Poison Resistance at level " + level + ".");
            }
            LevelEntry immunity = alchemist.Progression.LevelEntries.SingleOrDefault(value => value.Level == PoisonImmunityLevel);
            if (immunity == null || !immunity.Features.Contains(poisonImmunity))
                throw new InvalidOperationException("The Alchemist progression has no Poison Immunity at level 10.");
            BlueprintProgression progression = alchemist.Progression;
            if (progression == null || progression.LevelEntries == null)
                throw new InvalidOperationException("The native Alchemist progression is unavailable.");
            foreach (int level in BombLevels())
            {
                LevelEntry entry = progression.LevelEntries.SingleOrDefault(value => value.Level == level);
                if (entry == null || !entry.Features.Contains(bombs))
                    throw new InvalidOperationException("The Alchemist progression has no Bomb rank at level " + level + ".");
                if (level == 1 && !entry.Features.Contains(throwAnything))
                    throw new InvalidOperationException("The Alchemist progression has no Throw Anything at level 1.");
            }
        }

        /// <summary>
        /// Excludes this archetype from native Fast Bombs exactly as the game excludes the Vivisectionist: one appended
        /// "no Gun Chemist" prerequisite, idempotent, nothing else on the shared feature touched. Fast Ordnance (a later
        /// effort) is the Gun Chemist's replacement choice.
        /// </summary>
        private static void ExcludeFromNativeFastBombs(LibraryScriptableObject library, GunChemistBlueprintSet set)
        {
            BlueprintFeature fastBombs = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                FastBombsFeatureGuid, "native Fast Bombs");
            BlueprintComponent[] components = fastBombs.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            if (components.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteNoArchetype>().Any(value =>
                    ReferenceEquals(value.Archetype, set.Archetype)))
                return;
            var exclusion = ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteNoArchetype>();
            exclusion.name = "$KMG_GunChemist_NoNativeFastBombs";
            exclusion.CharacterClass = set.AlchemistClass;
            exclusion.Archetype = set.Archetype;
            set.Registration.Assign(fastBombs.ComponentsArray, value => fastBombs.ComponentsArray = value,
                components.Concat(new BlueprintComponent[] { exclusion }).ToArray());
        }

        internal static IEnumerable<int> BombLevels()
        {
            for (int level = 1; level <= 19; level += 2) yield return level;
        }

        private static BlueprintFeature CreateSavant(Sprite icon)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_GunChemist_CartridgeSavant_Feature";
            feature.Ranks = SavantLevels.Length;
            feature.IsClassFeature = true;
            feature.ComponentsArray = Array.Empty<BlueprintComponent>();
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.GunChemist.CartridgeSavant.Name", SavantName),
                LocalizationService.Create("KMG.GunChemist.CartridgeSavant.Description", SavantDescription), icon);
            return feature;
        }

        /// <summary>One removal entry per level: Throw Anything at 1, every Bomb rank, Poison Resistance at 2, 5 and 8 and
        /// Poison Immunity at 10 (the proposed default folds the immunity into the replaced resistance line).</summary>
        private static LevelEntry[] Removals(BlueprintFeature throwAnything, BlueprintFeature bombs,
            BlueprintFeature poisonResistance, BlueprintFeature poisonImmunity)
        {
            var byLevel = new SortedDictionary<int, List<BlueprintFeatureBase>>();
            Action<int, BlueprintFeatureBase> add = (level, feature) =>
            {
                List<BlueprintFeatureBase> list;
                if (!byLevel.TryGetValue(level, out list)) byLevel.Add(level, list = new List<BlueprintFeatureBase>());
                list.Add(feature);
            };
            add(1, throwAnything);
            foreach (int level in BombLevels()) add(level, bombs);
            foreach (int level in PoisonResistanceLevels) add(level, poisonResistance);
            add(PoisonImmunityLevel, poisonImmunity);
            return byLevel.Select(pair => Entry(pair.Key, pair.Value.ToArray())).ToArray();
        }

        private static BlueprintArchetype CreateArchetype(BlueprintCharacterClass alchemist,
            BlueprintFeature throwAnything, BlueprintFeature bombs, BlueprintFeature poisonResistance,
            BlueprintFeature poisonImmunity, BlueprintFeature firearmProficiency,
            BlueprintFeature gunsmithing, BlueprintFeature ordnance, BlueprintFeature savant, Sprite icon)
        {
            var archetype = ScriptableObject.CreateInstance<BlueprintArchetype>();
            archetype.name = "KMG_GunChemist_Archetype";
            archetype.LocalizedName = LocalizationService.Create("KMG.GunChemist.Name", "Gun Chemist");
            archetype.LocalizedDescription = LocalizationService.Create("KMG.GunChemist.Description",
                "Gun chemists trade bombs for firearms. They infuse their loads with alchemical ordnance that burns on impact, " +
                "craft special cartridges, and keep their extracts, mutagens and discoveries.");
            SetPrivate(archetype, "m_ParentClass", alchemist);
            SetPrivate(archetype, "m_Icon", icon);
            archetype.OverrideAttributeRecommendations = false;
            archetype.RecommendedAttributes = Array.Empty<StatType>();
            archetype.NotRecommendedAttributes = Array.Empty<StatType>();
            archetype.ReplaceClassSkills = false;
            archetype.ClassSkills = Array.Empty<StatType>();
            archetype.ReplaceStartingEquipment = false;
            archetype.StartingGold = alchemist.StartingGold;
            archetype.StartingItems = Array.Empty<BlueprintItem>();
            archetype.RemoveFeatures = Removals(throwAnything, bombs, poisonResistance, poisonImmunity);
            archetype.AddFeatures = new[] { Entry(1, firearmProficiency, gunsmithing, ordnance) }
                .Concat(SavantLevels.Select(level => Entry(level, savant))).ToArray();
            archetype.ComponentsArray = Array.Empty<BlueprintComponent>();
            return archetype;
        }

        private static BlueprintAbilityResource CreateResource(Sprite icon)
        {
            var resource = ScriptableObject.CreateInstance<BlueprintAbilityResource>();
            resource.name = "KMG_GunChemist_AlchemicalOrdnance_Resource";
            FieldInfo amountField = typeof(BlueprintAbilityResource).GetField("m_MaxAmount",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (amountField == null || !amountField.FieldType.IsValueType)
                throw new MissingFieldException(typeof(BlueprintAbilityResource).FullName, "m_MaxAmount");
            object amount = Activator.CreateInstance(amountField.FieldType);
            foreach (string name in new[] { "Class", "Archetypes", "ClassDiv", "ArchetypesDiv" })
            {
                FieldInfo field = amountField.FieldType.GetField(name, BindingFlags.Instance | BindingFlags.Public);
                if (field == null || !field.FieldType.IsArray)
                    throw new MissingFieldException(amountField.FieldType.FullName, name);
                field.SetValue(amount, Array.CreateInstance(field.FieldType.GetElementType(), 0));
            }
            amountField.SetValue(resource, amount);
            SetPrivate(resource, "m_Icon", icon);
            return resource;
        }

        private static BlueprintFeature CreatePoolInitializedMarker()
        {
            var marker = ScriptableObject.CreateInstance<BlueprintFeature>();
            marker.name = "KMG_GunChemist_AlchemicalOrdnance_Initialized";
            marker.Ranks = 1;
            marker.IsClassFeature = true;
            marker.HideInUI = true;
            marker.HideInCharacterSheetAndLevelUp = true;
            marker.ComponentsArray = Array.Empty<BlueprintComponent>();
            return marker;
        }

        private static BlueprintFeature CreateOrdnanceFeature(BlueprintAbilityResource resource,
            BlueprintCharacterClass alchemist, BlueprintActivatableAbility toggle, BlueprintFeature initialized,
            Sprite icon)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_GunChemist_AlchemicalOrdnance_Feature";
            feature.Ranks = 1;
            feature.IsClassFeature = true;
            var add = ScriptableObject.CreateInstance<AddAbilityResources>();
            add.name = "$KMG_GunChemist_AddOrdnanceResource";
            add.UseThisAsResource = false;
            add.Resource = resource;
            add.Amount = 0;
            add.RestoreAmount = true;
            add.RestoreOnLevelUp = false;
            var amount = ScriptableObject.CreateInstance<AlchemicalOrdnanceResourceAmount>();
            amount.name = "$KMG_GunChemist_OrdnanceAmount";
            amount.Resource = resource;
            amount.AlchemistClass = alchemist;
            var facts = ScriptableObject.CreateInstance<AddFacts>();
            facts.name = "$KMG_GunChemist_GrantInfuseNextReload";
            facts.Facts = new BlueprintUnitFact[] { toggle };
            var initialRestore = ScriptableObject.CreateInstance<AlchemicalOrdnanceInitialRestore>();
            initialRestore.name = "$KMG_GunChemist_OrdnanceInitialRestore";
            initialRestore.Resource = resource;
            initialRestore.InitializedMarker = initialized;
            feature.ComponentsArray = new BlueprintComponent[] { add, amount, facts, initialRestore };
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.GunChemist.AlchemicalOrdnance.Name", OrdnanceName),
                LocalizationService.Create("KMG.GunChemist.AlchemicalOrdnance.Description", OrdnanceDescription), icon);
            return feature;
        }

        private static BlueprintActivatableAbility CreateInfuseToggle(BlueprintBuff buff, Sprite icon)
        {
            var ability = ScriptableObject.CreateInstance<BlueprintActivatableAbility>();
            ability.name = "KMG_GunChemist_InfuseNextReload_ActivatableAbility";
            BlueprintUnitFactAccess.Resolve().Configure(ability,
                LocalizationService.Create("KMG.GunChemist.InfuseNextReload.Name", InfuseName),
                LocalizationService.Create("KMG.GunChemist.InfuseNextReload.Description", InfuseDescription), icon);
            ability.Buff = buff;
            ability.Group = ActivatableAbilityGroup.None;
            ability.WeightInGroup = 1;
            ability.IsOnByDefault = false;
            ability.ActivationType = AbilityActivationType.Immediately;
            ability.DeactivateIfCombatEnded = false;
            ability.DeactivateAfterFirstRound = false;
            ability.DeactivateImmediately = true;
            ability.DeactivateIfOwnerDisabled = false;
            ability.DeactivateIfOwnerUnconscious = false;
            ability.OnlyInCombat = false;
            ability.ActionBarAutoFillIgnored = false;
            var restriction = ScriptableObject.CreateInstance<InfuseNextReloadRestriction>();
            restriction.name = "$KMG_GunChemist_InfuseNextReloadRestriction";
            ability.ComponentsArray = new BlueprintComponent[] { restriction };
            ability.ResourceAssetIds = Array.Empty<string>();
            return ability;
        }

        private static BlueprintBuff CreateHiddenBuff(string assetName, string name, string description)
        {
            var buff = ScriptableObject.CreateInstance<BlueprintBuff>();
            buff.name = assetName;
            BlueprintUnitFactAccess.Resolve().Configure(buff,
                LocalizationService.Create(assetName + ".Name", name),
                LocalizationService.Create(assetName + ".Description", description), null);
            buff.ComponentsArray = Array.Empty<BlueprintComponent>();
            buff.FxOnStart = new PrefabLink();
            buff.FxOnRemove = new PrefabLink();
            buff.ResourceAssetIds = Array.Empty<string>();
            FieldInfo flags = typeof(BlueprintBuff).GetField("m_Flags",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (flags == null || !flags.FieldType.IsEnum)
                throw new MissingFieldException(typeof(BlueprintBuff).FullName, "m_Flags");
            flags.SetValue(buff, Enum.Parse(flags.FieldType, "HiddenInUi"));
            return buff;
        }

        private static BlueprintWeaponEnchantment CreateInfusionEnchantment()
        {
            var blueprint = ScriptableObject.CreateInstance<BlueprintWeaponEnchantment>();
            blueprint.name = "KMG_GunChemist_Infusion";
            var marker = ScriptableObject.CreateInstance<OrdnanceInfusionMarkerComponent>();
            marker.name = "$KMG_GunChemist_Infusion";
            blueprint.ComponentsArray = new BlueprintComponent[] { marker };
            return blueprint;
        }

        private static void Validate(GunChemistBlueprintSet set, BlueprintFeature throwAnything,
            BlueprintFeature bombs, BlueprintFeature poisonResistance, BlueprintFeature poisonImmunity,
            BlueprintFeature firearmProficiency, BlueprintFeature gunsmithing)
        {
            BlueprintArchetype archetype = set.Archetype;
            List<BlueprintFeatureBase> removed = archetype.RemoveFeatures.SelectMany(value => value.Features).ToList();
            List<BlueprintFeatureBase> added = archetype.AddFeatures.SelectMany(value => value.Features).ToList();
            if (archetype.GetParentClass() != set.AlchemistClass ||
                !archetype.RemoveFeatures.Select(value => value.Level).SequenceEqual(GunChemistLevelPlan.RemovalLevels()) ||
                removed.Count(value => ReferenceEquals(value, bombs)) != 10 ||
                removed.Count(value => ReferenceEquals(value, throwAnything)) != 1 ||
                removed.Count(value => ReferenceEquals(value, poisonResistance)) != 3 ||
                removed.Count(value => ReferenceEquals(value, poisonImmunity)) != 1 ||
                removed.Count != GunChemistLevelPlan.RemovedFeatureCount ||
                added.Count(value => ReferenceEquals(value, set.CartridgeSavant)) != SavantLevels.Length ||
                archetype.AddFeatures.Length != 1 + SavantLevels.Length || archetype.AddFeatures[0].Level != 1 ||
                !archetype.AddFeatures[0].Features.SequenceEqual(new BlueprintFeatureBase[] {
                    firearmProficiency, gunsmithing, set.Ordnance }) ||
                set.InfuseNextReload.Buff != set.InfuseNextReloadBuff ||
                set.InfuseNextReload.IsOnByDefault ||
                set.Infusion.ComponentsArray.OfType<OrdnanceInfusionMarkerComponent>().Count() != 1)
                throw new InvalidOperationException("Gun Chemist blueprint validation failed.");
        }

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            return new LevelEntry { Level = level, Features = features.ToList() };
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new MissingFieldException(target.GetType().FullName, fieldName);
            field.SetValue(target, value);
        }
    }
}
