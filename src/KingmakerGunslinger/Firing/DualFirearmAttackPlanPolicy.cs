using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Firing
{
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
        internal HandResources(int loadedRounds, bool usable, bool freeReload, bool lightningEligible)
        {
            if (loadedRounds < 0) throw new ArgumentOutOfRangeException("loadedRounds");
            LoadedRounds = loadedRounds;
            Usable = usable;
            FreeReload = freeReload;
            LightningEligible = lightningEligible;
        }

        internal int LoadedRounds { get; private set; }
        internal bool Usable { get; private set; }
        internal bool FreeReload { get; private set; }
        internal bool LightningEligible { get; private set; }

        /// <summary>True when this pistol could make at least one shot with the shared ammunition and Lightning allowance given.</summary>
        internal bool CanShoot(int sharedReloads, bool lightningAvailable)
        {
            if (!Usable) return false;
            if (LoadedRounds > 0) return true;
            if (sharedReloads <= 0) return false;
            return FreeReload || (lightningAvailable && LightningEligible);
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
            bool lightningAvailable, bool primaryPaid = false, bool secondaryPaid = false, bool canRepeat = false)
        {
            bool firedPaid = false;
            if (hands == null) throw new ArgumentNullException("hands");
            if (sharedReloads < 0) throw new ArgumentOutOfRangeException("sharedReloads");
            var kept = new List<int>();
            var sources = new List<PlannedShotSource>();
            int primaryLoaded = primary.LoadedRounds, secondaryLoaded = secondary.LoadedRounds;
            int reloads = sharedReloads;
            bool lightning = lightningAvailable;
            PlannedAttackHand? lightningHand = null;
            bool offHand = false;
            for (int index = 0; index < hands.Count; index++)
            {
                PlannedAttackHand hand = hands[index];
                if (hand == PlannedAttackHand.Other)
                {
                    kept.Add(index);
                    sources.Add(PlannedShotSource.Other);
                    continue;
                }
                if (hand != PlannedAttackHand.Primary && hand != PlannedAttackHand.Secondary)
                    throw new ArgumentOutOfRangeException("hands");
                bool isPrimary = hand == PlannedAttackHand.Primary;
                HandResources resources = isPrimary ? primary : secondary;
                if (!resources.Usable) continue;
                if (isPrimary ? primaryPaid : secondaryPaid)
                {
                    if (firedPaid && !canRepeat) continue;
                    firedPaid = true;
                    if (isPrimary) primaryPaid = false;
                    else secondaryPaid = false;
                }
                PlannedShotSource? source = null;
                if (isPrimary && primaryLoaded > 0) { primaryLoaded--; source = PlannedShotSource.Loaded; }
                else if (!isPrimary && secondaryLoaded > 0) { secondaryLoaded--; source = PlannedShotSource.Loaded; }
                else if (resources.FreeReload && reloads > 0) { reloads--; source = PlannedShotSource.FreeReload; }
                else if (lightning && resources.LightningEligible && reloads > 0)
                {
                    reloads--;
                    lightning = false;
                    lightningHand = hand;
                    source = PlannedShotSource.LightningReload;
                }
                if (!source.HasValue)
                {
                    if (resources.FreeReload || resources.LightningEligible)
                    {
                        kept.Add(index);
                        sources.Add(PlannedShotSource.Contingent);
                    }
                    continue;
                }
                kept.Add(index);
                sources.Add(source.Value);
                if (!isPrimary) offHand = true;
            }

            // The two-weapon claim follows what is affordable now; without it, contingent off-hand slots are not kept.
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

            return new DualFirearmAttackPlan(kept, sources, offHand, lightningHand);
        }

        /// <summary>
        /// A native single attack uses the primary hand when it can attack. With two pistols, the attack is made with a
        /// pistol that could actually fire (its chamber, a legal free reload, or the shared free Lightning Reload): the
        /// primary when it can, otherwise the off-hand pistol. Null when neither can.
        /// </summary>
        internal static PlannedAttackHand? SelectSingleAttack(HandResources primary, HandResources secondary,
            int sharedReloads, bool lightningAvailable)
        {
            if (primary.CanShoot(sharedReloads, lightningAvailable)) return PlannedAttackHand.Primary;
            if (secondary.CanShoot(sharedReloads, lightningAvailable)) return PlannedAttackHand.Secondary;
            return null;
        }
    }
}
