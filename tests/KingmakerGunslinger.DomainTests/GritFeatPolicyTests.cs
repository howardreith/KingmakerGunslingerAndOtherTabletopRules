using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.GritFeats;

namespace KingmakerGunslinger.DomainTests
{
    internal static partial class Program
    {
        private static void GritFeatAmateurPool()
        {
            Assertions.Equal(1, GritFeatPolicy.AmateurStartingGrit(0), "Amateur Gunslinger starts each day with 1 grit.");
            Assertions.Equal(3, GritFeatPolicy.AmateurStartingGrit(1), "Extra Grit adds 2 starting grit.");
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
            Assertions.Equal<int?>(15, GritFeatPolicy.FeintDifficulty(3, 2, 0, 10, true), "10 + BAB + Wisdom.");
            Assertions.Equal<int?>(18, GritFeatPolicy.FeintDifficulty(3, 2, 8, 10, true), "10 + Perception when higher.");
            Assertions.Equal<int?>(19, GritFeatPolicy.FeintDifficulty(3, 2, 0, 10, false), "+4 against a nonhumanoid.");
            Assertions.Equal<int?>(23, GritFeatPolicy.FeintDifficulty(3, 2, 0, 2, false), "+8 against animal Intelligence.");
            Assertions.Equal<int?>(null, GritFeatPolicy.FeintDifficulty(3, 2, 0, 0, false), "No Intelligence: cannot be feinted.");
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
            Assertions.Equal(-2, FirearmBrokenConditionPolicy.AttackAndDamagePenalty(FirearmCondition.Broken, true),
                "A broken early pistol takes -2 on attack and damage.");
            Assertions.Equal(0, FirearmBrokenConditionPolicy.AttackAndDamagePenalty(FirearmCondition.Normal, true),
                "A sound pistol takes nothing.");
            Assertions.Equal(0, FirearmBrokenConditionPolicy.AttackAndDamagePenalty(FirearmCondition.Broken, false),
                "Other firearm families keep their existing behavior.");
            Assertions.Equal(20, FirearmBrokenConditionPolicy.CriticalEdge(true, 19), "A broken pistol threatens only on 20.");
            Assertions.Equal(19, FirearmBrokenConditionPolicy.CriticalEdge(false, 19), "A sound pistol keeps its range.");
            Assertions.Equal(2, FirearmBrokenConditionPolicy.CriticalMultiplier(true, 4), "A broken pistol crits at x2.");
            Assertions.Equal(4, FirearmBrokenConditionPolicy.CriticalMultiplier(false, 4), "A sound pistol keeps x4.");
        }
    }
}
