namespace KingmakerGunslinger.Ammunition
{
    internal enum ReloadAmmunitionSourceKind
    {
        Unknown = 0,
        LooseBasic = 1,
        PaperCartridge = 2,
        /// <summary>Alchemical Flare Cartridge (Gun Chemist mission, craft-only).</summary>
        FlareCartridge = 3,
        /// <summary>Alchemical Dragon's Breath Cartridge (Gun Chemist mission, craft-only).</summary>
        DragonsBreathCartridge = 4,
        /// <summary>The Graveslinger's own Ghostbane Bullet with ordinary powder.</summary>
        GhostbaneBullet = 5
    }
}
