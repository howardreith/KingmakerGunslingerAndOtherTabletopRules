using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Summoning
{
    // The native converted popup contains simple rows, not nested groups.
    // Project only proven native Druid quantities. Each child is made by the
    // same two native calls as the installed variant factory: the native
    // (BlueprintAbility,Spellbook) constructor and the unchanged native
    // ConvertedFrom setter on the retained quantity conversion, which owns
    // child -> native quantity -> actual preparation links and inherits
    // Fact/metamagic. This adapter never assigns invocation-context fields.
    [HarmonyPatch(typeof(MechanicActionBarSlotMemorizedSpell), "GetConvertedAbilityData")]
    internal static class DruidSummonConversionVariantPatch
    {
        private static string[] ParentsOf(SummonConversionRoute route)
        {
            return route.Family == SummonFamily.NaturesAlly ? ExpandedSummoningPublisher.CanonicalParentGuids.Skip(9).ToArray() :
                ExpandedSummoningPublisher.CanonicalParentGuids.Take(9).ToArray();
        }
        internal static string Outcome = "not-used";
        private static readonly ConditionalWeakTable<AbilityData, Receipt> Receipts = new ConditionalWeakTable<AbilityData, Receipt>();
        internal sealed class Receipt
        {
            internal MechanicActionBarSlotMemorizedSpell Mechanism;
            internal AbilityData Source, Conversion;
            internal Spellbook Book;
            internal SpellSlot Slot;
            internal BlueprintFeature Grant;
            internal BlueprintAbility Parent, NativeConversionBlueprint;
            internal BlueprintAbility[] NativeVariantArray, Variants, OwnedVariants, ProjectionVariants;
            internal AbilityData[] Children, ProjectedRows;
            internal ElementalInvocationContextSnapshot SourceContext, ConversionContext;
            internal ElementalInvocationContextSnapshot[] ChildContexts;
            internal SummonConversionRoute Route;
            // Zero for a native conversion row; otherwise the tier of a Call of
            // the Wild metamagic conversion row (its own quantity spell's level).
            internal int AdditionalTier;
            internal bool Additional { get { return AdditionalTier > 0; } }
            internal bool Current { get { return ExpandedSummoningVisualVariantPatch.IsModuleActive && BlueprintBootstrap.IsInitialized &&
                ReferenceEquals(Mechanism.SpellSlot, Slot) && ReferenceEquals(Slot.Spell, Source) && ReferenceEquals(Source.Spellbook, Book) &&
                ReferenceEquals(Conversion.ConvertedFrom, Source) && ReferenceEquals(Conversion.Blueprint, NativeConversionBlueprint) &&
                SourceContext.Current && ConversionContext.Current && ChildContexts.All(value => value.Current) &&
                Source.Caster.Progression.Features.Enumerable.Any(value => ReferenceEquals(value?.Blueprint, Grant)) && ExactNativeFeature(Grant, Book.Blueprint.CharacterClass) &&
                (Additional ? Conversion.MetamagicData != null && Conversion.MetamagicData.MetamagicMask != 0 &&
                    AdditionalConversionLevel(Route, Book, NativeConversionBlueprint, Book.GetSpellLevel(Source)) == AdditionalTier :
                    Book.GetSpontaneousConversionSpells(Source).Count(value => ReferenceEquals(value, NativeConversionBlueprint)) == 1) &&
                ReferenceEquals(Parent.Variants, NativeVariantArray) && NativeVariantArray != null && NativeVariantArray.SequenceEqual(Variants) &&
                OwnedVariants.All(value => ReferenceEquals(value.Parent, Parent) && Variants.Count(variant => ReferenceEquals(variant, value)) == 1) &&
                Book.Owner.Spellbooks.Any(value => ReferenceEquals(value, Book)) && Children.All(value => ReferenceEquals(value.ConvertedFrom, Conversion) &&
                    ReferenceEquals(value.Spellbook, Book) && ReferenceEquals(value.Fact, Conversion.Fact) &&
                    ReferenceEquals(value.MetamagicData, Conversion.MetamagicData) && ProjectionVariants.Any(variant => ReferenceEquals(value.Blueprint, variant))); } }
        }
        private static bool SpiderOverlayAdmits(BlueprintAbility row, SummonFamily family, int tier, SummonMultiplicity quantity)
        {
            SpiderPlacement placement = SpiderSummonerIntegration.PlacementOf(row);
            return placement != null && placement.Family == family && placement.Tier == tier && placement.Quantity == quantity;
        }

        /// <summary>The level of an additional (Call of the Wild metamagic)
        /// conversion row: its quantity spell's own tier, below the source's
        /// level, at which this book's conversion list holds it exactly once.
        /// Zero when the row is not such a conversion.</summary>
        internal static int AdditionalConversionLevel(SummonConversionRoute route, Spellbook book, BlueprintAbility blueprint, int sourceLevel)
        {
            int tier; SummonMultiplicity quantity;
            if (route == null || book == null || blueprint == null ||
                !DruidSummonConversionPolicy.TryResolve(route, blueprint.AssetGuid, out tier, out quantity)) return 0;
            return DruidSummonConversionPolicy.IsAdditionalConversionLevel(tier, sourceLevel,
                book.GetSpontaneousConversionSpells(tier).Count(value => ReferenceEquals(value, blueprint))) ? tier : 0;
        }

        internal static Receipt For(AbilityData child)
        { Receipt receipt; return child != null && Receipts.TryGetValue(child, out receipt) && receipt.Current ? receipt : null; }

        // The record alone, unchecked; For is the checked form used at a cast.
        internal static Receipt RecordOf(AbilityData child)
        { Receipt receipt; return child != null && Receipts.TryGetValue(child, out receipt) ? receipt : null; }

        private static bool Prepare() { return ExactFactory(); }
        internal static bool ExactFactory()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var prepared = typeof(MechanicActionBarSlotMemorizedSpell).GetMethod("GetConvertedAbilityData", flags);
            var membership = typeof(AbilityData).GetMethod("HasVariant", flags);
            var conversion = typeof(AbilityData).GetProperty("ConvertedFrom", flags)?.GetSetMethod();
            var constructor = typeof(AbilityData).GetConstructor(new[] { typeof(BlueprintAbility), typeof(Spellbook) });
            return prepared != null && membership != null && conversion != null && constructor != null &&
                prepared.Module.ModuleVersionId.ToString() == ElementalSourceChooserRuntime.GameMvid &&
                prepared.MetadataToken == 0x06002fbc && prepared.GetMethodBody().GetILAsByteArray().Length == 287 &&
                membership.MetadataToken == 0x06002b62 && membership.GetMethodBody().GetILAsByteArray().Length == 18 &&
                conversion.MetadataToken == 0x06002b27 && conversion.GetMethodBody().GetILAsByteArray().Length == 171 &&
                constructor.MetadataToken == 0x06002b3a;
        }

        internal static bool ExactNativeFeature(BlueprintFeature feature, BlueprintCharacterClass druid)
        {
            var route = feature == null ? null : DruidSummonConversionPolicy.RouteForFeature(feature.AssetGuid);
            if (route == null || druid == null || druid.AssetGuid != route.ClassGuid) return false;
            var components = (feature.ComponentsArray ?? new BlueprintComponent[0]).OfType<SpontaneousSpellConversion>().ToArray();
            return components.Length == 3 && components.All(value => ReferenceEquals(value.CharacterClass, druid)) &&
                DruidSummonConversionPolicy.MatchesArrays(route, components.Select(value => value.SpellsByLevel?.Select(spell => spell?.AssetGuid))) &&
                ReferenceEquals(feature, BlueprintLibraryLookup.RequireExact<BlueprintFeature>(BlueprintBootstrap.Library, feature.AssetGuid, "native conversion feature")) &&
                components.SelectMany(value => value.SpellsByLevel).All(value => value == null || ReferenceEquals(value,
                    BlueprintLibraryLookup.RequireExact<BlueprintAbility>(BlueprintBootstrap.Library, value.AssetGuid, "native Druid quantity conversion")));
        }

        private sealed class FactoryProjection
        {
            internal AbilityData Conversion;
            internal BlueprintAbility[] Variants;
            // Checked several times for every child, so it leaves out the walks
            // over the parent's and the native feature's arrays. The full
            // check follows the last child, before any child is used.
            internal Func<bool> Current;
            internal readonly List<AbilityData> Children = new List<AbilityData>();
            internal readonly List<AbilityData> ValidatedChildren = new List<AbilityData>();
        }
        private static readonly ConditionalWeakTable<AbilityData, FactoryProjection> FactoryChildren = new ConditionalWeakTable<AbilityData, FactoryProjection>();
        private static void NativeFactoryChild(AbilityData child, FactoryProjection projection)
        {
            if (child == null || !projection.Current() ||
                child.ConvertedFrom != null || !ReferenceEquals(child.Spellbook, projection.Conversion.Spellbook) ||
                !ReferenceEquals(child.Caster, projection.Conversion.Caster) ||
                !projection.Variants.Any(value => ReferenceEquals(value, child.Blueprint)) ||
                projection.Children.Any(value => ReferenceEquals(value.Blueprint, child.Blueprint)))
                throw new InvalidOperationException("Exact native Druid variant construction changed.");
            // Register the native constructor result before the unchanged
            // native ConvertedFrom setter. No adapter assigns its context.
            FactoryChildren.Add(child, projection); projection.Children.Add(child);
        }
        internal static bool HasProjectedVariant(AbilityData source, AbilityData child)
        {
            if (source == null || child == null || !ReferenceEquals(child.ConvertedFrom, source)) return false;
            FactoryProjection projection;
            if (FactoryChildren.TryGetValue(child, out projection))
            {
                bool exact = ReferenceEquals(source, projection.Conversion) && projection.Current() &&
                    ReferenceEquals(child.Spellbook, source.Spellbook) && ReferenceEquals(child.Caster, source.Caster) &&
                    projection.Children.Any(value => ReferenceEquals(value, child)) &&
                    projection.Variants.Any(value => ReferenceEquals(value, child.Blueprint));
                if (exact && !projection.ValidatedChildren.Any(value => ReferenceEquals(value, child))) projection.ValidatedChildren.Add(child);
                return exact;
            }
            var receipt = For(child);
            return receipt != null && ReferenceEquals(receipt.Conversion, source);
        }
        private static List<AbilityData> NativeChildren(AbilityData conversion, BlueprintAbility[] variants, Func<bool> current, Func<bool> perChild)
        {
            var projection = new FactoryProjection { Conversion = conversion, Variants = variants, Current = perChild };
            try
            {
                // Installed 06002FE4 IL00FB-0112 makes each variant child with
                // newobj (BlueprintAbility,Spellbook) 06002B3A on the conversion's
                // book, then calls ConvertedFrom 06002B27 with this retained
                // quantity object. Call of the Wild's prefix replaces that
                // factory body (native38: no read, no child), so the adapter
                // makes the same two native calls instead of entering it.
                foreach (var variant in variants)
                {
                    var child = new AbilityData(variant, conversion.Spellbook);
                    NativeFactoryChild(child, projection);
                    child.ConvertedFrom = conversion;
                }
                if (!current() || projection.Children.Count != variants.Length ||
                    projection.Children.Any(child => !projection.ValidatedChildren.Any(value => ReferenceEquals(value, child))))
                    throw new InvalidOperationException("Native Druid quantity projection did not remain exact; created=" + projection.Children.Count +
                        ";validated=" + projection.ValidatedChildren.Count + ";expected=" + variants.Length + ".");
                return projection.Children.ToList();
            }
            finally
            {
                foreach (var child in projection.Children) FactoryChildren.Remove(child);
            }
        }

        private static object[] References(AbilityData data)
        { return new object[] { data.Blueprint, data.Blueprint.Parent, data.Caster, data.Spellbook, data.Fact, data.ConvertedFrom, data.MetamagicData,
            data.ParamSpellSlot, data.ParamSpellbook, data.SourceItem, data.Blueprint.ComponentsArray }; }
        private static long[] Values(AbilityData data)
        { var meta = data.MetamagicData; return new long[] { data.ParamSpellLevel ?? -1, data.OverrideDC ?? -1, data.OverrideSpellLevel ?? -1,
            data.IsSpellCopy ? 1 : 0, data.PotionForOther ? 1 : 0, meta == null ? 0 : Convert.ToInt64(meta.MetamagicMask),
            meta == null ? 0 : meta.SpellLevelCost, meta == null ? 0 : meta.HeightenLevel }; }

        // The factory (and Call of the Wild's replacement) appends the prepared
        // spell's own variant rows to this list, so they are already present.
        private static void Postfix(MechanicActionBarSlotMemorizedSpell __instance, ref List<AbilityData> __result)
        { ProjectRows(__instance, ref __result, false); }

        // The PC popup projects on every spell-tab fill (one call per prepared
        // Druid slot). The published catalog and registry are fixed once
        // registered, so the expected child set is cached per registry.
        private static object _expectedRegistry;
        private static readonly Dictionary<int, BlueprintAbility[]> ExpectedChildren = new Dictionary<int, BlueprintAbility[]>();
        private static BlueprintAbility[] Expected(SummonConversionRoute route, int tier, SummonMultiplicity quantity)
        {
            var registered = ExpandedSummoningBlueprints.Registered;
            if (!ReferenceEquals(_expectedRegistry, registered)) { ExpectedChildren.Clear(); _expectedRegistry = registered; }
            int key = (route.Family == SummonFamily.Monster ? 1024 : 0) + tier * 16 + (int)quantity; BlueprintAbility[] expected;
            if (!ExpectedChildren.TryGetValue(key, out expected))
                ExpectedChildren.Add(key, expected = ExpandedSummoningCatalog.GenerateVariants(route.Family).Where(value => value.ParentTier == tier &&
                    value.Multiplicity == quantity && SummonVisibilityCatalog.IsPublished(value))
                    .Select(value => registered.BySymbol[ExpandedSummoningIdentityCatalog.AbilitySymbol(value)] as BlueprintAbility)
                    .Concat(SummonNativeExpansionCatalog.For(route.Family, tier).Where(value => value.Multiplicity == quantity)
                        .Select(value => registered.BySymbol[value.Symbol] as BlueprintAbility)).ToArray());
            return expected;
        }

        // Projects one actual conversion row list for this exact prepared slot:
        // the factory result above, or the PC popup's own Conversion list.
        // sourceVariantsFollow means the menu appends the prepared spell's own
        // variants after this list (native Fill 0600451C), rather than the
        // list already containing them.
        internal static void ProjectRows(MechanicActionBarSlotMemorizedSpell __instance, ref List<AbilityData> __result,
            bool sourceVariantsFollow)
        {
            if (!BlueprintBootstrap.IsInitialized || ExpandedSummoningBlueprints.Registered == null || !ExpandedSummoningVisualVariantPatch.IsModuleActive ||
                __instance == null || __result == null) return;
            try
            {
                var source = __instance.Spell; var slot = __instance.SpellSlot; var book = source?.Spellbook;
                var route = DruidSummonConversionPolicy.RouteForClass(book?.Blueprint.CharacterClass?.AssetGuid);
                if (route == null) return;
                Outcome = "checking-native-druid-source";
                if (source == null || book == null || slot == null || slot.Type != SpellSlotType.Common || !ReferenceEquals(slot.Spell, source) ||
                    source.Caster?.Unit == null || source.Caster.Unit.Destroyed || source.SourceItem != null || book.Blueprint.Spontaneous || book.Blueprint.CharacterClass?.AssetGuid != route.ClassGuid ||
                    !ReferenceEquals(book.Owner, source.Caster) || !ReferenceEquals(__instance.Unit, source.Caster.Unit) ||
                    !source.Caster.Spellbooks.Any(value => ReferenceEquals(value, book)) ||
                    !book.GetMemorizedSpellSlots(slot.SpellLevel).Any(value => ReferenceEquals(value, slot)))
                { Outcome = "preserve-native-druid-source-slot"; return; }
                var druid = BlueprintLibraryLookup.RequireExact<BlueprintCharacterClass>(BlueprintBootstrap.Library, route.ClassGuid, "native conversion class");
                // Native SpontaneousSpellConversion.OnTurnOn uses
                // DemandSpellbook(class), which falls back to the default
                // blueprint without ClassData (06001F0C). GetSpellbook(class)
                // instead returns null (06001F0B). Verify the existing book
                // by its exact blueprint, without demanding or adding one.
                // A cleric's book is the class data's book, which an archetype may replace.
                var ownBook = route == DruidSummonConversionPolicy.Herald ? source.Caster.Progression.GetClassData(druid)?.Spellbook : druid.Spellbook;
                if (!ReferenceEquals(book.Blueprint.CharacterClass, druid) || ownBook == null || !ReferenceEquals(book.Blueprint, ownBook) ||
                    !ReferenceEquals(source.Caster.GetSpellbook(ownBook), book))
                { Outcome = "preserve-native-druid-book-identity"; return; }
                var grants = source.Caster.Progression.Features.Enumerable.Where(feature => ExactNativeFeature(feature?.Blueprint, druid)).ToArray();
                if (grants.Length != 1) { Outcome = "preserve-native-druid-feature-grant"; return; }
                var granted = grants[0].Blueprint.ComponentsArray.OfType<SpontaneousSpellConversion>().SelectMany(value => value.SpellsByLevel).Where(value => value != null).ToArray();
                var nativeConversions = book.GetSpontaneousConversionSpells(source).ToArray();
                var candidates = __result.Where(value => value?.Blueprint != null && ReferenceEquals(value.ConvertedFrom, source) &&
                    ReferenceEquals(value.Spellbook, book) && granted.Any(blueprint => ReferenceEquals(blueprint, value.Blueprint)) &&
                    nativeConversions.Count(blueprint => ReferenceEquals(blueprint, value.Blueprint)) == 1).ToArray();
                if (candidates.GroupBy(value => value.Blueprint).Any(value => value.Count() != 1))
                { Outcome = "preserve-native-druid-quantity-candidates"; return; }
                // Call of the Wild's "metamagic for spontaneous spell conversion"
                // (its SetToggleAdditionalSpells/GetConvertedAbilityData
                // prefixes) appends rows the native list never holds: this
                // feature's lower-level quantity spell, converted from the same
                // source, carrying its own metamagic built from the caster's
                // metamagic feats to make up the source's level. The native
                // ConvertedFrom setter gave it no metamagic (not a variant of
                // the source); the assignment after it did. Each projects at its
                // own tier and quantity; its children inherit exactly that
                // metamagic, and level and debit follow the same source chain.
                int sourceLevel = book.GetSpellLevel(source);
                var additional = __result.Where(value => value?.Blueprint != null && ReferenceEquals(value.ConvertedFrom, source) &&
                    ReferenceEquals(value.Spellbook, book) && !candidates.Any(candidate => ReferenceEquals(candidate, value)) &&
                    value.MetamagicData != null && value.MetamagicData.MetamagicMask != 0 &&
                    granted.Any(blueprint => ReferenceEquals(blueprint, value.Blueprint)) &&
                    !nativeConversions.Any(blueprint => ReferenceEquals(blueprint, value.Blueprint)) &&
                    AdditionalConversionLevel(route, book, value.Blueprint, sourceLevel) > 0).ToArray();
                // Two rows of one quantity spell with the same metamagic would
                // be indistinguishable: leave every additional row raw instead.
                if (additional.GroupBy(value => new { value.Blueprint, Mask = Convert.ToInt64(value.MetamagicData.MetamagicMask),
                        value.MetamagicData.HeightenLevel, value.MetamagicData.SpellLevelCost }).Any(value => value.Count() != 1))
                    additional = new AbilityData[0];
                if (candidates.Length + additional.Length == 0) { Outcome = "preserve-native-druid-quantity-candidates"; return; }
                var original = __result; var originalRows = original.ToArray(); var books = source.Caster.Spellbooks.ToArray();
                var bookState = books.Select(value => new { Book = value, Slots = Enumerable.Range(0, 10).SelectMany(value.GetMemorizedSpellSlots).ToArray() })
                    .Select(value => new { value.Book, value.Slots, Spells = value.Slots.Select(nativeSlot => nativeSlot.Spell).ToArray(),
                        Available = value.Slots.Select(nativeSlot => nativeSlot.Available).ToArray(), Known = value.Book.GetAllKnownSpells().ToArray(),
                        Custom = Enumerable.Range(0, 10).SelectMany(value.Book.GetCustomSpells).ToArray() }).ToArray();
                bool availability = slot.Available;
                var sourceContext = new ElementalInvocationContextSnapshot(() => References(source), () => Values(source));
                var resources = new List<BlueprintScriptableObject>();
                foreach (BlueprintScriptableObject resource in source.Caster.Resources) resources.Add(resource);
                var amounts = resources.Select(source.Caster.Resources.GetResourceAmount).ToArray();
                var replacements = new Dictionary<AbilityData, AbilityData[]>(); var receipts = new List<Receipt>(); var removals = new List<AbilityData>();
                foreach (var conversion in candidates.Concat(additional))
                {
                    int tier; SummonMultiplicity quantity;
                    bool isAdditional = additional.Any(value => ReferenceEquals(value, conversion));
                    if (!DruidSummonConversionPolicy.TryResolve(route, conversion.Blueprint.AssetGuid, out tier, out quantity)) continue;
                    if (isAdditional && tier != AdditionalConversionLevel(route, book, conversion.Blueprint, sourceLevel)) continue;
                    var parent = BlueprintLibraryLookup.RequireExact<BlueprintAbility>(BlueprintBootstrap.Library, ParentsOf(route)[tier - 1], "published conversion parent");
                    if (!ExpandedSummoningPublisher.IsPublishedExpandedParent(parent)) continue;
                    // A prepared parent of this tier lists its own variants with
                    // its own metamagic; an additional row of the same tier would
                    // repeat those creatures, so it stays raw as Call of the Wild made it.
                    if (isAdditional && ReferenceEquals(source.Blueprint, parent)) continue;
                    var variantArray = parent.Variants; var variants = variantArray?.ToArray();
                    var expected = Expected(route, tier, quantity);
                    if (variants == null || variants.Length == 0 || variants.Any(value => value == null) || expected.Length == 0 || expected.Any(value => value == null) ||
                        variants.Select(value => value.AssetGuid).Distinct(StringComparer.Ordinal).Count() != variants.Length ||
                        expected.Any(value => !ReferenceEquals(value.Parent, parent) || variants.Count(variant => ReferenceEquals(variant, value)) != 1))
                    { Outcome = "preserve-native-or-foreign-incomplete-quantity"; continue; }
                    // Only catalog-proven quantity choices are admitted. A
                    // retained original (e.g. Mastodon) remains selectable;
                    // unknown original conversion rows remain untouched.
                    var projection = variants.Where(value => expected.Any(owned => ReferenceEquals(owned, value)) ||
                        SummonNativeOptionCatalog.All.Any(native => native.Family == route.Family && native.Tier == tier &&
                            native.Multiplicity == quantity && native.Guid == value.AssetGuid) ||
                        // A verified third-party row or a published Spider Summoner
                        // overlay row, in this route's family at its own tier and
                        // quantity, under its own native prerequisite.
                        ((SummonForeignRowPolicy.AdmittedToConversion(route.Family, tier, quantity, SummonForeignRowRuntime.Resolve(value), true) ||
                            SpiderOverlayAdmits(value, route.Family, tier, quantity)) && new AbilityData(value, book).IsVisible())).ToArray();
                    // Forbidden rows are dropped here so the projected rows stay
                    // the rows the menu keeps. Execution is still gated separately.
                    if (route == DruidSummonConversionPolicy.Herald)
                    {
                        var facts = new SummonClericFactsForPass<UnitDescriptor>(SummonClericAlignmentRuntime.Read);
                        projection = projection.Where(value => SummonClericAlignmentRuntime.PermitsRow(value, source.Caster, book, facts.Read)).ToArray();
                        if (projection.Length == 0) { removals.Add(conversion); continue; }
                    }
                    // A prepared Summon Nature's Ally is itself this parent, and
                    // the menu lists its own variants as well. Projecting the
                    // quantity row would show every creature twice; keeping it
                    // would show the parent's own row. Drop it when every child
                    // is already listed by the source.
                    // An additional row's metamagic is its own, so the source's
                    // listed variants (with the source's metamagic) never stand
                    // in for it; the identical-blueprint check below keeps it raw.
                    if (!isAdditional && ReferenceEquals(source.Blueprint, parent))
                    {
                        var listed = sourceVariantsFollow ? variants : originalRows.Where(value => value != null && !ReferenceEquals(value, conversion) &&
                            ReferenceEquals(value.ConvertedFrom, source) && ReferenceEquals(value.Spellbook, book)).Select(value => value.Blueprint).ToArray();
                        if (projection.All(variant => listed.Any(value => ReferenceEquals(value, variant)))) { removals.Add(conversion); continue; }
                    }
                    if (originalRows.Any(value => value != null && !ReferenceEquals(value, conversion) &&
                        projection.Any(variant => ReferenceEquals(variant, value.Blueprint)))) continue;
                    var conversionContext = new ElementalInvocationContextSnapshot(() => References(conversion), () => Values(conversion));
                    Func<bool> perChild = () => sourceContext.Current && conversionContext.Current && ReferenceEquals(__instance.SpellSlot, slot) &&
                        ReferenceEquals(slot.Spell, source) && slot.Available == availability && ReferenceEquals(parent.Variants, variantArray);
                    Func<bool> current = () => perChild() && variantArray.SequenceEqual(variants) && ExactNativeFeature(grants[0].Blueprint, druid);
                    List<AbilityData> produced;
                    if (!isAdditional) produced = NativeChildren(conversion, projection, current, perChild);
                    else
                    {
                        // An additional row that cannot be projected exactly
                        // stays raw; it never withdraws the ordinary projection.
                        try { produced = NativeChildren(conversion, projection, current, perChild); }
                        catch (InvalidOperationException) { continue; }
                    }
                    var children = produced == null ? new AbilityData[0] : produced.Where(value => value != null &&
                        projection.Any(variant => ReferenceEquals(variant, value.Blueprint))).ToArray();
                    bool complete = children.Length == projection.Length && projection.All(variant => children.Count(value => ReferenceEquals(value.Blueprint, variant)) == 1) &&
                        children.All(value => ReferenceEquals(value.ConvertedFrom, conversion) && ReferenceEquals(value.Spellbook, book) &&
                            ReferenceEquals(value.Caster, source.Caster) && ReferenceEquals(value.Fact, conversion.Fact) && ReferenceEquals(value.MetamagicData, conversion.MetamagicData) &&
                            value.SpellLevel == conversion.SpellLevel);
                    if (isAdditional && (!complete || !current())) continue;
                    if (!complete || !current()) { Outcome = "preserve-unverified-native-quantity-context"; return; }
                    replacements.Add(conversion, children);
                    receipts.Add(new Receipt { Mechanism = __instance, Source = source, Conversion = conversion, Book = book, Slot = slot, Grant = grants[0].Blueprint,
                        Route = route, AdditionalTier = isAdditional ? tier : 0,
                        Parent = parent, NativeConversionBlueprint = conversion.Blueprint, NativeVariantArray = variantArray, Variants = variants, OwnedVariants = expected,
                        ProjectionVariants = projection, Children = children, SourceContext = sourceContext, ConversionContext = conversionContext,
                        ChildContexts = children.Select(child => new ElementalInvocationContextSnapshot(() => References(child), () => Values(child))).ToArray() });
                }
                var currentResources = new List<BlueprintScriptableObject>();
                foreach (BlueprintScriptableObject resource in source.Caster.Resources) currentResources.Add(resource);
                bool intact = sourceContext.Current && receipts.All(value => value.Current) && ReferenceEquals(__result, original) && original.SequenceEqual(originalRows) &&
                    source.Caster.Spellbooks.SequenceEqual(books) && ReferenceEquals(__instance.SpellSlot, slot) && ReferenceEquals(slot.Spell, source) && slot.Available == availability &&
                    bookState.All(value => Enumerable.Range(0, 10).SelectMany(value.Book.GetMemorizedSpellSlots).SequenceEqual(value.Slots) &&
                        value.Slots.Select(nativeSlot => nativeSlot.Spell).SequenceEqual(value.Spells) && value.Slots.Select(nativeSlot => nativeSlot.Available).SequenceEqual(value.Available) &&
                        value.Book.GetAllKnownSpells().SequenceEqual(value.Known) && Enumerable.Range(0, 10).SelectMany(value.Book.GetCustomSpells).SequenceEqual(value.Custom)) &&
                    currentResources.SequenceEqual(resources) && resources.Select((value, index) => source.Caster.Resources.GetResourceAmount(value) == amounts[index]).All(value => value);
                if (!intact || replacements.Count + removals.Count == 0) { Outcome = "preserve-unverified-native-variant-context"; return; }
                // The published parent already holds the alphabetical order, so
                // the flattened rows reuse its positions rather than a second rule.
                var ranks = new Dictionary<AbilityData, int>();
                foreach (var receipt in receipts)
                    foreach (var child in receipt.Children)
                    {
                        int tier; SummonMultiplicity quantity;
                        DruidSummonConversionPolicy.TryResolve(route, receipt.NativeConversionBlueprint.AssetGuid, out tier, out quantity);
                        int ordinal = receipt.Additional ? Array.IndexOf(originalRows, receipt.Conversion) + 1 : 0;
                        ranks[child] = DruidSummonConversionPolicy.ProjectedRank(tier, Array.IndexOf(receipt.Variants, child.Blueprint), ordinal);
                    }
                var projected = DruidSummonConversionPolicy.OrderProjectedChoices(DruidSummonConversionPolicy.Project(originalRows, replacements, removals),
                    row => { int rank; return ranks.TryGetValue(row, out rank) ? rank : (int?)null; });
                foreach (var receipt in receipts)
                {
                    receipt.ProjectedRows = projected;
                    foreach (var child in receipt.Children) Receipts.Add(child, receipt);
                }
                __result = projected.ToList(); Outcome = "native-druid-quantity-variants;original-quantities-retained-in-chain;quantities=" + replacements.Count + ";children=" + receipts.Sum(value => value.Children.Length) +
                    ";removed=" + removals.Count + ";additional=" + receipts.Count(value => value.Additional) +
                    ";additionalChildren=" + receipts.Where(value => value.Additional).Sum(value => value.Children.Length) +
                    ";additionalRaw=" + __result.Count(value => value != null && additional.Any(row => ReferenceEquals(row, value)));
            }
            catch (Exception error) { Outcome = "preserve-native-druid-conversion:" + error.GetType().Name + ":" + error.Message; }
        }
    }

    // Native OnToggleGroupClick 060044B6 fills the PC conversion popup from this
    // slot's Conversion list, which SetToggleAdditionalSpells 060044B3 (or Call
    // of the Wild's replacing prefix) builds without GetConvertedAbilityData.
    // Native39 projected the factory (21 children) while the popup kept parent-
    // only rows. Project that exact list in place; other rows stay unchanged.
    [HarmonyPatch(typeof(ActionBarGroupSlot), "SetToggleAdditionalSpells")]
    internal static class DruidSummonConversionPopupRowsPatch
    {
        private static bool _variantFillExact;
        private static bool Prepare()
        {
            var target = typeof(ActionBarGroupSlot).GetMethod("SetToggleAdditionalSpells", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            _variantFillExact = ExactVariantFill();
            return DruidSummonConversionVariantPatch.ExactFactory() && target != null && target.MetadataToken == 0x060044b3 &&
                target.GetMethodBody().GetILAsByteArray().Length == 468;
        }
        // Installed ActionBarSpellsGroup.Fill 0600451C fills this Conversion
        // list, then appends the source spell's own Blueprint.Variants.
        internal static bool ExactVariantFill()
        {
            var fill = typeof(ActionBarSpellsGroup).GetMethod("Fill", BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(Kingmaker.EntitySystem.Entities.UnitEntityData), typeof(IEnumerable<AbilityData>), typeof(AbilityData) }, null);
            return fill != null && fill.Module.ModuleVersionId.ToString() == ElementalSourceChooserRuntime.GameMvid &&
                fill.MetadataToken == 0x0600451c && fill.GetMethodBody().GetILAsByteArray().Length == 113;
        }
        private static void Postfix(ActionBarGroupSlot __instance, ref List<AbilityData> ___Conversion)
        {
            var mechanism = __instance == null ? null : __instance.MechanicSlot as MechanicActionBarSlotMemorizedSpell;
            if (mechanism == null || ___Conversion == null) return;
            DruidSummonConversionVariantPatch.ProjectRows(mechanism, ref ___Conversion, _variantFillExact);
        }
    }

    [HarmonyPatch(typeof(AbilityData), "HasVariant")]
    internal static class DruidSummonConversionVariantMembershipPatch
    {
        private static bool Prepare() { return DruidSummonConversionVariantPatch.ExactFactory(); }
        private static void Postfix(AbilityData __instance, AbilityData other, ref bool __result)
        {
            // The native setter (06002B27) checks this relation both for
            // validity and for native metamagic inheritance. Keep it scoped
            // to exact native-constructor objects/current receipts; blueprint
            // variants and every unrelated invocation retain native results.
            try
            {
                bool projected = DruidSummonConversionVariantPatch.HasProjectedVariant(__instance, other);
                if (!__result) __result = projected;
            }
            catch (Exception error)
            { DruidSummonConversionVariantPatch.Outcome = "preserve-native-druid-membership:" + error.GetType().Name; }
        }
    }

    [HarmonyPatch(typeof(ActionBarGroupSlot), "OnToggleGroupClick")]
    internal static class DruidSummonConversionSourceSlotPatch
    {
        private sealed class Source { internal ActionBarGroupSlot Slot; }
        private static readonly ConditionalWeakTable<ActionBarSpellsGroup, Source> Sources = new ConditionalWeakTable<ActionBarSpellsGroup, Source>();
        private static void Prefix(ActionBarGroupSlot __instance, ActionBarSpellsGroup ___SubGroup)
        {
            if (__instance == null || ___SubGroup == null) return;
            Sources.Remove(___SubGroup); Sources.Add(___SubGroup, new Source { Slot = __instance });
        }
        internal static ActionBarGroupSlot Consume(ActionBarSpellsGroup group)
        { Source source; if (group == null || !Sources.TryGetValue(group, out source)) return null; Sources.Remove(group); return source.Slot; }
    }

    [HarmonyPatch(typeof(ActionBarSpellsGroup), "Toggle", new[] { typeof(Kingmaker.EntitySystem.Entities.UnitEntityData), typeof(IEnumerable<AbilityData>), typeof(AbilityData) })]
    internal static class DruidSummonConversionMenuPatch
    {
        private static void Prefix(ActionBarSpellsGroup __instance, out ActionBarGroupSlot __state)
        { __state = DruidSummonConversionSourceSlotPatch.Consume(__instance); }
        private static void Postfix(ActionBarSpellsGroup __instance, AbilityData sourceSpell, bool ___m_IsActive,
            List<ActionBarSpontaneousConvertedSlot> ___m_Slots, ActionBarGroupSlot __state)
        {
            if (!___m_IsActive || __instance == null || __state == null || sourceSpell == null || ___m_Slots == null ||
                !ReferenceEquals(__state.MechanicSlot?.GetContentData(), sourceSpell) || !__state.gameObject.activeInHierarchy) return;
            var rows = ___m_Slots.Select(value => value?.MechanicSlot?.GetContentData() as AbilityData).ToArray();
            var receipts = DruidSummonConversionPolicy.CurrentRecords(rows, DruidSummonConversionVariantPatch.RecordOf, value => value.Current);
            if (receipts.Length == 0) return;
            if (!receipts.All(value => ReferenceEquals(value.Source, sourceSpell) && ReferenceEquals(__state.MechanicSlot, value.Mechanism) && rows.SequenceEqual(value.ProjectedRows)) ||
                !ReferenceEquals(typeof(ActionBarSpellsGroup).GetField("m_SourceSpell", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(__instance), sourceSpell) ||
                !ReferenceEquals(typeof(ActionBarGroupSlot).GetField("SubGroup", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(__state), __instance)) return;
            try
            {
                // The layout snapshot intentionally names the actual prepared
                // source. Original native quantity conversions remain in
                // every projected child's invocation chain, not popup state.
                ExpandedSummoningVariantMenuRuntime.Apply(__instance, ___m_Slots, sourceSpell, __state);
            }
            catch (Exception error)
            { ExpandedSummoningVariantMenuRuntime.RestoreNative(__instance); ExpandedSummoningVariantMenuRuntime.RecordFailure(error); }
        }
    }
}
