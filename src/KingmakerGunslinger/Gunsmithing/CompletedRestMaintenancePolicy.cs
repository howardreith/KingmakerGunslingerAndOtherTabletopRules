using System;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Gunsmithing
{
    internal enum CompletedRestMaintenanceStatus
    {
        NotARestCompletion = 0,
        NoCapableRepairer = 1,
        NoRepairKit = 2,
        MaintenanceDue = 3
    }

    internal enum CompletedRestItemDecision
    {
        SkipNormal = 0,
        RestoreBroken = 1,
        RestoreWrecked = 2
    }

    /// <summary>
    /// Pure decisions for automatic firearm maintenance after a genuine
    /// completed full rest. Only a successful, uninterrupted, non-skip-time
    /// rest qualifies; a participating capable gunsmith plus at least one
    /// reusable Gunsmith's Kit restore the party's carried Broken and Wrecked
    /// firearms directly to Normal (a Wrecked firearm stays unloaded).
    /// </summary>
    internal static class CompletedRestMaintenancePolicy
    {
        internal static CompletedRestMaintenanceStatus EvaluateRest(
            bool restSucceeded,
            bool interruptedByEncounter,
            bool skipTime,
            bool hasCapableRepairer,
            bool hasRepairKit)
        {
            if (!restSucceeded || interruptedByEncounter || skipTime)
            {
                return CompletedRestMaintenanceStatus.NotARestCompletion;
            }

            if (!hasCapableRepairer)
            {
                return CompletedRestMaintenanceStatus.NoCapableRepairer;
            }

            if (!hasRepairKit)
            {
                return CompletedRestMaintenanceStatus.NoRepairKit;
            }

            return CompletedRestMaintenanceStatus.MaintenanceDue;
        }

        internal static CompletedRestItemDecision EvaluateItem(
            FirearmCondition actualCondition)
        {
            if (!Enum.IsDefined(typeof(FirearmCondition), actualCondition))
            {
                throw new ArgumentOutOfRangeException("actualCondition");
            }

            switch (actualCondition)
            {
                case FirearmCondition.Normal:
                    return CompletedRestItemDecision.SkipNormal;
                case FirearmCondition.Broken:
                    return CompletedRestItemDecision.RestoreBroken;
                default:
                    return CompletedRestItemDecision.RestoreWrecked;
            }
        }

        /// <summary>
        /// A blocked explanation is owed only when a genuine rest completed
        /// while damaged carried firearms could not be restored.
        /// </summary>
        internal static bool ShouldReportBlocked(
            CompletedRestMaintenanceStatus status,
            int damagedCarriedCount)
        {
            return damagedCarriedCount > 0 &&
                (status == CompletedRestMaintenanceStatus.NoCapableRepairer ||
                    status == CompletedRestMaintenanceStatus.NoRepairKit);
        }

        internal static string DescribeRestored(
            int restoredBroken,
            int restoredWrecked,
            int failed)
        {
            if (restoredBroken < 0 || restoredWrecked < 0 || failed < 0)
            {
                throw new ArgumentOutOfRangeException(
                    "Restoration counts cannot be negative.");
            }

            int restored = restoredBroken + restoredWrecked;
            if (restored == 0 && failed == 0)
            {
                return null;
            }

            return restored == 0
                ? "The party could not repair any damaged firearms during this rest."
                : string.Format(
                    "The party repaired {0} firearm{1} during the rest ({2} Broken, {3} Wrecked){4}.",
                    restored,
                    restored == 1 ? string.Empty : "s",
                    restoredBroken,
                    restoredWrecked,
                    failed == 0
                        ? string.Empty
                        : ". " + failed + " repair" +
                            (failed == 1 ? string.Empty : "s") + " failed");
        }

        internal static string DescribeBlocked(
            CompletedRestMaintenanceStatus status,
            int damagedCarriedCount)
        {
            if (!ShouldReportBlocked(status, damagedCarriedCount))
            {
                return null;
            }

            return status == CompletedRestMaintenanceStatus.NoRepairKit
                ? string.Format(
                    "The party needs a Gunsmith's Kit to repair {0} damaged firearm{1}.",
                    damagedCarriedCount,
                    damagedCarriedCount == 1 ? string.Empty : "s")
                : string.Format(
                    "No gunsmith rested with the party to repair {0} damaged firearm{1}.",
                    damagedCarriedCount,
                    damagedCarriedCount == 1 ? string.Empty : "s");
        }
    }
}
