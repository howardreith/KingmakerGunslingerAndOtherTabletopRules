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

        // Reload Firearm advice describes the next purchase, not the toggles.
        internal static void ReloadPreviewForecastsThePurchase()
        {
            var B = InfusionMode.NextReload;
            var F = InfusionMode.FullAttack;
            // allowanceSpent, fast, mode, uses, purchased -> next reload buys
            var rows = new[]
            {
                new { Spent = false, Fast = false, Mode = B, Uses = 3, Bought = true, Buys = false, Why = "Basic already paid this round" },
                new { Spent = true, Fast = false, Mode = B, Uses = 3, Bought = true, Buys = false, Why = "Basic paid and fired" },
                new { Spent = false, Fast = false, Mode = B, Uses = 3, Bought = false, Buys = true, Why = "Basic available" },
                new { Spent = true, Fast = false, Mode = B, Uses = 3, Bought = false, Buys = true, Why = "carried round from an earlier purchase fired" },
                new { Spent = true, Fast = true, Mode = F, Uses = 3, Bought = true, Buys = true, Why = "Full pays even while unable to fire" },
                new { Spent = false, Fast = false, Mode = F, Uses = 3, Bought = false, Buys = false, Why = "Full without Fast Ordnance" },
                new { Spent = false, Fast = true, Mode = B, Uses = 0, Bought = false, Buys = false, Why = "no uses left" },
                new { Spent = false, Fast = true, Mode = InfusionMode.None, Uses = 3, Bought = false, Buys = false, Why = "toggles off" },
            };
            foreach (var row in rows)
            {
                var budget = new KingmakerGunslinger.Firing.OrdnanceBudget(false, false, row.Spent, row.Fast, false,
                    row.Mode, row.Uses, row.Bought);
                Assertions.Equal(row.Buys, KingmakerGunslinger.Firing.OrdnanceBudget.NextReloadBuys(budget), row.Why);
                Assertions.Equal(row.Uses, budget.Uses, "forecast spends nothing: " + row.Why);
                Assertions.Equal(row.Bought, budget.Purchased, "forecast opens no window: " + row.Why);
                Assertions.Equal(row.Buys, KingmakerGunslinger.Firing.OrdnanceBudget.NextReloadBuys(budget),
                    "repeated reading is stable: " + row.Why);
            }
        }

        // One actor, one budget, switching weapons: only a gun that can load
        // Dragon's Breath shows a cost or a promise for that reload.
        internal static void ReloadPreviewNeedsALegalReload()
        {
            var dragon = KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog.DragonsBreathCartridge;
            var stock = new KingmakerGunslinger.Ammunition.ReloadAmmunitionInventorySnapshot(10, 10, 0, 0, 2);
            System.Func<string, string> same = value => value;
            var fresh = new KingmakerGunslinger.Firing.OrdnanceBudget(false, false, false, true, false,
                InfusionMode.NextReload, 5, false);
            var paid = new KingmakerGunslinger.Firing.OrdnanceBudget(false, false, false, true, false,
                InfusionMode.NextReload, 5, true);
            var barred = new KingmakerGunslinger.Firing.OrdnanceBudget(false, false, true, true, false,
                InfusionMode.FullAttack, 5, true);
            foreach (var gun in new[]
            {
                new { Name = "pistol", Definition = KingmakerGunslinger.Firearms.FirearmDefinitions.CreateEarlyPistol(), Legal = false },
                new { Name = "musket", Definition = KingmakerGunslinger.Firearms.FirearmDefinitions.CreateEarlyMusket(), Legal = false },
                new { Name = "blunderbuss", Definition = KingmakerGunslinger.Firearms.FirearmDefinitions.CreateEarlyBlunderbuss(), Legal = true },
            })
            {
                var plan = KingmakerGunslinger.Reloading.FirearmReloadPlanner.Evaluate(new object(), new object(),
                    gun.Definition, KingmakerGunslinger.Firearms.FirearmState.CreateEmpty(), dragon, stock, false, false, 1);
                Assertions.Equal(gun.Legal, plan.IsAvailable, gun.Name + " can load Dragon's Breath");
                Assertions.True(plan.Action != KingmakerGunslinger.Reloading.EffectiveReloadAction.Unknown,
                    gun.Name + " keeps a nominal action even when rejected");
                foreach (bool lightning in new[] { false, true })
                {
                    string cost = KingmakerGunslinger.Firing.AttackPreviewText.NextReloadCost(plan.IsAvailable,
                        plan.Action, lightning, same);
                    Assertions.Equal(!gun.Legal, cost == "Unavailable", gun.Name + " cost " + cost);
                    Assertions.Equal(gun.Legal && lightning && plan.Action != KingmakerGunslinger.Reloading.EffectiveReloadAction.Free,
                        cost.StartsWith("Free once", System.StringComparison.Ordinal), gun.Name + " free use " + cost);
                }
                foreach (var state in new[]
                {
                    new { Why = "fresh Basic", Budget = fresh, Buys = true },
                    new { Why = "Basic already paid", Budget = paid, Buys = false },
                    new { Why = "Full while firing is barred", Budget = barred, Buys = true },
                })
                {
                    int uses = state.Budget.Uses;
                    bool first = KingmakerGunslinger.Firing.OrdnanceBudget.NextReloadBuys(state.Budget);
                    bool second = KingmakerGunslinger.Firing.OrdnanceBudget.NextReloadBuys(state.Budget);
                    Assertions.True(first == state.Buys && second == state.Buys && state.Budget.Uses == uses,
                        state.Why + ": reading twice forecasts the same purchase and spends nothing");
                    Assertions.Equal(gun.Legal && state.Buys, KingmakerGunslinger.Firing.AttackPreviewText.PromisesReloadAdvice(
                        plan.IsAvailable, true, true, first), gun.Name + ", " + state.Why);
                }
            }
        }

        // The autoPaid fixture: main, off, main with one use and Basic only. The label
        // reader cannot tell which purchase state the fixture made, so plan both here.
        internal static void AutoPaidFixtureStatesPlanAsLabelled()
        {
            var order = new[] { KingmakerGunslinger.Firing.PlannedAttackHand.Primary,
                KingmakerGunslinger.Firing.PlannedAttackHand.Secondary, KingmakerGunslinger.Firing.PlannedAttackHand.Primary };
            System.Func<int, bool, KingmakerGunslinger.Firing.HandResources> hand = (rounds, free) =>
                new KingmakerGunslinger.Firing.HandResources(rounds, true, free, false);
            foreach (var row in new[]
            {
                // Infused main, empty off: this round's Basic purchase already made (the reversed fixture).
                new { Why = "reversed, Basic paid", MainLoaded = 1, OffLoaded = 0, MainPaid = true, OffPaid = false, Bought = true,
                    Paper = 1, MainFree = true, Shots = 2, Limit = KingmakerGunslinger.Firing.AttackLimit.Supply,
                    Text = "No ammunition left.", Uses = 0, Spent = 1 },
                // The same pistols with the window reopened: the off reload buys a shot it cannot fire.
                new { Why = "reversed, Basic available", MainLoaded = 1, OffLoaded = 0, MainPaid = true, OffPaid = false, Bought = false,
                    Paper = 1, MainFree = true, Shots = 1, Limit = KingmakerGunslinger.Firing.AttackLimit.Paid,
                    Text = "One infused shot per round.", Uses = 0, Spent = 0 },
                // Empty main, infused off, one spare: the main reload buys and fires; the off round must wait.
                new { Why = "forward, one spare", MainLoaded = 0, OffLoaded = 1, MainPaid = false, OffPaid = true, Bought = false,
                    Paper = 1, MainFree = true, Shots = 1, Limit = KingmakerGunslinger.Firing.AttackLimit.Paid,
                    Text = "One infused shot per round.", Uses = 1, Spent = 1 },
                // No paper: the main pistol cannot reload, so its own reason is shown and the off round fires.
                new { Why = "forward, no paper", MainLoaded = 0, OffLoaded = 1, MainPaid = false, OffPaid = true, Bought = false,
                    Paper = 0, MainFree = false, Shots = 1, Limit = KingmakerGunslinger.Firing.AttackLimit.Reload,
                    Text = "No paper cartridges.", Uses = 0, Spent = 0 },
            })
            {
                var budget = new KingmakerGunslinger.Firing.OrdnanceBudget(row.MainPaid, row.OffPaid, false, false, false,
                    InfusionMode.NextReload, 1, row.Bought);
                var plan = KingmakerGunslinger.Firing.DualFirearmAttackPlanPolicy.PlanFullAttack(order,
                    hand(row.MainLoaded, row.MainFree), hand(row.OffLoaded, true), row.Paper, false, budget);
                Assertions.Equal(row.Shots, plan.AvailableCount, row.Why + ": shots");
                Assertions.Equal(row.Limit, plan.Limit, row.Why + ": first limit");
                Assertions.Equal(row.Text, KingmakerGunslinger.Firing.AttackPreviewText.Limit(plan, false, false, false,
                    "No paper cartridges."), row.Why + ": reason");
                Assertions.Equal(row.Uses, plan.NewUses, row.Why + ": projected uses");
                Assertions.Equal(row.Spent, plan.SuppliesSpent, row.Why + ": projected paper");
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
        internal static void ReloadCastingTimeIsTheLivePrice()
        {
            string text = System.IO.File.ReadAllText(System.IO.Path.Combine("src", "KingmakerGunslinger", "Reloading", "ReloadCastingTimeText.cs"));
            Assertions.True(text.Contains("!ReferenceEquals(ability.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility)) return null;"),
                "only Reload Firearm gets another line");
            Assertions.True(text.Contains("ReloadAbilityPresentation.TryAction(ability, out action)") && text.Contains("FirearmAttackPreview.T(\"Unavailable\")"),
                "the line is the price the command would have, or none");
            Assertions.True(text.Contains("For(_described) ?? __1"), "without a character the game's own line stays");
            Assertions.False(text.Contains("ActionType") || text.Contains("__result"), "no price or action is changed by the text");
        }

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
