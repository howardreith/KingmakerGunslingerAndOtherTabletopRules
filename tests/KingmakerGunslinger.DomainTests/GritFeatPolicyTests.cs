using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.GritFeats;

namespace KingmakerGunslinger.DomainTests
{
    internal static partial class Program
    {
        private static void GritFeatPoolMaximum()
        {
            Assertions.Equal(1, GritFeatPolicy.Maximum(-1, 0), "The cap is the Wisdom modifier, minimum 1.");
            Assertions.Equal(4, GritFeatPolicy.Maximum(4, 0), "The cap follows the Wisdom modifier.");
            Assertions.Equal(8, GritFeatPolicy.Maximum(4, 2), "Each Extra Grit adds 2 to the cap.");
        }

        private static void GritFeatExtraGritRepeat()
        {
            Assertions.False(GritFeatPolicy.MayTakeExtraGrit(false, 0, true), "Extra Grit needs grit.");
            Assertions.True(GritFeatPolicy.MayTakeExtraGrit(true, 0, false), "The first Extra Grit needs only grit.");
            Assertions.False(GritFeatPolicy.MayTakeExtraGrit(true, 1, false), "Repeating it needs Gunslinger levels.");
            Assertions.True(GritFeatPolicy.MayTakeExtraGrit(true, 2, true), "A gunslinger may repeat it.");
        }

        private static void GritFeatGunTwirlingPassive()
        {
            Assertions.True(GritFeatPolicy.FreeFirearmHolster(true, true, 1, true), "Gun Twirling + Quick Draw + 1 grit holsters free.");
            Assertions.False(GritFeatPolicy.FreeFirearmHolster(true, false, 3, true), "The passive benefit needs Quick Draw.");
            Assertions.False(GritFeatPolicy.FreeFirearmHolster(true, true, 0, true), "Spending the last grit ends the free holster.");
            Assertions.False(GritFeatPolicy.FreeFirearmHolster(false, true, 3, true), "Quick Draw alone does not holster free.");
            Assertions.False(GritFeatPolicy.FreeFirearmHolster(true, true, 3, false), "Only one-handed firearms.");
        }

        private static void GritFeatFeintDifficulty()
        {
            Assertions.Equal<int?>(15, GritFeatPolicy.FeintDifficulty(3, 2, 0, true, 10, true, false), "10 + BAB + Wisdom.");
            Assertions.Equal<int?>(18, GritFeatPolicy.FeintDifficulty(3, 2, 8, true, 10, true, false),
                "A target trained in Perception (Sense Motive) uses 10 + Perception when higher.");
            Assertions.Equal<int?>(15, GritFeatPolicy.FeintDifficulty(3, 2, 8, false, 10, true, false),
                "An untrained target's Perception modifier never replaces 10 + BAB + Wisdom.");
            Assertions.Equal<int?>(15, GritFeatPolicy.FeintDifficulty(3, 2, 1, true, 10, true, false),
                "A trained but lower Perception keeps 10 + BAB + Wisdom.");
            Assertions.Equal<int?>(19, GritFeatPolicy.FeintDifficulty(3, 2, 0, false, 10, false, false), "+4 against a nonhumanoid.");
            Assertions.Equal<int?>(23, GritFeatPolicy.FeintDifficulty(3, 2, 0, false, 2, false, false), "+8 against animal Intelligence.");
            Assertions.Equal<int?>(23, GritFeatPolicy.FeintDifficulty(3, 2, 0, false, 1, true, false),
                "Animal Intelligence takes the +8 alone, not +12.");
            Assertions.Equal<int?>(null, GritFeatPolicy.FeintDifficulty(3, 2, 0, false, 0, false, false), "No Intelligence: cannot be feinted.");
            Assertions.Equal<int?>(null, GritFeatPolicy.FeintDifficulty(3, 2, 0, false, 10, false, true),
                "A mindless creature with a positive Kingmaker Intelligence cannot be feinted.");
        }

        private static void GritFeatFeintEligibility()
        {
            Assertions.True(GritFeatPolicy.CanBeFeinted(2, false), "An animal can be feinted.");
            Assertions.False(GritFeatPolicy.CanBeFeinted(0, false), "No Intelligence cannot be feinted.");
            Assertions.False(GritFeatPolicy.CanBeFeinted(10, true), "Classified mindless cannot be feinted.");
            Assertions.True(GritFeatPolicy.ClassifiedMindless(true, true, false), "A mindless-classified undead is mindless.");
            Assertions.False(GritFeatPolicy.ClassifiedMindless(true, false, true), "An intelligent undead is not mindless.");
            Assertions.True(GritFeatPolicy.ClassifiedMindless(false, false, true), "Vermin racial Hit Dice: mindless.");
            Assertions.False(GritFeatPolicy.ClassifiedMindless(false, false, false), "Others follow their Intelligence.");

            Assertions.True(GritFeatPolicy.TargetCanSeePerformer(true, false, true, false, false, false), "A seeing target.");
            Assertions.False(GritFeatPolicy.TargetCanSeePerformer(false, false, true, false, false, false), "Unconscious.");
            Assertions.False(GritFeatPolicy.TargetCanSeePerformer(true, true, true, false, false, true), "Blind.");
            Assertions.False(GritFeatPolicy.TargetCanSeePerformer(true, false, false, false, false, false), "No line of sight.");
            Assertions.False(GritFeatPolicy.TargetCanSeePerformer(true, false, true, true, false, false),
                "A performer hidden in stealth from the target's group.");
            Assertions.False(GritFeatPolicy.TargetCanSeePerformer(true, false, true, false, true, false), "An invisible performer.");
            Assertions.True(GritFeatPolicy.TargetCanSeePerformer(true, false, true, false, true, true),
                "See Invisibility or True Seeing sees an invisible performer.");
        }

        private static void GritFeatAmateurRetirement()
        {
            Assertions.True(GritFeatPolicy.RetireAmateurDeed(false, false),
                "A deed Amateur Gunslinger alone granted is removed with it.");
            Assertions.False(GritFeatPolicy.RetireAmateurDeed(true, false),
                "A later grant that overwrote the deed's recorded source keeps the deed.");
            Assertions.False(GritFeatPolicy.RetireAmateurDeed(false, true),
                "A deed an owned class level's progression grants (kept deed overlapping the class) stays.");
            Assertions.True(GritFeatPolicy.RetireGritPool(false, true),
                "An Amateur-only character's leftover grit pool is removed.");
            Assertions.False(GritFeatPolicy.RetireGritPool(true, true), "The class grit feature's pool is never touched.");
            Assertions.False(GritFeatPolicy.RetireGritPool(false, false), "Nothing to remove without a pool.");
        }

        private static void FirearmUseRequiresClassGrit()
        {
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.MayFire(true, false),
                "A party character without the grit class feature cannot fire, whatever its proficiency.");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.MayFire(true, true),
                "Owning the grit class feature permits firing (also at zero grit points).");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.MayFire(false, false),
                "Characters outside the party are not restricted.");
            Assertions.Equal(KingmakerGunslinger.Firing.EmptyFirearmCommandDisposition.RejectNoClassGrit,
                KingmakerGunslinger.Firing.EmptyFirearmAttackPolicy.EvaluateUse(true, false, false),
                "An order with nothing but a shot the character may not fire is refused before any reload is queued.");
            Assertions.Equal(KingmakerGunslinger.Firing.EmptyFirearmCommandDisposition.Allow,
                KingmakerGunslinger.Firing.EmptyFirearmAttackPolicy.EvaluateUse(false, false, false),
                "Without a held firearm the rule does not apply (other weapons attack normally).");
            Assertions.Equal("Valerie needs the Gunslinger’s Grit or the Gun Chemist’s Alchemical Ordnance class feature to fire Pistol.",
                KingmakerGunslinger.Firing.FirearmUsePolicy.DeniedMessage("Valerie", "Pistol"), "The player-facing reason.");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.ShouldWarn(10d, null), "The first refusal warns.");
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.ShouldWarn(11d, 10d),
                "Automatic retries within the interval do not repeat the warning.");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.ShouldWarn(13d, 10d), "A later refusal warns again.");
        }

        private static void GritFeatExtraGritRanks()
        {
            Assertions.True(GritFeatPolicy.MayTakeExtraGrit(true, 10, true), "No ten-rank cap: an eleventh Extra Grit.");
            Assertions.True(GritFeatPolicy.MayTakeExtraGrit(true, 17, true), "A level-20 gunslinger's later ranks.");
            Assertions.True(GritFeatPolicy.ExtraGritRankCeiling >= 30,
                "The engine rank ceiling exceeds every feat choice a level-20 character makes.");
            Assertions.Equal(GritFeatPolicy.Maximum(4, 0) + 22, GritFeatPolicy.Maximum(4, 11), "Every rank adds 2 grit.");
        }

        private static void GritFeatPublicationFollowsModule()
        {
            foreach (bool gunslinger in new[] { false, true })
            {
                var configuration = new KingmakerGunslinger.FeatureModules.FeatureModuleConfiguration(gunslinger, true, true,
                    true, true, true, true, true, true, true, true, true, true);
                var plan = new KingmakerGunslinger.FeatureModules.FeatureModulePublicationPlan(configuration);
                var decision = GritFeatPolicy.Publication(plan.GunslingerFeats);
                Assertions.Equal(gunslinger, decision.OfferFeats, "The grit feats follow the Gunslinger feat publication.");
            }
        }

        private static void GritFeatPerPerformerFeint()
        {
            Assertions.True(GritFeatPolicy.NewFeintReplacesExisting(true), "The same performer refreshes its own feint.");
            Assertions.False(GritFeatPolicy.NewFeintReplacesExisting(false), "Another performer's feint is kept.");
            Assertions.False(GritFeatPolicy.FeintApplies(false, true, false),
                "A second performer's melee attack never consumes the first performer's feint.");

            int started = 0;
            Assertions.False(GritFeatPolicy.FeintExpires(ref started, GritFeatPolicy.FeintTurnSignal.OtherTurnStarted),
                "Other turns before the performer's next turn keep the feint.");
            Assertions.False(GritFeatPolicy.FeintExpires(ref started, GritFeatPolicy.FeintTurnSignal.PerformerTurnStarted),
                "The performer's next turn begins with the feint.");
            Assertions.True(GritFeatPolicy.FeintExpires(ref started, GritFeatPolicy.FeintTurnSignal.OtherTurnStarted),
                "The next turn after the performer's next turn ends it.");
            int alone = 0;
            GritFeatPolicy.FeintExpires(ref alone, GritFeatPolicy.FeintTurnSignal.PerformerTurnStarted);
            Assertions.True(GritFeatPolicy.FeintExpires(ref alone, GritFeatPolicy.FeintTurnSignal.PerformerTurnStarted),
                "A performer acting alone: its turn after next ends it too.");

            Assertions.Equal(12d, GritFeatPolicy.FeintRealTimeSeconds(true, 0d),
                "Real time, standard-action feint: the round it starts plus one round.");
            Assertions.Equal(8.5d, GritFeatPolicy.FeintRealTimeSeconds(false, 2.5d),
                "Real time, Improved Feint: the rest of the current round plus one round.");
            Assertions.Equal(6d, GritFeatPolicy.FeintRealTimeSeconds(false, 0d), "No round in progress: one round.");
            Assertions.Equal(12d, GritFeatPolicy.FeintTurnBasedBackstopSeconds,
                "Turn-based backstop: the start of the performer's turn after next.");
        }

        private static void GritFeatStrictFeintBenefit()
        {
            Assertions.True(GritFeatPolicy.FeintApplies(true, true, false), "The performer's melee attack benefits.");
            Assertions.False(GritFeatPolicy.FeintApplies(true, false, false), "A firearm feint does not extend to ranged attacks.");
            Assertions.True(GritFeatPolicy.FeintApplies(true, false, true), "Ranged Feint extends it to the performer's ranged attacks.");
            Assertions.False(GritFeatPolicy.FeintApplies(false, true, true), "No other attacker benefits.");
        }
    
        private static void BrokenConditionPenalty()
        {
            foreach (FirearmDefinition early in new[] { FirearmDefinitions.CreateEarlyPistol(),
                FirearmDefinitions.CreateEarlyMusket(), FirearmDefinitions.CreateEarlyBlunderbuss() })
            {
                Assertions.Equal(-2, FirearmBrokenConditionPolicy.AttackAndDamagePenalty(early, FirearmCondition.Broken),
                    early.Kind + ": Broken takes -2 on attack and damage.");
                Assertions.Equal(0, FirearmBrokenConditionPolicy.AttackAndDamagePenalty(early, FirearmCondition.Normal),
                    early.Kind + ": sound takes nothing.");
                // Wrecked cannot fire at all; it must not also be treated as Broken.
                Assertions.False(FirearmBrokenConditionPolicy.Applies(early, FirearmCondition.Wrecked),
                    early.Kind + ": Wrecked is not Broken.");
            }
            foreach (FirearmDefinition legacy in new[] { FirearmDefinitions.CreateAdvancedRifle(), FirearmDefinitions.CreateAdvancedRevolver() })
                Assertions.False(FirearmBrokenConditionPolicy.Applies(legacy, FirearmCondition.Broken),
                    legacy.Kind + ": a legacy advanced firearm keeps its behavior.");
            Assertions.False(FirearmBrokenConditionPolicy.Applies(null, FirearmCondition.Broken), "No firearm, no penalty.");
            Assertions.Equal(20, FirearmBrokenConditionPolicy.CriticalEdge(true, 19), "A broken pistol threatens only on 20.");
            Assertions.Equal(19, FirearmBrokenConditionPolicy.CriticalEdge(false, 19), "A sound pistol keeps its range.");
            Assertions.Equal(2, FirearmBrokenConditionPolicy.CriticalMultiplier(true, 4), "A broken pistol crits at x2.");
            Assertions.Equal(4, FirearmBrokenConditionPolicy.CriticalMultiplier(false, 4), "A sound pistol keeps x4.");
        }
    }
}
