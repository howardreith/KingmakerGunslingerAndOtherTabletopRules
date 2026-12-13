namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// A participant that joins one reload transaction (the Gun Chemist's infusion). The reload's eligibility checks and
    /// <see cref="Validate"/> run before anything is written; <see cref="Commit"/> runs after the ammunition debit and the
    /// item's loaded state were written and verified. If <see cref="Commit"/> throws, or any later verification fails,
    /// <see cref="Rollback"/> undoes this participant's own writes and the transaction restores the item state and the
    /// inventory, so a reload either loads and attaches together or changes nothing.
    /// </summary>
    internal interface IFirearmReloadAttachment
    {
        /// <summary>Null when the attachment may proceed; otherwise the technical reason. A refusal rejects the whole reload
        /// before any write (status <see cref="FirearmReloadStatus.AttachmentRefused"/>).</summary>
        string Validate();

        /// <summary>Performs and verifies this participant's writes. Throws on any failure.</summary>
        void Commit();

        /// <summary>Undoes exactly the writes <see cref="Commit"/> performed, including a partial commit. Must not throw for
        /// a commit that never started.</summary>
        void Rollback();
    }
}
