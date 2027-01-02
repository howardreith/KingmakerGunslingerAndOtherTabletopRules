using System;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Presentation;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>Maps technical reload decisions to short player-facing text.</summary>
    internal static class ReloadPlayerFacingReasonPolicy
    {
        [ThreadStatic] private static string _lastReason;

        internal static string ForPlan(FirearmReloadPlan plan)
        {
            if (plan == null) return "Cannot reload now.";
            switch (plan.Status)
            {
                case FirearmReloadPlanStatus.Wrecked:
                    return "That firearm is wrecked.";
                case FirearmReloadPlanStatus.AlreadyLoaded:
                    return "That firearm is already loaded.";
                case FirearmReloadPlanStatus.MissingAmmunition:
                    return plan.Profile != null && plan.Profile.SourceKind == ReloadAmmunitionSourceKind.GhostbaneBullet &&
                        plan.Inventory != null && plan.Inventory.GhostbaneBullets > 0 ? "No black powder." : MissingAmmunition(plan.Profile);
                case FirearmReloadPlanStatus.MixedAmmunition:
                    return "That firearm has different ammunition loaded.";
                case FirearmReloadPlanStatus.IncompatibleAmmunition:
                    return "Choose ammunition that fits this firearm.";
                default:
                    return "Cannot reload now.";
            }
        }

        internal static string MissingAmmunition(ReloadAmmunitionProfile profile)
        {
            switch (profile == null ? ReloadAmmunitionSourceKind.LooseBasic : profile.SourceKind)
            {
                case ReloadAmmunitionSourceKind.PaperCartridge: return "No paper cartridges.";
                case ReloadAmmunitionSourceKind.FlareCartridge: return "No flare cartridges.";
                case ReloadAmmunitionSourceKind.DragonsBreathCartridge: return "No dragon's breath cartridges.";
                case ReloadAmmunitionSourceKind.GhostbaneBullet: return "No Ghostbane Bullets.";
                default: return "No loose ammunition.";
            }
        }

        internal static string ForExactFirearmFailure()
        { return "Equip one firearm."; }

        internal static string ForQueuedPlanChange()
        { return "Reload setup changed. Try again."; }

        internal static void Remember(string reason)
        {
            switch (reason)
            {
                case "No paper cartridges.": reason = "Out of paper cartridges. Turn off Use Paper Cartridges to load loose ammunition."; break;
                case "No flare cartridges.": reason = "Out of flare cartridges. Turn off cartridges to load loose ammunition."; break;
                case "No dragon's breath cartridges.": reason = "Out of Dragon’s Breath cartridges. Turn off cartridges to load loose ammunition."; break;
                case "No Ghostbane Bullets.": reason = "Out of your own Ghostbane Bullets. Turn off Use Ghostbane Bullets to load loose ammunition."; break;
            }
            _lastReason = PlayerFacingTextPolicy.IsScreenSafe(reason) ?
                reason : "Cannot reload now.";
        }

        internal static string CurrentOrFallback()
        {
            return PlayerFacingTextPolicy.IsScreenSafe(_lastReason) ?
                _lastReason : "Cannot reload now.";
        }
    }
}
