using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Localization;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The Toxicant / Gun Chemist combination on the installed Call of the Wild and Favored Class: its registration under
    /// faults and conflicts, the settled selector, every level through the native controller, both resources and the
    /// poison's own triggers, and a fresh-process load. The ordinary Gun Chemist scenarios also run for the combination
    /// through the "chemist" invariant.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string StackType = "KingmakerGunslinger.GunChemist.ToxicantGunChemistStack";
        private const string StackHost = "ZFavoredClass.StackingArchetypes";
        private const string StackSavedName = "GC Stack Saved";
        private const string MutagenGuid = "cee8f65448ce71c4b8b8ca13751dd8ea", PersistentMutagenGuid = "75ba281feb2b96547a3bfb12ecaff052";
        private const string PoisonWeaponAbility = "896c939512794d799e210e3b1ba96288", PoisonTouchAbility = "7ade2600a72d08ad18358be6cd467245";
        private const string PoisonWeaponBuff = "1a931c103e184393bd4e6ce0d548f3e5", PoisonResource = "9288f946de17436791200a1345ae1521";
        private const string PoisonImprovement = "a18ef0e245904e1a8bd52c6a990a3abb", PoisonSecretion = "ad791400d83d45529b4f572f5ea5c185";
        private const string ConcentrateGuid = "cb88a35b3d1d4cfba87a55fd5c748640", StickyGuid = "7f7d4a4e6ad94b5a817ca6275ac19c04",
            CelestialGuid = "b3d00f38d8034eda83673be2bc3eda02", DiscoverySelectionGuid = "cd86c437488386f438dcc9ae727ea2a6";

        private static T Asset<T>(string guid) where T : BlueprintScriptableObject
        {
            return ResourcesLibrary.TryGetBlueprint<T>(guid) ?? throw new InvalidOperationException("missing blueprint " + guid);
        }

        // ---- registration under faults and conflicts ----

        private static readonly JObject StackEvidence = new JObject();
        private static bool stackBatteryRan, stackBatteryRunning, stackRejects;
        private static string stackFault;

        internal static void InstallStackFaults(HarmonyInstance harmony)
        {
            Type stack = Product(StackType);
            Func<string, HarmonyMethod> mine = name => new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod(name, Any));
            harmony.Patch(stack.GetMethod("Register", Any), mine("StackBattery"), null);
            foreach (string step in new[] { "AddIdentity", "AddLookup", "AddRow", "Verify" })
                harmony.Patch(stack.GetMethod(step, Any), mine("StackBefore"), mine("StackAfter"));
            harmony.Patch(Product("KingmakerGunslinger.GunChemist.GunChemistBlueprints").GetMethod("SetPrivate", Any), mine("StackBefore"), null);
            StackEvidence["statusAtInstall"] = (string)ProductStatic(StackType, "Status");
        }

        /// <summary>Every patch of a method in the order Harmony holds them, with all that decides when it runs.</summary>
        private static JArray HookState(HarmonyInstance harmony, MethodBase target)
        {
            Patches patches = harmony.GetPatchedMethods().Contains(target) ? harmony.GetPatchInfo(target) : null;
            var rows = new JArray();
            if (patches == null) return rows;
            foreach (var kind in new[] { new KeyValuePair<string, IEnumerable<Patch>>("prefix", patches.Prefixes),
                new KeyValuePair<string, IEnumerable<Patch>>("postfix", patches.Postfixes), new KeyValuePair<string, IEnumerable<Patch>>("transpiler", patches.Transpilers) })
                foreach (Patch patch in kind.Value.OrderByDescending(value => value.priority).ThenBy(value => value.index))
                    rows.Add(string.Join("|", new[] { kind.Key, patch.owner, patch.patch.DeclaringType.FullName + "." + patch.patch.Name, patch.priority.ToString(),
                        string.Join(",", patch.before ?? new string[0]), string.Join(",", patch.after ?? new string[0]) }));
            return rows;
        }

        /// <summary>Takes every patch off and puts the given ones back, each for its own owner and in the given order.</summary>
        private static void SetHooks(HarmonyInstance harmony, MethodBase target, Patch[] prefixes, Patch[] postfixes)
        {
            Patches now = harmony.GetPatchedMethods().Contains(target) ? harmony.GetPatchInfo(target) : null;
            if (now != null)
            {
                if (now.Transpilers.Count != 0) throw new InvalidOperationException("a transpiler is not part of this fixture");
                foreach (Patch patch in now.Prefixes.Concat(now.Postfixes).ToArray()) harmony.Unpatch(target, patch.patch);
            }
            Func<Patch, HarmonyMethod> again = patch => new HarmonyMethod(patch.patch) { prioritiy = patch.priority, before = patch.before, after = patch.after };
            foreach (Patch patch in prefixes.OrderBy(value => value.index)) HarmonyInstance.Create(patch.owner).Patch(target, again(patch), null);
            foreach (Patch patch in postfixes.OrderBy(value => value.index)) HarmonyInstance.Create(patch.owner).Patch(target, null, again(patch));
        }

        private static void StackBefore(MethodBase __originalMethod) { StackPoint("before " + __originalMethod.Name); }
        private static void StackAfter(MethodBase __originalMethod) { StackPoint("after " + __originalMethod.Name); }

        private static void StackPoint(string point)
        {
            if (stackFault != point) return;
            stackFault = null;
            throw new InvalidOperationException("controlled " + point);
        }

        private static bool StackPredicate(ref bool __result)
        {
            if (!stackRejects) return true;
            __result = false;
            return false;
        }

        /// <summary>The exact references and contents every refused or failed attempt must leave.</summary>
        private sealed class StackState
        {
            private readonly LibraryScriptableObject library;
            private readonly BlueprintCharacterClass alchemist;
            private readonly Dictionary<string, BlueprintArchetype> lookup;
            private readonly KeyValuePair<string, BlueprintScriptableObject>[] assets;
            private readonly BlueprintScriptableObject[] all;
            private readonly BlueprintArchetype[] rows, rowContents;
            private readonly KeyValuePair<string, BlueprintArchetype>[] mapped;
            private readonly Dictionary<string, string> strings;
            private readonly BlueprintCharacterClass[] parents;

            internal StackState(LibraryScriptableObject library, BlueprintCharacterClass alchemist)
            {
                this.library = library;
                this.alchemist = alchemist;
                lookup = Lookup();
                assets = library.BlueprintsByAssetId.ToArray();
                all = library.GetAllBlueprints().ToArray();
                rows = alchemist.Archetypes;
                rowContents = rows.ToArray();
                mapped = lookup == null ? new KeyValuePair<string, BlueprintArchetype>[0] : lookup.ToArray();
                strings = new Dictionary<string, string>(LocalizationManager.CurrentPack.Strings);
                parents = rows.Select(Parent).ToArray();
            }

            /// <summary>The stored field. The game's getter would fill it.</summary>
            private static BlueprintCharacterClass Parent(BlueprintArchetype row)
            {
                return (BlueprintCharacterClass)typeof(BlueprintArchetype).GetField("m_ParentClass", Any).GetValue(row);
            }

            /// <summary>The text pack, entry by entry, apart from the pair's own new entries.</summary>
            private bool TextMatches(int added)
            {
                var now = LocalizationManager.CurrentPack.Strings;
                return now.Count == strings.Count + added && strings.All(entry => now.TryGetValue(entry.Key, out string value) && value == entry.Value) &&
                    now.Keys.Where(key => !strings.ContainsKey(key)).All(key => key.StartsWith("KMG.GunChemist.Toxicant.", StringComparison.Ordinal));
            }

            internal BlueprintArchetype[] Rows { get { return rows; } }

            internal static FieldInfo LookupField()
            {
                return AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "ZFavoredClass")
                    .GetType(StackHost, true).GetField("combined_archetypes", Any);
            }

            internal static Dictionary<string, BlueprintArchetype> Lookup()
            {
                return (Dictionary<string, BlueprintArchetype>)LookupField().GetValue(null);
            }

            internal static int Strings()
            {
                return LocalizationManager.CurrentPack.Strings.Keys.Count(key => key.StartsWith("KMG.GunChemist.Toxicant.", StringComparison.Ordinal));
            }

            private bool AssetsMatch(int added)
            {
                var now = library.BlueprintsByAssetId;
                return now.Count == assets.Length + added && assets.All(entry => now.TryGetValue(entry.Key, out var value) && ReferenceEquals(value, entry.Value)) &&
                    library.GetAllBlueprints().Count() == all.Length + added && library.GetAllBlueprints().Take(all.Length).SequenceEqual(all);
            }

            private bool ProvidersMatch()
            {
                return ReferenceEquals(alchemist.Archetypes, rows) && rows.SequenceEqual(rowContents) && rows.Select(Parent).SequenceEqual(parents) &&
                    ReferenceEquals(Lookup(), lookup) && (lookup == null || lookup.Count == mapped.Length) &&
                    mapped.All(entry => lookup.TryGetValue(entry.Key, out var value) && ReferenceEquals(value, entry.Value));
            }

            /// <summary>The finished row was taken as it is: nothing changed but the product's own reference to it.</summary>
            internal bool OnlyTaken(BlueprintArchetype row)
            {
                return AssetsMatch(0) && ProvidersMatch() && TextMatches(0) && ReferenceEquals(ProductStatic(StackType, "Pair"), row);
            }

            /// <summary>Nothing at all changed.</summary>
            internal bool Unchanged()
            {
                return AssetsMatch(0) && ProvidersMatch() && TextMatches(0) && ProductStatic(StackType, "Pair") == null &&
                    !(bool)ProductStatic(StackType, "Offered");
            }

            /// <summary>Only the hidden identity exists, for existing saves. The host and the selector are untouched.</summary>
            internal bool OnlyIdentityAdded()
            {
                return AssetsMatch(1) && ProvidersMatch() && TextMatches(2) && !(bool)ProductStatic(StackType, "Offered") &&
                    ReferenceEquals(library.BlueprintsByAssetId[ToxicantPairGuid], ProductStatic(StackType, "Pair"));
            }

            /// <summary>The fixture's own undo after an attempt that legitimately changed something.</summary>
            internal void Restore()
            {
                foreach (string key in library.BlueprintsByAssetId.Keys.Except(assets.Select(entry => entry.Key)).ToArray())
                    library.BlueprintsByAssetId.Remove(key);
                foreach (var entry in assets) library.BlueprintsByAssetId[entry.Key] = entry.Value;
                foreach (var extra in library.GetAllBlueprints().Except(all).ToArray()) library.GetAllBlueprints().Remove(extra);
                LookupField().SetValue(null, lookup);
                if (lookup != null) lookup.Clear();
                foreach (var entry in mapped) lookup.Add(entry.Key, entry.Value);
                alchemist.Archetypes = rows;
                foreach (string key in LocalizationManager.CurrentPack.Strings.Keys
                    .Where(key => key.StartsWith("KMG.GunChemist.Toxicant.", StringComparison.Ordinal)).ToArray())
                    LocalizationManager.CurrentPack.Strings.Remove(key);
                Type stack = Product(StackType);
                stack.GetProperty("Pair", Any).GetSetMethod(true).Invoke(null, new object[] { null });
                stack.GetProperty("Offered", Any).GetSetMethod(true).Invoke(null, new object[] { false });
            }
        }

        /// <summary>A marker with the host's shape and the wrong type.</summary>
        public sealed class CombineArchetypes : BlueprintComponent
        {
            public BlueprintArchetype[] archetypes = new BlueprintArchetype[0];
        }

        private static BlueprintArchetype ForeignRow(BlueprintArchetype model, string name, string guid, Type marker, params BlueprintArchetype[] members)
        {
            var row = ScriptableObject.CreateInstance<BlueprintArchetype>();
            row.name = name;
            row.LocalizedName = model.LocalizedName;
            row.LocalizedDescription = model.LocalizedDescription;
            typeof(BlueprintArchetype).GetField("m_ParentClass", Any).SetValue(row, model.GetParentClass());
            typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(row, guid);
            row.RemoveFeatures = new LevelEntry[0];
            row.AddFeatures = new[] { new LevelEntry { Level = 1, Features = new List<BlueprintFeatureBase>() } };
            var component = (BlueprintComponent)ScriptableObject.CreateInstance(marker);
            marker.GetField("archetypes", Any).SetValue(component, members);
            row.ComponentsArray = members.Where(value => value != null).SelectMany(value => value.ComponentsArray)
                .OfType<Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite>().Distinct().Cast<BlueprintComponent>()
                .Concat(new[] { component }).ToArray();
            return row;
        }

        /// <summary>
        /// Runs before the product's one real attempt, with the host and the standalone Gun Chemist settled. Every case uses
        /// the product's own Register and must leave the exact prior state. The real attempt then runs untouched.
        /// </summary>
        private static void StackBattery(object[] __args, object context, LibraryScriptableObject library, object set, bool moduleEnabled)
        {
            if (stackBatteryRan || stackBatteryRunning) return;
            stackBatteryRunning = true;
            var rows = new JArray();
            Action unhook = () => { };
            StackEvidence["cases"] = rows;
            try
            {
                var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
                var toxicant = Asset<BlueprintArchetype>(ToxicantMemberGuid);
                var chemist = Asset<BlueprintArchetype>(GunChemistArchetypeGuid);
                var grenadier = alchemist.Archetypes.First(value => value.name == "GrenadierArchetype");
                Type marker = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "ZFavoredClass")
                    .GetType(StackHost + "+CombineArchetypes", true);
                MethodInfo register = Product(StackType).GetMethod("Register", Any);
                // Text for rows another registration would have made, in place before the first snapshot.
                MethodInfo text = Product("KingmakerGunslinger.Blueprints.LocalizationService").GetMethod("Create", Any);
                var pairName = (LocalizedString)text.Invoke(null, new object[] { "KmgHarness.Stack.Name", "Toxicant / Gun Chemist", null });
                var pairText = (LocalizedString)text.Invoke(null, new object[] { "KmgHarness.Stack.Description", "Another registration's text.", null });
                // As a short translation has it.
                var shortName = (LocalizedString)text.Invoke(null, new object[] { "KmgHarness.Stack.Short.Name", "毒药师／火药炼金师", null });
                var shortText = (LocalizedString)text.Invoke(null, new object[] { "KmgHarness.Stack.Short.Description", "兼有两者之能。", null });
                var state = new StackState(library, alchemist);
                StackEvidence["rowsBefore"] = alchemist.Archetypes.Length;
                Action<BlueprintArchetype> combinedText = value =>
                {
                    value.LocalizedName = pairName;
                    value.LocalizedDescription = pairText;
                };
                Func<BlueprintArchetype> complete = () =>
                {
                    BlueprintArchetype row = ForeignRow(toxicant, ToxicantPairName, ToxicantPairGuid, marker, toxicant, chemist);
                    combinedText(row);
                    return row;
                };
                StackEvidence["waitedUpdates"] = (int)ProductStatic(StackType, "_waited");
                Func<bool, string> attempt = enabled => (string)register.Invoke(null, new[] { context, library, set, enabled });
                Action<string, string, Action, Action, bool> check = (name, expected, arrange, restore, enabled) =>
                {
                    var row = new JObject { ["case"] = name, ["expected"] = expected };
                    rows.Add(row);
                    try
                    {
                        arrange();
                        var during = new StackState(library, alchemist);
                        string status = attempt(enabled);
                        row["status"] = status;
                        bool hidden = expected.StartsWith("hidden", StringComparison.Ordinal);
                        bool taken = !hidden && expected.EndsWith(";reused", StringComparison.Ordinal);
                        row["stateHeld"] = hidden ? during.OnlyIdentityAdded() :
                            taken ? during.OnlyTaken((BlueprintArchetype)library.BlueprintsByAssetId[ToxicantPairGuid]) : during.Unchanged();
                        if (taken) during.Restore();
                        if (hidden)
                        {
                            row["reentry"] = attempt(enabled);
                            row["stateHeld"] = (bool)row["stateHeld"] && during.OnlyIdentityAdded() && (string)row["reentry"] == expected + ";reused";
                            during.Restore();
                        }
                        row["passed"] = status == expected && (bool)row["stateHeld"];
                    }
                    catch (Exception exception) { row["error"] = exception.ToString(); row["passed"] = false; }
                    finally
                    {
                        stackFault = null;
                        restore();
                        row["restored"] = state.Unchanged();
                        if (!(bool)row["restored"]) { row["passed"] = false; state.Restore(); }
                    }
                };
                Action none = () => { };

                foreach (string point in new[] { "before AddIdentity", "before SetPrivate", "after AddIdentity", "before AddLookup", "after AddLookup",
                    "before AddRow", "after AddRow", "before Verify", "after Verify" })
                {
                    string fault = point;
                    check("fault " + fault, "failed: InvalidOperationException", () => stackFault = fault, () =>
                        rows.Last["faultReached"] = stackFault == null, true);
                }

                // A foreign claim on the pair's identity is never overwritten.
                Action<BlueprintScriptableObject> enter = value =>
                {
                    library.BlueprintsByAssetId.Add(ToxicantPairGuid, value);
                    library.GetAllBlueprints().Add(value);
                };
                Action<BlueprintScriptableObject> leave = value =>
                {
                    library.BlueprintsByAssetId.Remove(ToxicantPairGuid);
                    library.GetAllBlueprints().Remove(value);
                };
                Action<string, string, BlueprintScriptableObject> occupied = (name, expected, foreign) =>
                    check(name, expected, () => enter(foreign), () => leave(foreign), true);
                occupied("foreign feature on the pair ID", "withheld: identity-occupied", ScriptableObject.CreateInstance<BlueprintFeature>());
                occupied("lookalike marker", "withheld: identity-occupied",
                    ForeignRow(toxicant, ToxicantPairName, ToxicantPairGuid, typeof(CombineArchetypes), toxicant, chemist));
                occupied("reversed members", "withheld: identity-occupied",
                    ForeignRow(toxicant, ToxicantPairName, ToxicantPairGuid, marker, chemist, toxicant));
                occupied("null member", "withheld: identity-occupied",
                    ForeignRow(toxicant, ToxicantPairName, ToxicantPairGuid, marker, toxicant, null));
                occupied("repeated member", "withheld: identity-occupied",
                    ForeignRow(toxicant, ToxicantPairName, ToxicantPairGuid, marker, toxicant, toxicant));
                occupied("third member", "withheld: identity-occupied",
                    ForeignRow(toxicant, ToxicantPairName, ToxicantPairGuid, marker, toxicant, chemist, grenadier));
                occupied("partial earlier row", "withheld: stale-entry", complete());
                BlueprintArchetype noRemovals = complete(), lateLevel = complete(), otherName = complete(), noName = complete(),
                    memberName = complete(), memberText = complete(), sameText = ForeignRow(toxicant, ToxicantPairName, ToxicantPairGuid, marker, chemist, toxicant);
                noRemovals.RemoveFeatures = null;
                lateLevel.AddFeatures = lateLevel.AddFeatures.Concat(new[] { new LevelEntry { Level = 10, Features = new List<BlueprintFeatureBase>() } }).ToArray();
                // The text depends on the language, so it never decides which row this is. It only has to say something else than
                // one member's own text.
                otherName.LocalizedName = shortName;
                otherName.LocalizedDescription = shortText;
                noName.LocalizedName = null;
                memberName.LocalizedName = toxicant.LocalizedName;
                memberText.LocalizedDescription = chemist.LocalizedDescription;
                sameText.LocalizedName = shortName;
                sameText.LocalizedDescription = shortText;
                occupied("the same short text on other members", "withheld: identity-occupied", sameText);
                StackEvidence["otherText"] = new JArray(otherName.Name, otherName.Description);
                var wanted = new Dictionary<BlueprintArchetype, string> { { otherName, "offered;reused" }, { noName, "withheld: pair-name-missing" },
                    { memberName, "withheld: pair-name-of-a-member" }, { memberText, "withheld: pair-description-of-a-member" } };
                foreach (var malformed in new[] { new KeyValuePair<string, BlueprintArchetype>("null removals", noRemovals),
                    new KeyValuePair<string, BlueprintArchetype>("an extra empty level", lateLevel),
                    new KeyValuePair<string, BlueprintArchetype>("no name", noName),
                    new KeyValuePair<string, BlueprintArchetype>("the name of one member", memberName),
                    new KeyValuePair<string, BlueprintArchetype>("the description of one member", memberText),
                    new KeyValuePair<string, BlueprintArchetype>("a short translated text", otherName) })
                    check("otherwise complete row with " + malformed.Key, wanted.TryGetValue(malformed.Value, out string expectedText) ? expectedText :
                        "withheld: identity-occupied", () =>
                    {
                        enter(malformed.Value);
                        StackState.Lookup().Add(ToxicantPairName, malformed.Value);
                        alchemist.Archetypes = state.Rows.Concat(new[] { malformed.Value }).ToArray();
                    }, () =>
                    {
                        leave(malformed.Value);
                        StackState.Lookup().Remove(ToxicantPairName);
                        alchemist.Archetypes = state.Rows;
                    }, true);
                BlueprintArchetype rival = ForeignRow(toxicant, "ForeignPair", "00000000000000000000000000000f01", marker, chemist, toxicant);
                BlueprintArchetype[] listed = alchemist.Archetypes;
                check("reversed row in the selector", "withheld: selector-conflict",
                    () => alchemist.Archetypes = listed.Concat(new[] { rival }).ToArray(), () => alchemist.Archetypes = listed, true);
                var lookup = StackState.Lookup();
                BlueprintArchetype repeated = ForeignRow(toxicant, "ForeignRepeat", "00000000000000000000000000000f02", marker, toxicant, chemist, chemist);
                typeof(BlueprintArchetype).GetField("m_ParentClass", Any).SetValue(repeated, null);
                check("both members and a repeat in the selector, without a stored parent", "withheld: selector-conflict",
                    () => alchemist.Archetypes = listed.Concat(new[] { repeated }).ToArray(), () => alchemist.Archetypes = listed, true);
                BlueprintArchetype absent = complete();
                check("complete row missing from the blueprint list", "withheld: identity-occupied",
                    () => library.BlueprintsByAssetId.Add(ToxicantPairGuid, absent), () => library.BlueprintsByAssetId.Remove(ToxicantPairGuid), true);
                BlueprintArchetype nested = ForeignRow(toxicant, "ForeignNested", "00000000000000000000000000000f04", marker,
                    listed.First(value => value.name == "GrenadierArchetypeToxicantArchetype"), chemist);
                check("both members through another combination", "withheld: selector-conflict",
                    () => alchemist.Archetypes = listed.Concat(new[] { nested }).ToArray(), () => alchemist.Archetypes = listed, true);
                check("reversed row in the host map only", "withheld: rival-claim", () => lookup.Add("ForeignPair", rival),
                    () => lookup.Remove("ForeignPair"), true);
                check("stale row in the blueprint list only", "withheld: rival-claim", () => library.GetAllBlueprints().Add(rival),
                    () => library.GetAllBlueprints().Remove(rival), true);
                check("host map name taken", "withheld: host-lookup-occupied", () => lookup.Add(ToxicantPairName, rival),
                    () => lookup.Remove(ToxicantPairName), true);

                // Host and member readiness.
                check("host map missing", "withheld: host-lookup-missing", () => StackState.LookupField().SetValue(null, null),
                    () => StackState.LookupField().SetValue(null, lookup), true);
                check("host map empty", "withheld: no-verified-alchemist-combination",
                    () => StackState.LookupField().SetValue(null, new Dictionary<string, BlueprintArchetype>()),
                    () => StackState.LookupField().SetValue(null, lookup), true);
                check("Toxicant missing", "withheld: ToxicantArchetype-missing", () => library.BlueprintsByAssetId.Remove(ToxicantMemberGuid),
                    () => library.BlueprintsByAssetId.Add(ToxicantMemberGuid, toxicant), true);
                BlueprintArchetype replacement = UnityEngine.Object.Instantiate(chemist);
                check("Gun Chemist replaced in the library", "withheld: KMG_GunChemist_Archetype-replaced",
                    () => library.BlueprintsByAssetId[GunChemistArchetypeGuid] = replacement,
                    () => library.BlueprintsByAssetId[GunChemistArchetypeGuid] = chemist, true);
                BlueprintArchetype unfinished = listed.Last(value => value.name == "ChirurgeonArchetypeToxicantArchetype");
                check("host stopped before its last Toxicant combination", "hidden: host-combinations-incomplete", () =>
                {
                    lookup.Remove(unfinished.name);
                    alchemist.Archetypes = listed.Where(value => value != unfinished).ToArray();
                }, () =>
                {
                    lookup.Remove(unfinished.name);
                    lookup.Add(unfinished.name, unfinished);
                    alchemist.Archetypes = listed;
                }, true);
                var asking = Asset<BlueprintFeatureSelection>("cd86c437488386f438dcc9ae727ea2a6").AllFeatures.SelectMany(value =>
                    value.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteArchetypeLevel>())
                    .Where(value => value.Archetype == toxicant).ToArray();
                StackEvidence["toxicantDiscoveryPrerequisites"] = asking.Length;
                BlueprintArchetype twin = UnityEngine.Object.Instantiate(toxicant);
                typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(twin, ToxicantMemberGuid);
                check("discoveries that ask for another Toxicant object", "hidden: ToxicantArchetype-replaced",
                    () => asking[0].Archetype = twin, () => asking[0].Archetype = toxicant, true);
                LevelEntry[] unrelated = grenadier.RemoveFeatures;
                check("an unrelated archetype the host cannot compare", "hidden: offer-check-NullReferenceException",
                    () => grenadier.RemoveFeatures = null, () => grenadier.RemoveFeatures = unrelated, true);
                HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.Stack");
                MethodInfo target = typeof(UnitProgressionData).GetMethod("AddArchetype", Any);
                Patch[] prefixes = harmony.GetPatchInfo(target).Prefixes.ToArray(), postfixes = harmony.GetPatchInfo(target).Postfixes.ToArray();
                MethodInfo hook = postfixes.Select(value => value.patch)
                    .Single(value => value.DeclaringType.FullName == StackHost + "+ProgressionData__AddArchetype__Patch");
                JArray hooked = HookState(harmony, target);
                StackEvidence["hooks"] = hooked;
                Action rehook = () => SetHooks(harmony, target, prefixes, postfixes);
                check("host postfix missing", "withheld: host-hook-not-installed", () => harmony.Unpatch(target, hook), rehook, true);
                check("host postfix under another owner", "withheld: host-hook-owner=KmgLoaderCompatHarness.Stack", () =>
                {
                    harmony.Unpatch(target, hook);
                    harmony.Patch(target, null, new HarmonyMethod(hook));
                }, rehook, true);
                check("host postfix twice", "withheld: host-hook-count=2", () => harmony.Patch(target, null, new HarmonyMethod(hook)), rehook, true);
                check("host postfix as a prefix", "withheld: host-hook-role", () =>
                {
                    harmony.Unpatch(target, hook);
                    HarmonyInstance.Create("ZFavoredClass").Patch(target, new HarmonyMethod(hook), null);
                }, rehook, true);
                StackEvidence["hooksAfter"] = HookState(harmony, target);
                StackEvidence["hookRestored"] = JToken.DeepEquals(hooked, HookState(harmony, target));

                // Refusals of the offer keep only the identity that existing saves resolve.
                MethodInfo accepts = marker.DeclaringType.GetMethod("canCombineArchetypes", Any);
                JArray accepting = HookState(harmony, accepts);
                harmony.Patch(accepts, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("StackPredicate", Any)), null);
                unhook = () =>
                {
                    harmony.Unpatch(accepts, typeof(DeedLifecycleProbe).GetMethod("StackPredicate", Any));
                    StackEvidence["predicateHooks"] = HookState(harmony, accepts);
                    StackEvidence["predicateRestored"] = JToken.DeepEquals(accepting, HookState(harmony, accepts));
                };
                check("host refuses the pair", "hidden: host-refused", () => stackRejects = true, () => stackRejects = false, true);
                check("Gunslinger module off", "hidden: gunslinger-module-disabled", none, none, false);
                LevelEntry[] grants = toxicant.AddFeatures;
                check("Toxicant without its grants", "hidden: ToxicantArchetype-grants", () => toxicant.AddFeatures = new LevelEntry[0],
                    () => toxicant.AddFeatures = grants, true);
                LevelEntry[] own = chemist.AddFeatures;
                check("Gun Chemist without its grants", "hidden: KMG_GunChemist_Archetype-grants", () => chemist.AddFeatures = new LevelEntry[0],
                    () => chemist.AddFeatures = own, true);
                var nameless = ScriptableObject.CreateInstance<BlueprintFeature>();
                check("an extra grant without an ID, module off", "hidden: gunslinger-module-disabled", () => toxicant.AddFeatures = grants.Concat(new[] {
                    new LevelEntry { Level = 4, Features = new List<BlueprintFeatureBase> { nameless } } }).ToArray(), () => toxicant.AddFeatures = grants, false);
                check("Toxicant with a caster change", "hidden: ToxicantArchetype-unsupported=caster", () => toxicant.ChangeCasterType = true,
                    () => toxicant.ChangeCasterType = false, true);
                check("the same with the module off", "hidden: gunslinger-module-disabled", () => toxicant.ChangeCasterType = true,
                    () => toxicant.ChangeCasterType = false, false);
                LevelEntry[] progression = alchemist.Progression.LevelEntries;
                check("mutagen moved to level 2", "hidden: class-progression-differs=1:" + MutagenGuid, () => alchemist.Progression.LevelEntries =
                    progression.Select(entry => new LevelEntry { Level = entry.Level, Features = entry.Features.Where(value => value.AssetGuid != MutagenGuid)
                        .Concat(entry.Level == 2 ? new BlueprintFeatureBase[] { Asset<BlueprintFeature>(MutagenGuid) } : new BlueprintFeatureBase[0]).ToList() }).ToArray(),
                    () => alchemist.Progression.LevelEntries = progression, true);
                var copy = UnityEngine.Object.Instantiate(Asset<BlueprintFeature>(MutagenGuid));
                check("mutagen replaced by an equal object", "hidden: class-progression-differs=1:" + MutagenGuid, () => alchemist.Progression.LevelEntries =
                    progression.Select(entry => new LevelEntry { Level = entry.Level, Features = entry.Features.Select(value =>
                        value.AssetGuid == MutagenGuid ? copy : value).ToList() }).ToArray(), () => alchemist.Progression.LevelEntries = progression, true);
                LevelEntry[] trade = toxicant.RemoveFeatures;
                check("duplicated level row", "hidden: ToxicantArchetype-trade", () => toxicant.RemoveFeatures = trade.Concat(trade.Take(1)).ToArray(),
                    () => toxicant.RemoveFeatures = trade, true);
                check("shared removal", "hidden: shared-removal=2:" + PoisonResistanceGuid, () => toxicant.RemoveFeatures = trade.Concat(new[] {
                    new LevelEntry { Level = 2, Features = new List<BlueprintFeatureBase> { Asset<BlueprintFeature>(PoisonResistanceGuid) } } }).ToArray(),
                    () => toxicant.RemoveFeatures = trade, true);

                // A complete row that another registration already added is used as it is.
                BlueprintArchetype existing = complete();
                var reuse = new JObject { ["case"] = "existing valid pair" };
                rows.Add(reuse);
                enter(existing);
                lookup.Add(ToxicantPairName, existing);
                alchemist.Archetypes = listed.Concat(new[] { existing }).ToArray();
                BlueprintArchetype[] kept = alchemist.Archetypes;
                reuse["status"] = attempt(true);
                reuse["passed"] = (string)reuse["status"] == "offered;reused" && ReferenceEquals(alchemist.Archetypes, kept) &&
                    ReferenceEquals(ProductStatic(StackType, "Pair"), existing) && StackState.Strings() == 0;
                state.Restore();

                // A trailing row that only looks like a combination keeps the end. The pair goes after the host's last one.
                BlueprintArchetype trailing = ForeignRow(toxicant, "ForeignTrailing", "00000000000000000000000000000f03", marker, chemist, grenadier);
                var placed = new JObject { ["case"] = "unverified trailing row" };
                rows.Add(placed);
                alchemist.Archetypes = listed.Concat(new[] { trailing }).ToArray();
                placed["status"] = attempt(true);
                placed["tail"] = new JArray(alchemist.Archetypes.Skip(listed.Length - 1).Select(value => value.name));
                placed["passed"] = (string)placed["status"] == "offered" && ((JArray)placed["tail"]).Values<string>().SequenceEqual(
                    new[] { listed.Last().name, ToxicantPairName, "ForeignTrailing" });
                state.Restore();
                StackEvidence["cleanBeforeRealAttempt"] = state.Unchanged();
            }
            catch (Exception exception) { StackEvidence["error"] = exception.ToString(); }
            finally
            {
                stackBatteryRunning = false; stackBatteryRan = true; stackFault = null; stackRejects = false;
                try { unhook(); }
                catch (Exception exception) { StackEvidence["error"] = exception.ToString(); }
            }
        }

        private IEnumerator<object> GunChemistStackPublication()
        {
            Record["stackPublication"] = StackEvidence;
            var library = (LibraryScriptableObject)ProductStatic(Bootstrap, "Library");
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var cases = StackEvidence["cases"] as JArray ?? new JArray();
            Expect(StackEvidence["error"] == null && (string)StackEvidence["statusAtInstall"] == "pending" && cases.Count == 54 &&
                cases.All(row => (bool?)row["passed"] == true && (bool?)row["faultReached"] != false), "a stacking fault or conflict case failed: " +
                string.Join(", ", cases.Where(row => (bool?)row["passed"] != true).Select(row => (string)row["case"])));
            Expect((bool?)StackEvidence["cleanBeforeRealAttempt"] == true && (bool?)StackEvidence["hookRestored"] == true &&
                (bool?)StackEvidence["predicateRestored"] == true, "the battery did not restore its fixture");
            StackEvidence["finalStatus"] = (string)ProductStatic(StackType, "Status");
            Expect((string)StackEvidence["finalStatus"] == "offered", "the real registration after the battery");
            // A second pass finds the complete row and changes nothing.
            BlueprintArchetype[] rows = alchemist.Archetypes;
            int assets = library.BlueprintsByAssetId.Count, mapped = StackState.Lookup().Count, strings = StackState.Strings();
            object pair = ProductStatic(StackType, "Pair");
            StackEvidence["secondPass"] = (string)Product(StackType).GetMethod("Register", Any).Invoke(null, new[] {
                ProductStatic(StackType, "_context"), library, ProductStatic(StackType, "_set"), true });
            StackEvidence["rowsAfter"] = rows.Length;
            Expect((string)StackEvidence["secondPass"] == "offered;reused" && ReferenceEquals(alchemist.Archetypes, rows) &&
                library.BlueprintsByAssetId.Count == assets && StackState.Lookup().Count == mapped && strings == 2 && StackState.Strings() == 2 &&
                ReferenceEquals(ProductStatic(StackType, "Pair"), pair) && rows.Length == (int)StackEvidence["rowsBefore"] + 1, "a second pass changed the result");
            ProveStackRow(StackEvidence);
            yield break;
        }

        // ---- the settled selector ----

        /// <summary>The registered row in the host's own shape, resolved by exact identity.</summary>
        private void ProveStackRow(JObject rows)
        {
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var pair = Asset<BlueprintArchetype>(ToxicantPairGuid);
            var other = alchemist.Archetypes.First(value => value.name == "GrenadierArchetypeToxicantArchetype");
            Func<BlueprintArchetype, JObject> shape = value => new JObject {
                ["name"] = value.name, ["display"] = value.Name, ["description"] = value.Description, ["icon"] = value.Icon != null,
                ["parent"] = value.GetParentClass().AssetGuid, ["listed"] = alchemist.Archetypes.Count(x => ReferenceEquals(x, value)),
                ["mapped"] = StackState.Lookup().TryGetValue(value.name, out var listed) && ReferenceEquals(listed, value),
                ["removes"] = value.RemoveFeatures.Sum(entry => entry.Features.Count), ["adds"] = value.AddFeatures.Sum(entry => entry.Features.Count),
                ["addRows"] = new JArray(value.AddFeatures.Select(entry => entry.Level)),
                ["components"] = new JArray(value.ComponentsArray.Select(component => component.GetType().FullName)),
                ["casting"] = new JArray(value.IsArcaneCaster, value.IsDivineCaster, value.ChangeCasterType) };
            JObject own = shape(pair), native = shape(other);
            rows["pairRow"] = own;
            rows["nativeRow"] = native;
            foreach (string key in new[] { "icon", "parent", "listed", "mapped", "removes", "adds", "addRows", "casting" })
                Expect(JToken.DeepEquals(own[key], native[key]), "the pair's " + key + " differs from the host's own combination");
            // The members' own names in the language and build of this run, and a description of neither.
            string first = Asset<BlueprintArchetype>(ToxicantMemberGuid).Name, second = Asset<BlueprintArchetype>(GunChemistArchetypeGuid).Name;
            rows["memberNames"] = new JArray(first, second);
            Expect(first.Length > 0 && second.Length > 0 && (string)own["display"] == first + " / " + second && ((string)own["description"]).Trim().Length > 0 &&
                (string)own["description"] != Asset<BlueprintArchetype>(ToxicantMemberGuid).Description &&
                (string)own["description"] != Asset<BlueprintArchetype>(GunChemistArchetypeGuid).Description, "the pair's displayed text: " + own["display"]);
        }

        /// <summary>The settled selector on one mod profile, for the independent list checker. "expect" names the outcome.</summary>
        private IEnumerator<object> GunChemistStackRoster()
        {
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var rows = new JObject();
            Record["graph"] = rows;
            var entries = UnityModManagerNet.UnityModManager.modEntries.Where(entry => entry.Active).ToArray();
            rows["mods"] = new JArray(entries.Select(entry => entry.Info.Id + "@" + entry.Info.Version));
            Type stack = Product(Bootstrap).Assembly.GetType(StackType, false);
            string status = stack == null ? "absent" : (string)ProductStatic(StackType, "Status");
            string expected = ids["expect"];
            bool offered = expected == "offered";
            ObserveProfile(rows, alchemist, entries.Any(entry => entry.Info.Id == "ZFavoredClass"));
            rows["stackStatus"] = status;
            rows["displayNames"] = new JArray(alchemist.Archetypes.Select(value => value.Name));
            rows["identityRegistered"] = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(ToxicantPairGuid) != null;
            Expect(status == expected, "stacking status " + status);
            Expect((bool)rows["identityRegistered"] == (offered || expected.StartsWith("hidden", StringComparison.Ordinal)), "pair identity registration");
            Expect(alchemist.Archetypes.Count(value => value.AssetGuid == ToxicantPairGuid) == (offered ? 1 : 0), "pair publication");
            if (offered)
            {
                Expect((bool)rows["orderMatched"], "the settled order");
                ProveStackRow(rows);
            }
            yield break;
        }

        // ---- levels ----

        /// <summary>
        /// Every fixed class feature the base Alchemist or either member names, against the ranks the unit owns. A member's
        /// removal at a level takes that level's base entry away, and its additions are added.
        /// </summary>
        private void CheckGrants(UnitEntityData unit, BlueprintArchetype[] members, int level, JObject row)
        {
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var wrong = new JArray();
            row["wrongRanks"] = wrong;
            Func<IEnumerable<LevelEntry>, IEnumerable<KeyValuePair<int, BlueprintFeature>>> flat = entries => entries.SelectMany(entry =>
                entry.Features.OfType<BlueprintFeature>().Where(value => !(value is BlueprintFeatureSelection) && !(value is BlueprintProgression))
                    .Select(value => new KeyValuePair<int, BlueprintFeature>(entry.Level, value)));
            var removed = members.SelectMany(member => flat(member.RemoveFeatures)).ToList();
            var expected = flat(alchemist.Progression.LevelEntries).Where(entry => !removed.Contains(entry))
                .Concat(members.SelectMany(member => flat(member.AddFeatures))).Where(entry => entry.Key <= level).ToList();
            var tracked = expected.Concat(removed).Select(entry => entry.Value).Concat(flat(Asset<BlueprintArchetype>(ToxicantMemberGuid).AddFeatures)
                .Concat(flat(Asset<BlueprintArchetype>(GunChemistArchetypeGuid).AddFeatures)).Select(entry => entry.Value)).Distinct().ToArray();
            foreach (var feature in tracked)
            {
                int wanted = Math.Min(expected.Count(entry => entry.Value == feature), Math.Max(1, feature.Ranks));
                int actual = unit.Descriptor.Progression.Features.GetRank(feature);
                if (wanted != actual) wrong.Add(feature.name + ": " + actual + " instead of " + wanted);
            }
            row["trackedFeatures"] = tracked.Length;
            Expect(tracked.Length > 5 && wrong.Count == 0, "level " + level + " grants: " + string.Join(", ", wrong.Values<string>()));
        }

        private JObject DescribeStack(UnitEntityData unit)
        {
            UnitDescriptor d = unit.Descriptor;
            JObject row = DescribeLifecycle(unit);
            var data = d.Progression.GetClassData(Asset<BlueprintCharacterClass>(AlchemistClassGuid));
            var pool = Asset<BlueprintAbilityResource>(PoisonResource);
            row["archetypes"] = new JArray(data == null ? new string[0] : data.Archetypes.Select(value => value.AssetGuid).ToArray());
            row["secretion"] = HasGuid(unit, PoisonSecretion);
            row["mutagen"] = HasGuid(unit, MutagenGuid);
            row["persistentMutagen"] = HasGuid(unit, PersistentMutagenGuid);
            row["poisonMax"] = pool.GetMaxAmount(d);
            row["poisonLeft"] = d.Resources.GetResourceAmount(pool);
            row["bombPool"] = d.Resources.ContainsResource(Asset<BlueprintAbilityResource>("1633025edc9d53f4691481b48248edd7"));
            row["improvements"] = new JArray(Asset<BlueprintFeatureSelection>(PoisonImprovement).AllFeatures
                .Where(value => d.HasFact(value)).Select(value => value.name));
            row["features"] = new JArray(d.Progression.Features.Enumerable.Select(value => value.Blueprint.AssetGuid + "#" + value.GetRank())
                .OrderBy(value => value, StringComparer.Ordinal));
            var coat = d.Abilities.GetAbility(Asset<BlueprintAbility>(PoisonWeaponAbility));
            row["coatingAction"] = coat == null ? null : coat.Data.ActionType.ToString();
            return row;
        }

        private static bool OwnsPair(JToken row)
        {
            return ((JArray)row["archetypes"]).Values<string>().OrderBy(value => value, StringComparer.Ordinal).SequenceEqual(
                new[] { ToxicantPairGuid, GunChemistArchetypeGuid, ToxicantMemberGuid }.OrderBy(value => value, StringComparer.Ordinal));
        }

        private void CheckStackLevel(UnitEntityData unit, int level, JObject row)
        {
            JObject state = DescribeStack(unit);
            row["state"] = state;
            CheckGrants(unit, new[] { Asset<BlueprintArchetype>(ToxicantMemberGuid), Asset<BlueprintArchetype>(GunChemistArchetypeGuid) }, level, row);
            Expect(OwnsPair(state), "level " + level + ": the class data does not hold the row and both members exactly once");
            Expect((bool)state["ordnance"] && (bool)state["gunsmith"] && (bool)state["gunsmithing"] && (bool)state["secretion"] && !(bool)state["mutagen"] &&
                !(bool)state["persistentMutagen"] && !(bool)state["bombs"] && !(bool)state["bombAbility"] && !(bool)state["bombPool"] &&
                !(bool)state["throwAnything"] && !(bool)state["poisonResistance"] && !(bool)state["poisonImmunity"] && !(bool)state["classGrit"],
                "level " + level + ": a member feature is missing or a traded feature remains");
            Expect((int)state["savantRank"] == (level + 1) / 3 && ((JArray)state["improvements"]).Count == level / 3,
                "level " + level + ": Cartridge Savant ranks or poison improvements");
            Expect((string)state["coatingAction"] == (level >= 6 ? "Swift" : level >= 3 ? "Move" : "Standard"),
                "level " + level + ": weapon poisoning action " + state["coatingAction"]);
        }

        private IEnumerator<object> GunChemistStackLevels()
        {
            Game.Instance.IsPaused = true;
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var pair = Asset<BlueprintArchetype>(ToxicantPairGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var repeat = (BlueprintFeatureSelection)Member(set, "RepeatFire");
            var fast = (BlueprintFeature)Member(set, "FastOrdnance");
            var converted = ((IDictionary)Member(set, "ConversionFeatures")).Values.Cast<BlueprintFeature>().ToArray();
            var cartridges = Cartridges();
            var kit = (Kingmaker.Blueprints.Items.BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            var rows = new JObject();
            Record["stackLevels"] = rows;

            // Cancelled creation leaves nothing behind.
            UnitEntityData unit = StarterCompanion(Near(2f, 0f));
            long grants = Counter(StarterTransactionType, "Grants");
            int inventory = Game.Instance.Player.Inventory.Items.Sum(item => item.Count);
            var cancelled = new JObject();
            rows["cancelledCreation"] = cancelled;
            LevelWith(unit, alchemist, 1, new Pick[0], cancelled, false, pair, true, true);
            Expect((bool)cancelled["cancelled"] && unit.Descriptor.Progression.CharacterLevel == 0 &&
                Game.Instance.Player.Inventory.Items.Sum(item => item.Count) == inventory &&
                Counter(StarterTransactionType, "Grants") == grants, "a cancelled creation changed the character or granted a starter");

            using (var ammo = new AmmunitionScope())
            {
                Func<JObject> stock = () => LifecycleStock(kit, ammo, (Kingmaker.Blueprints.Items.BlueprintItem)Member(cartridges, "Flare"),
                    (Kingmaker.Blueprints.Items.BlueprintItem)Member(cartridges, "DragonsBreath"));
                JObject before = stock();
                var levels = new JArray();
                rows["levels"] = levels;
                var wanted = new Dictionary<int, string> { { 2, ConcentrateGuid }, { 6, StickyGuid }, { 8, CelestialGuid }, { 10, fast.AssetGuid } };
                for (int level = 1; level <= 20; level++)
                {
                    var row = new JObject { ["level"] = level };
                    levels.Add(row);
                    Pick[] picks = wanted.TryGetValue(level, out string discovery) ? new[] { new Pick(DiscoverySelectionGuid, discovery) } :
                        level == 4 ? converted.Take(1).Select(value => new Pick(DiscoverySelectionGuid, value.AssetGuid)).ToArray() : new Pick[0];
                    LevelWith(unit, alchemist, level, picks, row, false, level == 1 ? pair : null, false, true);
                    if (level == 1) unit.Descriptor.Stats.Intelligence.BaseValue = 18;
                    Expect((bool)row["nativeLevelUpComplete"] && !row["unselectedSelectionsWithChoices"].Any() &&
                        row["picks"].All(pick => (bool)pick["offered"] && (bool)pick["selected"]), "level " + level + ": a choice was refused or left open");
                    // Each selection the merged progression names was offered once and filled.
                    var chosen = row["automaticPicks"].Select(pick => (string)pick["selection"])
                        .Concat(row["picks"].Select(pick => Asset<BlueprintFeatureSelection>((string)pick["selection"]).name)).ToList();
                    row["filled"] = new JArray(chosen);
                    var members = new[] { Asset<BlueprintArchetype>(ToxicantMemberGuid), Asset<BlueprintArchetype>(GunChemistArchetypeGuid) };
                    var entries = alchemist.Progression.LevelEntries.Concat(members.SelectMany(member => member.AddFeatures))
                        .Where(entry => entry.Level == level).SelectMany(entry => entry.Features).OfType<BlueprintFeatureSelection>().GroupBy(value => value.name);
                    foreach (var group in entries)
                        Expect(chosen.Count(name => name == group.Key) == group.Count(), "level " + level + ": " + group.Key + " filled " +
                            chosen.Count(name => name == group.Key) + " times instead of " + group.Count());
                    if (level == 6)
                        Expect(new[] { repeat.name, "DiscoverySelection", Asset<BlueprintFeatureSelection>(PoisonImprovement).name }
                            .All(name => chosen.Count(value => value == name) == 1), "level 6: Repeat Fire, Discovery and the poison improvement");
                    CheckStackLevel(unit, level, row);
                    yield return null;
                }
                rows["starter"] = new JObject { ["grants"] = Counter(StarterTransactionType, "Grants") - grants, ["held"] = StarterCount(unit),
                    ["stock"] = StockDelta(before, stock()) };
                Expect((long)rows["starter"]["grants"] == 1 && (int)rows["starter"]["held"] == 1 && (int)rows["starter"]["stock"]["kit"] == 1 &&
                    (int)rows["starter"]["stock"]["powder"] == 20 && (int)rows["starter"]["stock"]["balls"] == 20, "exactly one starter entitlement");
            }
            RemoveWitness(unit);

            // The same calculation for the base class, each member and an existing host combination.
            var controls = new JObject();
            rows["controls"] = controls;
            foreach (var archetype in new[] { null, Asset<BlueprintArchetype>(ToxicantMemberGuid), Asset<BlueprintArchetype>(GunChemistArchetypeGuid),
                alchemist.Archetypes.First(value => value.name == "GrenadierArchetypeToxicantArchetype"), pair })
            {
                var row = new JObject();
                controls[archetype == null ? "base" : archetype.name] = row;
                UnitEntityData control = SpawnFriendly("Control" + controls.Count, Near(-2f, 2f));
                control.Descriptor.Stats.Intelligence.BaseValue = 18;
                Level(control, alchemist, archetype, 20);
                var members = control.Descriptor.Progression.GetClassData(alchemist).Archetypes.ToArray();
                row["archetypes"] = new JArray(members.Select(value => value.name));
                CheckGrants(control, members, 20, row);
                RemoveWitness(control);
                yield return null;
            }
        }

        // ---- both resources and the poison's own triggers ----

        private static int Poison(UnitEntityData unit)
        {
            return unit.Descriptor.Resources.GetResourceAmount(Asset<BlueprintAbilityResource>(PoisonResource));
        }

        private static Buff[] PoisonOn(UnitEntityData unit)
        {
            return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => buff.Blueprint.name == "ToxicantPoisonBuff" ||
                buff.Blueprint.name == "CelestialPoisonBuff").ToArray();
        }

        private static bool Coated(UnitEntityData unit)
        {
            return unit.Descriptor.HasFact(Asset<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(PoisonWeaponBuff));
        }

        /// <summary>A real ability command, to its end.</summary>
        private IEnumerable<object> UsePoison(UnitEntityData unit, string ability, UnitEntityData target, JObject row)
        {
            Ability fact = unit.Descriptor.Abilities.GetAbility(Asset<BlueprintAbility>(ability));
            row["granted"] = fact != null;
            if (fact == null) { findings.Add("missing poison ability " + ability); yield break; }
            row["available"] = fact.Data.IsAvailableForCast;
            row["action"] = fact.Data.ActionType.ToString();
            int poison = Poison(unit), uses = Uses(unit);
            unit.CombatState.Cooldown.StandardAction = unit.CombatState.Cooldown.MoveAction = unit.CombatState.Cooldown.SwiftAction = 0f;
            unit.Commands.InterruptAll(true);
            var command = new UnitUseAbility(fact.Data, new TargetWrapper(target));
            command.IgnoreCooldown(null);
            Game.Instance.IsPaused = false;
            unit.Commands.Run(command);
            float started = Time.realtimeSinceStartup;
            yield return Until("the poison command", () => command.IsFinished || Time.realtimeSinceStartup > started + 10f, 60);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            row["result"] = command.Result.ToString();
            row["poisonSpent"] = poison - Poison(unit);
            row["ordnanceSpent"] = uses - Uses(unit);
            row["coated"] = Coated(unit);
        }

        /// <summary>Coats the weapon if asked, fires once and reads the poison on every target.</summary>
        private IEnumerable<object> PoisonShot(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon, bool firearm, bool infused,
            bool coat, bool miss, JObject rows, string name)
        {
            var row = new JObject { ["case"] = name };
            rows[name] = row;
            Game.Instance.IsPaused = false;
            yield return GameSeconds(6.5);
            foreach (var buff in PoisonOn(target)) buff.Remove();
            shooter.Descriptor.Resources.Restore(Asset<BlueprintAbilityResource>(PoisonResource));
            if (firearm && Game.Instance.Player.Inventory.Count(Ammo("BlackPowder")) < 5) Game.Instance.Player.Inventory.Add(Ammo("BlackPowder"), 20);
            if (firearm && Game.Instance.Player.Inventory.Count(Ammo("LeadBall")) < 5) Game.Instance.Player.Inventory.Add(Ammo("LeadBall"), 20);
            if (coat)
            {
                var coating = new JObject();
                row["coating"] = coating;
                foreach (object wait in UsePoison(shooter, PoisonWeaponAbility, shooter, coating)) yield return wait;
                Expect((int)coating["poisonSpent"] == 1 && (int)coating["ordnanceSpent"] == 0 && (bool)coating["coated"],
                    name + ": coating did not spend exactly one poison use");
            }
            var pool = (BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource");
            shooter.Stats.AdditionalAttackBonus.BaseValue = miss ? -100 : 100;
            int poison = Poison(shooter), before = 0;
            if (firearm)
            {
                foreach (object wait in DeliveryShot(shooter, target, weapon, pool, Toggle(shooter), infused, miss ? 10 : 15, row)) yield return wait;
                before = infused ? pool.GetMaxAmount(shooter.Descriptor) : 0;
            }
            else
            {
                int shots = observer.Shots.Count, damage = target.Descriptor.Damage;
                shooter.CombatState.Cooldown.StandardAction = 0f;
                shooter.Commands.InterruptAll(true);
                QueueNatural(15);
                var order = new UnitAttack(target) { IsSingleAttack = true };
                order.IgnoreCooldown(null);
                shooter.Commands.Run(order);
                float started = Time.realtimeSinceStartup;
                yield return Until("the bow shot", () => order.IsFinished || Time.realtimeSinceStartup > started + 8f, 60);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(1.5);
                CancelNatural();
                row["attackRolls"] = observer.Shots.Skip(shots).Count(shot => shot.Key.Initiator == shooter);
                row["actualRolls"] = new JArray(observer.Shots.Skip(shots).Where(shot => shot.Key.Initiator == shooter)
                    .Select(shot => new JObject { ["hit"] = shot.Key.IsHit, ["attackType"] = shot.Key.AttackType.ToString() }));
                row["damageTaken"] = target.Descriptor.Damage - damage;
            }
            shooter.Stats.AdditionalAttackBonus.BaseValue = 100;
            row["weaponAttackType"] = weapon.Blueprint.AttackType.ToString();
            row["poisonSpentByShot"] = poison - Poison(shooter);
            if (infused) row["ordnanceSpent"] = before - Uses(shooter);
            row["coatedAfter"] = Coated(shooter);
            Buff[] applied = PoisonOn(target);
            row["poisonBuffs"] = applied.Length;
            row["poisonDc"] = applied.Length == 0 ? null : (JToken)applied[0].Context.Params.DC;
            Expect((int)row["attackRolls"] == 1 && (bool)row["actualRolls"][0]["hit"] == !miss, name + ": the fixture did not produce one " + (miss ? "miss" : "hit"));
            Expect((int)row["poisonSpentByShot"] == 0, name + ": the shot itself spent a poison use");
        }

        private IEnumerator<object> GunChemistStackPoison()
        {
            Game.Instance.IsPaused = true;
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var pool = (BlueprintAbilityResource)Member(set, "Resource");
            var rows = new JObject();
            Record["stackPoison"] = rows;
            var bow = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value.Category == WeaponCategory.Longbow && value.name == "StandardLongbow")
                .OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            foreach (bool combined in new[] { false, true })
            {
                var view = new JObject();
                rows[combined ? "pair" : "toxicant"] = view;
                UnitEntityData unit = PersistentWitness(Near(3f, combined ? 2f : -2f));
                unit.Descriptor.Stats.Intelligence.BaseValue = 18;
                unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(unit, alchemist, Asset<BlueprintArchetype>(combined ? ToxicantPairGuid : ToxicantMemberGuid), 8);
                // Leveling in one step leaves the poison pool as Call of the Wild's own grant fills it, so rest first.
                view["beforeRest"] = new JObject { ["poison"] = Poison(unit), ["ordnance"] = combined ? Uses(unit) : 0 };
                RestController.ApplyRest(unit.Descriptor);
                view["pools"] = new JObject { ["poison"] = Poison(unit), ["poisonMax"] = Asset<BlueprintAbilityResource>(PoisonResource).GetMaxAmount(unit.Descriptor),
                    ["ordnance"] = combined ? Uses(unit) : 0, ["ordnanceMax"] = combined ? pool.GetMaxAmount(unit.Descriptor) : 0 };
                Expect((int)view["pools"]["poisonMax"] == 12 && (int)view["pools"]["ordnanceMax"] == (combined ? 12 : 0) &&
                    (int)view["pools"]["poison"] == 12 && (int)view["pools"]["ordnance"] == (combined ? 12 : 0), "level 8 with Intelligence 18 pools");
                // The plain Toxicant control takes a Gunslinger level for permission to fire. The pair must already have it.
                if (!combined) LevelFrom(unit, Asset<BlueprintCharacterClass>(ids["class"]), null, 1, false);
                unit.IsBrainActive = false;
                observer.Shooters.Add(unit);
                UnitEntityData target = Dummy(unit, unit.Position + unit.OrientationDirection * 5f);
                UnitEntityData adjacent = Dummy(unit, target.Position + new Vector3(1.2f, 0f, 0f));
                foreach (var victim in new[] { target, adjacent }) victim.Descriptor.Stats.SaveFortitude.BaseValue = -100;
                var held = new ItemEntityWeapon(bow);
                var pistol = new ItemEntityWeapon(Firearm("Pistol"));
                unit.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(held);
                unit.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(pistol);
                unit.Body.CurrentHandEquipmentSetIndex = 0;
                yield return GameSeconds(1);
                foreach (object wait in PoisonShot(unit, target, held, false, false, true, false, view, "bow")) yield return wait;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);
                unit.Body.CurrentHandEquipmentSetIndex = 1;
                yield return GameSeconds(1);
                foreach (object wait in PoisonShot(unit, target, pistol, true, false, true, false, view, "coatedOrdinary")) yield return wait;
                foreach (object wait in PoisonShot(unit, target, pistol, true, false, false, false, view, "plainOrdinary")) yield return wait;
                Expect((int)view["bow"]["poisonBuffs"] == 1 && !(bool)view["bow"]["coatedAfter"] && (int)view["bow"]["poisonDc"] == 18, "bow control");
                Expect((int)view["plainOrdinary"]["poisonBuffs"] == 0, "an uncoated shot applied poison");

                // Poison Touch alone, without a firearm.
                var touch = new JObject();
                view["touch"] = touch;
                foreach (var buff in PoisonOn(target)) buff.Remove();
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);
                QueueNatural(19);
                foreach (object wait in UsePoison(unit, PoisonTouchAbility, target, touch)) yield return wait;
                // The cast holds the charge. The engine then delivers it with a second command.
                float touched = Time.realtimeSinceStartup;
                yield return Until("the held poison touch", () => PoisonOn(target).Length != 0 || Time.realtimeSinceStartup > touched + 8f, 60);
                Game.Instance.IsPaused = false;
                CancelNatural();
                touch["poisonBuffs"] = PoisonOn(target).Length;
                Expect((int)touch["poisonBuffs"] == 1 && (int)touch["poisonSpent"] == 1 && (!combined || (int)touch["ordnanceSpent"] == 0), "poison by touch");

                if (combined)
                {
                    ActivatableAbility explode = unit.Descriptor.AddFact((BlueprintUnitFact)Member(set, "ExplodingBullet")) == null ? null :
                        unit.Descriptor.ActivatableAbilities.Enumerable.First(value => ReferenceEquals(value.Blueprint, Member(set, "ExplodingBulletToggle")));
                    if (explode != null) explode.IsOn = false;
                    foreach (object wait in PoisonShot(unit, target, pistol, true, true, false, false, view, "plainInfused")) yield return wait;
                    foreach (object wait in PoisonShot(unit, target, pistol, true, true, true, false, view, "coatedInfused")) yield return wait;
                    foreach (object wait in PoisonShot(unit, target, pistol, true, true, true, true, view, "coatedInfusedMiss")) yield return wait;
                    foreach (var buff in PoisonOn(adjacent)) buff.Remove();
                    int splashed = observer.Damage.Count;
                    if (explode != null) explode.IsOn = true;
                    foreach (object wait in PoisonShot(unit, target, pistol, true, true, true, false, view, "coatedExploding")) yield return wait;
                    if (explode != null) explode.IsOn = false;
                    view["coatedExploding"]["adjacentDamage"] = observer.Damage.Skip(splashed).OfType<JObject>().Where(evt =>
                        (string)evt["sourceId"] == unit.UniqueId && (string)evt["targetId"] == adjacent.UniqueId && (string)evt["kind"] == "hitPoints")
                        .Sum(evt => (int)evt["applied"]);
                    view["coatedExploding"]["adjacentPoison"] = PoisonOn(adjacent).Length;
                    foreach (string name in new[] { "plainInfused", "coatedInfused", "coatedExploding" })
                    {
                        JToken row = view[name];
                        Expect((int)row["ordnanceSpent"] == 1 && (long)row["liveDischarges"] == 1 && (long)row["deliveries"] == 1,
                            name + ": expected one ordnance use, one live discharge and one packet");
                        Expect(((string)row["itemBefore"]["record"]).Contains(";int=4;dice=4d6;dc=18;"), name + ": the 4d6 + 4 record at DC 18");
                    }
                    Expect(DeliveryTotal((JObject)view["plainInfused"]) >= 8 && DeliveryTotal((JObject)view["plainInfused"]) <= 28, "ordnance outside 4d6 + 4");
                    Expect((int)view["plainInfused"]["poisonBuffs"] == 0 && (int)view["plainInfused"]["poisonSpentByShot"] == 0, "ordnance used or applied a toxin");
                    Expect((int)view["coatedInfusedMiss"]["poisonBuffs"] == 0, "a missed shot applied poison");
                    Expect((int)view["coatedExploding"]["adjacentDamage"] > 0 && (int)view["coatedExploding"]["adjacentPoison"] == 0,
                        "the splash missed the neighbor or carried the poison");
                    // Whatever the poison's own ranged trigger does for a plain Toxicant's firearm, it does the same here.
                    JObject plain = (JObject)rows["toxicant"];
                    foreach (string name in new[] { "bow", "coatedOrdinary", "plainOrdinary" })
                        foreach (string key in new[] { "poisonBuffs", "coatedAfter", "poisonDc", "weaponAttackType" })
                            Expect(JToken.DeepEquals(view[name][key], plain[name][key]), name + ": " + key + " differs from the plain Toxicant");
                    Expect((int)view["coatedInfused"]["poisonBuffs"] == (int)view["coatedOrdinary"]["poisonBuffs"] &&
                        (bool)view["coatedInfused"]["coatedAfter"] == (bool)view["coatedOrdinary"]["coatedAfter"], "infusion changed the poison's own trigger");

                    // Fast Ordnance: two live shots in one full attack, and still one dose.
                    unit.Descriptor.AddFact((BlueprintFeature)Member(set, "FastOrdnance"));
                    unit.Descriptor.Progression.Features.AddFeature(Asset<BlueprintFeature>(RapidReloadPistolFeat));
                    PaperMode(unit, true);
                    unit.AutoUseAbility = new AbilityData(unit.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility")));
                    using (var ammo = new AmmunitionScope())
                    {
                        ammo.Exactly(20, 20, 20);
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(6.5);
                        foreach (var buff in PoisonOn(target)) buff.Remove();
                        PrepareLoad(unit, pistol, pool, Toggle(unit), true);
                        FullAttackArm(unit).IsOn = true;
                        var coating = new JObject();
                        view["fullAttackCoating"] = coating;
                        foreach (object wait in UsePoison(unit, PoisonWeaponAbility, unit, coating)) yield return wait;
                        int poison = Poison(unit);
                        foreach (object wait in FullAttack(unit, target, pistol, view, "fullAttack")) yield return wait;
                        view["fullAttack"]["poisonSpent"] = poison - Poison(unit);
                        view["fullAttack"]["poisonBuffs"] = PoisonOn(target).Length;
                        view["fullAttack"]["coatedAfter"] = Coated(unit);
                        FullAttackArm(unit).IsOn = false;
                        PaperMode(unit, false);
                    }
                    Expect((long)view["fullAttack"]["liveDischarges"] == 2 && (long)view["fullAttack"]["deliveries"] == 2 &&
                        (int)view["fullAttack"]["usesSpent"] == 1 && (int)view["fullAttack"]["poisonSpent"] == 0 &&
                        (int)view["fullAttack"]["poisonBuffs"] <= 1, "the poisoned full attack");

                    // Ability Focus: Toxic Secretion raises only the poison.
                    var focus = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Single(value => value.name == "PoisonFocusFeature");
                    unit.Descriptor.AddFact(focus);
                    unit.Body.CurrentHandEquipmentSetIndex = 0;
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(1);
                    foreach (object wait in PoisonShot(unit, target, held, false, false, true, false, view, "focusedBow")) yield return wait;
                    unit.Body.CurrentHandEquipmentSetIndex = 1;
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(1);
                    foreach (object wait in PoisonShot(unit, target, pistol, true, true, false, false, view, "focusedInfused")) yield return wait;
                    Expect((int)view["focusedBow"]["poisonDc"] == 20 && ((string)view["focusedInfused"]["itemBefore"]["record"]).Contains(";dc=18;"),
                        "Ability Focus: Toxic Secretion");

                    // The native rest restores both pools.
                    Game.Instance.IsPaused = true;
                    unit.Descriptor.Resources.Spend(Asset<BlueprintAbilityResource>(PoisonResource), 3);
                    unit.Descriptor.Resources.Spend(pool, 3);
                    var rest = new JObject { ["poisonBefore"] = Poison(unit), ["ordnanceBefore"] = Uses(unit) };
                    view["rest"] = rest;
                    RestController.ApplyRest(unit.Descriptor);
                    rest["poisonAfter"] = Poison(unit);
                    rest["ordnanceAfter"] = Uses(unit);
                    Expect((int)rest["poisonBefore"] < 12 && (int)rest["ordnanceBefore"] < 12 && (int)rest["poisonAfter"] == 12 && (int)rest["ordnanceAfter"] == 12,
                        "rest did not restore both pools");
                }
                RemoveWitness(target);
                RemoveWitness(adjacent);
                RemoveWitness(unit);
            }
            Game.Instance.IsPaused = true;
        }

        // ---- fresh process ----

        /// <summary>The main character retrains into the pair natively, spends from both pools and saves with a live round.</summary>
        private IEnumerator<object> GunChemistStackPersistSetup()
        {
            Game.Instance.IsPaused = true;
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var pair = Asset<BlueprintArchetype>(ToxicantPairGuid);
            var rows = new JObject();
            Record["stackSetup"] = rows;
            // A cancelled retraining first. Its driver reports a finding by design, so only that finding is dropped.
            JObject main = DescribeStack(Game.Instance.Player.MainCharacter.Value);
            int known = findings.Count;
            foreach (object wait in RespecInto(rows, "cancelled", new Pick[0], null, alchemist, (controller, evidence) =>
                { evidence["added"] = controller.AddArchetype(pair); return false; })) yield return wait;
            Expect(!(bool)rows["cancelled"]["committed"], "the cancelled retraining committed");
            findings.RemoveAll(text => findings.IndexOf(text) >= known && text.StartsWith("cancelled: ", StringComparison.Ordinal));
            Expect(JToken.DeepEquals(main, DescribeStack(Game.Instance.Player.MainCharacter.Value)), "a cancelled retraining changed the character");
            foreach (string key in new[] { "into", "away", "back" })
            {
                BlueprintArchetype choice = key == "away" ? null : pair;
                foreach (object wait in RespecInto(rows, key, new Pick[0], null, choice == null ? null : alchemist,
                    (controller, evidence) => CompleteRespec(controller, evidence, choice))) yield return wait;
                var state = DescribeStack(Game.Instance.Player.MainCharacter.Value);
                rows[key + "State"] = state;
                Expect(RespecCommitted(rows, key) && (choice == null ? !((JArray)state["archetypes"]).Any() && !(bool)state["ordnance"] && !(bool)state["secretion"] :
                    OwnsPair(state) && (bool)state["ordnance"] && (bool)state["secretion"]), "retraining " + key);
            }
            rows["starters"] = StarterCount(Game.Instance.Player.MainCharacter.Value);
            Expect((int)rows["starters"] <= 1, "retraining duplicated the starter");

            SavedNeighbors(rows, true);
            UnitEntityData unit = StarterCompanion(Near(2f, 2f));
            var levels = new JArray();
            rows["levels"] = levels;
            for (int level = 1; level <= 7; level++)
            {
                var row = new JObject { ["level"] = level };
                levels.Add(row);
                LevelWith(unit, alchemist, level, level == 2 ? new[] { new Pick(DiscoverySelectionGuid, ConcentrateGuid) } :
                    level == 6 ? new[] { new Pick(DiscoverySelectionGuid, StickyGuid) } : new Pick[0], row, false, level == 1 ? pair : null, false, true);
                if (level == 1) unit.Descriptor.Stats.Intelligence.BaseValue = 18;
            }
            unit.Descriptor.CustomName = StackSavedName;
            unit.IsBrainActive = false;
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            unit.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            unit.Body.CurrentHandEquipmentSetIndex = 0;
            Game.Instance.Player.Inventory.Add(Ammo("BlackPowder"), 2);
            Game.Instance.Player.Inventory.Add(Ammo("LeadBall"), 2);
            unit.Descriptor.Resources.Restore(Asset<BlueprintAbilityResource>(PoisonResource));
            var coating = new JObject();
            rows["coating"] = coating;
            foreach (object wait in UsePoison(unit, PoisonWeaponAbility, unit, coating)) yield return wait;
            Game.Instance.IsPaused = true;
            unit.Descriptor.Resources.Restore((BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource"));
            Toggle(unit).IsOn = true;
            rows["reload"] = ProductReload(unit, Ammo("BlackPowder"), Ammo("LeadBall"));
            rows["pistol"] = ItemProof(pistol);
            rows["state"] = DescribeStack(unit);
            rows["companionStarters"] = StartersOf(unit);
            CheckStackLevel(unit, 7, rows);
            Expect((int)rows["companionStarters"] == 1, "the new companion does not own one starter");
            Expect((int)rows["state"]["usesLeft"] == 10 && (int)rows["state"]["poisonLeft"] == 10 && LivePreparation(rows["pistol"]),
                "expected 10 of 11 uses in each pool and a live infused round before the save");
        }

        /// <summary>
        /// A standalone Gun Chemist and one of the host's own combinations, saved beside the pair. Each load must return the
        /// same class data and features.
        /// </summary>
        private void SavedNeighbors(JObject rows, bool create)
        {
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var states = new JObject();
            rows["neighbors"] = states;
            foreach (string name in new[] { "KMG_GunChemist_Archetype", "GrenadierArchetypeToxicantArchetype" })
            {
                UnitEntityData unit = create ? StarterCompanion(Near(-2f, states.Count * 2f)) : NamedCharacter("Saved " + name);
                if (unit == null) { findings.Add("the saved " + name + " did not load"); continue; }
                if (create)
                {
                    Level(unit, alchemist, ResourcesLibrary.GetBlueprints<BlueprintArchetype>().Single(value => value.name == name), 7);
                    unit.Descriptor.CustomName = "Saved " + name;
                    unit.IsBrainActive = false;
                }
                JObject state = DescribeStack(unit);
                states[name] = state;
                var members = unit.Descriptor.Progression.GetClassData(alchemist).Archetypes.ToArray();
                Expect(((JArray)state["archetypes"]).Values<string>().OrderBy(value => value, StringComparer.Ordinal).SequenceEqual(
                    (name == "KMG_GunChemist_Archetype" ? new[] { GunChemistArchetypeGuid } : new[] { "6af888a7800b3e949a40f558ff204aae",
                    ToxicantMemberGuid, "c765be0765dc7700028639010b1b7050" }).OrderBy(value => value, StringComparer.Ordinal)) &&
                    (int)state["alchemistLevel"] == 7, name + ": the saved class data");
                CheckGrants(unit, members, 7, state);
            }
        }

        /// <summary>Battered firearms bound to this character. The retrained main character may own one too.</summary>
        private static int StartersOf(UnitEntityData owner)
        {
            MethodInfo owned = Product("KingmakerGunslinger.Gunsmithing.BatteredFirearmOriginRuntime").GetMethod("TryGetOwner", Any);
            return Game.Instance.Player.Inventory.Items.Count(value =>
            {
                var args = new object[] { value, null };
                return value is ItemEntityWeapon && (bool)owned.Invoke(null, args) && ReferenceEquals(args[1], owner);
            });
        }

        private IEnumerator<object> GunChemistStackPersistCheck()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["stackCheck"] = rows;
            JObject main = DescribeStack(Game.Instance.Player.MainCharacter.Value);
            rows["main"] = main;
            Expect(OwnsPair(main), "the retrained main character lost the combination");
            SavedNeighbors(rows, false);
            UnitEntityData unit = NamedCharacter(StackSavedName);
            if (unit == null) { findings.Add("the saved Toxicant / Gun Chemist did not load"); yield break; }
            rows["pistol"] = ItemProof(unit.Body.HandsEquipmentSets[0].PrimaryHand.MaybeItem as ItemEntityWeapon);
            rows["coated"] = Coated(unit);
            CheckStackLevel(unit, 7, rows);
            rows["starters"] = StartersOf(unit);
            Expect((int)rows["state"]["usesLeft"] == 10 && (int)rows["state"]["poisonLeft"] == 10, "a pool was refreshed or lost by the load");
            Expect(LivePreparation(rows["pistol"]) && HasGuid(unit, ConcentrateGuid) && HasGuid(unit, StickyGuid) && (int)rows["starters"] == 1,
                "the live round, a chosen discovery or the starter receipt");
            // The next level continues from the loaded class data.
            var next = new JObject();
            rows["level8"] = next;
            LevelWith(unit, Asset<BlueprintCharacterClass>(AlchemistClassGuid), 8, new[] { new Pick(DiscoverySelectionGuid, CelestialGuid) }, next, false, null, false, true);
            Expect(next["picks"].All(pick => (bool)pick["selected"]), "Celestial Poison at level 8 after the load");
            CheckStackLevel(unit, 8, next);
            Expect((int)next["state"]["usesMax"] == 12 && (int)next["state"]["poisonMax"] == 12, "level 8 pools after the load");
            // Retraining away after the load still removes every class grant.
            foreach (object wait in RespecInto(rows, "away", new Pick[0], null, null, (controller, evidence) => CompleteRespec(controller, evidence, null))) yield return wait;
            rows["awayState"] = DescribeStack(Game.Instance.Player.MainCharacter.Value);
            Expect(RespecCommitted(rows, "away") && !(bool)rows["awayState"]["ordnance"] && !(bool)rows["awayState"]["secretion"], "retraining away after the load");
        }

        /// <summary>The Gunslinger module is off while both providers stay active: the save resolves and nothing is offered.</summary>
        private IEnumerator<object> GunChemistStackPersistModuleOff()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["stackModuleOff"] = rows;
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            rows["status"] = (string)ProductStatic(StackType, "Status");
            rows["offered"] = new JArray(alchemist.Archetypes.Where(value => value.AssetGuid == ToxicantPairGuid || value.AssetGuid == GunChemistArchetypeGuid)
                .Select(value => value.name));
            Expect((string)rows["status"] == "hidden: gunslinger-module-disabled" && !rows["offered"].Any(), "a Gun Chemist choice is offered with the module off");
            UnitEntityData unit = NamedCharacter(StackSavedName);
            if (unit == null) { findings.Add("module off: the saved Toxicant / Gun Chemist did not load"); yield break; }
            SavedNeighbors(rows, false);
            rows["state"] = DescribeStack(unit);
            Expect(OwnsPair(rows["state"]) && (int)rows["state"]["alchemistLevel"] == 7 && (bool)rows["state"]["secretion"], "module off: the saved class data");
            yield break;
        }
    }
}
