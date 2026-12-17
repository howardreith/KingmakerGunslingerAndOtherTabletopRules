using System.Threading;
using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.BodyguardFeats
{
    internal static class BodyguardCombatLog
    {
        private static long _published;
        private static long _faults;
        private static string _lastMessage;

        internal static long Published { get { return Interlocked.Read(ref _published); } }
        internal static long Faults { get { return Interlocked.Read(ref _faults); } }
        internal static long Attempts { get { return Published + Faults; } }
        internal static string LastMessage { get { return _lastMessage; } }

        internal static bool PublishAttempt(string protector, string ally,
            string attacker, int naturalRoll, int attackBonus, bool success,
            int armorClassContribution)
        {
            return Publish(BodyguardLogText.Attempt(protector, ally, attacker, naturalRoll,
                attackBonus, success, armorClassContribution), "attempt-log.failed");
        }

        internal static bool PublishInterception(string protector, string ally,
            string attacker, bool nextTurnSwiftDebt)
        {
            return Publish(BodyguardLogText.Interception(protector, ally, attacker, nextTurnSwiftDebt),
                "interception-log.failed");
        }

        internal static bool PublishImmediateUnavailable(string protector,
            string reason)
        {
            return Publish(BodyguardLogText.ImmediateUnavailable(protector, reason),
                "immediate-unavailable-log.failed");
        }

        private static bool Publish(PlayerCombatLogLine message, string faultCode)
        {
            _lastMessage = message.Text;
            return Record(NativeCombatLog.Publish("bodyguard", faultCode, message,
                "The combat reaction committed, but its native combat-log entry failed."));
        }

        private static bool Record(bool published)
        {
            if (published)
            {
                Interlocked.Increment(ref _published);
                return true;
            }
            Interlocked.Increment(ref _faults);
            return false;
        }
    }
}
