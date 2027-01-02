using System;
using System.Collections.Generic;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.Firing
{
    // Presentation only. A missing plan here means class permission was denied
    // before planning. Never infer an item's present condition from its next reload.
    internal static class AttackPreviewText
    {
        // A denied firearm does not remove earned non-firearm entries. Single
        // execution can select only one of them, even with several natural attacks.
        internal static int Denied<T>(IList<T> order, ICollection<T> firearms, bool single,
            string main, string off, Func<string, string> translate, out string label)
        {
            int count = 0;
            foreach (var entry in order)
            {
                if (firearms.Contains(entry)) continue;
                count++;
                if (single) break;
            }
            label = Format(count, count > 0, main, off, Limit(null, count > 0, false, false, null), translate);
            return count;
        }

        internal static string Limit(DualFirearmAttackPlan plan, bool otherWhenDenied,
            bool mainWrecked, bool offWrecked, string handReason)
        {
            if (plan == null) return otherWhenDenied ? "Other attack only." :
                AutomaticAttackPolicy.OrderRefusal(false, false);
            if (plan.AvailableCount > 0)
            {
                bool onlyOther = true;
                foreach (var source in plan.Sources)
                    if (source != PlannedShotSource.Other && source != PlannedShotSource.Contingent)
                        onlyOther = false;
                if (onlyOther) return "Other attack only.";
            }
            switch (plan.Limit)
            {
                case AttackLimit.Unusable:
                    if (mainWrecked && offWrecked) return "Both pistols are Wrecked.";
                    if (plan.LimitedHand == PlannedAttackHand.Secondary ? offWrecked : mainWrecked)
                        return AutomaticAttackPolicy.Refusal(EmptyFirearmCommandDisposition.RejectWrecked);
                    break;
                case AttackLimit.Paid: return "One infused shot per round.";
                case AttackLimit.Supply: return "No ammunition left.";
                case AttackLimit.Lightning: return "No further free reloads.";
            }
            return handReason ?? "Reload unavailable.";
        }

        // A rejected plan keeps its nominal action. A reload the weapon cannot
        // take has no cost and no free use, so it reads Unavailable.
        internal static string NextReloadCost(bool available, EffectiveReloadAction action, bool lightning,
            Func<string, string> translate)
        {
            if (!available || action == EffectiveReloadAction.Unknown) return translate("Unavailable");
            string cost = action == EffectiveReloadAction.FullRound ? "Full round" : action.ToString();
            return lightning && action != EffectiveReloadAction.Free ?
                translate("Free once") + " (" + translate(cost) + ")" : translate(cost);
        }

        // Reload Firearm advice about the next cartridge: only for a reload this
        // weapon can take, with Dispelling armed and a purchase actually forecast.
        internal static bool PromisesReloadAdvice(bool available, bool dragonsBreathNext, bool dispellingArmed,
            bool nextReloadBuys)
        {
            return available && dragonsBreathNext && dispellingArmed && nextReloadBuys;
        }

        internal static string Format(int count, bool mixed, string main, string off, string reason,
            Func<string, string> translate)
        {
            var heading = count == 1 ? translate(mixed ? "1 attack" : "1 shot") : "×" + count;
            return heading + " · " + (off == null ? "" : translate("Main hand") + " · ") + main +
                (off == null ? "" : "\n" + translate("Off hand") + " · " + off) +
                (reason == null ? "" : "\n" + translate(reason));
        }
    }

    internal enum PlannedAttackHand
    {
        Primary = 0,
        Secondary = 1,
        Other = 2
    }

    /// <summary>Where a kept attack's round is expected to come from when the command is planned.</summary>
    internal enum PlannedShotSource
    {
        /// <summary>Not a pistol attack (another limb); kept as planned.</summary>
        Other = 0,
        /// <summary>A round already in that pistol's chamber.</summary>
        Loaded = 1,
        /// <summary>A legal free reload of that pistol before the shot (one shared ammunition unit).</summary>
        FreeReload = 2,
        /// <summary>The unit's once-per-round free Lightning Reload of that pistol (one shared ammunition unit).</summary>
        LightningReload = 3,
        /// <summary>
        /// Not affordable when planned, but its pistol has a reload route: kept so ammunition a predicted reload never
        /// spent (a misfire, a skipped shot) can still supply it at its own start.
        /// </summary>
        Contingent = 4
    }

    /// <summary>
    /// What one held pistol can draw on for a new command: rounds in its chamber; whether it can be used at all (not
    /// Wrecked, not held back after a misfire without a valid new order); whether a legal free reload of it could be
    /// available during the sequence (Reload Firearm auto-use, a Free effective reload, a legally obtained hand; grit the
    /// unit can regain during the sequence counts); and whether a free Lightning Reload could load it.
    /// </summary>
    internal struct HandResources
    {
        internal HandResources(int loadedRounds, bool usable, bool freeReload, bool lightningEligible,
            bool freeAfterGrit = false, bool lightningAfterGrit = false)
        {
            if (loadedRounds < 0) throw new ArgumentOutOfRangeException("loadedRounds");
            LoadedRounds = loadedRounds;
            Usable = usable;
            FreeReload = freeReload;
            LightningEligible = lightningEligible;
            FreeAfterGrit = freeAfterGrit;
            LightningAfterGrit = lightningAfterGrit;
        }

        internal int LoadedRounds { get; private set; }
        internal bool Usable { get; private set; }
        internal bool FreeReload { get; private set; }
        internal bool LightningEligible { get; private set; }
        internal bool FreeAfterGrit { get; private set; }
        internal bool LightningAfterGrit { get; private set; }

        /// <summary>True when this pistol could make at least one shot with the shared ammunition and Lightning allowance given.</summary>
        internal bool CanShoot(int sharedReloads, bool lightningAvailable)
        {
            if (!Usable) return false;
            if (LoadedRounds > 0) return true;
            if (sharedReloads <= 0) return false;
            return FreeReload || (lightningAvailable && LightningEligible);
        }
    }

    // Copied for one prospective command. A caller must supply the actual
    // layers and wielder state. Only the simulated balance is consumed here.
    internal struct OrdnanceBudget
    {
        internal bool PrimaryPaid, SecondaryPaid, AllowanceSpent, Repeat, Fast, Purchased;
        // The round that follows in a double-barreled firearm has an infusion of its own.
        internal bool PrimarySecondPaid, SecondarySecondPaid;
        internal InfusionMode Mode;
        internal int Uses;

        internal OrdnanceBudget(bool primaryPaid, bool secondaryPaid, bool allowanceSpent,
            bool fast, bool repeat, InfusionMode mode, int uses, bool purchased = false)
        {
            PrimaryPaid = primaryPaid;
            SecondaryPaid = secondaryPaid;
            PrimarySecondPaid = SecondarySecondPaid = false;
            AllowanceSpent = allowanceSpent;
            Fast = fast;
            Repeat = fast && repeat;
            Mode = mode;
            Uses = uses;
            Purchased = purchased;
        }

        internal bool Buy(int ordinal)
        {
            if (Uses <= 0 || !InfuseFullAttackPolicy.ShouldBuy(Mode, AttackReloadStep.Purpose(ordinal),
                Fast, true, Purchased)) return false;
            Purchased = true;
            Uses--;
            return true;
        }

        // Presentation only. The struct is passed by value, so the forecast
        // spends nothing. Purchase is independent of permission to fire.
        internal static bool NextReloadBuys(OrdnanceBudget copy)
        {
            return copy.Buy(0);
        }

        // Run on a speculative copy. An opening reload can pay even when
        // the wielder has to wait before discharging the resulting round.
        internal bool TryShot(bool primary, bool loaded, int ordinal)
        {
            if (loaded) return Discharge(primary ? PrimaryPaid : SecondaryPaid);
            return Discharge(Buy(ordinal));
        }

        internal bool Discharge(bool paid)
        {
            if (!paid) return true;
            if (AllowanceSpent && !Repeat) return false;
            Repeat = Fast;
            AllowanceSpent = true;
            return true;
        }
    }

    internal sealed class AttackReloadStep
    {
        private readonly object _command, _item, _target, _slot;
        private readonly int _ordinal;

        internal AttackReloadStep(object command, object item, object target, object slot, int ordinal)
        {
            _command = command;
            _item = item;
            _target = target;
            _slot = slot;
            _ordinal = ordinal;
        }

        internal static ReloadOccasion Purpose(int ordinal)
        {
            return ordinal == 0 ? ReloadOccasion.Opening : ReloadOccasion.Inline;
        }

        internal ReloadOccasion Occasion { get { return Purpose(_ordinal); } }

        // Selection belongs to the engine. Once a particular step is prepared,
        // its release (and any intervening reload) is bound to that target.
        internal static bool MayResolve(object prepared, object actual, bool legal)
        {
            return legal && prepared != null && ReferenceEquals(prepared, actual);
        }

        internal bool Matches(object command, object item, object target, object slot, int ordinal,
            bool commandLive, bool targetValid, bool eligible)
        {
            return commandLive && eligible && command != null && item != null &&
                slot != null && ordinal >= 0 && _ordinal == ordinal &&
                ReferenceEquals(_command, command) && ReferenceEquals(_item, item) &&
                MayResolve(_target, target, targetValid) && ReferenceEquals(_slot, slot);
        }
    }

    internal enum AttackLimit { None, Unusable, Paid, Reload, Supply, Lightning }

    internal enum ReactionStep { Wait, Stop, Continue, Replan }

    internal static class ReactionBoundary
    {
        // Cancelling the demand never releases a reaction already reserved by the engine.
        internal static ReactionStep Next(bool cancelled, bool resolved, bool authorizes, bool withinTime, bool canAct)
        {
            if (!canAct || !withinTime) return ReactionStep.Stop;
            if (!resolved) return ReactionStep.Wait;
            if (!authorizes) return ReactionStep.Stop;
            return cancelled ? ReactionStep.Replan : ReactionStep.Continue;
        }
    }

    internal sealed class DualFirearmAttackPlan
    {
        internal DualFirearmAttackPlan(IList<int> kept, IList<PlannedShotSource> sources, bool offHandAttackClaimed,
            PlannedAttackHand? lightningHand)
        {
            if (kept == null) throw new ArgumentNullException("kept");
            if (sources == null || sources.Count != kept.Count) throw new ArgumentException("One source per kept attack.", "sources");
            Kept = new List<int>(kept).AsReadOnly();
            Sources = new List<PlannedShotSource>(sources).AsReadOnly();
            OffHandAttackClaimed = offHandAttackClaimed;
            LightningHand = lightningHand;
        }

        /// <summary>Indices into the native attack list, in native order. Never reordered or reassigned.</summary>
        internal IReadOnlyList<int> Kept { get; private set; }

        /// <summary>The expected round source of each kept attack, parallel to <see cref="Kept"/>.</summary>
        internal IReadOnlyList<PlannedShotSource> Sources { get; private set; }

        /// <summary>
        /// True when the kept attacks include an off-hand attack: the two-weapon penalties the native command planned then
        /// apply to every kept attack, as declared. False when no off-hand attack remains, so none apply.
        /// </summary>
        internal bool OffHandAttackClaimed { get; private set; }

        /// <summary>The pistol the shared Lightning Reload is planned for, if any.</summary>
        internal PlannedAttackHand? LightningHand { get; private set; }

        // Contingent entries allow a reaction to change stock. They are not promised in the UI.
        internal AttackLimit Limit;
        internal PlannedAttackHand LimitedHand;
        internal bool TwoWeaponPenalty { get { return OffHandAttackClaimed; } }
        internal int NewUses;
        internal int SuppliesSpent;
        internal bool CanRecoverLater;
        internal bool Downgrade { get { return AvailableCount == 1 && !CanRecoverLater; } }

        internal int AvailableCount
        {
            get
            {
                int count = 0;
                foreach (var source in Sources) if (source != PlannedShotSource.Contingent) count++;
                return count;
            }
        }

        internal bool HasAttack { get { return Kept.Count > 0; } }
    }

    /// <summary>
    /// Pure planning over a native full-attack list for a unit holding two pistols. Each scheduled attack is kept, with
    /// its native hand, item and penalty, when its pistol could make it: from its own chamber, else from a legal free
    /// reload, else from the shared once-per-round Lightning Reload, with every reload drawing on one finite shared
    /// ammunition supply in schedule order. An attack no source could ever supply is removed, so no empty pistol is
    /// animated firing. It never promotes, reorders or transfers an attack to the other hand. Each kept attack is checked
    /// again at its own start against the live state (the plan only bounds what can be attempted).
    /// </summary>
    internal static class DualFirearmAttackPlanPolicy
    {
        internal static DualFirearmAttackPlan PlanFullAttack(
            IList<PlannedAttackHand> hands,
            HandResources primary,
            HandResources secondary,
            int sharedReloads,
            bool lightningAvailable, OrdnanceBudget budget)
        {
            int initialUses = budget.Uses, ordinal = 0;
            bool earlierShot = false;
            bool canRecover = false;
            AttackLimit limit = AttackLimit.None;
            PlannedAttackHand limitedHand = PlannedAttackHand.Other;
            if (hands == null) throw new ArgumentNullException("hands");
            if (sharedReloads < 0) throw new ArgumentOutOfRangeException("sharedReloads");
            var kept = new List<int>();
            var sources = new List<PlannedShotSource>();
            int primaryLoaded = primary.LoadedRounds, secondaryLoaded = secondary.LoadedRounds;
            int reloads = sharedReloads;
            bool lightning = lightningAvailable;
            bool lightningSpent = false;
            PlannedAttackHand? lightningHand = null;
            bool offHand = false;
            for (int index = 0; index < hands.Count; index++)
            {
                PlannedAttackHand hand = hands[index];
                if (hand == PlannedAttackHand.Other)
                {
                    kept.Add(index);
                    sources.Add(PlannedShotSource.Other);
                    ordinal++;
                    continue;
                }
                if (hand != PlannedAttackHand.Primary && hand != PlannedAttackHand.Secondary)
                    throw new ArgumentOutOfRangeException("hands");
                bool isPrimary = hand == PlannedAttackHand.Primary;
                HandResources resources = isPrimary ? primary : secondary;
                bool loaded = (isPrimary ? primaryLoaded : secondaryLoaded) > 0;
                // Test both the load and the shot before reserving anything.
                // A real paid preparation may be held for a later round.
                var proposed = budget;
                bool canReload = !loaded && reloads > 0 &&
                    (resources.FreeReload || (lightning && resources.LightningEligible));
                if (!resources.Usable || (loaded || canReload) && !proposed.TryShot(isPrimary, loaded, ordinal))
                {
                    if (limit == AttackLimit.None)
                    {
                        limit = resources.Usable ? AttackLimit.Paid : AttackLimit.Unusable;
                        limitedHand = hand;
                    }
                    continue;
                }
                PlannedShotSource? source = null;
                if (isPrimary && primaryLoaded > 0) { primaryLoaded--; source = PlannedShotSource.Loaded; }
                else if (!isPrimary && secondaryLoaded > 0) { secondaryLoaded--; source = PlannedShotSource.Loaded; }
                else if (resources.FreeReload && reloads > 0) { reloads--; source = PlannedShotSource.FreeReload; }
                else if (lightning && resources.LightningEligible && reloads > 0)
                {
                    reloads--;
                    lightning = false;
                    lightningSpent = true;
                    lightningHand = hand;
                    source = PlannedShotSource.LightningReload;
                }
                if (!source.HasValue)
                {
                    if (limit == AttackLimit.None)
                    {
                        limit = !(resources.FreeReload || resources.LightningEligible) ? AttackLimit.Reload :
                            reloads == 0 ? AttackLimit.Supply : AttackLimit.Lightning;
                        limitedHand = hand;
                    }
                    // Recovery is possible only after an actual opportunity. Retain
                    // that later slot for the live check without reserving stock,
                    // allowance or Lightning, or promising a shot on the cursor.
                    bool regain = earlierShot && reloads > 0 &&
                        (resources.FreeAfterGrit || (!lightningSpent && resources.LightningAfterGrit));
                    canRecover |= regain;
                    if (regain && !isPrimary) offHand = true;
                    if (regain || resources.FreeReload || resources.LightningEligible)
                    {
                        kept.Add(index);
                        sources.Add(PlannedShotSource.Contingent);
                    }
                    continue;
                }
                kept.Add(index);
                if (loaded)
                {
                    if (isPrimary)
                    {
                        proposed.PrimaryPaid = proposed.PrimarySecondPaid;
                        proposed.PrimarySecondPaid = false;
                    }
                    else
                    {
                        proposed.SecondaryPaid = proposed.SecondarySecondPaid;
                        proposed.SecondarySecondPaid = false;
                    }
                }
                budget = proposed;
                ordinal++;
                earlierShot = true;
                sources.Add(source.Value);
                if (!isPrimary) offHand = true;
            }

            // Only a scheduled off-hand opportunity can claim the native penalty.
            if (!offHand)
            {
                for (int i = kept.Count - 1; i >= 0; i--)
                    if (sources[i] == PlannedShotSource.Contingent && hands[kept[i]] == PlannedAttackHand.Secondary)
                    {
                        kept.RemoveAt(i);
                        sources.RemoveAt(i);
                    }
            }
            bool anyAffordable = false;
            foreach (PlannedShotSource source in sources)
                if (source != PlannedShotSource.Contingent && source != PlannedShotSource.Other) anyAffordable = true;
            if (!anyAffordable)
            {
                // No pistol shot is affordable: the contingent pistol slots go, but an attack that uses neither pistol
                // (another limb) keeps its place.
                for (int i = kept.Count - 1; i >= 0; i--)
                    if (sources[i] != PlannedShotSource.Other)
                    {
                        kept.RemoveAt(i);
                        sources.RemoveAt(i);
                    }
            }

            return new DualFirearmAttackPlan(kept, sources, offHand, lightningHand)
            {
                CanRecoverLater = canRecover,
                Limit = limit, LimitedHand = limitedHand,
                NewUses = initialUses - budget.Uses, SuppliesSpent = sharedReloads - reloads
            };
        }

        /// <summary>
        /// A native single attack uses the primary hand when it can attack. With two pistols, the attack is made with a
        /// pistol that could actually fire (its chamber, a legal free reload, or the shared free Lightning Reload): the
        /// primary when it can, otherwise the off-hand pistol. Null when neither can.
        /// </summary>
        internal static PlannedAttackHand? SelectSingleAttack(HandResources primary, HandResources secondary,
            int sharedReloads, bool lightningAvailable, OrdnanceBudget budget)
        {
            // The rejected primary must leave every resource available to
            // the secondary, including Basic's first purchase and Lightning.
            var trial = budget;
            if (primary.CanShoot(sharedReloads, lightningAvailable) &&
                trial.TryShot(true, primary.LoadedRounds > 0, 0)) return PlannedAttackHand.Primary;
            if (secondary.CanShoot(sharedReloads, lightningAvailable) &&
                budget.TryShot(false, secondary.LoadedRounds > 0, 0)) return PlannedAttackHand.Secondary;
            return null;
        }
    }
}
