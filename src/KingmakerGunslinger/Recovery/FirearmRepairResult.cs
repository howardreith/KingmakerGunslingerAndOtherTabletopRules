using System;
using System.Globalization;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Recovery
{
    /// <summary>
    /// Immutable result of one player-facing unified repair attempt. Rejected results prove
    /// that neither the exact firearm state nor the reusable Gunsmith's Kit count changed.
    /// </summary>
    internal sealed class FirearmRepairResult
    {
        internal FirearmRepairResult(
            FirearmRepairStatus status,
            FirearmState beforeState,
            FirearmState afterState,
            RepairKitInventorySnapshot beforeInventory,
            RepairKitInventorySnapshot afterInventory)
        {
            if (!Enum.IsDefined(typeof(FirearmRepairStatus), status))
            {
                throw new ArgumentOutOfRangeException(
                    "status",
                    status,
                    "Unknown firearm-repair status.");
            }

            Status = status;
            BeforeState = beforeState ?? throw new ArgumentNullException("beforeState");
            AfterState = afterState ?? throw new ArgumentNullException("afterState");
            BeforeInventory = beforeInventory ?? throw new ArgumentNullException("beforeInventory");
            AfterInventory = afterInventory ?? throw new ArgumentNullException("afterInventory");

            if (status == FirearmRepairStatus.Repaired)
            {
                if ((BeforeState.Condition != FirearmCondition.Broken &&
                        BeforeState.Condition != FirearmCondition.Wrecked) ||
                    AfterState.Condition != FirearmCondition.Normal ||
                    AfterState.LoadedRounds != BeforeState.LoadedRounds ||
                    AfterState.LoadedAmmunition != BeforeState.LoadedAmmunition ||
                    !Equals(AfterState.Barrels, BeforeState.Barrels) ||
                    AfterInventory.RepairKits != BeforeInventory.RepairKits)
                {
                    throw new ArgumentException(
                        "A successful unified repair must change a Broken or Wrecked firearm to Normal, preserve its exact loaded ammunition, and consume nothing.");
                }
            }
            else if (BeforeState != AfterState ||
                !BeforeInventory.Equals(AfterInventory))
            {
                throw new ArgumentException(
                    "A rejected unified repair must leave exact firearm state and the reusable Gunsmith's Kit count unchanged.");
            }
        }

        internal FirearmRepairStatus Status { get; private set; }

        internal FirearmState BeforeState { get; private set; }

        internal FirearmState AfterState { get; private set; }

        internal RepairKitInventorySnapshot BeforeInventory { get; private set; }

        internal RepairKitInventorySnapshot AfterInventory { get; private set; }

        internal bool Succeeded
        {
            get { return Status == FirearmRepairStatus.Repaired; }
        }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "status={0}; beforeState=[{1}]; afterState=[{2}]; beforeInventory=[{3}]; afterInventory=[{4}]",
                Status,
                BeforeState,
                AfterState,
                BeforeInventory,
                AfterInventory);
        }
    }
}
