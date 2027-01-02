namespace KingmakerGunslinger.Deeds
{
    internal enum DeadeyeStatus
    {
        Eligible = 0,
        NotArmed = 1,
        NotExactFirearm = 2,
        UnsupportedRange = 3,
        WithinFirstIncrement = 4,
        /// <summary>Farther than the two increments that the price paid at arming covers.</summary>
        BeyondPaidReach = 5
    }
}
