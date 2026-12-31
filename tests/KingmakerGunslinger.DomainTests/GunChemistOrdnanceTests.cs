using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.DomainTests
{
    internal static class GunChemistOrdnanceTests
    {
        // ---- Formulas (mission sections 4, 5 and acceptance GC07, GC10) ----

        internal static void OrderCommit()
        {
            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
            foreach (bool reverse in new[] { false, true })
            foreach (bool spent in new[] { true, false })
            {
                var left = new PistolInstance("same");
                var right = new PistolInstance("same");
                var item = reverse ? right : left;
                var other = reverse ? left : right;
                var carrier = new MemoryCarrier();
                var record = OrdnanceInfusionRecord.Create("chemist", 8, 4, 0, 0, 1000);
                carrier.Attach(other, record, null);
                var uses = new MemoryUses(1);
                var stock = new Inventory(0, 0, 1, 1, 0);
                var store = new StateStore(FirearmState.CreateEmpty());
                object command = new object(), target = new object(), slot = new object();
                var step = new AttackReloadStep(command, item, target, slot, 0);
                Assertions.Equal(ReloadOccasion.Opening, step.Occasion, "initial direct command without an ability");
                Assertions.Equal(ReloadOccasion.Inline, AttackReloadStep.Purpose(1), "next step");
                Assertions.False(step.Matches(command, other, target, slot, 0, true, true, true), "identical replacement");
                Assertions.False(step.Matches(new object(), item, target, slot, 0, true, true, true), "new order");
                Assertions.False(step.Matches(command, item, new object(), slot, 0, true, true, true), "new target");
                Assertions.False(step.Matches(command, item, target, slot, 0, true, false, true), "lost target");
                Assertions.False(step.Matches(command, item, target, slot, 0, false, true, true), "cancelled");
                Assertions.False(step.Matches(command, item, target, new object(), 0, true, true, true), "slot changed");
                Assertions.False(step.Matches(command, item, target, slot, 1, true, true, true), "wrong ordinal");
                Assertions.False(step.Matches(command, item, target, slot, 0, true, true, false), "auto switched off");
                Assertions.True(step.Matches(command, item, target, slot, 0, true, true, true), "exact reentry");
                bool buy = InfuseFullAttackPolicy.ShouldBuy(mode, step.Occasion, true, false, false);
                var loaded = new FirearmReloadTransactionService().TryReloadRounds(store, stock,
                    FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                    ReloadAmmunitionProfileCatalog.PaperCartridge, 1,
                    buy ? new OrdnanceInfusionAttachment(carrier, item, record, uses) : null);
                Assertions.True(loaded.Succeeded && !store.Read().IsEmpty, "opener delivered");
                Assertions.Equal(0, stock.Count(ReloadInventoryComponent.PaperCartridge), "one paper");
                Assertions.Equal(1, stock.Count(ReloadInventoryComponent.FlareCartridge), "other stock untouched");
                Assertions.Equal(0, uses.Remaining, "one successful debit even after an older discharge");
                var shot = OrdnanceInfusionService.Evaluate(carrier, item, 1001, spent, false);
                Assertions.Equal(spent ? OrdnanceDischargeDecision.WithheldRoundAllowance : OrdnanceDischargeDecision.LiveDischarge,
                    shot.Decision, "preparing a load never grants an immediate shot");
                if (spent)
                {
                    Assertions.Equal(OrdnanceCarrierStatus.Present, carrier.Read(item).Status, "new paid bullet held");
                    shot = OrdnanceInfusionService.Evaluate(carrier, item, 1007, false, false);
                    Assertions.Equal(OrdnanceDischargeDecision.LiveDischarge, shot.Decision, "first legal shot");
                }
                OrdnanceInfusionService.CommitFiredShot(carrier, item, shot);
                Assertions.Equal(OrdnanceCarrierStatus.Present, carrier.Read(other).Status, "other paid item preserved");
                Assertions.Equal(0, uses.Remaining, "no charge on discharge");
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, ReloadOccasion.Background, true, false, false),
                    "background refill");
            }
        }

        internal static void ProspectiveHands()
        {
            foreach (bool reverse in new[] { true, false })
            foreach (bool fast in new[] { true, false })
            foreach (bool spent in new[] { true, false })
            foreach (bool empty in new[] { true, false })
            foreach (bool preference in new[] { true, false })
            {
                var a = PlannedAttackHand.Primary;
                var b = PlannedAttackHand.Secondary;
                var hands = reverse ? new[] { b, a } : new[] { a, b };
                var first = new HandResources(empty ? 0 : 1, true, true, false);
                var second = new HandResources(1, true, true, false);
                var budget = new OrdnanceBudget(reverse || !empty, !reverse || !empty, spent, fast, false,
                    preference ? InfusionMode.NextReload : InfusionMode.None, 1);
                var plan = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, reverse ? second : first,
                    reverse ? first : second, 1, false, budget);
                int expected = spent ? (empty && !preference ? 1 : 0) : fast || empty && !preference ? 2 : 1;
                Assertions.Equal(expected, plan.AvailableCount, "legal shots");
                Assertions.Equal(expected, plan.Kept.Count, "kept ordinal count");
                for (int i = 0; i < expected; i++) Assertions.Equal(i, plan.Kept[i], "native ordinal");
                Assertions.Equal(expected == 2 || (reverse && expected == 1), plan.TwoWeaponPenalty, "scheduled off hand");
                Assertions.Equal(empty && (!preference || !spent) ? 1 : 0, plan.SuppliesSpent, "shared stock");
                Assertions.Equal(empty && preference && !spent ? 1 : 0, plan.NewUses, "purchase only on eligible opener");
                Assertions.Equal(1, budget.Uses, "preview cannot spend");
            }
            var hand = new HandResources(1, true, true, false);
            var order = new[] { PlannedAttackHand.Primary, PlannedAttackHand.Primary, PlannedAttackHand.Secondary };
            var final = new OrdnanceBudget(true, false, false, true, false, InfusionMode.FullAttack, 1);
            var limited = DualFirearmAttackPlanPolicy.PlanFullAttack(order, hand,
                new HandResources(0, true, true, false), 1, false, final);
            Assertions.Equal(2, limited.AvailableCount, "one spare for three earned attacks");
            Assertions.Equal(1, limited.NewUses, "final use");
            Assertions.Equal(AttackLimit.Supply, limited.Limit, "actual depletion");
            Assertions.Equal(PlannedAttackHand.Secondary, limited.LimitedHand, "first limiting hand");
            Assertions.False(limited.TwoWeaponPenalty, "unaffordable off-hand");
        }

        internal static void HeldReloadDoesNotClaimHandOrStock()
        {
            foreach (bool lightning in new[] { false, true })
            foreach (bool reverse in new[] { false, true })
            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
            {
                var blocked = new HandResources(0, true, !lightning, lightning);
                var ordinary = new HandResources(1, true, false, false);
                var hands = new[] { PlannedAttackHand.Primary, PlannedAttackHand.Secondary };
                var budget = new OrdnanceBudget(false, false, true, true, false, mode, 2);
                var plan = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, reverse ? ordinary : blocked,
                    reverse ? blocked : ordinary, 1, lightning, budget);
                Assertions.Equal(1, plan.AvailableCount, "only the loaded ordinary hand can fire");
                Assertions.Equal(reverse ? 0 : 1, plan.Kept[0], "native hand preserved");
                Assertions.Equal(!reverse, plan.TwoWeaponPenalty, "no penalty for withheld offhand");
                Assertions.Equal(AttackLimit.Paid, plan.Limit, "paid round would be held");
                Assertions.Equal(0, plan.SuppliesSpent + plan.NewUses, "nothing reserved");
                Assertions.True(!plan.LightningHand.HasValue, "Lightning is still available");
                var single = DualFirearmAttackPlanPolicy.SelectSingleAttack(
                    reverse ? ordinary : blocked, reverse ? blocked : ordinary, 1, lightning, budget);
                Assertions.True(single == (reverse ? PlannedAttackHand.Primary : PlannedAttackHand.Secondary),
                    "a single attack uses the loaded ordinary pistol when a new paid load must wait");
                Assertions.False(DualFirearmAttackPlanPolicy.SelectSingleAttack(blocked, blocked, 1, lightning, budget)
                    .HasValue, "neither hand can supply a shot");
                Assertions.True(budget.Uses == 2 && !budget.Purchased && budget.AllowanceSpent && !budget.Repeat,
                    "selection spends nothing");
                budget.Purchased = true;
                var retry = DualFirearmAttackPlanPolicy.SelectSingleAttack(blocked, ordinary, 1, lightning, budget);
                Assertions.True(retry == (mode == InfusionMode.NextReload ? PlannedAttackHand.Primary :
                    PlannedAttackHand.Secondary), "Basic retry is ordinary, Full still charges");
                budget.Purchased = false;
                budget.AllowanceSpent = false;
                Assertions.True(DualFirearmAttackPlanPolicy.SelectSingleAttack(blocked, ordinary, 1, lightning,
                    budget) == PlannedAttackHand.Primary, "primary usable again after firing window clears");
                budget.PrimaryPaid = budget.SecondaryPaid = budget.AllowanceSpent = true;
                Assertions.False(DualFirearmAttackPlanPolicy.SelectSingleAttack(ordinary, ordinary, 1, lightning,
                    budget).HasValue, "held loads cannot be replaced by an ordinary shot");
            }
        }

        internal static void RetiredDelivery()
        {
            foreach (bool late in new[] { true, false })
            foreach (bool manual in new[] { true, false })
            foreach (bool spent in new[] { true, false })
            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
            foreach (bool reverse in new[] { true, false })
            {
                object actor = new object(), spell = new object(), a = new object(), b = new object();
                object old = new object(), current = new object();
                var left = new PistolInstance("same");
                var right = new PistolInstance("same");
                var item = reverse ? left : right;
                var previous = new ReloadCast(old, actor, item, spell);
                var cast = new ReloadCast(current, actor, item, spell);
                var store = new StateStore(FirearmState.CreateEmpty());
                var uses = new MemoryUses(2);
                var stock = new Inventory(0, 0, 1, 1, 0);
                var carrier = new MemoryCarrier();
                Assertions.Equal(ReloadSignal.Cancel, previous.End(a, false), "cancel A");
                if (late) Assertions.Equal(ReloadSignal.Wait, cast.End(b, true), "no callback on end only");
                Assertions.False(cast.Terminal || cast.Committed, "intervening scheduler tick");
                Assertions.Equal(ReloadOccasion.Cancelled, cast.Claim(current, b, a, actor, item, spell, true, null),
                    "A cannot use B even with identical ability, actor and item");
                Assertions.Equal(ReloadOccasion.Cancelled, previous.Claim(old, a, a, actor, item, spell, true, null), "late A");
                Assertions.Equal(ReloadSignal.Ignore, previous.Delivered(a, item, true), "stale success");
                Assertions.True(store.Read().IsEmpty && uses.Remaining == 2 &&
                    stock.Count(ReloadInventoryComponent.PaperCartridge) == 1, "no early purchase");
                var purpose = cast.Claim(current, b, b, actor, item, spell, true, manual ? (bool?)null : true);
                Assertions.Equal(manual ? ReloadOccasion.Manual : ReloadOccasion.Opening, purpose, "B remains eligible");
                Assertions.Equal(ReloadOccasion.Cancelled, cast.Claim(current, b, b, actor, item, spell, true, null), "replay");
                var record = OrdnanceInfusionRecord.Create("chemist", 8, 4, 0, 0, 1000);
                bool buy = InfuseFullAttackPolicy.ShouldBuy(mode, purpose, true, false, false);
                var result = new FirearmReloadTransactionService().TryReloadRounds(store, stock,
                    FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                    ReloadAmmunitionProfileCatalog.PaperCartridge, 1,
                    buy ? new OrdnanceInfusionAttachment(carrier, item, record, uses) : null);
                Assertions.True(result.Succeeded && !store.Read().IsEmpty, "B committed");
                Assertions.Equal(1, uses.Remaining, "exact use debit");
                Assertions.Equal(0, stock.Count(ReloadInventoryComponent.PaperCartridge), "one supply");
                Assertions.Equal(late ? ReloadSignal.Resume : ReloadSignal.Wait,
                    cast.Delivered(b, item, result.Succeeded), "delivery signal");
                Assertions.Equal(late ? ReloadSignal.Ignore : ReloadSignal.Resume, cast.End(b, true), "end signal");
                Assertions.Equal(ReloadSignal.Ignore, cast.Delivered(b, item, true), "duplicate callback");
                Assertions.Equal(ReloadSignal.Ignore, cast.End(b, true), "no second resume");
            }
        }

        internal static void SelectedAutomaticReload()
        {
            // Keep one right-click selection while changing modes and modifiers on consecutive reloads.
            object actor = new object(), slot = new object();
            var item = new PistolInstance("same");
            var uses = new MemoryUses(2);
            var stock = new Inventory(0, 0, 5, 0, 0);
            var carrier = new MemoryCarrier();
            var modes = new[] { InfusionMode.None, InfusionMode.NextReload, InfusionMode.None,
                InfusionMode.FullAttack, InfusionMode.FullAttack };
            int[] balances = { 2, 1, 1, 0, 0 };
            for (int i = 0; i < modes.Length; i++)
            {
                object command = new object(), context = new object();
                var cast = new ReloadCast(command, actor, item, slot, i == 3);
                bool selected = cast.AutoUseStatus(true, true, i != 3, false) == ReloadOccasion.AutoUse;
                var purpose = cast.Claim(command, context, context, actor, item, slot, false, null, selected);
                Assertions.Equal(ReloadOccasion.AutoUse, purpose, "selected refill without a pending attack");
                Assertions.Equal(ReloadOccasion.Cancelled, cast.Claim(command, context, context, actor, item, slot,
                    false, null, selected), "the same cast cannot charge twice");
                bool buy = InfuseFullAttackPolicy.ShouldBuy(modes[i], purpose, true, false, false);
                var choice = OrdnanceReloadPolicy.Decide(true, buy, uses.Remaining);
                int modifier = i == 1 ? OrdnanceModifierCodes.ExplodingBullet : OrdnanceModifierCodes.Acid;
                var record = OrdnanceInfusionRecord.Create("chemist", 8, 4, modifier, 0, 1000 + i);
                var store = new StateStore(FirearmState.CreateEmpty());
                var result = new FirearmReloadTransactionService().TryReloadRounds(store, stock,
                    FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                    ReloadAmmunitionProfileCatalog.PaperCartridge, 1, choice == OrdnanceReloadChoice.Infuse
                        ? new OrdnanceInfusionAttachment(carrier, item, record, uses) : null);
                bool paid = i == 1 || i == 3;
                Assertions.True(result.Succeeded && result.AttachmentCommitted == paid, "current toggle at reload");
                Assertions.Equal(balances[i], uses.Remaining, "one debit per live preparation");
                Assertions.Equal(4 - i, stock.Count(ReloadInventoryComponent.PaperCartridge), "one selected supply");
                if (paid)
                    Assertions.Equal(modifier, carrier.Read(item).Record.ModifierCode, "modifier at this reload");
                else
                    Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(item).Status, "ordinary refill");
                if (i == 1)
                    Assertions.Equal(OrdnanceDischargeDecision.WithheldRoundAllowance,
                        OrdnanceInfusionService.Evaluate(carrier, item, 1002, true, false).Decision,
                        "a preparation never grants another shot this round");
                var shot = OrdnanceInfusionService.Evaluate(carrier, item, 1007 + i, false, false);
                Assertions.Equal(paid ? OrdnanceDischargeDecision.LiveDischarge : OrdnanceDischargeDecision.Ordinary,
                    shot.Decision, "next legal shot");
                OrdnanceInfusionService.CommitFiredShot(carrier, item, shot);
            }

            object c = new object(), context2 = new object();
            var known = new ReloadCast(c, actor, item, slot, true);
            Assertions.Equal(ReloadOccasion.Cancelled, known.AutoUseStatus(false, true, false, false), "withdrawn dual refill");
            Assertions.Equal(ReloadOccasion.Cancelled, known.AutoUseStatus(false, true, true, false), "withdrawn bound refill");
            Assertions.Equal(ReloadOccasion.Background, known.AutoUseStatus(true, false, true, true), "foreign AI");
            Assertions.Equal(ReloadOccasion.Cancelled, known.Claim(c, context2, context2, actor, item, slot,
                false, false, true), "a lost opener cannot fall back to preparation");
            Assertions.Equal(ReloadOccasion.Opening, known.Claim(c, context2, context2, actor, item, slot,
                false, true, true), "an accepted attack retains opening restrictions");
            // The native self-target slot omits CreatedByPlayer. Only the
            // returned command with its private spell receives that authority.
            for (int i = 0; i < 5; i++)
            {
                var bar = new ReloadCast(c, actor, item, slot, i == 4);
                bar.FromSlot(i == 1 ? new object() : c, i == 2 ? new object() : actor,
                    i == 3 ? new object() : slot);
                Assertions.Equal(i == 0 ? ReloadOccasion.Manual : ReloadOccasion.Background,
                    bar.Claim(c, context2, context2, actor, item, slot, false, null),
                    "bar authority pinned to the private non-automatic command");
                Assertions.Equal(ReloadOccasion.Cancelled,
                    bar.Claim(c, context2, context2, actor, item, slot, false, null), "bar replay");
            }
            var manual = new ReloadCast(c, actor, item, slot);
            Assertions.Equal(ReloadOccasion.Background, manual.AutoUseStatus(true, true, false, false), "selected slot alone");
            Assertions.Equal(ReloadOccasion.AutoUse, manual.AutoUseStatus(true, true, false, true), "brain-created reload");
            Assertions.Equal(ReloadOccasion.Cancelled, manual.AutoUseStatus(false, true, false, true), "withdrawn AI refill");
            Assertions.Equal(ReloadOccasion.Background, manual.AutoUseStatus(false, true, false, false), "manual exempt");
            Assertions.Equal(ReloadOccasion.Manual, manual.Claim(c, context2, context2, actor, item, slot,
                true, null, false), "explicit manual use of the same slot");
        }

        internal static void SubmittedBackground()
        {
            object actor = new object(), item = new object(), spell = new object(), context = new object(), command = new object();
            var ledger = new FirearmAttackOrderLedger();
            long submission = ledger.Submit(actor);
            bool current = ledger.MayResume(actor, item, 0, submission, null);
            Assertions.True(ReloadCast.BackgroundAllowed(false, true, true, current), "AI submission without a player order");
            var cast = new ReloadCast(command, actor, item, spell);
            Assertions.Equal(ReloadSignal.Wait, cast.End(context, true), "AI command retired");
            var purpose = cast.Claim(command, context, context, actor, item, spell, false, null);
            Assertions.Equal(ReloadOccasion.Background, purpose, "no manual or opening permission");
            foreach (var mode in new[] { InfusionMode.NextReload, InfusionMode.FullAttack })
                Assertions.False(InfuseFullAttackPolicy.ShouldBuy(mode, purpose, true, true, false), "no purchase");
            var store = new StateStore(FirearmState.CreateEmpty());
            var stock = new Inventory(1, 1, 0, 0, 0);
            var result = new FirearmReloadTransactionService().TryReloadRounds(store, stock,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                ReloadAmmunitionProfileCatalog.LooseBasic, 1, null);
            Assertions.True(result.Succeeded && !store.Read().IsEmpty, "ordinary recovery");
            Assertions.False(ReloadCast.BackgroundAllowed(true, true, true, current), "lost pending player order");
            Assertions.False(ReloadCast.BackgroundAllowed(false, false, true, current), "auto-use removed");
            Assertions.False(ReloadCast.BackgroundAllowed(false, true, false, current), "item changed");
            ledger.Submit(actor);
            Assertions.False(ReloadCast.BackgroundAllowed(false, true, true,
                ledger.MayResume(actor, item, 0, submission, null)), "superseded background use");
            ledger.Break(actor, item);
            Assertions.False(ReloadCast.BackgroundAllowed(false, true, true,
                ledger.MayResume(actor, item, ledger.Epoch(actor, item), ledger.Submission(actor), null)), "suppressed after break");
        }

        internal static void PreviewBeforeProvocation()
        {
            object actor = new object(), item = new object(), command = new object();
            object context = new object(), spell = new object();
            foreach (bool? opening in new bool?[] { true, null })
            foreach (bool earlyEnd in new[] { true, false })
            {
                var cast = new ReloadCast(command, actor, item, spell);
                if (earlyEnd) Assertions.Equal(ReloadSignal.Wait, cast.End(context, true), "retired");
                Assertions.False(cast.CanDeliver(command, context, new object(), actor, item, spell, opening),
                    "foreign delivery cannot reserve");
                Assertions.False(cast.CanDeliver(command, context, context, actor, new object(), spell, opening),
                    "swapped item cannot reserve");
                for (int i = 0; i < 3; i++)
                    Assertions.True(cast.CanDeliver(command, context, context, actor, item, spell, opening),
                        "holster, loading and commit checks do not spend");
                Assertions.False(cast.Committed || cast.Terminal, "preview is not a claim");
                Assertions.Equal(opening == true ? ReloadOccasion.Opening : ReloadOccasion.Manual,
                    cast.Claim(command, context, context, actor, item, spell, true, opening), "still authorized");
                Assertions.False(cast.CanDeliver(command, context, context, actor, item, spell, opening), "no replay");
            }
            foreach (bool duringHolster in new[] { false, true })
            {
                var cast = new ReloadCast(command, actor, item, spell);
                cast.End(context, true);
                int reservations = 0;
                if (cast.CanDeliver(command, context, context, actor, item, spell, duringHolster)) reservations++;
                if (cast.CanDeliver(command, context, context, actor, item, spell, false)) reservations++;
                Assertions.Equal(duringHolster ? 1 : 0, reservations, "no new reaction after loss");
                Assertions.Equal(ReloadSignal.Cancel, cast.Delivered(context, item, false), "late failure");
                Assertions.False(cast.CanDeliver(command, context, context, actor, item, spell, true), "terminal");
            }
        }

        internal static void WithdrawnOpening()
        {
            var actor = new object();
            Assertions.True(ReloadCast.OpeningWithdrawn(actor, actor, false, false), "disabled after acceptance");
            Assertions.True(ReloadCast.OpeningWithdrawn(actor, new object(), true, false), "executor mismatch");
            Assertions.False(ReloadCast.OpeningWithdrawn(actor, actor, true, false), "still selected");
            Assertions.False(ReloadCast.OpeningWithdrawn(null, actor, false, false), "manual without auto-use");
            Assertions.False(ReloadCast.OpeningWithdrawn(null, actor, true, false), "background");
            Assertions.True(ReloadCast.OpeningWithdrawn(actor, actor, true, true), "dead enemy on an accepted auto opening");
            Assertions.False(ReloadCast.OpeningWithdrawn(null, actor, false, true), "manual has no pending enemy");
            Assertions.False(ReloadCast.OpeningWithdrawn(null, actor, true, true), "background has no pending enemy");
        }

        internal static void MissingOrderQuote()
        {
            var item = new object();
            var actor = new object();
            var command = new object();
            var ability = new object();
            var empty = new ReloadCast(command, actor, null, ability);
            var priced = new ReloadCast(command, actor, item, ability);
            Assertions.False(ReloadCast.MissingQuote(null, null), "unbound action slot");
            Assertions.True(ReloadCast.MissingQuote(empty, null), "created without available stock");
            Assertions.True(ReloadCast.MissingQuote(empty, item), "restocking cannot retroactively authorize");
            Assertions.True(ReloadCast.MissingQuote(priced, null), "lost plan");
            Assertions.True(ReloadCast.MissingQuote(priced, new object()), "replacement quote");
            Assertions.False(ReloadCast.MissingQuote(priced, item), "matching private command");
        }

        internal static void DualPreview()
        {
            const string empty = "Empty\nNext reload · Basic · Move";
            const string ready = "Loaded · Paper · Ordinary\nNext reload · Basic · Move";
            const string live = "Loaded · Paper · Infused\nNext reload · Basic · Move";
            const string off = "Automatic reload is off.";
            const string none = "No loose ammunition.";
            const string other = "Other attack only.";
            var good = new HandResources(1, true, false, false);
            var bad = new HandResources(0, false, false, false);
            var dry = new HandResources(0, true, false, false);
            var paid = new HandResources(1, false, false, false);
            var held = new[] { PlannedAttackHand.Primary, PlannedAttackHand.Secondary };
            var limb = new[] { held[0], held[1], PlannedAttackHand.Other };
            foreach (bool single in new[] { false, true })
            {
                var expectedCounts = single ? new[] { 0, 1, 1 } : new[] { 0, 1, 2 };
                var order = new System.Collections.Generic.List<PlannedAttackHand>(held);
                for (int i = 0; i < expectedCounts.Length; ++i)
                {
                    if (i > 0) order.Add(PlannedAttackHand.Other);
                    string label;
                    int count = AttackPreviewText.Denied(order, held, single, ready, live, x => x, out label);
                    string key = "denied alternatives=" + i + " single=" + single;
                    Assertions.Equal(expectedCounts[i], count, key);
                    string prefix = expectedCounts[i] == 1 ? "1 attack" : "×" + expectedCounts[i];
                    Assertions.Equal(prefix + " · Main hand · " + ready + "\nOff hand · " + live + "\n" +
                        (i == 0 ? "This character cannot fire this weapon right now." : other), label, key + " label");
                }
            }
            foreach (string key in new[]{"bothOff","bothOn","denied","deniedLimb","main","off","spent","spentOff","empty","limb"})
            {
                bool denied = key.StartsWith("denied", StringComparison.Ordinal);
                bool alternative = key == "limb" || key == "deniedLimb";
                bool both = key.StartsWith("both", StringComparison.Ordinal) || key == "limb";
                bool left = key == "main" || key == "spentOff";
                bool right = key == "off" || key == "spent";
                bool spent = key == "spent" || key == "spentOff";
                var first = denied || left ? good : key == "spent" ? paid : key == "empty" ? dry : bad;
                var second = denied || right ? good : key == "spentOff" ? paid : key == "empty" ? dry : bad;
                var plan = denied ? null : DualFirearmAttackPlanPolicy.PlanFullAttack(alternative ? limb : held,
                    first, second, 0, false, new OrdnanceBudget(key=="spent",key=="spentOff",spent,false,false,InfusionMode.NextReload,1));
                string deniedLabel;
                int count = denied ? AttackPreviewText.Denied(alternative ? limb : held, held, false, ready, ready,
                    x => x, out deniedLabel) : plan.AvailableCount;
                var why = AttackPreviewText.Limit(plan, alternative, both || key=="off", both || key=="main",
                    spent ? "One infused shot per round." : key=="bothOn" || key=="empty" ? none : off);
                string expected = alternative ? other : denied ? "This character cannot fire this weapon right now." :
                    both ? "Both pistols are Wrecked." : spent ? "One infused shot per round." :
                    key=="empty" ? none : "This firearm is Wrecked.";
                string a = denied || left ? ready : key == "spent" ? live : empty;
                string b = denied || right ? ready : key == "spentOff" ? live : empty;
                Assertions.Equal((alternative ? "1 attack" : left || right ? "1 shot" : "×0") + " · Main hand · " +
                    a + "\nOff hand · " + b + "\n" + expected, AttackPreviewText.Format(count, alternative, a, b, why, x=>x), key);
                if (plan == null) continue;
                Assertions.Equal(left || right || alternative, plan.HasAttack, key + " permission");
                if (count == 1) Assertions.Equal(left ? 0 : right ? 1 : 2, plan.Kept[0], key + " earned slot");
                Assertions.Equal(0, plan.NewUses + plan.SuppliesSpent, key + " no purchase");
            }
        }

        internal static void CurrentAttackReason()
        {
            const string off = "Automatic reload is off.";
            foreach (bool alternative in new[] { false, true })
            foreach (string test in new[] { "class", "wrecked", "cone", "spent", "empty", "depleted" })
            {
                bool blocked = test == "class" || test == "cone" || test == "spent";
                var supply = blocked ? EmptyFirearmCommandDisposition.Allow :
                    test == "wrecked" ? EmptyFirearmCommandDisposition.RejectWrecked : EmptyFirearmCommandDisposition.RejectUnloaded;
                var decision = AutomaticAttackPolicy.Resolve(supply, false, true, blocked, () => alternative);
                string expected = alternative ? "Other attack only." : test == "class" ?
                    "This character cannot fire this weapon right now." : test == "wrecked" ? "This firearm is Wrecked." :
                    test == "cone" ? "Dragon’s Breath requires the cone action." : test == "spent" ?
                    "One infused shot per round." : test == "empty" ? off : "No loose ammunition.";
                Assertions.Equal(alternative, AutomaticAttackPolicy.SuppliesCommand(decision), test);
                Assertions.Equal(expected, AutomaticAttackPolicy.CurrentRefusal(decision, test != "class",
                    test == "cone", test == "depleted" ? "No loose ammunition." : off), test + " reason");
            }
        }

        internal static void FailedDelivery()
        {
            object command = new object(), actor = new object(), item = new object(), spell = new object(), c = new object();
            foreach (int variation in new[] { 0, 1, 2, 3, 4, 5 })
            {
                var cast = new ReloadCast(command, actor, item, spell);
                cast.End(c, true);
                Assertions.Equal(ReloadOccasion.Cancelled, cast.Claim(variation == 0 ? new object() : command,
                    c, variation == 1 ? new object() : c, variation == 2 ? new object() : actor,
                    variation == 3 ? new object() : item, variation == 4 ? new object() : spell, true, variation != 5),
                    "wrong owner or superseded");
                Assertions.Equal(ReloadSignal.Cancel, cast.Delivered(c, item, false), "failed, disposed or timed out");
                Assertions.Equal(ReloadSignal.Ignore, cast.Delivered(c, item, true), "an unrelated load cannot rescue it");
            }
            var unknown = new ReloadCast(command, actor, item, spell);
            Assertions.Equal(ReloadOccasion.Background, unknown.Claim(command, c, c, actor, item, spell, false, null), "background");
            Assertions.Equal(ReloadSignal.Wait, unknown.Delivered(c, item, true), "delivered while live");
            Assertions.Equal(ReloadSignal.Cancel, unknown.End(c, false), "interrupted after delivery");
            Assertions.True(unknown.Committed, "committed load survives");
        }

        internal static void DeferredTarget()
        {
            foreach (bool cancelled in new[] { true, false })
            {
                Assertions.Equal(ReactionStep.Wait, ReactionBoundary.Next(cancelled, false, false, true, true), "reservation");
                Assertions.Equal(ReactionStep.Stop, ReactionBoundary.Next(cancelled, true, true, true, false), "disabled");
                Assertions.Equal(ReactionStep.Stop, ReactionBoundary.Next(cancelled, false, false, false, true), "deadline");
                Assertions.Equal(ReactionStep.Stop, ReactionBoundary.Next(cancelled, true, false, true, true), "reaction timed out");
                Assertions.Equal(cancelled ? ReactionStep.Replan : ReactionStep.Continue,
                    ReactionBoundary.Next(cancelled, true, true, true, true), "settled");
            }
        }

        internal static void ConditionalSingle()
        {
            var hands = new[] { PlannedAttackHand.Primary, PlannedAttackHand.Primary };
            foreach (bool regain in new[] { true, false })
            foreach (int stock in new[] { 0, 1 })
            {
                var hand = new HandResources(1, true, false, false, false, regain);
                var plan = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, hand, default(HandResources),
                    stock, false, default(OrdnanceBudget));
                Assertions.Equal(1, plan.AvailableCount, "one promised");
                Assertions.Equal(!(regain && stock > 0), plan.Downgrade, "earned contingent follow-up");
                Assertions.Equal(0, plan.SuppliesSpent, "no reservation");
            }
            var empty = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, new HandResources(1, true, true, false),
                default(HandResources), 0, false, default(OrdnanceBudget));
            Assertions.True(empty.Kept.Count == 2 && empty.Downgrade, "no stock despite a retained step");
        }

        internal static void RefusalCategory()
        {
            Assertions.Equal("Dragon’s Breath requires the cone action.", AutomaticAttackPolicy.OrderRefusal(true, true), "cone");
            Assertions.Equal("One infused shot per round.", AutomaticAttackPolicy.OrderRefusal(true, false), "spent");
            Assertions.Equal(AutomaticAttackPolicy.Refusal(EmptyFirearmCommandDisposition.RejectNoClassGrit),
                AutomaticAttackPolicy.OrderRefusal(false, true), "authority first");
        }

        internal static void ChangeBetweenSteps()
        {
            var original = new object();
            var replacement = new object();
            var item = new object();
            var command = new object();
            var slot = new object();
            var pending = new AttackReloadStep(command, item, original, slot, 1);
            Assertions.False(pending.Matches(command, item, replacement, slot, 1, true, true, true), "old ticket");
            Assertions.False(AttackReloadStep.MayResolve(original, replacement, true), "in flight");
            Assertions.False(AttackReloadStep.MayResolve(original, original, false), "fallen without replacement");
            Assertions.True(AttackReloadStep.MayResolve(replacement, replacement, true), "native new step");
            var current = new AttackReloadStep(command, item, replacement, slot, 1);
            Assertions.True(current.Matches(command, item, replacement, slot, 1, true, true, true), "fresh replacement ticket");
            Assertions.False(current.Matches(new object(), item, replacement, slot, 1, true, true, true), "different command");
            Assertions.False(current.Matches(command, item, replacement, new object(), 1, true, true, true), "different hand");
            bool resumed = FastOrdnanceRules.ContinuesChain(true, true, true, true, true);
            Assertions.True(InfuseFullAttackPolicy.ShouldBuy(InfusionMode.FullAttack, ReloadOccasion.Inline,
                true, true, true), "the real successor can repeat after a kill");
            bool repeat = FastOrdnanceRules.ContinuesChain(true, true, true, false, true);
            Assertions.False(InfuseFullAttackPolicy.ShouldBuy(InfusionMode.FullAttack, ReloadOccasion.Inline,
                true, false, false), "no new purchase");
            Assertions.Equal(OrdnanceDischargeDecision.Ordinary,
                OrdnanceDischargePolicy.Decide(false, false, true, repeat), "ordinary continues");
            Assertions.Equal(OrdnanceDischargeDecision.WithheldRoundAllowance,
                OrdnanceDischargePolicy.Decide(true, false, true, repeat), "second paid load stays");
            Assertions.Equal(OrdnanceDischargeDecision.LiveDischarge,
                OrdnanceDischargePolicy.Decide(true, false, false, false), "fresh allowance");
        }

        internal static void MixedOrders()
        {
            var ledger = new FirearmAttackOrderLedger();
            object actor = new object(), item = new object(), target = new object();
            var stale = ledger.Propose(actor, item, target);
            var empty = FirearmState.CreateEmpty();
            var allow = EmptyFirearmCommandDisposition.Allow;
            var queue = EmptyFirearmAttackPolicy.Evaluate(true, false, empty, true, true);
            foreach (var refused in new[] { EmptyFirearmAttackPolicy.Evaluate(true, false, empty, false, true),
                EmptyFirearmAttackPolicy.Evaluate(true, false, empty, true, false), EmptyFirearmCommandDisposition.RejectWrecked })
            {
                int built = 0;
                for (int tick = 0; tick < 12; tick++)
                {
                    var result = AutomaticAttackPolicy.Resolve(refused, false, false, false, () => tick < 4);
                    if (!AutomaticAttackPolicy.SuppliesCommand(result)) continue;
                    built++;
                    Assertions.Equal(EmptyFirearmCommandDisposition.UseOther, result, "factory alternative");
                    var kept = FirearmUsePolicy.KeptUnwithheld(new[] { true, false, true });
                    Assertions.True(kept.Count == 1 && kept[0] == 1, "only legal slot remains");
                }
                Assertions.Equal(4, built, "no rejected retries");
            }
            Assertions.Equal(EmptyFirearmCommandDisposition.QueueReload,
                AutomaticAttackPolicy.Resolve(queue, false, false, false, () => false), "supply restored");
            ledger.Break(actor, item);
            Assertions.False(ledger.Accept(stale, ledger.Submit(actor)), "older epoch");
            foreach (var supply in new[] { allow, queue })
            {
                Assertions.Equal(EmptyFirearmCommandDisposition.RejectInterrupted,
                    AutomaticAttackPolicy.Resolve(supply, ledger.IsSuppressed(actor, item), false, false, () => false),
                    "automatic construction after interruption");
                Assertions.Equal(supply, AutomaticAttackPolicy.Resolve(supply, true, true, false, () => false),
                    "fresh player preview");
                Assertions.True(ledger.IsSuppressed(actor, item), "preview leaves suppression intact");
            }
            var fresh = ledger.Propose(actor, item, target);
            Assertions.True(ledger.Accept(fresh, ledger.Submit(actor)), "new deliberate order");
            Assertions.False(ledger.IsSuppressed(actor, item), "only acceptance releases suppression");
            Assertions.True(AutomaticAttackPolicy.CanFollowOpeningReload(false, true, true, true, true), "move plus standard");
            Assertions.False(AutomaticAttackPolicy.CanFollowOpeningReload(false, true, true, false, false), "reload only");
            Assertions.False(AutomaticAttackPolicy.CanFollowOpeningReload(false, true, true, true, false), "move spent");
        }

        internal static void PublicationRollback()
        {
            var foreign = new object();
            var owned = new object();
            var disabled = RegistrationJournal.Choices(new[] { foreign, owned, foreign, owned }, false, owned);
            var enabled = RegistrationJournal.Choices(disabled, true, owned, owned);
            Assertions.True(disabled.Length == 2 && disabled[0] == foreign && disabled[1] == foreign,
                "disabled removes only owned choices, including duplicate publications");
            Assertions.True(enabled.Length == 3 && enabled[2] == owned, "re-enabled publishes the choice exactly once");
            var original = new[] { foreign };
            object[] choices = original, grants = original;
            object runtime = null;
            bool published = false, removed = false;
            Action<RegistrationJournal> install = journal =>
            {
                journal.Assign(grants, value => grants = value, new[] { grants[0], owned });
                journal.Assign(runtime, value => runtime = value, owned);
                journal.Assign(choices, value => choices = value, new[] { choices[0], owned });
                journal.Assign(published, value => published = value, true);
            };
            try
            {
                RegistrationJournal.Run(() => removed = choices == original && grants == original && runtime == null &&
                    !published, journal =>
                {
                    install(journal);
                    Assertions.True(published && grants[1] == owned && choices[1] == owned, "failure after grants and choices");
                    throw new InvalidOperationException("late failure");
                });
            }
            catch (InvalidOperationException ex) { Assertions.Equal("late failure", ex.Message, "original failure"); }
            Assertions.True(removed, "shared references restored before registry removal");
            RegistrationJournal.Run(() => { throw new Exception("unexpected rollback"); }, install);
            Assertions.True(published && choices.Length == 2 && choices[0] == foreign && choices[1] == owned &&
                grants.Length == 2 && grants[0] == foreign && grants[1] == owned && runtime == owned, "single clean retry");
        }

        internal static void FormulasMatchTheLevelEightExample()
        {
            // Level 8, Intelligence 18 (+4), no other bonuses: pool 12, ordnance 4d6 + 4, DC 18.
            Assertions.Equal(12, OrdnanceRules.DailyUses(8, 4), "GC07 pool");
            Assertions.Equal(4, OrdnanceRules.Dice(8), "GC07 dice");
            Assertions.Equal(18, OrdnanceRules.SaveDc(8, 4), "GC07 ordnance DC");
            Assertions.Equal(8, OrdnanceRules.MinimumDamage(8, 4), "GC08 Exploding Bullet splash at level 8 Int 18");
            // Two infused hits on a legal +6/+1 full attack: 8d6 + 8, average 2 * (14 + 4) = 36 before defenses.
            double average = 2 * (OrdnanceRules.Dice(8) * 3.5 + 4);
            Assertions.True(Math.Abs(average - 36.0) < 1e-9, "GC07 two-hit average " + average);
        }

        internal static void DiceGainOneAtEachOddLevel()
        {
            int[] expected = { 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10 };
            for (int level = 1; level <= 20; level++)
                Assertions.Equal(expected[level - 1], OrdnanceRules.Dice(level), "dice at level " + level);
            Assertions.Throws<ArgumentOutOfRangeException>(() => OrdnanceRules.Dice(0), "level 0 has no ordnance dice");
        }

        internal static void DailyUsesFloorAtZero()
        {
            Assertions.Equal(0, OrdnanceRules.DailyUses(1, -1), "1 + (-1)");
            Assertions.Equal(0, OrdnanceRules.DailyUses(2, -4), "negative total floors at zero");
            Assertions.Equal(0, OrdnanceRules.DailyUses(0, 5), "no Alchemist level, no uses");
            Assertions.Equal(25, OrdnanceRules.DailyUses(20, 5), "20 + 5");
            Assertions.Equal(0, OrdnanceRules.MinimumDamage(1, -3), "minimum damage never negative");
        }

        internal static void SavantBreakpointsAndCartridgeCap()
        {
            int[] levels = { 1, 2, 5, 8, 11, 14, 17, 20 };
            int[] bonus = { 0, 1, 2, 3, 4, 5, 6, 7 };
            int[] dc = { 15, 16, 17, 18, 19, 20, 21, 22 };
            for (int i = 0; i < levels.Length; i++)
            {
                Assertions.Equal(bonus[i], OrdnanceRules.SavantBonus(levels[i]), "Savant at " + levels[i]);
                Assertions.Equal(dc[i], OrdnanceRules.CartridgeDc(levels[i], true), "cartridge DC at " + levels[i]);
                Assertions.Equal(15, OrdnanceRules.CartridgeDc(levels[i], false), "non-chemist cartridge DC at " + levels[i]);
            }
            Assertions.Equal(1, OrdnanceRules.SavantBonus(4), "Savant between breakpoints");
            Assertions.Equal(22, OrdnanceRules.CartridgeDc(20, true), "cap 22");
            // Mission section 5 discriminating check: level 8, Int 14 -> cartridge 18, ordnance 16; Int 20 -> 18 and 19.
            Assertions.Equal(18, OrdnanceRules.CartridgeDc(8, true), "Int 14 cartridge DC");
            Assertions.Equal(16, OrdnanceRules.SaveDc(8, 2), "Int 14 ordnance DC");
            Assertions.Equal(6, OrdnanceRules.MinimumDamage(8, 2), "Int 14 minimum ordnance");
            Assertions.Equal(19, OrdnanceRules.SaveDc(8, 5), "Int 20 ordnance DC");
            Assertions.Equal(9, OrdnanceRules.MinimumDamage(8, 5), "Int 20 minimum ordnance");
        }

        // ---- Record, codec and lifetime ----

        internal static void RecordRoundTripsThroughTheSlotCodec()
        {
            OrdnanceInfusionRecord record = OrdnanceInfusionRecord.Create("creator-1", 8, 4, 0, 0, 3600);
            int[] slots = OrdnanceInfusionRecordCodec.Encode(record);
            Assertions.Equal(OrdnanceInfusionRecordCodec.SlotCount, slots.Length, "slot count");
            string rejection;
            OrdnanceInfusionRecord decoded = OrdnanceInfusionRecordCodec.TryDecode("creator-1", slots, out rejection);
            Assertions.True(decoded != null, "decode: " + rejection);
            Assertions.True(record.Equals(decoded), "round trip: " + record + " vs " + decoded);
            Assertions.Equal(4, decoded.Dice, "dice");
            Assertions.Equal(18, decoded.SaveDc, "DC");
            Assertions.Equal(3600 + 24, decoded.ExpirySeconds, "Int 4 lasts four rounds");
        }

        internal static void CodecRejectsCorruptOrUnknownSlots()
        {
            int[] good = OrdnanceInfusionRecordCodec.Encode(OrdnanceInfusionRecord.Create("c", 5, 3, 0, 0, 100));
            string rejection;
            int[] unknown = (int[])good.Clone();
            unknown[OrdnanceInfusionRecordCodec.SchemaSlot] = 99;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("c", unknown, out rejection) == null &&
                rejection.Contains("schema"), "unknown schema rejected: " + rejection);
            int[] wrongDice = (int[])good.Clone();
            wrongDice[OrdnanceInfusionRecordCodec.DiceSlot] = 9;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("c", wrongDice, out rejection) == null,
                "dice inconsistent with the level are rejected");
            int[] wrongDc = (int[])good.Clone();
            wrongDc[OrdnanceInfusionRecordCodec.DcSlot] = 30;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("c", wrongDc, out rejection) == null,
                "DC inconsistent with the values is rejected");
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("c", new int[3], out rejection) == null,
                "wrong slot count rejected");
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("", good, out rejection) == null,
                "a record without its creator is rejected");
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("c", new int[OrdnanceInfusionRecordCodec.SlotCount],
                out rejection) == null, "all-zero (never written) slots are rejected");
        }

        internal static void BombBonusesAreCapturedOnce()
        {
            // Level 8, Intelligence +4, Ability Focus (Bombs): 18 becomes 20.
            var focus = OrdnanceInfusionRecord.Create("c", 8, 4, 0, 0, 100, OrdnanceBombBonuses.FromTotals(2, 0, 0));
            Assertions.Equal(20, focus.SaveDc, "Ability Focus raises the DC by 2");
            Assertions.Equal(4, focus.Dice, "a DC bonus adds no dice");
            Assertions.Equal(8, focus.MinimumDamage, "a DC bonus adds no damage");
            var rings = OrdnanceInfusionRecord.Create("c", 8, 4, 0, 0, 100, OrdnanceBombBonuses.FromTotals(0, 1, 12));
            Assertions.Equal(18, rings.SaveDc, "damage gear leaves the DC alone");
            Assertions.Equal(5, rings.Dice, "the Acerbic Ring adds one die");
            Assertions.Equal(9, rings.MinimumDamage, "the added die counts toward splash");
            Assertions.Equal(4, rings.DamageBonus, "the Explosion Ring's damage is never part of the splash bonus");
            Assertions.Equal(12, rings.Bonuses.DirectDamage, "the Explosion Ring's damage is separate");
            Assertions.True(ReferenceEquals(OrdnanceBombBonuses.None, OrdnanceBombBonuses.FromTotals(-3, 0, 0)),
                "a penalty is not a bomb bonus");
            Assertions.Equal(OrdnanceBombBonuses.MaximumDc, OrdnanceBombBonuses.FromTotals(999, 0, 0).Dc, "held in range");
        }

        internal static void AllAbilitiesDcCountsOnce()
        {
            // Ring of Circumstances: one unrestricted +1.
            int ring = OrdnanceBombBonuses.AllAbilitiesDc(new[] { 1 }, false);
            Assertions.Equal(1, ring, "the ring's option raises the DC by its own amount");
            Assertions.Equal(0, OrdnanceBombBonuses.AllAbilitiesDc(new[] { 1 }, true),
                "a buff that also names bombs is already counted as a bomb effect");
            Assertions.Equal(0, OrdnanceBombBonuses.AllAbilitiesDc(new int[0], false), "a bonus for one school only adds nothing");
            Assertions.Equal(0, OrdnanceBombBonuses.AllAbilitiesDc(null, false), "a missing buff adds nothing");
            Assertions.Equal(0, OrdnanceBombBonuses.AllAbilitiesDc(new[] { 1, 1 }, false), "a changed buff adds nothing");
            Assertions.Equal(0, OrdnanceBombBonuses.AllAbilitiesDc(new[] { -2 }, false), "a penalty is not a bomb bonus");
            foreach (int gear in new[] { 0, 4 })
            {
                var without = OrdnanceInfusionRecord.Create("c", 8, 4, 0, 0, 100, OrdnanceBombBonuses.FromTotals(gear, 0, 0));
                var with = OrdnanceInfusionRecord.Create("c", 8, 4, 0, 0, 100, OrdnanceBombBonuses.FromTotals(gear + ring, 0, 0));
                Assertions.Equal(18 + gear, without.SaveDc, "level 8 and Intelligence 18 with bomb gear " + gear);
                Assertions.Equal(19 + gear, with.SaveDc, "the option adds exactly one to bomb gear " + gear);
                Assertions.True(with.Dice == without.Dice && with.MinimumDamage == without.MinimumDamage &&
                    with.ExpirySeconds == without.ExpirySeconds, "the option changes nothing but the DC");
                string reason;
                var loaded = OrdnanceInfusionRecordCodec.TryDecode("c", OrdnanceInfusionRecordCodec.Encode(with), out reason);
                Assertions.True(with.Equals(loaded) && loaded.SaveDc == 19 + gear, "saved and loaded: " + reason);
            }
        }

        internal static void BombBonusRecordsKeepOlderSchemas()
        {
            string reason;
            var plain = OrdnanceInfusionRecord.Create("c", 8, 4, 0, OrdnanceRiderFlags.PreciseBomb, 100.5m);
            Assertions.Equal(OrdnanceInfusionRecord.CurrentSchemaVersion, plain.SchemaVersion,
                "a record without bonuses stays on the released schema");
            Assertions.Equal(OrdnanceRiderFlags.PreciseBomb,
                OrdnanceInfusionRecordCodec.Encode(plain)[OrdnanceInfusionRecordCodec.RiderSlot], "released rider encoding");
            var full = OrdnanceInfusionRecord.Create("c", 8, 4, 0, OrdnanceRiderFlags.PreciseBomb, 100.5m,
                new OrdnanceBombBonuses(5, 1, 12));
            int[] slots = OrdnanceInfusionRecordCodec.Encode(full);
            Assertions.Equal(OrdnanceInfusionRecord.BonusSchemaVersion, slots[OrdnanceInfusionRecordCodec.SchemaSlot], "schema 3");
            var loaded = OrdnanceInfusionRecordCodec.TryDecode("c", slots, out reason);
            Assertions.True(full.Equals(loaded), "bonus round trip: " + reason);
            Assertions.Equal(full.Deadline, loaded.Deadline, "fractional deadline");
            Assertions.True(loaded.SaveDc == 23 && loaded.Dice == 5 && loaded.RiderFlags == OrdnanceRiderFlags.PreciseBomb,
                "values and riders survive: " + loaded);
            Assertions.False(full.Equals(OrdnanceInfusionRecord.Create("c", 8, 4, 0, OrdnanceRiderFlags.PreciseBomb, 100.5m,
                new OrdnanceBombBonuses(5, 1, 11))), "the direct damage is part of the identity");
            foreach (int slot in new[] { OrdnanceInfusionRecordCodec.DcSlot, OrdnanceInfusionRecordCodec.DiceSlot,
                OrdnanceInfusionRecordCodec.RiderSlot })
            {
                int[] broken = (int[])slots.Clone();
                broken[slot] = slot == OrdnanceInfusionRecordCodec.RiderSlot ? OrdnanceRiderFlags.PreciseBomb : broken[slot] + 1;
                Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("c", broken, out reason) == null, "inconsistent slot " + slot);
            }
            int[] relabelled = (int[])slots.Clone();
            relabelled[OrdnanceInfusionRecordCodec.SchemaSlot] = 2;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("c", relabelled, out reason) == null,
                "bonuses can never hide in an older schema");
            var old = OrdnanceInfusionRecordCodec.TryDecode("old", new[] { 1, 8, 4, 4, 18, 0, 0, 100, 112, 124 }, out reason);
            Assertions.True(old != null && old.Bonuses.IsNone && old.SaveDc == 18, "schema 1 keeps its base values: " + reason);
        }

        internal static void BombBonusesNeverUseNativeBombContexts()
        {
            string folder = System.IO.Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger", "GunChemist");
            string bonus = System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "OrdnanceBombBonusRuntime.cs"));
            string runtime = System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "GunChemistRuntime.cs"));
            Assertions.Equal(2, runtime.Split(new[] { "OrdnanceBombBonusRuntime." }, StringSplitOptions.None).Length - 1,
                "bonuses are read once at the infused reload and delivered once on a direct hit");
            Assertions.True(runtime.Contains("int gear = total > 0 ? OrdnanceBombBonusRuntime.DeliverDirect("),
                "an infusion that deals no ordnance damage has no damage to raise");
            Assertions.True(bonus.Contains("HasAnyFlag(SpellDescriptor.Bomb)") &&
                bonus.Contains("ordnance.Group = Prerequisite.GroupType.Any;"), "exact bomb descriptor and alternative prerequisite");
            Assertions.True(bonus.Contains("{ creator.Progression.Features, creator.Buffs, creator.Logic }"),
                "learned features, buffs and what items grant are three separate native collections");
            Assertions.True(bonus.Contains("\"f7de309109e6ef24bbab17dce8fd547d\"") && bonus.Contains("value.School == SpellSchool.None") &&
                bonus.Contains("value.Active &&\n                !value.IsSuppressed && ReferenceEquals(value.Blueprint, buff)"),
                "the Ring of Circumstances counts through its switched-on option, not by being worn");
            Assertions.True(!bonus.Contains("BombsResource") && !bonus.Contains("WeaponCategory"),
                "daily uses and bomb attack bonuses are never read");
        }

        internal static void FractionalDeadlineSurvivesRoundTrip()
        {
            string reason;
            foreach (int intelligence in new[] { 1, 4 })
            {
                var record = OrdnanceInfusionRecord.Create("chemist", 8, intelligence, 0, 0, 100.9000001m);
                decimal end = intelligence == 1 ? 112.9000001m : 124.9000001m;
                var slots = OrdnanceInfusionRecordCodec.Encode(record);
                var loaded = OrdnanceInfusionRecordCodec.TryDecode("chemist", slots, out reason);
                Assertions.True(record.Equals(loaded), "fractional save/load " + reason);
                Assertions.Equal((long)(end * TimeSpan.TicksPerSecond), loaded.Deadline.Ticks, "native ticks");
                Assertions.False(loaded.IsExpiredAt(end - 0.0000001m), "live through the last tick");
                Assertions.True(loaded.IsExpiredAt(end) && loaded.IsExpiredAt(end + 0.0000001m), "expiry boundary");
                Assertions.Equal(1L, loaded.RemainingSecondsAt(end - 0.0000001m), "last partial second");
                Assertions.Equal(0L, loaded.RemainingSecondsAt(end), "expired display");
                slots[OrdnanceInfusionRecordCodec.MinimumOrFractionSlot] = (int)TimeSpan.TicksPerSecond;
                Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("chemist", slots, out reason) == null, "invalid tick fraction");
            }
            var legacy = OrdnanceInfusionRecordCodec.TryDecode("old",
                new[] { 1, 8, 4, 4, 18, 0, 0, 100, 112, 124 }, out reason);
            Assertions.Equal(124m, legacy.ExpirySeconds, "legacy deadline is absolute");
            Assertions.True(legacy.IsExpiredAt(124m), "legacy load never renews the infusion");
        }

        internal static void LifetimeHonoursTheFollowingTurnFloor()
        {
            // Int modifier in rounds, never before two full rounds (the latest end of the creator's following turn).
            int[] modifiers = { -2, 0, 1, 2, 3, 6 };
            long[] expiries = { 112, 112, 112, 112, 118, 136 };
            for (int i = 0; i < modifiers.Length; i++)
            {
                OrdnanceLifetime lifetime = OrdnanceLifetimePolicy.Compute(100, modifiers[i]);
                Assertions.Equal(112L, lifetime.MinimumEndSeconds, "floor for Int " + modifiers[i]);
                Assertions.Equal(expiries[i], lifetime.ExpirySeconds, "expiry for Int " + modifiers[i]);
            }
            OrdnanceInfusionRecord record = OrdnanceInfusionRecord.Create("c", 3, 3, 0, 0, 100);
            Assertions.False(record.IsExpiredAt(117), "live just before expiry");
            Assertions.True(record.IsExpiredAt(118), "expired at the expiry instant");
            Assertions.Equal(7L, record.RemainingSecondsAt(111), "remaining time");
            Assertions.Equal(0L, record.RemainingSecondsAt(500), "remaining never negative");
        }

        // ---- Intent and discharge decisions ----

        internal static void ImpactCues()
        {
            foreach (int code in new[] { OrdnanceModifierCodes.Unmodified, OrdnanceModifierCodes.Acid,
                OrdnanceModifierCodes.Force, OrdnanceModifierCodes.Holy, OrdnanceModifierCodes.Explosive })
                Assertions.Equal(ContactCue.None, OrdnanceCuePolicy.Contact(code, 0, 0, DispelOutcome.None), "no damage flash at zero");
            Assertions.Equal(ContactCue.Fire, OrdnanceCuePolicy.Contact(0, 0, 5, DispelOutcome.None), "ordinary infusion");
            Assertions.Equal(ContactCue.Acid, OrdnanceCuePolicy.Contact(OrdnanceModifierCodes.Acid, 0, 2, DispelOutcome.None), "acid");
            Assertions.Equal(ContactCue.Force, OrdnanceCuePolicy.Contact(OrdnanceModifierCodes.Force, 0, 4, DispelOutcome.None), "force");
            foreach (DispelOutcome outcome in Enum.GetValues(typeof(DispelOutcome)))
                Assertions.Equal(outcome == DispelOutcome.Removed ? ContactCue.Dispelling : ContactCue.None,
                    OrdnanceCuePolicy.Contact(OrdnanceModifierCodes.Force, OrdnanceRiderFlags.DispellingBomb, 0, outcome),
                    "exchanged damage can never show false force or dispel success");
        }

        internal static void SingleArchetypeOrder()
        {
            var first = new object();
            var own = new object();
            var wrapper = new object();
            var unknown = new object();
            var duplicateId = new object();
            Func<object, string> guid = entry => ReferenceEquals(entry, own) ||
                ReferenceEquals(entry, duplicateId) ? "own" : "foreign";
            Predicate<object> marker = entry => ReferenceEquals(entry, wrapper);
            var source = new[] { first, unknown, wrapper, unknown, own, own };
            var ordered = RegistrationJournal.Archetypes(source, own, true, guid, marker);
            Assertions.True(ordered.Length == 5 && ordered[0] == first && ordered[1] == unknown &&
                ordered[2] == own && ordered[3] == wrapper && ordered[4] == unknown, "first verified combination only");
            var again = RegistrationJournal.Archetypes(ordered, own, true, guid, marker);
            var disabled = RegistrationJournal.Archetypes(again, own, false, guid, marker);
            var noProvider = RegistrationJournal.Archetypes(source, own, true, guid, _ => false);
            Assertions.True(again.Length == 5 && again[2] == own && noProvider[4] == own && disabled.Length == 4 &&
                disabled[2] == wrapper && disabled[3] == unknown, "no duplicate, no provider, no foreign reorder");
            foreach (var bad in new object[] { null, duplicateId })
            {
                bool failed = false;
                try { RegistrationJournal.Archetypes(new[] { first, bad }, own, true, guid, marker); }
                catch (InvalidOperationException) { failed = true; }
                Assertions.True(failed, "foreign conflict or missing identity");
            }
            object[] live = source;
            try
            {
                RegistrationJournal.Run(() => { }, journal =>
                {
                    journal.Assign(live, v => live = v, ordered);
                    throw new InvalidOperationException("publication failure");
                });
            }
            catch (InvalidOperationException) { }
            Assertions.True(ReferenceEquals(source, live), "exact original array restored on failure");
        }

        internal static void ReloadPreferencePersistsUntilExhausted()
        {
            Assertions.Equal(OrdnanceReloadChoice.Ordinary, OrdnanceReloadPolicy.Decide(true, false, 10),
                "intent off: ordinary, nothing spent");
            Assertions.Equal(OrdnanceReloadChoice.Ordinary, OrdnanceReloadPolicy.Decide(false, true, 10),
                "not a Gun Chemist: ordinary");
            Assertions.Equal(OrdnanceReloadChoice.Infuse, OrdnanceReloadPolicy.Decide(true, true, 1), "armed with a use");
            Assertions.Equal(OrdnanceReloadChoice.OrdinaryIntentExhausted, OrdnanceReloadPolicy.Decide(true, true, 0),
                "armed without a use: ordinary, intent switched off");
            Assertions.False(OrdnanceReloadPolicy.IntentRemainsArmed(OrdnanceReloadChoice.Infuse, 0),
                "the last paid load clears the preference");
            Assertions.True(OrdnanceReloadPolicy.IntentRemainsArmed(OrdnanceReloadChoice.Infuse, 3),
                "a committed infused reload with uses left keeps the preference");
            Assertions.True(OrdnanceReloadPolicy.IntentRemainsArmed(OrdnanceReloadChoice.Infuse, 1),
                "a reload that loaded nothing keeps the armed intent");
            Assertions.False(OrdnanceReloadPolicy.IntentRemainsArmed(OrdnanceReloadChoice.OrdinaryIntentExhausted, 0),
                "an exhausted intent is switched off");
        }

        internal static void DischargeDecisionTable()
        {
            Assertions.Equal(OrdnanceDischargeDecision.Ordinary, OrdnanceDischargePolicy.Decide(false, false, true, false),
                "no infusion: ordinary even after the allowance was used");
            Assertions.Equal(OrdnanceDischargeDecision.LiveDischarge, OrdnanceDischargePolicy.Decide(true, false, false, false),
                "first live discharge this round");
            Assertions.Equal(OrdnanceDischargeDecision.WithheldRoundAllowance,
                OrdnanceDischargePolicy.Decide(true, false, true, false), "second live discharge this round is withheld");
            Assertions.Equal(OrdnanceDischargeDecision.LiveDischarge, OrdnanceDischargePolicy.Decide(true, false, true, true),
                "a Fast Ordnance sequence may repeat");
            Assertions.Equal(OrdnanceDischargeDecision.ExpiredLayerDropped,
                OrdnanceDischargePolicy.Decide(true, true, true, false), "expired layer drops, base round fires");
            Assertions.True(OrdnanceDeliveryPolicy.DeliversDirectPacket(true, false), "hit delivers");
            Assertions.False(OrdnanceDeliveryPolicy.DeliversDirectPacket(false, false), "miss consumes without packet");
            Assertions.False(OrdnanceDeliveryPolicy.DeliversDirectPacket(true, true), "misfire consumes without packet");
        }

        // ---- The two-identical-items proof against the domain service (mission section 4, first proof) ----

        internal static void DeadShotCommitRecovery()
        {
            foreach (string fault in new[] { "reject", "after-remove", "after-marker" })
            {
                var carrier = new MemoryCarrier { RemovalFault = fault };
                var uses = new MemoryUses(12);
                object item = new PistolInstance("Dead Shot");
                var paid = OrdnanceInfusionRecord.Create("absent-creator", 8, 4, 0, 0, 1000.1234567m);
                Load(item, carrier, new OrdnanceInfusionAttachment(carrier, item, paid, uses));
                var shot = OrdnanceInfusionService.Evaluate(carrier, item, 1002, false, false);
                int restored = 0;
                bool marker = false;
                Action restore = () => { restored++; carrier.Attach(item, paid, null); };
                Assertions.Throws<InvalidOperationException>(() =>
                    OrdnanceInfusionService.CommitPaidLayer(carrier, item, shot, restore, () => {
                        marker = true;
                        if (fault == "after-marker") throw new InvalidOperationException(fault);
                    }, () => marker = false), fault);
                Assertions.True(!marker && paid.Equals(carrier.Read(item).Record), fault + " restores the record and marker");
                Assertions.Equal(fault == "reject" ? 0 : 1, restored, "only a removed layer is restored");
                carrier.RemovalFault = null;
                OrdnanceInfusionService.CommitPaidLayer(carrier, item, shot, restore, () => marker = true, () => marker = false);
                Assertions.True(marker && carrier.Read(item).Status == OrdnanceCarrierStatus.Absent, "single retry commits");
                Assertions.Equal(11, uses.Remaining, "the earlier reload stays paid exactly once");
            }
        }

        internal static void TwoIdenticalItemsOnlyTheInfusedOneDeliversOnce()
        {
            var carrier = new MemoryCarrier();
            var uses = new MemoryUses(12);
            object ordinary = new PistolInstance("Battered Pistol");
            object infused = new PistolInstance("Battered Pistol");
            // Load the ordinary one normally; infuse only the other.
            Load(ordinary, carrier, null);
            OrdnanceInfusionRecord record = OrdnanceInfusionRecord.Create("chemist", 8, 4, 0, 0, 1000);
            FirearmReloadResult infusedLoad = Load(infused, carrier, new OrdnanceInfusionAttachment(carrier, infused, record, uses));
            Assertions.True(infusedLoad.Succeeded && infusedLoad.AttachmentCommitted, "infused reload committed");
            Assertions.Equal(11, uses.Remaining, "exactly one use spent");
            Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(ordinary).Status, "ordinary item has no layer");

            // Fire the ordinary one first: no live discharge, no change to the infused item.
            OrdnanceDischargeEvaluation first = OrdnanceInfusionService.Evaluate(carrier, ordinary, 1003, false, false);
            Assertions.Equal(OrdnanceDischargeDecision.Ordinary, first.Decision, "ordinary item fires ordinary");
            Assertions.True(OrdnanceInfusionService.CommitFiredShot(carrier, ordinary, first) == null, "no snapshot");
            Assertions.Equal(OrdnanceCarrierStatus.Present, carrier.Read(infused).Status, "infused item untouched");

            // Fire the infused one: exactly one snapshot with the creator's values, then the layer is gone.
            OrdnanceDischargeEvaluation second = OrdnanceInfusionService.Evaluate(carrier, infused, 1006, false, false);
            Assertions.Equal(OrdnanceDischargeDecision.LiveDischarge, second.Decision, "infused item fires live");
            OrdnanceInfusionRecord snapshot = OrdnanceInfusionService.CommitFiredShot(carrier, infused, second);
            Assertions.True(record.Equals(snapshot), "the attack holds the exact record");
            Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(infused).Status, "layer cleared once");
            OrdnanceDischargeEvaluation again = OrdnanceInfusionService.Evaluate(carrier, infused, 1007, true, false);
            Assertions.Equal(OrdnanceDischargeDecision.Ordinary, again.Decision, "no second delivery from the same item");
        }

        internal static void ReverseOrderAndTransferKeepTheLayerOnTheItem()
        {
            var carrier = new MemoryCarrier();
            var uses = new MemoryUses(3);
            object a = new PistolInstance("Battered Pistol");
            object b = new PistolInstance("Battered Pistol");
            OrdnanceInfusionRecord record = OrdnanceInfusionRecord.Create("chemist", 1, 3, 0, 0, 50);
            Load(a, carrier, new OrdnanceInfusionAttachment(carrier, a, record, uses));
            Load(b, carrier, null);
            // "Transfer": the record belongs to the item, so a different wielder sees the same record and creator values.
            OrdnanceDischargeEvaluation fromA = OrdnanceInfusionService.Evaluate(carrier, a, 55, false, false);
            Assertions.Equal(OrdnanceDischargeDecision.LiveDischarge, fromA.Decision, "infused fired first");
            Assertions.Equal("chemist", fromA.Read.Record.CreatorId, "creator values travel with the item");
            OrdnanceInfusionService.CommitFiredShot(carrier, a, fromA);
            Assertions.Equal(OrdnanceDischargeDecision.Ordinary,
                OrdnanceInfusionService.Evaluate(carrier, b, 56, true, false).Decision, "the other item stays ordinary");
        }

        internal static void ExpiredInfusionDropsOnlyTheLayer()
        {
            var carrier = new MemoryCarrier();
            var uses = new MemoryUses(2);
            object item = new PistolInstance("Pistol");
            OrdnanceInfusionRecord record = OrdnanceInfusionRecord.Create("chemist", 2, 1, 0, 0, 0);
            Load(item, carrier, new OrdnanceInfusionAttachment(carrier, item, record, uses));
            OrdnanceDischargeEvaluation partial = OrdnanceInfusionService.Evaluate(carrier, item, 11, false, false);
            Assertions.Equal(OrdnanceDischargeDecision.LiveDischarge, partial.Decision, "partially elapsed is still live");
            OrdnanceDischargeEvaluation late = OrdnanceInfusionService.Evaluate(carrier, item, 12, false, false);
            Assertions.Equal(OrdnanceDischargeDecision.ExpiredLayerDropped, late.Decision, "expired at its end");
            Assertions.True(OrdnanceInfusionService.CommitFiredShot(carrier, item, late) == null, "no snapshot when expired");
            Assertions.Equal(1, uses.Remaining, "no refund on expiry");
            Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(item).Status, "layer dropped");
        }

        internal static void WithheldShotKeepsTheLayer()
        {
            var carrier = new MemoryCarrier();
            object item = new PistolInstance("Pistol");
            Load(item, carrier, new OrdnanceInfusionAttachment(carrier, item,
                OrdnanceInfusionRecord.Create("chemist", 4, 2, 0, 0, 0), new MemoryUses(5)));
            OrdnanceDischargeEvaluation held = OrdnanceInfusionService.Evaluate(carrier, item, 1, true, false);
            Assertions.Equal(OrdnanceDischargeDecision.WithheldRoundAllowance, held.Decision, "withheld");
            Assertions.Throws<InvalidOperationException>(() => OrdnanceInfusionService.CommitFiredShot(carrier, item, held),
                "a withheld shot never commits");
            Assertions.Equal(OrdnanceCarrierStatus.Present, carrier.Read(item).Status, "layer preserved for a legal round");
        }

        internal static void InvalidMetadataPreservesTheBaseLoadAndDropsOnce()
        {
            var carrier = new MemoryCarrier();
            object item = new PistolInstance("Pistol");
            carrier.Corrupt(item);
            OrdnanceDischargeEvaluation evaluation = OrdnanceInfusionService.Evaluate(carrier, item, 0, false, false);
            Assertions.Equal(OrdnanceDischargeDecision.Ordinary, evaluation.Decision, "invalid layer fires as ordinary");
            Assertions.True(evaluation.InvalidMetadata, "flagged for one log line");
            OrdnanceInfusionService.CommitFiredShot(carrier, item, evaluation);
            Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(item).Status, "invalid layer dropped");
        }

        internal static void StaleLayerIsDroppedBeforeAnyLoad()
        {
            var carrier = new MemoryCarrier();
            object item = new PistolInstance("Pistol");
            carrier.Attach(item, OrdnanceInfusionRecord.Create("chemist", 1, 0, 0, 0, 0), null);
            Assertions.False(OrdnanceInfusionService.DropStaleLayerBeforeLoad(carrier, item, false),
                "a loaded item's layer is never touched by this guard");
            Assertions.True(OrdnanceInfusionService.DropStaleLayerBeforeLoad(carrier, item, true),
                "an empty item's leftover layer is dropped before an ordinary load could inherit it");
            Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(item).Status, "dropped");
        }

        // ---- Transaction atomicity ----

        internal static void AttachmentFailureRestoresEverything()
        {
            var carrier = new MemoryCarrier { FailAttach = true };
            var uses = new MemoryUses(4);
            var inventory = new Inventory(5, 5);
            object item = new PistolInstance("Pistol");
            var store = new StateStore(FirearmState.CreateEmpty());
            FirearmReloadTransactionException failure = Assertions.Throws<FirearmReloadTransactionException>(() =>
                new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                    FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                    ReloadAmmunitionProfileCatalog.LooseBasic, 1,
                    new OrdnanceInfusionAttachment(carrier, item,
                        OrdnanceInfusionRecord.Create("c", 3, 2, 0, 0, 0), uses)),
                "an attachment failure fails the reload");
            Assertions.True(failure.RollbackSucceeded, "rollback verified");
            Assertions.Equal(FirearmState.CreateEmpty(), store.Read(), "item not loaded");
            Assertions.Equal(5, inventory.Count(ReloadInventoryComponent.BlackPowderCharge), "powder restored");
            Assertions.Equal(5, inventory.Count(ReloadInventoryComponent.LeadBall), "ball restored");
            Assertions.Equal(4, uses.Remaining, "use restored");
            Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(item).Status, "no layer left");
        }

        internal static void RefusedAttachmentAndRejectedReloadSpendNothing()
        {
            var carrier = new MemoryCarrier();
            object item = new PistolInstance("Pistol");
            var empty = new MemoryUses(0);
            var inventory = new Inventory(5, 5);
            var store = new StateStore(FirearmState.CreateEmpty());
            FirearmReloadResult refused = new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                ReloadAmmunitionProfileCatalog.LooseBasic, 1,
                new OrdnanceInfusionAttachment(carrier, item, OrdnanceInfusionRecord.Create("c", 1, 1, 0, 0, 0), empty));
            Assertions.Equal(FirearmReloadStatus.AttachmentRefused, refused.Status, "no use: refused before any write");
            Assertions.Equal(5, inventory.Count(ReloadInventoryComponent.LeadBall), "nothing debited");
            Assertions.Equal(FirearmState.CreateEmpty(), store.Read(), "nothing loaded");

            var uses = new MemoryUses(3);
            var noBalls = new Inventory(5, 0);
            var attachment = new CountingAttachment(new OrdnanceInfusionAttachment(carrier, item,
                OrdnanceInfusionRecord.Create("c", 1, 1, 0, 0, 0), uses));
            FirearmReloadResult rejected = new FirearmReloadTransactionService().TryReloadRounds(store, noBalls,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                ReloadAmmunitionProfileCatalog.LooseBasic, 1, attachment);
            Assertions.Equal(FirearmReloadStatus.InsufficientLeadBall, rejected.Status, "missing ammunition rejects first");
            Assertions.Equal(0, attachment.Commits, "the attachment never commits on a rejected reload");
            Assertions.Equal(3, uses.Remaining, "no use spent");
        }

        internal static void AttachmentThatTouchesTheLoadIsRejected()
        {
            var inventory = new Inventory(5, 5);
            var store = new StateStore(FirearmState.CreateEmpty());
            var meddler = new MeddlingAttachment(store);
            Assertions.Throws<FirearmReloadTransactionException>(() =>
                new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                    FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                    ReloadAmmunitionProfileCatalog.LooseBasic, 1, meddler),
                "an attachment may not change the base load");
            Assertions.True(meddler.RolledBack, "its own rollback ran");
            Assertions.Equal(5, inventory.Count(ReloadInventoryComponent.LeadBall), "inventory restored");
        }

        internal static void OrdinaryReloadIsUnchangedWithoutAnAttachment()
        {
            var inventory = new Inventory(2, 2);
            var store = new StateStore(FirearmState.CreateEmpty());
            FirearmReloadResult result = new FirearmReloadTransactionService().TryReloadRounds(store, inventory,
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                ReloadAmmunitionProfileCatalog.LooseBasic, 1);
            Assertions.True(result.Succeeded && !result.AttachmentCommitted, "ordinary reload, no attachment");
            Assertions.Equal(1, inventory.Count(ReloadInventoryComponent.LeadBall), "one ball");
        }

        // ---- Fixtures ----

        private static FirearmReloadResult Load(object item, MemoryCarrier carrier, IFirearmReloadAttachment attachment)
        {
            var store = new StateStore(FirearmState.CreateEmpty());
            OrdnanceInfusionService.DropStaleLayerBeforeLoad(carrier, item, true);
            return new FirearmReloadTransactionService().TryReloadRounds(store, new Inventory(10, 10),
                FirearmStateRules.CreateForDefinition(FirearmDefinitions.CreateEarlyPistol()),
                ReloadAmmunitionProfileCatalog.LooseBasic, 1, attachment);
        }

        /// <summary>Two instances with identical fields: only reference identity tells them apart.</summary>
        private sealed class PistolInstance
        {
            internal PistolInstance(string blueprint) { Blueprint = blueprint; }
            internal string Blueprint { get; private set; }
            public override bool Equals(object obj) { var other = obj as PistolInstance; return other != null && other.Blueprint == Blueprint; }
            public override int GetHashCode() { return Blueprint.GetHashCode(); }
        }

        internal static void PaidLayerFollowsAReplacedFirearm()
        {
            var carrier = new MemoryCarrier();
            OrdnanceInfusionRecord paid = OrdnanceInfusionRecord.Create("creator", 5, 4, 0, 0, 100m);
            object source = new object(), result = new object();
            carrier.Attach(source, paid, null);
            int copies = 0;
            Action copy = () => { copies++; carrier.Attach(result, paid, null); };
            Assertions.True(OrdnanceInfusionService.TransferPaidLayer(carrier, source, result, 110m, copy) &&
                paid.Equals(carrier.Read(result).Record), "The live paid round did not keep its record and deadline.");
            Assertions.True(OrdnanceInfusionService.TransferPaidLayer(carrier, source, result, 110m, copy) && copies == 1,
                "An equal layer that was already moved was written twice.");

            object late = new object();
            Assertions.False(OrdnanceInfusionService.TransferPaidLayer(carrier, source, late, paid.ExpirySeconds,
                () => carrier.Attach(late, paid, null)), "An expired infusion was revived.");
            Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(late).Status, "An expired layer reached the result.");
            Assertions.False(OrdnanceInfusionService.TransferPaidLayer(carrier, new object(), late, 110m, copy),
                "A plain round gained an infusion.");

            object other = new object();
            carrier.Attach(other, OrdnanceInfusionRecord.Create("another", 5, 4, 0, 0, 100m), null);
            Assertions.Throws<InvalidOperationException>(() => OrdnanceInfusionService.TransferPaidLayer(carrier, source,
                other, 110m, copy), "A contradictory layer on the result was accepted.");
            object damaged = new object(), untouched = new object();
            carrier.Attach(damaged, paid, null);
            carrier.Corrupt(damaged);
            Assertions.Throws<InvalidOperationException>(() => OrdnanceInfusionService.TransferPaidLayer(carrier, damaged,
                untouched, 110m, copy), "An unreadable paid layer was dropped in silence.");
            Assertions.Equal(OrdnanceCarrierStatus.Absent, carrier.Read(untouched).Status, "A refused layer was written.");

            object silent = new object();
            Assertions.Throws<InvalidOperationException>(() => OrdnanceInfusionService.TransferPaidLayer(carrier, source,
                silent, 110m, () => { }), "A copy that never arrived was reported as moved.");
        }

        private sealed class MemoryCarrier : IOrdnanceInfusionCarrier
        {
            private readonly ConditionalWeakTable<object, int[]> _slots = new ConditionalWeakTable<object, int[]>();
            private readonly ConditionalWeakTable<object, string> _creators = new ConditionalWeakTable<object, string>();
            internal bool FailAttach { get; set; }

            public OrdnanceCarrierRead Read(object item)
            {
                int[] slots;
                if (!_slots.TryGetValue(item, out slots)) return OrdnanceCarrierRead.Absent;
                string creator;
                _creators.TryGetValue(item, out creator);
                string rejection;
                OrdnanceInfusionRecord record = OrdnanceInfusionRecordCodec.TryDecode(creator, slots, out rejection);
                return record == null ? OrdnanceCarrierRead.Invalid(rejection) : OrdnanceCarrierRead.Present(record);
            }

            public void Attach(object item, OrdnanceInfusionRecord record, object creator)
            {
                if (FailAttach) throw new InvalidOperationException("synthetic attach failure");
                _slots.Remove(item); _creators.Remove(item);
                _slots.Add(item, OrdnanceInfusionRecordCodec.Encode(record));
                _creators.Add(item, record.CreatorId);
            }

            internal string RemovalFault;
            public void Remove(object item)
            {
                if (RemovalFault == "reject") return;
                _slots.Remove(item);
                _creators.Remove(item);
                if (RemovalFault == "after-remove") throw new InvalidOperationException(RemovalFault);
            }

            internal void Corrupt(object item) { _slots.Remove(item); _slots.Add(item, new int[] { 1, 2 }); }
        }

        private sealed class MemoryUses : IOrdnanceUses
        {
            internal MemoryUses(int remaining) { Remaining = remaining; }
            public int Remaining { get; private set; }
            public void Spend(int amount) { if (amount > Remaining) throw new InvalidOperationException(); Remaining -= amount; }
            public void Restore(int amount) { Remaining += amount; }
        }

        private sealed class CountingAttachment : IFirearmReloadAttachment
        {
            private readonly IFirearmReloadAttachment _inner;
            internal CountingAttachment(IFirearmReloadAttachment inner) { _inner = inner; }
            internal int Commits { get; private set; }
            public string Validate() { return _inner.Validate(); }
            public void Commit() { Commits++; _inner.Commit(); }
            public void Rollback() { _inner.Rollback(); }
        }

        private sealed class MeddlingAttachment : IFirearmReloadAttachment
        {
            private readonly StateStore _store;
            internal MeddlingAttachment(StateStore store) { _store = store; }
            internal bool RolledBack { get; private set; }
            public string Validate() { return null; }
            public void Commit() { _store.Force(FirearmState.CreateEmpty()); }
            public void Rollback() { RolledBack = true; }
        }

        private sealed class Inventory : IReloadAmmunitionInventory
        {
            private readonly int[] _counts = new int[6];
            internal Inventory(int powder, int balls) { _counts[1] = powder; _counts[2] = balls; }
            internal Inventory(int powder, int balls, int paper, int flare, int dragonsBreath)
            { _counts[1] = powder; _counts[2] = balls; _counts[3] = paper; _counts[4] = flare; _counts[5] = dragonsBreath; }
            public int Count(ReloadInventoryComponent component) { return _counts[(int)component]; }
            public void Add(ReloadInventoryComponent component, int amount) { _counts[(int)component] += amount; }
            public void Remove(ReloadInventoryComponent component, int amount)
            { if (_counts[(int)component] < amount) throw new InvalidOperationException(); _counts[(int)component] -= amount; }
        }

        private sealed class StateStore : IFirearmReloadStateStore
        {
            private FirearmState _state;
            internal StateStore(FirearmState state) { _state = state; }
            public FirearmState Read() { return _state; }
            public void Replace(FirearmState expectedCurrent, FirearmState replacement)
            {
                if (_state != expectedCurrent) throw new InvalidOperationException("stale state");
                _state = replacement;
            }
            internal void Force(FirearmState state) { _state = state; }
        }
    }
}
