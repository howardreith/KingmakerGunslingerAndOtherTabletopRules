using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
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
        private Action observeSteadyAimBeforeAttackCleanup;

        private IEnumerator<object> SteadyAimFirearmRoutes()
        {
            var ability = Blueprint<BlueprintAbility>("ability");
            var blueprint = Blueprint<BlueprintBuff>("buff");
            var archetype = Blueprint<BlueprintArchetype>("archetype");
            Watch(blueprint);
            observer.ArmedState = blueprint;
            Record["abilityGuid"] = ability.AssetGuid;
            Record["blueprint"] = BuffCensus.Describe(blueprint);
            Record["fixtureControls"] = "Native level-one Musket Master, detached inert target, natural armor split, one diagnostic lead ball and controlled d20 per shot. No scatter ability or synthetic attack is issued.";
            var observations = new JObject();
            Record["observations"] = observations;

            foreach (object wait in ObserveSteadyRoute(observations, archetype, ability, blueprint,
                "rifle-unarmed", "AdvancedRifle", 3d, false, true, 0, "touch", false)) yield return wait;
            foreach (object wait in ObserveSteadyRoute(observations, archetype, ability, blueprint,
                "rifle-armed-hit", "AdvancedRifle", 3d, true, true, 10, "touch", true)) yield return wait;
            foreach (object wait in ObserveSteadyRoute(observations, archetype, ability, blueprint,
                "rifle-armed-miss", "AdvancedRifle", 3d, true, false, 10, "touch", true)) yield return wait;
            foreach (object wait in ObserveSteadyRoute(observations, archetype, ability, blueprint,
                "blunderbuss-unarmed-inside", "Blunderbuss", -2d, false, true, 0, "touch", false)) yield return wait;
            foreach (object wait in ObserveSteadyRoute(observations, archetype, ability, blueprint,
                "blunderbuss-unarmed-outside", "Blunderbuss", 3d, false, true, 0, "ordinary", false)) yield return wait;
            foreach (object wait in ObserveSteadyRoute(observations, archetype, ability, blueprint,
                "blunderbuss-armed-direct", "Blunderbuss", 3d, true, true, 10, "touch", true)) yield return wait;
            foreach (object wait in ObserveSteadyRoute(observations, archetype, ability, blueprint,
                "blunderbuss-zero-grit-refused", "Blunderbuss", 3d, false, true, 0, "ordinary", false, refuse: true)) yield return wait;
            foreach (object wait in ObserveSteadyRoute(observations, archetype, ability, blueprint,
                "pistol-armed-ineligible", "Pistol", -5d, true, true, 0, "touch", false)) yield return wait;
        }

        private IEnumerable<object> ObserveSteadyRoute(JObject observations, BlueprintArchetype archetype, BlueprintAbility ability,
            BlueprintBuff blueprint, string label, string firearm, double offsetFeet, bool arm, bool hit, int rangeBonus,
            string selectedArmor, bool consumes, bool refuse = false)
        {
            var row = new JObject();
            observations[label] = row;
            var item = Firearm(firearm);
            int increment = item.Type.AttackRange.Value;
            double requestedFeet = increment + offsetFeet;
            row["itemGuid"] = item.AssetGuid;
            row["weaponType"] = item.Type.name;
            row["weaponTypeGuid"] = item.Type.AssetGuid;
            row["requestedCenterFeet"] = requestedFeet;

            Game.Instance.IsPaused = true;
            bool clearOfUnits = ClearLine(requestedFeet / FeetPerMeter, true, out Vector3 from, out Vector3 to);
            if (!clearOfUnits && !ClearLine(requestedFeet / FeetPerMeter, false, out from, out to))
                throw new InvalidOperationException("No walkable firing lane for " + label + " at " + requestedFeet + " ft.");
            row["targetSpotClearOfOtherUnits"] = clearOfUnits;
            UnitEntityData actor = Gunslinger("SteadyAimRoute", from, 1, 20, archetype);
            UnitEntityData target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.Dexterity.BaseValue = 10;
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            target.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, ModifierDescriptor.NaturalArmor);
            if (!hit) target.Descriptor.Stats.AC.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.Deflection);
            observer.Shooters.Add(actor);
            ItemEntityWeapon weapon = Equip(actor, item);
            yield return GameSeconds(0.5);

            Buff armed = null;
            observer.WatchedRemovalSequence = null;
            observer.WatchedRemovalGameSeconds = null;
            if (arm)
            {
                var activation = new JObject();
                row["activation"] = activation;
                foreach (object wait in Arm(actor, ability, blueprint, activation)) yield return wait;
                Expect((bool)activation["availableBeforeUse"] && (bool)activation["commandFinished"] && (bool)activation["deliveryEnded"],
                    label + ": the registered Steady Aim command did not execute");
                armed = OnUnit(actor, blueprint);
                observer.WatchedInstance = armed;
                row["armedInstance"] = armed == null ? null : label + "/steady-aim";
            }
            if (refuse)
            {
                BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
                actor.Descriptor.Resources.Spend(grit, Grit(actor));
                var refusal = new JObject
                {
                    ["gritBefore"] = Grit(actor),
                    ["armedBefore"] = OnUnit(actor, blueprint) != null
                };
                row["activation"] = refusal;
                UnitUseAbility command = Use(actor, ability, actor, refusal);
                refusal["commandAdmitted"] = actor.Commands.Raw.Any(itemInQueue => ReferenceEquals(itemInQueue, command));
                yield return Finished(command);
                refusal.Merge(Used(command));
                refusal["hasDelivery"] = command.ExecutionProcess != null;
                refusal["gritAfterArming"] = Grit(actor);
                refusal["armedOnUnit"] = OnUnit(actor, blueprint) != null;
                Expect(!(bool)refusal["availableBeforeUse"] && (bool)refusal["commandFinished"] &&
                    (string)refusal["commandResult"] == "Fail" && !(bool)refusal["hasDelivery"] &&
                    !(bool)refusal["armedBefore"] && !(bool)refusal["armedOnUnit"] &&
                    (int)refusal["gritBefore"] == 0 && (int)refusal["gritAfterArming"] == 0,
                    label + ": the registered zero-grit order did not yield a clean refusal");
            }
            var shot = new JObject();
            row["shot"] = shot;
            int rollIndex = observer.Shots.Count;
            SteadyAimCommandState beforeCleanup = default;
            observeSteadyAimBeforeAttackCleanup = () =>
            {
                Buff live = OnUnit(actor, blueprint);
                beforeCleanup = new SteadyAimCommandState((bool)shot["commandFinished"],
                    armed != null && ReferenceEquals(live, armed), live != null);
                row["stateBeforeAttackCleanup"] = new JObject
                {
                    ["commandFinished"] = beforeCleanup.Finished,
                    ["sameExactInstance"] = beforeCleanup.HasExactInstance,
                    ["anyArmedState"] = beforeCleanup.HasAnyArmedState
                };
            };
            try
            {
                foreach (object wait in Shoot(actor, target, weapon, hit ? 19 : 10, shot)) yield return wait;
            }
            finally
            {
                observeSteadyAimBeforeAttackCleanup = null;
            }
            var roll = shot["roll"] as JObject;
            row["exactArmRemovalSequence"] = observer.WatchedRemovalSequence;
            row["exactArmRemovalGameSeconds"] = observer.WatchedRemovalGameSeconds;
            observer.WatchedInstance = null;

            Expect((bool?)shot["rollIsTheCommandsOwn"] == true && (int)shot["attackRollsResolved"] == 1 &&
                (int)shot["gritBefore"] == (int)shot["gritAfter"], label + ": attack attribution, count or grit mismatch");
            if (roll != null)
            {
                row["rollUsesExactEquippedWeapon"] = ReferenceEquals(observer.Shots[rollIndex].Key.Weapon, weapon);
                Expect(SteadyAimRouteObservation.MatchesShot((bool)row["rollUsesExactEquippedWeapon"], arm, consumes,
                    (bool)roll["exactWatchedInstanceAtRollStart"], (bool)roll["exactWatchedInstanceAtRollEnd"],
                    beforeCleanup), label + ": exact item, state or command completion did not match the route");
                Expect((int)roll["weaponRangeFeet"] == increment && (bool)roll["completedWithoutMisfire"] &&
                    (bool)roll["hit"] == hit, label + ": the intended direct shot did not resolve with the expected range and hit or miss");
                Expect((int)roll["rangeBonusFeet"] == rangeBonus && (string)roll["selected"] == selectedArmor,
                    label + ": resolved range bonus or numerical AC selection differed from the selected comparison");
                bool removedByRollEnd = observer.WatchedRemovalSequence.HasValue &&
                    observer.WatchedRemovalSequence.Value < (int)roll["sequence"];
                Expect((bool)roll["armedWhenRollStarted"] == arm && (bool)roll["armedWhenRollEnded"] == (arm && !consumes)
                    && removedByRollEnd == consumes, label + ": the exact armed state did not have the expected roll-time fate");
                var geometry = roll["rangeGeometry"];
                Expect(SteadyAimRouteObservation.MatchesBoundary((double)geometry["centerFeet"], (double)geometry["edgeFeet"],
                    increment, offsetFeet > 0d), label + ": center or edge distance did not match the planned threshold comparison");
            }

            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            observer.Units.Remove(target);
            actor.Dispose();
            target.Dispose();
            spawned.Remove(actor);
            spawned.Remove(target);
        }
    }
}
