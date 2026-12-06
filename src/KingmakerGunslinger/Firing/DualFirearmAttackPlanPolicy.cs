using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Firing
{
    internal enum PlannedAttackHand
    {
        Primary = 0,
        Secondary = 1,
        Other = 2
    }

    /// <summary>
    /// How many shots a held pistol can actually make in this command, decided when the native command builds its
    /// attack list. <see cref="Unlimited"/> means a legal free reload is available between shots; it is re-checked
    /// before each later attack.
    /// </summary>
    internal struct HandFireCapacity
    {
        internal const int Unlimited = int.MaxValue;

        internal HandFireCapacity(int shots)
        {
            if (shots < 0) throw new ArgumentOutOfRangeException("shots");
            Shots = shots;
        }

        internal int Shots { get; private set; }

        internal static HandFireCapacity From(int loadedRounds, bool usable, bool freeReloadAvailable)
        {
            if (loadedRounds < 0) throw new ArgumentOutOfRangeException("loadedRounds");
            if (!usable) return new HandFireCapacity(0);
            return new HandFireCapacity(freeReloadAvailable ? Unlimited : loadedRounds);
        }
    }

    internal sealed class DualFirearmAttackPlan
    {
        internal DualFirearmAttackPlan(IList<int> kept, bool offHandAttackClaimed)
        {
            if (kept == null) throw new ArgumentNullException("kept");
            Kept = new List<int>(kept).AsReadOnly();
            OffHandAttackClaimed = offHandAttackClaimed;
        }

        /// <summary>Indices into the native attack list, in native order. Never reordered or reassigned.</summary>
        internal IReadOnlyList<int> Kept { get; private set; }

        /// <summary>
        /// True only when the kept attacks include both a primary-hand and an off-hand attack. Two-weapon fighting
        /// penalties come from claiming the extra off-hand attack, not from holding a second weapon.
        /// </summary>
        internal bool OffHandAttackClaimed { get; private set; }

        internal bool HasAttack { get { return Kept.Count > 0; } }
    }

    /// <summary>
    /// Pure filter over a native full-attack list for a unit holding two pistols. It removes attacks a pistol cannot
    /// actually make (unloaded with no legal free reload, Wrecked, or held back after a misfire), so no empty pistol is
    /// animated firing. It never promotes, reorders or transfers an attack to the other hand, so the attack budget
    /// stays the one the native command planned.
    /// </summary>
    internal static class DualFirearmAttackPlanPolicy
    {
        internal static DualFirearmAttackPlan FilterFullAttack(
            IList<PlannedAttackHand> hands,
            HandFireCapacity primary,
            HandFireCapacity secondary)
        {
            if (hands == null) throw new ArgumentNullException("hands");
            var kept = new List<int>();
            int primaryUsed = 0, secondaryUsed = 0;
            bool primaryKept = false, secondaryKept = false;
            for (int index = 0; index < hands.Count; index++)
            {
                switch (hands[index])
                {
                    case PlannedAttackHand.Primary:
                        if (primaryUsed < primary.Shots)
                        {
                            primaryUsed++;
                            primaryKept = true;
                            kept.Add(index);
                        }
                        break;
                    case PlannedAttackHand.Secondary:
                        if (secondaryUsed < secondary.Shots)
                        {
                            secondaryUsed++;
                            secondaryKept = true;
                            kept.Add(index);
                        }
                        break;
                    case PlannedAttackHand.Other:
                        kept.Add(index);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException("hands");
                }
            }

            if (!primaryKept && secondaryKept)
            {
                // Without a primary-hand attack nothing claims two-weapon fighting. The off hand's extra attacks come
                // only from the two-weapon feats, so the command keeps that pistol's first attack as an ordinary
                // single attack (the native off-hand slot attack) and nothing else.
                bool first = true;
                var single = new List<int>();
                foreach (int index in kept)
                {
                    if (hands[index] == PlannedAttackHand.Secondary)
                    {
                        if (!first) continue;
                        first = false;
                    }
                    single.Add(index);
                }
                kept = single;
            }

            return new DualFirearmAttackPlan(kept, primaryKept && secondaryKept);
        }

        /// <summary>
        /// A native single attack uses the primary hand when it can attack. With two pistols, the attack is made with a
        /// pistol that can actually fire: the primary when it can, otherwise the off-hand pistol. Null when neither can.
        /// </summary>
        internal static PlannedAttackHand? SelectSingleAttack(HandFireCapacity primary, HandFireCapacity secondary)
        {
            if (primary.Shots > 0) return PlannedAttackHand.Primary;
            if (secondary.Shots > 0) return PlannedAttackHand.Secondary;
            return null;
        }
    }
}
