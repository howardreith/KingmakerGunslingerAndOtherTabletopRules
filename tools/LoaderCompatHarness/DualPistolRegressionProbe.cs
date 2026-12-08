using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Shields;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Focused regression on the shared paths the dual-pistol work changed: a single pistol (empty off hand), a musket,
    /// a native light crossbow (its bolt keeps its renderers) and melee two-weapon fighting with two native shortswords
    /// (native penalties, untouched by the dual-pistol filter). Records rolls, bonuses, rounds and projectile renderers.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {

        private IEnumerator<object> DualPistolRegression()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["regression"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in RegressionShot("single-pistol", Firearm("Pistol"), null, true, from, to, rows)) yield return w;
                foreach (object w in RegressionShot("musket", Firearm("Musket"), null, true, from, to, rows)) yield return w;
                foreach (object w in RegressionShot("native-light-crossbow", ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid), null, false, from, to, rows)) yield return w;
                var sword = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem);
                foreach (object w in RegressionShot("melee-two-shortswords", sword, sword, false, from, from + (to - from).normalized * 1.3f, rows)) yield return w;
                rows["single-pistol-reload-hands"] = SinglePistolReloadHands(from);
            }
            finally
            {
                Restore(silenced);
            }
        }

        /// <summary>
        /// A single empty pistol with the other hand empty, holding a native buckler, a native heavy shield, or a native
        /// shortsword: the free-hand reload rule applied to one-handed firearms. Shields are chosen at run time by their
        /// native proficiency group and recorded by name and GUID.
        /// </summary>
        private JObject SinglePistolReloadHands(Vector3 from)
        {
            var result = new JObject();
            BlueprintItemShield buckler = null, heavy = null;
            foreach (BlueprintItemShield shield in ResourcesLibrary.GetBlueprints<BlueprintItemShield>().OrderBy(b => b.AssetGuid, StringComparer.Ordinal))
            {
                var group = shield.ArmorComponent == null || shield.ArmorComponent.Type == null ? (ArmorProficiencyGroup?)null : shield.ArmorComponent.Type.ProficiencyGroup;
                if (buckler == null && group == ArmorProficiencyGroup.Buckler) buckler = shield;
                if (heavy == null && group == ArmorProficiencyGroup.HeavyShield) heavy = shield;
            }
            var offHands = new List<KeyValuePair<string, Kingmaker.Blueprints.Items.BlueprintItem>>
            {
                new KeyValuePair<string, Kingmaker.Blueprints.Items.BlueprintItem>("empty", null),
                new KeyValuePair<string, Kingmaker.Blueprints.Items.BlueprintItem>("buckler", buckler),
                new KeyValuePair<string, Kingmaker.Blueprints.Items.BlueprintItem>("heavy-shield", heavy),
                new KeyValuePair<string, Kingmaker.Blueprints.Items.BlueprintItem>("shortsword", ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem))
            };
            foreach (var entry in offHands)
            {
                UnitEntityData actor = Gunslinger("ReloadHandsWitness", from, 1, 20);
                actor.IsBrainActive = false;
                ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                ItemEntity off = null;
                if (entry.Value != null)
                {
                    off = entry.Value.CreateEntity();
                    actor.Body.SecondaryHand.InsertItem(off);
                }
                SetRounds(pistol, false);
                object ammunition = ProductStatic(Bootstrap, "BasicAmmunition");
                var inventory = Game.Instance.Player.Inventory;
                var powder = (Kingmaker.Blueprints.Items.BlueprintItem)Member(ammunition, "BlackPowder");
                var ball = (Kingmaker.Blueprints.Items.BlueprintItem)Member(ammunition, "LeadBall");
                int powderBefore = inventory.Count(powder), ballBefore = inventory.Count(ball);
                inventory.Add(powder, 1);
                inventory.Add(ball, 1);
                try
                {
                    JObject row = EvaluateReload(actor);
                    row["offHandItem"] = off == null ? null : off.Blueprint.name;
                    row["offHandGuid"] = off == null ? null : off.Blueprint.AssetGuid;
                    row["offHandHeld"] = actor.Body.SecondaryHand.MaybeItem != null;
                    result[entry.Key] = row;
                }
                finally
                {
                    inventory.Remove(powder, inventory.Count(powder) - powderBefore);
                    inventory.Remove(ball, inventory.Count(ball) - ballBefore);
                }
                observer.Units.Remove(actor);
                RemoveWitness(actor);
                spawned.Remove(actor);
            }
            return result;
        }

        private IEnumerable<object> RegressionShot(string name, BlueprintItemWeapon primaryBlueprint, BlueprintItemWeapon secondaryBlueprint,
            bool firearm, Vector3 from, Vector3 to, JObject rows)
        {
            Game.Instance.IsPaused = true;
            var row = new JObject();
            rows[name] = row;
            UnitEntityData actor = Gunslinger("RegressionWitness", from, 1, 20);
            UnitEntityData target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            observer.Shooters.Add(actor);
            ItemEntityWeapon primary = Equip(actor, primaryBlueprint);
            ItemEntityWeapon secondary = null;
            if (secondaryBlueprint != null)
            {
                secondary = new ItemEntityWeapon(secondaryBlueprint);
                actor.Body.SecondaryHand.InsertItem(secondary);
            }
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            if (firearm) SetRounds(primary, true);
            row["primary"] = primary.Blueprint.name;
            row["secondary"] = secondary == null ? null : secondary.Blueprint.name;
            row["style"] = primary.GetAnimationStyle().ToString();
            DualProjectileTrace trace = null;
            try
            {
                Fight(actor, target);
                yield return GameSeconds(0.6);
                trace = new DualProjectileTrace(actor, Camera.main, _ => { });
                row["launches"] = trace.Launches;
                row["flightFrames"] = trace.Frames;
                int before = observer.Shots.Count;
                if (firearm) QueueNatural(19);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var command = new UnitAttack(target);
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until(name, () => { trace.SampleFlight(); return command.IsFinished || Now() > started + 10d; }, 60);
                CancelNatural();
                row["commandResult"] = command.Result.ToString();
                row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                {
                    ["hand"] = Hand(actor, s.Key.Weapon), ["attackBonusWithoutAdditional100"] = s.Key.AttackBonus - 100, ["result"] = s.Key.Result.ToString()
                }));
                if (firearm) row["roundsAfter"] = Loaded(primary);
            }
            finally
            {
                CancelNatural();
                trace?.Dispose();
            }
            ReleaseWitness(actor, target);
        }
    }
}
