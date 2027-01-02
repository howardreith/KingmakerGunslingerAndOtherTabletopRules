using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Gunsmithing;
using KingmakerGunslinger.Classes;
using KingmakerGunslinger.Reloading;
using KingmakerGunslinger.Rules;
using KingmakerGunslinger.Deeds;

namespace KingmakerGunslinger.DomainTests
{
    internal static class ArchetypeFoundationTests
    {
        internal static void HandednessCatalogExact()
        {
            Assertions.Equal(FirearmHandedness.OneHanded,
                FirearmHandednessPolicy.Require(FirearmKind.Pistol),
                "Pistol family changed.");
            Assertions.Equal(FirearmHandedness.OneHanded,
                FirearmHandednessPolicy.Require(FirearmKind.Revolver),
                "Revolver family changed.");
            Assertions.Equal(FirearmHandedness.TwoHanded,
                FirearmHandednessPolicy.Require(FirearmKind.Musket),
                "Musket family changed.");
            Assertions.Equal(FirearmHandedness.TwoHanded,
                FirearmHandednessPolicy.Require(FirearmKind.Blunderbuss),
                "Blunderbuss family changed.");
            Assertions.Equal(FirearmHandedness.TwoHanded,
                FirearmHandednessPolicy.Require(FirearmKind.Rifle),
                "Rifle family changed.");
        }

        internal static void HandednessFamilyMatching()
        {
            Assertions.True(FirearmHandednessPolicy.Matches(FirearmKind.Pistol,
                FirearmHandedness.OneHanded), "Pistol did not match one-handed scope.");
            Assertions.True(FirearmHandednessPolicy.Matches(FirearmKind.Revolver,
                FirearmHandedness.OneHanded), "Revolver did not match one-handed scope.");
            Assertions.False(FirearmHandednessPolicy.Matches(FirearmKind.Musket,
                FirearmHandedness.OneHanded), "Musket leaked into one-handed scope.");
            Assertions.True(FirearmHandednessPolicy.Matches(FirearmKind.Musket,
                FirearmHandedness.TwoHanded), "Musket did not match two-handed scope.");
            Assertions.True(FirearmHandednessPolicy.Matches(FirearmKind.Blunderbuss,
                FirearmHandedness.TwoHanded), "Blunderbuss did not match two-handed scope.");
            Assertions.True(FirearmHandednessPolicy.Matches(FirearmKind.Rifle,
                FirearmHandedness.TwoHanded), "Rifle did not match two-handed scope.");
            Assertions.False(FirearmHandednessPolicy.Matches(FirearmKind.Revolver,
                FirearmHandedness.TwoHanded), "Revolver leaked into two-handed scope.");
        }

        internal static void HandednessUnknownFailsClosed()
        {
            FirearmHandedness actual;
            Assertions.False(FirearmHandednessPolicy.TryGet(FirearmKind.Unknown,
                out actual), "Unknown kind received a family.");
            Assertions.Equal(FirearmHandedness.Unknown, actual,
                "Unknown kind returned a non-fail-closed family.");
            Assertions.False(FirearmHandednessPolicy.Matches(FirearmKind.Unknown,
                FirearmHandedness.OneHanded), "Unknown kind matched one-handed scope.");
            Assertions.False(FirearmHandednessPolicy.Matches(FirearmKind.Unknown,
                FirearmHandedness.TwoHanded), "Unknown kind matched two-handed scope.");
            Assertions.False(FirearmHandednessPolicy.Matches(FirearmKind.Pistol,
                FirearmHandedness.Unknown), "Unknown scope matched a firearm.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                FirearmHandednessPolicy.Require(FirearmKind.Unknown),
                "Unknown kind did not fail closed.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                FirearmHandednessPolicy.Require((FirearmKind)999),
                "Undefined kind did not fail closed.");
        }

        internal static void FullProficiencyPermitsAll()
        {
            foreach (FirearmKind kind in new[] { FirearmKind.Pistol,
                FirearmKind.Revolver, FirearmKind.Musket,
                FirearmKind.Blunderbuss, FirearmKind.Rifle })
                Assertions.True(FirearmProficiencyPolicy.CanUse(1, kind,
                    true, false, false), "Full proficiency rejected " + kind + ".");
        }

        internal static void OneHandedProficiencyExact()
        {
            Assertions.True(FirearmProficiencyPolicy.CanUse(1, FirearmKind.Pistol,
                false, true, false), "Pistolero scope rejected Pistol.");
            Assertions.True(FirearmProficiencyPolicy.CanUse(1, FirearmKind.Revolver,
                false, true, false), "Pistolero scope rejected Revolver.");
            foreach (FirearmKind kind in new[] { FirearmKind.Musket,
                FirearmKind.Blunderbuss, FirearmKind.Rifle })
                Assertions.False(FirearmProficiencyPolicy.CanUse(1, kind,
                    false, true, false), "Pistolero scope admitted " + kind + ".");
        }

        internal static void TwoHandedProficiencyExact()
        {
            foreach (FirearmKind kind in new[] { FirearmKind.Musket,
                FirearmKind.Blunderbuss, FirearmKind.Rifle })
                Assertions.True(FirearmProficiencyPolicy.CanUse(1, kind,
                    false, false, true), "Musket Master scope rejected " + kind + ".");
            Assertions.False(FirearmProficiencyPolicy.CanUse(1, FirearmKind.Pistol,
                false, false, true), "Musket Master scope admitted Pistol.");
            Assertions.False(FirearmProficiencyPolicy.CanUse(1, FirearmKind.Revolver,
                false, false, true), "Musket Master scope admitted Revolver.");
        }

        internal static void ProficiencyFailsClosed()
        {
            Assertions.False(FirearmProficiencyPolicy.CanUse(1, FirearmKind.Pistol,
                false, false, false), "Absent proficiency admitted a firearm.");
            Assertions.False(FirearmProficiencyPolicy.CanUse(0, FirearmKind.Pistol,
                true, true, true), "Missing marker admitted a firearm.");
            Assertions.False(FirearmProficiencyPolicy.CanUse(2, FirearmKind.Pistol,
                true, true, true), "Multiple markers admitted a firearm.");
            Assertions.False(FirearmProficiencyPolicy.CanUse(1, FirearmKind.Unknown,
                true, true, true), "Unknown kind was admitted.");
            Assertions.False(FirearmProficiencyPolicy.CanUse(1, (FirearmKind)999,
                true, true, true), "Undefined kind was admitted.");
        }

        internal static void ScopedActionAccess()
        {
            Assertions.False(FirearmProficiencyPolicy.GrantsScatter(
                FirearmHandedness.OneHanded),
                "One-handed proficiency incorrectly grants Scatter Shot.");
            Assertions.True(FirearmProficiencyPolicy.GrantsScatter(
                FirearmHandedness.TwoHanded),
                "Two-handed proficiency did not grant Scatter Shot.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                FirearmProficiencyPolicy.GrantsScatter(FirearmHandedness.Unknown),
                "Unknown proficiency scope did not fail closed.");
        }

        internal static void StartingFirearmPrecedence()
        {
            Assertions.Equal(StartingFirearmProfile.BaseDefault, StartingFirearmPolicy.Resolve(false, false, null),
                "A Gunslinger without a choice, as after an automatic creation, does not keep the default.");
            foreach (FirearmKind? chosen in new FirearmKind?[] { null, FirearmKind.Pistol, FirearmKind.Musket, FirearmKind.Blunderbuss })
            {
                Assertions.Equal(StartingFirearmProfile.Pistolero, StartingFirearmPolicy.Resolve(false, true, chosen),
                    "Pistolero did not override the choice " + chosen);
                foreach (bool pistolero in new[] { false, true })
                    Assertions.Equal(StartingFirearmProfile.MusketMaster, StartingFirearmPolicy.Resolve(true, pistolero, chosen),
                        "Musket Master did not override the choice " + chosen);
            }
            Assertions.Equal(StartingFirearmProfile.ExplicitPistol, StartingFirearmPolicy.Resolve(false, false, FirearmKind.Pistol), "chosen pistol");
            Assertions.Equal(StartingFirearmProfile.ExplicitMusket, StartingFirearmPolicy.Resolve(false, false, FirearmKind.Musket), "chosen musket");
            Assertions.Equal(StartingFirearmProfile.ExplicitBlunderbuss, StartingFirearmPolicy.Resolve(false, false, FirearmKind.Blunderbuss), "chosen blunderbuss");
            foreach (FirearmKind other in Enum.GetValues(typeof(FirearmKind)).Cast<FirearmKind>()
                .Except(new[] { FirearmKind.Pistol, FirearmKind.Musket, FirearmKind.Blunderbuss }))
                Assertions.Equal(StartingFirearmProfile.BaseDefault, StartingFirearmPolicy.Resolve(false, false, other), other + " is no starter");
        }

        internal static void StartingFirearmExactKind()
        {
            foreach (StartingFirearmProfile profile in Enum.GetValues(typeof(StartingFirearmProfile)))
            {
                FirearmKind expected = profile == StartingFirearmProfile.MusketMaster || profile == StartingFirearmProfile.ExplicitMusket
                    ? FirearmKind.Musket : profile == StartingFirearmProfile.ExplicitBlunderbuss ? FirearmKind.Blunderbuss : FirearmKind.Pistol;
                Assertions.Equal(expected, StartingFirearmPolicy.KindOf(profile), "firearm of " + profile);
            }
        }

        private sealed class FullList : System.Collections.ObjectModel.Collection<string>
        {
            protected override void InsertItem(int index, string item) { throw new NotSupportedException("fault"); }
        }

        internal static void StartingFirearmPublication()
        {
            var level = new List<string> { "grit", "deeds" };
            var pistolero = new List<string> { "proficiencies" };
            var musketMaster = new List<string> { "dodge" };
            bool refused = false;
            try { StartingFirearmPolicy.Publish(new IList<string>[] { level, pistolero, new FullList() }, "choice"); }
            catch (NotSupportedException) { refused = true; }
            Assertions.True(refused && level.Count == 2 && pistolero.Count == 1, "a failed publication left the choice in one of the lists");
            StartingFirearmPolicy.Publish(new IList<string>[] { level, pistolero, musketMaster }, "choice");
            Assertions.True(level.SequenceEqual(new[] { "grit", "deeds", "choice" }) && pistolero.Last() == "choice" && musketMaster.Last() == "choice",
                "the choice is not last in the class and in both archetypes that replace it");
            Assertions.Throws<InvalidOperationException>(() => StartingFirearmPolicy.Publish(new IList<string>[] { level, new List<string>() }, "choice"),
                "a second publication was accepted");
            Assertions.Equal(1, level.Count(value => value == "choice"), "published once");
        }

        internal static void TrainingThresholdsAndFamilies()
        {
            Assertions.False(FirearmTrainingPolicy.Evaluate(FirearmKind.Pistol,
                4, false, 0, 0).Eligible, "Level 4 acquired training.");
            for (int rank = 1; rank <= 4; rank++)
            {
                FirearmTrainingEntitlement pistol = FirearmTrainingPolicy.Evaluate(
                    FirearmKind.Pistol, 4, false, rank, 0);
                Assertions.Equal(4 + rank - 1, pistol.DamageBonus,
                    "Pistol Training rank scaling changed.");
                Assertions.True(pistol.ReducedBrokenMisfire,
                    "Pistol Training lost Broken misfire reduction.");
                FirearmTrainingEntitlement musket = FirearmTrainingPolicy.Evaluate(
                    FirearmKind.Musket, 4, false, 0, rank);
                Assertions.Equal(4 + rank - 1, musket.DamageBonus,
                    "Musket Training rank scaling changed.");
            }
            Assertions.False(FirearmTrainingPolicy.Evaluate(FirearmKind.Musket,
                4, false, 4, 0).Eligible,
                "Pistol Training leaked to a two-handed firearm.");
            Assertions.False(FirearmTrainingPolicy.Evaluate(FirearmKind.Revolver,
                4, false, 0, 4).Eligible,
                "Musket Training leaked to a one-handed firearm.");
        }

        internal static void TrainingOverlapAndNegativeDexterity()
        {
            FirearmTrainingEntitlement overlap = FirearmTrainingPolicy.Evaluate(
                FirearmKind.Pistol, 3, true, 4, 0);
            Assertions.Equal(6, overlap.DamageBonus,
                "Overlapping training summed or selected the lower entitlement.");
            FirearmTrainingEntitlement negative = FirearmTrainingPolicy.Evaluate(
                FirearmKind.Musket, -2, false, 0, 1);
            Assertions.Equal(-2, negative.DamageBonus,
                "Negative Dexterity was clamped or ignored.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                FirearmTrainingPolicy.Evaluate(FirearmKind.Unknown, 1,
                    false, 0, 0), "Unknown training kind did not fail closed.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                FirearmTrainingPolicy.Evaluate(FirearmKind.Pistol, 1,
                    false, 5, 0), "Invalid training rank did not fail closed.");
        }

        internal static void FastMusketReloadMatrix()
        {
            var musket = FirearmDefinitions.CreateEarlyMusket();
            var blunderbuss = FirearmDefinitions.CreateEarlyBlunderbuss();
            var rifle = FirearmDefinitions.CreateAdvancedRifle();
            Assertions.Equal(EffectiveReloadAction.Standard,
                ReloadActionEconomy.Evaluate(musket, false, true),
                "Ordinary Rapid Reload Musket changed.");
            Assertions.Equal(EffectiveReloadAction.Move,
                ReloadActionEconomy.Evaluate(musket, true, true),
                "Fast Musket plus Rapid Reload Musket changed.");
            Assertions.Equal(EffectiveReloadAction.Standard,
                ReloadActionEconomy.Evaluate(musket, true, false),
                "Fast Musket did not make Musket use the one-handed profile.");
            Assertions.Equal(EffectiveReloadAction.Standard,
                ReloadActionEconomy.Evaluate(blunderbuss, true, false),
                "Fast Musket did not apply to direct two-handed Blunderbuss reload.");
            Assertions.Equal(EffectiveReloadAction.Move,
                ReloadActionEconomy.Evaluate(blunderbuss, true, true),
                "Fast Musket/Rapid Reload Blunderbuss composition changed.");
            Assertions.Equal(EffectiveReloadAction.Move,
                ReloadActionEconomy.Evaluate(rifle, true, false),
                "Fast Musket incorrectly accelerated an already-Move rifle.");
            Assertions.Equal(EffectiveReloadAction.Free,
                ReloadActionEconomy.Evaluate(rifle, true, true),
                "Rapid Reload did not reduce Fast-Musket-eligible rifle to Free.");
            Assertions.Equal(EffectiveReloadAction.Standard,
                ReloadActionEconomy.Evaluate(FirearmDefinitions.CreateEarlyPistol(),
                    true, false), "Fast Musket affected a one-handed firearm.");
        }

        internal static void EffectiveRangeContextBoundaries()
        {
            var musket = FirearmDefinitions.CreateEarlyMusket();
            Assertions.Equal(50d, EffectiveFirearmRangePolicy.IncrementFeet(
                musket, 10), "Steady Aim did not add exactly 10 feet.");
            double distance = 45d * FirearmArmorClassService.MetersPerFoot;
            var ordinary = FirearmArmorClassService.Select(
                new FirearmArmorClassRequest(true, 1, musket, distance,
                    20, 12, 20, false, false, 0));
            var steady = FirearmArmorClassService.Select(
                new FirearmArmorClassRequest(true, 1, musket, distance,
                    20, 12, 20, false, false, 10));
            Assertions.False(ordinary.UsesTouchArmorClass,
                "Ordinary Musket incorrectly used touch AC past 40 feet.");
            Assertions.True(steady.UsesTouchArmorClass,
                "Steady Aim effective increment did not reach touch AC.");
            DeadeyeDecision ordinaryDeadeye = new DeadeyeService().Evaluate(
                new DeadeyeRequest(true, true, 1, musket, distance, 0));
            DeadeyeDecision steadyDeadeye = new DeadeyeService().Evaluate(
                new DeadeyeRequest(true, true, 1, musket, distance, 10));
            Assertions.Equal(2, ordinaryDeadeye.RangeIncrement,
                "Ordinary Deadeye increment changed.");
            Assertions.Equal(1, steadyDeadeye.RangeIncrement,
                "Deadeye did not consume the effective range first.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                EffectiveFirearmRangePolicy.IncrementFeet(musket, -1),
                "Negative per-attack range context did not fail closed.");
            Assertions.True(SteadyAimPolicy.IsQualifyingShot(true, 1,
                FirearmKind.Musket, false),
                "Direct Musket shot did not qualify for Steady Aim.");
            Assertions.True(SteadyAimPolicy.IsQualifyingShot(true, 1,
                FirearmKind.Blunderbuss, false),
                "Direct Blunderbuss shot did not qualify for Steady Aim.");
            Assertions.True(SteadyAimPolicy.IsQualifyingShot(true, 1,
                FirearmKind.Rifle, false),
                "Direct Rifle shot did not qualify for Steady Aim.");
            Assertions.False(SteadyAimPolicy.IsQualifyingShot(true, 1,
                FirearmKind.Blunderbuss, true),
                "Scatter cone qualified for Steady Aim.");
            Assertions.False(SteadyAimPolicy.IsQualifyingShot(true, 1,
                FirearmKind.Pistol, false),
                "One-handed shot consumed Steady Aim.");
            Assertions.False(SteadyAimPolicy.IsQualifyingShot(false, 0,
                FirearmKind.Musket, false),
                "Non-firearm attack qualified for Steady Aim.");
            Assertions.False(SteadyAimPolicy.IsQualifyingShot(true, 2,
                FirearmKind.Musket, false),
                "Ambiguous firearm markers qualified for Steady Aim.");
            Assertions.False(SteadyAimPolicy.IsQualifyingShot(true, 1,
                FirearmKind.Unknown, false),
                "Unknown firearm kind qualified for Steady Aim.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                SteadyAimPolicy.IsQualifyingShot(true, -1,
                    FirearmKind.Musket, false),
                "Negative marker count did not fail closed.");
        }

        private static SteadyAimShotDecision SteadyShot(bool armed,
            bool dischargedRound, FirearmKind kind, bool requiredGrit,
            bool exactFirearm = true, int markerCount = 1,
            bool scatterDelivery = false)
        {
            return SteadyAimPolicy.ResolveShot(armed, dischargedRound,
                exactFirearm, markerCount, kind, scatterDelivery, requiredGrit);
        }

        internal static void SteadyAimShotResolution()
        {
            foreach (FirearmKind kind in new[] { FirearmKind.Musket,
                FirearmKind.Blunderbuss, FirearmKind.Rifle })
            {
                SteadyAimShotDecision shot = SteadyShot(true, true, kind, true);
                Assertions.True(shot.ConsumesArmedState,
                    kind + " shot did not consume Steady Aim.");
                Assertions.Equal(10, shot.RangeBonusFeet,
                    kind + " shot did not gain exactly 10 feet.");
            }

            // The requirement can fail between arming and firing: the shot
            // still uses the state up and gains nothing.
            SteadyAimShotDecision gritLost = SteadyShot(true, true,
                FirearmKind.Musket, false);
            Assertions.True(gritLost.ConsumesArmedState,
                "A qualifying shot without the grit requirement kept the state.");
            Assertions.Equal(0, gritLost.RangeBonusFeet,
                "A shot without the grit requirement gained range.");

            SteadyAimShotDecision[] retained =
            {
                SteadyShot(true, true, FirearmKind.Pistol, true),
                SteadyShot(true, true, FirearmKind.Musket, true, false, 0),
                SteadyShot(true, true, FirearmKind.Musket, true, true, 2),
                SteadyShot(true, true, FirearmKind.Unknown, true),
                SteadyShot(true, true, FirearmKind.Blunderbuss, true, true, 1,
                    true),
                // A roll that fired no round: a probe, a synthetic roll, a
                // delivery resolved elsewhere or an empty chamber.
                SteadyShot(true, false, FirearmKind.Musket, true)
            };
            for (int index = 0; index < retained.Length; index++)
            {
                Assertions.False(retained[index].ConsumesArmedState,
                    "Nonqualifying roll " + index + " consumed Steady Aim.");
                Assertions.Equal(0, retained[index].RangeBonusFeet,
                    "Nonqualifying roll " + index + " gained range.");
            }

            // The state is spent by the first shot; the next one is unarmed.
            SteadyAimShotDecision following = SteadyShot(false, true,
                FirearmKind.Musket, true);
            Assertions.False(following.ConsumesArmedState,
                "An unarmed shot consumed a state it did not have.");
            Assertions.Equal(0, following.RangeBonusFeet,
                "An unarmed shot gained range.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                new SteadyAimShotDecision(false, 10),
                "A range bonus without consumption was representable.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                SteadyShot(true, true, FirearmKind.Musket, true, true, -1),
                "Negative marker count did not fail closed.");
        }

        internal static void SteadyAimGritRequirement()
        {
            // Steady Aim asks the True Grit service for a no-spend deed that
            // needs positive grit: (current, cost 0, selected, positive gate).
            var service = new TrueGritService();
            TrueGritDecision ordinary = service.Evaluate(
                new TrueGritRequest(1, 0, false, true));
            Assertions.True(ordinary.Available,
                "Steady Aim was unavailable with positive grit.");
            Assertions.Equal(0, ordinary.EffectiveCost,
                "Steady Aim acquired a grit cost.");
            Assertions.False(service.Evaluate(
                new TrueGritRequest(0, 0, false, true)).Available,
                "Steady Aim was available with no grit.");
            TrueGritDecision exempt = service.Evaluate(
                new TrueGritRequest(0, 0, true, true));
            Assertions.True(exempt.Available,
                "The selected True Grit exemption was lost.");
            Assertions.Equal(0, exempt.EffectiveCost,
                "The True Grit exemption acquired a grit cost.");
        }

        internal static void SteadyAimRangeReachesDeadeyeAndArmorClass()
        {
            var musket = FirearmDefinitions.CreateEarlyMusket();
            double distance = 45d * FirearmArmorClassService.MetersPerFoot;
            Func<SteadyAimShotDecision, bool> touch = shot =>
                FirearmArmorClassService.Select(new FirearmArmorClassRequest(
                    true, 1, musket, distance, 20, 12, 20, false, false,
                    shot.RangeBonusFeet)).UsesTouchArmorClass;
            Func<SteadyAimShotDecision, DeadeyeDecision> deadeye = shot =>
                new DeadeyeService().Evaluate(new DeadeyeRequest(true, true, 1,
                    musket, distance, shot.RangeBonusFeet));

            SteadyAimShotDecision steady = SteadyShot(true, true,
                FirearmKind.Musket, true);
            Assertions.True(touch(steady),
                "The Steady Aim shot at 45 feet did not select touch AC.");
            Assertions.Equal(DeadeyeStatus.WithinFirstIncrement,
                deadeye(steady).Status,
                "Deadeye did not receive the Steady Aim range.");

            // Without the bonus the same distance is the second increment.
            foreach (SteadyAimShotDecision none in new[]
            {
                SteadyShot(false, true, FirearmKind.Musket, true),
                SteadyShot(true, true, FirearmKind.Musket, false),
                SteadyShot(true, true, FirearmKind.Pistol, true)
            })
            {
                Assertions.False(touch(none),
                    "A shot without the bonus selected touch AC at 45 feet.");
                Assertions.Equal(2, deadeye(none).RangeIncrement,
                    "Deadeye read a range bonus that was not granted.");
            }

            Assertions.Equal(40, musket.RangeIncrementFeet,
                "Resolving a shot changed the weapon definition.");
        }

        internal static void UpCloseAndDeadlyPolicyContract()
        {
            Assertions.Equal(1, UpCloseAndDeadlyPolicy.DiceAtLevel(1),
                "Level 1 deed dice changed.");
            Assertions.Equal(2, UpCloseAndDeadlyPolicy.DiceAtLevel(5),
                "Level 5 deed dice changed.");
            Assertions.Equal(3, UpCloseAndDeadlyPolicy.DiceAtLevel(10),
                "Level 10 deed dice changed.");
            Assertions.Equal(4, UpCloseAndDeadlyPolicy.DiceAtLevel(15),
                "Level 15 deed dice changed.");
            Assertions.Equal(5, UpCloseAndDeadlyPolicy.DiceAtLevel(20),
                "Level 20 deed dice changed.");
            var hit = UpCloseAndDeadlyPolicy.Evaluate(true, 1,
                FirearmKind.Pistol, false, true, true, false, 10, 1);
            Assertions.True(hit.ConsumeMarker && hit.ApplyDamage,
                "Qualifying hit did not consume and apply.");
            Assertions.Equal(3, hit.Dice, "Qualifying hit dice changed.");
            Assertions.Equal(1f, hit.Modifier, "Hit was not full damage.");
            var miss = UpCloseAndDeadlyPolicy.Evaluate(true, 1,
                FirearmKind.Revolver, false, true, false, false, 20, 1);
            Assertions.True(miss.ConsumeMarker && miss.ApplyDamage,
                "Qualifying miss did not consume and apply.");
            Assertions.Equal(0.5f, miss.Modifier,
                "Miss did not use native half-damage semantics.");
            var immune = UpCloseAndDeadlyPolicy.Evaluate(true, 1,
                FirearmKind.Pistol, false, true, true, true, 5, 1);
            Assertions.True(immune.ConsumeMarker && !immune.ApplyDamage,
                "Precision immunity did not consume without applying.");
            var noGrit = UpCloseAndDeadlyPolicy.Evaluate(true, 1,
                FirearmKind.Pistol, false, true, true, false, 5, 0);
            Assertions.True(noGrit.ConsumeMarker && !noGrit.ApplyDamage,
                "Resolution-time grit loss did not consume without applying.");
            foreach (var rejected in new[] {
                UpCloseAndDeadlyPolicy.Evaluate(true, 1,
                    FirearmKind.Musket, false, true, true, false, 5, 1),
                UpCloseAndDeadlyPolicy.Evaluate(true, 1,
                    FirearmKind.Pistol, true, true, true, false, 5, 1),
                UpCloseAndDeadlyPolicy.Evaluate(false, 0,
                    FirearmKind.Unknown, false, true, true, false, 5, 1) })
                Assertions.False(rejected.ConsumeMarker,
                    "Nonqualifying action consumed the marker.");
            var misfire = UpCloseAndDeadlyPolicy.Evaluate(true, 1,
                FirearmKind.Pistol, false, false, false, false, 5, 1);
            Assertions.False(misfire.ConsumeMarker || misfire.ApplyDamage,
                "Failed discharge consumed or grazed the target.");
            Assertions.Throws<ArgumentOutOfRangeException>(() =>
                UpCloseAndDeadlyPolicy.DiceAtLevel(0),
                "Invalid class level did not fail closed.");
        }

        internal static void TwinShotPolicyContract()
        {
            Assertions.True(TwinShotKnockdownPolicy.IsQualifyingHit(true, true,
                1, FirearmKind.Pistol, true), "Pistol hit did not qualify.");
            Assertions.True(TwinShotKnockdownPolicy.IsQualifyingHit(true, true,
                1, FirearmKind.Revolver, true), "Revolver hit did not qualify.");
            Assertions.False(TwinShotKnockdownPolicy.IsQualifyingHit(true, true,
                1, FirearmKind.Musket, true), "Two-handed hit qualified.");
            Assertions.False(TwinShotKnockdownPolicy.IsQualifyingHit(true, true,
                1, FirearmKind.Pistol, false), "Miss qualified.");
            Assertions.False(TwinShotKnockdownPolicy.IsQualifyingHit(false, true,
                1, FirearmKind.Pistol, true), "Outside-turn hit qualified.");
            Assertions.False(TwinShotKnockdownPolicy.CanExecute(1, false,
                false, false, 1), "First hit enabled delivery.");
            Assertions.True(TwinShotKnockdownPolicy.CanExecute(2, false,
                false, false, 1), "Two hits did not enable delivery.");
            Assertions.False(TwinShotKnockdownPolicy.CanExecute(2, true,
                false, false, 1), "Repeated use remained enabled.");
            Assertions.False(TwinShotKnockdownPolicy.CanExecute(2, false,
                true, false, 1), "Already-prone target remained enabled.");
            Assertions.False(TwinShotKnockdownPolicy.CanExecute(2, false,
                false, true, 1), "Prone-immune target remained enabled.");
            Assertions.False(TwinShotKnockdownPolicy.CanExecute(2, false,
                false, false, 0), "Zero grit enabled ordinary delivery.");
        }
    }
}
