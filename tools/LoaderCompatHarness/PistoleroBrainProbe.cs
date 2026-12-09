using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.Components;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Pistolero playtest repairs, fourth review: automatic play (the party member's own native brain) and the firearm
    /// rule. A character without the grit class feature whose only attack is a loaded pistol must not fire or spend an
    /// action, and the brain must not rebuild the refused attack on every update: over five seconds the refused
    /// constructions, the refusal log lines and the availability decisions are each held to a small ceiling (the earlier
    /// product produced 222 refused constructions in that time). Adding a sword makes the brain attack with it; gaining
    /// the grit class feature, or putting a sword in the other hand, lifts the suppression on the brain's next question;
    /// a character with the grit class feature fires as before. Each case is a finding (the session fails) when it does
    /// not show this.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>Most refused attack constructions the brain may cause in a five-second observation.</summary>
        private const int BrainRefusalCeiling = 3;
        /// <summary>Most refusal lines the product may log in that observation.</summary>
        private const int BrainLogLineCeiling = 3;
        /// <summary>Most full availability decisions in that observation (one per interval, plus changes).</summary>
        private const int BrainDecisionCeiling = 8;

        private sealed class BrainCounters
        {
            private const string Eligibility = "KingmakerGunslinger.Firing.FirearmUseEligibility";
            private const string Availability = "KingmakerGunslinger.Firing.AutomaticAttackAvailability";
            internal long Refusals, LoggedRefusals, Decisions, Withheld, Changes;

            internal static BrainCounters Read()
            {
                return new BrainCounters
                {
                    Refusals = Convert.ToInt64(ProductStatic(Eligibility, "Denied")),
                    LoggedRefusals = Convert.ToInt64(ProductStatic(Eligibility, "LoggedRefusals")),
                    Decisions = Convert.ToInt64(ProductStatic(Availability, "Evaluations")),
                    Withheld = Convert.ToInt64(ProductStatic(Availability, "Withheld")),
                    Changes = Convert.ToInt64(ProductStatic(Availability, "Changes"))
                };
            }

            internal JObject Since(BrainCounters before)
            {
                return new JObject
                {
                    ["refusedConstructionsAndOtherRefusals"] = Refusals - before.Refusals, ["refusalLogLines"] = LoggedRefusals - before.LoggedRefusals,
                    ["availabilityDecisions"] = Decisions - before.Decisions, ["attackActionWithheldFromBrain"] = Withheld - before.Withheld,
                    ["availabilityChangesLogged"] = Changes - before.Changes
                };
            }
        }

        private IEnumerable<object> BrainRouteCases(Vector3 from, Vector3 to, JObject rows)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var weapons = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().ToList();
            BlueprintItemWeapon swordBlueprint = weapons.FirstOrDefault(b => b.name == "StandardLongsword");
            string pistolName = Firearm("Pistol").name;
            var gritFeature = (BlueprintFeature)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "Grit"), "Feature");
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            var priorAutoUse = main.AutoUseAbility;
            bool priorBrain = main.IsBrainActive;
            // start: "pistol" or "swordPistol"; change: null, "grit" or "sword"; classGrit: the feature from the start.
            var cases = new[]
            {
                new { Name = "brainLoadedPistol", Start = "pistol", Change = (string)null, ClassGrit = false, Spawned = false },
                new { Name = "brainSwordLoadedPistol", Start = "swordPistol", Change = (string)null, ClassGrit = false, Spawned = false },
                new { Name = "brainGainsClassGrit", Start = "pistol", Change = "grit", ClassGrit = false, Spawned = false },
                new { Name = "brainSwordAddedToOtherHand", Start = "pistol", Change = "sword", ClassGrit = false, Spawned = false },
                new { Name = "brainClassGritControl", Start = "pistol", Change = (string)null, ClassGrit = true, Spawned = false },
                new { Name = "brainSpawnedGunslinger", Start = "pistol", Change = (string)null, ClassGrit = true, Spawned = true }
            };
            foreach (var mode in cases)
            {
                var row = new JObject();
                rows[mode.Name] = row;
                Game.Instance.IsPaused = true;
                float warningClear = Time.realtimeSinceStartup + 3.3f;
                yield return Until("warning interval before " + mode.Name, () => Time.realtimeSinceStartup >= warningClear, 15);
                UnitEntityData actor = mode.Spawned ? Gunslinger("BrainGunslinger", from, 1, 14) : main;
                UnitEntityData target = SpawnHostile(actor, actor.Position + (to - from).normalized * 3f);
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                var ammunition = new AmmunitionScope();
                var warnings = new WarningWitness();
                IDisposable subscription = EventBus.Subscribe(warnings);
                var pistol = new ItemEntityWeapon(Firearm("Pistol"));
                var sword = new ItemEntityWeapon(swordBlueprint);
                Kingmaker.UnitLogic.Feature granted = null;
                observer.Shooters.Add(actor);
                try
                {
                    actor.IsBrainActive = false;
                    actor.AutoUseAbility = null;
                    actor.Commands.InterruptAll(true);
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
                    if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                    if (mode.Start == "swordPistol")
                    {
                        actor.Body.PrimaryHand.InsertItem(sword);
                        actor.Body.SecondaryHand.InsertItem(pistol);
                    }
                    else actor.Body.PrimaryHand.InsertItem(pistol);
                    if (mode.ClassGrit && !mode.Spawned && !actor.Descriptor.HasFact(gritFeature))
                        granted = actor.Descriptor.Progression.Features.AddFeature(gritFeature);
                    actor.View.HandsEquipment.UpdateAll();
                    ammunition.Exactly(4, 4, 0);
                    SetRounds(pistol, true);
                    Fight(actor, target);
                    yield return GameSeconds(0.3);
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    row["actor"] = new JObject { ["blueprint"] = actor.Blueprint.name, ["mayFire"] = MayFire(actor), ["classGrit"] = ClassGrit(actor),
                        ["isAIEnabled"] = actor.IsAIEnabled };
                    row["start"] = mode.Start;
                    JObject pistolBefore = FullState(pistol), ammunitionBefore = ammunition.Counts();
                    var problems = new List<string>();
                    var seen = new JArray();
                    float peakCooldown = 0f;
                    Func<int, JArray> rollsSince = start => new JArray(observer.Shots.Skip(start).Select(s => new JObject
                    {
                        ["weapon"] = s.Key.Weapon == null ? null : s.Key.Weapon.Blueprint.name, ["hand"] = Hand(actor, s.Key.Weapon),
                        ["attackBonus"] = s.Key.AttackBonus, ["result"] = s.Key.Result.ToString(), ["autoMiss"] = s.Key.AutoMiss
                    }));
                    Action watch = () =>
                    {
                        peakCooldown = Math.Max(peakCooldown, actor.CombatState.Cooldown.StandardAction);
                        foreach (UnitCommand c in actor.Commands.Raw.Where(c => c != null))
                        {
                            string name = c.GetType().Name + (c is UnitUseAbility ? ":" + ((UnitUseAbility)c).Spell.Blueprint.name : "");
                            if (!seen.Any(t => (string)t == name)) seen.Add(name);
                        }
                    };

                    // Phase one: five seconds of automatic play as set up.
                    int shotsAtStart = observer.Shots.Count;
                    BrainCounters before = BrainCounters.Read();
                    Game.Instance.IsPaused = false;
                    actor.IsBrainActive = true;
                    double started = Now();
                    bool expectsAttackAtOnce = mode.Start == "swordPistol" || mode.ClassGrit;
                    yield return Until(mode.Name + " phase one", () =>
                    {
                        watch();
                        // A phase that expects an attack ends once it has been made; a refusal phase runs its full five seconds.
                        return Now() > started + (expectsAttackAtOnce ? 10 : 5) || (expectsAttackAtOnce && observer.Shots.Count > shotsAtStart && Now() > started + 1);
                    }, 40);
                    JObject phaseOneCounts = BrainCounters.Read().Since(before);
                    JArray phaseOneRolls = rollsSince(shotsAtStart);
                    row["phaseOne"] = new JObject { ["gameSeconds"] = Math.Round(Now() - started, 2), ["counts"] = phaseOneCounts, ["attackRolls"] = phaseOneRolls,
                        ["peakStandardCooldown"] = Math.Round(peakCooldown, 2), ["commandsSeen"] = new JArray(seen), ["pistol"] = FullState(pistol),
                        ["warnings"] = new JArray(warnings.Text) };
                    bool pistolRollOne = phaseOneRolls.Any(r => (string)r["weapon"] == pistolName);
                    if (mode.Start == "pistol" && !mode.ClassGrit)
                    {
                        if (phaseOneRolls.Count != 0) problems.Add("an attack roll was made without the grit class feature");
                        if (peakCooldown > 0f) problems.Add("the standard action was spent (cooldown " + Math.Round(peakCooldown, 2) + ")");
                        if (!JToken.DeepEquals(pistolBefore, FullState(pistol))) problems.Add("the pistol's state changed");
                        if ((long)phaseOneCounts["refusedConstructionsAndOtherRefusals"] > BrainRefusalCeiling)
                            problems.Add("the brain caused " + phaseOneCounts["refusedConstructionsAndOtherRefusals"] + " refusals in five seconds (ceiling " + BrainRefusalCeiling + ")");
                        if ((long)phaseOneCounts["refusalLogLines"] > BrainLogLineCeiling)
                            problems.Add("the product logged " + phaseOneCounts["refusalLogLines"] + " refusal lines in five seconds (ceiling " + BrainLogLineCeiling + ")");
                        if ((long)phaseOneCounts["availabilityDecisions"] > BrainDecisionCeiling)
                            problems.Add("the availability decision ran " + phaseOneCounts["availabilityDecisions"] + " times in five seconds (ceiling " + BrainDecisionCeiling + ")");
                        if ((long)phaseOneCounts["attackActionWithheldFromBrain"] == 0)
                            problems.Add("the brain was never told the attack action is unavailable (the brain did not consider attacking)");
                        if (warnings.Text.Count == 0) problems.Add("no warning told the player why the character stands idle");
                    }
                    else if (mode.Start == "swordPistol")
                    {
                        if (!phaseOneRolls.Any(r => (string)r["weapon"] == swordBlueprint.name)) problems.Add("the brain did not attack with the longsword");
                        if (pistolRollOne) problems.Add("a pistol attack roll was made");
                        if (!JToken.DeepEquals(pistolBefore, FullState(pistol))) problems.Add("the pistol's state changed");
                    }
                    else if (!mode.Spawned)
                    {
                        if (!pistolRollOne) problems.Add("the character with the grit class feature did not fire");
                        if (JToken.DeepEquals(pistolBefore, FullState(pistol))) problems.Add("the pistol did not fire its round");
                    }
                    else
                    {
                        // Informational: whether a spawned Gunslinger's own brain attacks in this fixture is not established.
                        row["informational"] = true;
                        row["fired"] = pistolRollOne;
                    }

                    // Phase two: what the suppression depends on changes while the brain keeps running.
                    if (mode.Change != null)
                    {
                        Game.Instance.IsPaused = true;
                        if (mode.Change == "grit") granted = actor.Descriptor.Progression.Features.AddFeature(gritFeature);
                        else actor.Body.SecondaryHand.InsertItem(sword);
                        actor.View.HandsEquipment.UpdateAll();
                        actor.CombatState.Cooldown.StandardAction = 0f;
                        actor.CombatState.Cooldown.MoveAction = 0f;
                        int shotsAtChange = observer.Shots.Count;
                        BrainCounters atChange = BrainCounters.Read();
                        JObject pistolAtChange = FullState(pistol);
                        Game.Instance.IsPaused = false;
                        double changed = Now();
                        yield return Until(mode.Name + " phase two", () =>
                        {
                            watch();
                            return Now() > changed + 10 || (observer.Shots.Count > shotsAtChange && Now() > changed + 1);
                        }, 40);
                        JArray phaseTwoRolls = rollsSince(shotsAtChange);
                        row["phaseTwo"] = new JObject { ["change"] = mode.Change, ["classGrit"] = ClassGrit(actor), ["gameSeconds"] = Math.Round(Now() - changed, 2),
                            ["counts"] = BrainCounters.Read().Since(atChange), ["attackRolls"] = phaseTwoRolls, ["pistol"] = FullState(pistol),
                            ["commandsSeen"] = new JArray(seen) };
                        bool pistolRollTwo = phaseTwoRolls.Any(r => (string)r["weapon"] == pistolName);
                        if (mode.Change == "grit")
                        {
                            if (!pistolRollTwo) problems.Add("after gaining the grit class feature the brain did not fire");
                            if (JToken.DeepEquals(pistolAtChange, FullState(pistol))) problems.Add("after gaining the grit class feature the pistol did not fire its round");
                        }
                        else
                        {
                            if (!phaseTwoRolls.Any(r => (string)r["weapon"] == swordBlueprint.name)) problems.Add("after the longsword was added the brain did not attack with it");
                            if (pistolRollTwo) problems.Add("a pistol attack roll was made after the longsword was added");
                            if (!JToken.DeepEquals(pistolAtChange, FullState(pistol))) problems.Add("the pistol's state changed after the longsword was added");
                        }
                    }
                    Game.Instance.IsPaused = true;
                    actor.IsBrainActive = false;
                    row["ammunitionUnchanged"] = JToken.DeepEquals(ammunitionBefore, ammunition.Counts());
                    if (!(bool)row["ammunitionUnchanged"]) problems.Add("ammunition in the inventory changed");
                    row["problems"] = new JArray(problems.Cast<object>().ToArray());
                    foreach (string problem in problems) findings.Add("brain " + mode.Name + ": " + problem);
                }
                finally
                {
                    subscription.Dispose();
                    ammunition.Dispose();
                    observer.Shooters.Remove(actor);
                    actor.IsBrainActive = false;
                    actor.Commands.InterruptAll(true);
                    if (granted != null) actor.Descriptor.Progression.Features.RemoveFact(granted);
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
                    if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                    pistol.Dispose();
                    sword.Dispose();
                    actor.CombatState.LeaveCombat();
                }
                if (!mode.Spawned && ClassGrit(main)) findings.Add("brain " + mode.Name + ": the fixture's grit class feature was not removed");
                var gone = new List<UnitEntityData> { target };
                if (!ReferenceEquals(actor, main)) gone.Add(actor);
                foreach (UnitEntityData unit in gone)
                {
                    observer.Units.Remove(unit);
                    RemoveWitness(unit);
                    spawned.Remove(unit);
                }
                yield return GameSeconds(0.3);
            }
            if (priorPrimary != null && priorPrimary.Collection != null) main.Body.PrimaryHand.InsertItem(priorPrimary);
            if (priorSecondary != null && priorSecondary.Collection != null) main.Body.SecondaryHand.InsertItem(priorSecondary);
            main.AutoUseAbility = priorAutoUse;
            main.IsBrainActive = priorBrain;
        }
    }
}
