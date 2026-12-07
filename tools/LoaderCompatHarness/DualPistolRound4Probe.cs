using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Owner round 3 continuation, natively: a reaction reserved before the foe's budget refreshed to the same count;
    /// a holster reaction that incapacitates the actor (Combat Reflexes foe, a second foe, explicit Lightning Reload) and
    /// a surviving actor; Stunning Shot at Gunslinger 19 bound to the off hand (level 15 as a refusal control); a selected
    /// repair whose choice changes while queued; and voluntary versus involuntary weapon departures for sheathing.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolRound4()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["round4"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("budgetRefresh", rows, () => BudgetRefreshCase(from, rows))) yield return w;
                foreach (object w in Round2Step("holsterIncapacitation", rows, () => HolsterIncapacitationCases(from, rows))) yield return w;
                foreach (object w in Round2Step("fullAttackHolster", rows, () => FullAttackHolsterCases(from, to, rows))) yield return w;
                foreach (object w in Round2Step("stunningShot", rows, () => StunningShotCases(from, to, rows))) yield return w;
                foreach (object w in Round2Step("sheathing", rows, () => SheathingCases(from, rows))) yield return w;
                // Last: ends combat for every unit (Repair Firearm is refused in combat).
                foreach (object w in Round2Step("selectedRepair", rows, () => SelectedRepairCase(from, to, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        /// <summary>An adjacent hostile with a native shortsword that threatens and remembers the actor.</summary>
        private UnitEntityData ThreateningFoe(UnitEntityData actor, Vector3 position, bool combatReflexes)
        {
            UnitEntityData hostile = SpawnHostile(actor, position);
            hostile.IsBrainActive = false;
            hostile.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
            hostile.Descriptor.Stats.Dexterity.BaseValue = 18;
            hostile.Stats.AdditionalAttackBonus.BaseValue = 100;
            if (combatReflexes) AddFeat(hostile, CombatReflexesFeat);
            hostile.View.HandsEquipment.UpdateAll();
            return hostile;
        }

        private IEnumerable<object> Engage(UnitEntityData actor, UnitEntityData hostile)
        {
            Fight(actor, hostile);
            if (!hostile.Memory.Contains(actor)) hostile.Memory.Add(actor);
            hostile.Memory.Add(actor).Visible = true;
            yield return Until("engagement", () => actor.CombatState.IsEngaged && hostile.CombatState.CanActInCombat, 10);
            hostile.CombatState.AttackOfOpportunityCount = hostile.Descriptor.Stats.AttackOfOpportunityCount.ModifiedValue;
        }

        // ---- a reserved reaction across the foe's budget refresh to an equal count ----

        private IEnumerable<object> BudgetRefreshCase(Vector3 from, JObject rows)
        {
            var row = new JObject();
            rows["budgetRefresh"] = row;
            row["fixture"] = "synthetic: two pistols stowed by one set switch next to a Combat Reflexes foe (two provoking holsters reserved together; the second waits for the first reaction). As soon as the first reaction's attack resolves, the foe's remaining count is refilled to exactly the count it had when both were reserved (a labeled simulated native refresh to an equal count).";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("RefreshWitness", from, 1, 20);
            actor.IsBrainActive = false;
            UnitEntityData hostile = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(secondary);
            actor.View.HandsEquipment.UpdateAll();
            var counter = new RollCounter { Attacker = hostile, Target = actor };
            IDisposable subscription = EventBus.Subscribe(counter);
            try
            {
                foreach (object w in Engage(actor, hostile)) yield return w;
                yield return GameSeconds(0.6);
                int next = (actor.Body.CurrentHandEquipmentSetIndex + 1) % actor.Body.HandsEquipmentSets.Count;
                actor.Body.HandsEquipmentSets[next].PrimaryHand.RemoveItem(false);
                actor.Body.HandsEquipmentSets[next].SecondaryHand.RemoveItem(false);
                row["budgetBefore"] = hostile.CombatState.AttackOfOpportunityCount;
                actor.Body.CurrentHandEquipmentSetIndex = next;
                int reservedAt = hostile.CombatState.AttackOfOpportunityCount;
                yield return Until("first reaction resolved", () => counter.Count >= 1, 5);
                row["budgetAfterFirstReaction"] = hostile.CombatState.AttackOfOpportunityCount;
                row["reactionsBeforeRefresh"] = counter.Count;
                hostile.CombatState.AttackOfOpportunityCount = reservedAt;
                row["simulatedRefreshToSameCount"] = reservedAt;
                yield return GameSeconds(4.0);
                row["reactionsTaken"] = counter.Count;
                row["budgetAfter"] = hostile.CombatState.AttackOfOpportunityCount;
                // The first legitimate opportunity in the new budget: draw back and stow one pistol again.
                actor.Body.CurrentHandEquipmentSetIndex = (next + actor.Body.HandsEquipmentSets.Count - 1) % actor.Body.HandsEquipmentSets.Count;
                yield return GameSeconds(1.0);
                int before = counter.Count;
                actor.Body.SecondaryHand.RemoveItem(false);
                Game.Instance.Player.Inventory.Add(secondary);
                yield return GameSeconds(3.0);
                row["newBudgetPutAwayReactions"] = counter.Count - before;
            }
            finally
            {
                subscription.Dispose();
                if (secondary.Wielder == null && Game.Instance.Player.Inventory.Contains(secondary)) Game.Instance.Player.Inventory.Remove(secondary);
            }
            ReleaseWitness(actor, hostile);
        }

        // ---- a holster reaction that incapacitates the actor ----

        private IEnumerable<object> HolsterIncapacitationCases(Vector3 from, JObject rows)
        {
            var cases = new[]
            {
                new { Name = "reload-holster-knockout-combat-reflexes", Survive = false, SecondFoe = false, Lightning = false },
                new { Name = "reload-holster-survivor-combat-reflexes", Survive = true, SecondFoe = false, Lightning = false },
                new { Name = "reload-holster-knockout-two-foes", Survive = false, SecondFoe = true, Lightning = false },
                new { Name = "lightning-holster-knockout", Survive = false, SecondFoe = false, Lightning = true }
            };
            foreach (var c in cases)
            {
                var row = new JObject();
                rows["holster-" + c.Name] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = Gunslinger("HolsterWitness", from, 1, 20);
                actor.IsBrainActive = false;
                UnitEntityData hostile = ThreateningFoe(actor, from + Vector3.forward * 1.3f, !c.SecondFoe);
                UnitEntityData second = c.SecondFoe ? ThreateningFoe(actor, from + Vector3.right * 1.3f, false) : null;
                ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
                var secondary = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.SecondaryHand.InsertItem(secondary);
                actor.View.HandsEquipment.UpdateAll();
                HandlingFeats(actor);
                if (c.Lightning)
                {
                    object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
                    actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
                    AddFeat(actor, RapidReloadPistolChoice);
                }
                var ammunition = new AmmunitionScope();
                var counter = new RollCounter { Attacker = hostile, Target = actor };
                var counter2 = second == null ? null : new RollCounter { Attacker = second, Target = actor };
                IDisposable subscription = EventBus.Subscribe(counter);
                IDisposable subscription2 = counter2 == null ? null : EventBus.Subscribe(counter2);
                try
                {
                    ammunition.Exactly(4, 4, 0);
                    SetRounds(primary, false);
                    SetRounds(secondary, true);
                    if (!c.Survive)
                    {
                        actor.Descriptor.State.Immortality.Release();
                        actor.Descriptor.Damage = Math.Max(0, actor.Descriptor.Stats.HitPoints.ModifiedValue - 1);
                    }
                    else actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
                    foreach (object w in Engage(actor, hostile)) yield return w;
                    if (second != null) foreach (object w in Engage(actor, second)) yield return w;
                    row["foeBudgetBefore"] = hostile.CombatState.AttackOfOpportunityCount;
                    row["ammunitionBefore"] = ammunition.Counts();
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    actor.CombatState.Cooldown.SwiftAction = 0f;
                    BlueprintAbility ability = c.Lightning
                        ? (BlueprintAbility)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload"), "Ability")
                        : (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                    UnitUseAbility use = Use(actor, ability, actor, row);
                    double started = Now();
                    yield return Until(c.Name, () => (use.IsFinished && (use.ExecutionProcess == null || use.ExecutionProcess.IsEnded)) || Now() > started + 14, 30);
                    yield return GameSeconds(1.0);
                    row["result"] = Used(use);
                    row["foeReactions"] = counter.Count;
                    row["secondFoeReactions"] = counter2 == null ? (JToken)null : counter2.Count;
                    row["foeBudgetAfter"] = hostile.CombatState.AttackOfOpportunityCount;
                    row["actorCanAct"] = actor.Descriptor.State.CanAct;
                    row["primaryAfter"] = Loaded(primary);
                    row["ammunitionAfter"] = ammunition.Counts();
                    if (c.Lightning)
                        row["lightningMarkerOn"] = OnUnit(actor, (BlueprintBuff)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload"), "UsedMarker")) != null;
                }
                finally
                {
                    subscription.Dispose();
                    subscription2?.Dispose();
                    ammunition.Dispose();
                    actor.Descriptor.Damage = 0;
                    if (!c.Survive) actor.Descriptor.State.Immortality.Retain();
                }
                if (second != null) { RemoveWitness(second); spawned.Remove(second); observer.Units.Remove(second); }
                ReleaseWitness(actor, hostile);
            }
        }

        // ---- a full attack whose free holster provokes a reaction that drops the actor (first shot and a later shot) ----

        private IEnumerable<object> FullAttackHolsterCases(Vector3 from, Vector3 to, JObject rows)
        {
            foreach (var c in new[] { new { First = true, Survive = false }, new { First = false, Survive = false }, new { First = true, Survive = true } })
            {
                bool firstShot = c.First;
                var row = new JObject();
                rows["fullAttackHolster-" + (firstShot ? "first-shot" : "later-shot") + (c.Survive ? "-survivor" : "")] = row;
                row["fixture"] = "two pistols, paper cartridges with Rapid Reload (free reload), Gun Twirling's free holster with Quick Draw, auto-use on; an adjacent Combat Reflexes foe with a sure hit; the actor at 1 hit point without fixture immortality";
                Game.Instance.IsPaused = true;
                UnitEntityData actor = DualWitness("FullHolsterWitness", from, to, out UnitEntityData target,
                    out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
                UnitEntityData foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
                var ammunition = new AmmunitionScope();
                var counter = new RollCounter { Attacker = foe, Target = actor };
                IDisposable subscription = EventBus.Subscribe(counter);
                try
                {
                    HandlingFeats(actor);
                    AddFeat(actor, RapidReloadPistolChoice);
                    PaperMode(actor, true);
                    AutoUseReload(actor);
                    ammunition.Exactly(0, 0, 6);
                    SetRounds(primary, !firstShot);
                    SetRounds(secondary, firstShot);
                    foreach (object w in Engage(actor, foe)) yield return w;
                    if (c.Survive) actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
                    else
                    {
                        actor.Descriptor.State.Immortality.Release();
                        actor.Descriptor.Damage = Math.Max(0, actor.Descriptor.Stats.HitPoints.ModifiedValue - 1);
                    }
                    row["foeBudgetBefore"] = foe.CombatState.AttackOfOpportunityCount;
                    row["before"] = Pair(primary, secondary);
                    row["ammunitionBefore"] = ammunition.Counts();
                    Fight(actor, target);
                    int before = observer.Shots.Count;
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    var command = new UnitAttack(target) { ForceFullAttack = true };
                    command.IgnoreCooldown(null);
                    actor.Commands.Run(command);
                    double started = Now();
                    yield return Until("full attack holster", () => command.IsFinished || Now() > started + 14, 60);
                    yield return GameSeconds(1.0);
                    row["commandResult"] = command.Result.ToString();
                    row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
                    row["foeReactions"] = counter.Count;
                    row["foeBudgetAfter"] = foe.CombatState.AttackOfOpportunityCount;
                    row["actorCanAct"] = actor.Descriptor.State.CanAct;
                    row["after"] = Pair(primary, secondary);
                    row["ammunitionAfter"] = ammunition.Counts();
                }
                finally
                {
                    subscription.Dispose();
                    ammunition.Dispose();
                    actor.Descriptor.Damage = 0;
                    if (!c.Survive) actor.Descriptor.State.Immortality.Retain();
                }
                RemoveWitness(foe); spawned.Remove(foe); observer.Units.Remove(foe);
                ReleaseWitness(actor, target);
            }
        }

        // ---- Stunning Shot bound to the off hand at Gunslinger 19 (15 as a refusal control) ----

        private IEnumerable<object> StunningShotCases(Vector3 from, Vector3 to, JObject rows)
        {
            foreach (int level in new[] { 15, 19 })
            {
                var row = new JObject();
                rows["stunningShot-level" + level] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = DualWitness("StunningWitness", from, to, out UnitEntityData target,
                    out ItemEntityWeapon primary, out ItemEntityWeapon secondary, level);
                object stunning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "StunningShot");
                var arm = (BlueprintAbility)Member(stunning, "Ability");
                var marker = (BlueprintBuff)Member(stunning, "ArmedMarker");
                try
                {
                    row["classLevel"] = actor.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>("class"));
                    row["granted"] = actor.Descriptor.Abilities.GetAbility(arm) != null;
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                    var grit = Blueprint<BlueprintAbilityResource>("grit");
                    actor.Descriptor.Resources.Spend(grit, Math.Max(0, actor.Descriptor.Resources.GetResourceAmount(grit) - 2));
                    row["gritBefore"] = GritOf(actor);
                    SelectionToggle(actor).IsOn = true;
                    yield return GameSeconds(0.3);
                    if (actor.Descriptor.Abilities.GetAbility(arm) == null) { row["refused"] = "not granted"; }
                    else
                    {
                        row["availableToArm"] = Available(actor, arm);
                        actor.CombatState.Cooldown.SwiftAction = 0f;
                        actor.CombatState.Cooldown.StandardAction = 0f;
                        UnitUseAbility arming = Use(actor, arm, actor, row);
                        double started = Now();
                        yield return Until("arm", () => arming.IsFinished || Now() > started + 6, 30);
                        yield return GameSeconds(0.3);
                        row["markerArmed"] = OnUnit(actor, marker) != null;
                        SelectionToggle(actor).IsOn = false;
                        Fight(actor, target);
                        foreach (bool offHand in new[] { false, true })
                        {
                            var shot = new JObject();
                            row[offHand ? "offHandShot" : "mainHandShot"] = shot;
                            if (offHand) SetRounds(primary, false);
                            int before = observer.Shots.Count;
                            actor.CombatState.Cooldown.StandardAction = 0f;
                            var command = new UnitAttack(target) { IsSingleAttack = true };
                            command.IgnoreCooldown(null);
                            actor.Commands.Run(command);
                            started = Now();
                            yield return Until("armed shot", () => command.IsFinished || Now() > started + 8, 30);
                            yield return GameSeconds(0.4);
                            shot["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
                            shot["markerStillArmed"] = OnUnit(actor, marker) != null;
                            shot["grit"] = GritOf(actor);
                            shot["targetStunned"] = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == (BlueprintBuff)Member(stunning, "Stunned"));
                        }
                    }
                }
                finally { }
                ReleaseWitness(actor, target);
            }
        }

        // ---- a selected repair whose choice changes while queued ----

        private IEnumerable<object> SelectedRepairCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["selectedRepair"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("RepairWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var kit = (BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            var inventory = Game.Instance.Player.Inventory;
            int kitsBefore = inventory.Count(kit);
            if (kitsBefore == 0) inventory.Add(kit, 1);
            try
            {
                SetState(primary, StateOf(0, "Broken"));
                SetState(secondary, StateOf(0, "Broken"));
                // Repair Firearm is refused in combat: remove the hostile and end combat for every unit.
                RemoveWitness(target); spawned.Remove(target); observer.Units.Remove(target);
                foreach (UnitEntityData unit in Game.Instance.State.Units.Where(u => u != null && u.IsInCombat).ToArray())
                    unit.CombatState.LeaveCombat();
                double settle = Now();
                yield return Until("party out of combat", () => !Game.Instance.Player.IsInCombat || Now() > settle + 6, 30);
                row["actorInCombat"] = actor.IsInCombat;
                row["partyInCombat"] = Game.Instance.Player.IsInCombat;
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                var repair = (BlueprintAbility)ProductStatic(Bootstrap, "RepairTestMusketAbility");
                row["granted"] = actor.Descriptor.Abilities.GetAbility(repair) != null;
                var reasons = new JArray();
                row["unavailableReasons"] = reasons;
                var fact = actor.Descriptor.Abilities.GetAbility(repair);
                if (fact != null)
                    foreach (var component in repair.ComponentsArray.Where(c => c != null))
                    {
                        var isAvailable = component.GetType().GetMethod("IsAvailableFor", Any);
                        var reason = component.GetType().GetMethod("GetReasonFor", Any);
                        if (isAvailable == null) continue;
                        bool ok = (bool)isAvailable.Invoke(component, new object[] { new Kingmaker.UnitLogic.Abilities.AbilityData(fact) });
                        reasons.Add(component.GetType().Name + ":" + ok + (ok || reason == null ? "" : ":" + reason.Invoke(component, new object[] { new Kingmaker.UnitLogic.Abilities.AbilityData(fact) })));
                    }
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                row["boundBefore"] = "off hand (toggle on)";
                UnitUseAbility use = Use(actor, repair, actor, row);
                // The choice changes while the command is queued: it must still repair the pistol chosen at creation.
                SelectionToggle(actor).IsOn = false;
                double started = Now();
                yield return Until("selected repair", () => (use.IsFinished && (use.ExecutionProcess == null || use.ExecutionProcess.IsEnded)) || Now() > started + 14, 30);
                yield return GameSeconds(0.4);
                row["result"] = Used(use);
                row["after"] = Pair(primary, secondary);
            }
            finally
            {
                int extra = inventory.Count(kit) - kitsBefore;
                if (extra > 0) inventory.Remove(kit, extra);
            }
            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            RemoveWitness(actor);
            spawned.Remove(actor);
        }

        /// <summary>The selected-pistol repair alone, out of combat from the start (no hostile is ever spawned).</summary>
        private IEnumerator<object> DualPistolSelectedRepair()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["repair"] = rows;
            foreach (string mode in new[] { "toggle-on-then-off-while-queued", "identical-replacement-while-queued" })
            {
                var row = new JObject();
                rows[mode] = row;
                UnitEntityData actor = Gunslinger("RepairOnlyWitness", Near(2f, 0f), 1, 20);
                actor.IsBrainActive = false;
                ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
                var secondary = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.SecondaryHand.InsertItem(secondary);
                actor.View.HandsEquipment.UpdateAll();
                var kit = (BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
                var inventory = Game.Instance.Player.Inventory;
                int kitsBefore = inventory.Count(kit);
                if (kitsBefore == 0) inventory.Add(kit, 1);
                ItemEntityWeapon replacement = null;
                try
                {
                    SetState(primary, StateOf(0, "Broken"));
                    SetState(secondary, StateOf(0, "Broken"));
                    SelectionToggle(actor).IsOn = true;
                    yield return GameSeconds(0.3);
                    row["partyInCombat"] = Game.Instance.Player.IsInCombat;
                    var repair = (BlueprintAbility)ProductStatic(Bootstrap, "RepairTestMusketAbility");
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    UnitUseAbility use = Use(actor, repair, actor, row);
                    if (mode == "toggle-on-then-off-while-queued") SelectionToggle(actor).IsOn = false;
                    else
                    {
                        actor.Body.SecondaryHand.RemoveItem(false);
                        replacement = new ItemEntityWeapon(Firearm("Pistol"));
                        actor.Body.SecondaryHand.InsertItem(replacement);
                        SetState(replacement, StateOf(0, "Broken"));
                    }
                    double started = Now();
                    yield return Until("selected repair", () => (use.IsFinished && (use.ExecutionProcess == null || use.ExecutionProcess.IsEnded)) || Now() > started + 14, 30);
                    yield return GameSeconds(0.4);
                    row["result"] = Used(use);
                    row["after"] = Pair(primary, secondary);
                    row["replacementAfter"] = replacement == null ? null : FullState(replacement);
                    row["kitsAfter"] = inventory.Count(kit);
                }
                finally
                {
                    int extra = inventory.Count(kit) - kitsBefore;
                    if (extra > 0) inventory.Remove(kit, extra);
                    if (replacement != null && replacement.Wielder == null) replacement.Dispose();
                }
                RemoveWitness(actor); spawned.Remove(actor); observer.Units.Remove(actor);
            }
        }

        // ---- sheathing: only a voluntary put-away provokes ----

        private IEnumerable<object> SheathingCases(Vector3 from, JObject rows)
        {
            foreach (string mode in new[] { "put-away-into-inventory", "dropped", "inactive-set-change" })
            {
                var row = new JObject();
                rows["sheathing-" + mode] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = Gunslinger("SheathWitness", from, 1, 20);
                actor.IsBrainActive = false;
                UnitEntityData hostile = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
                ItemEntityWeapon sword = Equip(actor, ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem));
                actor.View.HandsEquipment.UpdateAll();
                var counter = new RollCounter { Attacker = hostile, Target = actor };
                IDisposable subscription = EventBus.Subscribe(counter);
                try
                {
                    foreach (object w in Engage(actor, hostile)) yield return w;
                    yield return GameSeconds(0.6);
                    if (mode == "put-away-into-inventory")
                    {
                        actor.Body.PrimaryHand.RemoveItem(false);
                        Game.Instance.Player.Inventory.Add(sword);
                    }
                    else if (mode == "dropped")
                    {
                        actor.Body.PrimaryHand.RemoveItem(false);
                        sword.Collection?.Remove(sword);
                        row["droppedItemHeldAnywhere"] = sword.Collection != null;
                    }
                    else
                    {
                        int other = (actor.Body.CurrentHandEquipmentSetIndex + 1) % actor.Body.HandsEquipmentSets.Count;
                        actor.Body.HandsEquipmentSets[other].PrimaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
                        actor.Body.HandsEquipmentSets[other].PrimaryHand.RemoveItem(false);
                    }
                    yield return GameSeconds(3.0);
                    row["reactions"] = counter.Count;
                }
                finally
                {
                    subscription.Dispose();
                    if (sword.Collection != null && sword.Collection == Game.Instance.Player.Inventory) Game.Instance.Player.Inventory.Remove(sword);
                }
                ReleaseWitness(actor, hostile);
            }
        }
    }
}
