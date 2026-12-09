namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Automatic play (the character's own brain) and the firearm rule. An attack order that would be refused whole (a
    /// character who may not fire, holding nothing but a firearm to attack with) must not be chosen by the brain at all:
    /// the native brain sets no delay after a refused construction, so it rebuilt the same attack on every update
    /// (measured natively: 222 refused constructions in five seconds). The attack action is made unavailable at the
    /// brain's own availability question instead. The answer is remembered per character and recomputed only when what
    /// it depends on changes (the grit class feature, the items in hand, the natural weapons) or after an interval, so
    /// neither the decision nor its log line repeats per update.
    /// </summary>
    internal static class AutomaticAttackPolicy
    {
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
