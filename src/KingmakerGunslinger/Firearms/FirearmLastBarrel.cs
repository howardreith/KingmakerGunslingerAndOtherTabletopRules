using System.Runtime.CompilerServices;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>Which barrel of a double-barreled firearm fired last, for the picture of the shot only. Nothing here is saved or decides a rule.</summary>
    internal static class FirearmLastBarrel
    {
        private sealed class Box { internal int Barrel; }
        private static readonly ConditionalWeakTable<object, Box> Fired = new ConditionalWeakTable<object, Box>();

        /// <param name="before">The state whose next barrel has just been fired.</param>
        internal static void Note(object firearm, FirearmState before)
        {
            if (firearm != null && before != null && before.Barrels != null) Fired.GetValue(firearm, ignored => new Box()).Barrel = before.NextBarrel;
        }

        /// <summary>The barrel, or -1 for a firearm that is not double-barreled or has not fired in this session.</summary>
        internal static int Of(object firearm)
        {
            Box box;
            return firearm != null && Fired.TryGetValue(firearm, out box) ? box.Barrel : -1;
        }
    }
}
