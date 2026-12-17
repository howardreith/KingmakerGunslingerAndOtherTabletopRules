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

        internal static void ChargeAtEachEligibleLoad()
        {
            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
            {
                bool full = mode == InfusionMode.FullAttack;
                foreach (var occasion in new[] { ReloadOccasion.Opening, ReloadOccasion.Manual, ReloadOccasion.AutoUse, ReloadOccasion.Inline })
                foreach (bool shot in new[] { false, true })
                foreach (bool bought in new[] { false, true })
                    {
                    bool buy = InfuseFullAttackPolicy.ShouldBuy(mode, occasion, true, true, bought);
                    Assertions.Equal(full || !bought, buy, "reload " + occasion);
                    var pair = new KingmakerGunslinger.Firing.OrdnanceBudget(false, false, shot, true, false, mode, 2, bought);
                    Assertions.Equal(buy, pair.Buy(1), "prior discharge independent of purchase");
                    Assertions.Equal(!shot || !buy, pair.Discharge(buy), "prior discharge still gates fire");
                }
                var budget = new KingmakerGunslinger.Firing.OrdnanceBudget(false, false, false, true, false, mode, 11);
                for (int i = 0; i < 3; i++)
                {
                    bool paid = budget.Buy(i);
                    Assertions.Equal(full || i == 0, paid, "three earned attacks");
                    Assertions.True(budget.Discharge(paid), "legal replacement shot");
                }
                Assertions.Equal(full ? 8 : 10, budget.Uses, "nothing spent without a fourth load");
                budget.Repeat = false;
                Assertions.Equal(full, budget.Buy(0), "real fourth reload");
                Assertions.Equal(full ? 7 : 10, budget.Uses, "pool after preparation");
                Assertions.Equal(!full, budget.Discharge(full), "new command does not inherit repeat");
                var prior = new KingmakerGunslinger.Firing.OrdnanceBudget(true, false, false, true, false, mode, 11);
                Assertions.True(prior.Discharge(true) && prior.Buy(1), "prior round bullet cannot consume a new purchase");
                prior.Mode = InfusionMode.NextReload;
                Assertions.False(prior.Buy(2), "switching to Basic cannot grant another purchase");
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

        internal static void OnlyAuthorizedLoadsCanSpend()
        {
            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
            {
                foreach (var occasion in new[] { ReloadOccasion.Background, ReloadOccasion.Cancelled })
                    Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, occasion, true, true, false), "no authority");
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Inline, true, false, false),
                    "a stale ticket cannot spend");
                Assertions.Equal(mode == InfusionMode.NextReload,
                    InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Inline, false, true, false),
                    "Basic can pay without Fast for the first actual reload");
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(InfusionMode.None, ReloadOccasion.Manual,
                    true, true, false), "off is ordinary");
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
