using System;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.EasternWeapons;
using KingmakerGunslinger.ElvenBranchedSpear;
using UnityModManagerNet;

namespace KingmakerGunslinger.HeirloomWeapons
{
    /// <summary>
    /// Registers the Katana and Elven Branched Spear heirlooms after the core
    /// bootstrap and before any save can load. They always register, with or
    /// without Favored Class and whatever the module settings, so a saved
    /// choice resolves. Each weapon has its own registry, so a failure rolls
    /// back only that weapon.
    /// </summary>
    internal static class HeirloomWeaponModule
    {
        private const string Area = "heirloom-weapons";
        private static readonly object Gate = new object();
        private static ModContext _context;
        private static bool _attempted;

        internal static HeirloomWeaponBlueprintSet Katana { get; private set; }

        internal static HeirloomWeaponBlueprintSet ElvenBranchedSpear
        { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null) throw new ArgumentNullException("context");
            lock (Gate)
            {
                if (_context != null) return;
                _context = context;
            }
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry,
            float delta)
        {
            if (!BlueprintBootstrap.IsInitialized &&
                !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= OnUpdate;
            if (BlueprintBootstrap.IsFailed)
                _context.Logger.Warning(Area, "initialize.skipped",
                    "The core blueprint initialization failed.");
            EnsureRegistered(_context);
        }

        /// <summary>
        /// Runs once. Publication calls it too, because another optional-mod
        /// coordinator can ask for publication earlier in the same update.
        /// </summary>
        internal static void EnsureRegistered(ModContext context)
        {
            lock (Gate)
            {
                if (_attempted || context == null ||
                    !BlueprintBootstrap.IsInitialized) return;
                _attempted = true;
            }
            BlueprintManifest manifest;
            try
            {
                manifest = BlueprintManifestGeneration.Shared.For(
                    BlueprintBootstrap.Library, Path.GetDirectoryName(
                    context.Assembly.Location));
            }
            catch (Exception exception)
            {
                Failed(context, "manifest", exception);
                return;
            }
            Katana = Register(context, manifest,
                HeirloomWeaponBlueprints.KatanaKey, registry =>
                {
                    HeirloomWeaponBlueprintSet set =
                        HeirloomWeaponBlueprints.RegisterKatana(registry,
                            BlueprintBootstrap.EasternWeapons.Families.Single(
                                value => value.Family ==
                                    EasternWeaponFamily.Katana).Entries.Single(
                                value => value.Spec.Kind ==
                                    EasternWeaponGenericKind.Masterwork).Item);
                    EasternWeaponProficiencyRuntime.ConfigureTwoHandedKatana(
                        set.Proficiency);
                    return set;
                });
            ElvenBranchedSpear = Register(context, manifest,
                HeirloomWeaponBlueprints.ElvenBranchedSpearKey, registry =>
                    HeirloomWeaponBlueprints.RegisterElvenBranchedSpear(
                        BlueprintBootstrap.Library, registry,
                        BlueprintBootstrap.ElvenBranchedSpears.Entries.Single(
                            value => value.Spec.Kind ==
                                ElvenBranchedSpearItemKind.Masterwork).Item));
        }

        private static HeirloomWeaponBlueprintSet Register(ModContext context,
            BlueprintManifest manifest, string key,
            Func<BlueprintRegistry, HeirloomWeaponBlueprintSet> register)
        {
            BlueprintRegistry registry = null;
            try
            {
                registry = new BlueprintRegistry(BlueprintBootstrap.Library,
                    manifest, context.Logger);
                HeirloomWeaponBlueprintSet set = register(registry);
                context.Logger.Info(Area, "initialize.complete", "weapon=" +
                    key + ";registered=" + registry.RegisteredCount);
                return set;
            }
            catch (Exception exception)
            {
                if (registry != null)
                    try { registry.RollbackAll(); }
                    catch (Exception rollback)
                    { exception = new AggregateException(exception, rollback); }
                Failed(context, key, exception);
                return null;
            }
        }

        private static void Failed(ModContext context, string key,
            Exception exception)
        {
            context.Logger.Failure(Area, "initialize.failed", "weapon=" + key +
                ";this heirloom could not start and is not offered; other modules continue.",
                exception);
        }
    }
}
