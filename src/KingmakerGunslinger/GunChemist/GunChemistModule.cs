using System;
using System.IO;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using UnityEngine;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using UnityModManagerNet;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Registers the Gun Chemist after the core blueprint bootstrap and after other mods' library patches settle (first
    /// UMM update once the bootstrap completed), following the late-registration pattern of DualPistolSelection. The
    /// identities always register, so existing saves resolve them; the archetype is offered on the native Alchemist only
    /// while the Gunslinger module is enabled (it supplies firearm proficiency, Gunsmithing and the firearms).
    /// </summary>
    internal static class GunChemistModule
    {
        private static readonly object Gate = new object();
        private static ModContext _context;
        private static bool _installed, _completed;
        private static string _status = "pending";

        internal static string Status { get { lock (Gate) return _status; } }
        internal static bool Published { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null) return;
            lock (Gate)
            {
                _context = context;
                if (_installed) return;
                _installed = true;
            }
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            ModContext context;
            lock (Gate)
            {
                if (_completed) return;
                context = _context;
            }
            if (context == null || !BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            string status;
            try
            {
                status = BlueprintBootstrap.IsFailed ? "blocked: core blueprint initialization failed"
                    : Initialize(context, BlueprintBootstrap.Library);
            }
            catch (Exception exception)
            {
                status = "failed: " + exception.GetType().Name;
                context.Logger.Failure("gun-chemist", "initialize-failed",
                    "The Gun Chemist could not start; the archetype is not offered and no ordnance is applied.", exception);
            }
            lock (Gate)
            {
                _completed = true;
                _status = status;
            }
            context.ModEntry.OnUpdate -= OnUpdate;
        }

        private static string Initialize(ModContext context, LibraryScriptableObject library)
        {
            if (BlueprintBootstrap.FirearmProficiency == null || BlueprintBootstrap.GunslingerClass == null ||
                BlueprintBootstrap.GunslingerClass.Gunsmithing == null)
                return "blocked: firearm proficiency or Gunsmithing is unavailable";
            string modDirectory = Path.GetDirectoryName(context.Assembly.Location);
            BlueprintManifest manifest = BlueprintManifest.Load(modDirectory);
            var registry = new BlueprintRegistry(library, manifest, context.Logger);
            RegistrationJournal.Run(registry.RollbackAll, changes =>
            {
                var set = GunChemistBlueprints.Register(library, registry, BlueprintBootstrap.FirearmProficiency,
                    BlueprintBootstrap.GunslingerClass.Gunsmithing, changes);
                AlchemicalCartridgeRuntime.Register(library, registry, changes);
                // Keep strict sprite validation inside the same transaction as grants and publication.
                OwnedIconAssignments.ApplyGunChemist(registry);
                OrdnanceConversionRuntime.Configure(library, changes);
                int ifrit = ExcludeFromBombFavoredClassOption(library, manifest, set);
                GunChemistRuntime.Configure(set);
                bool publish = context.FeatureModules.Active.Gunslinger;
                GunChemistBlueprints.OfferDiscoveries(library, set, publish);
                changes.Assign(Published, value => Published = value,
                    Publish(set.AlchemistClass, set.Archetype, publish, changes));
                context.Logger.Info("gun-chemist", "ready", "archetype=" + set.Archetype.AssetGuid + ";published=" +
                    Published + ";gunslingerModule=" + publish + ";alchemistArchetypes=" +
                    string.Join(",", set.AlchemistClass.Archetypes.Select(value => value.name).ToArray()) +
                    ";ifritBombDamageExcluded=" + ifrit);
            });
            return "ready";
        }

        internal static readonly string[] BombFavoredClassSymbols = {
            "KMG.FavoredClass.Alchemist.BombDamage.Partial", "KMG.FavoredClass.Alchemist.BombDamage.Full" };

        /// <summary>
        /// The mod's Ifrit "+1 bomb damage" favored-class option raises native bomb damage only, which a Gun Chemist does
        /// not have: it stays unavailable to this archetype (as to Vivisectionists), by one appended exclusion on each of
        /// its two leaves. Returns how many leaves carry it (0 when the Favored Class module did not publish them).
        /// </summary>
        internal static int ExcludeFromBombFavoredClassOption(LibraryScriptableObject library, BlueprintManifest manifest,
            GunChemistBlueprintSet set)
        {
            int excluded = 0;
            foreach (string symbol in BombFavoredClassSymbols)
            {
                BlueprintManifestEntry entry = manifest.ResolveActive(symbol, typeof(BlueprintFeature));
                BlueprintScriptableObject found;
                if (!library.BlueprintsByAssetId.TryGetValue(entry.Id.Value, out found)) continue;
                var leaf = found as BlueprintFeature;
                if (leaf == null) throw new InvalidOperationException(symbol + " is not a feature.");
                BlueprintComponent[] components = leaf.ComponentsArray ?? Array.Empty<BlueprintComponent>();
                if (!components.OfType<PrerequisiteNoArchetype>().Any(value => ReferenceEquals(value.Archetype, set.Archetype)))
                {
                    var exclusion = ScriptableObject.CreateInstance<PrerequisiteNoArchetype>();
                    exclusion.name = "$" + leaf.name + "_NoGunChemist";
                    exclusion.CharacterClass = set.AlchemistClass;
                    exclusion.Archetype = set.Archetype;
                    exclusion.Group = Prerequisite.GroupType.All;
                    set.Registration.Assign(leaf.ComponentsArray, value => leaf.ComponentsArray = value,
                        components.Concat(new BlueprintComponent[] { exclusion }).ToArray());
                }
                excluded++;
            }
            return excluded;
        }

        internal static BlueprintArchetype[] Constituents(BlueprintArchetype candidate, BlueprintArchetype[] catalog)
        {
            foreach (var component in candidate.ComponentsArray ?? Array.Empty<BlueprintComponent>())
            {
                if (component == null) continue;
                var type = component.GetType();
                if (type.FullName != "ZFavoredClass.StackingArchetypes+CombineArchetypes" ||
                    type.Assembly.GetName().Name != "ZFavoredClass") continue;
                var field = type.GetField("archetypes", System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field == null || field.FieldType != typeof(BlueprintArchetype[])) continue;
                var parts = (BlueprintArchetype[])field.GetValue(component);
                if (parts == null || parts.Length < 2 || parts.Distinct().Count() != parts.Length ||
                    parts.Any(part => part == null || ReferenceEquals(part, candidate) ||
                        !catalog.Any(value => ReferenceEquals(value, part)))) continue;
                return parts;
            }
            return Array.Empty<BlueprintArchetype>();
        }

        /// <summary>Inserts the archetype before the first verified combination once to the native Alchemist's archetype list (module on), never duplicating
        /// or replacing another identity.</summary>
        internal static bool Publish(BlueprintCharacterClass alchemist, BlueprintArchetype archetype, bool publish,
            RegistrationJournal changes)
        {
            BlueprintArchetype[] before = alchemist.Archetypes ?? Array.Empty<BlueprintArchetype>();
            // Unity also treats a destroyed native object as null.
            if (before.Any(value => value == null))
                throw new InvalidOperationException("The Alchemist archetype catalog contains a null identity.");
            BlueprintArchetype[] after = RegistrationJournal.Archetypes(before, archetype, publish,
                value => value.AssetGuid, value => Constituents(value, before).Length >= 2);
            changes.Assign(alchemist.Archetypes, value => alchemist.Archetypes = value, after);
            return alchemist.Archetypes.Count(value => ReferenceEquals(value, archetype)) == 1;
        }
    }
}
