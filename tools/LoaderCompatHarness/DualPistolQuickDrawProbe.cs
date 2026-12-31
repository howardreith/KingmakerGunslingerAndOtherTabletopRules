using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.View.Equipment;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Quick Draw provider and draw/stow checks on a development candidate. Records which Quick Draw the product
    /// resolved (provider canonical or fallback), what each feat selection offers, which prefixes remain on the native
    /// equipment-change methods, and in real-time combat the native action charge (the move/standard cooldown the
    /// engine sets) for weapon-set switches and hand-slot changes with and without Quick Draw. With the provider, a
    /// fallback holder's recognition by the provider's own fact and prerequisite is read.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string BasicFeatSelection = "247a4068296e8be42890143f451b4b45";
        private const string CombatFeatSelection = "41c8486641f7d6d4283ca9dae4147a9f";
        private const string ProviderQuickDraw = "ca0ac04222414763abd00f25c83e0e83";
        private const string FallbackQuickDraw = "fb4768a7d0314e268a4ce0b3d2a1db4a";

        private IEnumerator<object> DualPistolQuickDraw()
        {
            Game.Instance.IsPaused = true;
            const string module = "KingmakerGunslinger.QuickDraw.QuickDrawModule";
            Record["module"] = new JObject
            {
                ["status"] = (string)ProductStatic(module, "Status"),
                ["fallbackPublished"] = (bool)ProductStatic(module, "FallbackPublished"),
                ["providerPatchesRemoved"] = (int)ProductStatic(module, "ProviderPatchesRemoved"),
                ["mode"] = ProductStatic("KingmakerGunslinger.QuickDraw.QuickDrawRuntime", "Mode").ToString()
            };
            var provider = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            var fallback = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw);
            Record["providerPresent"] = provider != null;
            Record["fallbackRegistered"] = fallback != null;
            Record["selections"] = new JObject
            {
                ["basic"] = Offers(BasicFeatSelection),
                ["combat"] = Offers(CombatFeatSelection)
            };
            Record["equipmentPrefixes"] = EquipmentPrefixes();
            // The player-facing text each Quick Draw feat shows (the tooltip reads the blueprint's name, description, icon).
            Func<BlueprintFeature, JToken> text = f => f == null ? null : new JObject
            {
                ["name"] = f.Name,
                ["description"] = f.Description,
                ["icon"] = f.Icon == null ? null : f.Icon.name
            };
            Record["featText"] = new JObject
            {
                ["provider"] = text(provider),
                ["fallback"] = text(fallback),
                ["productDescription"] = (string)ProductStatic(module, "Description"),
                ["providerDescriptionReplaced"] = (bool)ProductStatic(module, "ProviderDescriptionReplaced")
            };

            FindProjectileLane(out Vector3 from, out Vector3 to);
            var costs = new JObject();
            Record["realTimeCosts"] = costs;
            var silenced = SilenceOthers();
            try
            {
                foreach (object wait in CostCase("no-quick-draw", null, from, to, costs)) yield return wait;
                BlueprintFeature effective = provider ?? fallback;
                foreach (object wait in CostCase("quick-draw-" + (provider != null ? "provider" : "fallback"),
                    effective, from, to, costs)) yield return wait;
                if (provider != null && fallback != null)
                {
                    var holder = new JObject();
                    Record["fallbackHolderWithProvider"] = holder;
                    foreach (object wait in FallbackHolder(provider, fallback, from, to, holder)) yield return wait;
                }
            }
            finally
            {
                Restore(silenced);
            }
        }

        private static JObject Offers(string guid)
        {
            var selection = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(guid);
            if (selection == null) return new JObject { ["present"] = false };
            BlueprintFeature[] all = selection.AllFeatures ?? new BlueprintFeature[0];
            return new JObject
            {
                ["present"] = true,
                ["provider"] = all.Any(f => f != null && f.AssetGuid == ProviderQuickDraw),
                ["fallback"] = all.Any(f => f != null && f.AssetGuid == FallbackQuickDraw),
                ["entriesNamedQuickDraw"] = all.Count(f => f != null && string.Equals(f.Name, "Quick Draw", StringComparison.OrdinalIgnoreCase))
            };
        }

        private static JArray EquipmentPrefixes()
        {
            var harmony = HarmonyInstance.Create("KMG.LoaderCompat.QuickDrawReader");
            var rows = new JArray();
            foreach (var method in new[]
            {
                AccessTools.Method(typeof(UnitViewHandsEquipment), "HandleEquipmentSetChanged"),
                AccessTools.Method(typeof(UnitViewHandsEquipment), "HandleEquipmentSlotUpdated",
                    new[] { typeof(Kingmaker.Items.Slots.HandSlot), typeof(ItemEntity) }),
                AccessTools.Method(typeof(TurnBased.Controllers.TurnController), "HandleUnitChangeActiveEquipmentSet",
                    new[] { typeof(UnitDescriptor) })
            })
            {
                var info = method == null ? null : harmony.GetPatchInfo(method);
                rows.Add(new JObject
                {
                    ["method"] = method == null ? null : method.DeclaringType.Name + "." + method.Name,
                    ["prefixes"] = info == null ? new JArray() : new JArray(info.Prefixes.Select(p => p.patch.DeclaringType.FullName))
                });
            }
            return rows;
        }

        private List<UnitEntityData> SilenceOthers()
        {
            var silenced = new List<UnitEntityData>();
            try { SilenceOthers(silenced); }
            catch
            {
                // The caller gets no list then, so they are woken here. What fails in that is reported with the probe's clean-up.
                tentacles.Hold("silenced brains", () => Restore(silenced)).Dispose();
                throw;
            }
            return silenced;
        }

        /// <summary>For a caller that holds the way back before the first creature is touched.</summary>
        private void SilenceOthers(List<UnitEntityData> silenced)
        {
            Quieting.Apply(Game.Instance.State.Units.Where(unit => unit != null && unit.IsBrainActive && !spawned.Contains(unit)).ToList(), silenced, unit =>
            {
                unit.IsBrainActive = false;
                unit.Commands.InterruptAll(true);
            });
            Record["silencedUnits"] = silenced.Count;
        }

        private static void Restore(List<UnitEntityData> silenced)
        {
            Quieting.Undo(silenced, unit => { if (unit != null) unit.IsBrainActive = true; });
        }

        private static string ItemName(ItemEntity item) => item == null ? null : item.Blueprint.name;

        private IEnumerable<object> CostCase(string name, BlueprintFeature quickDraw, Vector3 from, Vector3 to, JObject costs)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("QuickDrawWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var row = new JObject();
            costs[name] = row;
            Feature granted = null;
            try
            {
                if (quickDraw != null) granted = actor.Descriptor.Progression.Features.AddFeature(quickDraw);
                row["quickDrawFact"] = quickDraw == null ? null : quickDraw.AssetGuid;
                row["effectiveQuickDraw"] = (bool)Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime")
                    .GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { actor.Descriptor });
                Fight(actor, target);
                yield return GameSeconds(0.6);
                row["inCombat"] = actor.View.HandsEquipment.InCombat;
                // Set 0 holds both pistols, set 1 is empty. The native charged path is observed directly.
                using (new ChargeReader())
                {
                    foreach (object w in ObserveChange(actor, () => actor.Body.CurrentHandEquipmentSetIndex = 1, row, "setSwitchStowBothPistols")) yield return w;
                    foreach (object w in ObserveChange(actor, () => actor.Body.CurrentHandEquipmentSetIndex = 0, row, "setSwitchDrawBothPistols")) yield return w;
                    foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.RemoveItem(false), row, "slotStowOffHandPistol")) yield return w;
                    foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.InsertItem(secondary), row, "slotDrawOffHandPistol")) yield return w;
                    // A non-firearm weapon: the native heavy crossbow (two-handed) in set 2, reached from the empty set 1.
                    var crossbow = new ItemEntityWeapon(Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>("crossbow"));
                    actor.Body.HandsEquipmentSets[2].PrimaryHand.InsertItem(crossbow);
                    actor.Body.CurrentHandEquipmentSetIndex = 1;
                    yield return GameSeconds(3.2);
                    foreach (object w in ObserveChange(actor, () => actor.Body.CurrentHandEquipmentSetIndex = 2, row, "setSwitchDrawCrossbow")) yield return w;
                    foreach (object w in ObserveChange(actor, () => actor.Body.CurrentHandEquipmentSetIndex = 1, row, "setSwitchStowCrossbow")) yield return w;
                }
            }
            finally
            {
                if (granted != null) actor.Descriptor.Progression.Features.RemoveFact(granted);
            }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> FallbackHolder(BlueprintFeature provider, BlueprintFeature fallback, Vector3 from, Vector3 to, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("FallbackHolder", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            Feature granted = actor.Descriptor.Progression.Features.AddFeature(fallback);
            try
            {
                yield return GameSeconds(0.2);
                row["holdsFallback"] = actor.Descriptor.HasFact(fallback);
                row["holdsProviderFact"] = actor.Descriptor.HasFact(provider);
                row["effectiveQuickDraw"] = (bool)Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime")
                    .GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { actor.Descriptor });
                var aldori = ResourcesLibrary.GetBlueprints<BlueprintFeature>()
                    .FirstOrDefault(f => f != null && f.name == "AldoriSwordLordQuickDrawDuelingMasteryFeature");
                PrerequisiteFeature prerequisite = aldori == null ? null : aldori.GetComponents<PrerequisiteFeature>()
                    .FirstOrDefault(p => p.Feature == provider);
                row["providerPrerequisiteFound"] = prerequisite != null;
                row["providerPrerequisitePasses"] = prerequisite != null && prerequisite.Check(null, actor.Descriptor, null);
                actor.Descriptor.Progression.Features.RemoveFact(granted);
                granted = null;
                yield return GameSeconds(0.2);
                row["providerFactAfterFallbackRemoved"] = actor.Descriptor.HasFact(provider);
            }
            finally
            {
                if (granted != null) actor.Descriptor.Progression.Features.RemoveFact(granted);
            }
            ReleaseWitness(actor, target);
        }
    }
}
