using KingmakerGunslinger.GunChemist;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>Gun Chemist effort 6: Fast Ordnance and Infuse Full Attack (mission section 6).</summary>
    internal static class GunChemistFastOrdnanceTests
    {
        internal static void ChainOpensOnlyInsideAFreshFullAttack()
        {
            Assertions.Equal(8, FastOrdnanceRules.MinimumAlchemistLevel, "Fast Ordnance is a level-8 discovery");
            Assertions.True(FastOrdnanceRules.OpensChain(true, true, false, false),
                "the first live discharge of a full attack, with the round allowance unused, opens a chain");
            Assertions.True(!FastOrdnanceRules.OpensChain(true, true, false, true),
                "a prior unrelated infused shot this round cannot start a chain");
            Assertions.True(!FastOrdnanceRules.OpensChain(true, false, false, false), "a single attack never opens a chain");
            Assertions.True(!FastOrdnanceRules.OpensChain(false, true, false, false), "no chain without Fast Ordnance");
            Assertions.True(!FastOrdnanceRules.OpensChain(true, true, true, false), "an open chain is not reopened");
        }

        internal static void ChainContinuesOnlyForTheSameCommandAndTarget()
        {
            Assertions.True(FastOrdnanceRules.ContinuesChain(true, true, true, true, true), "same full attack, same target");
            Assertions.True(!FastOrdnanceRules.ContinuesChain(true, true, false, true, true),
                "another command (or no open chain) keeps the one-per-round allowance");
            Assertions.True(!FastOrdnanceRules.ContinuesChain(true, true, true, false, true), "target loss closes the chain");
            Assertions.True(!FastOrdnanceRules.ContinuesChain(true, true, true, true, false),
                "an ended, interrupted or cancelled command closes the chain");
            Assertions.True(!FastOrdnanceRules.ContinuesChain(true, false, true, true, true), "not a genuine full attack");
            Assertions.True(!FastOrdnanceRules.ContinuesChain(false, true, true, true, true), "Fast Ordnance is required");
        }

        internal static void InfuseFullAttackInfusesOnlyTheFullAttacksOwnReloads()
        {
            Assertions.False(FastOrdnanceRules.CanInfuseHere(true, true, false),
                "prior use and an ordinary preload must preserve an ordinary follow-up");
            Assertions.True(FastOrdnanceRules.CanInfuseHere(true, false, false), "first infusion with a free allowance");
            Assertions.True(FastOrdnanceRules.CanInfuseHere(true, true, true), "repeat in this exact chain");
            Assertions.False(FastOrdnanceRules.CanInfuseHere(false, false, true), "lost target ends spending even if free");
            Assertions.False(FastOrdnanceRules.CanInfuseHere(false, true, true), "no repeat after the boundary");

            Assertions.True(InfuseFullAttackPolicy.InfusesReload(true, true, true, true),
                "a reload the full attack makes before a later attack");
            Assertions.True(!InfuseFullAttackPolicy.InfusesReload(true, true, false, false),
                "a reload outside a full attack (auto-use alone never spends ordnance)");
            Assertions.True(!InfuseFullAttackPolicy.InfusesReload(true, true, true, false),
                "no speculative trailing reload after the last attack");
            Assertions.True(!InfuseFullAttackPolicy.InfusesReload(false, true, true, true), "not armed");
            Assertions.True(!InfuseFullAttackPolicy.InfusesReload(true, false, true, true), "Fast Ordnance is required");
            Assertions.True(!InfuseFullAttackPolicy.UsesFullAttackIntent(true, true),
                "Infuse Next Reload takes the very next load first");
            Assertions.True(InfuseFullAttackPolicy.UsesFullAttackIntent(false, true), "otherwise the full-attack arm applies");
            Assertions.True(!InfuseFullAttackPolicy.UsesFullAttackIntent(false, false), "nothing applies");
        }

        /// <summary>Review F16: the two infusion modes exclude each other in both directions.</summary>
        internal static void InfusionModesAreExclusive()
        {
            Assertions.Equal(InfusionMode.FullAttack, InfusionModePolicy.OtherModeToSwitchOff(true, false),
                "switching Infuse Next Reload on switches Infuse Full Attack off");
            Assertions.Equal(InfusionMode.NextReload, InfusionModePolicy.OtherModeToSwitchOff(false, true),
                "switching Infuse Full Attack on switches Infuse Next Reload off");
            Assertions.Equal(InfusionMode.None, InfusionModePolicy.OtherModeToSwitchOff(false, false),
                "any other toggle (a discovery modifier) switches neither mode off");
        }

        /// <summary>Review F18: the automatic infusion belongs to the original target; the first boundary ends it.</summary>
        internal static void SequenceBoundaryEndsAtTheOriginalTarget()
        {
            Assertions.False(FastOrdnanceRules.LostConsciousness(true, true), "unconscious at start is not new loss");
            Assertions.False(FastOrdnanceRules.LostConsciousness(true, false), "target woke up");
            Assertions.False(FastOrdnanceRules.LostConsciousness(false, false), "target remains conscious");
            Assertions.True(FastOrdnanceRules.LostConsciousness(false, true), "new loss ends repeats independent of arm");
            Assertions.Equal(SequenceBoundary.None, FastOrdnanceRules.BoundaryOf(false, true, false, false, true),
                "the original target, alive and in reach");
            Assertions.Equal(SequenceBoundary.TargetReplaced, FastOrdnanceRules.BoundaryOf(true, true, false, false, true),
                "native retargeting to another creature");
            Assertions.Equal(SequenceBoundary.TargetDead, FastOrdnanceRules.BoundaryOf(false, true, true, false, true),
                "the original target died (before the native command retargets)");
            Assertions.Equal(SequenceBoundary.TargetGone, FastOrdnanceRules.BoundaryOf(false, false, false, false, false),
                "the original target left the game");
            Assertions.Equal(SequenceBoundary.TargetUnconscious, FastOrdnanceRules.BoundaryOf(false, true, false, true, true),
                "the original target fell unconscious during the command");
            Assertions.Equal(SequenceBoundary.TargetOutOfReach, FastOrdnanceRules.BoundaryOf(false, true, false, false, false),
                "the original target left reach");
            Assertions.Equal(SequenceBoundary.TargetReplaced, FastOrdnanceRules.BoundaryOf(true, true, true, false, true),
                "a replaced target is reported as replaced");
        }
    }
}
