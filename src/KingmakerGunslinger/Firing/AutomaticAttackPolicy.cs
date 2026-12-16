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
        // Querying this decision never consumes a proposal or releases suppression.
        internal static EmptyFirearmCommandDisposition Resolve(EmptyFirearmCommandDisposition supply,
            bool interrupted, bool freshPlayerOrder, bool restricted, System.Func<bool> hasAlternative,
            bool continuation = false)
        {
            var result = restricted ? EmptyFirearmCommandDisposition.RejectNoClassGrit :
                interrupted && !freshPlayerOrder && !continuation ? EmptyFirearmCommandDisposition.RejectInterrupted : supply;
            return !continuation && !SuppliesCommand(result) && hasAlternative()
                ? EmptyFirearmCommandDisposition.UseOther : result;
        }

        internal static bool SuppliesCommand(EmptyFirearmCommandDisposition disposition)
        {
            return disposition == EmptyFirearmCommandDisposition.UseOther ||
                disposition == EmptyFirearmCommandDisposition.Allow ||
                disposition == EmptyFirearmCommandDisposition.QueueReload;
        }

        internal static bool CanFollowOpeningReload(bool free, bool move, bool turnBased,
            bool standard, bool fullRound)
        {
            return (free || move) && (!turnBased || (standard && (free || fullRound)));
        }

        internal static bool RefreshOrder(int oldState, int newState, float now, float read)
        {
            return oldState != newState || now < read || now - read >= 0.2f;
        }

        /// <summary>Real seconds a remembered answer stands while nothing it depends on has changed.</summary>
        internal const double ReevaluateSeconds = 1d;

        internal static bool MustReevaluate(bool known, bool dependenciesChanged, double now, double lastEvaluated)
        {
            return !known || dependenciesChanged || now < lastEvaluated || now - lastEvaluated >= ReevaluateSeconds;
        }

        /// <summary>A change of answer is reported once; an unchanged answer is not reported again.</summary>
        internal static string OrderRefusal(bool authorized, bool cone)
        {
            if (!authorized) return Refusal(EmptyFirearmCommandDisposition.RejectNoClassGrit);
            return cone ? "Dragon’s Breath requires the cone action." : "One infused shot per round.";
        }

        // The selected next reload describes future cost. Only an empty item
        // can use that information to explain why this order cannot proceed.
        internal static string CurrentRefusal(EmptyFirearmCommandDisposition disposition, bool authorized,
            bool cone, string reloadReason)
        {
            if (disposition == EmptyFirearmCommandDisposition.UseOther) return "Other attack only.";
            if (disposition == EmptyFirearmCommandDisposition.RejectNoClassGrit)
                return OrderRefusal(authorized, cone);
            if (disposition == EmptyFirearmCommandDisposition.RejectUnloaded && !string.IsNullOrEmpty(reloadReason))
                return reloadReason;
            return Refusal(disposition);
        }

        internal static string Refusal(EmptyFirearmCommandDisposition disposition)
        {
            switch (disposition)
            {
                case EmptyFirearmCommandDisposition.RejectInterrupted:
                    return "Attack interrupted by a misfire. Give a new attack order.";
                case EmptyFirearmCommandDisposition.RejectWrecked:
                    return "This firearm is Wrecked.";
                case EmptyFirearmCommandDisposition.RejectUnloaded:
                    return "This firearm is unloaded.";
                default:
                    return "This character cannot fire this weapon right now.";
            }
        }

        internal static bool ReportsChange(bool known, bool previousUnavailable, bool unavailable)
        {
            return known ? previousUnavailable != unavailable : unavailable;
        }
    }
}
