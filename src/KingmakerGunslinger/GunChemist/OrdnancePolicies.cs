using System;

namespace KingmakerGunslinger.GunChemist
{
    internal enum OrdnanceReloadChoice
    {
        /// <summary>No infusion intent applies; the reload is ordinary and nothing about ordnance changes.</summary>
        Ordinary = 0,
        /// <summary>The armed intent applies: the reload transaction must also attach one infusion and spend one use.</summary>
        Infuse = 1,
        /// <summary>The intent was armed but no use remains: the reload is ordinary and the intent is switched off once,
        /// with an explanation. Nothing is backfilled later.</summary>
        OrdinaryIntentExhausted = 2
    }

    /// <summary>
    /// Whether an otherwise legal reload by this character is an infused one (mission section 4, "Reload"). The intent is
    /// one-use and off by default; only the character's own explicit intent can spend ordnance, so automatic reloads
    /// never drain uses without it.
    /// </summary>
    internal static class OrdnanceReloadPolicy
    {
        internal static OrdnanceReloadChoice Decide(bool isGunChemist, bool intentArmed, int usesRemaining)
        {
            if (!isGunChemist || !intentArmed) return OrdnanceReloadChoice.Ordinary;
            return usesRemaining >= 1 ? OrdnanceReloadChoice.Infuse : OrdnanceReloadChoice.OrdinaryIntentExhausted;
        }

        /// <summary>The intent survives a reload that loaded nothing (rejected, interrupted, rolled back) and is consumed only by
        /// a committed infused reload. An exhausted intent is switched off.</summary>
        internal static bool IntentRemainsArmed(OrdnanceReloadChoice choice, bool reloadCommitted)
        {
            switch (choice)
            {
                case OrdnanceReloadChoice.Ordinary: return true;
                case OrdnanceReloadChoice.Infuse: return !reloadCommitted;
                case OrdnanceReloadChoice.OrdinaryIntentExhausted: return false;
                default: throw new ArgumentOutOfRangeException("choice");
            }
        }
    }

    internal enum OrdnanceDischargeDecision
    {
        /// <summary>The fired item carries no live infusion: an ordinary shot, unaffected by ordnance.</summary>
        Ordinary = 0,
        /// <summary>A live infusion discharges with this shot; the snapshot moves to the attack and the round allowance is used.</summary>
        LiveDischarge = 1,
        /// <summary>The wielder already made its live infused discharge this round: the shot is withheld before it fires. The
        /// item stays loaded and infused until a legal round or expiry.</summary>
        WithheldRoundAllowance = 2,
        /// <summary>The infusion has expired: only the alchemical layer is dropped (no refund) and the base round fires
        /// ordinarily.</summary>
        ExpiredLayerDropped = 3
    }

    /// <summary>
    /// One live infused discharge per wielder per round across both hands and all routes (mission section 4, "Character's
    /// round"). The allowance belongs to the wielder who fires, independently of when or by whom the infusion was paid.
    /// Fast Ordnance (a later discovery) relaxes it only inside one genuine full-attack sequence.
    /// </summary>
    internal static class OrdnanceDischargePolicy
    {
        internal static OrdnanceDischargeDecision Decide(bool itemHasInfusion, bool infusionExpired,
            bool wielderUsedAllowanceThisRound, bool fastOrdnanceSequenceAllowsRepeat)
        {
            if (!itemHasInfusion) return OrdnanceDischargeDecision.Ordinary;
            if (infusionExpired) return OrdnanceDischargeDecision.ExpiredLayerDropped;
            if (wielderUsedAllowanceThisRound && !fastOrdnanceSequenceAllowsRepeat)
                return OrdnanceDischargeDecision.WithheldRoundAllowance;
            return OrdnanceDischargeDecision.LiveDischarge;
        }
    }

    /// <summary>
    /// Whether the resolved attack delivers the snapshot's direct packet. A miss or misfire consumes the paid infusion, the
    /// loaded round and the round allowance, and grants no ordinary hit benefit.
    /// </summary>
    internal static class OrdnanceDeliveryPolicy
    {
        internal static bool DeliversDirectPacket(bool attackHit, bool misfired)
        {
            return attackHit && !misfired;
        }
    }
    /// <summary>
    /// Mission section 4 (Lifetime): an infusion's layer is stale when its creator was respecced out of Gun Chemist. A
    /// temporarily absent party member is not that event: a creator who is not found, or is found and still a Gun Chemist,
    /// keeps the layer valid.
    /// </summary>
    internal static class OrdnanceCreatorPolicy
    {
        internal static bool LayerStaysValid(bool creatorFound, bool creatorIsGunChemist)
        {
            return !creatorFound || creatorIsGunChemist;
        }
    }
}
