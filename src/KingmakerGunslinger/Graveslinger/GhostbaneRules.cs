using System;
using System.Globalization;

namespace KingmakerGunslinger.Graveslinger
{
    /// <summary>
    /// The rules of Ghostbane bullets that need no game: how many can be prepared, how long they last, who gets their effect, and
    /// the two bonuses of the later levels.
    /// </summary>
    internal static class GhostbaneRules
    {
        internal const int PreparationMinutes = 10;
        internal const int LifetimeHours = 24;
        internal const int AnchorRounds = 1;
        internal const int StaggerRounds = 1;
        internal const int BaneEnhancement = 2;
        internal static readonly long LifetimeTicks = TimeSpan.FromHours(LifetimeHours).Ticks;

        /// <summary>Gunslinger level + Wisdom modifier, and never less than one.</summary>
        internal static int DailyLimit(int gunslingerLevel, int wisdomModifier)
        {
            if (gunslingerLevel < 0) throw new ArgumentOutOfRangeException("gunslingerLevel");
            return Math.Max(1, gunslingerLevel + wisdomModifier);
        }

        /// <summary>What one preparation makes: the daily limit, or every lead ball there is when there are fewer.</summary>
        internal static int BatchSize(int dailyLimit, int leadBalls)
        {
            if (dailyLimit < 1) throw new ArgumentOutOfRangeException("dailyLimit");
            if (leadBalls < 0) throw new ArgumentOutOfRangeException("leadBalls");
            return Math.Min(dailyLimit, leadBalls);
        }

        /// <summary>Null when bullets can be prepared now, otherwise what the player reads.</summary>
        internal static string Refusal(bool controlledPartyMember, bool hasGhostbaneShot, bool partyInCombat, bool ableToAct,
            bool ordinaryGameplay, bool preparedSinceRest, int leadBalls)
        {
            if (!controlledPartyMember) return "Only a party member you control can prepare bullets.";
            if (!hasGhostbaneShot) return "Requires Ghostbane Shot.";
            if (partyInCombat) return "Cannot prepare bullets in combat.";
            if (!ableToAct || !ordinaryGameplay) return "Cannot prepare bullets now.";
            if (preparedSinceRest) return "You can prepare more Ghostbane Bullets after resting.";
            return leadBalls < 1 ? "No Lead Balls to prepare." : null;
        }

        /// <summary>The question before anything is spent: how many bullets, and what stays.</summary>
        internal static string Question(string name, int batch, int leadBalls)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "{0} can turn {1} of your {2} Lead Ball{3} into {4}. {5} will remain. This takes 10 minutes and uses {0}’s preparation until the next rest. Prepare {6}?",
                name, batch, leadBalls, leadBalls == 1 ? string.Empty : "s", batch == 1 ? "a Ghostbane Bullet" : "Ghostbane Bullets",
                leadBalls - batch == 0 ? "None" : (leadBalls - batch).ToString(CultureInfo.InvariantCulture), batch == 1 ? "it" : "them");
        }

        /// <summary>The effect belongs to the maker alone, while the bullet lasts and the maker still has the deed.</summary>
        internal static bool IsLive(GhostbaneRecord record, string shooterId, bool shooterHasDeed, long nowTicks)
        {
            return record != null && shooterHasDeed && record.IsLiveAt(nowTicks) &&
                string.Equals(record.MakerId, shooterId, StringComparison.Ordinal);
        }

        /// <summary>Will save against Ectoplasmic Anchor.</summary>
        internal static int AnchorDc(int gunslingerLevel, int wisdomModifier)
        {
            if (gunslingerLevel < 1) throw new ArgumentOutOfRangeException("gunslingerLevel");
            return 10 + gunslingerLevel / 2 + wisdomModifier;
        }

        /// <summary>"23 hours 50 minutes", "9 minutes" or "less than a minute".</summary>
        internal static string TimeLeft(long ticks)
        {
            var minutes = (long)Math.Floor(TimeSpan.FromTicks(Math.Max(0, ticks)).TotalMinutes);
            if (minutes < 1) return "less than a minute";
            string text = minutes < 60 ? null : Count(minutes / 60, "hour");
            return minutes % 60 == 0 ? text : (text == null ? string.Empty : text + " ") + Count(minutes % 60, "minute");
        }

        /// <summary>What a stack or a loaded barrel says about its bullets.</summary>
        internal static string Describe(GhostbaneRecord record, string makerName, long nowTicks)
        {
            if (record == null || !record.IsLiveAt(nowTicks)) return null;
            return "Ghostbane, prepared by " + (string.IsNullOrWhiteSpace(makerName) ? "an absent companion" : makerName) + ": " +
                TimeLeft(record.ExpiryTicks - nowTicks) + " left";
        }

        private static string Count(long value, string unit)
        {
            return value.ToString(CultureInfo.InvariantCulture) + " " + unit + (value == 1 ? string.Empty : "s");
        }
    }

    /// <summary>
    /// What a Ghostbane bullet carries, in a stack or in a barrel: who made it and the instant it becomes an ordinary lead ball.
    /// Moving, splitting, selling, loading or saving it changes neither.
    /// </summary>
    internal sealed class GhostbaneRecord : IEquatable<GhostbaneRecord>
    {
        internal const int SchemaVersion = 1;
        internal const int SlotCount = 3;

        internal GhostbaneRecord(string makerId, long expiryTicks)
        {
            if (string.IsNullOrWhiteSpace(makerId)) throw new ArgumentException("An exact maker is required.", "makerId");
            if (expiryTicks <= 0) throw new ArgumentOutOfRangeException("expiryTicks");
            MakerId = makerId;
            ExpiryTicks = expiryTicks;
        }

        internal string MakerId { get; private set; }
        internal long ExpiryTicks { get; private set; }

        internal static GhostbaneRecord Prepared(string makerId, long finishedTicks)
        {
            return new GhostbaneRecord(makerId, finishedTicks + GhostbaneRules.LifetimeTicks);
        }

        /// <summary>False from the instant of expiry on.</summary>
        internal bool IsLiveAt(long nowTicks) { return nowTicks < ExpiryTicks; }

        /// <summary>The saved numbers. The maker is saved beside them as a character reference.</summary>
        internal int[] Encode()
        {
            return new[] { SchemaVersion, unchecked((int)(ExpiryTicks >> 32)), unchecked((int)ExpiryTicks) };
        }

        /// <summary>Null when the numbers are not a record of this version: the bullet is then an ordinary one.</summary>
        internal static GhostbaneRecord TryDecode(string makerId, int[] slots)
        {
            if (string.IsNullOrWhiteSpace(makerId) || slots == null || slots.Length != SlotCount || slots[0] != SchemaVersion) return null;
            long expiry = (long)slots[1] << 32 | (uint)slots[2];
            return expiry <= 0 ? null : new GhostbaneRecord(makerId, expiry);
        }

        public bool Equals(GhostbaneRecord other)
        {
            return !ReferenceEquals(other, null) && ExpiryTicks == other.ExpiryTicks &&
                string.Equals(MakerId, other.MakerId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) { return Equals(obj as GhostbaneRecord); }

        public override int GetHashCode() { return unchecked(StringComparer.Ordinal.GetHashCode(MakerId) * 397 ^ ExpiryTicks.GetHashCode()); }

        public override string ToString()
        {
            return "maker=" + MakerId + ";expiry=" + ExpiryTicks.ToString(CultureInfo.InvariantCulture);
        }
    }
}
