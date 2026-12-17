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

        internal static void OnePurchaseBeforeDischarge()
        {
            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
            foreach (var occasion in new[] { ReloadOccasion.Opening, ReloadOccasion.Manual, ReloadOccasion.AutoUse })
            {
                Assertions.True(InfuseFullAttackPolicy.ShouldBuy(mode, occasion, true, false, false, false),
                    "fresh load " + occasion);
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, occasion, true, false, true, false),
                    "spent allowance " + occasion);
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, occasion, true, false, false, false, true),
                    "prior purchase before discharge, even after a mode/hand change " + occasion);
            }
            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
            {
                var budget = new KingmakerGunslinger.Firing.OrdnanceBudget(false, false, false, true, false, mode, 11);
                Assertions.True(budget.Buy(0), "opening purchase");
                Assertions.False(budget.Buy(0) || budget.Buy(1), "no second purchase before a shot");
                Assertions.True(budget.Discharge(true), "buying did not spend the firing allowance");
                for (int i = 1; i <= 2; i++)
                {
                    bool buy = budget.Buy(i);
                    Assertions.Equal(mode == InfusionMode.FullAttack, buy, "remaining step");
                    Assertions.True(budget.Discharge(buy), "legal replacement shot");
                }
                Assertions.Equal(mode == InfusionMode.FullAttack ? 8 : 10, budget.Uses, "three legal shots");
                var plain = new KingmakerGunslinger.Firing.OrdnanceBudget(false, false, false, true, false, mode, 11);
                Assertions.True(plain.Discharge(false), "ordinary preload");
                Assertions.Equal(mode == InfusionMode.FullAttack, plain.Buy(1), "first actual reload is inline");
            }
        }

        internal static void ChainContinuesForTheCurrentStep()
        {
            Assertions.True(FastOrdnanceRules.ContinuesChain(true, true, true, true, true), "same full attack, same target");
            Assertions.True(!FastOrdnanceRules.ContinuesChain(true, true, false, true, true),
                "another command (or no open chain) keeps the one-per-round allowance");
            Assertions.True(!FastOrdnanceRules.ContinuesChain(true, true, true, false, true), "no use while the target is invalid");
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

            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
            {
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Manual, true, false, true, false),
                    "manual reload is ordinary after an unrelated shot");
                Assertions.True(InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Opening, true, false, false, false),
                    "either mode can buy the opening reload");
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Opening, true, false, true, false),
                    "an unrelated spent allowance blocks unattended spending");
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Background, true, true, false, true),
                    "no purchase without demand");
                Assertions.Equal(mode == InfusionMode.FullAttack,
                    InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Inline, true, true, false, false),
                    "ordinary opener permits an enhanced inline infusion only");
                Assertions.Equal(mode == InfusionMode.FullAttack,
                    InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Inline, true, true, true, true),
                    "paid opener does not double charge or enable a basic inline purchase");
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Inline, true, false, false, true),
                    "an interrupted command never regains the original sequence");
            }
            Assertions.False(InfuseFullAttackPolicy.ShouldBuy(InfusionMode.FullAttack, ReloadOccasion.Inline, false, true, false, false), "Fast is required");
            Assertions.False(InfuseFullAttackPolicy.ShouldBuy(InfusionMode.None, ReloadOccasion.Manual, true, true, false, true), "off is ordinary");
            foreach (var mode in new[] { InfusionMode.FullAttack, InfusionMode.None, InfusionMode.NextReload,
                InfusionMode.FullAttack })
            {
                Assertions.Equal(mode == InfusionMode.FullAttack, InfuseFullAttackPolicy.ShouldBuy(mode,
                    ReloadOccasion.Inline, true, true, true, true), "current mode on an open chain");
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Inline, true,
                    false, true, true), "switching modes never reopens a lost target");
            }
        }

        internal static void InfusionModesAreExclusive()
        {
            Assertions.Equal(InfusionMode.FullAttack, InfusionModePolicy.OtherModeToSwitchOff(true, false),
                "switching Infuse Next Reload on switches Infuse Full Attack off");
            Assertions.Equal(InfusionMode.NextReload, InfusionModePolicy.OtherModeToSwitchOff(false, true),
                "switching Infuse Full Attack on switches Infuse Next Reload off");
            Assertions.Equal(InfusionMode.None, InfusionModePolicy.OtherModeToSwitchOff(false, false),
                "any other toggle (a discovery modifier) switches neither mode off");
        }

        /// <summary>The observer distinguishes target changes from permanent command termination.</summary>
        internal static void SequenceBoundaryClassifiesTargetChanges()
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
