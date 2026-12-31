using System;
using System.IO;
using Kingmaker.Blueprints;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using UnityModManagerNet;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// Registers the spell on the first update after the core bootstrap, before any save can load. The identities always
    /// register, so saved references resolve. Publication to spell lists and vendors is separate.
    /// </summary>
    internal static class BlackTentaclesModule
    {
        private static ModContext s_context;
        private static bool s_installed;

        internal static string Status { get; private set; } = "pending";

        internal static string SettingsLabel(string startup, string publication)
        {
            if (startup.StartsWith("blocked:", StringComparison.Ordinal) || startup.StartsWith("failed:", StringComparison.Ordinal) ||
                publication == "failed") return "Black Tentacles could not load. See the mod log.";
            if (publication == "pending") return "Black Tentacles is still loading.";
            if (publication == "stood aside") return "Black Tentacles comes from another mod in this session.";
            return "Black Tentacles is " + (publication == "available" ? "available" : "off") + " in this session.";
        }

        internal static void Install(ModContext context)
        {
            if (context == null || s_installed) return;
            s_installed = true;
            s_context = context;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            s_context.ModEntry.OnUpdate -= OnUpdate;
            if (BlueprintBootstrap.IsFailed)
            {
                Status = "blocked: core blueprint initialization failed";
                return;
            }
            BlueprintRegistry registry = null;
            try
            {
                BlackTentaclesRuntime.VerifyContract();
                LibraryScriptableObject library = BlueprintBootstrap.Library;
                registry = new BlueprintRegistry(library,
                    BlueprintManifestGeneration.Shared.For(library, Path.GetDirectoryName(s_context.Assembly.Location)), s_context.Logger);
                BlackTentaclesRuntime.Blueprints = BlackTentaclesBlueprints.Register(library, registry);
                OwnedIconAssignments.ApplyBlackTentacles(registry);
                Status = "registered";
                s_context.Logger.Info("black-tentacles", "initialize.complete", "registered=" + registry.RegisteredCount + ";dismissal=" +
                    (BlackTentaclesControl.SharedDismissal == null ? "own" : "Dismiss Spell of Call of the Wild"));
                BlackTentaclesAccess.Publish(s_context, library, BlackTentaclesRuntime.Blueprints);
                MountedEscape.Install(s_context);
            }
            catch (Exception exception)
            {
                BlackTentaclesRuntime.Blueprints = null;
                Status = "failed: " + exception.GetType().Name;
                if (registry != null) registry.RollbackAll();
                s_context.Logger.Failure("black-tentacles", "initialize.failed",
                    "Black Tentacles could not start; its changes were rolled back and other modules continue.", exception);
            }
        }
    }
}
