using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Loot;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Parts;
using KingmakerGunslinger.Acquisition;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using Newtonsoft.Json;
using UnityEngine;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// Every way a character can newly get or cast the spell, behind one gate that is decided once at startup. Closing it
    /// never touches a registered identity, the stock definition or a field that is already out.
    /// </summary>
    internal static class BlackTentaclesAccess
    {
        internal const string WizardListId = "ba0401fdeb4062f40a7aa95b6f07fe89";
        private const string MagusClassId = "45a4607686d96a1498891b3286121780";
        private const string DimensionDoorId = "5bdc37e4acfa209408334326076a43bc";
        // The established finite batch of this project's scrolls.
        internal const int Stock = 5;

        private static readonly FieldInfo FilteredCache = typeof(SpellLevelList).GetField("m_SpellsFiltered", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ParameterCache = typeof(BlueprintParametrizedFeature).GetField("m_CachedItems", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo SharedInventory = typeof(UnitPartVendor).GetField("m_SharedInventory", BindingFlags.Instance | BindingFlags.NonPublic);

        // Call of the Wild 1.14.4c-2.1: primary book and list of each class whose tabletop list has the spell. Its Summoner
        // learns Haste at 3 and Dimension Door at 4, the unchained progression, so the spell is level 4 there too.
        // Arcanist, Unlettered Arcanist and the archetypes that share one of these lists inherit it.
        private static readonly string[][] Optional = {
            new[] { "Bloodrager", "e3a80ac9beb441af8a7285eaf99a3a8b", "e93c0b4113f2498f8f206b3fe02f7964" },
            new[] { "Psychic", "9d9689e5253b4dad88b32ce2cf7c8f44", "d8eda7e863824c42b3329279cac4d92a" },
            new[] { "Spiritualist", "249100aac10349e3b9a8196ae313990f", "71d7e14b9f674272b40ed2d9093f34d5" },
            new[] { "Summoner", "20f4a4b890204302ae9895fdc45bb20c", "972048af37924e59b174653974b255a5" },
            new[] { "Witch", "be5817bb59c14526a99877f8a7f15d31", "422490cf62744e16a3e131efd94cf290" }
        };

        private static readonly List<Action> Undo = new List<Action>();

        /// <summary>Whether the spell can be newly learned and cast in this session.</summary>
        internal static bool Open { get; private set; }
        internal static string State { get; private set; } = "pending";
        /// <summary>What a character who already knows the spell is told when it can't be cast.</summary>
        internal static string ClosedReason
        {
            get
            {
                if (State == "stood aside") return "Another mod adds its own Black Tentacles, so this version can't be cast.";
                if (State == "off") return "Black Tentacles is off. You can turn it on in the mod's settings and restart the game.";
                return "Black Tentacles could not be set up in this session. The mod's log says why.";
            }
        }

        internal static void Publish(ModContext context, LibraryScriptableObject library, BlackTentaclesBlueprintSet set)
        {
            Open = false;
            try
            {
                if (FilteredCache == null || ParameterCache == null || SharedInventory == null)
                    throw new MissingMemberException("The native spell-list or vendor contract changed.");
                // Purchase memory hangs on this row, so it exists in every setting.
                DefineStock(library, set.Scroll);
                if (!context.FeatureModules.ActiveBlackTentacles)
                {
                    State = "off";
                    context.Logger.Info("black-tentacles", "access.off", "The spell is off in this session; fields already cast continue.");
                    return;
                }
                string routes;
                BlueprintAbility[] foreign = Equivalents(library, set.Spell, out routes);
                if (foreign.Length != 0)
                {
                    State = "stood aside";
                    context.Logger.Failure("black-tentacles", "access.equivalent",
                        "Another mod already offers Black Tentacles to player characters. This mod's version is not offered in this session: " + routes, null);
                    return;
                }
                if (routes.Length != 0)
                    context.Logger.Info("black-tentacles", "access.same-name", "Abilities with the same name have no route to a player character and change nothing: " + routes);
                int lists = PublishLists(context, library, set.Spell);
                Open = true;
                State = "available";
                context.Logger.Info("black-tentacles", "access.open", "lists=" + lists + ";scroll=" + set.Scroll.AssetGuid + ";stock=" + Stock);
            }
            catch (Exception exception)
            {
                Withdraw();
                State = "failed";
                context.Logger.Failure("black-tentacles", "access.failed",
                    "Black Tentacles could not be offered; its own list entries were removed and everything else continues.", exception);
            }
        }

        private static void Withdraw()
        {
            Open = false;
            for (int i = Undo.Count - 1; i >= 0; i--) Undo[i]();
            Undo.Clear();
        }

        // ---- Spell lists ---------------------------------------------------------------------------------------------

        private static int PublishLists(ModContext context, LibraryScriptableObject library, BlueprintAbility spell)
        {
            var published = new List<BlueprintSpellList>();
            var wizard = BlueprintLibraryLookup.RequireExact<BlueprintSpellList>(library, WizardListId, "Sorcerer/Wizard list");
            var magus = BlueprintLibraryLookup.RequireExact<BlueprintCharacterClass>(library, MagusClassId, "Magus class");
            if (magus.Spellbook == null || magus.Spellbook.SpellList == null) throw new InvalidOperationException("The Magus has no spell list.");
            published.Add(wizard);
            published.Add(magus.Spellbook.SpellList);
            // A school list is a separate, already filled copy of the Wizard list. Its own filter decides.
            foreach (BlueprintSpellList list in library.BlueprintsByAssetId.Values.OfType<BlueprintSpellList>())
            {
                if (!ReferenceEquals(list.FilteredList, wizard)) continue;
                bool match = list.FilterSchool == SpellSchool.Conjuration || list.FilterSchool2 == SpellSchool.Conjuration;
                if (list.ExcludeFilterSchool ? !match : match) published.Add(list);
            }
            foreach (string[] entry in Optional)
            {
                BlueprintScriptableObject found;
                if (!library.BlueprintsByAssetId.TryGetValue(entry[1], out found)) continue;
                var book = found as BlueprintSpellbook;
                if (book == null || book.CharacterClass == null || !ReferenceEquals(book.CharacterClass.Spellbook, book) || book.SpellList == null || book.SpellList.AssetGuid != entry[2])
                {
                    context.Logger.Failure("black-tentacles", "access.optional-list",
                        "The " + entry[0] + " spell list of another mod is not the one this version knows; it was left alone.", null);
                    continue;
                }
                published.Add(book.SpellList);
                context.Logger.Info("black-tentacles", "access.optional-list", "class=" + entry[0] + ";list=" + entry[2] + ";level=" + BlackTentaclesRules.SpellLevel);
            }
            foreach (BlueprintSpellList list in published.Distinct()) Add(list, spell);
            // Features that let a character pick an extra spell keep their own copy of the choices.
            foreach (BlueprintParametrizedFeature feature in library.BlueprintsByAssetId.Values.OfType<BlueprintParametrizedFeature>())
                if (feature.ParameterType == FeatureParameterType.LearnSpell && published.Contains(feature.SpellList) && !feature.DisallowSpellsInSpellList &&
                    (!feature.SpecificSpellLevel || feature.SpellLevel == BlackTentaclesRules.SpellLevel)) AddChoice(feature, spell);
            return published.Distinct().Count();
        }

        private static void Add(BlueprintSpellList list, BlueprintAbility spell)
        {
            SpellLevelList level = (list.SpellsByLevel ?? Array.Empty<SpellLevelList>()).SingleOrDefault(value => value != null && value.SpellLevel == BlackTentaclesRules.SpellLevel);
            if (level == null || level.Spells == null) throw new InvalidOperationException("No fourth spell level on list " + list.AssetGuid);
            if (level.Spells.Contains(spell)) return;
            level.Spells = new List<BlueprintAbility>(level.Spells) { spell };
            FilteredCache.SetValue(level, null);
            var component = ScriptableObject.CreateInstance<SpellListComponent>();
            component.name = "$KMG_BlackTentacles_List_" + list.AssetGuid;
            component.SpellList = list;
            component.SpellLevel = BlackTentaclesRules.SpellLevel;
            spell.ComponentsArray = spell.ComponentsArray.Concat(new BlueprintComponent[] { component }).ToArray();
            Undo.Add(() =>
            {
                // Only this one entry goes; whatever others have added since stays.
                var rest = new List<BlueprintAbility>(level.Spells);
                rest.Remove(spell);
                level.Spells = rest;
                FilteredCache.SetValue(level, null);
                spell.ComponentsArray = spell.ComponentsArray.Where(value => !ReferenceEquals(value, component)).ToArray();
            });
        }

        private static void AddChoice(BlueprintParametrizedFeature feature, BlueprintAbility spell)
        {
            BlueprintScriptableObject[] choices = feature.BlueprintParameterVariants;
            if (choices == null || choices.Length == 0 || choices.Contains(spell)) return;
            feature.BlueprintParameterVariants = choices.Concat(new BlueprintScriptableObject[] { spell }).ToArray();
            ParameterCache.SetValue(feature, null);
            Undo.Add(() =>
            {
                feature.BlueprintParameterVariants = feature.BlueprintParameterVariants.Where(value => !ReferenceEquals(value, spell)).ToArray();
                ParameterCache.SetValue(feature, null);
            });
        }

        // ---- Another mod's version -------------------------------------------------------------------------------------

        private static bool Named(BlueprintAbility ability)
        {
            string text = ((ability.name ?? string.Empty) + " " + (ability.Name ?? string.Empty)).ToLowerInvariant().Replace(" ", string.Empty).Replace("_", string.Empty);
            return text.Contains("blacktentacles");
        }

        /// <summary>
        /// Other abilities with this name that a player character can really get. The name only finds candidates. What counts
        /// is a route: a class or archetype spell list, or a feature from a class progression or a selection that gives it.
        /// </summary>
        private static BlueprintAbility[] Equivalents(LibraryScriptableObject library, BlueprintAbility own, out string routes)
        {
            routes = string.Empty;
            BlueprintAbility[] named = library.BlueprintsByAssetId.Values.OfType<BlueprintAbility>().Where(ability => !ReferenceEquals(ability, own) &&
                !(ability.name ?? string.Empty).StartsWith("KMG_Spells_BlackTentacles", StringComparison.Ordinal) && Named(ability)).ToArray();
            if (named.Length == 0) return named;
            var notes = new List<string>();
            var offered = new List<BlueprintAbility>();
            BlueprintCharacterClass[] classes = library.BlueprintsByAssetId.Values.OfType<BlueprintCharacterClass>().ToArray();
            var lists = new HashSet<BlueprintSpellList>(classes.Select(value => value.Spellbook)
                .Concat(classes.SelectMany(value => value.Archetypes ?? Array.Empty<BlueprintArchetype>()).Where(value => value != null).Select(value => value.ReplaceSpellbook))
                .Where(book => book != null && book.SpellList != null).Select(book => book.SpellList));
            var reachable = new HashSet<BlueprintFeatureBase>(library.BlueprintsByAssetId.Values.OfType<BlueprintProgression>()
                .SelectMany(value => value.LevelEntries ?? Array.Empty<LevelEntry>()).Where(entry => entry != null && entry.Features != null).SelectMany(entry => entry.Features)
                .Concat(library.BlueprintsByAssetId.Values.OfType<BlueprintFeatureSelection>().SelectMany(value => (value.AllFeatures ?? Array.Empty<BlueprintFeature>()).Cast<BlueprintFeatureBase>())));
            foreach (BlueprintAbility ability in named)
            {
                // A variant is offered through its parent.
                var forms = new HashSet<BlueprintScriptableObject> { ability };
                if (ability.Parent != null) forms.Add(ability.Parent);
                string route = null;
                BlueprintSpellList list = lists.FirstOrDefault(value => value.SpellsByLevel != null && value.SpellsByLevel.Any(level => level != null && level.Spells != null && level.Spells.Any(forms.Contains)));
                if (list != null) route = "list " + list.AssetGuid;
                else
                {
                    BlueprintFeatureBase giver = reachable.FirstOrDefault(value => value != null && value.ComponentsArray != null && value.ComponentsArray.Any(component => Names(component, forms)));
                    if (giver != null) route = "feature " + giver.AssetGuid;
                }
                notes.Add(ability.AssetGuid + " " + ability.name + (route == null ? " (no route)" : " (" + route + ")"));
                if (route != null) offered.Add(ability);
            }
            routes = string.Join(", ", notes.ToArray());
            return offered.ToArray();
        }

        /// <summary>Whether a component's own fields name one of these blueprints, whatever kind of grant it is.</summary>
        private static bool Names(BlueprintComponent component, HashSet<BlueprintScriptableObject> wanted)
        {
            if (component == null) return false;
            foreach (FieldInfo field in component.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                object value = field.GetValue(component);
                var one = value as BlueprintScriptableObject;
                if (one != null && wanted.Contains(one)) return true;
                var many = value as System.Collections.IEnumerable;
                if (many == null || value is string) continue;
                foreach (object item in many)
                {
                    one = item as BlueprintScriptableObject;
                    if (one != null && wanted.Contains(one)) return true;
                }
            }
            return false;
        }

        // ---- Scroll --------------------------------------------------------------------------------------------------

        /// <summary>One arcane scroll at caster level 7, modelled on the game's own fourth-level Dimension Door scroll.</summary>
        internal static BlueprintItemEquipmentUsable CreateScroll(LibraryScriptableObject library, BlueprintAbility spell, Sprite icon)
        {
            BlueprintItemEquipmentUsable donor = library.BlueprintsByAssetId.Values.OfType<BlueprintItemEquipmentUsable>()
                .Where(value => value.Type == UsableItemType.Scroll && value.Ability != null && value.Ability.AssetGuid == DimensionDoorId && value.SpellLevel == 4 &&
                    value.CasterLevel == 7 && value.Cost == 700 && value.ComponentsArray.Length == 1 && value.ComponentsArray[0] is CopyScroll)
                .OrderBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            if (donor == null) throw new InvalidOperationException("The native fourth-level arcane scroll contract changed.");
            BlueprintItemEquipmentUsable scroll = BlueprintCloneService.Clone(donor, "KMG_Spells_BlackTentacles_Scroll");
            scroll.Ability = spell;
            scroll.SpellLevel = BlackTentaclesRules.SpellLevel;
            scroll.CasterLevel = 7;
            scroll.Charges = 1;
            scroll.SpendCharges = true;
            scroll.RestoreChargesOnRest = false;
            // The donor's copying component is replaced, never shared: it would teach the donor's spell.
            var copy = ScriptableObject.CreateInstance<CopyScroll>();
            copy.name = "$KMG_BlackTentacles_CopyScroll";
            copy.CustomSpell = null;
            scroll.ComponentsArray = new BlueprintComponent[] { copy };
            const string key = BlackTentaclesBlueprints.Prefix + "Scroll";
            BlueprintItemAccess access = BlueprintItemAccess.Resolve();
            access.Configure(scroll, LocalizationService.Create(key + ".Name", "Scroll of Black Tentacles"), LocalizationService.Create(key + ".Description", spell.Description),
                LocalizationService.Create(key + ".Flavor", string.Empty), donor.Cost, AuthoredItemWeight.Stored(donor));
            access.SetIcon(scroll, icon);
            return scroll;
        }

        private static BlueprintSharedVendorTable Supplier(LibraryScriptableObject library)
        {
            return TeleportationScrollVendorPublication.DecideSupplier(library).Arcane;
        }

        private static void DefineStock(LibraryScriptableObject library, BlueprintItemEquipmentUsable scroll)
        {
            BlueprintSharedVendorTable table = Supplier(library);
            if (table == null) throw new InvalidOperationException("The arcane scroll supplier was not found.");
            BlueprintComponent[] rows = table.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            if (rows.OfType<LootItemsPackFixed>().Any(row => ReferenceEquals(CapitalVendorBlueprints.ReadItem(row), scroll))) return;
            BlueprintComponent own = CapitalVendorBlueprints.CreateFixedEntry(scroll, Stock);
            own.name = "$KMG_BlackTentacles_ScrollStock";
            table.ComponentsArray = rows.Concat(new[] { own }).ToArray();
        }

        /// <summary>A supplier whose goods were laid out before this spell existed gets the batch once. The save remembers it.</summary>
        internal static void SupplySavedMarket(UnitEntityData vendor)
        {
            Player player = Game.Instance == null ? null : Game.Instance.Player;
            UnitDescriptor owner = player == null || player.MainCharacter.Value == null ? null : player.MainCharacter.Value.Descriptor;
            UnitPartVendor part = vendor == null ? null : vendor.Descriptor.Get<UnitPartVendor>();
            if (!Open || owner == null || part == null) return;
            var table = SharedInventory.GetValue(part) as BlueprintSharedVendorTable;
            if (table == null || !ReferenceEquals(table, Supplier(BlueprintBootstrap.Library))) return;
            UnitPartBlackTentaclesScrollGrants grants = owner.Ensure<UnitPartBlackTentaclesScrollGrants>();
            if (grants.Has(table.AssetGuid)) return;
            ItemsCollection goods = player.SharedVendorTables.GetTable(table);
            if (goods == null) return;
            BlueprintItemEquipmentUsable scroll = BlackTentaclesRuntime.Blueprints.Scroll;
            // Never tops up a batch that is already there, and never refills one that was bought out.
            if (!goods.Any(item => ReferenceEquals(item.Blueprint, scroll))) goods.Add(scroll, Stock);
            grants.Mark(table.AssetGuid);
        }
    }

    public sealed class UnitPartBlackTentaclesScrollGrants : UnitPart
    {
        [JsonProperty] private readonly List<string> _tables = new List<string>();
        internal bool Has(string table) { return _tables.Contains(table); }
        internal void Mark(string table) { if (!Has(table)) _tables.Add(table); }
    }

    [HarmonyPatch(typeof(VendorLogic), "BeginTrading", new[] { typeof(UnitEntityData) })]
    internal static class BlackTentaclesSavedMarketPatch
    {
        private static void Postfix(UnitEntityData __0)
        {
            if (BlackTentaclesRuntime.Blueprints == null) return;
            try { BlackTentaclesAccess.SupplySavedMarket(__0); }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context)) context.Logger.Failure("black-tentacles", "scroll-stock.failed",
                    "The supplier's goods were left as they are; no Black Tentacles scrolls were added.", exception);
            }
        }
    }
}
