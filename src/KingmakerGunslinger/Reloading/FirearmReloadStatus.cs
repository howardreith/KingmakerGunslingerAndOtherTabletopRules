namespace KingmakerGunslinger.Reloading
{
    internal enum FirearmReloadStatus
    {
        Loaded = 1,
        AlreadyLoaded = 2,
        Broken = 3,
        Wrecked = 4,
        InsufficientBlackPowder = 5,
        InsufficientLeadBall = 6,
        InsufficientPaperCartridge = 7,
        UnsupportedAmmunition = 8,
        /// <summary>The live hands now need a handling step (holstering the other pistol) this reload did not perform.</summary>
        HandlingNotPerformed = 9,
        /// <summary>A reload attachment (the Gun Chemist's infusion) refused before any write; nothing was loaded or spent.</summary>
        AttachmentRefused = 10,
        InsufficientFlareCartridge = 11,
        InsufficientDragonsBreathCartridge = 12,
        InsufficientGhostbaneBullet = 13
    }
}
