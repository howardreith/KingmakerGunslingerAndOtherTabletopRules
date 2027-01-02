using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Feats
{
    internal static class FirearmNativeMonogramPolicy
    {
        internal static bool TryLetter(FirearmKind kind, bool integratedNativeParameter,
            bool registeredRapidChoice, out string letter)
        {
            letter = null;
            if ((!integratedNativeParameter && !registeredRapidChoice) || !EarlyFirearmFamily.IsPlayable(kind))
                return false;
            switch (kind)
            {
                case FirearmKind.Pistol: letter = "P"; return true;
                case FirearmKind.Musket: letter = "M"; return true;
                case FirearmKind.Blunderbuss: letter = "B"; return true;
                case FirearmKind.DoubleBarreledPistol: letter = "DP"; return true;
                case FirearmKind.DoubleBarreledMusket: letter = "DM"; return true;
                default: return false;
            }
        }
    }
}
