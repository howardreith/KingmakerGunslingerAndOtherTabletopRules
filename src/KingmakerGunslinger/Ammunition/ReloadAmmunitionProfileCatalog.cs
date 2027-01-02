using System;
using System.Collections.Generic;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Ammunition
{
    internal static class ReloadAmmunitionProfileCatalog
    {
        internal const string PaperCartridgeIdValue =
            "kmg.ammunition.paper-cartridge";
        internal const string FlareCartridgeIdValue =
            "kmg.ammunition.flare-cartridge";
        internal const string DragonsBreathCartridgeIdValue =
            "kmg.ammunition.dragons-breath-cartridge";

        internal static readonly ReloadAmmunitionProfile LooseBasic =
            new ReloadAmmunitionProfile(
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                ReloadAmmunitionSourceKind.LooseBasic,
                "Loose Black Powder and Lead Ball",
                null,
                Array.Empty<FirearmKind>(),
                1,
                0,
                0);

        internal static readonly ReloadAmmunitionProfile PaperCartridge =
            new ReloadAmmunitionProfile(
                new AmmunitionId(PaperCartridgeIdValue),
                ReloadAmmunitionSourceKind.PaperCartridge,
                "Paper Cartridge",
                FirearmEra.Early,
                new[] { FirearmKind.Pistol, FirearmKind.Musket,
                    FirearmKind.Blunderbuss, FirearmKind.DoubleBarreledPistol,
                    FirearmKind.DoubleBarreledMusket },
                1,
                1,
                1);

        /// <summary>
        /// Flare Cartridge: single-target on the supported early pistol, musket or blunderbuss, with the one-step
        /// cartridge reload benefit. Its misfire threshold adjustment is +2, or +1 on a blunderbuss, and replaces the
        /// Paper modifier.
        /// </summary>
        internal static readonly ReloadAmmunitionProfile FlareCartridge =
            new ReloadAmmunitionProfile(
                new AmmunitionId(FlareCartridgeIdValue),
                ReloadAmmunitionSourceKind.FlareCartridge,
                "Flare Cartridge",
                FirearmEra.Early,
                new[] { FirearmKind.Pistol, FirearmKind.Musket,
                    FirearmKind.Blunderbuss, FirearmKind.DoubleBarreledPistol,
                    FirearmKind.DoubleBarreledMusket },
                1,
                1,
                2,
                1);

        /// <summary>
        /// Dragon's Breath Cartridge: scatter-capable early blunderbuss only, with the one-step cartridge reload
        /// benefit. Its misfire is the special two-die test of its own cone (no numeric threshold adjustment).
        /// </summary>
        internal static readonly ReloadAmmunitionProfile DragonsBreathCartridge =
            new ReloadAmmunitionProfile(
                new AmmunitionId(DragonsBreathCartridgeIdValue),
                ReloadAmmunitionSourceKind.DragonsBreathCartridge,
                "Dragon's Breath Cartridge",
                FirearmEra.Early,
                new[] { FirearmKind.Blunderbuss },
                1,
                1,
                0);

        /// <summary>
        /// The Graveslinger's Ghostbane Bullet. In the barrel it is an ordinary lead ball in every respect, and the barrel's own
        /// mark says who made it and until when. So it is not listed by loaded identity: whoever finds the round without the
        /// mark has an ordinary one.
        /// </summary>
        internal static readonly ReloadAmmunitionProfile GhostbaneBullet =
            new ReloadAmmunitionProfile(
                FirearmStateTokenCatalog.DiagnosticLeadBall,
                ReloadAmmunitionSourceKind.GhostbaneBullet,
                "Ghostbane Bullet",
                FirearmEra.Early,
                new[] { FirearmKind.Pistol, FirearmKind.Musket,
                    FirearmKind.Blunderbuss, FirearmKind.DoubleBarreledPistol,
                    FirearmKind.DoubleBarreledMusket },
                1,
                0,
                0);

        private static readonly Dictionary<string, ReloadAmmunitionProfile> ById =
            new Dictionary<string, ReloadAmmunitionProfile>(StringComparer.Ordinal)
            {
                { LooseBasic.LoadedAmmunition.Value, LooseBasic },
                { PaperCartridge.LoadedAmmunition.Value, PaperCartridge },
                { FlareCartridge.LoadedAmmunition.Value, FlareCartridge },
                { DragonsBreathCartridge.LoadedAmmunition.Value, DragonsBreathCartridge }
            };

        internal static bool TryResolve(AmmunitionId ammunition,
            out ReloadAmmunitionProfile profile)
        {
            profile = null;
            return ammunition != null && ById.TryGetValue(ammunition.Value, out profile);
        }

        internal static ReloadAmmunitionProfile Require(AmmunitionId ammunition)
        {
            ReloadAmmunitionProfile profile;
            if (!TryResolve(ammunition, out profile))
                throw new KeyNotFoundException("Unknown reload ammunition identity '" +
                    (ammunition == null ? "<null>" : ammunition.Value) + "'.");
            return profile;
        }
    }
}
