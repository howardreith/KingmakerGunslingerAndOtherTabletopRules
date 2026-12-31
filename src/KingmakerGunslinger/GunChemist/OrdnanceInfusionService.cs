using System;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.GunChemist
{
    internal enum OrdnanceCarrierStatus
    {
        Absent = 0,
        Present = 1,
        /// <summary>Malformed, duplicated or unreadable metadata on the exact item. The base load is preserved; the layer is
        /// treated as absent and dropped once.</summary>
        Invalid = 2
    }

    internal sealed class OrdnanceCarrierRead
    {
        private OrdnanceCarrierRead(OrdnanceCarrierStatus status, OrdnanceInfusionRecord record, string reason)
        {
            Status = status;
            Record = record;
            Reason = reason ?? string.Empty;
        }

        internal static readonly OrdnanceCarrierRead Absent =
            new OrdnanceCarrierRead(OrdnanceCarrierStatus.Absent, null, null);

        internal static OrdnanceCarrierRead Present(OrdnanceInfusionRecord record)
        {
            if (record == null) throw new ArgumentNullException("record");
            return new OrdnanceCarrierRead(OrdnanceCarrierStatus.Present, record, null);
        }

        internal static OrdnanceCarrierRead Invalid(string reason)
        {
            return new OrdnanceCarrierRead(OrdnanceCarrierStatus.Invalid, null,
                string.IsNullOrWhiteSpace(reason) ? "Invalid infusion metadata." : reason);
        }

        internal OrdnanceCarrierStatus Status { get; private set; }
        internal OrdnanceInfusionRecord Record { get; private set; }
        internal string Reason { get; private set; }
    }

    /// <summary>
    /// Durable storage of the infusion on one exact item instance, keyed by item identity, never by blueprint, slot,
    /// wielder or an in-memory table. The Kingmaker adapter stores it as a hidden temporary enchantment on the item
    /// itself, so it moves with the item through hands, sets, inventory, transfer and save/load.
    /// </summary>
    internal interface IOrdnanceInfusionCarrier
    {
        OrdnanceCarrierRead Read(object item);

        /// <param name="creator">The exact creating character (opaque to the domain); the carrier binds the layer to it
        /// directly rather than re-resolving it from the record's identity.</param>
        void Attach(object item, OrdnanceInfusionRecord record, object creator);

        /// <summary>Removes every infusion layer from the exact item (none is not an error).</summary>
        void Remove(object item);
    }

    /// <summary>The creator's daily ordnance pool.</summary>
    internal interface IOrdnanceUses
    {
        int Remaining { get; }

        void Spend(int amount);

        void Restore(int amount);
    }

    /// <summary>
    /// The infused reload's own participant in the reload transaction: spends exactly one use and attaches exactly one
    /// record to the exact item after the base load is written, or undoes both.
    /// </summary>
    internal sealed class OrdnanceInfusionAttachment : IFirearmReloadAttachment
    {
        private readonly IOrdnanceInfusionCarrier _carrier;
        private readonly object _item;
        private readonly OrdnanceInfusionRecord _record;
        private readonly IOrdnanceUses _uses;
        private readonly object _creator;
        private bool _spent, _attached;

        internal OrdnanceInfusionAttachment(IOrdnanceInfusionCarrier carrier, object item,
            OrdnanceInfusionRecord record, IOrdnanceUses uses)
            : this(carrier, item, record, uses, null)
        {
        }

        internal OrdnanceInfusionAttachment(IOrdnanceInfusionCarrier carrier, object item,
            OrdnanceInfusionRecord record, IOrdnanceUses uses, object creator)
        {
            _creator = creator;
            _carrier = carrier ?? throw new ArgumentNullException("carrier");
            _item = item ?? throw new ArgumentNullException("item");
            _record = record ?? throw new ArgumentNullException("record");
            _uses = uses ?? throw new ArgumentNullException("uses");
        }

        internal OrdnanceInfusionRecord Record { get { return _record; } }

        public string Validate()
        {
            if (_uses.Remaining < 1) return "No alchemical ordnance use remains.";
            OrdnanceCarrierRead existing = _carrier.Read(_item);
            if (existing.Status != OrdnanceCarrierStatus.Absent)
                return "The exact firearm already carries an infusion layer (" + existing.Status + ").";
            return null;
        }

        public void Commit()
        {
            int before = _uses.Remaining;
            if (before < 1) throw new InvalidOperationException("No alchemical ordnance use remains at commit.");
            _spent = true;
            _uses.Spend(1);
            if (_uses.Remaining != before - 1)
                throw new InvalidOperationException("The ordnance pool did not debit exactly one use.");
            _attached = true;
            _carrier.Attach(_item, _record, _creator);
            OrdnanceCarrierRead verify = _carrier.Read(_item);
            if (verify.Status != OrdnanceCarrierStatus.Present || !_record.Equals(verify.Record))
                throw new InvalidOperationException("The exact firearm did not retain the attached infusion: " +
                    verify.Status + " " + verify.Reason);
        }

        public void Rollback()
        {
            Exception failure = null;
            if (_attached)
            {
                try { _carrier.Remove(_item); _attached = false; }
                catch (Exception exception) { failure = exception; }
            }
            if (_spent)
            {
                _uses.Restore(1);
                _spent = false;
            }
            if (failure != null)
                throw new InvalidOperationException("The infusion layer could not be removed during rollback.", failure);
        }
    }

    /// <summary>What the discharge seam learned and must do for one shot from one exact item.</summary>
    internal sealed class OrdnanceDischargeEvaluation
    {
        internal OrdnanceDischargeEvaluation(OrdnanceDischargeDecision decision, OrdnanceCarrierRead read)
        {
            Decision = decision;
            Read = read ?? throw new ArgumentNullException("read");
        }

        internal OrdnanceDischargeDecision Decision { get; private set; }
        internal OrdnanceCarrierRead Read { get; private set; }

        internal bool InvalidMetadata { get { return Read.Status == OrdnanceCarrierStatus.Invalid; } }
    }

    /// <summary>
    /// Moves the infusion from the exact item to the exact attack at the discharge, exactly once. A later reload, toggle,
    /// swapped item or owner never reinterprets an attack that already holds its snapshot.
    /// </summary>
    internal static class OrdnanceInfusionService
    {
        /// <summary>
        /// An item that replaces another one takes over its paid layer: the same record, never a new use, round or clock.
        /// An expired layer is not carried, so the replacement holds the plain round. An unreadable one may still be paid for:
        /// it is refused, never dropped in silence. The copy is written by the carrier because only it can keep the original
        /// context and deadline.
        /// </summary>
        internal static bool TransferPaidLayer(IOrdnanceInfusionCarrier carrier, object source, object target,
            decimal nowSeconds, Action copyLayer)
        {
            if (carrier == null) throw new ArgumentNullException("carrier");
            if (source == null) throw new ArgumentNullException("source");
            if (target == null) throw new ArgumentNullException("target");
            if (copyLayer == null) throw new ArgumentNullException("copyLayer");
            if (ReferenceEquals(source, target)) return false;
            OrdnanceCarrierRead paid = carrier.Read(source);
            OrdnanceCarrierRead existing = carrier.Read(target);
            if (paid.Status == OrdnanceCarrierStatus.Invalid)
                throw new InvalidOperationException("The original firearm's infusion cannot be read: " + paid.Reason);
            bool live = paid.Status == OrdnanceCarrierStatus.Present && !paid.Record.IsExpiredAt(nowSeconds);
            if (existing.Status != OrdnanceCarrierStatus.Absent)
            {
                // The provider may already have moved the item's state. The same record counts once; any other is refused.
                if (live && existing.Status == OrdnanceCarrierStatus.Present && paid.Record.Equals(existing.Record))
                    return true;
                throw new InvalidOperationException("The replacement firearm already carries another infusion layer.");
            }
            if (!live) return false;
            copyLayer();
            OrdnanceCarrierRead verify = carrier.Read(target);
            if (verify.Status != OrdnanceCarrierStatus.Present || !paid.Record.Equals(verify.Record))
                throw new InvalidOperationException("The replacement firearm did not keep the paid infusion: " +
                    verify.Status + " " + verify.Reason);
            return true;
        }

        internal static OrdnanceDischargeEvaluation Evaluate(IOrdnanceInfusionCarrier carrier, object item,
            decimal nowSeconds, bool wielderUsedAllowanceThisRound, bool fastOrdnanceSequenceAllowsRepeat)
        {
            if (carrier == null) throw new ArgumentNullException("carrier");
            if (item == null) throw new ArgumentNullException("item");
            OrdnanceCarrierRead read = carrier.Read(item);
            bool present = read.Status == OrdnanceCarrierStatus.Present;
            OrdnanceDischargeDecision decision = OrdnanceDischargePolicy.Decide(present,
                present && read.Record.IsExpiredAt(nowSeconds), wielderUsedAllowanceThisRound,
                fastOrdnanceSequenceAllowsRepeat);
            return new OrdnanceDischargeEvaluation(decision, read);
        }

        // Dead Shot has already reserved grit and the chamber. Until the delivery callback starts
        // both of these writes are reversible, including a Remove or marker write that mutates then throws.
        internal static void CommitPaidLayer(IOrdnanceInfusionCarrier carrier, object item,
            OrdnanceDischargeEvaluation evaluation, Action restoreLayer, Action mark, Action undoMark)
        {
            var paid = evaluation.Read.Record;
            if (evaluation.Decision != OrdnanceDischargeDecision.LiveDischarge ||
                paid == null || !paid.Equals(carrier.Read(item).Record))
                throw new InvalidOperationException("The paid infusion changed during Dead Shot.");
            bool marking = false;
            try
            {
                CommitFiredShot(carrier, item, evaluation);
                marking = true;
                mark();
            }
            catch (Exception failure)
            {
                Exception recovery = null;
                try { if (marking) undoMark(); }
                catch (Exception error) { recovery = error; }
                try
                {
                    // A refused removal may have left the original layer exactly as it was.
                    if (carrier.Read(item).Status == OrdnanceCarrierStatus.Absent) restoreLayer();
                    if (!paid.Equals(carrier.Read(item).Record))
                        throw new InvalidOperationException("Dead Shot could not recover its original paid infusion.");
                }
                catch (Exception error)
                {
                    recovery = recovery == null ? error : new AggregateException(recovery, error);
                }
                if (recovery != null) throw new AggregateException(failure, recovery);
                throw;
            }
        }

        /// <summary>
        /// Commits an evaluated shot that fired: a live discharge removes the layer and returns its immutable snapshot for the
        /// attack; an expired or invalid layer is removed and returns null; an ordinary shot changes nothing. A withheld shot
        /// must never reach this call.
        /// </summary>
        internal static OrdnanceInfusionRecord CommitFiredShot(IOrdnanceInfusionCarrier carrier, object item,
            OrdnanceDischargeEvaluation evaluation)
        {
            if (carrier == null) throw new ArgumentNullException("carrier");
            if (item == null) throw new ArgumentNullException("item");
            if (evaluation == null) throw new ArgumentNullException("evaluation");
            switch (evaluation.Decision)
            {
                case OrdnanceDischargeDecision.WithheldRoundAllowance:
                    throw new InvalidOperationException("A withheld infused shot cannot be committed as fired.");
                case OrdnanceDischargeDecision.LiveDischarge:
                    carrier.Remove(item);
                    if (carrier.Read(item).Status != OrdnanceCarrierStatus.Absent)
                        throw new InvalidOperationException("The discharged infusion layer was not cleared.");
                    return evaluation.Read.Record;
                case OrdnanceDischargeDecision.ExpiredLayerDropped:
                    carrier.Remove(item);
                    return null;
                default:
                    if (evaluation.InvalidMetadata) carrier.Remove(item);
                    return null;
            }
        }

        /// <summary>
        /// Before any reload loads an empty item, a layer left on it cannot describe a round that is no longer there; it is
        /// dropped so a later ordinary load can never inherit it. Returns true when something was dropped.
        /// </summary>
        internal static bool DropStaleLayerBeforeLoad(IOrdnanceInfusionCarrier carrier, object item, bool itemIsEmpty)
        {
            if (carrier == null) throw new ArgumentNullException("carrier");
            if (item == null || !itemIsEmpty) return false;
            if (carrier.Read(item).Status == OrdnanceCarrierStatus.Absent) return false;
            carrier.Remove(item);
            return true;
        }
    }
}
