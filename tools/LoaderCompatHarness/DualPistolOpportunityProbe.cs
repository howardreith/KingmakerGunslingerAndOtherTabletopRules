using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Attacks of opportunity from early-pistol handling, against an adjacent hostile wielding a native shortsword, with
    /// and without Combat Reflexes: an ordinary reload with a free hand provokes once; with two pistols, Gun Twirling's
    /// free holster plus the reload are two provoking actions (a foe with two remaining attacks of opportunity takes
    /// both, a foe with one takes one); a Quick Draw draw provokes nothing. Counts the hostile's actual attack rolls.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string NativeShortswordItem = "57c8994d1f1becf49ac4f642e5d8ca9d";
        private const string CombatReflexesFeat = "0f8939ae6f220984e8fb568abbdfba95";

        private sealed class RollCounter : IGlobalRulebookHandler<RuleAttackWithWeapon>
        {
            internal UnitEntityData Attacker, Target;
            internal int Count;
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (evt != null && evt.Initiator == Attacker && evt.Target == Target) Count++;
            }
        }

        private IEnumerator<object> DualPistolOpportunity()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var cases = new JObject();
            Record["opportunity"] = cases;
            var silenced = SilenceOthers();
            try
            {
                foreach (bool reflexes in new[] { false, true })
                {
                    foreach (object w in OpportunityCase("single-pistol-reload", from, reflexes, twoPistols: false, cases)) yield return w;
                    foreach (object w in OpportunityCase("gun-twirling-holster-and-reload", from, reflexes, twoPistols: true, cases)) yield return w;
                    foreach (object w in OpportunityCase("quick-draw-draw", from, reflexes, twoPistols: true, cases, drawOnly: true)) yield return w;
                    foreach (object w in OpportunityCase("set-switch-stows-two-pistols", from, reflexes, twoPistols: true, cases, stowBySwitch: true)) yield return w;
                    foreach (object w in OpportunityCase("set-switch-stows-shortsword", from, reflexes, twoPistols: false, cases, stowBySwitch: true, meleeStow: true)) yield return w;
                }
                foreach (object w in OpportunityCase("reload-interrupted-by-incapacitating-reaction", from, false, twoPistols: false, cases, incapacitate: true)) yield return w;
                {
                }
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> OpportunityCase(string name, Vector3 from, bool reflexes, bool twoPistols, JObject cases, bool drawOnly = false, bool stowBySwitch = false,
            bool meleeStow = false, bool incapacitate = false)
        {
            Game.Instance.IsPaused = true;
            string key = name + (reflexes ? "-combat-reflexes" : "-one-opportunity");
            var row = new JObject();
            cases[key] = row;
            UnitEntityData actor = Gunslinger("OpportunityWitness", from, 1, 20);
            UnitEntityData hostile = SpawnHostile(actor, from + Vector3.forward * 1.3f);
            hostile.IsBrainActive = false;
            actor.IsBrainActive = false;
            var sword = new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem));
            hostile.Body.PrimaryHand.InsertItem(sword);
            hostile.Descriptor.Stats.Dexterity.BaseValue = 18;
            if (reflexes) AddFeat(hostile, CombatReflexesFeat);
            ItemEntityWeapon primary = Equip(actor, meleeStow
                ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem) : Firearm("Pistol"));
            ItemEntityWeapon secondary = null;
            if (twoPistols)
            {
                secondary = new ItemEntityWeapon(Firearm("Pistol"));
                if (!drawOnly) actor.Body.SecondaryHand.InsertItem(secondary);
                var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ?? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
                AddFeat(actor, DazzlingDisplayFeature);
                AddFeat(actor, WeaponFocusParametrized, PistolFocusParam());
                AddFeat(actor, GunTwirlingFeat);
                AddFeat(actor, quickDraw.AssetGuid);
            }
            actor.View.HandsEquipment.UpdateAll();
            hostile.View.HandsEquipment.UpdateAll();
            if (!meleeStow) SetRounds(primary, false);
            if (secondary != null) SetRounds(secondary, true);
            if (incapacitate)
            {
                // The foe's attack of opportunity drops the actor: low hit points, no fixture immortality, a sure hit.
                actor.Descriptor.State.Immortality.Release();
                hostile.Stats.AdditionalAttackBonus.BaseValue = 100;
                actor.Descriptor.Damage = Math.Max(0, actor.Descriptor.Stats.HitPoints.ModifiedValue - 1);
                row["actorHitPointsLeft"] = actor.Descriptor.HPLeft;
            }
            object ammunition = ProductStatic(Bootstrap, "BasicAmmunition");
            var powder = (BlueprintItem)Member(ammunition, "BlackPowder");
            var ball = (BlueprintItem)Member(ammunition, "LeadBall");
            var inventory = Game.Instance.Player.Inventory;
            int powderBefore = inventory.Count(powder), ballBefore = inventory.Count(ball);
            inventory.Add(powder, 2);
            inventory.Add(ball, 2);
            var counter = new RollCounter { Attacker = hostile, Target = actor };
            IDisposable subscription = EventBus.Subscribe(counter);
            try
            {
                Fight(actor, hostile);
                if (!hostile.Memory.Contains(actor)) hostile.Memory.Add(actor);
                hostile.Memory.Add(actor).Visible = true;
                row["hostilePrimary"] = hostile.Body.PrimaryHand.MaybeItem == null ? null : hostile.Body.PrimaryHand.MaybeItem.Blueprint.name;
                yield return Until("engagement", () => actor.CombatState.IsEngaged && hostile.CombatState.CanActInCombat, 10);
                row["hostileCanAct"] = hostile.Descriptor.State.CanAct;
                row["hostileThreatHand"] = Kingmaker.Controllers.Combat.UnitEngagementExtension.GetThreatHand(hostile) != null;
                row["hostileIsEngage"] = Kingmaker.Controllers.Combat.UnitEngagementExtension.IsEngage(hostile, actor);
                row["hostileRemembersActor"] = hostile.Memory.Enemies.Any(e => e.Unit == actor);
                row["hostileInCombat"] = hostile.IsInCombat;
                Game.Instance.IsPaused = true;
                row["engaged"] = actor.CombatState.IsEngaged;
                // The current counter is filled when combat starts; refresh it from the stat (Combat Reflexes was added
                // after the hostile joined), as the native refill does.
                hostile.CombatState.AttackOfOpportunityCount = hostile.Descriptor.Stats.AttackOfOpportunityCount.ModifiedValue;
                row["hostileOpportunityStat"] = hostile.Descriptor.Stats.AttackOfOpportunityCount.ModifiedValue;
                row["hostileOpportunityBudget"] = hostile.CombatState.AttackOfOpportunityCount;
                row["distanceFeet"] = Math.Round(actor.DistanceTo(hostile) * FeetPerMeter, 1);
                if (stowBySwitch)
                {
                    // Both pistols in the active set; the next set is empty. The switch stows two pistols (two holsters).
                    int next = (actor.Body.CurrentHandEquipmentSetIndex + 1) % actor.Body.HandsEquipmentSets.Count;
                    var empty = actor.Body.HandsEquipmentSets[next];
                    empty.PrimaryHand.RemoveItem(false);
                    empty.SecondaryHand.RemoveItem(false);
                    // Let the hands view enter combat, as a player's switch mid-fight would find it.
                    yield return GameSeconds(0.6);
                    row["actorViewInCombat"] = actor.View.HandsEquipment.InCombat;
                    row["actorEngagedBeforeSwitch"] = actor.CombatState.IsEngaged;
                    hostile.CombatState.AttackOfOpportunityCount = hostile.Descriptor.Stats.AttackOfOpportunityCount.ModifiedValue;
                    row["fromSetIndex"] = actor.Body.CurrentHandEquipmentSetIndex;
                    actor.Body.CurrentHandEquipmentSetIndex = next;
                    yield return GameSeconds(4.0);
                    row["toSetIndex"] = actor.Body.CurrentHandEquipmentSetIndex;
                    row["handsEmptyAfter"] = actor.Body.PrimaryHand.MaybeItem == null && actor.Body.SecondaryHand.MaybeItem == null;
                }
                else if (drawOnly)
                {
                    actor.Body.SecondaryHand.InsertItem(secondary);
                    yield return GameSeconds(1.5);
                }
                else
                {
                    var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    var use = Use(actor, reload, actor, row);
                    double t0 = Now();
                    yield return Until(key + " reload", () => use.IsFinished || Now() > t0 + 8, 30);
                    row["reloadResult"] = use.Result.ToString();
                    yield return GameSeconds(4.0);
                }
                row["hostileAttackRolls"] = counter.Count;
                row["primaryAfter"] = meleeStow ? null : Loaded(primary);
                row["actorCanActAfter"] = actor.Descriptor.State.CanAct;
                row["actorUnconsciousAfter"] = actor.Descriptor.State.IsUnconscious;
            }
            finally
            {
                if (incapacitate)
                {
                    actor.Descriptor.Damage = 0;
                    actor.Descriptor.State.Immortality.Retain();
                }
                subscription.Dispose();
                inventory.Remove(powder, inventory.Count(powder) - powderBefore);
                inventory.Remove(ball, inventory.Count(ball) - ballBefore);
                if (secondary != null && secondary.Wielder == null) secondary.Dispose();
            }
            ReleaseWitness(actor, hostile);
        }
    }
}
