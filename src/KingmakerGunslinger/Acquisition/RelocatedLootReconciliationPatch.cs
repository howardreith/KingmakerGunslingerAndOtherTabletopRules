using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.DirectSerialization;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View.MapObjects;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Acquisition
{
    /// <summary>
    /// Runs before native <c>LootComponent.OnDataSetted</c>, whose
    /// <c>LootPersistentData.UpdateLoot</c> diffs the persisted known-item
    /// history against the current blueprint rows. Only the exact former and
    /// new containers of a moved named weapon are touched, and only their row
    /// for that weapon. See <see cref="RelocatedLootReconciliationPolicy"/>.
    /// Missing history is left to the engine, which skips reconciliation.
    /// </summary>
    [HarmonyPatch(typeof(LootComponent), "OnDataSetted")]
    internal static class RelocatedLootReconciliationPatch
    {
        private const string GameMvid = "07fa1e4d-8618-41b3-9b8d-faa17d3b26f7";
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static readonly PropertyInfo DataProperty =
            typeof(LootComponent).GetProperty("Data", Declared);
        private static readonly FieldInfo KnownItemsField =
            typeof(LootComponent.LootPersistentData).GetField("m_KnownItems",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ComponentsDataField =
            typeof(MapObjectEntityData).GetField("m_ComponentsData",
                BindingFlags.Instance | BindingFlags.NonPublic);
        internal static string LastOutcome = "not-used";

        private static bool Prepare()
        {
            // Installed 2.1.7b: OnDataSetted 0x06001A28 is 59 IL bytes and
            // LootPersistentData.UpdateLoot 0x0600A6C8 is 219 IL bytes
            // (the same pins as RetiredLootReconciliationPatch).
            MethodInfo onDataSetted = typeof(LootComponent).GetMethod("OnDataSetted", Declared);
            MethodInfo updateLoot = typeof(LootComponent.LootPersistentData).GetMethod("UpdateLoot", Declared);
            return typeof(LootComponent).Module.ModuleVersionId.ToString() == GameMvid &&
                onDataSetted != null && onDataSetted.GetMethodBody().GetILAsByteArray().Length == 59 &&
                updateLoot != null && updateLoot.GetMethodBody().GetILAsByteArray().Length == 219 &&
                DataProperty != null && DataProperty.PropertyType == typeof(LootComponent.LootPersistentData) &&
                KnownItemsField != null &&
                KnownItemsField.FieldType == typeof(Dictionary<BlueprintItem, int>) &&
                ComponentsDataField != null &&
                typeof(IEnumerable).IsAssignableFrom(ComponentsDataField.FieldType);
        }

        private static void Prefix(LootComponent __instance)
        {
            string[] tables;
            ElvenBranchedSpearCampaignBlueprints.RelocatedLootSource[] sources;
            try
            {
                if (__instance == null) return;
                tables = (__instance.LootTables ?? new BlueprintReference[0]).Select(reference =>
                {
                    var loot = reference == null ? null : reference.Get() as BlueprintLoot;
                    return loot == null ? null : loot.AssetGuid;
                }).Where(value => value != null).ToArray();
                sources = ElvenBranchedSpearCampaignBlueprints.RelocatedLootSources;
            }
            catch (Exception exception) { Fail("identity", exception); return; }
            foreach (var source in sources)
            {
                try
                {
                    if (tables.Contains(source.FormerGuid, StringComparer.Ordinal))
                        ReconcileFormer(__instance, source);
                    else if (tables.Contains(ElvenBranchedSpearCampaignBlueprints
                            .ActiveTargetGuid(source.Kind), StringComparer.Ordinal))
                        ReconcileTarget(__instance, source);
                }
                catch (Exception exception)
                {
                    Fail(source.Kind.ToString(), exception);
                    Protect(__instance, source);
                }
            }
        }

        private static void ReconcileFormer(LootComponent component,
            ElvenBranchedSpearCampaignBlueprints.RelocatedLootSource source)
        {
            Dictionary<BlueprintItem, int> known;
            BlueprintItem weapon;
            if (!Read(component, source, out known, out weapon)) return;
            // Never act if the current definition still publishes it here.
            if (component.MapObjectLoot.Any(entry => entry != null && ReferenceEquals(entry.Item, weapon)))
            { LastOutcome = source.Kind + ":former-still-published-skip"; return; }
            int knownCount = 0;
            if (known != null) known.TryGetValue(weapon, out knownCount);
            RelocatedLootDecision decision = RelocatedLootReconciliationPolicy.Former(
                known != null, knownCount);
            if (decision == RelocatedLootDecision.FormerHistoryRetained) known[weapon] = 0;
            Report(component, source, "former", decision, knownCount);
        }

        private static void ReconcileTarget(LootComponent component,
            ElvenBranchedSpearCampaignBlueprints.RelocatedLootSource source)
        {
            Dictionary<BlueprintItem, int> known;
            BlueprintItem weapon;
            if (!Read(component, source, out known, out weapon)) return;
            int published = component.MapObjectLoot.Where(entry => entry != null &&
                ReferenceEquals(entry.Item, weapon)).Sum(entry => entry.Count);
            // Only the layout that publishes the weapon here is reconciled.
            if (published <= 0)
            { LastOutcome = source.Kind + ":target-not-published-skip"; return; }
            bool targetKnows = known != null && known.ContainsKey(weapon);
            bool? formerIssued = known == null || targetKnows ? (bool?)null :
                FormerIssued(source, weapon);
            RelocatedLootDecision decision = RelocatedLootReconciliationPolicy.Target(
                known != null, targetKnows, formerIssued);
            if (RelocatedLootReconciliationPolicy.Suppresses(decision)) known[weapon] = published;
            Report(component, source, "target", decision, published);
        }

        private static bool Read(LootComponent component,
            ElvenBranchedSpearCampaignBlueprints.RelocatedLootSource source,
            out Dictionary<BlueprintItem, int> known, out BlueprintItem weapon)
        {
            known = null; weapon = null;
            var data = DataProperty.GetValue(component, null) as LootComponent.LootPersistentData;
            var spears = BlueprintBootstrap.ElvenBranchedSpears;
            if (data == null || spears == null || spears.Named == null) return false;
            weapon = spears.Named.Require(source.Kind).Item;
            known = KnownItemsField.GetValue(data) as Dictionary<BlueprintItem, int>;
            return true;
        }

        /// <summary>Reads the former container's persisted history from the
        /// loaded area state by its stable scene entity id. Its views may not
        /// be bound yet, so the saved component data is read directly. Null
        /// when it cannot be read.</summary>
        private static bool? FormerIssued(
            ElvenBranchedSpearCampaignBlueprints.RelocatedLootSource source, BlueprintItem weapon)
        {
            AreaPersistentState area = Game.Instance == null || Game.Instance.State == null ? null :
                Game.Instance.State.LoadedAreaState;
            if (area == null) return null;
            MapObjectEntityData former = area.AllEntityData.OfType<MapObjectEntityData>()
                .FirstOrDefault(value => string.Equals(value.UniqueId, source.FormerEntityId,
                    StringComparison.Ordinal));
            var entries = former == null ? null : ComponentsDataField.GetValue(former) as IEnumerable;
            if (entries == null) return null;
            foreach (object entry in entries)
            {
                if (entry == null) continue;
                Type type = entry.GetType();
                FieldInfo nameField = type.GetField("ComponentTypeName");
                FieldInfo dataField = type.GetField("Data");
                if (nameField == null || dataField == null ||
                    !string.Equals(nameField.GetValue(entry) as string, typeof(LootComponent).Name,
                        StringComparison.Ordinal)) continue;
                var data = dataField.GetValue(entry) as LootComponent.LootPersistentData;
                var history = data == null ? null :
                    KnownItemsField.GetValue(data) as Dictionary<BlueprintItem, int>;
                return history == null ? (bool?)null : history.ContainsKey(weapon);
            }
            return null;
        }

        private static void Report(LootComponent component,
            ElvenBranchedSpearCampaignBlueprints.RelocatedLootSource source, string role,
            RelocatedLootDecision decision, int count)
        {
            LastOutcome = source.Kind + ":" + role + ":" + decision + ";count=" + count;
            if (decision == RelocatedLootDecision.NoHistory ||
                decision == RelocatedLootDecision.NotInHistory ||
                decision == RelocatedLootDecision.AlreadyReconciled) return;
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Info("acquisition", "relocated-loot.reconciled",
                    "former=" + source.FormerGuid + ";entity=" + (component.MapObject == null ||
                        component.MapObject.Data == null ? "<none>" : component.MapObject.Data.UniqueId) +
                    ";" + LastOutcome);
        }

        // On any fault, prefer no duplicate and no loss: the former container
        // keeps what it holds, and the target adds no copy.
        private static void Protect(LootComponent component,
            ElvenBranchedSpearCampaignBlueprints.RelocatedLootSource source)
        {
            try
            {
                var data = DataProperty.GetValue(component, null) as LootComponent.LootPersistentData;
                var known = data == null ? null : KnownItemsField.GetValue(data) as Dictionary<BlueprintItem, int>;
                var spears = BlueprintBootstrap.ElvenBranchedSpears;
                if (known == null || spears == null || spears.Named == null) return;
                BlueprintItem weapon = spears.Named.Require(source.Kind).Item;
                int published = component.MapObjectLoot.Where(entry => entry != null &&
                    ReferenceEquals(entry.Item, weapon)).Sum(entry => entry.Count);
                if (known.ContainsKey(weapon) || published > 0) known[weapon] = published;
                LastOutcome = source.Kind + ":fault-protected";
            }
            catch (Exception exception) { Fail(source.Kind + ".protect", exception); }
        }

        private static void Fail(string scope, Exception exception)
        {
            LastOutcome = "fault:" + scope + ":" + exception.GetType().Name;
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("acquisition", "relocated-loot.failed",
                    "Relocated campaign loot reconciliation failed for " + scope +
                    "; no copy is removed or added where possible.", exception);
        }
    }
}
