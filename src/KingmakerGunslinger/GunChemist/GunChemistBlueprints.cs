using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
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
        internal BlueprintFeature Gunsmith;
        internal BlueprintAbility ClearMisfire;
        internal BlueprintFeatureSelection RepeatFire;
        internal BlueprintFeatureSelection RepeatFireCombatFeat;
        internal BlueprintFeature ChemicalStability;
        internal BlueprintFeature ExplodingBullet;
        internal BlueprintActivatableAbility ExplodingBulletToggle;
        internal BlueprintBuff ExplodingBulletToggleBuff;
        internal BlueprintBuff StarredModifierBuff;
        internal BlueprintFeature PreciseBomb;
        /// <summary>Every starred modifier toggle and the code it arms (Exploding Bullet and the conversions).</summary>
        internal readonly Dictionary<BlueprintActivatableAbility, int> ModifierCodes =
            new Dictionary<BlueprintActivatableAbility, int>();
        internal readonly HashSet<BlueprintFeature> ReplacedBombChoices = new HashSet<BlueprintFeature>();
        /// <summary>The native Discovery selection and the verified feat that offers one more pick from it.</summary>
        internal readonly HashSet<BlueprintFeatureSelection> DiscoverySelections = new HashSet<BlueprintFeatureSelection>();
        internal readonly Dictionary<string, BlueprintFeature> ConversionFeatures =
            new Dictionary<string, BlueprintFeature>(StringComparer.Ordinal);
        internal readonly Dictionary<int, BlueprintActivatableAbility> ConversionToggles =
            new Dictionary<int, BlueprintActivatableAbility>();
        internal BlueprintFeature FastOrdnance;
        internal BlueprintActivatableAbility InfuseFullAttack;
        internal BlueprintBuff InfuseFullAttackBuff;
        /// <summary>Dispelling Bomb's independent (unstarred) toggle; not in <see cref="ModifierCodes"/>.</summary>
        internal BlueprintActivatableAbility DispellingToggle;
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
        internal const string GunsmithSymbol = "KMG.GunChemist.Gunsmith.Feature";
        internal const string ClearMisfireSymbol = "KMG.GunChemist.ClearMisfire.Ability";
        internal const string RepeatFireSymbol = "KMG.GunChemist.RepeatFire.Selection";
        internal const string RepeatFireCombatFeatSymbol = "KMG.GunChemist.RepeatFire.CombatFeatSelection";
        internal const int RepeatFireLevel = 6;
        internal const string ChemicalStabilitySymbol = "KMG.GunChemist.ChemicalStability.Feature";
        internal const string ExplodingBulletSymbol = "KMG.GunChemist.ExplodingBullet.Feature";
        internal const string ExplodingBulletToggleSymbol = "KMG.GunChemist.ExplodingBullet.Ability";
        internal const string ExplodingBulletToggleBuffSymbol = "KMG.GunChemist.ExplodingBullet.Buff";
        internal const string DiscoverySelectionGuid = "cd86c437488386f438dcc9ae727ea2a6";
        /// <summary>Tweak or Treat: ExtraDiscoverySelection.</summary>
        internal const string ExtraDiscoverySelectionGuid = "5d506b45f1ed4d739c7703d3ed5e2fdd";
        internal const string FighterCombatFeatSelectionGuid = "41c8486641f7d6d4283ca9dae4147a9f";

        internal const string StarredModifierBuffSymbol = "KMG.GunChemist.StarredModifier.Buff";
        internal const string FastOrdnanceSymbol = "KMG.GunChemist.FastOrdnance.Feature";
        internal const string InfuseFullAttackSymbol = "KMG.GunChemist.InfuseFullAttack.Ability";
        internal const string InfuseFullAttackBuffSymbol = "KMG.GunChemist.InfuseFullAttack.Buff";

        internal static readonly string[] Symbols = new[] {
            ArchetypeSymbol, OrdnanceSymbol, ResourceSymbol, InfuseNextReloadSymbol, InfuseNextReloadBuffSymbol,
            InfusionSymbol, RoundMarkerSymbol, PoolInitializedSymbol, CartridgeSavantSymbol, GunsmithSymbol,
            ClearMisfireSymbol, RepeatFireCombatFeatSymbol, RepeatFireSymbol, ChemicalStabilitySymbol,
            ExplodingBulletToggleBuffSymbol, ExplodingBulletToggleSymbol, ExplodingBulletSymbol,
            StarredModifierBuffSymbol }.Concat(GunChemistConversionSymbols.All())
            .Concat(new[] { InfuseFullAttackBuffSymbol, InfuseFullAttackSymbol, FastOrdnanceSymbol }).ToArray();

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
            "At 2nd level, the save DC of your Flare and Dragon’s Breath Cartridges increases by 1. It increases by 1 again at 5th level and every three levels thereafter, reaching DC 22 at 20th level. You also add your Intelligence bonus to Dragon’s Breath damage.\n\nThis replaces poison resistance and poison immunity.";
        // Interim donor until the owner-supplied alchemical-ordnance painting is bound (Gun Chemist art step).
        internal const string IconDonorGuid = "5fa0111ac60ed194db82d3110a9d0352"; // native BombStandart

        internal const string OrdnanceName = "Alchemical Ordnance";
        internal const string OrdnanceDescription =
            "When you reload, you can infuse your shot at no extra action cost. You have a number of daily uses equal " +
            "to your alchemist level + your Intelligence modifier. An infusion lasts a number of rounds equal to your " +
            "Intelligence modifier (minimum 2). Each round, you can normally infuse one reload and fire one infused " +
            "shot. Both hands share these limits. Firing a shot infused in an earlier round doesn’t prevent a new infusion. " +
            "A miss or misfire uses up the infusion.\n\n" +
            "On a hit, a basic infusion adds 1d6 fire damage + your Intelligence modifier, plus 1d6 at 3rd level and every two " +
            "levels thereafter. Critical hits and Vital Strike never multiply this damage. Scatter Shot and Dragon’s " +
            "Breath deal the minimum extra damage as splash damage. Precise Bomb protects you, allies and bystanders " +
            "from ordnance splash only.\n\n" +
            "Ordnance counts as bombs for compatible alchemist discoveries. You can apply one starred discovery per " +
            "infusion. The save DC is 10 + half your alchemist level + your Intelligence modifier. Ability Focus — Bombs, " +
            "Bombthrower's Gloves and Gear's Rule raise it. The Acerbic Ring and Explosion Ring add their bomb damage. " +
            "These bonuses are set when you infuse the shot.\n\n" +
            "This ability replaces bombs and Throw Anything " +
            "and lets you use firearms without grit.";
        internal const string InfuseName = "Infuse Reloads";
        internal const string InfuseDescription =
            "Spend one use of alchemical ordnance on your first reload each round. Automatic reloads count. " +
            "Both hands share this limit. Changing discoveries affects future reloads. Loaded rounds keep their effects.";

        internal static GunChemistBlueprintSet Register(LibraryScriptableObject library, BlueprintRegistry registry,
            BlueprintFeature firearmProficiency, BlueprintFeature gunsmithing, RegistrationJournal changes)
        {
            if (library == null) throw new ArgumentNullException("library");
            if (registry == null) throw new ArgumentNullException("registry");
            if (firearmProficiency == null) throw new ArgumentNullException("firearmProficiency");
            if (gunsmithing == null) throw new ArgumentNullException("gunsmithing");
            Firing.FirearmAttackPreview.RegisterText();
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
                () => WithCounter(CreateInfuseToggle(set.InfuseNextReloadBuff, icon), set.Resource));
            set.PoolInitialized = registry.Register<BlueprintFeature>(PoolInitializedSymbol, CreatePoolInitializedMarker);
            set.Ordnance = registry.Register<BlueprintFeature>(OrdnanceSymbol,
                () => CreateOrdnanceFeature(set.Resource, set.AlchemistClass, set.InfuseNextReload, set.PoolInitialized,
                    icon));
            set.Infusion = registry.Register<BlueprintWeaponEnchantment>(InfusionSymbol, CreateInfusionEnchantment);
            set.RoundMarker = registry.Register<BlueprintBuff>(RoundMarkerSymbol,
                () => CreateHiddenBuff("KMG_GunChemist_LiveDischarge_RoundMarker", "Infused Shot Fired",
                    "This character has fired its one infused shot this round."));
            set.CartridgeSavant = registry.Register<BlueprintFeature>(CartridgeSavantSymbol, () => CreateSavant(icon));
            set.ClearMisfire = registry.Register<BlueprintAbility>(ClearMisfireSymbol, () => CreateClearMisfire(icon));
            set.Gunsmith = registry.Register<BlueprintFeature>(GunsmithSymbol, () => CreateGunsmith(set.ClearMisfire, icon));
            BlueprintFeature[] rapidReload = KingmakerGunslinger.Bootstrap.BlueprintBootstrap.FirearmFeats.RapidReloadChoices;
            BlueprintFeatureSelection fighterFeats = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library,
                FighterCombatFeatSelectionGuid, "native Fighter combat-feat selection");
            set.RepeatFireCombatFeat = registry.Register<BlueprintFeatureSelection>(RepeatFireCombatFeatSymbol,
                () => CreateRepeatFireCombatFeat(fighterFeats, rapidReload));
            set.RepeatFire = registry.Register<BlueprintFeatureSelection>(RepeatFireSymbol,
                () => CreateRepeatFire(rapidReload, set.RepeatFireCombatFeat, icon));
            set.Archetype = registry.Register<BlueprintArchetype>(ArchetypeSymbol,
                () => CreateArchetype(set.AlchemistClass, throwAnything, bombs, poisonResistance, poisonImmunity,
                    firearmProficiency, gunsmithing, set.Ordnance, set.CartridgeSavant, set.Gunsmith, set.RepeatFire, icon));
            set.ChemicalStability = registry.Register<BlueprintFeature>(ChemicalStabilitySymbol,
                () => CreateDiscovery("KMG_GunChemist_ChemicalStability_Feature", "KMG.GunChemist.ChemicalStability",
                    "Chemical Stability",
                    "When you fire an infused shot, ignore any increase to the firearm’s misfire value from the cartridge and reduce the value by 1 (minimum 0). Dragon’s Breath still misfires if either damage die rolls a 1.",
                    set.AlchemistClass, set.Ordnance, 0, icon));
            set.ExplodingBulletToggleBuff = registry.Register<BlueprintBuff>(ExplodingBulletToggleBuffSymbol,
                () => CreateHiddenBuff("KMG_GunChemist_ExplodingBullet_Buff", "Exploding Bullet",
                    "Exploding Bullet is armed for the next infusion."));
            set.ExplodingBulletToggle = registry.Register<BlueprintActivatableAbility>(ExplodingBulletToggleSymbol,
                () => CreateModifierToggle("KMG_GunChemist_ExplodingBullet_ActivatableAbility",
                    "KMG.GunChemist.ExplodingBullet.Toggle", "Exploding Bullet",
                    "* On a direct hit, your infused shot deals its minimum ordnance damage as fire damage to all other creatures within 5 feet of the target (Reflex half). Incompatible with Dispelling Bomb.",
                    set.ExplodingBulletToggleBuff, icon));
            set.ExplodingBullet = registry.Register<BlueprintFeature>(ExplodingBulletSymbol,
                () => CreateDiscovery("KMG_GunChemist_ExplodingBullet_Feature", "KMG.GunChemist.ExplodingBullet",
                    "Exploding Bullet*",
                    "* Your infused bullets burst on impact. On a direct hit, each other creature within 5 feet of the target takes fire damage equal to your minimum ordnance damage (Reflex half).\n\nRequires alchemist level 4. Only one starred discovery can modify an infusion. Incompatible with Dispelling Bomb.",
                    set.AlchemistClass, set.Ordnance, ExplodingBulletRules.MinimumAlchemistLevel, icon,
                    set.ExplodingBulletToggle));
            set.ModifierCodes[set.ExplodingBulletToggle] = OrdnanceModifierCodes.ExplodingBullet;
            set.PreciseBomb = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                OrdnanceConversionCatalog.PreciseBombGuid, "native Precise Bomb");
            RegisterConversions(library, registry, set);
            RegisterFastOrdnance(registry, set, icon);
            Validate(set, throwAnything, bombs, poisonResistance, poisonImmunity, firearmProficiency, gunsmithing);
            ExcludeFromNativeFastBombs(library, set);
            ExcludeFromNativeBombDiscoveries(library, set);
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
            AppendNoArchetype(BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                FastBombsFeatureGuid, "native Fast Bombs"), set, "$KMG_GunChemist_NoNativeFastBombs");
        }

        /// <summary>
        /// The converted bomb discoveries: one Gun Chemist discovery per native family (its native name and icon, its own
        /// description and prerequisites), granting one starred toggle per modifier choice (Cursed Bomb's four curses).
        /// All toggles share one hidden armed marker; the toggle itself is the authority.
        /// </summary>
        private static void RegisterConversions(LibraryScriptableObject library, BlueprintRegistry registry,
            GunChemistBlueprintSet set)
        {
            BlueprintUnitFactAccess access = BlueprintUnitFactAccess.Resolve();
            set.StarredModifierBuff = registry.Register<BlueprintBuff>(StarredModifierBuffSymbol,
                () => CreateHiddenBuff("KMG_GunChemist_StarredModifier_Buff", "Starred Modifier Armed",
                    "A starred ordnance modifier is armed for the next infusion."));
            foreach (string family in OrdnanceConversionCatalog.Families())
            {
                OrdnanceConversion[] choices = OrdnanceConversionCatalog.Family(family);
                OrdnanceConversion first = choices[0];
                BlueprintFeature native = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                    first.NativeFeatureGuid, "native " + family + " discovery");
                var toggles = new List<BlueprintActivatableAbility>();
                foreach (OrdnanceConversion choice in choices)
                {
                    BlueprintUnitFact named = choices.Length == 1 ? (BlueprintUnitFact)native :
                        BlueprintLibraryLookup.RequireExact<BlueprintAbility>(library, choice.NativeAbilityGuid,
                            "native " + choice.Title + " ability");
                    OrdnanceConversion captured = choice;
                    BlueprintActivatableAbility toggle = registry.Register<BlueprintActivatableAbility>(
                        GunChemistConversionSymbols.Toggle(choice.Key),
                        () => CreateConversionToggle(captured, access.DisplayNameOf(named), named.Icon,
                            set.StarredModifierBuff));
                    set.ModifierCodes[toggle] = choice.Code;
                    set.ConversionToggles[choice.Code] = toggle;
                    toggles.Add(toggle);
                }
                BlueprintFeature feature = registry.Register<BlueprintFeature>(GunChemistConversionSymbols.Feature(family),
                    () => CreateConversionDiscovery(first, access.DisplayNameOf(native), native.Icon, set.AlchemistClass,
                        set.Ordnance, toggles.ToArray()));
                set.ConversionFeatures[family] = feature;
                if (family == "holy-bomb") RegisterDispelling(library, registry, set, access);
            }
        }

        internal const string FastOrdnanceDescription =
            "If you fire your first infused shot of the round during a full attack, you can fire more infused shots for the rest of that attack, even if you kill a foe and turn to another. Use Infuse Full Attack to infuse the reloads between shots.\n\nRequires alchemist level 8.";
        internal const string InfuseFullAttackDescription =
            "Spend one use of alchemical ordnance each time you reload, manually or automatically. " +
            "During a full attack, you can fire multiple infused shots, even after switching targets. " +
            "A paid round stays loaded if you have to wait to fire it.";

        /// <summary>Fast Ordnance (E6): the discovery and its persistent Infuse Full Attack preference.</summary>
        private static void RegisterFastOrdnance(BlueprintRegistry registry, GunChemistBlueprintSet set, Sprite icon)
        {
            set.InfuseFullAttackBuff = registry.Register<BlueprintBuff>(InfuseFullAttackBuffSymbol,
                () => CreateHiddenBuff("KMG_GunChemist_InfuseFullAttack_Buff", "Infuse Full Attack",
                    InfuseFullAttackDescription));
            set.InfuseFullAttack = registry.Register<BlueprintActivatableAbility>(InfuseFullAttackSymbol,
                () => WithCounter(CreateModifierToggle("KMG_GunChemist_InfuseFullAttack_ActivatableAbility",
                    "KMG.GunChemist.InfuseFullAttack", "Infuse Full Attack", InfuseFullAttackDescription,
                    set.InfuseFullAttackBuff, icon), set.Resource));
            set.FastOrdnance = registry.Register<BlueprintFeature>(FastOrdnanceSymbol,
                () => CreateDiscovery("KMG_GunChemist_FastOrdnance_Feature", "KMG.GunChemist.FastOrdnance", "Fast Ordnance",
                    FastOrdnanceDescription, set.AlchemistClass, set.Ordnance, FastOrdnanceRules.MinimumAlchemistLevel, icon,
                    set.InfuseFullAttack));
        }

        /// <summary>Dispelling Bomb (review F2): an unstarred discovery whose own toggle sets a rider flag.</summary>
        private static void RegisterDispelling(LibraryScriptableObject library, BlueprintRegistry registry,
            GunChemistBlueprintSet set, BlueprintUnitFactAccess access)
        {
            OrdnanceUnstarredDiscovery dispelling = OrdnanceConversionCatalog.Dispelling;
            BlueprintFeature native = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library,
                dispelling.NativeFeatureGuid, "native Dispelling Bomb discovery");
            string key = GunChemistConversionSymbols.LocalizationKey(dispelling.Key);
            set.DispellingToggle = registry.Register<BlueprintActivatableAbility>(
                GunChemistConversionSymbols.Toggle(dispelling.Key), () =>
                {
                    BlueprintActivatableAbility toggle = CreateModifierToggle("KMG_GunChemist_Conversion_DispellingBomb_ActivatableAbility",
                        key + ".Toggle", dispelling.Title, GunChemistConversionText.DispellingToggle(), set.StarredModifierBuff,
                        native.Icon);
                    BlueprintUnitFactAccess.Resolve().Configure(toggle, access.DisplayNameOf(native),
                        LocalizationService.Create(key + ".Toggle.Description", GunChemistConversionText.DispellingToggle()),
                        native.Icon);
                    return toggle;
                });
            BlueprintFeature feature = registry.Register<BlueprintFeature>(GunChemistConversionSymbols.Feature(dispelling.Key), () =>
            {
                BlueprintFeature created = CreateDiscovery("KMG_GunChemist_Conversion_DispellingBomb_Feature", key, dispelling.Title,
                    GunChemistConversionText.Discovery(dispelling.Key), set.AlchemistClass, set.Ordnance,
                    dispelling.MinimumLevel, native.Icon, set.DispellingToggle);
                BlueprintUnitFactAccess.Resolve().Configure(created, access.DisplayNameOf(native),
                    LocalizationService.Create(key + ".Description", GunChemistConversionText.Discovery(dispelling.Key)), native.Icon);
                return created;
            });
            set.ConversionFeatures[dispelling.Key] = feature;
        }

        private static BlueprintActivatableAbility CreateConversionToggle(OrdnanceConversion conversion,
            Kingmaker.Localization.LocalizedString nativeName, Sprite icon, BlueprintBuff armed)
        {
            BlueprintActivatableAbility toggle = CreateModifierToggle(
                "KMG_GunChemist_Conversion_" + GunChemistConversionSymbols.Pascal(conversion.Key) + "_ActivatableAbility",
                GunChemistConversionSymbols.LocalizationKey(conversion.Key) + ".Toggle", conversion.Title,
                GunChemistConversionText.Toggle(conversion), armed, icon);
            BlueprintUnitFactAccess.Resolve().Configure(toggle, nativeName,
                LocalizationService.Create(GunChemistConversionSymbols.LocalizationKey(conversion.Key) + ".Toggle.Description",
                    GunChemistConversionText.Toggle(conversion)), icon);
            return toggle;
        }

        private static BlueprintFeature CreateConversionDiscovery(OrdnanceConversion first,
            Kingmaker.Localization.LocalizedString nativeName, Sprite icon, BlueprintCharacterClass alchemist,
            BlueprintFeature ordnance, BlueprintActivatableAbility[] toggles)
        {
            string pascal = GunChemistConversionSymbols.Pascal(first.FamilyKey);
            BlueprintFeature feature = CreateDiscovery("KMG_GunChemist_Conversion_" + pascal + "_Feature",
                "KMG.GunChemist.Conversion." + pascal, first.Title, GunChemistConversionText.Discovery(first.FamilyKey),
                alchemist, ordnance, first.MinimumLevel, icon, toggles);
            BlueprintUnitFactAccess.Resolve().Configure(feature, nativeName,
                LocalizationService.Create("KMG.GunChemist.Conversion." + pascal + ".Description",
                    GunChemistConversionText.Discovery(first.FamilyKey)), icon);
            return feature;
        }

        /// <summary>
        /// Native discoveries that grant a thrown bomb or bomb uses already require Bombs, which a Gun Chemist never has;
        /// this archetype is also excluded explicitly (as the game excludes the Vivisectionist from Fast Bombs), so a
        /// compatibility patch that relaxes their prerequisites still cannot re-grant a native throw or bomb resource.
        /// Breath Weapon Bomb is hidden this way on every path; ordinary Alchemists keep every native choice.
        /// </summary>
        private static void ExcludeFromNativeBombDiscoveries(LibraryScriptableObject library, GunChemistBlueprintSet set)
        {
            IEnumerable<string> guids = OrdnanceConversionCatalog.All.Select(value => value.NativeFeatureGuid).Distinct()
                .Concat(new[] { OrdnanceConversionCatalog.Dispelling.NativeFeatureGuid,
                    OrdnanceConversionCatalog.BreathWeaponBombFeatureGuid,
                    OrdnanceConversionCatalog.ExtraBombsFeatureGuid });
            foreach (string guid in guids)
                AppendNoArchetype(BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, guid,
                    "native bomb discovery " + guid), set, "$KMG_GunChemist_NoNativeBombDiscovery");
        }

        private static void AppendNoArchetype(BlueprintFeature feature, GunChemistBlueprintSet set, string name)
        {
            set.ReplacedBombChoices.Add(feature);
            BlueprintComponent[] components = feature.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            if (components.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteNoArchetype>().Any(value =>
                    ReferenceEquals(value.Archetype, set.Archetype)))
                return;
            var exclusion = ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteNoArchetype>();
            exclusion.name = name;
            exclusion.CharacterClass = set.AlchemistClass;
            exclusion.Archetype = set.Archetype;
            set.Registration.Assign(feature.ComponentsArray, value => feature.ComponentsArray = value,
                components.Concat(new BlueprintComponent[] { exclusion }).ToArray());
        }

        internal static IEnumerable<int> BombLevels()
        {
            for (int level = 1; level <= 19; level += 2) yield return level;
        }

        /// <summary>A Gun Chemist-only discovery: Alchemical Ordnance required (and an Alchemist level when given).</summary>
        private static BlueprintFeature CreateDiscovery(string internalName, string key, string name, string description,
            BlueprintCharacterClass alchemist, BlueprintFeature ordnance, int minimumLevel, Sprite icon,
            params BlueprintUnitFact[] grants)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = internalName;
            feature.Ranks = 1;
            feature.IsClassFeature = true;
            feature.Groups = new[] { FeatureGroup.Discovery };
            // Gun Chemist-only: hidden from every other character's discovery list (native flag for unavailable rows).
            feature.HideNotAvailibleInUI = true;
            var components = new List<BlueprintComponent>();
            var gunChemist = ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteFeature>();
            gunChemist.name = "$" + internalName + "_RequiresOrdnance";
            gunChemist.Feature = ordnance;
            components.Add(gunChemist);
            if (minimumLevel > 0)
            {
                var level = ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteClassLevel>();
                level.name = "$" + internalName + "_AlchemistLevel";
                level.CharacterClass = alchemist;
                level.Level = minimumLevel;
                components.Add(level);
            }
            if (grants.Length > 0)
            {
                var facts = ScriptableObject.CreateInstance<AddFacts>();
                facts.name = "$" + internalName + "_Grants";
                facts.Facts = grants;
                components.Add(facts);
            }
            feature.ComponentsArray = components.ToArray();
            BlueprintUnitFactAccess.Resolve().Configure(feature, LocalizationService.Create(key + ".Name", name),
                LocalizationService.Create(key + ".Description", description), icon);
            return feature;
        }

        private static BlueprintActivatableAbility CreateModifierToggle(string internalName, string key, string name,
            string description, BlueprintBuff buff, Sprite icon)
        {
            var ability = ScriptableObject.CreateInstance<BlueprintActivatableAbility>();
            ability.name = internalName;
            BlueprintUnitFactAccess.Resolve().Configure(ability, LocalizationService.Create(key + ".Name", name),
                LocalizationService.Create(key + ".Description", description), icon);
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
            ability.ComponentsArray = Array.Empty<BlueprintComponent>();
            ability.ResourceAssetIds = Array.Empty<string>();
            return ability;
        }

        /// <summary>Stable identities hydrate in both modes. Offer new choices only when the module is active.</summary>
        internal static void OfferDiscoveries(LibraryScriptableObject library, GunChemistBlueprintSet set, bool publish)
        {
            BlueprintFeature[] discoveries = new[] { set.ChemicalStability, set.ExplodingBullet, set.FastOrdnance }
                .Concat(set.ConversionFeatures.Values).ToArray();
            BlueprintFeatureSelection native = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library,
                DiscoverySelectionGuid, "native Alchemist Discovery selection");
            // Tweak or Treat copies the native list into its Extra Discovery feat while the library loads, before the
            // Gun Chemist's discoveries exist, so the feat needs them too.
            BlueprintFeatureSelection extra = ExtraDiscovery(library, native);
            set.DiscoverySelections.Add(native);
            if (extra != null) set.DiscoverySelections.Add(extra);
            foreach (BlueprintFeatureSelection selection in set.DiscoverySelections)
                PublishDiscoveries(selection, set.Registration, publish, discoveries);
        }

        /// <summary>
        /// Tweak or Treat's Extra Discovery for the ordinary Discovery class feature, or null. The mod must be switched on.
        /// It must be that exact feat, under its own identity, and still require that exact selection; its Vivisectionist
        /// and Mindchemist feats require other selections.
        /// </summary>
        internal static BlueprintFeatureSelection ExtraDiscovery(LibraryScriptableObject library,
            BlueprintFeatureSelection native)
        {
            BlueprintScriptableObject found;
            if (!library.BlueprintsByAssetId.TryGetValue(ExtraDiscoverySelectionGuid, out found) || found == null) return null;
            var extra = found as BlueprintFeatureSelection;
            string provider;
            try { Compatibility.OptionalProvider.Find("TweakOrTreat", out provider); }
            catch (InvalidOperationException exception) { provider = exception.Message; }
            // Its choices must still ask for their own requirements, and the ordinary selection must be required, not optional.
            bool valid = provider == "ready" && extra != null && extra.AssetGuid == ExtraDiscoverySelectionGuid && extra.AllFeatures != null && extra.Features != null &&
                !extra.IgnorePrerequisites && !native.IgnorePrerequisites &&
                (extra.ComponentsArray ?? Array.Empty<BlueprintComponent>()).OfType<PrerequisiteFeature>()
                    .Any(value => ReferenceEquals(value.Feature, native) && value.Group == Prerequisite.GroupType.All);
            ModContext context;
            if (ModContext.TryGet(out context))
            {
                if (valid) context.Logger.Info("gun-chemist", "extra-discovery.included", "feat=" + extra.name);
                else context.Logger.Warning("gun-chemist", "extra-discovery.refused", "The installed Extra Discovery feat (" +
                    found.name + ", provider " + provider + ") is not the expected feat of an active Tweak or Treat. It was left unchanged and does not offer Gun Chemist discoveries.");
            }
            return valid ? extra : null;
        }

        private static void PublishDiscoveries(BlueprintFeatureSelection selection, RegistrationJournal changes,
            bool publish, params BlueprintFeature[] discoveries)
        {
            changes.Assign(selection.AllFeatures, value => selection.AllFeatures = value,
                RegistrationJournal.Choices(selection.AllFeatures, publish, discoveries));
            changes.Assign(selection.Features, value => selection.Features = value,
                RegistrationJournal.Choices(selection.Features, publish, discoveries));
        }

        private static BlueprintAbility CreateClearMisfire(Sprite icon)
        {
            var ability = ScriptableObject.CreateInstance<BlueprintAbility>();
            ability.name = "KMG_GunChemist_ClearMisfire_Ability";
            BlueprintUnitFactAccess.Resolve().Configure(ability,
                LocalizationService.Create("KMG.GunChemist.ClearMisfire.Name", "Clear Misfire"),
                LocalizationService.Create("KMG.GunChemist.ClearMisfire.Description",
                    "As a standard action, spend one use of Alchemical Ordnance to clear a misfire from a broken firearm you wield. You keep the loaded round and any infusion. This cannot repair a wrecked firearm."), icon);
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.CanTargetPoint = ability.CanTargetEnemies = ability.CanTargetFriends = false;
            ability.SpellResistance = false;
            ability.ActionType = UnitCommand.CommandType.Standard;
            ability.SetIsFullRoundAction(false);
            ability.NeedEquipWeapons = true;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Self;
            ability.ActionBarAutoFillIgnored = false;
            ability.ResourceAssetIds = Array.Empty<string>();
            ability.LocalizedDuration = LocalizationService.Create("KMG.GunChemist.ClearMisfire.Duration", "Instantaneous");
            ability.LocalizedSavingThrow = LocalizationService.Create("KMG.GunChemist.ClearMisfire.Save", "None");
            var logic = ScriptableObject.CreateInstance<ClearMisfireAbilityLogic>();
            logic.name = "$KMG_GunChemist_ClearMisfire";
            ability.ComponentsArray = new BlueprintComponent[] { logic };
            return ability;
        }

        private static BlueprintFeature CreateGunsmith(BlueprintAbility clearMisfire, Sprite icon)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_GunChemist_Gunsmith_Feature";
            feature.Ranks = 1;
            feature.IsClassFeature = true;
            var facts = ScriptableObject.CreateInstance<AddFacts>();
            facts.name = "$KMG_GunChemist_GrantClearMisfire";
            facts.Facts = new BlueprintUnitFact[] { clearMisfire };
            feature.ComponentsArray = new BlueprintComponent[] { facts };
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.GunChemist.Gunsmith.Name", "Gunsmith"),
                LocalizationService.Create("KMG.GunChemist.Gunsmith.Description",
                    "You start with a battered firearm, ammunition and a Gunsmith’s Kit. You can spend one use of Alchemical Ordnance to clear a misfire as a standard action."),
                icon);
            return feature;
        }

        private static BlueprintFeatureSelection CreateRepeatFireCombatFeat(BlueprintFeatureSelection fighterFeats,
            BlueprintFeature[] rapidReload)
        {
            var selection = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
            selection.name = "KMG_GunChemist_RepeatFire_CombatFeat_Selection";
            selection.Ranks = 1;
            selection.IgnorePrerequisites = false;
            selection.Obligatory = false;
            selection.Group = FeatureGroup.CombatFeat;
            selection.Group2 = FeatureGroup.None;
            selection.Features = (BlueprintFeature[])(fighterFeats.AllFeatures ?? Array.Empty<BlueprintFeature>()).Clone();
            selection.AllFeatures = (BlueprintFeature[])(fighterFeats.AllFeatures ?? Array.Empty<BlueprintFeature>()).Clone();
            // Offered only to a character who already holds Rapid Reload (any published firearm type).
            var holdsRapidReload = ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteFeaturesFromList>();
            holdsRapidReload.name = "$KMG_GunChemist_RepeatFire_HoldsRapidReload";
            holdsRapidReload.Features = (BlueprintFeature[])rapidReload.Clone();
            holdsRapidReload.Amount = 1;
            selection.ComponentsArray = new BlueprintComponent[] { holdsRapidReload };
            BlueprintUnitFactAccess.Resolve().Configure(selection,
                LocalizationService.Create("KMG.GunChemist.RepeatFire.CombatFeat.Name", "Repeat Fire: Combat Feat"),
                LocalizationService.Create("KMG.GunChemist.RepeatFire.CombatFeat.Description",
                    "If you already have Rapid Reload, Repeat Fire can grant a combat feat for which you qualify instead."),
                null);
            return selection;
        }

        private static BlueprintFeatureSelection CreateRepeatFire(BlueprintFeature[] rapidReload,
            BlueprintFeatureSelection combatFeat, Sprite icon)
        {
            var selection = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
            selection.name = "KMG_GunChemist_RepeatFire_Selection";
            selection.Ranks = 1;
            selection.IsClassFeature = true;
            selection.IgnorePrerequisites = false;
            selection.Obligatory = true;
            selection.Group = FeatureGroup.None;
            selection.Group2 = FeatureGroup.None;
            BlueprintFeature[] options = rapidReload.Concat(new BlueprintFeature[] { combatFeat }).ToArray();
            selection.Features = (BlueprintFeature[])options.Clone();
            selection.AllFeatures = (BlueprintFeature[])options.Clone();
            selection.ComponentsArray = Array.Empty<BlueprintComponent>();
            BlueprintUnitFactAccess.Resolve().Configure(selection,
                LocalizationService.Create("KMG.GunChemist.RepeatFire.Name", "Repeat Fire"),
                LocalizationService.Create("KMG.GunChemist.RepeatFire.Description",
                    "At 6th level, you gain Rapid Reload as a bonus feat for one type of firearm. If you already have Rapid Reload, you may choose another firearm type or take a combat feat you qualify for."), icon);
            return selection;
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
            BlueprintFeature gunsmithing, BlueprintFeature ordnance, BlueprintFeature savant, BlueprintFeature gunsmith,
            BlueprintFeature repeatFire, Sprite icon)
        {
            var archetype = ScriptableObject.CreateInstance<BlueprintArchetype>();
            archetype.name = "KMG_GunChemist_Archetype";
            archetype.LocalizedName = LocalizationService.Create("KMG.GunChemist.Name", "Gun Chemist");
            archetype.LocalizedDescription = LocalizationService.Create("KMG.GunChemist.Description",
                "Where other alchemists throw bombs, a gun chemist infuses ammunition with volatile compounds. With the right discovery, a single shot can burn a foe, knock it down, or break a spell. Gun chemists still prepare extracts and brew mutagens.");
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
            archetype.AddFeatures = new[] { Entry(1, firearmProficiency, gunsmithing, ordnance, gunsmith) }
                .Concat(SavantLevels.Select(level => level == RepeatFireLevel ? Entry(level, savant, repeatFire) :
                    Entry(level, savant)))
                .Concat(SavantLevels.Contains(RepeatFireLevel) ? Array.Empty<LevelEntry>() :
                    new[] { Entry(RepeatFireLevel, repeatFire) })
                .OrderBy(entry => entry.Level).ToArray();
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
            var turn = ScriptableObject.CreateInstance<OrdnanceTurnStart>();
            turn.name = "$KMG_GunChemist_OrdnanceTurnStart";
            feature.ComponentsArray = new BlueprintComponent[] { add, amount, facts, initialRestore, turn };
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.GunChemist.AlchemicalOrdnance.Name", OrdnanceName),
                LocalizationService.Create("KMG.GunChemist.AlchemicalOrdnance.Description", OrdnanceDescription), icon);
            return feature;
        }

        private static BlueprintActivatableAbility WithCounter(BlueprintActivatableAbility ability,
            BlueprintAbilityResource resource)
        {
            ability.DeactivateImmediately = false;
            var components = ability.ComponentsArray.ToList();
            if (!components.OfType<InfuseNextReloadRestriction>().Any())
            {
                var restriction = ScriptableObject.CreateInstance<InfuseNextReloadRestriction>();
                restriction.name = "$KMG_GunChemist_InfuseFullAttackRestriction";
                components.Add(restriction);
            }
            var display = ScriptableObject.CreateInstance<ActivatableAbilityResourceLogic>();
            display.name = "$KMG_GunChemist_OrdnanceRemaining";
            display.RequiredResource = resource;
            display.SpendType = ActivatableAbilityResourceLogic.ResourceSpendType.Never;
            components.Add(display);
            ability.ComponentsArray = components.ToArray();
            return ability;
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
            return CreateInfusionEnchantment("KMG_GunChemist_Infusion");
        }

        internal static BlueprintWeaponEnchantment CreateInfusionEnchantment(string name)
        {
            var blueprint = ScriptableObject.CreateInstance<BlueprintWeaponEnchantment>();
            blueprint.name = name;
            var marker = ScriptableObject.CreateInstance<OrdnanceInfusionMarkerComponent>();
            marker.name = "$KMG_GunChemist_Infusion";
            blueprint.ComponentsArray = new BlueprintComponent[] { marker };
            return blueprint;
        }

        private static void Validate(GunChemistBlueprintSet set, BlueprintFeature throwAnything,
            BlueprintFeature bombs, BlueprintFeature poisonResistance, BlueprintFeature poisonImmunity,
            BlueprintFeature firearmProficiency, BlueprintFeature gunsmithing)
        {
            foreach (var mode in new[] { set.InfuseNextReload, set.InfuseFullAttack })
            {
                var counter = mode.ComponentsArray.OfType<ActivatableAbilityResourceLogic>().Single();
                if (counter.RequiredResource != set.Resource ||
                    counter.SpendType != ActivatableAbilityResourceLogic.ResourceSpendType.Never ||
                    mode.ComponentsArray.OfType<InfuseNextReloadRestriction>().Count() != 1)
                    throw new InvalidOperationException("Gun Chemist requires one read-only ordnance count on each mode.");
            }
            BlueprintArchetype archetype = set.Archetype;
            List<BlueprintFeatureBase> removed = archetype.RemoveFeatures.SelectMany(value => value.Features).ToList();
            List<BlueprintFeatureBase> added = archetype.AddFeatures.SelectMany(value => value.Features).ToList();
            var failures = new List<string>();
            Action<string, bool> check = (name, ok) => { if (!ok) failures.Add(name); };
            check("parent-class", archetype.GetParentClass() == set.AlchemistClass);
            check("removal-levels", archetype.RemoveFeatures.Select(value => value.Level)
                .SequenceEqual(GunChemistLevelPlan.RemovalLevels()));
            check("removed-bombs", removed.Count(value => ReferenceEquals(value, bombs)) == 10);
            check("removed-throw-anything", removed.Count(value => ReferenceEquals(value, throwAnything)) == 1);
            check("removed-poison-resistance", removed.Count(value => ReferenceEquals(value, poisonResistance)) == 3);
            check("removed-poison-immunity", removed.Count(value => ReferenceEquals(value, poisonImmunity)) == 1);
            check("removed-count", removed.Count == GunChemistLevelPlan.RemovedFeatureCount);
            check("savant-ranks", added.Count(value => ReferenceEquals(value, set.CartridgeSavant)) == SavantLevels.Length);
            check("addition-entries", archetype.AddFeatures.Length == 1 + SavantLevels.Length +
                (SavantLevels.Contains(RepeatFireLevel) ? 0 : 1));
            check("level-1-entry", archetype.AddFeatures.Length > 0 && archetype.AddFeatures[0].Level == 1 &&
                archetype.AddFeatures[0].Features.SequenceEqual(new BlueprintFeatureBase[] {
                    firearmProficiency, gunsmithing, set.Ordnance, set.Gunsmith }));
            check("repeat-fire", added.Count(value => ReferenceEquals(value, set.RepeatFire)) == 1 &&
                archetype.AddFeatures.Single(entry => entry.Features.Contains(set.RepeatFire)).Level == RepeatFireLevel &&
                set.RepeatFire.AllFeatures.Length >= 2);
            check("infuse-toggle", set.InfuseNextReload.Buff == set.InfuseNextReloadBuff && !set.InfuseNextReload.IsOnByDefault);
            check("infusion-marker", set.Infusion.ComponentsArray.OfType<OrdnanceInfusionMarkerComponent>().Count() == 1);
            check("fast-ordnance", set.FastOrdnance != null && set.InfuseFullAttack != null &&
                set.InfuseFullAttack.Buff == set.InfuseFullAttackBuff && !set.InfuseFullAttack.IsOnByDefault &&
                set.FastOrdnance.HideNotAvailibleInUI &&
                set.FastOrdnance.ComponentsArray.OfType<AddFacts>().Any(value => value.Facts.Contains(set.InfuseFullAttack)) &&
                set.FastOrdnance.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteClassLevel>()
                    .Any(value => value.Level == FastOrdnanceRules.MinimumAlchemistLevel));
            check("conversion-families", set.ConversionFeatures.Count == OrdnanceConversionCatalog.Families().Count() + 1);
            BlueprintFeature dispellingFeature;
            check("dispelling-unstarred", set.DispellingToggle != null && !set.ModifierCodes.ContainsKey(set.DispellingToggle) &&
                set.ConversionFeatures.TryGetValue(OrdnanceConversionCatalog.Dispelling.Key, out dispellingFeature) &&
                dispellingFeature.ComponentsArray.OfType<AddFacts>().Any(value => value.Facts.Contains(set.DispellingToggle)) &&
                dispellingFeature.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteClassLevel>()
                    .Any(value => value.Level == OrdnanceConversionCatalog.Dispelling.MinimumLevel));
            check("conversion-toggles", set.ConversionToggles.Count == OrdnanceConversionCatalog.All.Length &&
                set.ModifierCodes.Count == OrdnanceConversionCatalog.All.Length + 1 &&
                set.ModifierCodes.Values.Distinct().Count() == set.ModifierCodes.Count);
            foreach (OrdnanceConversion conversion in OrdnanceConversionCatalog.All)
            {
                BlueprintActivatableAbility toggle;
                BlueprintFeature feature;
                bool ok = set.ConversionToggles.TryGetValue(conversion.Code, out toggle) &&
                    set.ConversionFeatures.TryGetValue(conversion.FamilyKey, out feature) &&
                    toggle.Buff == set.StarredModifierBuff && !toggle.IsOnByDefault && toggle.Icon != null &&
                    feature.Icon != null && feature.HideNotAvailibleInUI &&
                    feature.ComponentsArray.OfType<AddFacts>().Any(value => value.Facts.Contains(toggle)) &&
                    (conversion.MinimumLevel == 0 ||
                        feature.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteClassLevel>()
                            .Any(value => value.Level == conversion.MinimumLevel && value.CharacterClass == set.AlchemistClass));
                check("conversion:" + conversion.Key, ok);
            }
            if (failures.Count > 0)
                throw new InvalidOperationException("Gun Chemist blueprint validation failed: " +
                    string.Join(", ", failures.ToArray()) + ".");
        }

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            return new LevelEntry { Level = level, Features = features.ToList() };
        }

        internal static void SetPrivate(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new MissingFieldException(target.GetType().FullName, fieldName);
            field.SetValue(target, value);
        }
    }
}
