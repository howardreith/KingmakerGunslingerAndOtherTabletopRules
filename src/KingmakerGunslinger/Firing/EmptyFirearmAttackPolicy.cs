using System;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Firing
{
    internal enum EmptyFirearmCommandDisposition
    {
        Allow = 1,
        RejectUnloaded = 2,
        RejectWrecked = 3,
        RejectAmbiguous = 4,
        QueueReload = 5,
        RejectInterrupted = 6,
        RejectNoClassGrit = 7,
        UseOther = 8,
        RejectDeadeyePrice = 9
    }

    internal static class EmptyFirearmAttackPolicy
    {
        /// <summary>
        /// An order that would consist only of shots the character may not fire (no grit class feature) is refused
        /// first, before any reload is queued. An order with another attack (a sword in the other hand) is built; its
        /// shots are withheld one by one when the attack list is made (FirearmUsePolicy).
        /// </summary>
        internal static EmptyFirearmCommandDisposition EvaluateUse(bool holdsFirearm, bool mayFire, bool hasOtherAttack)
        {
            return FirearmUsePolicy.EvaluateOrder(holdsFirearm, mayFire, hasOtherAttack) == FirearmOrderUse.RefuseOrder
                ? EmptyFirearmCommandDisposition.RejectNoClassGrit
                : EmptyFirearmCommandDisposition.Allow;
        }

        internal static EmptyFirearmCommandDisposition Evaluate(
            bool hasExactFirearm, bool ambiguousFirearms,
            FirearmState state, bool autoReloadEnabled,
            bool reloadIsLegal)
        {
            if (ambiguousFirearms)
                return EmptyFirearmCommandDisposition.RejectAmbiguous;
            if (!hasExactFirearm) return EmptyFirearmCommandDisposition.Allow;
            if (state == null) throw new ArgumentNullException("state");
            if (state.Condition == FirearmCondition.Wrecked)
                return EmptyFirearmCommandDisposition.RejectWrecked;
            if (!state.IsEmpty) return EmptyFirearmCommandDisposition.Allow;
            return autoReloadEnabled && reloadIsLegal
                ? EmptyFirearmCommandDisposition.QueueReload
                : EmptyFirearmCommandDisposition.RejectUnloaded;
        }
    }
}
