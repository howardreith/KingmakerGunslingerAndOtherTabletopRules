using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.View;
using Kingmaker.Visual.Particles;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed class SuggestionEffectsProbe : IOwnedProbe
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static SuggestionEffectsProbe active;
        private readonly HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.suggestion-effects");
        private readonly Type adapter;
        private readonly bool providerPresent;
        private readonly JObject result = new JObject();
        private readonly JArray effects = new JArray();
        private Buff ownedInstance;
        private JObject spawning;
        private UnitEntityView recipientView;
        private bool installed;

        public SuggestionEffectsProbe(string mode)
        {
            if (mode != "present" && mode != "absent") throw new ArgumentException("Specify present or absent.");
            providerPresent = mode == "present";
            adapter = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Summoning.Sprint32Suggestion", true);
            result["fxCalls"] = effects;
        }

        public object Result => result;

        public string Poll()
        {
            if (!(bool)adapter.GetProperty("Settled", Any).GetValue(null)) return null;
            if (!installed)
            {
                string ownedId = (string)adapter.GetProperty("OwnedBuffGuid", Any).GetValue(null);
                string providerId = (string)adapter.GetField("BuffGuid", Any).GetRawConstantValue();
                var owned = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(ownedId);
                var donor = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(providerId);
                if (owned == null) return "The published private Suggestion buff did not resolve.";
                result["disposition"] = (string)adapter.GetProperty("Disposition", Any).GetValue(null);
                result["owned"] = BuffCensus.Describe(owned);
                result["provider"] = donor == null ? null : BuffCensus.Describe(donor);
                bool isActive = (bool)adapter.GetProperty("Active", Any).GetValue(null);
                if (!providerPresent)
                    return !isActive && donor == null && (string)result["disposition"] == "provider-absent" &&
                        BuffCensus.Link(owned.FxOnStart) == "empty" && BuffCensus.Link(owned.FxOnRemove) == "empty"
                        ? string.Empty : "The absent-provider control did not retain empty private links.";
                if (!isActive || donor == null) return "The pinned provider binding did not become active.";
                if (BuffCensus.Link(owned.FxOnStart) != BuffCensus.Link(donor.FxOnStart) ||
                    BuffCensus.Link(owned.FxOnRemove) != BuffCensus.Link(donor.FxOnRemove))
                    return "The final start or removal link differs from the loaded donor.";
                if (active != null) return "A Suggestion effects observer is already attached.";
                active = this;

                Patch(typeof(Buff).GetMethod("SpawnParticleEffect", Any, null, Type.EmptyTypes, null),
                    nameof(BeginStart), nameof(EndBuffCall));
                Patch(typeof(Buff).GetMethod("OnRemove", Any, null, Type.EmptyTypes, null),
                    nameof(BeginRemoval), nameof(EndBuffCall));
                Patch(typeof(FxHelper).GetMethod("SpawnFxOnUnit", Any, null,
                    new[] { typeof(GameObject), typeof(UnitEntityView), typeof(string), typeof(Vector3) }, null),
                    null, nameof(RecordNativeSpawn));
                installed = true;
                return null;
            }

            if (ownedInstance == null || !ownedInstance.IsDisposed) return null;
            var start = effects.OfType<JObject>().FirstOrDefault(row => (string)row["phase"] == "start");
            var remove = effects.OfType<JObject>().FirstOrDefault(row => (string)row["phase"] == "remove");
            if (start == null || remove == null)
                return "The private buff was disposed without both attributable native FX calls.";
            result["sameInstanceDisposed"] = true;
            if (!(bool)start["attributionMatches"] || !(bool)remove["attributionMatches"])
                return "The native FX call used a different recipient view or prefab than the tracked link.";
            if (((string)start["link"] != "empty" && (string)start["link"] != "absent") != (bool)start["spawned"] ||
                ((string)remove["link"] != "empty" && (string)remove["link"] != "absent") != (bool)remove["spawned"])
                return "Native FX spawning disagreed with the final effect links.";
            return string.Empty;
        }

        private void Patch(MethodInfo original, string prefix, string postfix)
        {
            if (original == null) throw new MissingMethodException("Suggestion effect observation boundary");
            Type probe = typeof(SuggestionEffectsProbe);
            harmony.Patch(original, prefix == null ? null : new HarmonyMethod(probe.GetMethod(prefix, Any)),
                new HarmonyMethod(probe.GetMethod(postfix, Any)));
        }

        private JObject Begin(Buff buff, string phase)
        {
            JObject previous = spawning;
            spawning = null;
            if (buff.Blueprint.AssetGuid != (string)result["owned"]["guid"]) return previous;
            if (ownedInstance == null && phase == "start" && buff.Context?.MaybeCaster != null)
                ownedInstance = buff;
            if (!ReferenceEquals(ownedInstance, buff)) return previous;
            recipientView = buff.Owner.Unit.View;
            spawning = new JObject
            {
                ["phase"] = phase,
                ["link"] = BuffCensus.Link(phase == "start" ? buff.Blueprint.FxOnStart : buff.Blueprint.FxOnRemove),
                ["instance"] = RuntimeHelpers.GetHashCode(buff),
                ["target"] = buff.Owner.Unit.UniqueId,
                ["caster"] = buff.Context?.MaybeCaster?.UniqueId
            };
            return previous;
        }

        private static void BeginStart(Buff __instance, out JObject __state)
        {
            __state = active?.Begin(__instance, "start");
        }

        private static void BeginRemoval(Buff __instance, out JObject __state)
        {
            __state = active?.Begin(__instance, "remove");
        }

        private static void EndBuffCall(JObject __state)
        {
            if (active == null) return;
            active.spawning = __state;
        }

        private static void RecordNativeSpawn(GameObject __0, UnitEntityView __1, GameObject __result)
        {
            JObject row = active?.spawning;
            if (row == null) return;
            var recordedRecipient = __1 == null ? null : __1.Data as UnitEntityData;
            var owned = active.ownedInstance.Blueprint;
            var link = (string)row["phase"] == "start" ? owned.FxOnStart : owned.FxOnRemove;
            // Resolve the expected asset after the native helper has already run.
            GameObject expected = link?.Load(false);
            row["nativeRecipient"] = recordedRecipient?.UniqueId;
            row["expectedPrefab"] = expected == null ? null : expected.name;
            row["prefab"] = __0 == null ? null : __0.name;
            row["viewMatches"] = ReferenceEquals(active.recipientView, __1);
            row["prefabMatches"] = ReferenceEquals(expected, __0);
            row["attributionMatches"] = SuggestionFxAttribution.Matches(
                active.recipientView, __1, expected, __0) &&
                recordedRecipient?.UniqueId == (string)row["target"];
            row["spawned"] = __result != null;
            row["object"] = __result == null ? null : __result.name;
            active.effects.Add(row.DeepClone());
        }

        public CleanupReport Release(string testFailure)
        {
            return ProbeCleanup.RunAll(new[]
            {
                new System.Collections.Generic.KeyValuePair<string, Action>("suggestion-fx-hooks", () =>
                {
                    if (ReferenceEquals(active, this)) active = null;
                    harmony.UnpatchAll(harmony.Id);
                })
            });
        }
    }
}
