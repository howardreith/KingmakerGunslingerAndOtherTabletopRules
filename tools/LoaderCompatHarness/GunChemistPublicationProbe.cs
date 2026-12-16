using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Only armed by the standalone publication-rollback harness request in an isolated startup.
        // A nested run of the actual initializer must unwind itself. This observer restores no product state.
        private static bool tryingRegistration, attemptedRegistration;
        private static readonly JObject RegistrationEvidence = new JObject();
        private const string PublicationModule = "KingmakerGunslinger.GunChemist.GunChemistModule";
        private const string ConversionRuntime = "KingmakerGunslinger.GunChemist.OrdnanceConversionRuntime";
        private const string CartridgeRuntime = "KingmakerGunslinger.GunChemist.AlchemicalCartridgeRuntime";
        private static readonly string[] ObservedRuntime = { GunChemistRuntimeType, CartridgeRuntime, ConversionRuntime };
        private static object[] Pointers()
        {
            return ObservedRuntime.Select(t => ProductStatic(t, t == ConversionRuntime ? "_natives" : "_set")).ToArray();
        }

        internal static void InstallPublicationFault(HarmonyInstance harmony)
        {
            var module = Product(PublicationModule);
            RegistrationEvidence["completedAtInstall"] = (bool)ProductStatic(PublicationModule, "_completed");
            harmony.Patch(module.GetMethod("Publish", Any), null, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("FailPublication", Any)));
            harmony.Patch(module.GetMethod("Initialize", Any), new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("TryPublication", Any)), null);
        }

        private static AddFacts Maintenance()
        {
            return ((BlueprintFeature)Member(ProductStatic(Bootstrap, "GunslingerClass"), "Gunsmithing"))
                .ComponentsArray.OfType<AddFacts>().Single(x => x.name == "$KMG_GrantGunsmithingMaintenance");
        }

        private static int MenuGrants()
        {
            return ((BlueprintFeature)Member(ProductStatic(Bootstrap, "GunslingerClass"), "Gunsmithing"))
                .ComponentsArray.OfType<AddFacts>().Where(g => g.Facts != null)
                .SelectMany(g => g.Facts).Count(f => f != null && f.AssetGuid == "ad3bd5d24e5844d89181eb660efad9c2");
        }

        private static void FailPublication()
        {
            if (!tryingRegistration) return;
            RegistrationEvidence["grantsDuring"] = Maintenance().Facts.Length;
            RegistrationEvidence["menuDuring"] = MenuGrants();
            RegistrationEvidence["configuredDuring"] = Pointers().All(x => x != null);
            throw new InvalidOperationException("controlled late publication failure");
        }

        private static void TryPublication(object __0, LibraryScriptableObject __1)
        {
            if (attemptedRegistration) return;
            attemptedRegistration = true;
            try
            {
                var all = __1.BlueprintsByAssetId;
                var alchemist = (BlueprintCharacterClass)all[AlchemistClassGuid];
                var selection = (BlueprintFeatureSelection)all["cd86c437488386f438dcc9ae727ea2a6"];
                var choices = selection.AllFeatures;
                var visible = selection.Features;
                var classes = alchemist.Archetypes;
                var original = all.ToArray();
                var features = original.Select(x => x.Value as BlueprintFeature).Where(x => x != null).Distinct().ToArray();
                var components = features.Select(x => x.ComponentsArray).ToArray();
                var grants = components.Where(x => x != null).SelectMany(x => x.OfType<AddFacts>()).Distinct().ToArray();
                var facts = grants.Select(x => x.Facts).ToArray();
                var runtime = Pointers();
                var row = RegistrationEvidence;
                row["registeredBefore"] = original.Length;
                row["sharedFeatures"] = features.Length;
                row["sharedGrants"] = grants.Length;
                row["grantsBefore"] = Maintenance().Facts.Length;
                row["menuBefore"] = MenuGrants();
                tryingRegistration = true;
                try { Product(PublicationModule).GetMethod("Initialize", Any).Invoke(null, new object[] { __0, __1 }); }
                catch (TargetInvocationException ex) { row["fault"] = ex.InnerException.Message; }
                finally { tryingRegistration = false; }
                row["catalogRestored"] = ReferenceEquals(choices, selection.AllFeatures) && ReferenceEquals(visible, selection.Features) &&
                    ReferenceEquals(classes, alchemist.Archetypes);
                row["registryRestored"] = all.Count == original.Length &&
                    original.All(x => all.ContainsKey(x.Key) && ReferenceEquals(x.Value, all[x.Key]));
                row["componentChanges"] = features.Where((x, index) => !ReferenceEquals(x.ComponentsArray, components[index])).Count();
                row["grantChanges"] = grants.Where((x, index) => !ReferenceEquals(x.Facts, facts[index])).Count();
                row["grantsAfterFault"] = Maintenance().Facts.Length;
                row["menuAfterFault"] = MenuGrants();
                row["runtimeRestored"] = Pointers().Select((x, index) => ReferenceEquals(x, runtime[index])).All(x => x);
            }
            catch (Exception ex) { RegistrationEvidence["error"] = ex.ToString(); }
        }

        private IEnumerator<object> GunChemistPublication()
        {
            var row = RegistrationEvidence;
            Record["publication"] = row;
            var grants = Maintenance().Facts;
            row["grantsAfterRetry"] = new JArray(grants.Select(x => x.AssetGuid));
            row["menuAfterRetry"] = MenuGrants();
            row["configuredAfterRetry"] = Pointers().All(x => x != null);
            var choices = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>("cd86c437488386f438dcc9ae727ea2a6");
            var option = (BlueprintFeature)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "ChemicalStability");
            row["ownedChoicesAfterRetry"] = choices.AllFeatures.Count(x => ReferenceEquals(x, option));
            Expect((bool?)row["completedAtInstall"] == false && (string)row["fault"] == "controlled late publication failure" && (bool)row["configuredDuring"] &&
                (int?)row["menuBefore"] == 0 && (int?)row["menuDuring"] == 1 &&
                (int?)row["menuAfterFault"] == 0 && (int?)row["menuAfterRetry"] == 1 &&
                (int)row["grantsBefore"] == 3 && (int)row["grantsDuring"] == 5 && (int)row["grantsAfterFault"] == 3 &&
                (bool)row["catalogRestored"] && (bool)row["registryRestored"] && (bool)row["runtimeRestored"] &&
                (int)row["componentChanges"] == 0 && (int)row["grantChanges"] == 0 && grants.Length == 5 &&
                grants.Distinct().Count() == 5 && (int)row["ownedChoicesAfterRetry"] == 1 && (bool)row["configuredAfterRetry"],
                "late failure did not restore shared references and allow a clean retry");
            yield break;
        }
    }
}
