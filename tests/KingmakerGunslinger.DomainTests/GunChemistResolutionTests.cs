using System;
using KingmakerGunslinger.GunChemist;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>Gun Chemist effort 3: Flare and Dragon's Breath resolution and Cartridge Savant (mission section 5).</summary>
    internal static class GunChemistResolutionTests
    {
        internal static void FlareOutcomes()
        {
            Assertions.True(FlareRules.HalvesBaseDamage(true), "a hit halves the base damage");
            Assertions.False(FlareRules.HalvesBaseDamage(false), "a miss halves nothing");
            Assertions.Equal(FlareTargetOutcome.Blinded, FlareRules.DirectTarget(true, false), "direct, failed save: blinded");
            Assertions.Equal(FlareTargetOutcome.Dazzled, FlareRules.DirectTarget(true, true), "direct, saved: dazzled");
            Assertions.Equal(FlareTargetOutcome.None, FlareRules.DirectTarget(false, false), "miss: nothing");
            Assertions.Equal(FlareTargetOutcome.Dazzled, FlareRules.BurstCreature(true, false, false), "burst, failed: dazzled");
            Assertions.Equal(FlareTargetOutcome.Unaffected, FlareRules.BurstCreature(true, false, true), "burst, saved: none");
            Assertions.Equal(FlareTargetOutcome.None, FlareRules.BurstCreature(true, true, false),
                "the direct target is never processed twice by the burst");
            Assertions.Equal(FlareTargetOutcome.None, FlareRules.BurstCreature(false, false, false), "no burst on a miss");
            Assertions.Equal(20, FlareRules.BurstRadiusFeet, "20-foot burst");
        }

        internal static void DragonsBreathSharedRollAndMisfire()
        {
            Assertions.True(new DragonsBreathRoll(1, 5, 0).Misfire, "a 1 and a 5 misfires");
            Assertions.True(new DragonsBreathRoll(6, 1, 0).Misfire, "either face");
            Assertions.True(new DragonsBreathRoll(1, 1, 7).Misfire, "double ones is one misfire, despite Savant");
            Assertions.False(new DragonsBreathRoll(2, 2, 0).Misfire, "2 and 2 fires");
            Assertions.Equal(0, new DragonsBreathRoll(1, 6, 5).CartridgeDamage, "a misfire deals no cartridge damage");
            Assertions.Equal(0, DragonsBreathRules.TotalBeforeDefenses(new DragonsBreathRoll(1, 4, 0), false, 9),
                "a misfire suppresses the cone, ordnance included");
            Assertions.Equal(3, DragonsBreathRules.CartridgeAfterSave(new DragonsBreathRoll(3, 4, 0), true),
                "half rounds down");
            Assertions.Throws<ArgumentOutOfRangeException>(() => new DragonsBreathRoll(0, 3, 0), "faces are 1 to 6");
        }

        internal static void SavantAppliesOnlyToGunChemistsFromLevelTwo()
        {
            Assertions.Equal(0, DragonsBreathRules.SavantDamageBonus(true, 1, 4), "level 1: no Savant");
            Assertions.Equal(4, DragonsBreathRules.SavantDamageBonus(true, 2, 4), "level 2: Int added");
            Assertions.Equal(0, DragonsBreathRules.SavantDamageBonus(true, 8, -1), "never negative");
            Assertions.Equal(0, DragonsBreathRules.SavantDamageBonus(false, 20, 5), "a Gunslinger gets base values only");
        }

        internal static void LevelPlanMatchesTheInstalledProgression()
        {
            Assertions.True(string.Join(",", GunChemistLevelPlan.RemovalLevels()) == "1,2,3,5,7,8,9,10,11,13,15,17,19",
                "removal levels: " + string.Join(",", GunChemistLevelPlan.RemovalLevels()));
            Assertions.Equal(13, GunChemistLevelPlan.RemovalLevels().Length, "13 levels carry a removal");
            Assertions.Equal(15, GunChemistLevelPlan.RemovedFeatureCount, "Throw Anything, 10 Bombs, 3 resistance, 1 immunity");
            Assertions.Equal(7, GunChemistLevelPlan.SavantLevels.Length, "seven Savant ranks");
            Assertions.Equal(SavantBonusAtLastRank(), 7, "the last rank reaches +7");
        }

        private static int SavantBonusAtLastRank()
        {
            return OrdnanceRules.SavantBonus(GunChemistLevelPlan.SavantLevels[GunChemistLevelPlan.SavantLevels.Length - 1]);
        }

        internal static void DiscriminatingCheckFromTheMission()
        {
            // Level 8, Intelligence 14 (+2): cartridge DC 18, ordnance DC 16. Raw faces 3 and 5: Savant gives 10 before a
            // save, 5 after success; infused minimum ordnance adds 6 separately: 16 or 11 before defenses.
            int savant = DragonsBreathRules.SavantDamageBonus(true, 8, 2);
            var roll = new DragonsBreathRoll(3, 5, savant);
            Assertions.Equal(18, OrdnanceRules.CartridgeDc(8, true), "cartridge DC 18");
            Assertions.Equal(16, OrdnanceRules.SaveDc(8, 2), "ordnance DC 16");
            Assertions.Equal(10, roll.CartridgeDamage, "10 before a save");
            Assertions.Equal(5, DragonsBreathRules.CartridgeAfterSave(roll, true), "5 after success");
            int minimum = OrdnanceRules.MinimumDamage(8, 2);
            Assertions.Equal(16, DragonsBreathRules.TotalBeforeDefenses(roll, false, minimum), "16 on a failed save");
            Assertions.Equal(11, DragonsBreathRules.TotalBeforeDefenses(roll, true, minimum), "11 on a successful save");
            Assertions.True(new DragonsBreathRoll(1, 5, savant).Misfire, "a 1 and 5 misfires despite the bonus");
            // Repeated at Intelligence 20 (+5): cartridge DC stays 18, ordnance DC 19; 13 plus 9 or 6 plus 9.
            var high = new DragonsBreathRoll(3, 5, DragonsBreathRules.SavantDamageBonus(true, 8, 5));
            Assertions.Equal(18, OrdnanceRules.CartridgeDc(8, true), "cartridge DC unchanged by Intelligence");
            Assertions.Equal(19, OrdnanceRules.SaveDc(8, 5), "ordnance DC 19");
            Assertions.Equal(22, DragonsBreathRules.TotalBeforeDefenses(high, false, OrdnanceRules.MinimumDamage(8, 5)), "22");
            Assertions.Equal(15, DragonsBreathRules.TotalBeforeDefenses(high, true, OrdnanceRules.MinimumDamage(8, 5)), "15");
        }
    }
}
