using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist acceptance GC11: the installed discovery graph, read through the native level-up controller after every
    /// mod's late patches settled. For the base Alchemist, the Gun Chemist and every other installed Alchemist archetype
    /// (Grenadier and Vivisectionist included where present), a character is levelled to 9 and the level-10 level-up is
    /// opened (cancelled, never committed): every open selection's offered and selectable items are listed, and the
    /// bonus-feat list's Extra Bombs. The same at 19 to 20 for the Grand Discovery. The Gun Chemist must not be offered
    /// a native bomb route: Fast Bombs, Breath Weapon Bomb, Extra Bombs, the native Dispelling discovery, any item whose
    /// prerequisites require the native Bombs feature (the converted families excepted). The base Alchemist keeps those
    /// offers, so the exclusion is the archetype's. The installed mods and their versions are recorded.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string BasicFeatSelectionGuid = "247a4068296e8be42890143f451b4b45";

        // The one native bomb feat a Gun Chemist may take: Alchemical Ordnance satisfies it and uses its bonus.
        private const string AbilityFocusBombsGuid = "f864101ab0cdb4b418c7d62d2b24eee5";

        private static bool RequiresBombs(BlueprintFeature feature)
        {
            return feature != null && feature.ComponentsArray.OfType<PrerequisiteFeature>().Any(component =>
                component.Feature != null && component.Feature.AssetGuid == BombsFeatureGuid) ||
                feature != null && feature.ComponentsArray.OfType<PrerequisiteFeaturesFromList>().Any(component =>
                    component.Features != null && component.Features.Any(value => value != null && value.AssetGuid == BombsFeatureGuid));
        }

        private static bool NativeBombRoute(BlueprintFeature feature)
        {
            if (feature == null) return false;
            string name = feature.name;
            return feature.AssetGuid == "92085b99a3fd6e34b85f0e2bb67a17ba" || feature.AssetGuid == FastBombsFeatureGuid || name.IndexOf("FastBomb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("BreathWeaponBomb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("ExtraBomb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (name.IndexOf("DispellingBomb", StringComparison.OrdinalIgnoreCase) >= 0 && !name.StartsWith("KMG_", StringComparison.Ordinal));
        }

        private static JObject RouteIdentity(BlueprintFeature feature)
        {
            return new JObject {
                ["id"] = feature.AssetGuid, ["name"] = feature.name, ["display"] = feature.Name,
                ["components"] = new JArray(feature.ComponentsArray.Where(c => c != null).Select(c => c.GetType().FullName)),
                ["grants"] = new JArray(feature.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.AddFacts>()
                    .SelectMany(c => c.Facts).Where(f => f != null).Select(f => f.AssetGuid)),
                ["ranks"] = feature.Ranks
            };
        }

        /// <summary>Opens the next level-up (never committed) and lists each open selection's items.</summary>
        private static JObject OfferedAtNextLevel(UnitEntityData unit, BlueprintCharacterClass alchemist, HashSet<BlueprintFeature> converted)
        {
            var result = new JObject();
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                LevelUpState.CharBuildMode.LevelUp);
            try
            {
                if (!controller.SelectClass(alchemist, false)) { result["refused"] = "class"; return result; }
                controller.ApplyClassMechanics();
                var selections = new JObject();
                result["selections"] = selections;
                result["ownedConversions"] = new JArray(converted.Where(c => controller.Preview.HasFact(c)).Select(c => c.AssetGuid));
                var violations = new JArray();
                result["bombRouteSelectable"] = violations;
                foreach (FeatureSelectionState state in controller.State.Selections)
                {
                    var selection = state.Selection as BlueprintFeatureSelection;
                    if (selection == null) continue;
                    var items = selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                        .Where(item => item.Feature != null).ToList();
                    var selectable = items.Where(item => selection.CanSelect(controller.Preview, controller.State, state, item)).ToList();
                    var roster = new JArray();
                    foreach (var item in items)
                    {
                        var feature = item.Feature;
                        if (selection.AssetGuid != "cd86c437488386f438dcc9ae727ea2a6" &&
                            selection.name.IndexOf("Discovery", StringComparison.OrdinalIgnoreCase) < 0 &&
                            selection.name != "FavoredClassAlchemistClassFeatureSelecion" &&
                            !NativeBombRoute(feature) && !RequiresBombs(feature) &&
                            feature.name.IndexOf("Spike", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        var detail = RouteIdentity(feature);
                        detail["available"] = selectable.Contains(item);
                        detail["owned"] = controller.Preview.HasFact(feature);
                        detail["route"] = converted.Contains(feature) ? "ordnance" : NativeBombRoute(feature) ?
                            "bomb-only" : "native or provider";
                        detail["failedPrerequisites"] = new JArray(feature.ComponentsArray.OfType<Prerequisite>()
                            .Where(g => !g.Check(state, controller.Preview, controller.State)).Select(g => g.GetType().Name));
                        roster.Add(detail);
                    }
                    selections[selection.name + "#" + selections.Count] = new JObject
                    {
                        ["selectionGuid"] = selection.AssetGuid, ["roster"] = roster,
                        ["offered"] = items.Count,
                        ["offeredIds"] = new JArray(items.Select(item => item.Feature.AssetGuid)),
                        ["selectableIds"] = new JArray(selectable.Select(item => item.Feature.AssetGuid)),
                        ["selectable"] = new JArray(selectable.Select(item => item.Feature.name).Distinct().OrderBy(name => name, StringComparer.Ordinal))
                    };
                    foreach (var item in selectable)
                        if (item.Feature.AssetGuid != AbilityFocusBombsGuid &&
                            (NativeBombRoute(item.Feature) || (RequiresBombs(item.Feature) && !converted.Contains(item.Feature))))
                            violations.Add(selection.name + ":" + item.Feature.name);
                }
            }
            finally { controller.Cancel(); }
            return result;
        }

        private void InspectExistingChoices(UnitEntityData chemist, bool enabled, JObject rows)
        {
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var selection = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>("cd86c437488386f438dcc9ae727ea2a6");
            var owned = (BlueprintFeature)Member(set, "ChemicalStability");
            var eligible = (BlueprintFeature)Member(set, "ExplodingBullet");
            var converted = new HashSet<BlueprintFeature>(((IDictionary)Member(set, "ConversionFeatures")).Values.Cast<BlueprintFeature>());
            var published = converted.Concat(new[] { owned, eligible, (BlueprintFeature)Member(set, "FastOrdnance") }).ToArray();
            var row = new JObject { ["ownedId"] = owned.AssetGuid, ["eligibleId"] = eligible.AssetGuid,
                ["level"] = chemist.Descriptor.Progression.GetClassLevel(alchemist),
                ["retained"] = HasGuid(chemist, owned.AssetGuid), ["alreadyHasOption"] = HasGuid(chemist, eligible.AssetGuid),
                ["enabled"] = enabled, ["lifecycle"] = DescribeLifecycle(chemist) };
            rows["choiceProof"] = row;
            Expect((int)row["level"] == 9 && (bool)row["retained"] && !(bool)row["alreadyHasOption"] &&
                (bool)row["lifecycle"]["ordnance"], "saved discovery or eligibility precondition missing");
            row["catalog"] = new JArray(published.Select(x => new JObject { ["id"] = x.AssetGuid,
                ["all"] = selection.AllFeatures.Count(y => ReferenceEquals(y, x)),
                ["visible"] = selection.Features.Count(y => ReferenceEquals(y, x)) }));
            Expect(row["catalog"].All(x => (int)x["all"] == (enabled ? 1 : 0) && (int)x["visible"] == (enabled ? 1 : 0)),
                "a discovery was missing, duplicated or offered while disabled");
            row["otherAll"] = new JArray(selection.AllFeatures.Where(x => !published.Contains(x)).Select(x => x.AssetGuid));
            row["otherVisible"] = new JArray(selection.Features.Where(x => !published.Contains(x)).Select(x => x.AssetGuid));
            var ordinary = SpawnFriendly("OrdinaryChoice", Near(-2f, 3f));
            try
            {
                Level(ordinary, alchemist, null, 9);
                foreach (var actor in new[] { chemist, ordinary })
                {
                    bool existing = actor == chemist;
                    var preview = OfferedAtNextLevel(actor, alchemist, converted);
                    row[existing ? "existing" : "ordinary"] = preview;
                    var choices = preview["selections"]["DiscoverySelection#0"];
                    var selectable = ((JArray)choices["selectableIds"]).Values<string>().ToArray();
                    var offers = ((JArray)choices["offeredIds"]).Values<string>().ToArray();
                    Expect(selectable.Count(x => x == eligible.AssetGuid) == (existing && enabled ? 1 : 0) &&
                        selectable.All(x => x != owned.AssetGuid) && (existing && enabled ||
                            !published.Any(x => selectable.Contains(x.AssetGuid))) &&
                        (enabled || !published.Any(x => offers.Contains(x.AssetGuid))), "native selection published wrong choices");
                    if (existing && enabled)
                        Expect(published.All(x => offers.Count(id => id == x.AssetGuid) <= 1), "duplicate offers");
                }
            }
            finally { RemoveWitness(ordinary); }
        }

        // Independent native identities, including Fast, Breath, Extra and the
        // single Cursed Bomb family. Disabled rows are still offered rows.
        private static readonly string[] ReplacedDiscoveryIds =
        {
            "1ee30ffd28843b84282b04e5d4e8bc7b", "bfbaa0dd74b9909459e462cd8b091177",
            "1747eefb19e4e6649be836c5ae4ccc60", "c3da68b2222768b4f9352fefd29ad15c",
            "b3c99d01b29d836498595c1cfadc07aa", "b3c6cb76d5b11cf4c8314d7b1c7b9b8b",
            "bf8f80f3a492e7946924e1cd9c4b0867", "1d0e812131f345742adca6431d5bc4fe",
            "92085b99a3fd6e34b85f0e2bb67a17ba", "c186762d98c6a96459cc9302c6f49258",
            "54c57ce67fa1d9044b1b3edc459e05e2", FastBombsFeatureGuid
        };

        private static bool ValidDiscoveryOffers(JToken view, bool chemist, string[] conversions)
        {
            var ids = view?["offeredIds"] as JArray;
            var enabled = view?["selectableIds"] as JArray;
            if (ids == null || enabled == null || !ids.Any() || conversions.Length != 9 ||
                conversions.Distinct().Count() != conversions.Length) return false;
            string[] offered = ids.Values<string>().ToArray();
            string[] selectable = enabled.Values<string>().ToArray();
            if (selectable.Any(id => !offered.Contains(id)) ||
                conversions.Any(id => offered.Count(x => x == id) > 1 || selectable.Count(x => x == id) > 1)) return false;
            if (chemist) return !offered.Any(ReplacedDiscoveryIds.Contains);
            return !selectable.Any(conversions.Contains) && offered.Contains(ReplacedDiscoveryIds[0]);
        }

        private static bool ValidClassOrder(JObject profile, bool stacked)
        {
            var list = profile["classOrder"] as JArray;
            if (list == null || list.Any(x => !(x is JObject) || x["id"]?.Type != JTokenType.String ||
                    string.IsNullOrWhiteSpace((string)x["id"]) || !(x["parts"] is JArray)) ||
                list.Select(x => (string)x["id"]).Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Count ||
                list.Count(x => (string)x["id"] == GunChemistArchetypeGuid) != 1) return false;
            int own = list.IndexOf(list.First(x => (string)x["id"] == GunChemistArchetypeGuid));
            // Every row that names, or claims to be, a Gun Chemist combination.
            var pairs = list.Where(x => (string)x["id"] == ToxicantPairGuid || (string)x["name"] == ToxicantPairName ||
                x["parts"].Values<string>().Contains(GunChemistArchetypeGuid)).ToArray();
            int first = list.TakeWhile(x => (x["wrapper"] == null || x["wrapper"].Type == JTokenType.Null) &&
                x["parts"].Count() == 0).Count();
            if (!stacked) return profile["provider"]?.Type == JTokenType.Null && first == list.Count && own == first - 1 &&
                pairs.Length == 0;
            if ((string)profile["provider"] != "ZFavoredClass@1.3.1" || first == list.Count || own == 0 || own != first - 1 ||
                list.Skip(first).Any(x => (string)x["wrapper"] != "ZFavoredClass.StackingArchetypes+CombineArchetypes" ||
                    x["parts"].Count() < 2 || x["parts"].Values<string>().Distinct().Count() != x["parts"].Count() ||
                    x["parts"].Values<string>().Any(id => !list.Take(first).Any(y => (string)y["id"] == id)))) return false;
            // Exactly one combination contains the Gun Chemist, with exactly these ordered members.
            if (pairs.Length != 1 || (string)pairs[0]["id"] != ToxicantPairGuid || (string)pairs[0]["name"] != ToxicantPairName ||
                !pairs[0]["parts"].Values<string>().SequenceEqual(new[] { ToxicantMemberGuid, GunChemistArchetypeGuid }) ||
                list.Count == first + 1) return false;
            // The host lists combinations in the depth-first order of their members' positions.
            string[] singles = list.Take(first).Select(x => (string)x["id"]).ToArray();
            Func<JToken, int[]> key = x => x["parts"].Values<string>().Select(id => Array.IndexOf(singles, id)).ToArray();
            int[] pairKey = key(pairs[0]);
            int at = list.IndexOf(pairs[0]);
            for (int index = first; index < list.Count; index++)
                if (index != at && ComesFirst(key(list[index]), pairKey) != index < at) return false;
            // TweakOrTreat 1.1.0's registered single, independent of localized display text. It is the Gun Chemist's
            // neighbor in that fixture and absent from the others.
            bool mindchemist = (string)list[own - 1]["id"] == MindchemistGuid && (string)list[own - 1]["name"] == "MindchemistArchetype";
            return (string)profile["companion"] == "TweakOrTreat@1.1.0" ? mindchemist :
                profile["companion"]?.Type == JTokenType.Null && singles.All(id => id != MindchemistGuid);
        }

        private const string ToxicantMemberGuid = "ad9d36a0e5d7499498c6cc59f43b3afe";
        private const string ToxicantPairGuid = "31dd614828d00b851922618cbfb7c02d";
        private const string ToxicantPairName = "ToxicantArchetypeKMG_GunChemist_Archetype";
        private const string MindchemistGuid = "ff0241438902440ba5726c9a8545d1e7";

        private static bool ComesFirst(int[] left, int[] right)
        {
            for (int index = 0; index < Math.Min(left.Length, right.Length); index++)
                if (left[index] != right[index]) return left[index] < right[index];
            return left.Length < right.Length;
        }

        private static bool ValidBonusPair(JArray rows, bool chemist)
        {
            return rows.Count == 2 && new[] { "c505a41104f4478abc15b931f4155337", "ef3178904ea401132d5b9911273078ff" }
                .All(id => rows.Count(x => (string)x["id"] == id && (bool?)x["guard"] == true &&
                    (bool?)x["allows"] == !chemist) == 1);
        }

        // Only the enabled provider's effective boolean settings. Never copy paths or configuration files.
        // 1.3.1 calls StackingArchetypes.load unconditionally. Neither of
        // these actual read-only Settings properties is a stacking switch.
        private static bool ValidProviderSettings(JObject profile)
        {
            var fields = profile["activeSettings"] as JObject;
            return (string)profile["provider"] == "ZFavoredClass@1.3.1" && fields != null &&
                new[] { "enable_traits", "deity_for_everyone" }.All(key =>
                    fields[key]?.Type == JTokenType.Boolean && (bool)fields[key]);
        }

        private static JObject ProviderSwitches(System.Reflection.Assembly assembly)
        {
            var settings = new JObject();
            var value = assembly?.GetType("ZFavoredClass.Main")?.GetField("settings", Any)?.GetValue(null);
            if (value != null)
                foreach (string key in new[] { "enable_traits", "deity_for_everyone" })
                {
                    var flag = value.GetType().GetProperty(key, Any);
                    if (flag?.PropertyType == typeof(bool)) settings[key] = (bool)flag.GetValue(value, null);
                }
            return settings;
        }

        private static void ObserveProfile(JObject rows, BlueprintCharacterClass alchemist, bool stacked)
        {
            var provider = UnityModManagerNet.UnityModManager.modEntries.SingleOrDefault(entry =>
                entry.Active && entry.Info.Id == "ZFavoredClass");
            rows["requestedProfile"] = stacked ? "stacking" : "no ZFavoredClass";
            rows["provider"] = provider == null ? JValue.CreateNull() : new JValue(provider.Info.Id + "@" + provider.Info.Version);
            rows["companion"] = UnityModManagerNet.UnityModManager.modEntries.Where(entry => entry.Active &&
                entry.Info.Id == "TweakOrTreat").Select(entry => (JToken)(entry.Info.Id + "@" + entry.Info.Version))
                .SingleOrDefault() ?? JValue.CreateNull();
            rows["activeSettings"] = ProviderSwitches(provider?.Assembly);
            rows["archetypes"] = new JArray(alchemist.Archetypes.Select(value => value.name));
            var entriesInOrder = new JArray();
            rows["classOrder"] = entriesInOrder;
            foreach (var candidate in alchemist.Archetypes)
            {
                var wrapper = candidate.ComponentsArray.FirstOrDefault(c => c != null &&
                    provider != null && c.GetType().Assembly == provider.Assembly &&
                    c.GetType().FullName == "ZFavoredClass.StackingArchetypes+CombineArchetypes");
                var parts = wrapper?.GetType().GetField("archetypes", Any)?.GetValue(wrapper) as BlueprintArchetype[];
                entriesInOrder.Add(new JObject { ["id"] = candidate.AssetGuid, ["name"] = candidate.name,
                    ["wrapper"] = wrapper==null ? JValue.CreateNull() : new JValue(wrapper.GetType().FullName),
                    ["parts"] = new JArray((parts ?? new BlueprintArchetype[0]).Select(x => x.AssetGuid)) });
            }
            rows["orderMatched"] = ValidClassOrder(rows, stacked);
            rows["settingsMatched"] = stacked ? (JToken)ValidProviderSettings(rows) : null;
            rows["profileMatched"] = (bool)rows["orderMatched"] && (!stacked || (bool)rows["settingsMatched"]);
            rows["stackingSwitch"] = "No stacking switch in 1.3.1. Verify wrapper structure independently.";
        }

        // The 26 original stock discovery identities, before provider or class
        // additions. Compare identities even when the provider changes the order.
        private static readonly string[] OriginalDiscoveries25 =
        {
            "1ee30ffd28843b84282b04e5d4e8bc7b",
            "c3da68b2222768b4f9352fefd29ad15c",
            "c186762d98c6a96459cc9302c6f49258",
            "b3c6cb76d5b11cf4c8314d7b1c7b9b8b",
            "e3f460ea61fcc504183c7d6818bbbf7a",
            "bf8f80f3a492e7946924e1cd9c4b0867",
            "92085b99a3fd6e34b85f0e2bb67a17ba",
            "2673ccdd6df742d42a8c94977c76a984",
            "1d0e812131f345742adca6431d5bc4fe",
            "1db8e126b77e71d4d89dcfa50fe87e93",
            "128c5fccec5ca724281a4907b1f0ac83",
            "fd5f7b37ab4301c48a88cc196ee5f0ce",
            "78197196e096c6e4eaed5c62fa108b52",
            "bfbaa0dd74b9909459e462cd8b091177",
            "af4a320648eb5724889d6ff6255090b2",
            "6f5cb651e26bd97428523061b07ffc85",
            "18eb29676492e844eb5a55d1c855ce69",
            "76c61966afdd82048911f3d63c6fe0bc",
            "1747eefb19e4e6649be836c5ae4ccc60",
            "57d5077b301ade749b840b0ea9230bb9",
            "daf854d84d442e941aa3a2fdc041b37c",
            "de112af9600e0e446af0c7ef0707e1c8",
            "5c396342f614dd644a48c3af08d79701",
            "76b4bb8e54f3f5c418f421684c76ef4e",
            "2bc1ee626a69667469ab5c1698b99956",
            "b3c99d01b29d836498595c1cfadc07aa"
        };

        private static string[] GrantedButtons25(UnitEntityData actor)
        {
            return actor.Descriptor.Abilities.Enumerable.Select(a => a.Blueprint.AssetGuid)
                .Concat(actor.Descriptor.ActivatableAbilities.Enumerable.Select(a => a.Blueprint.AssetGuid))
                .OrderBy(id => id,StringComparer.Ordinal).ToArray();
        }

        // Separate from selection eligibility. Use the same level-19 control
        // and chemist only after every preview has closed. Observe real granted
        // components, including passive facts which have no action-bar entry.
        private void Retained25(UnitEntityData unit,JObject row,bool chemistView)
        {
            var lists=((JObject)row["at20"]["selections"]).Properties().Select(p=>p.Value)
                .Where(v=>(string)v["selectionGuid"]=="cd86c437488386f438dcc9ae727ea2a6").ToArray();
            var audit=new JArray();
            row["originals"]=audit;
            foreach(string id in OriginalDiscoveries25)
            {
                var fact=ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(id);
                bool replaced=ReplacedDiscoveryIds.Contains(id);
                var entry=new JObject { ["id"]=id, ["name"]=fact?.name, ["title"]=fact?.Name,
                    ["replaced"]=replaced, ["occurrences"]=new JArray(lists.Select(v=>
                        v["offeredIds"].Values<string>().Count(x=>x==id))) };
                audit.Add(entry);
                Expect(fact!=null && lists.Length>0 && entry["occurrences"].Values<int>()
                    .All(n=>n==(chemistView && replaced?0:1)),"original discovery surface "+id);
            }
            var active=new JObject();
            row["retained"]=active;
            var ordered=OriginalDiscoveries25.Where(id=>!ReplacedDiscoveryIds.Contains(id) &&
                id!="5c396342f614dd644a48c3af08d79701").Select(id=>ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(id))
                .Where(f=>f!=null).OrderBy(f=>f.name.Contains("Grand")?2:f.name.Contains("Greater")?1:0);
            foreach(var fact in ordered)
            {
                var record=new JObject { ["title"]=fact.Name };
                active[fact.AssetGuid]=record;
                try
                {
                    string[] before=GrantedButtons25(unit);
                    var granted=unit.Descriptor.AddFact(fact);
                    record["has"]=unit.Descriptor.HasFact(fact);
                    record["active"]=granted!=null && granted.Active;
                    record["on"]=granted!=null && granted.IsTurnedOn;
                    record["components"]=new JArray(granted.Components.Select(c=>c.GetType().FullName).OrderBy(n=>n));
                    record["buttons"]=new JArray(GrantedButtons25(unit).Except(before));
                    Expect((bool)record["has"] && (bool)record["active"] && (bool)record["on"],
                        "inactive retained fact "+fact.name);
                }
                catch(Exception error)
                {
                    record["fault"]=error.GetType().Name+": "+error.Message;
                    findings.Add("Retained grant "+fact.name+" "+record["fault"]);
                }
            }
            Expect(active.Count==14,"retained non-bomb discoveries");
        }

        private IEnumerator<object> GunChemistDiscoveryGraph(bool stacked = false)
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var converted = new HashSet<BlueprintFeature>(((IDictionary)Member(set, "ConversionFeatures")).Values.Cast<BlueprintFeature>());
            var rows = new JObject();
            Record["graph"] = rows;
            rows["mods"] = new JArray(UnityModManagerNet.UnityModManager.modEntries.Where(entry => entry.Active)
                .Select(entry => entry.Info.Id + "@" + entry.Info.Version));
            ObserveProfile(rows, alchemist, stacked);
            var conversionIds = converted.Select(feature => feature.AssetGuid).ToArray();
            rows["conversionIds"] = new JArray(conversionIds);
            rows["providerChoices"] = new JArray(ResourcesLibrary.GetBlueprints<BlueprintFeature>().Where(f =>
                f.name.IndexOf("Spike", StringComparison.OrdinalIgnoreCase) >= 0 ||
                f.name.IndexOf("BonusBomb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                f.name.IndexOf("ExtraBomb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                f.name.IndexOf("FastBomb", StringComparison.OrdinalIgnoreCase) >= 0 ||
                f.name.IndexOf("ExtraDiscovery", StringComparison.OrdinalIgnoreCase) >= 0).Select(RouteIdentity));
            var catalogs = new JArray();
            rows["loadedSelectionParents"] = catalogs;
            foreach (var selection in ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().OrderBy(s => s.AssetGuid))
            {
                var entries = (selection.AllFeatures ?? new BlueprintFeature[0]).Where(f => f != null &&
                    (converted.Contains(f) || NativeBombRoute(f) || RequiresBombs(f))).ToArray();
                if (entries.Length > 0)
                    catalogs.Add(new JObject { ["name"] = selection.name, ["guid"] = selection.AssetGuid,
                        ["ignoresPrerequisites"] = selection.IgnorePrerequisites, ["entries"] = new JArray(entries.Select(f =>
                            new JObject { ["name"] = f.name, ["guid"] = f.AssetGuid, ["converted"] = converted.Contains(f) })) });
            }
            rows["extraDiscoveryIdentities"] = new JArray(ResourcesLibrary.GetBlueprints<BlueprintFeature>()
                .Where(f => f.name.IndexOf("ExtraDiscovery", StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(f => new JObject { ["name"] = f.name, ["guid"] = f.AssetGuid }));
            var configurations = new List<KeyValuePair<string, BlueprintArchetype>> { new KeyValuePair<string, BlueprintArchetype>("base", null) };
            configurations.AddRange(alchemist.Archetypes.Select(value => new KeyValuePair<string, BlueprintArchetype>(value.name, value)));
            int index = 0;
            foreach (var configuration in configurations)
            {
                var row = new JObject();
                rows[configuration.Key] = row;
                try
                {
                    UnitEntityData unit = SpawnFriendly("Graph" + (index++), Near(-2f - index * 0.5f, 3f));
                    unit.Descriptor.Stats.Intelligence.BaseValue = 18;
                    var ifrit = ResourcesLibrary.TryGetBlueprint<BlueprintRace>("556a2d9ae0c6401eaed87614a2caf539");
                    if (ifrit != null) unit.Descriptor.Progression.SetRace(ifrit);
                    // By exact identity. Below, the unit's own class data must confirm the membership.
                    bool pairView = configuration.Value?.AssetGuid == ToxicantPairGuid;
                    bool chemistView = pairView || configuration.Value?.AssetGuid == GunChemistArchetypeGuid;
                    bool fullRoster = chemistView || configuration.Value == null;
                    if (fullRoster)
                    {
                        Level(unit, alchemist, configuration.Value, 1);
                        foreach (int level in new[] { 2, 4, 6, 8 })
                        {
                            if (level != 2) AdvanceGraphUnit(unit, alchemist, level - 1);
                            row["at" + level] = OfferedAtNextLevel(unit, alchemist, converted);
                            if (chemistView) Expect(!row["at" + level]["bombRouteSelectable"].Any(),
                                "forbidden native route offered at level " + level);
                        }
                        AdvanceGraphUnit(unit, alchemist, 8);
                    }
                    else Level(unit, alchemist, configuration.Value, 8);
                    var memberships = unit.Descriptor.Progression.GetClassData(alchemist).Archetypes.Select(a => a.AssetGuid).ToArray();
                    row["ownedArchetypes"] = new JArray(memberships);
                    Expect(memberships.Contains(GunChemistArchetypeGuid) == chemistView && memberships.Distinct().Count() == memberships.Length &&
                        (!pairView || memberships.Length == 3 && memberships.Contains(ToxicantMemberGuid) && memberships.Contains(ToxicantPairGuid)),
                        "wrong archetype membership for " + configuration.Key);
                    if (pairView)
                        foreach (var gate in new[] { new { id = "cb88a35b3d1d4cfba87a55fd5c748640", level = 1 },
                            new { id = "7f7d4a4e6ad94b5a817ca6275ac19c04", level = 6 }, new { id = "b3d00f38d8034eda83673be2bc3eda02", level = 8 } })
                            foreach (int level in new[] { 2, 4, 6, 8 })
                                Expect(((JObject)row["at" + level]["selections"]).Properties().Any(x =>
                                    x.Value["selectableIds"].Values<string>().Contains(gate.id)) == level >= gate.level,
                                    "poison discovery " + gate.id + " boundary at " + level);
                    row["at9"] = OfferedAtNextLevel(unit, alchemist, converted);
                    AdvanceGraphUnit(unit, alchemist, 9);
                    row["race"] = unit.Descriptor.Progression.Race?.AssetGuid;
                    var guards = new JArray();
                    row["ifritBombDamageGuards"] = guards;
                    foreach (string id in new[] { "6d101f4776294ec78ac07b2bf8b1ace7", "c98af1a0630a452e8af968684e285183" })
                    {
                        var leaf = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(id);
                        if (leaf == null) continue;
                        var guard = leaf.ComponentsArray.OfType<PrerequisiteNoArchetype>().SingleOrDefault(
                            g => g.Archetype != null && g.Archetype.AssetGuid == GunChemistArchetypeGuid);
                        guards.Add(new JObject { ["leaf"] = id, ["guard"] = guard != null,
                            ["allows"] = guard == null || guard.Check(null, unit.Descriptor, null) });
                    }
                    if (chemistView || configuration.Value == null)
                        Expect(ifrit != null && guards.Count == 2 && guards.All(g => (bool)g["guard"] &&
                            (bool)g["allows"] == (configuration.Value == null)), "Ifrit bomb-damage leaves: an absent or incorrect archetype guard");
                    var bonus = new JArray();
                    row["bonusBombsGuards"] = bonus;
                    foreach (var id in new[] { "c505a41104f4478abc15b931f4155337", "ef3178904ea401132d5b9911273078ff" })
                    {
                        var leaf = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(id);
                        if (leaf == null)
                        {
                            if (stacked) findings.Add("Missing Bonus Bombs leaf " + id);
                            continue;
                        }
                        var guard = leaf.ComponentsArray.OfType<PrerequisiteNoArchetype>().SingleOrDefault(g =>
                            g.Archetype?.AssetGuid == GunChemistArchetypeGuid);
                        var detail = RouteIdentity(leaf);
                        detail["allows"] = guard == null || guard.Check(null, unit.Descriptor, null);
                        bonus.Add(detail);
                        detail["guard"] = guard != null;
                        Expect(guard != null && (bool)detail["allows"] == !chemistView, "wrong Bonus Bombs guard " + id);
                    }
                    var routes = new JArray();
                    row["nativeExclusions"] = routes;
                    if (stacked) Expect(ValidBonusPair(bonus, chemistView), "missing or invalid Bonus Bombs pair");
                    foreach (string id in new[] { "92085b99a3fd6e34b85f0e2bb67a17ba", FastBombsFeatureGuid,
                        "c186762d98c6a96459cc9302c6f49258", "54c57ce67fa1d9044b1b3edc459e05e2" })
                    {
                        var native = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(id);
                        if (native == null) { findings.Add("missing native choice " + id); continue; }
                        var guard = native.ComponentsArray.OfType<PrerequisiteNoArchetype>()
                            .SingleOrDefault(g => g.Archetype != null && g.Archetype.AssetGuid == GunChemistArchetypeGuid);
                        routes.Add(new JObject { ["id"] = id, ["name"] = native.name, ["requiresBombs"] = RequiresBombs(native),
                            ["gunChemistGuard"] = guard != null, ["guardAllowsUnit"] = guard == null || guard.Check(null, unit.Descriptor, null) });
                        Expect(guard != null && guard.Check(null, unit.Descriptor, null) == !chemistView,
                            "native exclusion missing or wrong on " + native.name);
                    }
                    row["ownedBombAbilities"] = new JArray(unit.Descriptor.Abilities.Enumerable.Where(a =>
                        a.Blueprint.name.IndexOf("Bomb", StringComparison.OrdinalIgnoreCase) >= 0).Select(a => a.Blueprint.name));
                    var bombResources = new JArray();
                    foreach (var owned in unit.Descriptor.Resources)
                        if (owned.name.IndexOf("Bomb", StringComparison.OrdinalIgnoreCase) >= 0) bombResources.Add(owned.name);
                    row["ownedBombResources"] = bombResources;
                    row["ownedBombModes"] = new JArray(unit.Descriptor.ActivatableAbilities.Enumerable.Where(a =>
                        a.Blueprint.name.IndexOf("FastBomb", StringComparison.OrdinalIgnoreCase) >= 0).Select(a => a.Blueprint.name));
                    if (chemistView)
                        Expect(!((JArray)row["ownedBombAbilities"]).Any() && !((JArray)row["ownedBombModes"]).Any() && !((JArray)row["ownedBombResources"]).Any(),
                            "Gun Chemist owns a native bomb ability or Fast Bombs mode");
                    row["at10"] = OfferedAtNextLevel(unit, alchemist, converted);
                    if (fullRoster)
                        foreach (int level in new[] { 12, 16 })
                        {
                            AdvanceGraphUnit(unit, alchemist, level - 1);
                            row["at" + level] = OfferedAtNextLevel(unit, alchemist, converted);
                            if (chemistView) Expect(!row["at" + level]["bombRouteSelectable"].Any(),
                                "forbidden native route offered at level " + level);
                        }
                    AdvanceGraphUnit(unit, alchemist, 19);
                    row["at20"] = OfferedAtNextLevel(unit, alchemist, converted);
                    if (fullRoster)
                    {
                        foreach (int level in new[] { 2, 4, 6, 8, 10, 12, 16, 20 })
                        {
                            var selections = row["at" + level]["selections"] as JObject;
                            var discoveries = selections?.Properties().Select(x => x.Value)
                                .Where(x => (string)x["selectionGuid"] == "cd86c437488386f438dcc9ae727ea2a6").ToArray();
                            Expect(discoveries != null && (level == 20 || discoveries.Length > 0),
                                "missing discovery list at " + level);
                            foreach (var discovery in discoveries ?? new JToken[0])
                            {
                                Expect(ValidDiscoveryOffers(discovery, chemistView, conversionIds), "wrong visible IDs at " + level);
                                foreach (var conversion in converted)
                                {
                                    var gate = conversion.ComponentsArray.OfType<PrerequisiteClassLevel>()
                                        .FirstOrDefault(g => g.CharacterClass == alchemist);
                                    bool eligible = chemistView && (gate == null || level >= gate.Level) &&
                                        !row["at" + level]["ownedConversions"].Values<string>().Contains(conversion.AssetGuid);
                                    var visible = discovery["roster"].Where(x => (string)x["id"] == conversion.AssetGuid).ToArray();
                                    Expect(visible.Length <= 1 && visible.Count(x => (bool)x["available"]) == (eligible ? 1 : 0),
                                        "eligibility mismatch at " + level + " for " + conversion.AssetGuid);
                                }
                            }
                        }
                    }
                    row["bombsFact"] = HasGuid(unit, BombsFeatureGuid);
                    if (pairView)
                        // Read before Retained25 injects facts. Call of the Wild requires Mutagen for these three.
                        foreach (string id in new[] { "76c61966afdd82048911f3d63c6fe0bc", "e3f460ea61fcc504183c7d6818bbbf7a", "fd5f7b37ab4301c48a88cc196ee5f0ce" })
                            Expect(!new[] { 2, 4, 6, 8, 10, 12, 16, 20 }.Any(level => ((JObject)row["at" + level]["selections"]).Properties()
                                .Any(x => x.Value["selectableIds"].Values<string>().Contains(id))), "a mutagen discovery without Mutagen: " + id);
                    if(fullRoster) Retained25(unit,row,chemistView);
                    RemoveWitness(unit);
                }
                catch (Exception exception)
                {
                    row["error"] = exception.GetType().Name + ": " + exception.Message;
                    findings.Add("Discovery comparison failed for " + configuration.Key + ": " + row["error"]);
                }
                yield return null;
            }
            var gunChemists = alchemist.Archetypes.Where(value => value.AssetGuid == GunChemistArchetypeGuid ||
                value.AssetGuid == ToxicantPairGuid).Select(value => (JObject)rows[value.name]).ToArray();
            JObject chemist = gunChemists.FirstOrDefault();
            Expect(gunChemists.Length == (stacked ? 2 : 1), "the Gun Chemist graph could not be read");
            foreach (JObject view in gunChemists)
            {
                Expect(view != null && view["error"] == null, "a Gun Chemist graph could not be read");
                if (view == null || view["error"] != null) continue;
                chemist = view;
                Expect(((JObject)view["at9"]["selections"]).Properties().Any(x => (string)x.Value["selectionGuid"] == BasicFeatSelectionGuid &&
                    x.Value["selectableIds"].Values<string>().Contains(AbilityFocusBombsGuid)), "Ability Focus (Bombs) is not offered to a Gun Chemist");
                Expect(((JArray)chemist["at9"]["bombRouteSelectable"]).Count == 0 &&
                    ((JArray)chemist["at10"]["bombRouteSelectable"]).Count == 0 && ((JArray)chemist["at20"]["bombRouteSelectable"]).Count == 0 &&
                    !(bool)chemist["bombsFact"], "the Gun Chemist is offered a native bomb route: " + chemist["at10"]["bombRouteSelectable"] + chemist["at20"]["bombRouteSelectable"]);
            }
            var firearmsClass = Blueprint<BlueprintCharacterClass>("class");
            var firearmControls = new JObject();
            rows["gunslingerControls"] = firearmControls;
            foreach (var archetype in new BlueprintArchetype[] { null }.Concat(firearmsClass.Archetypes))
            {
                var unit = SpawnFriendly("GunslingerGraph" + (++index), Near(-2f, 2f));
                Level(unit, firearmsClass, archetype, 1);
                var descriptor = DescribeLifecycle(unit);
                firearmControls[archetype == null ? "base" : archetype.name] = descriptor;
                descriptor["level"] = unit.Descriptor.Progression.GetClassLevel(firearmsClass);
                descriptor["ownedArchetypes"] = new JArray(unit.Descriptor.Progression.Classes
                    .Where(c => c.CharacterClass == firearmsClass).SelectMany(c => c.Archetypes).Select(a => a.AssetGuid));
                int recipes = (bool)descriptor["gunsmithing"] ? 1 : 0;
                Expect((int)descriptor["level"] == 1 && (archetype == null || ((JArray)descriptor["ownedArchetypes"]).Values<string>().Contains(archetype.AssetGuid)) &&
                    !(bool)descriptor["ordnance"] && !(bool)descriptor["isGunChemist"] &&
                    (int)descriptor["craftFlareFacts"] == recipes && (int)descriptor["craftDragonFacts"] == recipes &&
                    (!(bool)descriptor["classGrit"] || (bool)descriptor["mayFire"]),
                    "Gunslinger control changed grants or firing authority for " + (archetype == null ? "base" : archetype.name));
                RemoveWitness(unit);
                yield return null;
            }
            JObject baseline = (JObject)rows["base"];
            var ordinaryGrants=baseline?["retained"] as JObject;
            rows["retainedPair"]=gunChemists.All(view =>
            {
                var chemistGrants=view?["retained"] as JObject;
                return ordinaryGrants!=null && chemistGrants!=null && ordinaryGrants.Count==14 && chemistGrants.Count==14 &&
                    ordinaryGrants.Properties().All(p=>JToken.DeepEquals(p.Value,chemistGrants[p.Name]));
            });
            Expect((bool)rows["retainedPair"],"retained components or action grants differed from Alchemist");
            Expect(baseline != null && baseline["error"] == null && ((JArray)baseline["at10"]["bombRouteSelectable"]).Count > 0,
                "the base Alchemist control lost its native bomb offers (the exclusion must be the archetype's)");
            // Preserve the catalog and ordinary controls even on a profile mismatch.
            var archetypeForProfile = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            var creation = new JObject();
            rows["creationProfile"] = creation;
            var fresh = StarterCompanion(Near(2f, 0f));
            LevelWith(fresh, alchemist, 1, new Pick[0], creation, false, archetypeForProfile, finishAlchemist: true);
            ObserveProfile(creation, alchemist, stacked);
            creation["committed"] = (bool)DescribeLifecycle(fresh)["isGunChemist"];
            RemoveWitness(fresh);
            var retrain = new JObject();
            rows["respecProfile"] = retrain;
            foreach (object wait in RespecInto(rows, "orderRespec", new Pick[0], null, alchemist,
                (controller, evidence) =>
                {
                    ObserveProfile(retrain, controller.State.SelectedClass, stacked);
                    return CompleteRespec(controller, evidence, archetypeForProfile);
                })) yield return wait;
            retrain["committed"] = RespecCommitted(rows, "orderRespec") &&
                (bool)DescribeLifecycle(Game.Instance.Player.MainCharacter.Value)["isGunChemist"];
            Expect((bool)rows["profileMatched"] && new[] { creation, retrain }.All(view =>
                (bool?)view["profileMatched"] == true && (bool?)view["committed"] == true),
                "Profile, order or committed creation/respec not established. See independent observations.");
        }

        /// <summary>Native level-ups from the current level to 19 (the same quick path as Level, continuing).</summary>
        private static void AdvanceGraphUnit(UnitEntityData unit, BlueprintCharacterClass characterClass, int targetLevel)
        {
            System.Reflection.MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            for (int level = unit.Descriptor.Progression.GetClassLevel(characterClass) + 1; level <= targetLevel; level++)
            {
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                    LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    controller.SelectClass(characterClass, false);
                    controller.ApplyClassMechanics();
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally { controller.Cancel(); }
            }
        }
    }
}
