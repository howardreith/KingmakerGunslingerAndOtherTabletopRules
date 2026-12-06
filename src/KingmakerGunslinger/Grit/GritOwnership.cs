using System;
using Kingmaker.UnitLogic;

namespace KingmakerGunslinger.Grit
{
    /// <summary>
    /// Who owns the shared grit pool besides Gunslinger levels: Amateur Gunslinger (without class grit) regains grit as
    /// a gunslinger does. Set by the grit feats module; read live at each recovery.
    /// </summary>
    internal static class GritOwnership
    {
        internal static Func<UnitDescriptor, bool> AmateurSource { get; set; }

        internal static bool IsAmateurOwner(UnitDescriptor unit)
        {
            Func<UnitDescriptor, bool> source = AmateurSource;
            return unit != null && source != null && source(unit);
        }
    }
}
