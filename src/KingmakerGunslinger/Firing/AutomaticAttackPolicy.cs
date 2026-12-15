namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Automatic play (the character's own brain) and the firearm rule. An attack order that would be refused whole (a
    /// character who may not fire, holding nothing but a firearm to attack with) must not be chosen by the brain at all:
    /// the native brain sets no delay after a refused construction, so it rebuilt the same attack on every update
    /// (measured natively: 222 refused constructions in five seconds). The attack action is made unavailable at the
    /// brain's own availability question instead. A class restriction can be remembered until
    /// equipment or eligibility changes. For a qualified shooter, chamber and supply state may
    /// change between queries with no item change. Only changes of answer are reported.
    /// </summary>
    internal static class AutomaticAttackPolicy
    {
        internal static bool SuppliesCommand(EmptyFirearmCommandDisposition disposition)
        {
            return disposition == EmptyFirearmCommandDisposition.Allow ||
                disposition == EmptyFirearmCommandDisposition.QueueReload;
        }

        /// <summary>Real seconds a remembered answer stands while nothing it depends on has changed.</summary>
        internal const double ReevaluateSeconds = 1d;

        internal static bool MustReevaluate(bool known, bool dependenciesChanged, double now, double lastEvaluated)
        {
            return !known || dependenciesChanged || now < lastEvaluated || now - lastEvaluated >= ReevaluateSeconds;
        }

        /// <summary>A change of answer is reported once; an unchanged answer is not reported again.</summary>
        internal static bool ReportsChange(bool known, bool previousUnavailable, bool unavailable)
        {
            return known ? previousUnavailable != unavailable : unavailable;
        }
    }
}
