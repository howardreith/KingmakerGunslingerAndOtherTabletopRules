using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using KingmakerGunslinger.Blueprints;

namespace KingmakerGunslinger.BrownFur
{
    internal static class BrownFurPlayerIntentRuntime
    {
        private static readonly BrownFurAbilityScore[] Scores = {
            BrownFurAbilityScore.Strength, BrownFurAbilityScore.Dexterity,
            BrownFurAbilityScore.Constitution, BrownFurAbilityScore.Intelligence,
            BrownFurAbilityScore.Wisdom, BrownFurAbilityScore.Charisma };

        internal static BrownFurPlayerIntentDecision Observe(
            UnitDescriptor owner, BrownFurBlueprintSet blueprints)
        {
            if (owner == null || blueprints == null)
                return BrownFurPlayerIntentPolicy.Decide(null);
            if (blueprints.ScoreBuffs == null ||
                blueprints.ScoreBuffs.Length != Scores.Length ||
                blueprints.ScoreActivatables == null ||
                blueprints.ScoreActivatables.Length != Scores.Length)
                throw new InvalidOperationException(
                    "Brown-Fur score intent blueprints are incomplete.");
            ActivatableAbility[] toggles = FindToggles(owner, blueprints);
            int markers = ReadMarkers(owner, blueprints);
            var pending = new List<BrownFurAbilityScore>();
            for (int index = 0; index < Scores.Length; index++)
            {
                ActivatableAbility activatable = toggles[index];
                bool marker = (markers & (1 << index)) != 0;
                bool active = activatable != null && activatable.IsOn;
                if (marker != active)
                {
                    if (activatable != null && active) activatable.IsOn = false;
                    if (marker) owner.RemoveFact(blueprints.ScoreBuffs[index]);
                    active = false;
                    markers = ReadMarkers(owner, blueprints); // a repair can remove more than its own marker
                }
                if (active)
                    pending.Add(Scores[index]);
            }
            ActivatableAbility share = toggles[Scores.Length];
            bool shareMarker = (markers & (1 << Scores.Length)) != 0;
            bool shareActive = share != null && share.IsOn;
            if (shareMarker != shareActive)
            {
                if (share != null && shareActive) share.IsOn = false;
                if (shareMarker)
                    owner.RemoveFact(blueprints.ShareTransmutationBuff);
                shareActive = false;
            }
            return BrownFurPlayerIntentPolicy.Decide(
                new BrownFurPlayerIntentInput {
                    HasPowerfulChange = blueprints.PowerfulChange != null &&
                        owner.HasFact(blueprints.PowerfulChange),
                    HasShareTransmutation =
                        blueprints.ShareTransmutation != null &&
                        owner.HasFact(blueprints.ShareTransmutation),
                    HasTransmutationSupremacy =
                        blueprints.TransmutationSupremacy != null &&
                        owner.HasFact(blueprints.TransmutationSupremacy),
                    PendingAbilityScores = pending,
                    ShareTransmutationPending = shareActive
                });
        }

        /// <summary>
        /// Whether a toggle and its marker disagree, so that <see cref="Observe"/> would repair them. It allocates nothing.
        /// </summary>
        internal static bool Disagrees(UnitDescriptor owner, BrownFurBlueprintSet blueprints)
        {
            if (blueprints.ScoreBuffs == null || blueprints.ScoreBuffs.Length != Scores.Length ||
                blueprints.ScoreActivatables == null || blueprints.ScoreActivatables.Length != Scores.Length) return true;
            int on = 0;
            if (owner.ActivatableAbilities != null)
            {
                var facts = owner.ActivatableAbilities.RawFacts;
                for (int fact = 0; fact < facts.Count; fact++)
                {
                    var toggle = facts[fact] as ActivatableAbility;
                    if (toggle == null || !toggle.IsOn) continue;
                    for (int index = 0; index <= Scores.Length; index++)
                        if (ReferenceEquals(toggle.Blueprint, index == Scores.Length ?
                                blueprints.ShareTransmutationAbility : blueprints.ScoreActivatables[index]))
                            on |= 1 << index;
                }
            }
            return on != ReadMarkers(owner, blueprints);
        }

        /// <summary>
        /// The six score toggles and then the Share toggle, found in one pass. A toggle that is granted twice is refused, as by
        /// <see cref="Find"/>.
        /// </summary>
        private static ActivatableAbility[] FindToggles(UnitDescriptor owner,
            BrownFurBlueprintSet blueprints)
        {
            var found = new ActivatableAbility[Scores.Length + 1];
            if (owner.ActivatableAbilities == null) return found;
            var facts = owner.ActivatableAbilities.RawFacts;
            for (int fact = 0; fact < facts.Count; fact++)
            {
                if (facts[fact] == null || facts[fact].Blueprint == null) continue;
                for (int index = 0; index < found.Length; index++)
                {
                    BlueprintActivatableAbility wanted = index == Scores.Length ?
                        blueprints.ShareTransmutationAbility :
                        blueprints.ScoreActivatables[index];
                    if (!ReferenceEquals(facts[fact].Blueprint, wanted)) continue;
                    if (found[index] != null) throw new InvalidOperationException(
                        "A Brown-Fur toggle is granted more than once.");
                    found[index] = (ActivatableAbility)facts[fact];
                    break;
                }
            }
            return found;
        }

        /// <summary>One bit for each pending marker, in the order of <see cref="FindToggles"/>. The engine keeps every buff
        /// among the unit's buffs.</summary>
        private static int ReadMarkers(UnitDescriptor owner,
            BrownFurBlueprintSet blueprints)
        {
            int present = 0;
            var facts = owner.Buffs.RawFacts;
            for (int fact = 0; fact < facts.Count; fact++)
            {
                if (facts[fact] == null || facts[fact].Blueprint == null) continue;
                for (int index = 0; index <= Scores.Length; index++)
                    if (ReferenceEquals(facts[fact].Blueprint, index == Scores.Length ?
                            blueprints.ShareTransmutationBuff : blueprints.ScoreBuffs[index]))
                        present |= 1 << index;
            }
            return present;
        }

        internal static void Consume(UnitDescriptor owner,
            BrownFurBlueprintSet blueprints, BrownFurCastDecision decision)
        {
            if (owner == null || blueprints == null || decision == null) return;
            if (decision.PowerfulChange &&
                decision.SelectedAbilityScore != BrownFurAbilityScore.None)
            {
                int index = Array.IndexOf(Scores,
                    decision.SelectedAbilityScore);
                if (index >= 0 && blueprints.ScoreActivatables != null &&
                    index < blueprints.ScoreActivatables.Length)
                {
                    ActivatableAbility score = Find(owner,
                        blueprints.ScoreActivatables[index]);
                    if (score != null && score.IsOn) score.IsOn = false;
                    if (blueprints.ScoreBuffs != null &&
                        index < blueprints.ScoreBuffs.Length &&
                        blueprints.ScoreBuffs[index] != null &&
                        owner.HasFact(blueprints.ScoreBuffs[index]))
                        owner.RemoveFact(blueprints.ScoreBuffs[index]);
                }
            }
            if (decision.ShareTransmutation)
            {
                ActivatableAbility share = Find(owner,
                    blueprints.ShareTransmutationAbility);
                if (share != null && share.IsOn) share.IsOn = false;
                if (blueprints.ShareTransmutationBuff != null &&
                    owner.HasFact(blueprints.ShareTransmutationBuff))
                    owner.RemoveFact(blueprints.ShareTransmutationBuff);
            }
        }

        internal static void Clear(UnitDescriptor owner,
            BrownFurBlueprintSet blueprints)
        {
            if (owner == null || blueprints == null) return;
            foreach (BlueprintActivatableAbility blueprint in
                (blueprints.ScoreActivatables ??
                    new BlueprintActivatableAbility[0]).Concat(
                        new[] { blueprints.ShareTransmutationAbility }))
            {
                ActivatableAbility ability = Find(owner, blueprint);
                if (ability != null && ability.IsOn) ability.IsOn = false;
            }
            foreach (var pending in blueprints.ScoreBuffs ??
                new Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff[0])
                if (pending != null && owner.HasFact(pending))
                    owner.RemoveFact(pending);
            if (blueprints.ShareTransmutationBuff != null &&
                owner.HasFact(blueprints.ShareTransmutationBuff))
                owner.RemoveFact(blueprints.ShareTransmutationBuff);
        }

        internal static ActivatableAbility Find(UnitDescriptor owner,
            BlueprintActivatableAbility blueprint)
        {
            if (owner == null || blueprint == null ||
                owner.ActivatableAbilities == null) return null;
            return owner.ActivatableAbilities.Enumerable.SingleOrDefault(value =>
                value != null && ReferenceEquals(value.Blueprint, blueprint));
        }

        internal static bool IsBrownFurToggle(ActivatableAbility ability)
        {
            if (ability == null || ability.Blueprint == null) return false;
            BrownFurBlueprintSet blueprints =
                BrownFurOptionalExtensionCoordinator.Blueprints;
            if (blueprints == null) return false;
            return ReferenceEquals(ability.Blueprint,
                    blueprints.ShareTransmutationAbility) ||
                (blueprints.ScoreActivatables ??
                    new BlueprintActivatableAbility[0]).Any(value =>
                        ReferenceEquals(ability.Blueprint, value));
        }
    }
}
