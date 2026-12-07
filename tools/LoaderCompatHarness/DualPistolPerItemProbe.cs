using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Per-item integration (R1-F17), on labeled synthetic fixtures: with a named pistol in one hand and an ordinary pistol
    /// in the other, each hand's native attack and damage breakdown (Weapon Focus, Gun Training, Point-Blank Shot, Precise
    /// Shot, Deadly Aim, enhancement), the touch-AC boundary near and beyond the first range increment from real native
    /// attack rolls, and regression checks for a native bow and the legacy Advanced Revolver's recognition.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string AdvancedRevolverGuid = "8ed461fbcc154c51b07e5549211e9f5e";

        private IEnumerator<object> DualPistolPerItem()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["perItem"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("breakdown", rows, () => PerHandBreakdown(from, to, rows))) yield return w;
                foreach (object w in Round2Step("touch", rows, () => TouchBoundary(from, to, rows))) yield return w;
                foreach (object w in Round2Step("regression", rows, () => BowAndRevolver(from, to, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private static JObject Breakdown(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon weapon)
        {
            var stats = Rulebook.Trigger(new RuleCalculateWeaponStats(actor, weapon));
            var noTarget = Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(actor, weapon, 0));
            var withTarget = Rulebook.Trigger(new RuleCalculateAttackBonus(actor, target, weapon, 0));
            return new JObject
            {
                ["item"] = weapon.Blueprint.name,
                ["enhancement"] = weapon.EnchantmentValue,
                ["damageBonus"] = stats.BonusDamage,
                ["criticalEdge"] = stats.CriticalEdge,
                ["criticalMultiplier"] = stats.CriticalMultiplier,
                ["damageDice"] = stats.DamageDescription.Count == 0 ? null : stats.DamageDescription[0].Dice.ToString(),
                ["attackBonusWithoutTarget"] = noTarget.Result - 100,
                ["attackBonusAgainstTarget"] = withTarget.Result - 100,
                ["attackBonusSources"] = new JArray(noTarget.BonusSources.Select(b => (b.Source == null ? "?" : b.Source.Name) + ":" + b.Bonus))
            };
        }

        private IEnumerable<object> PerHandBreakdown(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["breakdown"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("PerItemWitness", from, from + (to - from).normalized * 4f, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            row["fixture"] = "synthetic level-1 Gunslinger; feats added directly; target 4 m away (inside 30 ft)";
            try
            {
                actor.Body.PrimaryHand.RemoveItem(false);
                primary = new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(DuelistsRebuttalGuid));
                actor.Body.PrimaryHand.InsertItem(primary);
                actor.View.HandsEquipment.UpdateAll();
                var before = new JObject { ["primary"] = Breakdown(actor, target, primary), ["secondary"] = Breakdown(actor, target, secondary) };
                row["withoutFeats"] = before;
                AddFeat(actor, WeaponFocusParametrized, PistolFocusParam());
                var gunTraining = FeatureNamed("KMG_GunTraining_Pistol");
                if (gunTraining != null) actor.Descriptor.Progression.Features.AddFeature(gunTraining);
                var pointBlank = FeatureNamed("PointBlankShot");
                if (pointBlank != null) actor.Descriptor.Progression.Features.AddFeature(pointBlank);
                var precise = FeatureNamed("PreciseShot");
                if (precise != null) actor.Descriptor.Progression.Features.AddFeature(precise);
                var deadlyAim = FeatureNamed("DeadlyAimFeature", "DeadlyAim");
                if (deadlyAim != null) actor.Descriptor.Progression.Features.AddFeature(deadlyAim);
                foreach (ActivatableAbility toggle in actor.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>()
                    .Where(a => a.Blueprint.name.IndexOf("DeadlyAim", StringComparison.OrdinalIgnoreCase) >= 0))
                    toggle.IsOn = true;
                yield return GameSeconds(0.3);
                row["featsFound"] = new JObject { ["gunTrainingPistol"] = gunTraining != null, ["pointBlankShot"] = pointBlank != null,
                    ["preciseShot"] = precise != null, ["deadlyAim"] = deadlyAim != null };
                row["withFeats"] = new JObject { ["primary"] = Breakdown(actor, target, primary), ["secondary"] = Breakdown(actor, target, secondary) };
            }
            finally { }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> TouchBoundary(Vector3 from, Vector3 to, JObject rows)
        {
            foreach (float meters in new[] { 4f, 9.5f })
            {
                string key = "touch-at-" + meters.ToString("0.0") + "m";
                var row = new JObject();
                rows[key] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = DualWitness("TouchWitness", from, from + (to - from).normalized * meters, out UnitEntityData target,
                    out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
                try
                {
                    target.Descriptor.Stats.AC.AddModifier(10, (GameLogicComponent)null, ModifierDescriptor.Armor);
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                    row["distanceFeet"] = Math.Round(actor.DistanceTo(target) * FeetPerMeter, 1);
                    row["targetAc"] = target.Descriptor.Stats.AC.ModifiedValue;
                    row["targetTouchAc"] = Rulebook.Trigger(new RuleCalculateAC(actor, target, AttackType.Touch)).TargetAC;
                    Fight(actor, target);
                    yield return GameSeconds(0.4);
                    int before = observer.Shots.Count;
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    var command = new UnitAttack(target) { IsSingleAttack = true };
                    command.IgnoreCooldown(null);
                    actor.Commands.Run(command);
                    double started = Now();
                    yield return Until(key, () => command.IsFinished || Now() > started + 8, 30);
                    row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                    {
                        ["hand"] = Hand(actor, s.Key.Weapon), ["attackType"] = s.Key.AttackType.ToString(), ["targetAcUsed"] = s.Key.TargetAC
                    }));
                }
                finally { }
                ReleaseWitness(actor, target);
            }
        }

        private IEnumerable<object> BowAndRevolver(Vector3 from, Vector3 to, JObject rows)
        {
            Game.Instance.IsPaused = true;
            var bow = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().FirstOrDefault(b => b != null &&
                (b.name == "StandardShortbow" || b.name == "StandardLongbow"));
            rows["nativeBowFound"] = bow == null ? null : bow.name;
            if (bow != null)
                foreach (object w in RegressionShot("native-bow", bow, null, false, from, to, rows)) yield return w;
            var revolver = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(AdvancedRevolverGuid);
            var row = new JObject();
            rows["advancedRevolver"] = row;
            row["found"] = revolver != null;
            if (revolver == null) yield break;
            UnitEntityData actor = Gunslinger("RevolverWitness", from, 1, 20);
            actor.IsBrainActive = false;
            try
            {
                ItemEntityWeapon first = Equip(actor, revolver);
                var second = new ItemEntityWeapon(revolver);
                actor.Body.SecondaryHand.InsertItem(second);
                yield return GameSeconds(0.3);
                Type resolver = Product(ResolverType);
                row["markedFirearm"] = (bool)resolver.GetMethod("IsMarkedFirearm", Any).Invoke(null, new object[] { first });
                row["earlyPistolFamily"] = (bool)resolver.GetMethod("IsEarlyPistol", Any).Invoke(null, new object[] { first });
                row["dualEarlyPistolsWithTwoRevolvers"] = (bool)resolver.GetMethod("IsDualEarlyPistols", Any).Invoke(null, new object[] { actor.Descriptor });
                row["offHandToggleGranted"] = SelectionToggle(actor) != null;
                row["secondHeld"] = actor.Body.SecondaryHand.MaybeItem != null;
                row["style"] = first.GetAnimationStyle().ToString();
            }
            finally { }
            observer.Units.Remove(actor);
            RemoveWitness(actor);
            spawned.Remove(actor);
        }
    }
}
