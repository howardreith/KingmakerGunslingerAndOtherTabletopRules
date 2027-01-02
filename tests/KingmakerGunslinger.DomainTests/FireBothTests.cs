using System;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Acquisition;
using KingmakerGunslinger.Acquisition.BetterVendors;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.GunChemist;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>GS05: Fire Both Barrels, infused second rounds in a full attack, and the shops' double-barreled firearms.</summary>
    internal static class FireBothTests
    {
        private const PlannedAttackHand P = PlannedAttackHand.Primary, S = PlannedAttackHand.Secondary;

        internal static void RefusedBeforeAnythingIsSpent()
        {
            Assertions.Equal(FireBothRefusal.None, Evaluate(), "Two rounds, a sound or Broken firearm.");
            Assertions.Equal(4, FireBothPolicy.AttackPenalty, "-4 on each shot.");
            Assertions.Equal(FireBothRefusal.NoFirearm, Evaluate(firearm: false), "no firearm in the chosen hand");
            Assertions.Equal(FireBothRefusal.OneBarrel, Evaluate(twoBarrels: false), "a single-barreled firearm in the chosen hand");
            Assertions.Equal(FireBothRefusal.NotLoaded, Evaluate(rounds: 1), "one round");
            Assertions.Equal(FireBothRefusal.NotLoaded, Evaluate(rounds: 0), "no round");
            Assertions.Equal(FireBothRefusal.Wrecked, Evaluate(wrecked: true, rounds: 0), "Wrecked comes before empty.");
            Assertions.Equal(FireBothRefusal.NoPermission, Evaluate(mayFire: false), "no permission to fire");
            Assertions.Equal(FireBothRefusal.Cartridge, Evaluate(cone: true), "a cone has no attack roll");
            Assertions.Equal(FireBothRefusal.HeldAfterMisfire, Evaluate(automatic: true, held: true), "Auto-use does not fire a firearm that just broke.");
            Assertions.Equal(FireBothRefusal.None, Evaluate(held: true), "An order of the player does.");
            foreach (FireBothRefusal refusal in Enum.GetValues(typeof(FireBothRefusal)))
                Assertions.Equal(refusal == FireBothRefusal.None, FireBothPolicy.Reason(refusal) == null, "A disabled action says why: " + refusal);
        }

        internal static void OneInfusedShotEachRound()
        {
            Assertions.Equal(FireBothRefusal.None, Evaluate(infusions: 1), "One infused and one plain round leave together.");
            Assertions.Equal(FireBothRefusal.TwoInfusions, Evaluate(infusions: 2), "Two infused rounds would be two infused shots.");
            Assertions.Equal(FireBothRefusal.InfusionSpent, Evaluate(infusions: 1, spent: true), "The infused shot of this round was made.");
            Assertions.Equal(FireBothRefusal.None, Evaluate(infusions: 0, spent: true), "Plain rounds are not limited by it.");
        }

        private static FireBothRefusal Evaluate(bool firearm = true, bool twoBarrels = true, bool mayFire = true, bool wrecked = false, int rounds = 2,
            bool cone = false, int infusions = 0, bool spent = false, bool automatic = false, bool held = false)
        {
            return FireBothPolicy.Evaluate(firearm, twoBarrels, mayFire, wrecked, rounds, cone, infusions, spent, automatic, held);
        }

        internal static void TwoMisfiresSettleOnce()
        {
            for (int misfires = 0; misfires <= 2; misfires++)
            {
                int settled = 0, which = -1;
                var shared = new SharedMisfire();
                for (int index = 0; index < misfires; index++)
                {
                    int shot = index;
                    shared.Add(() => { settled++; which = shot; });
                }
                Assertions.Equal(0, settled, "Nothing changes while a shot is still in the air.");
                Assertions.Equal(misfires != 0, shared.Settle(), "settles when a misfire remains");
                Assertions.Equal(misfires == 0 ? 0 : 1, settled, misfires + " misfires change the firearm at most once");
                Assertions.Equal(misfires == 0 ? -1 : 0, which, "The first misfire decides.");
                Assertions.True(!shared.Settle() && settled <= 1, "A second call does nothing.");
                Assertions.Throws<InvalidOperationException>(() => shared.Add(() => settled++), "No misfire arrives after the end.");
            }
        }

        internal static void ASecondInfusedRoundStaysInItsBarrel()
        {
            var order = new[] { P, P, P };
            Assertions.Equal(2, Plan(order, 2, 0, default(OrdnanceBudget)), "Two plain rounds give two shots, never three.");
            Assertions.Equal(1, Plan(order, 2, 0, Paid(true, true)), "With both rounds infused only one shot is lawful.");
            Assertions.Equal(2, Plan(order, 2, 0, Paid(true, false)), "Infused, then plain.");
            Assertions.Equal(2, Plan(order, 2, 0, Paid(false, true)), "Plain, then infused.");
            OrdnanceBudget spent = Paid(false, true);
            spent.AllowanceSpent = true;
            Assertions.Equal(1, Plan(order, 2, 0, spent), "The infused round waits when this round's infused shot was made.");
            OrdnanceBudget off = Paid(true, false);
            off.SecondaryPaid = true;
            Assertions.Equal(2, Plan(new[] { P, S, P }, 2, 1, off), "The off hand's infused round does not block the plain round of the main hand.");
        }

        private static OrdnanceBudget Paid(bool first, bool second)
        {
            return new OrdnanceBudget(first, false, false, false, false, InfusionMode.None, 0) { PrimarySecondPaid = second };
        }

        private static int Plan(PlannedAttackHand[] order, int main, int off, OrdnanceBudget budget)
        {
            return DualFirearmAttackPlanPolicy.PlanFullAttack(order, new HandResources(main, true, false, false),
                new HandResources(off, true, false, false), 0, false, budget)
                .Sources.Count(source => source == PlannedShotSource.Loaded);
        }

        internal static void ShopsFollowTheOtherFirearms()
        {
            ProgressionWeaponSpec[] added = ProgressionWeaponCatalog.DoubleBarreled;
            Assertions.Equal(20, added.Length, "Ordinary and Reliable +1 to +5 of two firearms.");
            string manifest = File.ReadAllText(Path.Combine("blueprints", "blueprints.json"));
            foreach (ProgressionWeaponSpec spec in added)
            {
                ProgressionWeaponSpec found;
                Assertions.True(ProgressionWeaponCatalog.TryGetByGuid(spec.Guid, out found) && ReferenceEquals(found, spec), "The sales record must know " + spec.Symbol);
                Assertions.True(manifest.Contains("\"symbol\": \"" + spec.Symbol + "\", \"guid\": \"" + spec.Guid + "\""), "The ledger misses " + spec.Symbol);
                Assertions.True(spec.Module == ProgressionContentModule.Gunslinger && spec.IsFirearm && !spec.ReusesCanonicalItem, spec.Symbol);
                int bonus = spec.ActualEnhancement + (spec.Reliable ? 1 : 0);
                Assertions.Equal((spec.Family == ProgressionWeaponFamily.DoubleBarreledPistol ? 1750 : 2500) + 300 + 2000 * bonus * bonus, spec.Cost, "price of " + spec.DisplayName);
                Assertions.Equal(spec.ActualEnhancement, spec.UnlockTier, "A Reliable firearm comes with the ordinary one of the same bonus.");
            }
            Assertions.Equal(4050, added.Single(value => value.DisplayName == "Double-Barreled Pistol +1").Cost, "pistol +1");
            Assertions.Equal(74800, added.Single(value => value.DisplayName == "Reliable Double-Barreled Musket +5").Cost, "Reliable musket +5");
            Assertions.Equal(70, ProgressionWeaponCatalog.All.Concat(added).Select(value => value.Guid).Distinct().Count(), "No identity is shared.");

            string[] mundane = DoubleBarreledCatalog.Kinds.Select(DoubleBarreledCatalog.ItemSymbol).ToArray();
            Assertions.True(DoubleBarreledCatalog.EarlyStock.SequenceEqual(mundane), "Oleg sells no magic firearm.");
            Assertions.True(DoubleBarreledCatalog.LaterStock.Take(2).SequenceEqual(mundane) && DoubleBarreledCatalog.LaterStock.Skip(2).SequenceEqual(
                added.Where(value => value.ActualEnhancement == 1 && !value.Reliable).Select(value => value.Symbol)), "The capital sells one plain and one +1 of each.");

            var all = ProgressionWeaponCatalog.All.Concat(added).ToArray();
            BetterVendorsGrantPlan catchUp = BetterVendorsGrantPlanner.PlanCatchUp(all, new ProgressionModuleState(true, true, true),
                guid => ProgressionWeaponCatalog.All.Any(value => value.Guid == guid), true, 5);
            Assertions.Equal(12, catchUp.Grants.Length, "A save with every released entry granted still gets the new ones up to +3, once.");
            Assertions.Equal(0, BetterVendorsGrantPlanner.PlanCatchUp(all, new ProgressionModuleState(true, true, true), guid => true, true, 9).Grants.Length, "never twice");
            Assertions.Equal(0, BetterVendorsGrantPlanner.PlanCatchUp(added, new ProgressionModuleState(false, true, true), guid => false, true, 9).Grants.Length, "module off");
        }
    }
}
