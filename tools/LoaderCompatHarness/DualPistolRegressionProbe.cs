using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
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
    /// a native shortbow (its arrow keeps its renderers) and melee two-weapon fighting with two native shortswords
    /// (native penalties, untouched by the dual-pistol filter). Records rolls, bonuses, rounds and projectile renderers.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string NativeShortbowItem = "6d40d84e239bdf345b349ff52e3c00a9";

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
                foreach (object w in RegressionShot("native-shortbow", ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortbowItem), null, false, from, to, rows)) yield return w;
                var sword = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem);
                foreach (object w in RegressionShot("melee-two-shortswords", sword, sword, false, from, from + (to - from).normalized * 1.3f, rows)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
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
