using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private readonly List<Buff> observedDeadeyeInstances = new List<Buff>();

        private static Buff[] LiveDeadeye(UnitEntityData actor, BlueprintBuff blueprint)
        {
            return actor.Descriptor.Buffs.RawFacts.OfType<Buff>()
                .Where(buff => ReferenceEquals(buff.Blueprint, blueprint)).ToArray();
        }

        private static long? DeadeyeDeadline(Buff buff)
        {
            return buff == null || buff.IsPermanent ? (long?)null : buff.EndTime.Ticks;
        }

        private JArray SnapshotDeadeye(UnitEntityData actor, BlueprintBuff blueprint)
        {
            var snapshot = new JArray();
            foreach (Buff buff in LiveDeadeye(actor, blueprint))
            {
                int index = observedDeadeyeInstances.FindIndex(item => ReferenceEquals(item, buff));
                if (index < 0)
                {
                    index = observedDeadeyeInstances.Count;
                    observedDeadeyeInstances.Add(buff);
                }
                long? deadline = DeadeyeDeadline(buff);
                snapshot.Add(new JObject
                {
                    ["instance"] = index + 1,
                    ["timeLeftSeconds"] = TimeLeft(buff),
                    ["nativeDeadlineTicks"] = deadline.HasValue ? new JValue(deadline.Value) : JValue.CreateNull(),
                    ["deadlineGameSeconds"] = deadline.HasValue
                        ? new JValue(Math.Round(TimeSpan.FromTicks(deadline.Value).TotalSeconds, 3)) : JValue.CreateNull()
                });
            }
            return snapshot;
        }

        private IEnumerable<object> CommandDeadeye(UnitEntityData actor, BlueprintAbility ability, BlueprintBuff blueprint, JObject result)
        {
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            actor.CombatState.Cooldown.SwiftAction = 0f;
            result["before"] = SnapshotDeadeye(actor, blueprint);
            result["orderedAtGameSeconds"] = Math.Round(Now(), 3);
            result["orderedAtGameTicks"] = Game.Instance.TimeController.GameTime.Ticks;
            result["gritBefore"] = Grit(actor);
            int notices = observer.BuffEvents.Count;
            UnitUseAbility command = Use(actor, ability, actor, result);
            result["commandAdmitted"] = actor.Commands.Raw.Any(item => ReferenceEquals(item, command));
            yield return Finished(command);
            result.Merge(Used(command));
            result["commandStarted"] = command.IsStarted;
            result["commandActed"] = command.IsActed;
            result["finishedAtGameTicks"] = Game.Instance.TimeController.GameTime.Ticks;
            result["hasDelivery"] = command.ExecutionProcess != null;
            result["outcome"] = CommandOutcome(result).ToString();
            result["gritAfter"] = Grit(actor);
            result["after"] = SnapshotDeadeye(actor, blueprint);
            result["buffNotices"] = new JArray(observer.BuffEvents.Skip(notices)
                .Where(row => (string)row["unit"] == actor.Blueprint.name).Select(row => row.DeepClone()));
        }

        private static DeadeyeCommandOutcome CommandOutcome(JObject result)
        {
            return DeadeyeRearmObservation.ClassifyCommand((bool)result["commandFinished"], (string)result["commandResult"],
                (bool)result["hasDelivery"], (bool)result["deliveryEnded"]);
        }

        private IEnumerator<object> DeadeyeRearming()
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff blueprint = Blueprint<BlueprintBuff>("buff");
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            Watch(blueprint);
            observer.ArmedState = blueprint;
            Record["abilityGuid"] = ability.AssetGuid;
            Record["blueprint"] = BuffCensus.Describe(blueprint);

            Game.Instance.IsPaused = true;
            bool clearOfUnits = ClearLine(45d / FeetPerMeter, true, out Vector3 from, out Vector3 to);
            if (!clearOfUnits && !ClearLine(45d / FeetPerMeter, false, out from, out to))
                throw new InvalidOperationException("The loaded disposable fixture has no clear 45 ft firing lane.");
            UnitEntityData actor = Gunslinger("DeadeyeRearmGunslinger", from, 1, 20);
            UnitEntityData target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.Dexterity.BaseValue = 10;
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            target.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.NaturalArmor);
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            observer.Shooters.Add(actor);
            ItemEntityWeapon musket = Equip(actor, Firearm("Musket"));
            Record["fixture"] = new JObject
            {
                ["actor"] = actor.Blueprint.name,
                ["target"] = target.Blueprint.name,
                ["weapon"] = musket.Blueprint.name,
                ["weaponGuid"] = musket.Blueprint.AssetGuid,
                ["targetSpotClearOfOtherUnits"] = clearOfUnits,
                ["setup"] = "Detached level-one actor with BAB set to 100, stocked grit, one prepared round, inert high-HP target with a native AC split and a controlled d20."
            };
            yield return GameSeconds(0.5);

            var first = new JObject();
            Record["firstActivation"] = first;
            foreach (object wait in CommandDeadeye(actor, ability, blueprint, first)) yield return wait;
            Buff[] firstStates = LiveDeadeye(actor, blueprint);
            if (firstStates.Length != 1) throw new InvalidOperationException("The first activation must yield one live Deadeye instance.");
            Buff original = firstStates[0];
            Expect(CommandOutcome(first) == DeadeyeCommandOutcome.Delivered && (int)first["gritBefore"] - (int)first["gritAfter"] == 1,
                "first registered activation did not act and spend one grit");
            yield return GameSeconds(0.9);

            long? beforeDeadline = DeadeyeDeadline(original);
            if (!beforeDeadline.HasValue || original.TimeLeft.TotalSeconds <= 1d ||
                !LiveDeadeye(actor, blueprint).Any(item => ReferenceEquals(item, original)))
                throw new InvalidOperationException("The first armed instance did not survive to the second activation window.");
            var second = new JObject();
            Record["secondActivation"] = second;
            observer.WatchedInstance = original;
            observer.WatchedRemovalGameTicks = null;
            foreach (object wait in CommandDeadeye(actor, ability, blueprint, second)) yield return wait;
            long? originalRemovedAt = observer.WatchedRemovalGameTicks;
            Buff[] afterSecond = LiveDeadeye(actor, blueprint);
            bool retained = afterSecond.Any(item => ReferenceEquals(item, original));
            second["retainedExactInstance"] = retained;
            string transition = DeadeyeRearmObservation.ClassifyState(afterSecond.Length, retained, beforeDeadline,
                retained ? DeadeyeDeadline(original) : null);
            second["transition"] = transition;
            switch (CommandOutcome(second))
            {
                case DeadeyeCommandOutcome.Delivered:
                    Expect((int)second["gritBefore"] - (int)second["gritAfter"] == 1,
                        "the completed second delivery did not spend exactly one grit");
                    if (transition == "replaced")
                    {
                        var additions = second["buffNotices"].Where(row => (string)row["event"] == "added").ToArray();
                        long? newAddedAt = additions.Length == 1 ? (long?)additions[0]["gameTicks"] : null;
                        var timing = DeadeyeRearmObservation.ClassifyReplacementTiming((long)second["orderedAtGameTicks"],
                            beforeDeadline.Value, originalRemovedAt, newAddedAt);
                        second["originalRemovedAtGameTicks"] = originalRemovedAt;
                        second["replacementAddedAtGameTicks"] = newAddedAt;
                        second["replacementTiming"] = timing.ToString();
                        Expect(timing == DeadeyeReplacementTiming.ReplacedWhileArmed,
                            "the original instance was no longer provably live at the second delivery");
                    }
                    else
                    {
                        Expect((long)second["finishedAtGameTicks"] < beforeDeadline.Value,
                            "the second delivery finished outside the observed original lifetime");
                    }
                    break;
                case DeadeyeCommandOutcome.Refused:
                    Expect((int)second["gritBefore"] == (int)second["gritAfter"] && transition == "retained",
                        "the refused second order changed grit or the preexisting state");
                    break;
                default:
                    Expect(false, "the second order gave neither a completed native delivery nor an unequivocal refusal");
                    break;
            }
            Expect(transition != "unmeasured-lifetime" && afterSecond.All(state => DeadeyeDeadline(state).HasValue),
                "the second order left a live state without a measurable native deadline");
            if (afterSecond.Length == 0) throw new InvalidOperationException("No armed instance remained to qualify the subsequent attack.");

            var shot = new JObject();
            Record["subsequentAttack"] = shot;
            shot["armedBefore"] = SnapshotDeadeye(actor, blueprint);
            observer.WatchedInstance = afterSecond[0];
            observer.WatchedRemovalSequence = null;
            observer.WatchedRemovalGameSeconds = null;
            observer.WatchedRemovalGameTicks = null;
            foreach (object wait in Shoot(actor, target, musket, 19, shot)) yield return wait;
            shot["armedAfter"] = SnapshotDeadeye(actor, blueprint);
            shot["watchedRemovalSequence"] = observer.WatchedRemovalSequence;
            shot["watchedRemovalGameSeconds"] = observer.WatchedRemovalGameSeconds;
            observer.WatchedInstance = null;
            shot["allPreShotInstancesRemoved"] = !LiveDeadeye(actor, blueprint).Any(live =>
                afterSecond.Any(previous => ReferenceEquals(live, previous)));
            JObject roll = shot["roll"] as JObject;
            Expect(roll != null && (bool?)shot["rollIsTheCommandsOwn"] == true &&
                (int)shot["attackRollsResolved"] == 1 && (bool)roll["armedWhenRollStarted"] && !(bool)roll["armedWhenRollEnded"] &&
                (bool)roll["completedWithoutMisfire"] && DeadeyeRearmObservation.AttributedTouch((double)roll["distanceFeet"],
                    (int)roll["weaponRangeFeet"], (int)roll["rangeBonusFeet"], (string)roll["productArmorClassMessage"]) &&
                (string)roll["selected"] == "touch" && (bool)shot["allPreShotInstancesRemoved"] &&
                observer.WatchedRemovalSequence.HasValue && observer.WatchedRemovalSequence.Value < (int)roll["sequence"] &&
                (int)shot["gritAfter"] == (int)shot["gritBefore"],
                "the qualifying command did not prove the armed attack's AC, consumption and zero attack-time debit");

            if (LiveDeadeye(actor, blueprint).Length != 0)
                throw new InvalidOperationException("An armed instance survived the qualifying shot; the no-grit control needs an unarmed actor.");
            actor.Descriptor.Resources.Spend(grit, Grit(actor));
            actor.Descriptor.Resources.Restore(grit, 1);
            var control = new JObject();
            Record["armedNoGritControl"] = control;
            var lastGrit = new JObject();
            control["activationUsingLastGrit"] = lastGrit;
            double start = Now();
            foreach (object wait in CommandDeadeye(actor, ability, blueprint, lastGrit)) yield return wait;
            Buff expires = LiveDeadeye(actor, blueprint).Single();
            long? expiryDeadline = DeadeyeDeadline(expires);
            yield return GameSeconds(0.8);
            var refusal = new JObject();
            control["secondActivationWithZeroGrit"] = refusal;
            foreach (object wait in CommandDeadeye(actor, ability, blueprint, refusal)) yield return wait;
            bool same = LiveDeadeye(actor, blueprint).Any(item => ReferenceEquals(item, expires));
            refusal["retainedExactInstance"] = same;
            string refusalTransition = DeadeyeRearmObservation.ClassifyState(LiveDeadeye(actor, blueprint).Length, same,
                expiryDeadline, same ? DeadeyeDeadline(expires) : null);
            refusal["transition"] = refusalTransition;
            yield return Ended(blueprint, actor);
            control["lifetimeGameSeconds"] = Seconds(Lasted(blueprint, actor, start));
            control["armedAfterExpiry"] = SnapshotDeadeye(actor, blueprint);
            control["gritAfterExpiry"] = Grit(actor);
            Expect(CommandOutcome(lastGrit) == DeadeyeCommandOutcome.Delivered && (int)lastGrit["gritBefore"] == 1 && (int)lastGrit["gritAfter"] == 0 &&
                !(bool)refusal["availableBeforeUse"] && CommandOutcome(refusal) == DeadeyeCommandOutcome.Refused &&
                (int)refusal["gritBefore"] == 0 && (int)refusal["gritAfter"] == 0 && refusalTransition == "retained" &&
                OneRound(Lasted(blueprint, actor, start)) && Grit(actor) == 0,
                "armed no-grit refusal did not leave the original state to expire without a refund");
        }
    }
}
