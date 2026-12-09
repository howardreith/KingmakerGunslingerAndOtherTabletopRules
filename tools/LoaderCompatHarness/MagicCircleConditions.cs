using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Localization;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Test-only stand-ins for another mod's abilities that are named like Magic Circle, registered when the game's
    /// blueprint library loads (before the product's first-update reconciliation reads the final library).
    /// <list type="bullet">
    /// <item>foreignStoryCircleAbilities: the two abilities a player's session log named when the product switched its
    /// own Magic Circle off (duplicate.final-live): KWR_VandianaMagicCircleSpell and
    /// KWR_A4Prepared_MagicCircleAgainstGood, with those identities, ability type Spell and the display name "Magic
    /// Circle against Good". That mod's developer describes both as a boss character's own abilities, entered on no
    /// spell list and learnable by no player character. The stand-ins are entered on no spell list either. Each is a
    /// plain copy of the native Protection from Evil spell, so unlike the originals it also keeps that spell's
    /// spell-list components: the stricter case of a cloned spell that inherits list metadata without being listed.</item>
    /// <item>foreignClassListCircleSpell: a competing spell, "Magic Circle against Evil", entered at level 3 of the
    /// native Wizard spell list with its spell-list component, as a mod that publishes its own Magic Circle would.</item>
    /// </list>
    /// They are not the other mod's code and are not claimed to reproduce anything else it does.
    /// </summary>
    internal static class MagicCircleConditions
    {
        public const string ForeignStoryCircleAbilities = "foreignStoryCircleAbilities";
        public const string ForeignClassListCircleSpell = "foreignClassListCircleSpell";
        public static readonly string[] Known = { ForeignStoryCircleAbilities, ForeignClassListCircleSpell };

        public const string StorySpellGuid = "bb1260811998ec02b9d6003258c34896";
        public const string StoryPreparedGuid = "7946d5acca7ba466a2492a131a8bd96c";
        public const string ClassListSpellGuid = "5d1c0f3a9b7e4c26a84f1e6d2b90c7a3";
        private const string NativeProtectionFromEvil = "eee384c813b6d74498d1b9cc720d61f4";
        private const string NativeWizardList = "ba0401fdeb4062f40a7aa95b6f07fe89";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool story, classList, registered;

        /// <summary>What was registered, as the library held it right after registration.</summary>
        public static readonly JArray Registered = new JArray();

        public static void Apply(HarmonyInstance harmony, IDictionary<string, string> conditions, JObject applied)
        {
            story = Enabled(conditions, ForeignStoryCircleAbilities);
            classList = Enabled(conditions, ForeignClassListCircleSpell);
            if (!story && !classList) return;
            MethodInfo load = typeof(LibraryScriptableObject).GetMethod("LoadDictionary", Any);
            if (load == null) throw new MissingMethodException(typeof(LibraryScriptableObject).FullName, "LoadDictionary");
            harmony.Patch(load, null, new HarmonyMethod(typeof(MagicCircleConditions).GetMethod(nameof(RegisterPostfix), Any)));
            if (story) applied[ForeignStoryCircleAbilities] = "two abilities named like Magic Circle, on no spell list, registered at library load";
            if (classList) applied[ForeignClassListCircleSpell] = "a spell named Magic Circle against Evil entered at level 3 of the native Wizard list at library load";
        }

        private static bool Enabled(IDictionary<string, string> conditions, string name)
        {
            return conditions.TryGetValue(name, out string value) && !string.IsNullOrWhiteSpace(value) &&
                !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
        }

        private static void RegisterPostfix(LibraryScriptableObject __instance)
        {
            if (registered || __instance == null || __instance.BlueprintsByAssetId == null) return;
            if (!__instance.BlueprintsByAssetId.TryGetValue(NativeProtectionFromEvil, out BlueprintScriptableObject found) || !(found is BlueprintAbility donor)) return;
            registered = true;
            if (story)
            {
                Add(__instance, donor, StorySpellGuid, "KWR_VandianaMagicCircleSpell", "Magic Circle against Good", null);
                Add(__instance, donor, StoryPreparedGuid, "KWR_A4Prepared_MagicCircleAgainstGood", "Magic Circle against Good", null);
            }

            if (classList)
            {
                var wizard = (BlueprintSpellList)__instance.BlueprintsByAssetId[NativeWizardList];
                Add(__instance, donor, ClassListSpellGuid, "KmgLoaderCompat_ForeignMagicCircleAgainstEvil", "Magic Circle against Evil", wizard);
            }
        }

        private static void Add(LibraryScriptableObject library, BlueprintAbility donor, string guid, string name, string displayName, BlueprintSpellList list)
        {
            if (library.BlueprintsByAssetId.ContainsKey(guid))
            {
                Registered.Add(new JObject { ["guid"] = guid, ["name"] = name, ["registered"] = false, ["reason"] = "the identity is already in the library" });
                return;
            }

            BlueprintAbility clone = UnityEngine.Object.Instantiate(donor);
            clone.name = name;
            typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(clone, guid);
            string key = "KmgLoaderCompatHarness.MagicCircle." + guid;
            LocalizationManager.CurrentPack.Strings[key] = displayName;
            LocalizationManager.CurrentPackFast.Strings[key] = displayName;
            typeof(BlueprintUnitFact).GetField("m_DisplayName", Any).SetValue(clone, PresentationProbes.Keyed(key));
            clone.Parent = null;
            if (list != null)
            {
                SpellLevelList level = list.SpellsByLevel.Single(value => value != null && value.SpellLevel == 3);
                level.Spells.Add(clone);
                typeof(SpellLevelList).GetField("m_SpellsFiltered", Any).SetValue(level, null);
                var component = ScriptableObject.CreateInstance<SpellListComponent>();
                component.name = "$KmgLoaderCompat_ForeignList";
                component.SpellList = list;
                component.SpellLevel = 3;
                clone.ComponentsArray = clone.ComponentsArray.Concat(new BlueprintComponent[] { component }).ToArray();
            }

            library.BlueprintsByAssetId.Add(guid, clone);
            library.GetAllBlueprints().Add(clone);
            Registered.Add(new JObject
            {
                ["guid"] = guid, ["name"] = clone.name, ["displayName"] = clone.Name, ["type"] = clone.Type.ToString(), ["registered"] = true,
                ["inheritedSpellListComponents"] = clone.ComponentsArray.OfType<SpellListComponent>().Count(entry => !ReferenceEquals(entry.SpellList, list)),
                ["enteredOnList"] = list == null ? null : list.name,
                ["spellListsHoldingIt"] = library.BlueprintsByAssetId.Values.OfType<BlueprintSpellList>()
                    .Count(any => any.SpellsByLevel != null && any.SpellsByLevel.Any(l => l != null && l.Spells != null && l.Spells.Contains(clone)))
            });
        }
    }
}
