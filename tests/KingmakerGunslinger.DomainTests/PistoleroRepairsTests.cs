using KingmakerGunslinger.Grit;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.DomainTests
{
    internal static partial class Program
    {
        private static void UpCloseAndDeadlyPlayerText()
        {
            Assertions.Equal("As a free action, arm your next shot this turn with a one-handed firearm. A scatter shot cannot deliver " +
                "this deed. When the shot resolves, spend 1 grit to deal extra precision damage. The extra damage is 1d6 at 1st " +
                "level, 2d6 at 5th level, 3d6 at 10th level, 4d6 at 15th level, and 5d6 at 20th level. If you miss, you graze " +
                "the target for half the rolled extra damage. This damage stacks with sneak attack and other precision damage " +
                "and is never multiplied on a critical hit. The grit cost cannot be reduced.",
                UpCloseAndDeadlyPresentation.Description, "The owner's player-facing Up Close and Deadly text.");
            Assertions.True(UpCloseAndDeadlyPresentation.ArmedDescription.Contains("this turn") &&
                UpCloseAndDeadlyPresentation.ArmedDescription.Contains("when it resolves"),
                "The armed tooltip names the current-turn window and delivery on resolution.");
            foreach (int[] row in new[] { new[] { 4, 1 }, new[] { 5, 2 }, new[] { 9, 2 }, new[] { 10, 3 }, new[] { 14, 3 },
                new[] { 15, 4 }, new[] { 19, 4 }, new[] { 20, 5 } })
                Assertions.Equal(row[1], UpCloseAndDeadlyPolicy.DiceAtLevel(row[0]), "Dice at Gunslinger level " + row[0] + ".");
        }

        private static void UpCloseAndDeadlyCombatLogLines()
        {
            string hit = UpCloseAndDeadlyPresentation.DeliveryLine("Valerie", "Kobold Soldier", "Pistol", true, 2, 7, 7, 7, 2, 1);
            Assertions.Equal("Up Close and Deadly: Valerie's Pistol hit Kobold Soldier for +2d6 = 7 precision (grit 2 to 1).", hit,
                "A hit names the deed, actor, firearm, target, precision amount and grit spent.");
            string graze = UpCloseAndDeadlyPresentation.DeliveryLine("Valerie", "Kobold Sentry", "Pistol", false, 1, 5, 2, 2, 1, 0);
            Assertions.Equal("Up Close and Deadly: Valerie's Pistol missed Kobold Sentry: graze 1d6 = 5, half = 2 (grit 1 to 0).",
                graze, "A graze shows the rolled extra damage and its half rounded down (odd roll).");
            string reduced = UpCloseAndDeadlyPresentation.DeliveryLine("V", "T", "Pistol", true, 1, 6, 6, 1, 3, 2);
            Assertions.True(reduced.Contains("(1 after reduction)"), "Damage reduction shows the applied amount.");
            string long1 = UpCloseAndDeadlyPresentation.DeliveryLine(new string('A', 50), new string('B', 50), new string('C', 40),
                false, 5, 30, 15, 15, 10, 9);
            Assertions.True(long1.Length <= 160 || !long1.Contains(new string('C', 40)), "Long names drop the firearm name first.");
            Assertions.Equal("Valerie regains 1 grit: killing blow on Kobold Soldier (grit 1 to 2 of 3).",
                UpCloseAndDeadlyPresentation.AwardLine("Valerie", "Kobold Soldier", true, 1, 2, 3), "The killing-blow award line.");
            foreach (string line in new[] { hit, graze, reduced })
            {
                KingmakerGunslinger.Diagnostics.PlayerCombatLogMessagePolicy.RequireValid(line);
                Assertions.True(line.IndexOf('→') < 0, "The log font has no arrow glyph: " + line);
            }
        }

        private static void DualReloadTargetHonorsChoiceAndAutomaticNeed()
        {
            var P = KingmakerGunslinger.Reloading.DualReloadHand.Primary;
            var S = KingmakerGunslinger.Reloading.DualReloadHand.Secondary;
            var choose = (System.Func<bool, bool, bool, bool, KingmakerGunslinger.Reloading.DualReloadHand>)
                KingmakerGunslinger.Reloading.DualReloadTargetPolicy.Choose;
            Assertions.Equal(S, choose(true, true, false, false), "An explicit order with the toggle on keeps the off-hand pistol.");
            Assertions.Equal(P, choose(false, true, true, false), "Toggle off: the main-hand pistol first.");
            Assertions.Equal(S, choose(false, false, true, false), "Toggle off: the off-hand pistol when only it needs a reload.");
            Assertions.Equal(P, choose(true, true, false, true),
                "A generated reload with the toggle on loads the empty main-hand pistol, not the loaded off-hand one.");
            Assertions.Equal(S, choose(true, true, true, true), "A generated reload keeps the toggle's choice when it needs one.");
            Assertions.Equal(S, choose(false, false, true, true), "A generated reload loads the off-hand pistol when only it needs one.");
            Assertions.Equal(S, choose(true, false, false, true), "Nothing to load: the choice stands (its reason explains why).");
        }

        private static void OneHandedFirearmOffHandOffset()
        {
            string runtime = ThirdPlaytestSource("src/KingmakerGunslinger/Assets/FirearmAssetRuntime.cs");
            string profile = ThirdPlaytestSource("src/KingmakerGunslinger/Assets/FirearmPresentationProfile.cs");
            Assertions.True(profile.Contains("OneHandedOffHandEuler = new Vector3(0f, 0f, 180f)"),
                "One-handed firearms hold the measured half-turn off-hand rotation.");
            Assertions.True(runtime.Contains("if (failure == null && !requiresTwoHandRig)") &&
                runtime.Contains("offsets.m_MainHand = new EquipmentOffsets.Offsets { Position = Vector3.zero, Rotation = Vector3.zero }") &&
                runtime.Contains("Rotation = FirearmPresentationProfile.OneHandedOffHandEuler") &&
                runtime.Contains("offsets.m_SlotOffsets = new EquipmentOffsets.Offsets[0]") &&
                runtime.Contains("offsets.raceOffset = new List<EquipmentOffsets.RaceOffset>()"),
                "One-handed firearm prefabs carry native per-hand offsets with null-safe slot and race tables.");
            string delivery = ThirdPlaytestSource("src/KingmakerGunslinger/Archetypes/UpCloseAndDeadlyDelivery.cs");
            Assertions.True(!delivery.Contains("DisablePrecisionDamage = true") && delivery.Contains("packet.Precision = true"),
                "The deed's own precision packet must not disable precision damage (that drops the packet).");
        }

        private static void KillingBlowSpansTheShot()
        {
            Assertions.True(GritRecoveryPolicy.ShotCrossedToZero(5, 0), "Positive to exactly 0 is a killing blow.");
            Assertions.True(GritRecoveryPolicy.ShotCrossedToZero(3, -4),
                "The deed packet or the weapon damage crossing counts the same (one judgement after both).");
            Assertions.False(GritRecoveryPolicy.ShotCrossedToZero(0, -3), "A creature already at 0 or below awards nothing.");
            Assertions.False(GritRecoveryPolicy.ShotCrossedToZero(-2, -6), "A later packet on a downed creature awards nothing.");
            Assertions.False(GritRecoveryPolicy.ShotCrossedToZero(8, 1), "A survivor awards nothing.");
        }
    }
}
