using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Stats;
using KingmakerGunslinger.Feats;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Reloading;
using UnityEngine;

namespace KingmakerGunslinger.Blueprints
{
    internal sealed class FirearmFeatBlueprintSet
    {
        internal FirearmFeatBlueprintSet(BlueprintFeatureSelection weaponFocus,
            BlueprintFeature[] weaponFocusChoices,
            BlueprintFeatureSelection nativeWeaponFocusWithFirearms,
            BlueprintFeatureSelection rapidReload,
            BlueprintFeature[] rapidReloadChoices,
            BlueprintFeature exoticWeaponProficiency,
            BlueprintFeatureSelection[] dependentSelections,
            BlueprintFeature[][] dependentChoices,
            BlueprintFeature[] registeredWeaponFocusChoices,
            BlueprintFeature[] registeredRapidReloadChoices,
            BlueprintFeature[][] registeredDependentChoices)
        {
            WeaponFocus = weaponFocus;
            WeaponFocusChoices = weaponFocusChoices;
            NativeWeaponFocusWithFirearms = nativeWeaponFocusWithFirearms;
            RapidReload = rapidReload;
            RapidReloadChoices = rapidReloadChoices;
            ExoticWeaponProficiency = exoticWeaponProficiency;
            DependentSelections = dependentSelections;
            DependentChoices = dependentChoices;
            RegisteredWeaponFocusChoices = registeredWeaponFocusChoices;
            RegisteredRapidReloadChoices = registeredRapidReloadChoices;
            RegisteredDependentChoices = registeredDependentChoices;
        }
        internal BlueprintFeatureSelection WeaponFocus { get; private set; }
        internal BlueprintFeature[] WeaponFocusChoices { get; private set; }
        internal BlueprintFeatureSelection NativeWeaponFocusWithFirearms { get; private set; }
        internal BlueprintFeatureSelection RapidReload { get; private set; }
        internal BlueprintFeature[] RapidReloadChoices { get; private set; }
        internal BlueprintFeature ExoticWeaponProficiency { get; private set; }
        internal BlueprintFeatureSelection[] DependentSelections { get; private set; }
        internal BlueprintFeature[][] DependentChoices { get; private set; }
        internal BlueprintFeature[] RegisteredWeaponFocusChoices
        { get; private set; }
        internal BlueprintFeature[] RegisteredRapidReloadChoices
        { get; private set; }
        internal BlueprintFeature[][] RegisteredDependentChoices
        { get; private set; }
    }

    internal static class FirearmFeatBlueprints
    {
        private const string BasicFeatSelectionGuid = "247a4068296e8be42890143f451b4b45";
        private const string FighterFeatSelectionGuid = "41c8486641f7d6d4283ca9dae4147a9f";
        private const string NativeWeaponFocusGuid = "1e1f627d26ad36f43bbd26cc2bf8ac7e";
        private static readonly string[] NativeDependentGuids = {
            "09c9e82965fb4334b984a1e9df3bd088",
            "31470b17e8446ae4ea0dacd6c5817d86",
            "7cf5edc65e785a24f9cf93af987d66b3",
            "f4201c85a991369408740c6888362e20" };
        // Point-Blank Master has only its native root: a firearm pick is that feat with the firearm's own parameter, so it
        // needs no choice blueprint. Its native Prerequisite is Weapon Specialization, compared with the same parameter.
        internal const string NativePointBlankMasterGuid = "05a3b543b0a0a0346a5061e90f293f0b";
        /// <summary>Native feats that offer firearms: Weapon Focus, its four dependents and Point-Blank Master.</summary>
        internal const int NativeRootCount = 6;
        private static readonly string[] DependentNames = { "Greater Weapon Focus",
            "Weapon Specialization", "Greater Weapon Specialization", "Improved Critical" };
        private static readonly string[] DependentSymbolStems = { "GreaterWeaponFocus",
            "WeaponSpecialization", "GreaterWeaponSpecialization", "ImprovedCritical" };
        internal const string WeaponFocusSelectionSymbol = "KMG.Feats.FirearmWeaponFocus";
        internal const string NativeWeaponFocusWrapperSymbol =
            "KMG.Feats.NativeWeaponFocusWithFirearms";
        internal const string RapidReloadSelectionSymbol = "KMG.Feats.RapidReload";
        internal const string ExoticWeaponProficiencySymbol =
            "KMG.Feats.ExoticWeaponProficiencyFirearms";
        internal const string ParentProficiencyGateComponentPrefix =
            "$KMG_RapidReloadProficiencyGate_";
        internal static readonly FirearmKind[] Kinds =
            OfficialFirearmSupport.Kinds;
        internal static readonly FirearmKind[] RegisteredKinds =
            OfficialFirearmSupport.RecognizedKinds;
        internal static readonly string[] WeaponFocusSymbols = {
            "KMG.Feats.WeaponFocusPistol", "KMG.Feats.WeaponFocusMusket",
            "KMG.Feats.WeaponFocusBlunderbuss", "KMG.Feats.WeaponFocusRifle",
            "KMG.Feats.WeaponFocusRevolver" };
        internal static readonly string[] RapidReloadSymbols = {
            "KMG.Feats.RapidReloadPistol", "KMG.Feats.RapidReloadMusket",
            "KMG.Feats.RapidReloadBlunderbuss", "KMG.Feats.RapidReloadRifle",
            "KMG.Feats.RapidReloadRevolver" };

        internal static FirearmFeatBlueprintSet Register(LibraryScriptableObject library,
            BlueprintRegistry registry,
            BlueprintFeature firearmProficiency,
            FirearmScopedProficiencyBlueprintSet scopedProficiencies,
            bool publishParameters = true)
        {
            if (library == null) throw new ArgumentNullException("library");
            if (registry == null) throw new ArgumentNullException("registry");
            if (firearmProficiency == null) throw new ArgumentNullException("firearmProficiency");
            if (scopedProficiencies == null)
                throw new ArgumentNullException("scopedProficiencies");
            BlueprintParametrizedFeature nativeWeaponFocus = BlueprintLibraryLookup.RequireExact<
                BlueprintParametrizedFeature>(library, NativeWeaponFocusGuid, "native Weapon Focus");
            var registeredFocus = new BlueprintFeature[RegisteredKinds.Length];
            var registeredRapid = new BlueprintFeature[RegisteredKinds.Length];
            for (int i = 0; i < RegisteredKinds.Length; i++)
            {
                FirearmKind kind = RegisteredKinds[i];
                bool official = OfficialFirearmSupport.IsOfficial(kind);
                registeredFocus[i] = registry.Register<BlueprintFeature>(
                    WeaponFocusSymbols[i],
                    () => CreateChoice(kind, firearmProficiency,
                        scopedProficiencies, false, official));
                registeredRapid[i] = registry.Register<BlueprintFeature>(
                    RapidReloadSymbols[i],
                    () => CreateChoice(kind, firearmProficiency,
                        scopedProficiencies, true, official));
            }
            BlueprintFeature[] focus = registeredFocus.Take(Kinds.Length)
                .ToArray();
            BlueprintFeature[] rapid = registeredRapid.Take(Kinds.Length)
                .ToArray();
            BlueprintFeatureSelection focusSelection = registry.Register<BlueprintFeatureSelection>(
                WeaponFocusSelectionSymbol, () => CreateSelection("Firearm Weapon Focus",
                    "Select a firearm type. Attacks with that firearm gain a +1 bonus.", focus));
            focusSelection.HideInUI = true;
            var wrapperChoices = new BlueprintFeature[focus.Length + 1];
            wrapperChoices[0] = nativeWeaponFocus;
            Array.Copy(focus, 0, wrapperChoices, 1, focus.Length);
            BlueprintFeatureSelection wrapper = registry.Register<BlueprintFeatureSelection>(
                NativeWeaponFocusWrapperSymbol, () => CreateSelection("Weapon Focus",
                    "Choose a native weapon category or a firearm type. You gain +1 attack with only the selected weapon.",
                    wrapperChoices));
            wrapper.HideInUI = true;
            BlueprintFeatureSelection rapidSelection = registry.Register<BlueprintFeatureSelection>(
                RapidReloadSelectionSymbol, () => CreateRapidReloadSelection(
                    "Rapid Reload",
                    "Choose a firearm type you are proficient with. Reloading the chosen weapon takes a move action for a pistol or a standard action for a musket or blunderbuss.",
                    rapid, firearmProficiency, scopedProficiencies));
            var dependentSelections = new BlueprintFeatureSelection[DependentNames.Length];
            var dependentChoices = new BlueprintFeature[DependentNames.Length][];
            var registeredDependentChoices =
                new BlueprintFeature[DependentNames.Length][];
            for (int family = 0; family < DependentNames.Length; family++)
            {
                BlueprintParametrizedFeature native = BlueprintLibraryLookup.RequireExact<
                    BlueprintParametrizedFeature>(library, NativeDependentGuids[family],
                        "native " + DependentNames[family]);
                registeredDependentChoices[family] =
                    new BlueprintFeature[RegisteredKinds.Length];
                for (int kindIndex = 0; kindIndex < RegisteredKinds.Length;
                    kindIndex++)
                {
                    int capturedFamily = family, capturedKind = kindIndex;
                    string symbol = "KMG.Feats." +
                        DependentSymbolStems[family] +
                        RegisteredKinds[kindIndex];
                    registeredDependentChoices[family][kindIndex] =
                        registry.Register<BlueprintFeature>(
                        symbol, () => CreateDependentChoice(capturedFamily,
                            RegisteredKinds[capturedKind], native,
                            registeredFocus[capturedKind],
                            capturedFamily == 2 ?
                                registeredDependentChoices[1][capturedKind] : null,
                            firearmProficiency, scopedProficiencies,
                            OfficialFirearmSupport.IsOfficial(
                                RegisteredKinds[capturedKind])));
                }
                dependentChoices[family] =
                    registeredDependentChoices[family].Take(Kinds.Length)
                        .ToArray();
                var choices = new BlueprintFeature[Kinds.Length + 1];
                choices[0] = native;
                Array.Copy(dependentChoices[family], 0, choices, 1, Kinds.Length);
                int captured = family;
                dependentSelections[family] = registry.Register<BlueprintFeatureSelection>(
                    "KMG.Feats." + DependentSymbolStems[family] + "WithFirearms",
                    () => CreateSelection(DependentNames[captured],
                        "Choose a native weapon category or a firearm type.", choices));
                dependentSelections[family].HideInUI = true;
            }
            BlueprintParametrizedFeature[] nativeDependents = NativeDependentGuids.Select((guid, index) =>
                BlueprintLibraryLookup.RequireExact<BlueprintParametrizedFeature>(
                    library, guid, "native " + DependentNames[index])).ToArray();
            BlueprintParametrizedFeature pointBlankMaster = BlueprintLibraryLookup.RequireExact<
                BlueprintParametrizedFeature>(library, NativePointBlankMasterGuid, "native Point-Blank Master");
            // The ordinary pick must stay behind the same firearm's Weapon Specialization.
            if (!ReferenceEquals(pointBlankMaster.Prerequisite, nativeDependents[1]))
                throw new InvalidOperationException(
                    "Native Point-Blank Master no longer requires Weapon Specialization with the same weapon.");
            NativeFirearmFeatIntegration.Configure(nativeWeaponFocus,
                nativeDependents.Concat(new[] { pointBlankMaster }).ToArray(),
                focus, Kinds, registeredFocus, RegisteredKinds,
                firearmProficiency,
                scopedProficiencies.OneHanded, scopedProficiencies.TwoHanded,
                publishParameters);
            RapidReloadRuntime.Configure(RegisteredKinds, registeredRapid);
            BlueprintFeature exoticWeaponProficiency =
                registry.Register<BlueprintFeature>(
                    ExoticWeaponProficiencySymbol,
                    () => CreateExoticWeaponProficiency(firearmProficiency));
            return new FirearmFeatBlueprintSet(focusSelection, focus, wrapper,
                rapidSelection, rapid, exoticWeaponProficiency,
                dependentSelections, dependentChoices, registeredFocus,
                registeredRapid, registeredDependentChoices);
        }

        internal static FirearmFeatCatalogPublication Publish(
            LibraryScriptableObject library, FirearmFeatBlueprintSet set)
        {
            if (library == null || set == null) throw new ArgumentNullException();
            BlueprintFeatureSelection basic = BlueprintLibraryLookup.RequireExact<
                BlueprintFeatureSelection>(library, BasicFeatSelectionGuid,
                    "native basic feat selection");
            BlueprintFeatureSelection fighter = BlueprintLibraryLookup.RequireExact<
                BlueprintFeatureSelection>(library, FighterFeatSelectionGuid,
                    "native Fighter combat feat selection");
            BlueprintFeatureSelection[] selections = library.GetAllBlueprints()
                .OfType<BlueprintFeatureSelection>().ToArray();
            var publication = new FirearmFeatCatalogPublication(basic, fighter,
                selections);
            // Rapid Reload is the only project-owned top-level firearm feat.
            // The legacy Exotic Weapon Proficiency (Firearms) blueprint stays
            // registered for existing owners, but is removed from every live
            // selection catalog. Only the three official firearm parameters
            // remain inside native parametrized feat menus.
            publication.Publish(set.RapidReload,
                set.ExoticWeaponProficiency);
            return publication;
        }

        private static BlueprintFeature CreateChoice(FirearmKind kind,
            BlueprintFeature proficiency,
            FirearmScopedProficiencyBlueprintSet scopedProficiencies,
            bool rapid, bool official)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_" + (rapid ? "RapidReload_" : "WeaponFocus_") + kind;
            feature.Ranks = 1;
            feature.IsClassFeature = false;
            feature.HideInUI = !official;
            feature.Groups = official ?
                new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat } :
                Array.Empty<FeatureGroup>();
            PrerequisiteFirearmProficiency proficiencyPrerequisite =
                CreateProficiencyPrerequisite(kind, proficiency,
                    scopedProficiencies);
            if (rapid)
                feature.ComponentsArray = new BlueprintComponent[] { proficiencyPrerequisite };
            else
            {
                var bab = ScriptableObject.CreateInstance<PrerequisiteStatValue>();
                bab.Stat = StatType.BaseAttackBonus;
                bab.Value = 1;
                var bonus = ScriptableObject.CreateInstance<FirearmWeaponFocusAttackBonus>();
                bonus.Kind = kind;
                feature.ComponentsArray = new BlueprintComponent[] {
                    proficiencyPrerequisite, bab, bonus };
            }
            string effect = rapid ? ReloadDescription(kind) :
                WeaponDescription(0, kind);
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.Feats." + (rapid ? "RapidReload" : "WeaponFocus") + kind + ".Name",
                    (rapid ? "Rapid Reload (" : "Weapon Focus (") + kind + ")"),
                LocalizationService.Create("KMG.Feats." + (rapid ? "RapidReload" : "WeaponFocus") + kind + ".Description", effect),
                null);
            return feature;
        }

        private static BlueprintFeature CreateDependentChoice(int family,
            FirearmKind kind, BlueprintParametrizedFeature native,
            BlueprintFeature weaponFocus, BlueprintFeature specialization,
            BlueprintFeature fullProficiency,
            FirearmScopedProficiencyBlueprintSet scopedProficiencies,
            bool official)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_" + DependentSymbolStems[family] + "_" + kind;
            feature.Ranks = 1;
            feature.HideInUI = !official;
            feature.Groups = official ?
                new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat } :
                Array.Empty<FeatureGroup>();
            var components = native.ComponentsArray
                .Where(value => value is PrerequisiteStatValue ||
                    value is PrerequisiteClassLevel)
                .Select(value => (BlueprintComponent)UnityEngine.Object.Instantiate(value))
                .ToList();
            components.Add(CreateProficiencyPrerequisite(kind,
                fullProficiency, scopedProficiencies));
            if (family != 3)
            {
                var prerequisite = ScriptableObject.CreateInstance<PrerequisiteFeature>();
                prerequisite.Feature = weaponFocus;
                components.Add(prerequisite);
                if (family == 2)
                {
                    var specializationPrerequisite =
                        ScriptableObject.CreateInstance<PrerequisiteFeature>();
                    specializationPrerequisite.Feature = specialization;
                    components.Add(specializationPrerequisite);
                }
            }
            var effect = ScriptableObject.CreateInstance<FirearmWeaponFeatBonus>();
            effect.Kind = kind;
            effect.Effect = family == 0 ? FirearmWeaponFeatEffect.Attack :
                family == 3 ? FirearmWeaponFeatEffect.DoubleCriticalEdge :
                FirearmWeaponFeatEffect.Damage;
            effect.Bonus = family == 0 ? 1 : family == 3 ? 0 : 2;
            components.Add(effect);
            feature.ComponentsArray = components.ToArray();
            string name = DependentNames[family] + " (" + kind + ")";
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.Feats." + DependentSymbolStems[family] + kind + ".Name", name),
                LocalizationService.Create("KMG.Feats." + DependentSymbolStems[family] + kind + ".Description",
                    WeaponDescription(family + 1, kind)), null);
            return feature;
        }

        /// <summary>
        /// Builds the project-owned Rapid Reload selection. It is the only feat
        /// selection that carries a firearm-proficiency gate, so the generic
        /// <see cref="CreateSelection"/> helper stays free of firearm rules.
        /// </summary>
        private static BlueprintFeatureSelection CreateRapidReloadSelection(
            string name, string description, BlueprintFeature[] choices,
            BlueprintFeature fullProficiency,
            FirearmScopedProficiencyBlueprintSet scopedProficiencies)
        {
            BlueprintFeatureSelection selection = CreateSelection(name,
                description, choices);
            // Group/Group2 only name the category this selection offers (the
            // native GetGroup phase label). The parent's own classification is
            // the inherited BlueprintFeature.Groups that HasGroup, the feat list
            // and compatibility catalog scans read, and it defaults to empty, so
            // classify the published parent like its official children and every
            // native combat feat.
            selection.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat };
            // The parent answers only "can this character qualify for any
            // firearm Rapid Reload choice?"; every child keeps its own
            // kind-exact check. One prerequisite per currently published
            // official firearm kind is combined through the native engine's OR
            // grouping: BlueprintFeature.MeetsPrerequisites folds every
            // Prerequisite.GroupType.Any component with logical OR and folds
            // the All group separately with logical AND, so these checks never
            // become a conjunction. Proficiency identity comes from the
            // existing proficiency features, never from class levels, an
            // archetype, or the legacy compatibility wrapper.
            selection.ComponentsArray = (selection.ComponentsArray ??
                Array.Empty<BlueprintComponent>()).Concat(
                    RapidReloadPrerequisiteRules.ParentGateKinds.Select(kind =>
                        (BlueprintComponent)CreateParentProficiencyPrerequisite(
                            kind, fullProficiency, scopedProficiencies)))
                .ToArray();
            return selection;
        }

        private static PrerequisiteFirearmProficiency
            CreateParentProficiencyPrerequisite(FirearmKind kind,
                BlueprintFeature fullProficiency,
                FirearmScopedProficiencyBlueprintSet scopedProficiencies)
        {
            PrerequisiteFirearmProficiency prerequisite =
                CreateProficiencyPrerequisite(kind, fullProficiency,
                    scopedProficiencies);
            prerequisite.name = ParentProficiencyGateComponentPrefix + kind;
            prerequisite.Group = Prerequisite.GroupType.Any;
            return prerequisite;
        }

        private static PrerequisiteFirearmProficiency
            CreateProficiencyPrerequisite(FirearmKind kind,
                BlueprintFeature fullProficiency,
                FirearmScopedProficiencyBlueprintSet scopedProficiencies)
        {
            var prerequisite = ScriptableObject.CreateInstance<
                PrerequisiteFirearmProficiency>();
            prerequisite.FullProficiency = fullProficiency;
            prerequisite.OneHandedProficiency = scopedProficiencies.OneHanded;
            prerequisite.TwoHandedProficiency = scopedProficiencies.TwoHanded;
            prerequisite.Kind = kind;
            return prerequisite;
        }

        private static BlueprintFeature CreateExoticWeaponProficiency(
            BlueprintFeature fullProficiency)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_ExoticWeaponProficiency_Firearms";
            feature.Ranks = 1;
            feature.HideInUI = false;
            // Compatibility-only: retain a readable character-sheet fact and
            // its historical AddFacts grant, but do not advertise it through
            // FeatureGroup scans used by compatibility feat catalogs.
            feature.Groups = Array.Empty<FeatureGroup>();
            var bab = ScriptableObject.CreateInstance<PrerequisiteStatValue>();
            bab.Stat = StatType.BaseAttackBonus;
            bab.Value = 1;
            var absent = ScriptableObject.CreateInstance<PrerequisiteNoFeature>();
            absent.Feature = fullProficiency;
            var grant = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.FactLogic.AddFacts>();
            grant.Facts = new Kingmaker.Blueprints.Facts.BlueprintUnitFact[] {
                fullProficiency };
            grant.DoNotRestoreMissingFacts = false;
            feature.ComponentsArray = new BlueprintComponent[] { bab, absent, grant };
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.Feats.EWPFirearms.Name",
                    "Exotic Weapon Proficiency (Firearms)"),
                LocalizationService.Create("KMG.Feats.EWPFirearms.Description",
                    "You are proficient with firearms. To fire one, you also need the gunslinger’s Grit or the gun chemist’s Alchemical Ordnance class feature."),
                null);
            return feature;
        }

        private static BlueprintFeatureSelection CreateSelection(string name,
            string description, BlueprintFeature[] choices)
        {
            var selection = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
            selection.name = "KMG_" + name.Replace(" ", "_");
            selection.Ranks = 1;
            selection.HideInUI = false;
            selection.IgnorePrerequisites = false;
            selection.Obligatory = false;
            selection.Group = FeatureGroup.Feat;
            selection.Group2 = FeatureGroup.CombatFeat;
            selection.Features = (BlueprintFeature[])choices.Clone();
            selection.AllFeatures = (BlueprintFeature[])choices.Clone();
            BlueprintUnitFactAccess.Resolve().Configure(selection,
                LocalizationService.Create("KMG.Feats." + name + ".Name", name),
                LocalizationService.Create("KMG.Feats." + name + ".Description", description),
                null);
            return selection;
        }

        internal static string Plural(FirearmKind kind)
        {
            return kind == FirearmKind.Blunderbuss ? "blunderbusses" : kind.ToString().ToLowerInvariant() + "s";
        }

        // The native selector publishes Weapon Focus, DependentNames in order, then Point-Blank Master.
        internal static string WeaponDescription(int index, FirearmKind kind)
        {
            string weapons = Plural(kind);
            switch (index)
            {
                case 0: return "You gain a +1 bonus on attack rolls with " + weapons + ".";
                case 1: return "You gain an additional +1 bonus on attack rolls with " + weapons + ". This stacks with Weapon Focus.";
                case 2: return "You gain a +2 bonus on damage rolls with " + weapons + ".";
                case 3: return "You gain an additional +2 bonus on damage rolls with " + weapons + ". This stacks with Weapon Specialization.";
                case 4: return "Double the critical threat range of " + weapons + ".";
                case 5: return "Firing " + weapons + " does not provoke attacks of opportunity. Reloading and holstering still provoke as usual.";
                default: throw new ArgumentOutOfRangeException("index");
            }
        }

        private static string ReloadDescription(FirearmKind kind)
        {
            return kind == FirearmKind.Pistol
                ? "You can reload a pistol as a move action."
                : kind == FirearmKind.Musket || kind == FirearmKind.Blunderbuss
                    ? "You can reload a " + kind.ToString().ToLowerInvariant() + " as a standard action."
                    : "Reload this advanced firearm as a free action.";
        }
    }

    internal sealed class FirearmFeatCatalogPublication
    {
        private sealed class SelectionSnapshot
        {
            internal SelectionSnapshot(BlueprintFeatureSelection selection)
            {
                Selection = selection;
                Features = selection.Features;
                AllFeatures = selection.AllFeatures;
            }

            internal BlueprintFeatureSelection Selection { get; private set; }
            internal BlueprintFeature[] Features { get; private set; }
            internal BlueprintFeature[] AllFeatures { get; private set; }
        }

        private readonly BlueprintFeatureSelection _basic;
        private readonly BlueprintFeatureSelection _fighter;
        private readonly BlueprintFeatureSelection[] _selections;
        private SelectionSnapshot[] _snapshots;

        internal FirearmFeatCatalogPublication(BlueprintFeatureSelection basic,
            BlueprintFeatureSelection fighter,
            BlueprintFeatureSelection[] selections)
        {
            _basic = basic ?? throw new ArgumentNullException("basic");
            _fighter = fighter ?? throw new ArgumentNullException("fighter");
            _selections = selections ?? throw new ArgumentNullException("selections");
            if (_selections.Any(value => value == null))
                throw new ArgumentException("Feat selections cannot contain null.",
                    "selections");
        }

        internal void Publish(BlueprintFeature rapidReload,
            BlueprintFeature legacyProficiency)
        {
            if (rapidReload == null) throw new ArgumentNullException("rapidReload");
            if (legacyProficiency == null)
                throw new ArgumentNullException("legacyProficiency");
            if (_snapshots != null)
                throw new InvalidOperationException(
                    "Firearm feat catalogs were already published.");

            BlueprintFeatureSelection[] touched = _selections.Where(selection =>
                ReferenceEquals(selection, _basic) ||
                ReferenceEquals(selection, _fighter) ||
                Contains(selection.Features, legacyProficiency) ||
                Contains(selection.AllFeatures, legacyProficiency)).ToArray();
            _snapshots = touched.Select(selection =>
                new SelectionSnapshot(selection)).ToArray();

            for (int index = 0; index < touched.Length; index++)
            {
                BlueprintFeatureSelection selection = touched[index];
                selection.Features = RemoveAll(selection.Features,
                    legacyProficiency);
                selection.AllFeatures = RemoveAll(selection.AllFeatures,
                    legacyProficiency);
            }
            _basic.Features = AppendUnique(_basic.Features, rapidReload);
            _basic.AllFeatures = AppendUnique(_basic.AllFeatures, rapidReload);
            _fighter.Features = AppendUnique(_fighter.Features, rapidReload);
            _fighter.AllFeatures = AppendUnique(_fighter.AllFeatures, rapidReload);

            if (_selections.Any(selection =>
                    Contains(selection.Features, legacyProficiency) ||
                    Contains(selection.AllFeatures, legacyProficiency)))
                throw new InvalidOperationException(
                    "Exotic Weapon Proficiency (Firearms) remained in a feat selection.");
            if (Count(_basic.Features, rapidReload) != 1 ||
                Count(_basic.AllFeatures, rapidReload) != 1 ||
                Count(_fighter.Features, rapidReload) != 1 ||
                Count(_fighter.AllFeatures, rapidReload) != 1)
                throw new InvalidOperationException(
                    "Rapid Reload was not published exactly once in the native feat catalogs.");
        }

        internal void Rollback()
        {
            if (_snapshots == null) return;
            for (int index = _snapshots.Length - 1; index >= 0; index--)
            {
                SelectionSnapshot snapshot = _snapshots[index];
                snapshot.Selection.Features = snapshot.Features;
                snapshot.Selection.AllFeatures = snapshot.AllFeatures;
            }
            _snapshots = null;
        }

        private static BlueprintFeature[] AppendUnique(BlueprintFeature[] source,
            BlueprintFeature addition)
        {
            source = source ?? Array.Empty<BlueprintFeature>();
            if (Contains(source, addition)) return source;
            var result = new BlueprintFeature[source.Length + 1];
            for (int index = 0; index < source.Length; index++)
                result[index] = source[index];
            result[source.Length] = addition;
            return result;
        }

        private static BlueprintFeature[] RemoveAll(BlueprintFeature[] source,
            BlueprintFeature feature)
        {
            source = source ?? Array.Empty<BlueprintFeature>();
            BlueprintFeature[] result = source.Where(value =>
                !Same(value, feature)).ToArray();
            return result.Length == source.Length ? source : result;
        }

        private static bool Contains(BlueprintFeature[] source,
            BlueprintFeature feature)
        {
            return (source ?? Array.Empty<BlueprintFeature>()).Any(value =>
                Same(value, feature));
        }

        private static int Count(BlueprintFeature[] source,
            BlueprintFeature feature)
        {
            return (source ?? Array.Empty<BlueprintFeature>()).Count(value =>
                Same(value, feature));
        }

        private static bool Same(BlueprintFeature left, BlueprintFeature right)
        {
            return ReferenceEquals(left, right) || left != null && right != null &&
                string.Equals(left.AssetGuid, right.AssetGuid,
                    StringComparison.Ordinal);
        }
    }
}
