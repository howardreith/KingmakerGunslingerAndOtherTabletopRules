using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Stolen Lands Fixes (SLF) and the two Daze spells, read from the game's own objects. The observer stands around the
    /// product's private construction and records the native spell before and after it; the final state is read after both
    /// mods have settled. Read-only. No SLF type is linked; its state is read from its loader entry.
    /// </summary>
    internal static class StolenLandsObserver
    {
        internal const string Condition = "observeStolenLandsDaze";
        internal const string ProviderId = "StolenLandsFixes";
        internal const string NativeDaze = "55f14bc84d7c85446b07a1b5dd6b2b4c";
        internal const string NativeBuff = "9934fedff1b14994ea90205d189c8759";
        internal const string Marker = "a7f3c81e4b2d49a18e5c6f0d12349b71";
        internal const string OwnDaze = "2593fe97885f4a309d2057188f96cc8f";
        internal const string OwnBuff = "971797b32ba0480791a92f704744cda7";
        internal const string OwnImmunity = "bf54e5c415834e46887a2faa13b4bc74";
        internal const string OwnAi = "420c5d7d7871421181e38df3c167da0b";
        internal const string OwnEligibility = "416da3c6fcab4883992514a2988dd492";
        internal const string StagHelmet = "32c73d4df6c4f4746a748bc1f140d629";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly JObject Construction = new JObject();
        private static bool installed;
        private static int constructions;

        internal static void Install(HarmonyInstance harmony, Assembly product)
        {
            if (installed) return;
            MethodInfo build = product.GetType("KingmakerGunslinger.Blueprints.ExpandedSummoningSpecialBuilder", true).GetMethod("ConfigureLillendDaze32", Any);
            if (build == null) throw new MissingMethodException("ExpandedSummoningSpecialBuilder.ConfigureLillendDaze32");
            harmony.Patch(build, new HarmonyMethod(typeof(StolenLandsObserver).GetMethod(nameof(Before), Any)),
                new HarmonyMethod(typeof(StolenLandsObserver).GetMethod(nameof(After), Any)));
            installed = true;
        }

        private static void Before(LibraryScriptableObject library)
        {
            constructions++;
            Construction["nativeBefore"] = Spell(library, NativeDaze, Marker);
            Construction["nativeBuffBefore"] = Graph(Get(library, NativeBuff));
            Construction["providerInitializedBefore"] = ProviderInitialized();
            Construction["returned"] = false;
        }

        private static void After(LibraryScriptableObject library)
        {
            Construction["nativeAfter"] = Spell(library, NativeDaze, Marker);
            Construction["nativeBuffAfter"] = Graph(Get(library, NativeBuff));
            Construction["returned"] = true;
        }

        private static BlueprintScriptableObject Get(LibraryScriptableObject library, string guid)
        {
            BlueprintScriptableObject found;
            return library.BlueprintsByAssetId.TryGetValue(guid, out found) ? found : null;
        }

        internal static UnityModManager.ModEntry Provider()
        {
            return UnityModManager.modEntries.SingleOrDefault(entry => entry.Info != null && entry.Info.Id == ProviderId);
        }

        private static JToken ProviderInitialized()
        {
            Type patch = Provider()?.Assembly?.GetType("StolenLandsFixes.BlueprintsLoaderPatch", false);
            return patch?.GetField("_initialized", Any)?.GetValue(null) is bool value ? (JToken)value : null;
        }

        /// <summary>Changes one option of the running mod in memory and returns what it was.</summary>
        internal static bool Option(string name, bool value)
        {
            object settings = Provider().Assembly.GetType("StolenLandsFixes.Main", true).GetProperty("Settings", Any).GetValue(null, null);
            FieldInfo field = settings.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public);
            if (field == null) throw new InvalidOperationException("Stolen Lands Fixes has no option " + name);
            bool before = (bool)field.GetValue(settings);
            field.SetValue(settings, value);
            return before;
        }

        internal static JObject ProviderState()
        {
            UnityModManager.ModEntry entry = Provider();
            if (entry == null) return new JObject { ["present"] = false, ["active"] = false };
            var state = new JObject
            {
                ["present"] = true, ["enabled"] = entry.Enabled, ["active"] = entry.Active, ["loaded"] = entry.Loaded,
                ["hasAssembly"] = entry.Assembly != null, ["mvid"] = entry.Assembly?.ManifestModule.ModuleVersionId.ToString(), ["version"] = entry.Info.Version, ["initialized"] = ProviderInitialized()
            };
            object settings = entry.Assembly?.GetType("StolenLandsFixes.Main", false)?.GetProperty("Settings", Any)?.GetValue(null, null);
            if (settings != null)
            {
                var values = new JObject();
                foreach (FieldInfo field in settings.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public).Where(field => field.FieldType == typeof(bool)))
                    values[field.Name] = (bool)field.GetValue(settings);
                state["settings"] = values;
            }
            return state;
        }

        /// <summary>The final state: both spells, who blocks what, and a flat list of answers a session can require.</summary>
        internal static JObject Final(out JObject facts)
        {
            LibraryScriptableObject library = ResourcesLibrary.LibraryObject;
            JObject provider = ProviderState();
            JObject native = Spell(library, NativeDaze, Marker), own = Spell(library, OwnDaze, Marker);
            JObject nativeAgainstOwn = Spell(library, NativeDaze, OwnImmunity), ownAgainstOwn = Spell(library, OwnDaze, OwnImmunity);
            BlueprintScriptableObject marker = Get(library, Marker), helmet = Get(library, StagHelmet);
            JObject nativeBefore = Construction["nativeBefore"] as JObject;
            facts = new JObject
            {
                ["provider.active"] = provider["active"], ["provider.fixDaze"] = provider["settings"]?["FixDazeImmunity"],
                ["build.count"] = constructions, ["build.returned"] = Construction["returned"],
                ["build.nativeAlreadyFixed"] = nativeBefore == null ? null : (JToken)(bool)nativeBefore["vetoesInTargeting"],
                ["build.leftNativeUnchanged"] = Construction["nativeAfter"] == null ? null :
                    (JToken)((string)nativeBefore["sha256"] == (string)Construction["nativeAfter"]["sha256"] &&
                             (string)Construction["nativeBuffBefore"]["sha256"] == (string)Construction["nativeBuffAfter"]["sha256"]),
                ["marker.registered"] = marker is BlueprintBuff,
                ["native.marker.targeting"] = native["vetoesInTargeting"], ["native.marker.guard"] = native["guardsEffect"], ["native.marker.grants"] = native["grants"],
                ["native.own.targeting"] = nativeAgainstOwn["vetoesInTargeting"], ["native.own.guard"] = nativeAgainstOwn["guardsEffect"],
                ["own.present"] = own["present"], ["own.executables"] = own["executables"],
                ["own.marker.targeting"] = own["vetoesInTargeting"], ["own.marker.guard"] = own["guardsEffect"], ["own.marker.grants"] = own["grants"],
                ["own.own.targeting"] = ownAgainstOwn["vetoesInTargeting"],
                ["own.sharesObjectsWithNative"] = SharedObjects(Get(library, OwnDaze), Get(library, NativeDaze)).Count +
                    SharedObjects(Get(library, OwnBuff), Get(library, NativeBuff)).Count,
                ["stagHelmet.replaced"] = helmet != null && helmet.ComponentsArray.Any(component => component != null && component.GetType().Name == "StagHelmetInsightAttackBonus"),
                ["product.disposition"] = Disposition(),
                ["provider.mvid"] = provider["mvid"],
                ["provider.libraryPatches"] = LibraryPatches().Count(patch => ((string)patch["owner"]).IndexOf(ProviderId, StringComparison.OrdinalIgnoreCase) >= 0),
                // Ordinary content of this mod, and where its summons can be chosen.
                ["te.gunslingerOffered"] = Kingmaker.Blueprints.Root.BlueprintRoot.Instance.Progression.CharacterClasses.Any(one => one != null && one.AssetGuid == "abca4797366d4df0831a418eee39069a"),
                ["te.lillendOffered"] = library.GetAllBlueprints().OfType<BlueprintAbility>().Count(parent => parent.ComponentsArray != null && parent.ComponentsArray.OfType<AbilityVariants>()
                    .Any(list => list.Variants != null && list.Variants.Any(variant => variant != null && variant.name.IndexOf("Lillend", StringComparison.Ordinal) >= 0))),
                ["undead.summoning"] = string.Join(", ", new[] { "4b76d32feb089ad4499c3a1ce8e1ac27", "76a11b460be25e44ca85904d6806e5a3", "9b75cb3bd3108a24c81329a3734f2248", "43a1ea314c59c4a4eb2c193a1e17b805", "4c1556984f24e5c4282c6fcda832b7b2" }
                    .Select(guid => Get(library, guid) as BlueprintAbility).Select(one => one == null ? "missing" : one.name + " " + ((one.SpellDescriptor & Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Summoning) != 0)).ToArray()),
                ["library.identitiesOnce"] = new[] { OwnDaze, OwnBuff, OwnImmunity, OwnAi, OwnEligibility }.Count(guid =>
                    library.GetAllBlueprints().Count(blueprint => blueprint != null && blueprint.AssetGuid == guid) == 1)
            };
            return new JObject
            {
                ["provider"] = provider, ["construction"] = Construction.DeepClone(), ["facts"] = facts.DeepClone(),
                ["libraryPatches"] = LibraryPatches(), ["native"] = native, ["nativeBuff"] = Graph(Get(library, NativeBuff)),
                ["own"] = own, ["ownBuff"] = Graph(Get(library, OwnBuff)), ["ownImmunity"] = Graph(Get(library, OwnImmunity)),
                ["marker"] = marker == null ? null : Graph(marker),
                ["sharedWithNative"] = new JArray(SharedObjects(Get(library, OwnDaze), Get(library, NativeDaze)).Cast<object>().ToArray())
            };
        }

        /// <summary>What the product reports about the other mod; absent in versions before the repair.</summary>
        private static JToken Disposition()
        {
            return ProductProbes.Entry().Assembly?.GetType("KingmakerGunslinger.Summoning.StolenLandsDaze", false)?.GetProperty("Disposition", Any)?.GetValue(null, null) as string;
        }

        private static JArray LibraryPatches()
        {
            MethodInfo load = typeof(LibraryScriptableObject).GetMethod("LoadDictionary", Any);
            Patches patches = HarmonyInstance.Create("KmgLoaderCompatHarness.stolen-lands-census").GetPatchInfo(load);
            return new JArray((patches == null ? new Patch[0] : patches.Postfixes.ToArray())
                .OrderByDescending(patch => patch.priority).ThenBy(patch => patch.index)
                .Select(patch => (object)new JObject { ["owner"] = patch.owner, ["index"] = patch.index, ["priority"] = patch.priority }).ToArray());
        }

        // ---- one spell as the game will run it ----

        private static JObject Spell(LibraryScriptableObject library, string guid, string vetoGuid)
        {
            var spell = Get(library, guid) as BlueprintAbility;
            if (spell == null) return new JObject { ["present"] = false };
            AbilityEffectRunAction[] runs = spell.ComponentsArray.OfType<AbilityEffectRunAction>().ToArray();
            JObject graph = Graph(spell);
            graph["present"] = true;
            graph["executables"] = runs.Length;
            // AbilityData.CanTarget asks the cached list. It is read here without filling it: a list filled while this mod
            // builds would hide the check that Stolen Lands Fixes adds later.
            graph["vetoesInTargeting"] = Checkers(spell).OfType<AbilityTargetHasFact>().Any(check => check.Inverted && Has(check, vetoGuid));
            graph["guardsEffect"] = runs.Length == 1 && runs[0].Actions.Actions.Length == 1 && Guarded(runs[0].Actions.Actions[0], vetoGuid);
            graph["grants"] = runs.Sum(run => Applies(run.Actions).Count(apply => apply.Buff != null && apply.Buff.AssetGuid == vetoGuid));
            return graph;
        }

        private static bool Has(AbilityTargetHasFact check, string guid) => check.CheckedFacts.Any(fact => fact != null && fact.AssetGuid == guid);

        /// <summary>The action, and everything below it, is reached only past a "target does not have this buff" condition.</summary>
        private static bool Guarded(GameAction action, string guid)
        {
            var conditional = action as Conditional;
            if (conditional == null) return false;
            bool here = conditional.ConditionsChecker.Operation == Operation.And && conditional.IfFalse.Actions.Length == 0 &&
                conditional.ConditionsChecker.Conditions.OfType<ContextConditionHasBuff>().Any(condition => condition.Not && condition.Buff != null && condition.Buff.AssetGuid == guid);
            return here || conditional.IfTrue.Actions.Length == 1 && Guarded(conditional.IfTrue.Actions[0], guid);
        }

        private static IEnumerable<ContextActionApplyBuff> Applies(ActionList list)
        {
            foreach (GameAction action in list?.Actions ?? new GameAction[0])
            {
                var apply = action as ContextActionApplyBuff;
                if (apply != null) yield return apply;
                var conditional = action as Conditional;
                if (conditional != null) foreach (var inner in Applies(conditional.IfTrue).Concat(Applies(conditional.IfFalse))) yield return inner;
                var saved = action as ContextActionConditionalSaved;
                if (saved != null) foreach (var inner in Applies(saved.Failed).Concat(Applies(saved.Succeed))) yield return inner;
            }
        }

        // ---- a blueprint as a stable text ----

        /// <summary>
        /// The blueprint's serialized fields and everything they own, with other blueprints named by identity. Names of
        /// the objects are left out, since a copy is named differently and behaves the same; so are runtime caches.
        /// </summary>
        internal static JObject Graph(BlueprintScriptableObject blueprint)
        {
            if (blueprint == null) return new JObject { ["sha256"] = null };
            JToken text = Fields(blueprint, new HashSet<object>(Identity.Instance));
            using (SHA256 sha = SHA256.Create())
                return new JObject
                {
                    ["guid"] = blueprint.AssetGuid,
                    ["sha256"] = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString(Newtonsoft.Json.Formatting.None)))).Replace("-", string.Empty).ToLowerInvariant(),
                    ["graph"] = text
                };
        }

        internal static JToken Describe(object part) => Fields(part, new HashSet<object>(Identity.Instance));

        /// <summary>The target checks the spell uses, leaving its cache as it was.</summary>
        internal static IEnumerable<object> Checkers(BlueprintAbility spell)
        {
            var cached = (object[])typeof(BlueprintAbility).GetField("m_CachedTargetCheckers", Any).GetValue(spell);
            return cached ?? spell.ComponentsArray.Where(component => component is IAbilityTargetChecker).Cast<object>().ToArray();
        }

        /// <summary>
        /// Objects below the components that both blueprints own: a later change to one spell would reach the other. The
        /// nine conditions of the action panel hint are left out; every released version shares them and nothing edits them.
        /// </summary>
        internal static List<string> SharedObjects(BlueprintScriptableObject first, BlueprintScriptableObject second)
        {
            if (first == null || second == null) return new List<string>();
            var ofFirst = new HashSet<object>(Identity.Instance);
            var ofSecond = new HashSet<object>(Identity.Instance);
            foreach (BlueprintComponent component in first.ComponentsArray.Where(one => one.GetType().Name != "ActionPanelLogic")) Fields(component, ofFirst);
            foreach (BlueprintComponent component in second.ComponentsArray.Where(one => one.GetType().Name != "ActionPanelLogic")) Fields(component, ofSecond);
            ofFirst.IntersectWith(ofSecond);
            return ofFirst.Select(shared => shared.GetType().Name).OrderBy(name => name, StringComparer.Ordinal).ToList();
        }

        private static JToken Fields(object owner, HashSet<object> owned)
        {
            if (!owned.Add(owner)) return "<seen " + owner.GetType().Name + ">";
            var result = new JObject { ["$type"] = owner.GetType().Name };
            for (Type type = owner.GetType(); type != null && type != typeof(object) && type != typeof(UnityEngine.Object) && type != typeof(ScriptableObject); type = type.BaseType)
                foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .OrderBy(field => field.Name, StringComparer.Ordinal))
                {
                    bool serialized = (field.IsPublic || field.IsDefined(typeof(SerializeField), false)) && !field.IsDefined(typeof(NonSerializedAttribute), false);
                    if (!serialized || field.Name == "m_AssetGuid" || field.Name.StartsWith("m_Cached", StringComparison.Ordinal)) continue;
                    JToken value = Value(field.GetValue(owner), owned);
                    if (value != null) result[field.Name] = value;
                }
            return result;
        }

        private static JToken Value(object value, HashSet<object> owned)
        {
            if (value == null || value is UnityEngine.Object && !(UnityEngine.Object)value) return null;
            var blueprint = value as BlueprintScriptableObject;
            if (blueprint != null) return "blueprint:" + blueprint.AssetGuid;
            Type type = value.GetType();
            if (type.IsPrimitive) return JToken.FromObject(value);
            if (value is string || type.IsEnum || type == typeof(decimal)) return value.ToString();
            var list = value as IEnumerable;
            if (list != null)
            {
                if (type.IsArray && ((Array)value).Length > 0) owned.Add(value);
                return new JArray(list.Cast<object>().Select(item => (object)Value(item, owned) ?? JValue.CreateNull()).ToArray());
            }
            if (value is UnityEngine.Object && !(value is ScriptableObject)) return type.Name + ":" + ((UnityEngine.Object)value).name;
            return type.IsValueType && type.Namespace != null && type.Namespace.StartsWith("UnityEngine", StringComparison.Ordinal) ? (JToken)value.ToString() : Fields(value, owned);
        }

        private sealed class Identity : IEqualityComparer<object>
        {
            internal static readonly Identity Instance = new Identity();
            bool IEqualityComparer<object>.Equals(object x, object y) => ReferenceEquals(x, y);
            int IEqualityComparer<object>.GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}
