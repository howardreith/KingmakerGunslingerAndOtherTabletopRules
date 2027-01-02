using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Graveslinger;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The Graveslinger's rules: how many bullets, for whom and until when, what the reload takes, and what each later level adds.
    /// Saving, trading, splitting, the surprise round and the damage itself are native behaviour and are observed in the game.
    /// </summary>
    internal static class GraveslingerTests
    {
        private const long Now = 4000000000000L;
        private static readonly long Hour = TimeSpan.FromHours(1).Ticks;

        private static string Source(string file)
        {
            return File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger", "Graveslinger", file));
        }

        /// <summary>GS10-A: 1 at level 1 with a penalty, 10 at level 7 with +3, and never more than there are.</summary>
        internal static void PreparationLimits()
        {
            Assertions.Equal(1, GhostbaneRules.DailyLimit(1, -2), "level 1, Wisdom 7");
            Assertions.Equal(10, GhostbaneRules.DailyLimit(7, 3), "level 7, Wisdom 16");
            Assertions.Equal(10, GhostbaneRules.BatchSize(10, 50), "enough Lead Balls");
            Assertions.Equal(4, GhostbaneRules.BatchSize(10, 4), "only four Lead Balls");
            Assertions.Equal(0, GhostbaneRules.BatchSize(10, 0), "no Lead Balls");
            Assertions.Equal<string>(null, GhostbaneRules.Refusal(true, true, false, true, true, false, 1), "ready");
            foreach (string refusal in new[] { GhostbaneRules.Refusal(false, true, false, true, true, false, 9), GhostbaneRules.Refusal(true, false, false, true, true, false, 9),
                GhostbaneRules.Refusal(true, true, true, true, true, false, 9), GhostbaneRules.Refusal(true, true, false, false, true, false, 9),
                GhostbaneRules.Refusal(true, true, false, true, false, false, 9), GhostbaneRules.Refusal(true, true, false, true, true, true, 9),
                GhostbaneRules.Refusal(true, true, false, true, true, false, 0) })
                Assertions.True(!string.IsNullOrEmpty(refusal), "each condition has a reason");
            Assertions.Equal("Ada can turn 10 of your 12 Lead Balls into Ghostbane Bullets. 2 will remain. This takes 10 minutes and uses Ada’s preparation until the next rest. Prepare them?",
                GhostbaneRules.Question("Ada", 10, 12), "the question names the cost first");
            Assertions.Equal("Ada can turn 1 of your 1 Lead Ball into a Ghostbane Bullet. None will remain. This takes 10 minutes and uses Ada’s preparation until the next rest. Prepare it?",
                GhostbaneRules.Question("Ada", 1, 1), "one bullet");
        }

        /// <summary>GS10-B and C: maker and expiry survive saving exactly, and the last instant is settled.</summary>
        internal static void RecordsAndExpiry()
        {
            GhostbaneRecord record = GhostbaneRecord.Prepared("ada", Now);
            Assertions.Equal(Now + 24 * Hour, record.ExpiryTicks, "24 hours from the end of the preparation");
            Assertions.Equal(record, GhostbaneRecord.TryDecode("ada", record.Encode()), "round trip");
            foreach (long ticks in new[] { 1L, int.MaxValue, 1L + int.MaxValue, uint.MaxValue, 1L + uint.MaxValue, long.MaxValue })
                Assertions.Equal(ticks, GhostbaneRecord.TryDecode("ada", new GhostbaneRecord("ada", ticks).Encode()).ExpiryTicks, "round trip of " + ticks);
            Assertions.True(!record.Equals(GhostbaneRecord.Prepared("bea", Now)) && !record.Equals(GhostbaneRecord.Prepared("ada", Now + 1)), "stacks join only with the same maker and expiry");
            Assertions.Equal<GhostbaneRecord>(null, GhostbaneRecord.TryDecode(null, record.Encode()), "no maker");
            Assertions.Equal<GhostbaneRecord>(null, GhostbaneRecord.TryDecode("ada", new[] { 2, 1, 1 }), "another version");
            Assertions.Equal<GhostbaneRecord>(null, GhostbaneRecord.TryDecode("ada", new[] { 1, 0, 0 }), "no expiry");
            Assertions.Equal<GhostbaneRecord>(null, GhostbaneRecord.TryDecode("ada", new[] { 1, 1 }), "a missing number");

            Assertions.True(GhostbaneRules.IsLive(record, "ada", true, record.ExpiryTicks - 1), "live until the last instant");
            Assertions.True(!GhostbaneRules.IsLive(record, "ada", true, record.ExpiryTicks), "ordinary at 24 hours");
            Assertions.True(!GhostbaneRules.IsLive(record, "bea", true, Now), "another Graveslinger fires an ordinary bullet");
            Assertions.True(!GhostbaneRules.IsLive(record, "ada", false, Now), "without the deed it is an ordinary bullet");
            Assertions.True(!GhostbaneRules.IsLive(null, "ada", true, Now), "no record");
            Assertions.Equal("Ghostbane, prepared by Ada: 23 hours 50 minutes left", GhostbaneRules.Describe(record, "Ada", Now + Hour / 6), "text");
            Assertions.Equal("Ghostbane, prepared by an absent companion: 1 hour left", GhostbaneRules.Describe(record, null, record.ExpiryTicks - Hour), "maker not known");
            Assertions.Equal("less than a minute", GhostbaneRules.TimeLeft(5), "the end");
            Assertions.Equal<string>(null, GhostbaneRules.Describe(record, "Ada", record.ExpiryTicks), "nothing to say about an ordinary bullet");
        }

        /// <summary>GS10-B: one powder and one bullet per load, never a substitute, and an ordinary lead ball in the barrel.</summary>
        internal static void ReloadSupply()
        {
            ReloadAmmunitionProfile profile = ReloadAmmunitionProfileCatalog.GhostbaneBullet;
            Assertions.Equal(FirearmStateTokenCatalog.DiagnosticLeadBall, profile.LoadedAmmunition, "loaded identity");
            Assertions.Equal(SelectedCartridgeSupply.Ghostbane, AlchemicalCartridgeRules.Resolve(false, false, false, true), "selected");
            Assertions.Equal(SelectedCartridgeSupply.Ambiguous, AlchemicalCartridgeRules.Resolve(true, false, false, true), "two supplies");
            Assertions.Equal(profile, AlchemicalCartridgeRules.ProfileFor(SelectedCartridgeSupply.Ghostbane), "profile");
            Assertions.True(AlchemicalCartridgeRules.MustSwitchOff(SelectedCartridgeSupply.Ghostbane, SelectedCartridgeSupply.Flare) &&
                AlchemicalCartridgeRules.MustSwitchOff(SelectedCartridgeSupply.Paper, SelectedCartridgeSupply.Ghostbane), "one supply at a time");

            var stock = new Stock(3, 9, 2);
            Assertions.Equal(2, ReloadAmmunitionInventorySnapshot.Capture(stock).AvailableLoads(profile), "limited by the bullets");
            Assertions.Equal(1, ReloadAmmunitionInventorySnapshot.Capture(new Stock(1, 9, 5)).AvailableLoads(profile), "limited by the powder");
            var store = new Store();
            var mark = new Mark();
            FirearmReloadResult loaded = new FirearmReloadTransactionService().TryReloadRounds(store, stock,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()), profile, 1, mark);
            Assertions.True(loaded.Succeeded && loaded.AfterState.LoadedAmmunition == FirearmStateTokenCatalog.DiagnosticLeadBall && mark.Commits == 1, "loaded and marked once");
            Assertions.Equal("2/9/1", stock.ToString(), "one powder, one bullet, no Lead Ball");
            var refused = new Stock(3, 9, 0);
            Assertions.Equal(FirearmReloadStatus.InsufficientGhostbaneBullet, new FirearmReloadTransactionService().TryReloadRounds(new Store(), refused,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()), profile, 1, mark).Status, "no bullet");
            Assertions.True(refused.ToString() == "3/9/0" && mark.Commits == 1, "a refused reload takes nothing and marks nothing");

            FirearmDefinition musket = FirearmDefinitions.CreateEarlyMusket();
            Assertions.Equal(FirearmReloadPlanStatus.MissingAmmunition, Plan(musket, profile, new Stock(5, 9, 0)).Status, "Lead Balls are no substitute");
            Assertions.Equal(FirearmReloadPlanStatus.Available, Plan(musket, profile, new Stock(5, 0, 1)).Status, "no Lead Ball is needed");
            Assertions.Equal(FirearmReloadPlanStatus.IncompatibleAmmunition,
                Plan(FirearmDefinitions.CreateAdvancedRevolver(), profile, new Stock(5, 9, 9)).Status, "no metal cartridge can be prepared");
        }

        private static FirearmReloadPlan Plan(FirearmDefinition definition, ReloadAmmunitionProfile profile, Stock stock)
        {
            return FirearmReloadPlanner.Evaluate(new object(), new object(), definition, FirearmState.CreateEmpty(), profile,
                ReloadAmmunitionInventorySnapshot.Capture(stock), false, false, 1);
        }

        private sealed class Store : IFirearmReloadStateStore
        {
            private FirearmState _state = FirearmState.CreateEmpty();
            public FirearmState Read() { return _state; }
            public void Replace(FirearmState expectedCurrent, FirearmState replacement) { _state = replacement; }
        }

        private sealed class Mark : IFirearmReloadAttachment
        {
            internal int Commits;
            public string Validate() { return null; }
            public void Commit() { Commits++; }
            public void Rollback() { Commits--; }
        }

        private sealed class Stock : IReloadAmmunitionInventory
        {
            private readonly Dictionary<ReloadInventoryComponent, int> _held;
            internal Stock(int powder, int balls, int ghostbane)
            {
                _held = new Dictionary<ReloadInventoryComponent, int> { { ReloadInventoryComponent.BlackPowderCharge, powder },
                    { ReloadInventoryComponent.LeadBall, balls }, { ReloadInventoryComponent.GhostbaneBullet, ghostbane } };
            }
            public int Count(ReloadInventoryComponent component) { int held; return _held.TryGetValue(component, out held) ? held : 0; }
            public void Add(ReloadInventoryComponent component, int amount) { _held[component] = Count(component) + amount; }
            public void Remove(ReloadInventoryComponent component, int amount) { _held[component] = Count(component) - amount; }
            public override string ToString()
            {
                return Count(ReloadInventoryComponent.BlackPowderCharge) + "/" + Count(ReloadInventoryComponent.LeadBall) + "/" + Count(ReloadInventoryComponent.GhostbaneBullet);
            }
        }

        /// <summary>GS11-D and E: DC 16 at level 7 with +3, the three fractions, bane once, stagger only on a confirmed critical hit.</summary>
        internal static void LaterLevels()
        {
            Assertions.Equal(16, GhostbaneRules.AnchorDc(7, 3), "level 7, Wisdom +3");
            Assertions.Equal(AnchoredShare.Half, GraveslingerPolicy.Share(false, true, false, false, true), "mundane weapon");
            Assertions.Equal(AnchoredShare.Full, GraveslingerPolicy.Share(false, true, true, false, true), "magic weapon");
            Assertions.Equal(AnchoredShare.Full, GraveslingerPolicy.Share(false, true, false, true, false), "spell that deals physical damage");
            Assertions.Equal(AnchoredShare.Full, GraveslingerPolicy.Share(false, false, false, true, false), "spell that deals energy damage");
            Assertions.Equal(AnchoredShare.Half, GraveslingerPolicy.Share(false, false, false, false, true), "extraordinary ability that deals energy damage");
            Assertions.Equal(AnchoredShare.Native, GraveslingerPolicy.Share(true, true, false, false, true), "ghost touch is the game's own");
            Assertions.True(GraveslingerPolicy.Anchors(true, true, true, true, true), "anchor");
            Assertions.True(!GraveslingerPolicy.Anchors(false, true, true, true, true) && !GraveslingerPolicy.Anchors(true, false, true, true, true) &&
                !GraveslingerPolicy.Anchors(true, true, false, true, true) && !GraveslingerPolicy.Anchors(true, true, true, false, true) &&
                !GraveslingerPolicy.Anchors(true, true, true, true, false), "an ordinary bullet, a miss, no feature, another creature or a dead one");
            Assertions.True(GraveslingerPolicy.AddsBane(true, true, true, false, false), "bane");
            Assertions.True(!GraveslingerPolicy.AddsBane(true, true, true, true, false) && !GraveslingerPolicy.AddsBane(true, true, true, false, true) &&
                !GraveslingerPolicy.AddsBane(true, true, false, false, false) && !GraveslingerPolicy.AddsBane(false, true, true, false, false), "bane once, and only against undead");
            Assertions.True(GraveslingerPolicy.Staggers(true, true, true, true, true, true), "stagger");
            Assertions.True(!GraveslingerPolicy.Staggers(true, true, false, true, true, true) && !GraveslingerPolicy.Staggers(true, true, true, true, false, true) &&
                !GraveslingerPolicy.Staggers(false, true, true, true, true, true), "an unconfirmed threat, a living creature, an ordinary bullet");
        }

        /// <summary>GS11-C: grit, a surprise round, and incorporeal undead among the ones who begin it.</summary>
        internal static void Awareness()
        {
            Assertions.True(GraveslingerPolicy.ActsInSurprise(true, 1, true, false, true), "qualifying surprise");
            Assertions.True(!GraveslingerPolicy.ActsInSurprise(true, 0, true, false, true), "no grit");
            Assertions.True(!GraveslingerPolicy.ActsInSurprise(true, 3, true, false, false), "any other ambush");
            Assertions.True(!GraveslingerPolicy.ActsInSurprise(true, 3, false, false, true), "no surprise round");
            Assertions.True(!GraveslingerPolicy.ActsInSurprise(false, 3, true, false, true), "another character");
        }

        /// <summary>GS11-A and the order of the shot: what the archetype swaps, and that the mark is read before the barrel is emptied.</summary>
        internal static void Wiring()
        {
            string archetype = Source("GraveslingerBlueprints.cs");
            foreach (string entry in new[] { "Entry(1, g.Deadeye.Feature, g.DeedTiers[0])", "Entry(GraveslingerPolicy.AwarenessLevel, bonusFeats)",
                "Entry(GraveslingerPolicy.AnchorLevel, g.StartlingShot.Feature, g.DeedTiers[1])", "Entry(GraveslingerPolicy.HunterLevel, g.BleedingWound.Feature, g.DeedTiers[2])",
                "Entry(GraveslingerPolicy.StaggerLevel, g.MenacingShot.Feature, g.DeedTiers[3])", "Entry(1, shot, tiers[0])", "Entry(GraveslingerPolicy.AwarenessLevel, awareness, blindFight)" })
                Assertions.True(archetype.Contains(entry), entry);
            Assertions.Equal("4/7/11/15", GraveslingerPolicy.AwarenessLevel + "/" + GraveslingerPolicy.AnchorLevel + "/" + GraveslingerPolicy.HunterLevel + "/" + GraveslingerPolicy.StaggerLevel, "levels");
            string root = Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger");
            string discharge = File.ReadAllText(Path.Combine(root, "Firing", "FirearmDischargeRuntime.cs"));
            int read = discharge.IndexOf("GhostbaneRuntime.Loaded(exactWeapon", StringComparison.Ordinal), fired = discharge.IndexOf("GhostbaneRuntime.Fired(", StringComparison.Ordinal);
            int spent = discharge.IndexOf("Service.Transition(", read, StringComparison.Ordinal);
            Assertions.True(read > 0 && spent > read && fired > spent, "read, spend, then count the shot");
            string tokens = File.ReadAllText(Path.Combine(root, "Firearms", "KingmakerFirearmStateTokenStore.cs"));
            Assertions.Equal(2, tokens.Split(new[] { "GhostbaneMark.DropFromEmptyBarrels(" }, StringSplitOptions.None).Length - 1, "every change of the loads drops the mark of an empty barrel");
            Assertions.True(Source("GhostbaneMark.cs").Contains("Owner.SetValue(context, null);"), "no character is saved inside an item");
        }
    }
}
