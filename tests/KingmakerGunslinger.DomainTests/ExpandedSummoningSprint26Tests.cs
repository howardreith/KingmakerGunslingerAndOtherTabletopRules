using System;
using System.Linq;
using System.Collections.Generic;
using KingmakerGunslinger.Summoning;

namespace KingmakerGunslinger.DomainTests
{
    internal static class SummoningCurrentSurface
    {
        internal static IReadOnlyList<string> SourceRepresentedKeys { get {
            return ExpandedSummoningCatalog.All.Select(value => value.Key)
                .Concat(SummonNativeExpansionCatalog.All.Select(value => ExpandedSummoningCoveragePolicy.CanonicalKey(value.CreatureKey)))
                .Distinct(StringComparer.Ordinal).ToArray();
        } }
        internal static int SourceUnrepresentedCount { get {
            return ExpandedSummoningIdealRosterCatalog.All.Count(value => !SourceRepresentedKeys.Contains(value.Key));
        } }
        internal const int Sprint29PrivateIdentityCount = 52;
        internal const int Sprint29FoundationIdentityCount = 3 + 8 + Sprint29PrivateIdentityCount;
        internal const int Sprints30And31PrivateIdentityCount = 112;
        internal const int Sprints30And31FoundationIdentityCount = 5 + 23 + Sprints30And31PrivateIdentityCount;
        internal const int Sprint32PrivateIdentityCount = 95;
        internal const int Sprint36CreatureIdentityCount = 2;
        internal const int Sprint36RootIdentityCount = 7;
        internal const int Sprint36PrivateIdentityCount = 31;
        internal const int Sprint36ReservedIdentityCount = 4;
        internal const int Sprint36CatalogIdentityCount =
            Sprint36CreatureIdentityCount + Sprint36RootIdentityCount +
            Sprint36PrivateIdentityCount;
        // Sprint 37 appends one creature, its three Summon Monster roots and
        // nineteen private dependencies. Its twelve deterministic caller
        // adapters are counted by the live adapter surface, not here.
        internal const int Sprint37CreatureIdentityCount = 1;
        internal const int Sprint37RootIdentityCount = 3;
        internal const int Sprint37PrivateIdentityCount = 25;
        internal const int Sprint37CatalogIdentityCount =
            Sprint37CreatureIdentityCount + Sprint37RootIdentityCount +
            Sprint37PrivateIdentityCount;
        // Sprint 38 appends one creature, its single Summon Monster IX
        // root - it is registered at tier 9, so parent 9 is the only
        // parent that admits it - and twenty-six private dependencies.
        internal const int Sprint38CreatureIdentityCount = 1;
        internal const int Sprint38RootIdentityCount = 1;
        internal const int Sprint38PrivateIdentityCount = 26;
        internal const int Sprint38CatalogIdentityCount =
            Sprint38CreatureIdentityCount + Sprint38RootIdentityCount +
            Sprint38PrivateIdentityCount;
        // Sprint 39 appends one creature, its single Summon Monster IX root -
        // registered at tier 9, so parent 9 is the only parent that admits
        // it - and twenty-five private dependencies. Constant true seeing and
        // the Airborne navigation fact add none: both are native facts
        // carried directly on the unit. The constant unholy aura does add
        // one, because it is a project-owned clone rather than the native
        // buff itself.
        internal const int Sprint39CreatureIdentityCount = 1;
        internal const int Sprint39RootIdentityCount = 1;
        internal const int Sprint39PrivateIdentityCount = 25;
        internal const int Sprint39CatalogIdentityCount =
            Sprint39CreatureIdentityCount + Sprint39RootIdentityCount +
            Sprint39PrivateIdentityCount;
        internal const int Sprint40PrivateIdentityCount = 27;
        internal const int Sprint40CatalogIdentityCount = 1 + 1 + Sprint40PrivateIdentityCount;
        // Repair R3 UI-03: the KMG Ghaele light ray, its AI action and brain.
        internal const int RepairR3PrivateIdentityCount = 3;
        // Repair R4: four native-backed mephits' owned breath, AI action and brain.
        internal const int RepairR4PrivateIdentityCount = 12;
        // Repair R5: Mastodon trample and the Pixie's spell-likes and AI actions.
        internal const int RepairR5PrivateIdentityCount = 11;
        // S5 T6 / RISK-06: the Mastodon's owned Trample AI action and brain.
        internal const int Risk06PrivateIdentityCount = 2;
        internal const int AppendedCatalogIdentityCount =
            Sprint26MagicalBeastRules.AppendedCatalogIdentityCount +
            ExpandedSummoningSprint27Tests.AppendedCatalogIdentityCount +
            GiantHumanoidRulesPolicy.AppendedCatalogIdentityCount +
            Sprint29FoundationIdentityCount +
            Sprints30And31FoundationIdentityCount + 2 + 10 +
            Sprint32PrivateIdentityCount + 2 + 10 + 22 +
            InfernalRules35.AppendedCatalogIdentityCount +
            Sprint36CatalogIdentityCount + Sprint37CatalogIdentityCount +
            Sprint38CatalogIdentityCount + Sprint39CatalogIdentityCount + Sprint40CatalogIdentityCount +
            RepairR3PrivateIdentityCount + RepairR4PrivateIdentityCount + RepairR5PrivateIdentityCount +
            Risk06PrivateIdentityCount;
        internal const int SpiderSummonerLedgerIdentityCount = 39;
        // Turn Undead feat: feat, flight buff, a direct action plus a menu child
        // for each of four positive-channel sources, and the Call of the Wild
        // paladin extra-channel child (all active).
        internal const int TurnUndeadLedgerIdentityCount = 11;
        // Dual-pistols mission (docs/missions/DUAL-PISTOLS-MISSION.md): the general Quick Draw fallback and the eight
        // grit-feat identities (Amateur Gunslinger and its exchange, retired 2026-12-09 but still registered so saves
        // deserialize; Extra Grit; Gun Twirling with its feint and effect).
        internal const int DualPistolsLedgerIdentityCount = 11;
        // Gun Chemist mission (docs/missions/GUN-CHEMIST-MISSION.md), effort 1: archetype, Alchemical Ordnance feature and
        // resource, Infuse Next Reload toggle and marker, item-owned infusion enchantment, live-discharge round marker,
        // and the pool's one-time initial-restore marker; effort 2: four cartridge state tokens, the Flare and Dragon's
        // Breath items, their two recipes, and their two future-reload selectors with markers.
        internal const int GunChemistLedgerIdentityCount = 8 + 12 + 2 + 8 + 22 + 3 + 1; // +1 Craft Ammunition menu (PR #290). E3: Savant, cone; E4: Gunsmith, Clear Misfire, Repeat Fire x2, Chemical Stability, Exploding Bullet x3; E5: 9 conversion discoveries, 12 toggles, armed marker; E6: Fast Ordnance, Infuse Full Attack and its marker
        // Black Tentacles mission (planning/BLACK-TENTACLES-MISSION.md): spell, area, held state, terrain and Break Free.
        internal const int BlackTentaclesLedgerIdentityCount = 10;
        // Heirloom Weapon: Katana and Elven Branched Spear, five identities each.
        internal const int HeirloomWeaponLedgerIdentityCount = 10;
        // The conditional Toxicant / Gun Chemist combination row.
        internal const int GunChemistStackingLedgerIdentityCount = 1;

        // The Fighter's Weapon Training (Firearms).
        internal const int FighterFirearmsLedgerIdentityCount = 1;
        // The Gunslinger's starting firearm: the selection and its three choices.
        internal const int StartingFirearmChoiceLedgerIdentityCount = 4;
        // Double-barreled firearms: 48 saved states, the second barrel's infusion, the barrel switch, five identities for each of
        // the two firearms, the make-up Gun Training choice with its two entries, Fire Both Barrels, and ordinary and
        // Reliable +1 to +5 of each.
        internal const int DoubleBarreledFirearmLedgerIdentityCount = 84;
        // Deadeye priced at the shot: the unpaid armed state and the action that ends it.
        internal const int DeadeyeIntentLedgerIdentityCount = 2;
        // Signature Deed: the feat, its fourteen deed choices and the used-this-round state.
        internal const int SignatureDeedLedgerIdentityCount = 16;
        // Snap Shot: the feat.
        internal const int SnapShotLedgerIdentityCount = 1;
        // Sword and Pistol: the feat.
        internal const int SwordAndPistolLedgerIdentityCount = 1;
        // Graveslinger: the archetype, its bullets, abilities, features and hidden marks.
        internal const int GraveslingerLedgerIdentityCount = 19;
        // The double-barreled firearms in the favored class misfire bonus and in Martial Performance.
        internal const int DoubleBarreledChoicesLedgerIdentityCount = 6;
        internal const int AppendedLedgerIdentityCount =
            AppendedCatalogIdentityCount +
            Sprint36ReservedIdentityCount + SpiderSummonerLedgerIdentityCount +
            TurnUndeadLedgerIdentityCount + DualPistolsLedgerIdentityCount + GunChemistLedgerIdentityCount +
            BlackTentaclesLedgerIdentityCount + HeirloomWeaponLedgerIdentityCount +
            GunChemistStackingLedgerIdentityCount + FighterFirearmsLedgerIdentityCount +
            StartingFirearmChoiceLedgerIdentityCount + DoubleBarreledFirearmLedgerIdentityCount +
            DeadeyeIntentLedgerIdentityCount + SignatureDeedLedgerIdentityCount + SnapShotLedgerIdentityCount + SwordAndPistolLedgerIdentityCount + GraveslingerLedgerIdentityCount + DoubleBarreledChoicesLedgerIdentityCount;
        internal static int RegisteredCreatureCount => ExpandedSummoningCatalog.All.Count;
        internal static int RegisteredMonsterCreatureCount => ExpandedSummoningCatalog.All.Count(value => value.MonsterTier.HasValue);
        internal static int RegisteredNatureAllyCreatureCount => ExpandedSummoningCatalog.All.Count(value => value.NaturesAllyTier.HasValue);
        internal static int RegisteredMonsterPlacements => ExpandedSummoningCatalog.GenerateVariants(SummonFamily.Monster).Count;
        internal static int RegisteredNatureAllyPlacements => ExpandedSummoningCatalog.GenerateVariants(SummonFamily.NaturesAlly).Count;
        internal static int RegisteredLogicalPlacements => RegisteredMonsterPlacements + RegisteredNatureAllyPlacements;
        internal const int RegisteredTemplatedPlacements = 319;
        internal static int PublicSuppressedLogicalPlacements => RegisteredLogicalPlacements - FinalPublishedLogicalPlacements;
        internal static int FinalPublishedLogicalPlacements => PublishedMonsterPlacements + PublishedNatureAllyPlacements;
        internal static int PublicVisibleChoices => FinalPublishedLogicalPlacements + 29;
        internal static int PublishedMonsterPlacements => ExpandedSummoningCatalog.GenerateVariants(SummonFamily.Monster).Count(SummonVisibilityCatalog.IsPublished);
        internal static int PublishedNatureAllyPlacements => ExpandedSummoningCatalog.GenerateVariants(SummonFamily.NaturesAlly).Count(SummonVisibilityCatalog.IsPublished);
        // Seven split-native, four preserved-native, plus Remove Stirge,
        // Trumpet Blast and the approved private Lullaby spell/effect concept.
        internal const int IconConceptCount = ExpandedSummoningIdentityCatalog.UnitCount + 7 + 4 + 3;
        // Sprint 37 registers the Vrock and withholds all three of its
        // roots until its native qualification completes. Nothing
        // previously published becomes suppressed.
        // Empty after Sprint 37 publication. This pin names withheld
        // creatures so that an unexpected arrival and a forgotten departure
        // both fail, and every dependent count elsewhere is derived from it
        // rather than written down - so publishing a qualified creature is
        // removing its name here, and nothing else.
        // Empty again after Sprint 38 publication: the Glabrezu's five
        // guarded mechanics phases are green on live units, so removing its
        // name here is the whole of publishing it.
        // Empty again after Sprint 39 publication: the Nalfeshnee's complete
        // candidate is green on live units in both combat modes, so removing
        // its name here is the whole of publishing it - every dependent count
        // in this file derives rather than being pinned a second time.
        // Empty again after Sprint 40 publication: the Ice Devil contributes
        // exactly one qualified untemplated SM IX route.
        // Repair R1 CUT-01: the owner withdrew the Stirge from this release
        // (manual playtest, 2026-11-07). It is a deliberate release cut, not
        // a qualification hold: its identities stay registered and its nine
        // SNA I-IX placements leave the public surface. This name comes from
        // the withdrawal policy so the two cannot drift apart.
        internal static readonly string[] WithheldKeys = { SummonPlaytestWithdrawalPolicy.StirgeKey };
        internal static bool IsWithheld(string key) { return Array.IndexOf(WithheldKeys, key) >= 0; }
    }

    internal static class ExpandedSummoningSprint26Tests
    {
        internal static void ReachCorrectionPreservesOtherOwnersAndBonuses()
        {
            string gore = "6fa1a7d22d31434b85708d7ba7735649", bite = "f7801f4601554a478920e839ec40d9a4";
            Assertions.Equal(5, 2 + Sprint26MagicalBeastRules.ReachAdjustment(Sprint26MagicalBeastRules.GorgonUnitGuid, gore), "Measured adult Gorgon reach.");
            Assertions.Equal(10, 5 + Sprint26MagicalBeastRules.ReachAdjustment(Sprint26MagicalBeastRules.BuletteUnitGuid, bite), "Measured adult Bulette reach.");
            Assertions.Equal(10, 7 + Sprint26MagicalBeastRules.ReachAdjustment(Sprint26MagicalBeastRules.GorgonUnitGuid, gore), "An added live five-foot native bonus survives.");
            Assertions.Equal(0, Sprint26MagicalBeastRules.ReachAdjustment(Sprint26MagicalBeastRules.GorgonUnitGuid, bite), "Other weapons do not inherit the owner's correction.");
            Assertions.Equal(0, Sprint26MagicalBeastRules.ReachAdjustment("native-horse", gore), "A released donor does not inherit the weapon's correction.");
        }

        internal static void TemporaryStoneDoesNotAcquireNativeDeathDamage()
        {
            Assertions.True(Sprint26MagicalBeastRules.SuppressesNativePetrificationDeath(true, 1, true, false), "Only initialized temporary Gorgon stone suppresses the native petrification-only death predicate.");
            Assertions.False(Sprint26MagicalBeastRules.SuppressesNativePetrificationDeath(true, 2, true, false), "Another petrification source retains native lethal semantics.");
            Assertions.False(Sprint26MagicalBeastRules.SuppressesNativePetrificationDeath(true, 1, true, true), "Permanent stone retains native death/cure semantics.");
            Assertions.False(Sprint26MagicalBeastRules.SuppressesNativePetrificationDeath(true, 1, false, false), "Unowned or uninitialized stone is not a temporary Gorgon stage.");
            Assertions.False(Sprint26MagicalBeastRules.SuppressesNativePetrificationDeath(false, 1, true, false), "No condition is created by the life guard.");
            Assertions.False(Sprint26MagicalBeastRules.SuppressesNativePetrificationDeath(true, 0, true, false), "A missing condition counter cannot suppress native life processing.");
        }

        internal static void OwnCarrierDoesNotMirrorIntoPermanentNativeStone()
        {
            string own = Sprint26MagicalBeastRules.PetrificationGuid;
            Assertions.True(Sprint26MagicalBeastRules.SuppliesOwnPetrifiedStatus(own, true, 1, false), "The exact sole condition carrier supplies its cloned native stone status directly.");
            Assertions.False(Sprint26MagicalBeastRules.SuppliesOwnPetrifiedStatus(Sprint26MagicalBeastRules.PetrifiedDonor, true, 1, false), "Native petrification keeps the original status factory.");
            Assertions.False(Sprint26MagicalBeastRules.SuppliesOwnPetrifiedStatus(own, false, 1, false), "Another victim's carrier cannot alter this state.");
            Assertions.False(Sprint26MagicalBeastRules.SuppliesOwnPetrifiedStatus(own, true, 2, false), "Overlapping conditions retain native status processing.");
            Assertions.False(Sprint26MagicalBeastRules.SuppliesOwnPetrifiedStatus(own, true, 0, false), "Condition removal still reaches native deactivation.");
            Assertions.False(Sprint26MagicalBeastRules.SuppliesOwnPetrifiedStatus(own, true, 1, true), "Native immunity still deactivates status presentation.");
        }

        internal static void AutomaticRecoveryPreservesOnlyOwnedInitializedStone()
        {
            string own=Sprint26MagicalBeastRules.PetrificationGuid;
            Assertions.True(Sprint26MagicalBeastRules.KeepsStoneFromAutomaticRecovery(own,true,true,true),"Both initialized stages survive native automatic out-of-combat recovery.");
            Assertions.False(Sprint26MagicalBeastRules.KeepsStoneFromAutomaticRecovery(Sprint26MagicalBeastRules.PetrifiedDonor,true,true,true),"An unrelated native carrier keeps native automatic behavior.");
            Assertions.False(Sprint26MagicalBeastRules.KeepsStoneFromAutomaticRecovery(own,false,true,true),"Another owner's carrier grants no exception.");
            Assertions.False(Sprint26MagicalBeastRules.KeepsStoneFromAutomaticRecovery(own,true,false,true),"Actual condition removal or immunity permits native recovery.");
            Assertions.False(Sprint26MagicalBeastRules.KeepsStoneFromAutomaticRecovery(own,true,true,false),"Uninitialized state is never proof of an owned effect.");
            Assertions.False(Sprint26MagicalBeastRules.KeepsStoneFromAutomaticRecovery(null,false,true,true),"A removed cure carrier cannot block recovery.");
        }

        internal static void BreathStagesRequireAnotherActivation()
        {
            Assertions.False(Sprint26MagicalBeastRules.CanEscalate(false, false, null, null, "second"), "An unrelated stone effect is not a first Gorgon exposure.");
            Assertions.False(Sprint26MagicalBeastRules.CanEscalate(true, false, "first", "first", "first"), "Duplicate callbacks cannot escalate one breath.");
            Assertions.True(Sprint26MagicalBeastRules.CanEscalate(true, false, "first", "first", "second"), "A distinct exposure escalates the active Gorgon effect, including another caster.");
            Assertions.False(Sprint26MagicalBeastRules.CanEscalate(true, true, "first", "second", "third"), "Permanent state grants no new transition or natural recovery.");
            Assertions.False(Sprint26MagicalBeastRules.CanEscalate(true, false, "first", "second", "second"), "The later activation is itself deduplicated.");
        }

        internal static void BreathMathRemainsLive()
        {
            Assertions.True(Sprint26MagicalBeastRules.UsesMouthOrigin(Sprint26MagicalBeastRules.GorgonUnitGuid,Sprint26MagicalBeastRules.BreathProjectileGuid), "Only the exact own projectile receives its native jaw position.");
            Assertions.False(Sprint26MagicalBeastRules.UsesMouthOrigin(Sprint26MagicalBeastRules.BuletteUnitGuid,Sprint26MagicalBeastRules.BreathProjectileGuid), "Other owners retain native projectile origins.");
            Assertions.False(Sprint26MagicalBeastRules.UsesMouthOrigin(Sprint26MagicalBeastRules.GorgonUnitGuid,"f6544caac8fe528489327cd86a84b025"), "The shared native cone and all its other consumers retain their original origin.");
            Assertions.False(Sprint26MagicalBeastRules.UsesMouthOrigin(null,null), "Missing identity grants no visual override.");
            Assertions.Equal(21, Sprint26MagicalBeastRules.BreathDc(8, 7), "Adult baseline.");
            Assertions.Equal(24, Sprint26MagicalBeastRules.BreathDc(10, 9), "Live HD and Constitution both contribute.");
            Assertions.Equal(11, Sprint26MagicalBeastRules.BreathDc(8, -3), "A Constitution penalty is retained.");
            Assertions.Equal(2, Sprint26MagicalBeastRules.CooldownRounds(1), "Actual d4 low endpoint plus one.");
            Assertions.Equal(5, Sprint26MagicalBeastRules.CooldownRounds(4), "Actual d4 high endpoint plus one.");
            bool refused = false;
            try { Sprint26MagicalBeastRules.CooldownRounds(5); } catch (ArgumentOutOfRangeException) { refused = true; }
            Assertions.True(refused, "An invented out-of-die cooldown cannot be accepted.");
        }

        internal static void ChargeRequiresActualRunupBeyondCurrentReach()
        {
            float minimum = Sprint26MagicalBeastRules.ChargeMinimumMeters;
            Assertions.True(Sprint26MagicalBeastRules.ChargeTravelIsLegal(minimum), "Exactly ten feet is legal actual charge travel.");
            Assertions.False(Sprint26MagicalBeastRules.ChargeTravelIsLegal(minimum - .001f), "A successful jump roll cannot excuse insufficient charge movement.");
            Assertions.False(Sprint26MagicalBeastRules.ChargeTravelIsLegal(2.40459514f), "The retained failed native prototype must be refused.");
            Assertions.True(Sprint26MagicalBeastRules.ChargeHasRunup(12f, 5.548f), "A normal long native lane leaves enough movement outside attack approach.");
            Assertions.False(Sprint26MagicalBeastRules.ChargeHasRunup(7.53f, 5.548f), "Large reach and collision radii cannot consume the required run-up.");
            Assertions.False(Sprint26MagicalBeastRules.ChargeHasRunup(12f, 10f), "A live reach increase changes the available run-up.");
            Assertions.False(Sprint26MagicalBeastRules.ChargeTravelIsLegal(float.NaN), "Unknown travel is never legal.");
            Assertions.False(Sprint26MagicalBeastRules.ChargeTravelIsLegal(float.PositiveInfinity), "Nonfinite movement is never proof.");
            Assertions.False(Sprint26MagicalBeastRules.ChargeHasRunup(12f, -1f), "An invalid approach radius cannot grant distance.");
        }

        internal static void PersistenceOwnsOnlyTheTwoAssignedCreatures()
        {
            string scope = KingmakerGunslinger.RuntimeTesting.ExpandedSummoningRosterPersistencePolicy.MagicalBeastsScope;
            foreach (string key in new[] { "gorgon", "bulette" }) {
                var variant = KingmakerGunslinger.RuntimeTesting.ExpandedSummoningRosterPersistencePolicy.SelectCreatureVariant(scope, key);
                Assertions.Equal(key, variant.Creature.Key, "Exact named scope can prepare the registered withheld identity.");
                Assertions.Equal(SummonMultiplicity.One, variant.Multiplicity, "The fixture creates one of each source.");
            }
            Assertions.True(KingmakerGunslinger.RuntimeTesting.ExpandedSummoningRosterPersistencePolicy.ExactSelectedKeys(scope, new[] {"bulette","gorgon"}), "Cold-load order does not change exact membership.");
            Assertions.False(KingmakerGunslinger.RuntimeTesting.ExpandedSummoningRosterPersistencePolicy.ExactSelectedKeys(scope, new[] {"gorgon","gorgon"}), "Duplicate source cannot replace the other creature.");
            Assertions.False(KingmakerGunslinger.RuntimeTesting.ExpandedSummoningRosterPersistencePolicy.ExactSelectedKeys(scope, new[] {"gorgon","bulette","wolf"}), "No unrelated actor may enter the selected roster.");
            bool refused=false;
            try { KingmakerGunslinger.RuntimeTesting.ExpandedSummoningRosterPersistencePolicy.SelectCreatureVariant(scope,"griffon"); } catch(InvalidOperationException) {refused=true;}
            Assertions.True(refused,"Sprint27 is outside this scope.");
            foreach(string scenario in new[] {"working-save-expanded-summoning-prepare","working-save-expanded-summoning-verify-cleanup","working-save-expanded-summoning-verify-absent"})
                Assertions.True(KingmakerGunslinger.RuntimeTesting.ExpandedSummoningRosterPersistencePolicy.ObserveLoad(scenario,scope),"All three existing guarded stages recognize the same named scope.");
        }

        internal static void LeapBonusAndSavageBiteAreConditionalAndSigned()
        {
            foreach (int[] row in new[] { new[] { 40, 8 }, new[] { 30, 4 }, new[] { 20, 0 }, new[] { 10, -4 } })
                Assertions.Equal(row[1], Sprint26MagicalBeastRules.JumpOnlyBonus(row[0]), "Only the actual jump check receives the racial/speed terms.");
            foreach (int[] row in new[] { new[] { 6, 9 }, new[] { 7, 10 }, new[] { 0, 0 }, new[] { -1, -2 }, new[] { -3, -5 } })
                Assertions.Equal(row[1], Sprint26MagicalBeastRules.SavageBiteStrength(row[0]), "Savage Bite uses its explicit signed multiplier and rounds down.");
            Assertions.Equal(3, Sprint26MagicalBeastRules.LonePrimaryExcess(7), "Gorgon's ordinary gore removes only the lone-natural excess.");
            Assertions.Equal(0, Sprint26MagicalBeastRules.LonePrimaryExcess(-3), "A primary gore penalty was never multiplied by the native lone-attack rule.");
        }
    }
}
