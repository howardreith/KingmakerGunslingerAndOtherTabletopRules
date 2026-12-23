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
    /// choice resolves. A failure here rolls back only these identities.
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
            BlueprintRegistry registry = null;
            try
            {
                registry = new BlueprintRegistry(BlueprintBootstrap.Library,
                    BlueprintManifest.Load(Path.GetDirectoryName(
                        context.Assembly.Location)), context.Logger);
                HeirloomWeaponBlueprintSet katana =
                    HeirloomWeaponBlueprints.RegisterKatana(registry,
                        BlueprintBootstrap.EasternWeapons.Families.Single(
                            value => value.Family == EasternWeaponFamily.Katana)
                            .Entries.Single(value => value.Spec.Kind ==
                                EasternWeaponGenericKind.Masterwork).Item);
                HeirloomWeaponBlueprintSet spear =
                    HeirloomWeaponBlueprints.RegisterElvenBranchedSpear(
                        BlueprintBootstrap.Library, registry,
                        BlueprintBootstrap.ElvenBranchedSpears.Entries.Single(
                            value => value.Spec.Kind ==
                                ElvenBranchedSpearItemKind.Masterwork).Item);
                EasternWeaponProficiencyRuntime.ConfigureTwoHandedKatana(
                    katana.Proficiency);
                Katana = katana;
                ElvenBranchedSpear = spear;
                context.Logger.Info(Area, "initialize.complete",
                    "registered=" + registry.RegisteredCount);
            }
            catch (Exception exception)
            {
                if (registry != null) registry.RollbackAll();
                context.Logger.Failure(Area, "initialize.failed",
                    "The Katana and Elven Branched Spear heirlooms could not start; their changes were rolled back and other modules continue.",
                    exception);
            }
        }
    }
}
