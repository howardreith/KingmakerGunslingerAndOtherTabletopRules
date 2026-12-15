using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Gunsmithing
{
    // The main character carries the entire party's starter history. A detached respec
    // replaces its UnitParts, even if the character takes no qualifying class on return.
    internal sealed class StarterRespecHistory
    {
        internal readonly BatteredFirearmOwnershipRecord[] Records;
        internal readonly string[] Receipts;

        internal StarterRespecHistory(IEnumerable<BatteredFirearmOwnershipRecord> records,
            IEnumerable<string> receipts)
        {
            Records = records.Select(record => record.Clone()).ToArray();
            Receipts = receipts.ToArray();
        }

        internal StarterRespecHistory Merge(StarterRespecHistory current)
        {
            var ledger = new BatteredFirearmOwnershipLedger();
            foreach (var record in current.Records.Concat(Records))
                ledger.Bind(new FirearmItemId(record.ItemId), new OriginatingUnitId(record.OwnerId));
            return new StarterRespecHistory(ledger.Snapshot(),
                current.Receipts.Union(Receipts, StringComparer.Ordinal));
        }
    }

    internal sealed class BatteredFirearmOwnershipLedger
    {
        private readonly List<BatteredFirearmOwnershipRecord> _records;

        internal BatteredFirearmOwnershipLedger()
        {
            _records = new List<BatteredFirearmOwnershipRecord>();
        }

        internal int Count { get { return _records.Count; } }

        internal bool Bind(FirearmItemId itemId, OriginatingUnitId ownerId)
        {
            Require(itemId, ownerId);
            BatteredFirearmOwnershipRecord existing = Find(itemId);
            if (existing == null)
            {
                _records.Add(new BatteredFirearmOwnershipRecord(itemId, ownerId));
                return true;
            }
            if (string.Equals(existing.OwnerId, ownerId.Value, StringComparison.Ordinal))
                return false;
            throw new InvalidOperationException(
                "A battered firearm cannot be rebound to a different originating unit.");
        }

        internal bool TryGetOwner(FirearmItemId itemId, out OriginatingUnitId ownerId)
        {
            if (itemId == null) throw new ArgumentNullException("itemId");
            BatteredFirearmOwnershipRecord existing = Find(itemId);
            ownerId = existing == null ? null : new OriginatingUnitId(existing.OwnerId);
            return existing != null;
        }

        internal bool HasReceipt(OriginatingUnitId ownerId)
        {
            if (ownerId == null) throw new ArgumentNullException("ownerId");
            return _records.Any(record => string.Equals(record.OwnerId,
                ownerId.Value, StringComparison.Ordinal));
        }

        internal bool Remove(FirearmItemId itemId, OriginatingUnitId ownerId)
        {
            Require(itemId, ownerId);
            BatteredFirearmOwnershipRecord existing = Find(itemId);
            if (existing == null) return false;
            if (!string.Equals(existing.OwnerId, ownerId.Value, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "Battered firearm ownership removal requires the exact originating unit.");
            return _records.Remove(existing);
        }

        internal BatteredFirearmOwnershipRecord[] Snapshot()
        {
            return _records.Select(record => record.Clone()).ToArray();
        }

        private BatteredFirearmOwnershipRecord Find(FirearmItemId itemId)
        {
            BatteredFirearmOwnershipRecord[] matches = _records.Where(record =>
                string.Equals(record.ItemId, itemId.Value, StringComparison.Ordinal)).ToArray();
            if (matches.Length > 1)
                throw new InvalidOperationException("The battered firearm ownership ledger contains duplicate item identities.");
            return matches.Length == 0 ? null : matches[0];
        }

        private static void Require(FirearmItemId itemId, OriginatingUnitId ownerId)
        {
            if (itemId == null) throw new ArgumentNullException("itemId");
            if (ownerId == null) throw new ArgumentNullException("ownerId");
        }
    }
}
