using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Localization;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Test-only stand-ins for another mod's abilities that are named like Magic Circle, registered when the game's
    /// blueprint library loads (before the product's first-update reconciliation reads the final library).
    /// <list type="bullet">
    /// <item>foreignStoryCircleAbilities: the two abilities a player's session log named when the product switched its
    /// own Magic Circle off (duplicate.final-live), with those identities and blueprint names, ability type Spell and
    /// the display name "Magic Circle against Good". That mod's developer describes both as a boss character's own
    /// abilities, entered on no spell list and learnable by no player character: KWR_VandianaMagicCircleSpell is a copy
    /// of the game's Protection from Good, and KWR_A4Prepared_MagicCircleAgainstGood is a placeholder of its own. The
    /// first stand-in is the same kind of copy and keeps what such a copy keeps: the donor's variant parent, which
    /// class spell lists offer and which does not offer the copy. The second keeps a native donor's spell-list
    /// components and has no parent. The product passes over exactly these two identities.</item>
    /// </list>
    /// Every other stand-in is an ability the product does not know, named like Magic Circle, and must withdraw the
    /// product's Magic Circle as the released guard did:
    /// <list type="bullet">
    /// <item>foreignClassListCircleSpell=&lt;class blueprint name&gt;: "Magic Circle against Evil" entered at level 3 of
    /// that selectable class's own spell list with its spell-list component ("true" means WizardClass).</item>
    /// <item>foreignFeatureListCircleSpell: the same spell entered at level 3 of a spell list that no class book uses
    /// and that a feature teaches from (the first feature, by identity, with a native LearnSpellList component on such
    /// a list: a domain's list).</item>
    /// <item>foreignClassListCircleVariant=&lt;class blueprint name&gt;: a grouped spell "Warding Circles" entered at level
    /// 3 of that class's list, whose variant choices are two abilities named "Magic Circle against Evil/Good"; the
    /// second has no parent link.</item>
    /// <item>foreignDirectGrantCircleSpell: "Magic Circle against Evil" on no spell list, granted directly by a feature
    /// with the native AddKnownSpell component (Wizard, level 3) that is added to the general feat selection.</item>
    /// <item>foreignPrivateListCircleAbility: after the product has published, a spell list that no class book and no
    /// feature names (an encounter's private list) is registered holding a copy of the Wizard list's level-3 entries,
    /// our grouped spell among them, and one more ability named "Magic Circle against Law".</item>
    /// </list>
    /// They are not the other mod's code and are not claimed to reproduce anything else it does.
    /// </summary>
    internal static class MagicCircleConditions
    {
        public const string ForeignStoryCircleAbilities = "foreignStoryCircleAbilities";
        public const string ForeignPrivateListCircleAbility = "foreignPrivateListCircleAbility";
        public const string ForeignClassListCircleSpell = "foreignClassListCircleSpell";
        public const string ForeignClassListCircleVariant = "foreignClassListCircleVariant";
        public const string ForeignFeatureListCircleSpell = "foreignFeatureListCircleSpell";
        public const string ForeignDirectGrantCircleSpell = "foreignDirectGrantCircleSpell";
        public static readonly string[] Known = { ForeignStoryCircleAbilities, ForeignPrivateListCircleAbility, ForeignClassListCircleSpell, ForeignClassListCircleVariant,
            ForeignFeatureListCircleSpell, ForeignDirectGrantCircleSpell };

        public const string StorySpellGuid = "bb1260811998ec02b9d6003258c34896";
        public const string StoryPreparedGuid = "7946d5acca7ba466a2492a131a8bd96c";
        private const string ClassListSpellGuid = "5d1c0f3a9b7e4c26a84f1e6d2b90c7a3";
        private const string FeatureListSpellGuid = "6b0a7c2d9e8f4a1b8c4d9e0f1a2b3c45";
        private const string DirectGrantSpellGuid = "7a1b8d3e0f9a4b2c9d5e0f1a2b3c4d56";
        private const string DirectGrantFeatureGuid = "8b2c9e4f1a0b4c3d8e6f1a2b3c4d5e67";
        private const string GeneralFeatSelection = "247a4068296e8be42890143f451b4b45";
        private const string VariantParentGuid = "8a4be1c07d5f4f0b9c3a2e6d1f7b5a90";
        private const string VariantEvilGuid = "1f6c2d8e4b3a4c7d9e0f5a6b7c8d9e01";
        private const string VariantGoodGuid = "2e7d3c9f5a4b4d8e8f1a6b7c8d9e0f12";
        internal const string PrivateListGuid = "3d8e4f0a6b5c4e9f9a2b7c8d9e0f1a23";
        private const string PrivateAbilityGuid = "4c9f5a1b7c6d4f0a8b3c8d9e0f1a2b34";
        private const string NativeProtectionFromEvil = "eee384c813b6d74498d1b9cc720d61f4";
        private const string NativeProtectionFromGood = "2ac7637daeb2aa143a3bae860095b63e";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool story, privateList, featureList, directGrant, registered, privateRegistered;
        private static readonly HashSet<BlueprintSpellList> FeatureTaughtLists = new HashSet<BlueprintSpellList>();
        private static string classListSpell, classListVariant;
        private static LibraryScriptableObject library;

        /// <summary>The registered stand-ins.</summary>
        public static readonly List<BlueprintAbility> Registered = new List<BlueprintAbility>();
        private static readonly Dictionary<string, string> Notes = new Dictionary<string, string>();
        private static readonly Dictionary<BlueprintAbility, string> GrantingFeatures = new Dictionary<BlueprintAbility, string>();

        public static void Apply(HarmonyInstance harmony, IDictionary<string, string> conditions, JObject applied)
        {
            story = Enabled(conditions, ForeignStoryCircleAbilities);
            privateList = Enabled(conditions, ForeignPrivateListCircleAbility);
            classListSpell = ClassName(conditions, ForeignClassListCircleSpell);
            classListVariant = ClassName(conditions, ForeignClassListCircleVariant);
            featureList = Enabled(conditions, ForeignFeatureListCircleSpell);
            directGrant = Enabled(conditions, ForeignDirectGrantCircleSpell);
            if (!story && !privateList && !featureList && !directGrant && classListSpell == null && classListVariant == null) return;
            MethodInfo load = typeof(LibraryScriptableObject).GetMethod("LoadDictionary", Any);
            if (load == null) throw new MissingMethodException(typeof(LibraryScriptableObject).FullName, "LoadDictionary");
            harmony.Patch(load, null, new HarmonyMethod(typeof(MagicCircleConditions).GetMethod(nameof(RegisterPostfix), Any)));
            if (privateList)
            {
                Type publication = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Blueprints.MagicCircleSpellListPublication", true);
                MethodInfo publish = publication.GetMethod("Publish", Any);
                if (publish == null) throw new MissingMethodException(publication.FullName, "Publish");
                harmony.Patch(publish, null, new HarmonyMethod(typeof(MagicCircleConditions).GetMethod(nameof(AfterPublishPostfix), Any)));
                applied[ForeignPrivateListCircleAbility] = "a spell list named by no class book or feature, holding the Wizard list's level-3 entries and a named ability, registered after the product's publication";
            }

            if (directGrant) applied[ForeignDirectGrantCircleSpell] = "a spell named Magic Circle against Evil on no spell list, granted by a general feat through AddKnownSpell, at library load";
            if (featureList) applied[ForeignFeatureListCircleSpell] = "a spell named Magic Circle against Evil entered at level 3 of a spell list that only a feature teaches from, at library load";
            if (story) applied[ForeignStoryCircleAbilities] = "two abilities named like Magic Circle, on no spell list, registered at library load; the first keeps its donor's listed variant parent";
            if (classListSpell != null) applied[ForeignClassListCircleSpell] = "a spell named Magic Circle against Evil entered at level 3 of the " + classListSpell + " spell list at library load";
            if (classListVariant != null) applied[ForeignClassListCircleVariant] = "a grouped spell whose variants are named like Magic Circle entered at level 3 of the " + classListVariant + " spell list at library load";
        }

        private static bool Enabled(IDictionary<string, string> conditions, string name)
        {
            return conditions.TryGetValue(name, out string value) && !string.IsNullOrWhiteSpace(value) &&
                !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
        }

        private static string ClassName(IDictionary<string, string> conditions, string name)
        {
            if (!Enabled(conditions, name)) return null;
            string value = conditions[name].Trim();
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ? "WizardClass" : value;
        }

        private static IEnumerable<BlueprintSpellList> ClassBookLists()
        {
            foreach (BlueprintCharacterClass characterClass in library.Root.Progression.CharacterClasses)
            {
                if (characterClass == null) continue;
                if (characterClass.Spellbook != null && characterClass.Spellbook.SpellList != null) yield return characterClass.Spellbook.SpellList;
                foreach (BlueprintArchetype archetype in characterClass.Archetypes ?? new BlueprintArchetype[0])
                    if (archetype != null && archetype.ReplaceSpellbook != null && archetype.ReplaceSpellbook.SpellList != null) yield return archetype.ReplaceSpellbook.SpellList;
            }
        }

        private static BlueprintSpellList ClassList(string className)
        {
            BlueprintCharacterClass found = library.Root.Progression.CharacterClasses.FirstOrDefault(c => c != null && c.name == className);
            if (found == null || found.Spellbook == null || found.Spellbook.SpellList == null)
                throw new InvalidOperationException("no selectable class with a spell list is named " + className);
            return found.Spellbook.SpellList;
        }

        // Runs before the product's own LoadDictionary postfix, so the product meets these as part of the installation.
        [HarmonyPriority(Priority.First)]
        private static void RegisterPostfix(LibraryScriptableObject __instance)
        {
            if (registered || __instance == null || __instance.BlueprintsByAssetId == null) return;
            if (!__instance.BlueprintsByAssetId.ContainsKey(NativeProtectionFromEvil) || !__instance.BlueprintsByAssetId.ContainsKey(NativeProtectionFromGood)) return;
            registered = true;
            library = __instance;
            var fromEvil = (BlueprintAbility)__instance.BlueprintsByAssetId[NativeProtectionFromEvil];
            var fromGood = (BlueprintAbility)__instance.BlueprintsByAssetId[NativeProtectionFromGood];
            if (story)
            {
                // A copy of Protection from Good as the other mod makes it: Instantiate keeps the donor's variant parent.
                BlueprintAbility spell = Clone(fromGood, StorySpellGuid, "KWR_VandianaMagicCircleSpell", "Magic Circle against Good");
                spell.ComponentsArray = spell.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.Base.AbilitySpawnFx>().Cast<BlueprintComponent>().ToArray();
                Notes[StorySpellGuid] = "copy of Protection from Good; donor's variant parent kept; components replaced";
                BlueprintAbility prepared = Clone(fromEvil, StoryPreparedGuid, "KWR_A4Prepared_MagicCircleAgainstGood", "Magic Circle against Good");
                prepared.Parent = null;
                Notes[StoryPreparedGuid] = "placeholder with no parent; keeps a native donor's spell-list components";
            }

            if (classListSpell != null)
            {
                BlueprintSpellList list = ClassList(classListSpell);
                BlueprintAbility spell = Clone(fromEvil, ClassListSpellGuid, "KmgLoaderCompat_ForeignMagicCircleAgainstEvil", "Magic Circle against Evil");
                spell.Parent = null;
                Enter(list, spell);
                Notes[ClassListSpellGuid] = "entered at level 3 of " + list.name + " (" + classListSpell + ")";
            }

            if (featureList)
            {
                var classBooks = new HashSet<BlueprintSpellList>(ClassBookLists());
                var pick = __instance.BlueprintsByAssetId.Values.OfType<BlueprintFeatureBase>().Where(feature => feature != null && feature.ComponentsArray != null)
                    .OrderBy(feature => feature.AssetGuid, StringComparer.Ordinal)
                    .SelectMany(feature => feature.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.LearnSpellList>().Select(component => new { feature, component.SpellList }))
                    .FirstOrDefault(row => row.SpellList != null && !classBooks.Contains(row.SpellList) && row.SpellList.SpellsByLevel != null &&
                        row.SpellList.SpellsByLevel.Count(level => level != null && level.SpellLevel == 3 && level.Spells != null) == 1);
                if (pick == null) throw new InvalidOperationException("no feature teaches from a spell list outside the class books");
                BlueprintAbility spell = Clone(fromEvil, FeatureListSpellGuid, "KmgLoaderCompat_ForeignDomainMagicCircleAgainstEvil", "Magic Circle against Evil");
                spell.Parent = null;
                Enter(pick.SpellList, spell);
                FeatureTaughtLists.Add(pick.SpellList);
                Notes[FeatureListSpellGuid] = "entered at level 3 of " + pick.SpellList.name + ", which no class book uses and the feature " + pick.feature.name + " teaches from (LearnSpellList)";
            }

            if (directGrant)
            {
                BlueprintAbility spell = Clone(fromEvil, DirectGrantSpellGuid, "KmgLoaderCompat_ForeignGrantedMagicCircleAgainstEvil", "Magic Circle against Evil");
                spell.Parent = null;
                spell.ComponentsArray = spell.ComponentsArray.Where(component => !(component is SpellListComponent)).ToArray();
                BlueprintCharacterClass wizard = library.Root.Progression.CharacterClasses.First(c => c != null && c.name == "WizardClass");
                var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
                feature.name = "KmgLoaderCompat_ForeignCircleTraining";
                typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(feature, DirectGrantFeatureGuid);
                feature.Ranks = 1;
                var grant = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.FactLogic.AddKnownSpell>();
                grant.name = "$KmgLoaderCompat_ForeignCircleGrant";
                grant.CharacterClass = wizard;
                grant.SpellLevel = 3;
                grant.Spell = spell;
                feature.ComponentsArray = new BlueprintComponent[] { grant };
                library.BlueprintsByAssetId.Add(DirectGrantFeatureGuid, feature);
                library.GetAllBlueprints().Add(feature);
                var feats = (Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection)library.BlueprintsByAssetId[GeneralFeatSelection];
                feats.AllFeatures = feats.AllFeatures.Concat(new BlueprintFeature[] { feature }).ToArray();
                Notes[DirectGrantSpellGuid] = "on no spell list; the feature " + feature.name + " grants it through AddKnownSpell (WizardClass, level 3) and is offered by " + feats.name;
                GrantingFeatures[spell] = feature.name;
            }

            if (classListVariant != null)
            {
                BlueprintSpellList list = ClassList(classListVariant);
                BlueprintAbility parent = Clone(fromEvil, VariantParentGuid, "KmgLoaderCompat_ForeignWardingCircles", "Warding Circles");
                parent.Parent = null;
                BlueprintAbility evil = Clone(fromEvil, VariantEvilGuid, "KmgLoaderCompat_ForeignWardingCircle_Evil", "Magic Circle against Evil");
                BlueprintAbility good = Clone(fromGood, VariantGoodGuid, "KmgLoaderCompat_ForeignWardingCircle_Good", "Magic Circle against Good");
                evil.Parent = parent;
                good.Parent = null;
                var choices = ScriptableObject.CreateInstance<AbilityVariants>();
                choices.name = "$KmgLoaderCompat_ForeignWardingChoices";
                choices.Variants = new[] { evil, good };
                parent.ComponentsArray = new BlueprintComponent[] { choices };
                Enter(list, parent);
                Notes[VariantParentGuid] = "grouped spell entered at level 3 of " + list.name + " (" + classListVariant + "); not itself named like a circle";
                Notes[VariantEvilGuid] = "variant exposed by the listed grouped spell; parent link set";
                Notes[VariantGoodGuid] = "variant exposed by the listed grouped spell; no parent link";
            }
        }

        // Runs after the product's own spell-list publication, so the private list can hold our grouped spell.
        private static void AfterPublishPostfix()
        {
            if (!privateList || privateRegistered || library == null) return;
            privateRegistered = true;
            BlueprintSpellList wizard = ClassList("WizardClass");
            var fromEvil = (BlueprintAbility)library.BlueprintsByAssetId[NativeProtectionFromEvil];
            BlueprintAbility ability = Clone(fromEvil, PrivateAbilityGuid, "KmgLoaderCompat_EncounterMagicCircleAgainstLaw", "Magic Circle against Law");
            ability.Parent = null;
            var list = ScriptableObject.CreateInstance<BlueprintSpellList>();
            list.name = "KmgLoaderCompat_EncounterPrivateSpellList";
            typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(list, PrivateListGuid);
            var level = new SpellLevelList(3);
            level.Spells = wizard.SpellsByLevel.Single(value => value != null && value.SpellLevel == 3).Spells.ToList();
            level.Spells.Add(ability);
            list.SpellsByLevel = new[] { new SpellLevelList(0), new SpellLevelList(1), new SpellLevelList(2), level };
            library.BlueprintsByAssetId.Add(PrivateListGuid, list);
            library.GetAllBlueprints().Add(list);
            Notes[PrivateAbilityGuid] = "entered at level 3 of " + list.name + ", a list named by no class book or feature, beside a copy of the Wizard list's level-3 entries";
        }

        private static BlueprintAbility Clone(BlueprintAbility donor, string guid, string name, string displayName)
        {
            if (library.BlueprintsByAssetId.ContainsKey(guid)) throw new InvalidOperationException("the identity " + guid + " is already in the library");
            BlueprintAbility clone = UnityEngine.Object.Instantiate(donor);
            clone.name = name;
            typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(clone, guid);
            string key = "KmgLoaderCompatHarness.MagicCircle." + guid;
            LocalizationManager.CurrentPack.Strings[key] = displayName;
            LocalizationManager.CurrentPackFast.Strings[key] = displayName;
            typeof(BlueprintUnitFact).GetField("m_DisplayName", Any).SetValue(clone, PresentationProbes.Keyed(key));
            library.BlueprintsByAssetId.Add(guid, clone);
            library.GetAllBlueprints().Add(clone);
            Registered.Add(clone);
            return clone;
        }

        private static void Enter(BlueprintSpellList list, BlueprintAbility spell)
        {
            SpellLevelList level = list.SpellsByLevel.Single(value => value != null && value.SpellLevel == 3);
            level.Spells.Add(spell);
            typeof(SpellLevelList).GetField("m_SpellsFiltered", Any).SetValue(level, null);
            var component = ScriptableObject.CreateInstance<SpellListComponent>();
            component.name = "$KmgLoaderCompat_ForeignList";
            component.SpellList = list;
            component.SpellLevel = 3;
            spell.ComponentsArray = spell.ComponentsArray.Concat(new BlueprintComponent[] { component }).ToArray();
        }

        /// <summary>
        /// Each stand-in as the final library holds it, read independently of the product: the lists that hold it or
        /// expose it as a variant, which of those belong to a selectable class's book, and its parent link.
        /// </summary>
        public static JArray Describe()
        {
            var rows = new JArray();
            if (library == null) return rows;
            BlueprintSpellList[] lists = library.BlueprintsByAssetId.Values.OfType<BlueprintSpellList>().ToArray();
            var classBooks = new HashSet<BlueprintSpellList>(ClassBookLists());

            foreach (BlueprintAbility ability in Registered)
            {
                Func<BlueprintSpellList, bool> offers = list => list.SpellsByLevel != null && list.SpellsByLevel.Any(level => level != null && level.Spells != null &&
                    level.Spells.Any(entry => entry != null && (ReferenceEquals(entry, ability) || (entry.Variants != null && entry.Variants.Contains(ability)))));
                BlueprintSpellList[] offering = lists.Where(offers).ToArray();
                BlueprintAbility parent = ability.Parent;
                rows.Add(new JObject
                {
                    ["guid"] = ability.AssetGuid, ["name"] = ability.name, ["displayName"] = ability.Name, ["type"] = ability.Type.ToString(),
                    ["note"] = Notes.TryGetValue(ability.AssetGuid, out string note) ? note : null,
                    ["spellListComponents"] = ability.ComponentsArray.OfType<SpellListComponent>().Count(),
                    ["parent"] = parent == null ? null : parent.name,
                    ["parentExposesIt"] = parent != null && parent.Variants != null && parent.Variants.Contains(ability),
                    ["spellListsHoldingItsParent"] = parent == null ? 0 : lists.Count(list => list.SpellsByLevel != null &&
                        list.SpellsByLevel.Any(level => level != null && level.Spells != null && level.Spells.Contains(parent))),
                    ["spellListsOfferingIt"] = new JArray(offering.Select(list => (object)list.name).ToArray()),
                    ["offeredByAClassBook"] = offering.Any(list => classBooks.Contains(list)),
                    ["offeredByAFeatureTaughtList"] = offering.Any(list => FeatureTaughtLists.Contains(list)),
                    ["grantedDirectlyByFeature"] = GrantingFeatures.TryGetValue(ability, out string granting) ? granting : null,
                    ["identifiedEncounterAbility"] = (ability.AssetGuid == StorySpellGuid && ability.name == "KWR_VandianaMagicCircleSpell") ||
                        (ability.AssetGuid == StoryPreparedGuid && ability.name == "KWR_A4Prepared_MagicCircleAgainstGood")
                });
            }

            return rows;
        }
    }
}
