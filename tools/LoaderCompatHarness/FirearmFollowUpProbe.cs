using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.Selection;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.Equipment;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The reports made against v0.0.217, each through the game's own level-up controller, commands, combat log, labels or
    /// inventory character. "product" is "baseline" (record only) or "candidate" (record and judge), so one script measures
    /// the released behavior and the repaired one from the same starting state.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string FighterClassGuid = "48ac8db94d5de7645906c7d0ad3bcfbd";
        private const string WeaponSpecializationGuid = "31470b17e8446ae4ea0dacd6c5817d86";
        private const string PointBlankMasterGuid = "05a3b543b0a0a0346a5061e90f293f0b";
        private const string ExtraDiscoveryGuid = "5d506b45f1ed4d739c7703d3ed5e2fdd";
        private const string NativeDiscoveryGuid = "cd86c437488386f438dcc9ae727ea2a6";
        private static readonly string[] FirearmKindNames = { "Pistol", "Musket", "Blunderbuss" };

        // ---- level-up through the game's controller ----

        private static LevelUpController OpenLevel(UnitEntityData unit, BlueprintCharacterClass characterClass)
        {
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
            if (!controller.SelectClass(characterClass, false)) { controller.Cancel(); throw new InvalidOperationException("the level-up controller refused " + characterClass.name); }
            controller.ApplyClassMechanics();
            return controller;
        }

        private static void CommitLevel(LevelUpController controller, UnitEntityData unit)
        {
            try { typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { unit.Descriptor }); }
            finally { controller.Cancel(); }
        }

        private static void Gain(UnitEntityData unit, BlueprintCharacterClass characterClass, int levels)
        {
            for (int level = 0; level < levels; level++) CommitLevel(OpenLevel(unit, characterClass), unit);
        }

        private static BlueprintParametrizedFeature Root(string guid) => ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(guid);

        private static bool IsChoice(IFeatureSelectionItem item, string weapon)
        {
            if (item?.Param == null) return false;
            FeatureParam param = item.Param;
            if (FirearmKindNames.Contains(weapon)) return param.Blueprint != null && param.Blueprint.name.IndexOf(weapon, StringComparison.Ordinal) >= 0;
            return param.Blueprint == null && param.WeaponCategory.HasValue && param.WeaponCategory.Value.ToString() == weapon;
        }

        private static FeatureParam Choice(BlueprintParametrizedFeature root, string weapon)
        {
            IFeatureSelectionItem item = root.Items.FirstOrDefault(value => IsChoice(value, weapon));
            if (item == null) throw new InvalidOperationException(root.name + " has no choice for " + weapon);
            return item.Param;
        }

        private static Feature Give(UnitEntityData unit, string root, string weapon)
        {
            BlueprintParametrizedFeature blueprint = Root(root);
            Feature feature = unit.Descriptor.Progression.Features.AddFeature(blueprint, null);
            feature.Param = Choice(blueprint, weapon);
            feature.Deactivate();
            feature.Activate();
            return feature;
        }

        private static bool Has(UnitDescriptor unit, string root, string weapon)
        {
            BlueprintParametrizedFeature blueprint = Root(root);
            FeatureParam wanted;
            try { wanted = Choice(blueprint, weapon); } catch (InvalidOperationException) { return false; }
            return unit.Progression.Features.Enumerable.Any(fact => ReferenceEquals(fact.Blueprint, blueprint) && fact.Param != null &&
                ReferenceEquals(fact.Param.Blueprint, wanted.Blueprint) && fact.Param.WeaponCategory == wanted.WeaponCategory);
        }

        /// <summary>Every open selection that lists this feat, and which of the named weapons the game lets the character pick.</summary>
        private static JObject OfferedChoices(LevelUpController controller, string rootGuid, params string[] weapons)
        {
            BlueprintParametrizedFeature root = Root(rootGuid);
            var result = new JObject();
            foreach (FeatureSelectionState slot in controller.State.Selections.Where(state => !state.Selected))
            {
                var selection = slot.Selection as BlueprintFeatureSelection;
                if (selection == null) continue;
                var listed = selection.ExtractSelectionItems(controller.Unit, controller.Preview).Where(item => ReferenceEquals(item.Feature, root)).ToArray();
                if (listed.Length == 0) continue;
                var row = new JObject { ["feat"] = listed.Any(item => selection.CanSelect(controller.Preview, controller.State, slot, item)) };
                foreach (string weapon in weapons)
                {
                    IFeatureSelectionItem item = root.ExtractSelectionItems(controller.Unit, controller.Preview).FirstOrDefault(value => IsChoice(value, weapon));
                    row[weapon] = item == null ? "not listed" : root.CanSelect(controller.Preview, controller.State, slot, item) ? "selectable" : "refused";
                }
                result[selection.name] = row;
            }
            return result;
        }

        /// <summary>Picks a feat, or a feat's own choice, in the first open selection that accepts it.</summary>
        private static FeatureSelectionState PickFeat(LevelUpController controller, BlueprintFeature feature, string weapon, JArray route)
        {
            foreach (FeatureSelectionState slot in controller.State.Selections.Where(state => !state.Selected && state.Selection is BlueprintFeatureSelection).ToArray())
            {
                var selection = (BlueprintFeatureSelection)slot.Selection;
                IFeatureSelectionItem item = selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                    .FirstOrDefault(value => ReferenceEquals(value.Feature, feature) && (value.Param == null || weapon != null && IsChoice(value, weapon)));
                if (item == null || !selection.CanSelect(controller.Preview, controller.State, slot, item)) continue;
                if (!controller.SelectFeature(slot, item)) { route.Add(selection.name + ": refused"); continue; }
                route.Add(selection.name + ": " + feature.name);
                if (weapon == null || item.Param != null) return slot;
                FeatureSelectionState child = slot.Next;
                IFeatureSelectionItem choice = child?.Selection?.ExtractSelectionItems(controller.Unit, controller.Preview).FirstOrDefault(value => IsChoice(value, weapon));
                if (choice != null && controller.SelectFeature(child, choice)) { route.Add(feature.name + ": " + weapon); return slot; }
                route.Add(feature.name + ": " + weapon + (choice == null ? " not listed" : " refused"));
                controller.UnselectFeature(slot);
                return null;
            }
            route.Add(feature.name + (weapon == null ? "" : " (" + weapon + ")") + ": no selection accepts it");
            return null;
        }

        // ---- 1: Point-Blank Master ----

        private IEnumerator<object> FollowUpPointBlankMaster()
        {
            Game.Instance.IsPaused = true;
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            var fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClassGuid);
            string[] weapons = { "Pistol", "Musket", "Blunderbuss", "LightCrossbow" };
            var prerequisites = new JObject();
            Record["prerequisites"] = prerequisites;
            Record["requires"] = Root(PointBlankMasterGuid).Prerequisite?.AssetGuid;
            UnitEntityData student = Gunslinger("Student", Near(-3f, 0f), 1, 14);
            student.IsBrainActive = false;
            Gain(student, fighter, 5);
            Judge((string)Record["requires"] == WeaponSpecializationGuid, "Point-Blank Master no longer asks for Weapon Specialization");
            foreach (string owned in new[] { "none" }.Concat(weapons))
            {
                Feature focus = owned == "none" ? null : Give(student, WeaponFocusParametrized, owned);
                Feature specialization = owned == "none" ? null : Give(student, WeaponSpecializationGuid, owned);
                LevelUpController controller = OpenLevel(student, fighter);
                JObject row;
                try { row = OfferedChoices(controller, PointBlankMasterGuid, weapons); }
                finally { controller.Cancel(); }
                prerequisites["specialization-" + owned] = row;
                if (specialization != null) student.Descriptor.RemoveFact(specialization);
                if (focus != null) student.Descriptor.RemoveFact(focus);
                Judge(row.HasValues, "Point-Blank Master is not listed");
                foreach (JProperty selection in row.Properties())
                    foreach (string weapon in weapons)
                        Judge((string)selection.Value[weapon] == (weapon == owned ? "selectable" : "refused"),
                            "with Weapon Specialization (" + owned + "), " + selection.Name + " has " + weapon + " " + selection.Value[weapon]);
                yield return null;
            }

            // Weapon Focus alone never opens it, and a character who may use only one-handed firearms is offered no other.
            foreach (string owned in weapons)
            {
                Feature focus = Give(student, WeaponFocusParametrized, owned);
                LevelUpController controller = OpenLevel(student, fighter);
                JObject row;
                try { row = OfferedChoices(controller, PointBlankMasterGuid, weapons); }
                finally { controller.Cancel(); }
                prerequisites["focus-only-" + owned] = row;
                student.Descriptor.RemoveFact(focus);
                Judge(row.Properties().All(selection => (bool?)selection.Value["feat"] != true && weapons.All(weapon => (string)selection.Value[weapon] != "selectable")),
                    "Weapon Focus (" + owned + ") alone opens Point-Blank Master");
                yield return null;
            }
            UnitEntityData limited = SpawnFriendly("OneHandedOnly", Near(-5f, 0f));
            limited.IsBrainActive = false;
            Level(limited, fighter, null, 5);
            limited.Descriptor.AddFact((BlueprintFeature)Member(ProductStatic(Bootstrap, "ScopedFirearmProficiencies"), "OneHanded"));
            foreach (string owned in new[] { "Pistol", "Musket" })
            {
                Feature focus = Give(limited, WeaponFocusParametrized, owned), specialization = Give(limited, WeaponSpecializationGuid, owned);
                LevelUpController controller = OpenLevel(limited, fighter);
                JObject row;
                try { row = OfferedChoices(controller, PointBlankMasterGuid, weapons); }
                finally { controller.Cancel(); }
                prerequisites["one-handed-proficiency-" + owned] = row;
                limited.Descriptor.RemoveFact(specialization);
                limited.Descriptor.RemoveFact(focus);
                Judge(row.HasValues && row.Properties().All(selection => ((string)selection.Value["Pistol"] == "selectable") == (owned == "Pistol") &&
                    (string)selection.Value["Musket"] != "selectable" && (string)selection.Value["Blunderbuss"] != "selectable"),
                    "one-handed proficiency and " + owned + " Specialization: " + row.ToString(Newtonsoft.Json.Formatting.None));
                yield return null;
            }

            // Gunslinger 1, Fighter 4. Both feats in one level-up: a firearm must be treated as the game treats a crossbow.
            // Then the reported build, already specialized: the pick is first looked at, then taken.
            UnitEntityData builder = Gunslinger("Builder", Near(-3f, 2f), 1, 14);
            builder.IsBrainActive = false;
            Gain(builder, fighter, 3);
            Give(builder, WeaponFocusParametrized, "Pistol");
            Give(builder, WeaponFocusParametrized, "LightCrossbow");
            var build = new JObject();
            Record["build"] = build;
            foreach (string weapon in new[] { "LightCrossbow", "Pistol" })
            {
                LevelUpController controller = OpenLevel(builder, fighter);
                var route = new JArray();
                PickFeat(controller, Root(WeaponSpecializationGuid), weapon, route);
                bool taken = PickFeat(controller, Root(PointBlankMasterGuid), weapon, route) != null;
                build["sameLevel-" + weapon] = new JObject { ["route"] = route, ["taken"] = taken, ["preview"] = Has(controller.Preview, PointBlankMasterGuid, weapon),
                    ["openSelections"] = new JArray(controller.State.Selections.Where(state => !state.Selected).Select(state => (state.Selection as BlueprintScriptableObject)?.name)) };
                controller.Cancel();
                yield return null;
            }
            Judge((bool)build["sameLevel-Pistol"]["taken"] && (bool)build["sameLevel-Pistol"]["preview"] && (bool)build["sameLevel-LightCrossbow"]["taken"], "a pistol's same-level pick differs from a crossbow's: " + build.ToString(Newtonsoft.Json.Formatting.None));
            foreach (string weapon in new[] { "Musket", "Blunderbuss", "LightCrossbow" })
            {
                Feature focus = weapon == "LightCrossbow" ? null : Give(builder, WeaponFocusParametrized, weapon), specialization = Give(builder, WeaponSpecializationGuid, weapon);
                LevelUpController controller = OpenLevel(builder, fighter);
                var route = new JArray();
                bool taken = PickFeat(controller, Root(PointBlankMasterGuid), weapon, route) != null;
                var row = new JObject { ["route"] = route, ["taken"] = taken, ["preview"] = Has(controller.Preview, PointBlankMasterGuid, weapon) };
                build["cancelled-" + weapon] = row;
                controller.Cancel();
                row["ownedAfterCancel"] = Has(builder.Descriptor, PointBlankMasterGuid, weapon);
                builder.Descriptor.RemoveFact(specialization);
                if (focus != null) builder.Descriptor.RemoveFact(focus);
                Judge(taken && (bool)row["preview"] && !(bool)row["ownedAfterCancel"], weapon + ", previewed and cancelled: " + row.ToString(Newtonsoft.Json.Formatting.None));
                yield return null;
            }
            Give(builder, WeaponSpecializationGuid, "Pistol");
            foreach (string pass in new[] { "cancelled", "taken" })
            {
                LevelUpController controller = OpenLevel(builder, fighter);
                var route = new JArray();
                PickFeat(controller, Root(PointBlankMasterGuid), "Pistol", route);
                var row = new JObject { ["route"] = route, ["preview"] = Has(controller.Preview, PointBlankMasterGuid, "Pistol") };
                build[pass] = row;
                if (pass == "taken") CommitLevel(controller, builder); else controller.Cancel();
                row["owned"] = Has(builder.Descriptor, PointBlankMasterGuid, "Pistol");
                row["ownsOtherKind"] = Has(builder.Descriptor, PointBlankMasterGuid, "Musket");
                Judge((bool)row["preview"] && (bool)row["owned"] == (pass == "taken") && !(bool)row["ownsOtherKind"], "the reported build, " + pass + ": " + row.ToString(Newtonsoft.Json.Formatting.None));
                yield return null;
            }

            var shots = new JObject();
            Record["provocation"] = shots;
            var silenced = SilenceOthers();
            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            try
            {
                foreach (object wait in PointBlankShots(shots, ammunition)) yield return wait;
            }
            finally { Restore(silenced); }
        }

        private IEnumerable<object> PointBlankShots(JObject shots, AmmunitionScope ammunition)
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            // name, held, mastered weapon, hits the foe's opportunity expected
            var cases = new[]
            {
                new { Name = "pistol-untrained", Held = "Pistol", Master = (string)null, Provokes = 1 },
                new { Name = "pistol-mastered", Held = "Pistol", Master = "Pistol", Provokes = 0 },
                new { Name = "pistol-musket-mastered", Held = "Pistol", Master = "Musket", Provokes = 1 },
                new { Name = "pistol-crossbow-mastered", Held = "Pistol", Master = "LightCrossbow", Provokes = 1 },
                new { Name = "musket-mastered", Held = "Musket", Master = "Musket", Provokes = 0 },
                new { Name = "blunderbuss-mastered", Held = "Blunderbuss", Master = "Blunderbuss", Provokes = 0 },
                new { Name = "off-hand-pistol-mastered", Held = "OffHand", Master = "Pistol", Provokes = 0 },
                new { Name = "crossbow-untrained", Held = "Crossbow", Master = (string)null, Provokes = 1 },
                new { Name = "crossbow-mastered", Held = "Crossbow", Master = "LightCrossbow", Provokes = 0 },
                new { Name = "crossbow-pistol-mastered", Held = "Crossbow", Master = "Pistol", Provokes = 1 },
                new { Name = "scatter-untrained", Held = "Scatter", Master = (string)null, Provokes = 1 },
                new { Name = "scatter-mastered", Held = "Scatter", Master = "Blunderbuss", Provokes = 0 },
                // A full attack of two shots with a free reload between them: the reload provokes, whatever is mastered; the shots only without it.
                new { Name = "free-reload-untrained", Held = "FreeReload", Master = (string)null, Provokes = 3 },
                new { Name = "free-reload-mastered", Held = "FreeReload", Master = "Pistol", Provokes = 1 },
                new { Name = "pistol-mastered-reload", Held = "Reload", Master = "Pistol", Provokes = 1 }
            };
            UnitEntityData actor = Gunslinger("PointBlank", from, 1, 20);
            UnitEntityData foe = SpawnHostile(actor, from + Vector3.forward * 1.3f);
            actor.IsBrainActive = foe.IsBrainActive = false;
            foe.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
            foe.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            foe.View.HandsEquipment.UpdateAll();
            actor.Descriptor.Proficiencies.Add(WeaponCategory.LightCrossbow);
            // The foe's own answers must not bring a first-level shooter down before the last case.
            actor.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            var counter = new RollCounter { Attacker = foe, Target = actor };
            repairReleases.Add(EventBus.Subscribe(counter).Dispose);
            WatchRepairs(actor);
            Fight(actor, foe);
            foe.Memory.Add(actor).Visible = true;
            Game.Instance.IsPaused = false;
            yield return Until("engagement", () => actor.CombatState.IsEngaged && foe.CombatState.CanActInCombat, 10);
            shots["foe"] = new JObject
            {
                ["engages"] = actor.CombatState.IsEngaged, ["canAct"] = foe.CombatState.CanActInCombat, ["inState"] = foe.IsInState,
                ["threatens"] = Kingmaker.Controllers.Combat.UnitEngagementExtension.IsEngage(foe, actor),
                ["feet"] = Math.Round(actor.DistanceTo(foe) * FeetPerMeter, 1), ["turnBased"] = CombatController.IsInTurnBasedCombat()
            };
            foreach (var test in cases)
            {
                // The unfixed build has no such choice to give.
                if (Id("product") == "baseline" && test.Master != null && test.Master != "LightCrossbow") continue;
                bool scatter = test.Held == "Scatter", free = test.Held == "FreeReload", reload = test.Held == "Reload", offHand = test.Held == "OffHand", crossbow = test.Held == "Crossbow";
                ItemSlot.IgnoreLock.Retain();
                ItemEntityWeapon weapon;
                try
                {
                    weapon = Equip(actor, crossbow ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid)
                        : offHand ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem) : Firearm(reload || free ? "Pistol" : scatter ? "Blunderbuss" : test.Held));
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
                    if (offHand) actor.Body.SecondaryHand.InsertItem(weapon = new ItemEntityWeapon(Firearm("Pistol")));
                }
                finally { ItemSlot.IgnoreLock.Release(); }
                if (!crossbow) SetRounds(weapon, !reload);
                Kingmaker.EntitySystem.Stats.ModifiableValue.Modifier secondShot = free ? actor.Descriptor.Stats.BaseAttackBonus.AddModifier(6, (GameLogicComponent)null, ModifierDescriptor.None) : null;
                Feature rapid = free ? AddFeat(actor, RapidReloadPistolChoice) : null;
                PaperMode(actor, free);
                if (free) { ammunition.Exactly(20, 20, 5); AutoUseReload(actor); } else actor.AutoUseAbility = null;
                Feature feature = test.Master == null ? null : Give(actor, PointBlankMasterGuid, test.Master);
                actor.View.HandsEquipment.UpdateAll();
                actor.View.HandsEquipment.ForceSwitch(true);
                yield return GameSeconds(1.2);
                var row = new JObject { ["held"] = weapon.Blueprint.name };
                shots[test.Name] = row;
                // More than any case may use, so that a second provocation is seen and not merely unpaid.
                const int budget = 4;
                foe.CombatState.AttackOfOpportunityCount = budget;
                counter.Count = 0;
                repairWatch.Clear();
                actor.Commands.InterruptAll(true);
                actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                double started = Now();
                if (reload)
                {
                    ammunition.Exactly(2, 2, 0);
                    var use = Use(actor, (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"), actor, row);
                    yield return Until(test.Name, () => use.IsFinished || Now() > started + 8, 30);
                    yield return GameSeconds(1.0);
                    row["reloadOpportunities"] = counter.Count;
                    row["loadedAfter"] = Loaded(weapon);
                    // The shot that follows the same reload stays quiet.
                    row["reloadBudget"] = budget - foe.CombatState.AttackOfOpportunityCount;
                    foe.CombatState.AttackOfOpportunityCount = budget;
                    counter.Count = 0;
                }
                row["ableToAct"] = actor.Descriptor.State.CanAct && actor.CombatState.CanActInCombat;
                if (!crossbow) QueueNatural(15);
                started = Now();
                if (scatter)
                {
                    var cone = (BlueprintAbility)ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("3bf6d00c24d94d32a69c1f700a6eeb36");
                    if (actor.Descriptor.Abilities.GetAbility(cone) == null) actor.Descriptor.AddFact(cone);
                    UnitUseAbility fire = Use(actor, cone, foe, row);
                    yield return Until(test.Name, () => fire.IsFinished || Now() > started + 6, 30);
                    row["result"] = fire.Result.ToString();
                }
                else
                {
                    var attack = new UnitAttack(foe) { IsSingleAttack = !offHand && !free, ForceFullAttack = free };
                    attack.IgnoreCooldown(null);
                    actor.Commands.Run(attack);
                    yield return Until(test.Name, () => attack.IsFinished || Now() > started + (free ? 12 : 6), 30);
                    row["result"] = attack.Result.ToString();
                }
                yield return GameSeconds(1.0);
                CancelNatural();
                row["budgetSpent"] = budget - foe.CombatState.AttackOfOpportunityCount;
                if (rapid != null) actor.Descriptor.RemoveFact(rapid);
                if (secondShot != null) secondShot.Remove();
                PaperMode(actor, false);
                row["attacks"] = repairWatch.Attacks;
                row["opportunities"] = counter.Count;
                if (feature != null) actor.Descriptor.RemoveFact(feature);
                int fired = repairWatch.Attacks.Count(entry => (string)entry["weapon"] == weapon.Blueprint.name);
                row["shotsFired"] = fired;
                row["roundsAfter"] = crossbow ? (JToken)null : RoundsIn(weapon);
                Judge(scatter ? (int)row["roundsAfter"] == 0 : fired == (free ? 2 : 1), test.Name + ": " + fired + " shots, " + row["roundsAfter"] + " rounds left");
                Judge((int)row["budgetSpent"] == counter.Count, test.Name + ": the foe paid " + row["budgetSpent"] + " for " + counter.Count + " attacks");
                if (reload) Judge((int)row["reloadOpportunities"] == 1 && (int)row["reloadBudget"] == 1 && counter.Count == 0, test.Name + ": the reload provoked " + row["reloadOpportunities"] + " and the shot " + counter.Count);
                else Judge(counter.Count == test.Provokes, test.Name + ": provoked " + counter.Count + ", expected " + test.Provokes);
            }
            Game.Instance.IsPaused = true;
            ReleaseWitness(actor, foe);
        }

        private static bool Halved(JToken line) => new[] { "Successful saving throw halves", "豁免检定成功使伤害减半" }.Any(((string)line["detail"] ?? "").Contains);

        private const string SavedMaster = "v217 Point-Blank Master";

        /// <summary>A character without a temporary blueprint, so that the save it is written to can be loaded again.</summary>
        private IEnumerator<object> FollowUpMasterSaved()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData master = PersistentWitness(Near(-3f, 0f));
            master.IsBrainActive = false;
            master.Descriptor.CustomName = SavedMaster;
            // Every feat is picked in the level-up screen's own controller; nothing is given.
            Level(master, Blueprint<BlueprintCharacterClass>("class"), null, 1);
            var fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClassGuid);
            var levels = new JArray();
            Record["levels"] = levels;
            for (int level = 1; level <= 4; level++)
            {
                LevelUpController controller = OpenLevel(master, fighter);
                var route = new JArray();
                if (level == 1) PickFeat(controller, Root(WeaponFocusParametrized), "Pistol", route);
                if (level == 4)
                {
                    PickFeat(controller, Root(WeaponSpecializationGuid), "Pistol", route);
                    PickFeat(controller, Root(PointBlankMasterGuid), "Pistol", route);
                }
                levels.Add(route);
                CommitLevel(controller, master);
            }
            Record["owned"] = Has(master.Descriptor, PointBlankMasterGuid, "Pistol");
            Record["parameter"] = MasterParameter(master);
            Judge((bool)Record["owned"] && Has(master.Descriptor, WeaponFocusParametrized, "Pistol") && Has(master.Descriptor, WeaponSpecializationGuid, "Pistol"),
                "the level-up controller did not give the three feats: " + levels.ToString(Newtonsoft.Json.Formatting.None));
            yield return null;
        }

        private static JArray MasterParameter(UnitEntityData unit) => new JArray(unit.Descriptor.Progression.Features.Enumerable
            .Where(value => value.Blueprint.AssetGuid == PointBlankMasterGuid).Select(value => value.Param?.Blueprint == null ? "none" : value.Param.Blueprint.AssetGuid + "|" + value.Param.Blueprint.name));

        private IEnumerator<object> FollowUpMasterLoaded()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData master = NamedUnit(SavedMaster);
            if (master == null) { findings.Add("the saved character was not found"); yield break; }
            Record["owned"] = Has(master.Descriptor, PointBlankMasterGuid, "Pistol");
            Record["parameter"] = MasterParameter(master);
            Record["ownsMusket"] = Has(master.Descriptor, PointBlankMasterGuid, "Musket");
            Judge((bool)Record["owned"] && !(bool)Record["ownsMusket"], "the pick changed in the save");
            var silenced = SilenceOthers();
            master.IsBrainActive = false;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            master.Translocate(from, null);
            ItemEntityWeapon pistol = Equip(master, Firearm("Pistol"));
            UnitEntityData foe = SpawnHostile(master, from + Vector3.forward * 1.3f);
            foe.IsBrainActive = false;
            foe.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
            foe.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            foe.View.HandsEquipment.UpdateAll();
            var counter = new RollCounter { Attacker = foe, Target = master };
            repairReleases.Add(EventBus.Subscribe(counter).Dispose);
            WatchRepairs(master);
            Fight(master, foe);
            foe.Memory.Add(master).Visible = true;
            Game.Instance.IsPaused = false;
            yield return Until("engagement", () => master.CombatState.IsEngaged && foe.CombatState.CanActInCombat, 10);
            var shots = new JObject();
            Record["shots"] = shots;
            foreach (string pass in new[] { "owned", "removed" })
            {
                if (pass == "removed") foreach (Feature feature in master.Descriptor.Progression.Features.Enumerable
                    .Where(value => value.Blueprint.AssetGuid == PointBlankMasterGuid).ToArray()) master.Descriptor.RemoveFact(feature);
                SetRounds(pistol, true);
                yield return GameSeconds(1.0);
                foe.CombatState.AttackOfOpportunityCount = 1;
                counter.Count = 0;
                repairWatch.Clear();
                QueueNatural(15);
                var attack = new UnitAttack(foe) { IsSingleAttack = true };
                attack.IgnoreCooldown(null);
                master.Commands.Run(attack);
                double started = Now();
                yield return Until(pass, () => attack.IsFinished || Now() > started + 6, 30);
                yield return GameSeconds(1.0);
                CancelNatural();
                shots[pass] = new JObject { ["shots"] = repairWatch.Attacks.Count, ["opportunities"] = counter.Count };
                Judge(repairWatch.Attacks.Count == 1 && counter.Count == (pass == "owned" ? 0 : 1), "after loading, " + pass + ": " + shots[pass].ToString(Newtonsoft.Json.Formatting.None));
            }
            Game.Instance.IsPaused = true;
            ReleaseWitness(master, foe);
            Restore(silenced);
        }

        // ---- 2: Ranged Study ----

        private IEnumerator<object> FollowUpRangedStudy()
        {
            Game.Instance.IsPaused = true;
            Assembly wild = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild");
            Func<string, object> field = name => wild.GetType("CallOfTheWild.Investigator").GetField(name, Any).GetValue(null);
            var study = (BlueprintFeature)field("ranged_study");
            var combat = (BlueprintFeature)field("studied_combat");
            var ability = (BlueprintAbility)field("studied_combat_ability");
            var strike = (BlueprintBuff)field("studied_strike_buff");
            var investigator = (BlueprintCharacterClass)field("investigator_class");
            UnitEntityData student = Gunslinger("Investigator", Near(-3f, 0f), 1, 14);
            student.IsBrainActive = false;
            student.Stats.Intelligence.BaseValue = 18;
            Func<UnitEntityData, bool> meets = unit => study.MeetsPrerequisites(null, unit.Descriptor, null);
            var gates = new JObject();
            Record["prerequisites"] = gates;
            Record["component"] = new JArray(study.ComponentsArray.Select(component => component.GetType().Name));
            Record["text"] = new JArray(study.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite>().Select(value => value.Group + ": " + value.GetUIText()));
            Feature early = Give(student, WeaponFocusParametrized, "Pistol");
            gates["pistol-focus-without-studied-combat"] = meets(student);
            student.Descriptor.RemoveFact(early);
            Gain(student, investigator, 5);
            gates["studiedCombat"] = student.Descriptor.HasFact(combat);
            gates["no-focus"] = meets(student);
            foreach (string weapon in new[] { "Pistol", "Musket", "Blunderbuss", "LightCrossbow", "Longbow", "Longsword" })
            {
                Feature focus = Give(student, WeaponFocusParametrized, weapon);
                gates[weapon] = meets(student);
                student.Descriptor.RemoveFact(focus);
                Judge((bool)gates[weapon] == (weapon != "Longsword"), "Ranged Study with Weapon Focus (" + weapon + "): " + gates[weapon]);
            }
            Judge((bool)gates["studiedCombat"] && !(bool)gates["no-focus"] && !(bool)gates["pistol-focus-without-studied-combat"], "Ranged Study lost one of its other requirements");

            // The Cryptid Scholar stays excluded, whatever it holds.
            BlueprintArchetype cryptid = study.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteNoArchetype>().Single().Archetype;
            UnitEntityData scholar = SpawnFriendly("CryptidScholar", Near(-5f, 0f));
            scholar.IsBrainActive = false;
            Level(scholar, investigator, cryptid, 5);
            if (!scholar.Descriptor.HasFact(combat)) scholar.Descriptor.AddFact(combat);
            Give(scholar, WeaponFocusParametrized, "Pistol");
            gates["cryptid-scholar"] = meets(scholar);
            Judge(!(bool)gates["cryptid-scholar"], "a Cryptid Scholar may take Ranged Study");

            Give(student, WeaponFocusParametrized, "Pistol");
            var build = new JObject();
            Record["levelUp"] = build;
            foreach (string pass in new[] { "cancelled", "taken" })
            {
                LevelUpController controller = OpenLevel(student, investigator);
                var route = new JArray();
                PickFeat(controller, study, null, route);
                var row = new JObject { ["route"] = route, ["preview"] = controller.Preview.HasFact(study) };
                build[pass] = row;
                if (pass == "taken") CommitLevel(controller, student); else controller.Cancel();
                row["owned"] = student.Descriptor.HasFact(study);
                Judge((bool)row["preview"] && (bool)row["owned"] == (pass == "taken"), "Ranged Study, " + pass + ": " + row.ToString(Newtonsoft.Json.Formatting.None));
            }
            if (!student.Descriptor.HasFact(study)) student.Descriptor.AddFact(study);

            var silenced = SilenceOthers();
            FindProjectileLane(out Vector3 from, out Vector3 to);
            student.Translocate(from, null);
            student.Stats.AdditionalAttackBonus.BaseValue = 60;
            student.Descriptor.Proficiencies.Add(WeaponCategory.Longbow);
            Vector3 along = (to - from).normalized;
            var shots = new JObject();
            Record["shots"] = shots;
            var cases = new[]
            {
                new { Name = "pistol-near-plain", Weapon = "Pistol", Feet = 20d, Studied = false },
                new { Name = "pistol-near-studied", Weapon = "Pistol", Feet = 20d, Studied = true },
                new { Name = "musket-near-plain", Weapon = "Musket", Feet = 20d, Studied = false },
                new { Name = "musket-near-studied", Weapon = "Musket", Feet = 20d, Studied = true },
                new { Name = "bow-near-plain", Weapon = "Longbow", Feet = 20d, Studied = false },
                new { Name = "bow-near-studied", Weapon = "Longbow", Feet = 20d, Studied = true },
                new { Name = "musket-far-plain", Weapon = "Musket", Feet = 48d, Studied = false },
                new { Name = "musket-far-studied", Weapon = "Musket", Feet = 48d, Studied = true },
                new { Name = "bow-far-plain", Weapon = "Longbow", Feet = 48d, Studied = false },
                new { Name = "bow-far-studied", Weapon = "Longbow", Feet = 48d, Studied = true }
            };
            Game.Instance.IsPaused = false;
            WatchRepairs(student);
            foreach (var test in cases)
            {
                UnitEntityData foe = Dummy(student, from + along * (float)(test.Feet / FeetPerMeter));
                yield return GameSeconds(0.3);
                bool bow = test.Weapon == "Longbow";
                ItemEntityWeapon weapon = Equip(student, bow ? PlainWeapon(WeaponCategory.Longbow) : Firearm(test.Weapon));
                if (!bow) SetRounds(weapon, true);
                student.View.HandsEquipment.UpdateAll();
                Fight(student, foe);
                var row = new JObject();
                shots[test.Name] = row;
                if (test.Studied)
                {
                    // The class's own ability; its reach is set aside so that the far shots can be studied too.
                    Ability fact = student.Descriptor.Abilities.GetAbility(ability) ?? (Ability)student.Descriptor.AddFact(ability);
                    var data = new AbilityData(fact);
                    Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.Abilities.RuleCastSpell(data, new TargetWrapper(foe)));
                    yield return GameSeconds(0.5);
                }
                Func<string[]> marks = () => foe.Descriptor.Buffs.RawFacts.Where(buff => buff.Blueprint.name.IndexOf("Studied", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Select(buff => buff.Blueprint.name).ToArray();
                row["marksBefore"] = new JArray(marks());
                var stance = student.Descriptor.AddBuff(strike, student, null);
                // The studied shot, then one more with the strike still switched on: the spent mark must not pay twice.
                foreach (string shotName in test.Studied ? new[] { "first", "second" } : new[] { "first" })
                {
                    repairWatch.Clear();
                    // Damage and spent marks are compared, so a natural 1 is shot again.
                    for (int shot = 0; shot < 4 && repairWatch.Damage.Count == 0; shot++)
                    {
                        repairWatch.Clear();
                        if (!bow) { SetRounds(weapon, true); QueueNatural(15); }
                        student.CombatState.Cooldown.StandardAction = student.CombatState.Cooldown.MoveAction = 0f;
                        var attack = new UnitAttack(foe) { IsSingleAttack = true };
                        attack.IgnoreCooldown(null);
                        student.Commands.Run(attack);
                        double started = Now();
                        yield return Until(test.Name, () => attack.IsFinished || Now() > started + 6, 30);
                        yield return GameSeconds(1.5);
                    }
                    CancelNatural();
                    row[shotName] = new JObject { ["rolls"] = repairWatch.Rolls, ["damage"] = repairWatch.Damage, ["marksAfter"] = new JArray(marks()) };
                }
                row["feet"] = Math.Round(student.DistanceTo(foe) * FeetPerMeter, 1);
                if (stance != null) stance.Remove();
                student.Commands.InterruptAll(true);
                RemoveWitness(foe);
                yield return GameSeconds(3.0);
            }
            Func<string, string, int> bonus = (name, shot) => (int?)((JArray)shots[name][shot]["rolls"]).LastOrDefault()?["bonus"] ?? int.MinValue;
            // The packets of one hit without what the dice showed: "PhysicalDamage:2d6+0".
            Func<string, string, string[]> packets = (name, shot) => ((JArray)shots[name][shot]["damage"]).SelectMany(value => value["packets"].Select(packet => ((string)packet).Split('=')[0])).ToArray();
            int half = student.Descriptor.Progression.GetClassLevel(investigator) / 2;
            Record["halfInvestigatorLevel"] = half;
            const string mark = "InvestigatorStudiedTargetBuff";
            var measured = new JObject();
            Record["measured"] = measured;
            foreach (string pair in new[] { "pistol-near", "musket-near", "bow-near", "musket-far", "bow-far" })
            {
                string plain = pair + "-plain", studied = pair + "-studied";
                string[] own = packets(plain, "first"), first = packets(studied, "first"), second = packets(studied, "second");
                var row = new JObject
                {
                    ["feet"] = shots[studied]["feet"], ["plainAttack"] = bonus(plain, "first"), ["studiedAttack"] = bonus(studied, "first") - bonus(plain, "first"),
                    ["secondAttack"] = bonus(studied, "second") - bonus(plain, "first"), ["plainDamage"] = new JArray(own), ["studiedDamage"] = new JArray(first), ["secondDamage"] = new JArray(second),
                    ["markBefore"] = shots[studied]["marksBefore"].Count(value => (string)value == mark),
                    ["markAfterFirst"] = shots[studied]["first"]["marksAfter"].Count(value => (string)value == mark), ["markAfterSecond"] = shots[studied]["second"]["marksAfter"].Count(value => (string)value == mark)
                };
                measured[pair] = row;
                string text = pair + ": " + row.ToString(Newtonsoft.Json.Formatting.None);
                // Exactly: + half the class level to hit, the weapon's own dice, that bonus once and one 2d6 strike, for one mark.
                Judge((int)row["studiedAttack"] == half && own.Length == 1 && first.Length == 3 && first.Count(value => value == own[0]) == 1 &&
                    first.Count(value => value == "PhysicalDamage:0+" + half) == 1 && first.Count(value => value == "PhysicalDamage:2d6+0") == 1 && (int)row["markBefore"] == 1 && (int)row["markAfterFirst"] == 0, "the studied shot is wrong, " + text);
                Judge((int)row["secondAttack"] == 0 && second.SequenceEqual(own) && (int)row["markAfterSecond"] == 0, "the spent mark still counts, " + text);
            }
            // Beyond 30 feet Call of the Wild gives a bow the same bonuses. That is its own rule for every ranged weapon; it is only reported.
            Record["sharedBeyondThirtyFeet"] = JToken.DeepEquals(measured["musket-far"]["studiedAttack"], measured["bow-far"]["studiedAttack"]) && (int)measured["bow-far"]["studiedAttack"] > 0;
            Game.Instance.IsPaused = true;
            Restore(silenced);
            RemoveSpawned();
        }

        // ---- 3: Extra Discovery ----

        private static readonly Dictionary<string, int> DiscoveryLevels = new Dictionary<string, int>
        {
            ["explosive-bomb"] = 1, ["dispelling-bomb"] = 6, ["force-bomb"] = 8, ["holy-bomb"] = 8, ["cursed-bomb"] = 12
        };

        private JObject ExtraDiscoveryOffers(UnitEntityData unit, BlueprintCharacterClass alchemist, Dictionary<string, BlueprintFeature> own, string take)
        {
            var row = new JObject { ["nextLevel"] = unit.Descriptor.Progression.GetClassLevel(alchemist) + 1 };
            var extra = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(ExtraDiscoveryGuid);
            LevelUpController controller = OpenLevel(unit, alchemist);
            bool committed = false;
            try
            {
                var route = new JArray();
                row["route"] = route;
                FeatureSelectionState slot = PickFeat(controller, extra, null, route);
                if (slot?.Next == null) return row;
                FeatureSelectionState child = slot.Next;
                IFeatureSelectionItem[] items = child.Selection.ExtractSelectionItems(controller.Unit, controller.Preview).Where(item => item.Feature != null).ToArray();
                row["listed"] = items.Length;
                row["repeated"] = items.Length - items.Select(item => item.Feature).Distinct().Count();
                row["own"] = new JObject(own.Select(pair => new JProperty(pair.Key, !items.Any(item => ReferenceEquals(item.Feature, pair.Value)) ? "not listed" :
                    child.Selection.CanSelect(controller.Preview, controller.State, child, items.First(item => ReferenceEquals(item.Feature, pair.Value))) ? "selectable" : "refused")));
                row["nativeBombs"] = new JArray(items.Where(item => ReplacedDiscoveryIds.Contains(item.Feature.AssetGuid)).Select(item => item.Feature.name));
                row["selectable"] = items.Count(item => child.Selection.CanSelect(controller.Preview, controller.State, child, item));
                if (take != null)
                {
                    IFeatureSelectionItem wanted = items.FirstOrDefault(item => ReferenceEquals(item.Feature, own[take]));
                    row["picked"] = wanted != null && controller.SelectFeature(child, wanted);
                    row["preview"] = controller.Preview.HasFact(own[take]);
                    if ((bool)row["picked"]) { CommitLevel(controller, unit); committed = true; }
                    row["owned"] = unit.Descriptor.HasFact(own[take]);
                }
            }
            finally { if (!committed) controller.Cancel(); }
            return row;
        }

        private IEnumerator<object> FollowUpExtraDiscovery()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var own = new Dictionary<string, BlueprintFeature> { ["ExplodingBullet"] = (BlueprintFeature)Member(set, "ExplodingBullet"),
                ["FastOrdnance"] = (BlueprintFeature)Member(set, "FastOrdnance"), ["ChemicalStability"] = (BlueprintFeature)Member(set, "ChemicalStability") };
            foreach (DictionaryEntry entry in (IDictionary)Member(set, "ConversionFeatures")) own[(string)entry.Key] = (BlueprintFeature)entry.Value;
            var extra = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(ExtraDiscoveryGuid);
            var ordinary = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NativeDiscoveryGuid);
            Record["installed"] = extra != null;
            Record["ordinaryOffers"] = new JObject(own.Select(pair => new JProperty(pair.Key, ordinary.AllFeatures.Count(value => ReferenceEquals(value, pair.Value)))));
            if (extra == null) { yield return null; Judge(Id("provider") == "absent", "Extra Discovery is not installed"); yield break; }
            Record["extraOffers"] = new JObject(own.Select(pair => new JProperty(pair.Key, extra.AllFeatures.Count(value => ReferenceEquals(value, pair.Value)))));
            Record["extraFeatures"] = new JObject(own.Select(pair => new JProperty(pair.Key, extra.Features.Count(value => ReferenceEquals(value, pair.Value)))));
            Judge(own.Count == 12 && ((JObject)Record["extraOffers"]).Properties().Concat(((JObject)Record["extraFeatures"]).Properties()).All(value => (int)value.Value == 1),
                "Extra Discovery does not list each of the twelve discoveries once in both of its lists");
            Record["others"] = new JArray(ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().Where(value => value != extra && value != ordinary &&
                value.AllFeatures != null && own.Values.Any(value.AllFeatures.Contains)).Select(value => value.name));
            BlueprintArchetype[] combinedRows = alchemist.Archetypes.Where(value => value.AssetGuid == ToxicantPairGuid).ToArray();
            BlueprintArchetype combined = combinedRows.FirstOrDefault();
            Record["pairRows"] = combinedRows.Length;
            Judge(combinedRows.Length == 1 && ReferenceEquals(combined, ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(ToxicantPairGuid)), "Toxicant / Gun Chemist is not offered exactly once");
            foreach (object wait in OwnerDiscoveries("gunChemist", SavedChemist, Near(3f, 0f), alchemist, archetype, own)) yield return wait;
            foreach (object wait in SameLevelDiscoveries("sameLevel", alchemist, archetype, own, ordinary, extra)) yield return wait;
            if (combined != null)
            {
                foreach (object wait in OwnerDiscoveries("toxicantGunChemist", SavedPair, Near(3f, 2f), alchemist, combined, own)) yield return wait;
                foreach (object wait in SameLevelDiscoveries("toxicantSameLevel", alchemist, combined, own, ordinary, extra)) yield return wait;
            }
            BlueprintArchetype[] others = alchemist.Archetypes.Where(value => !ReferenceEquals(value, archetype) && !ReferenceEquals(value, combined)).ToArray();
            Judge(others.Any(value => value.AssetGuid == ToxicantMemberGuid), "Toxicant alone is not among the controls");
            foreach (BlueprintArchetype other in others)
            {
                UnitEntityData plainArchetype = SpawnFriendly("Archetype", Near(-4f, -2f));
                plainArchetype.IsBrainActive = false;
                JObject row;
                try
                {
                    Level(plainArchetype, alchemist, other, 8);
                    row = ExtraDiscoveryOffers(plainArchetype, alchemist, own, null);
                    row["members"] = new JArray(Memberships(plainArchetype, alchemist));
                }
                catch (Exception exception) { row = new JObject { ["fault"] = exception.Message }; }
                if (Record["archetypes"] == null) Record["archetypes"] = new JObject();
                Record["archetypes"][other.name] = row;
                Judge(row["fault"] == null && !row["members"].Values<string>().Contains(GunChemistArchetypeGuid) &&
                    (row["own"] == null || row["own"].Children<JProperty>().All(value => (string)value.Value != "selectable")), other.name + " is offered a Gun Chemist discovery: " + row.ToString(Newtonsoft.Json.Formatting.None));
                yield return null;
            }
            UnitEntityData bomber = SpawnFriendly("Bomber", Near(-4f, 2f));
            bomber.IsBrainActive = false;
            Level(bomber, alchemist, null, 8);
            JObject plain = ExtraDiscoveryOffers(bomber, alchemist, own, null);
            Record["alchemist"] = plain;
            Judge(plain["own"] != null && plain["own"].Children<JProperty>().All(value => (string)value.Value != "selectable") && ((JArray)plain["nativeBombs"]).Any(),
                "an ordinary Alchemist's Extra Discovery changed");
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.3);
            Game.Instance.IsPaused = true;
            RemoveSpawned();
        }

        private const string SavedPair = "Reporter Toxicant";

        private static string[] Memberships(UnitEntityData unit, BlueprintCharacterClass alchemist) =>
            unit.Descriptor.Progression.GetClassData(alchemist).Archetypes.Select(value => value.AssetGuid).OrderBy(value => value, StringComparer.Ordinal).ToArray();

        /// <summary>The unit's own class data must hold the Gun Chemist, or the combined row with both of its members, and nothing else.</summary>
        private void JudgeMembers(string key, UnitEntityData unit, BlueprintCharacterClass alchemist, BlueprintArchetype archetype)
        {
            string[] members = Memberships(unit, alchemist);
            Record[key + "Members"] = new JArray(members);
            string[] wanted = archetype.AssetGuid == ToxicantPairGuid ? new[] { ToxicantPairGuid, GunChemistArchetypeGuid, ToxicantMemberGuid } : new[] { GunChemistArchetypeGuid };
            Judge(members.SequenceEqual(wanted.OrderBy(value => value, StringComparer.Ordinal)), key + ": the class data holds " + string.Join(",", members));
        }

        /// <summary>One character who owns Alchemical Ordnance and stays for the save: what Extra Discovery offers at its feat levels, and two discoveries taken there.</summary>
        private IEnumerable<object> OwnerDiscoveries(string key, string savedName, Vector3 place, BlueprintCharacterClass alchemist, BlueprintArchetype archetype, Dictionary<string, BlueprintFeature> own)
        {
            var gates = new JObject();
            Record[key] = gates;
            UnitEntityData chemist = PersistentWitness(place);
            chemist.IsBrainActive = false;
            chemist.Descriptor.CustomName = savedName;
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            Level(chemist, alchemist, archetype, 4);
            JudgeMembers(key, chemist, alchemist, archetype);
            foreach (int level in new[] { 5, 7, 9, 11, 13 })
            {
                int now = chemist.Descriptor.Progression.GetClassLevel(alchemist);
                if (now < level - 1) Gain(chemist, alchemist, level - 1 - now);
                string take = level == 9 ? "force-bomb" : level == 11 ? "ExplodingBullet" : null;
                JObject row = ExtraDiscoveryOffers(chemist, alchemist, own, take);
                gates["level-" + level] = row;
                if (take == null) { if (level < 13) Gain(chemist, alchemist, 1); }
                else Judge((bool?)row["owned"] == true && (bool?)row["preview"] == true, "level " + level + ": " + take + " was not taken");
                Judge(row["own"] != null, "level " + level + ": Extra Discovery cannot be opened");
                if (row["own"] == null) continue;
                Func<string, string> offer = name => (string)row["own"][name];
                Judge(offer("ExplodingBullet") == (level > 11 ? "refused" : "selectable"), "level " + level + ": Exploding Bullet " + offer("ExplodingBullet"));
                Judge(offer("dispelling-bomb") == (level >= 6 ? "selectable" : "refused"), "level " + level + ": Dispelling " + offer("dispelling-bomb"));
                Judge(offer("force-bomb") == (level == 9 ? "selectable" : "refused"), "level " + level + ": Force " + offer("force-bomb"));
                Judge(offer("FastOrdnance") == (level >= 8 ? "selectable" : "refused"), "level " + level + ": Fast Ordnance " + offer("FastOrdnance"));
                Judge(!((JArray)row["nativeBombs"]).Any() && (int)row["repeated"] == 0, "level " + level + ": a replaced bomb or a repeated entry is listed");
                yield return null;
            }
        }

        /// <summary>
        /// Fighter 1, then Gun Chemist: the general feat and the class's own Discovery come at the same levels, so both lists
        /// are asked in one level-up. A discovery taken in one is refused in the other, then a different one is taken there.
        /// </summary>
        private IEnumerable<object> SameLevelDiscoveries(string key, BlueprintCharacterClass alchemist, BlueprintArchetype archetype, Dictionary<string, BlueprintFeature> own,
            BlueprintFeatureSelection ordinary, BlueprintFeatureSelection extra)
        {
            var rows = new JObject();
            Record[key] = rows;
            UnitEntityData unit = SpawnFriendly("SameLevel", Near(5f, 2f));
            unit.IsBrainActive = false;
            unit.Descriptor.Stats.Intelligence.BaseValue = 18;
            Level(unit, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClassGuid), null, 1);
            LevelUpController first = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
            if (!first.SelectClass(alchemist, false) || !first.AddArchetype(archetype)) throw new InvalidOperationException("Gun Chemist was refused after Fighter 1");
            first.ApplyClassMechanics();
            CommitLevel(first, unit);
            JudgeMembers(key, unit, alchemist, archetype);
            // level reached, discovery taken with the feat, discovery taken with the class feature
            var takes = new Dictionary<int, string[]> { [4] = new[] { "explosive-bomb", null }, [8] = new[] { "force-bomb", "FastOrdnance" } };
            foreach (int level in new[] { 2, 4, 6, 8, 10, 12 })
            {
                while (unit.Descriptor.Progression.GetClassLevel(alchemist) < level - 1) CommitLevel(OpenLevel(unit, alchemist), unit);
                int pool = Uses(unit);
                LevelUpController controller = OpenLevel(unit, alchemist);
                var row = new JObject();
                rows["level-" + level] = row;
                bool committed = false;
                try
                {
                    var route = new JArray();
                    row["route"] = route;
                    FeatureSelectionState feat = PickFeat(controller, extra, null, route)?.Next;
                    FeatureSelectionState classSlot = controller.State.Selections.FirstOrDefault(value => ReferenceEquals(value.Selection, ordinary) && !value.Selected);
                    row["both"] = feat != null && classSlot != null;
                    if (!(bool)row["both"]) { Judge(false, "level " + level + ": the feat and the class discovery are not both open"); continue; }
                    Func<FeatureSelectionState, JObject> offers = slot => new JObject(own.Select(pair =>
                    {
                        IFeatureSelectionItem[] listed = slot.Selection.ExtractSelectionItems(controller.Unit, controller.Preview).Where(item => ReferenceEquals(item.Feature, pair.Value)).ToArray();
                        return new JProperty(pair.Key, listed.Length != 1 ? listed.Length + " entries" : slot.Selection.CanSelect(controller.Preview, controller.State, slot, listed[0]) ? "selectable" : "refused");
                    }));
                    JObject byFeat = offers(feat), byClass = offers(classSlot);
                    row["feat"] = byFeat;
                    row["class"] = byClass;
                    Judge(JToken.DeepEquals(byFeat, byClass), "level " + level + ": the feat and the class feature offer different discoveries");
                    // Both open at level 8 and are taken there, one in each list; neither list offers an owned one again.
                    Judge(((string)byFeat["FastOrdnance"] == "selectable") == (level == 8) && ((string)byFeat["force-bomb"] == "selectable") == (level == 8),
                        "level " + level + ": a discovery opens at the wrong level");
                    if (level < 12) Judge((string)byFeat["cursed-bomb"] == "refused", "Cursed is offered at level " + level);
                    if (level == 12) Judge((string)byFeat["cursed-bomb"] == "selectable", "Cursed is refused at level 12");
                    if (level < 6) Judge((string)byFeat["dispelling-bomb"] == "refused", "Dispelling is offered at level " + level);
                    if (level == 6) Judge((string)byFeat["dispelling-bomb"] == "selectable", "Dispelling is refused at level 6");
                    if (!takes.TryGetValue(level, out string[] take)) continue;
                    Func<FeatureSelectionState, string, bool> pick = (slot, name) => controller.SelectFeature(slot, slot.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                        .First(item => ReferenceEquals(item.Feature, own[name])));
                    row["takenByFeat"] = take[0] + "=" + pick(feat, take[0]);
                    classSlot = controller.State.Selections.First(value => ReferenceEquals(value.Selection, ordinary) && !value.Selected);
                    row["sameAgain"] = offers(classSlot)[take[0]];
                    if (take[1] != null) row["takenByClass"] = take[1] + "=" + pick(classSlot, take[1]);
                    CommitLevel(controller, unit);
                    committed = true;
                    row["owned"] = unit.Descriptor.HasFact(own[take[0]]) && (take[1] == null || unit.Descriptor.HasFact(own[take[1]]));
                    row["usesGained"] = Uses(unit) - pool;
                    row["ranks"] = unit.Descriptor.Progression.Features.Enumerable.Count(value => ReferenceEquals(value.Blueprint, own[take[0]]));
                    row["replacedGrants"] = new JArray(unit.Descriptor.Progression.Features.Enumerable.Where(value => ReplacedDiscoveryIds.Contains(value.Blueprint.AssetGuid)).Select(value => value.Blueprint.name));
                    row["bombPools"] = new JArray(unit.Descriptor.Resources.PersistantResources.Where(value => value.Blueprint.name.IndexOf("Bomb", StringComparison.Ordinal) >= 0).Select(value => value.Blueprint.name));
                    // The level itself is worth at most one use; a discovery adds none and brings no bomb pool.
                    Judge((bool)row["owned"] && (string)row["sameAgain"] == "refused" && (int)row["ranks"] == 1 && !((JArray)row["replacedGrants"]).Any() && !((JArray)row["bombPools"]).Any() &&
                        (int)row["usesGained"] >= 0 && (int)row["usesGained"] <= 1, "level " + level + ": " + row.ToString(Newtonsoft.Json.Formatting.None));
                }
                finally { if (!committed) controller.Cancel(); }
                yield return null;
            }
        }

        /// <summary>A save cannot be loaded with a character whose temporary blueprint is gone, so none is left in the area.</summary>
        private void RemoveSpawned()
        {
            foreach (UnitEntityData unit in spawned.ToArray())
            {
                observer.Shooters.Remove(unit);
                observer.Units.Remove(unit);
                RemoveWitness(unit);
                spawned.Remove(unit);
            }
        }

        private IEnumerator<object> FollowUpExtraDiscoveryLoaded()
        {
            UnitEntityData chemist = NamedUnit(SavedChemist);
            if (chemist == null) { findings.Add("the saved Gun Chemist was not found"); yield break; }
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var force = (BlueprintFeature)((IDictionary)Member(set, "ConversionFeatures"))["force-bomb"];
            Record["ownsForce"] = chemist.Descriptor.HasFact(force);
            Record["ownsExploding"] = chemist.Descriptor.HasFact((BlueprintFeature)Member(set, "ExplodingBullet"));
            Judge((bool)Record["ownsForce"] && (bool)Record["ownsExploding"], "a discovery taken through Extra Discovery was lost in the save");
            if (!(bool)Record["ownsForce"]) yield break;
            var ammo = new AmmunitionScope();
            repairReleases.Add(ammo.Dispose);
            ammo.Exactly(10, 10, 0);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            ItemEntityWeapon pistol = Equip(chemist, Firearm("Pistol"));
            SetState(pistol, EmptyNormal());
            chemist.Descriptor.Resources.Restore((BlueprintAbilityResource)Member(set, "Resource"));
            Owned(chemist, (BlueprintActivatableAbility)((IDictionary)Member(set, "ConversionToggles"))[3]).IsOn = true;
            Toggle(chemist).IsOn = true;
            int usesBefore = Uses(chemist);
            Record["reload"] = ProductReload(chemist, ammo.Powder, ammo.Ball);
            int usesLoaded = Uses(chemist);
            UnitEntityData foe = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.4);
            var shots = new JObject();
            Record["shots"] = shots;
            WatchRepairs(chemist);
            foreach (object wait in FireHeld(chemist, foe, shots, "loaded-force")) yield return wait;
            Record["packets"] = repairWatch.Damage;
            var cold = new JObject { ["usesBefore"] = usesBefore, ["usesAfterReload"] = usesLoaded, ["usesAfterShot"] = Uses(chemist), ["deliveries"] = shots["loaded-force"]["deliveriesDelta"],
                ["forcePackets"] = repairWatch.Damage.SelectMany(value => value["packets"]).Count(value => ((string)value).StartsWith("ForceDamage:", StringComparison.Ordinal)) };
            Record["afterLoad"] = cold;
            Judge(usesBefore - usesLoaded == 1 && Uses(chemist) == usesLoaded && (long)cold["deliveries"] == 1 && (int)cold["forcePackets"] == 1,
                "after loading, the conversion was not delivered and paid for exactly once: " + cold.ToString(Newtonsoft.Json.Formatting.None));
            Game.Instance.IsPaused = true;
        }

        /// <summary>
        /// Toxicant / Gun Chemist after a save and a fresh start: Force, taken through Extra Discovery, is delivered once. The ring's
        /// Spell DC option adds exactly one to the save that the target rolls. The toxin and the ordnance pay from their own pools.
        /// </summary>
        private IEnumerator<object> FollowUpExtraDiscoveryPairLoaded()
        {
            UnitEntityData chemist = NamedUnit(SavedPair);
            if (chemist == null) { findings.Add("the saved Toxicant / Gun Chemist was not found"); yield break; }
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            JudgeMembers("loaded", chemist, alchemist, ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(ToxicantPairGuid));
            Record["ownsForce"] = chemist.Descriptor.HasFact((BlueprintFeature)((IDictionary)Member(set, "ConversionFeatures"))["force-bomb"]);
            Record["ownsExploding"] = chemist.Descriptor.HasFact((BlueprintFeature)Member(set, "ExplodingBullet"));
            Judge((bool)Record["ownsForce"] && (bool)Record["ownsExploding"], "a discovery taken through Extra Discovery was lost in the save");
            if (!(bool)Record["ownsForce"]) yield break;
            var ammo = new AmmunitionScope();
            repairReleases.Add(ammo.Dispose);
            ammo.Exactly(30, 30, 0);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            WearRing(chemist);
            var silenced = SilenceOthers();
            repairReleases.Add(() => Restore(silenced));
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            WatchRepairs(chemist);
            ActivatableAbility option = RingOption(chemist, RingDcOption), force = Owned(chemist, (BlueprintActivatableAbility)((IDictionary)Member(set, "ConversionToggles"))[3]),
                exploding = Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle"));
            int level = chemist.Descriptor.Progression.GetClassLevel(alchemist), plain = 10 + level / 2 + chemist.Descriptor.Stats.Intelligence.Bonus, toxin = Poison(chemist);
            Record["level"] = level;
            Record["intelligence"] = chemist.Descriptor.Stats.Intelligence.ModifiedValue;
            Record["toxinBefore"] = toxin;
            Judge(toxin > 0, "the toxin pool is empty");
            var rows = new JObject();
            Record["cases"] = rows;
            var shots = new JObject();
            Record["shots"] = shots;
            double lastInfusion = -100;
            JObject layer = null;
            foreach (bool on in new[] { false, true })
            {
                string name = on ? "ring-dc" : "ring-off";
                var row = new JObject();
                rows[name] = row;
                option.IsOn = on;
                yield return GameSeconds(0.4);
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    foreach (object wait in InfuseRound(chemist, pistol, resource, ammo, Toggle(chemist), force, exploding, true, () => lastInfusion, value => lastInfusion = value, value => layer = value)) yield return wait;
                    row["attempts"] = attempt;
                    row["optionActive"] = RingDcOn(chemist);
                    row["record"] = layer["record"];
                    int uses = Uses(chemist);
                    UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
                    yield return GameSeconds(0.3);
                    repairWatch.Clear();
                    foreach (object wait in FireHeld(chemist, target, shots, name)) yield return wait;
                    row["target"] = target.UniqueId;
                    row["saves"] = ReflexSaves(target);
                    row["deliveries"] = shots[name]["deliveriesDelta"];
                    row["forcePackets"] = repairWatch.Damage.SelectMany(value => value["packets"]).Count(value => ((string)value).StartsWith("ForceDamage:", StringComparison.Ordinal));
                    row["usesAtTheShot"] = uses - Uses(chemist);
                    RemoveWitness(target);
                    if ((int)row["deliveries"] == 1) break;
                }
                row["toxinSpent"] = toxin - Poison(chemist);
                int wanted = plain + (on ? 1 : 0);
                row["expected"] = wanted;
                Judge((bool)row["optionActive"] == on && (int)row["deliveries"] == 1 && (int)row["forcePackets"] == 1 && (int)row["usesAtTheShot"] == 0 && (int)row["toxinSpent"] == 0 &&
                    ((JArray)row["saves"]).Count == 1 && (int)row["saves"][0] == wanted && ((string)row["record"] ?? "").Contains("dc=" + wanted + ";"), name + ": " + row.ToString(Newtonsoft.Json.Formatting.None));
            }
            var coating = new JObject();
            Record["toxinUse"] = coating;
            foreach (object wait in UsePoison(chemist, PoisonWeaponAbility, chemist, coating)) yield return wait;
            Judge((int?)coating["poisonSpent"] == 1 && (int?)coating["ordnanceSpent"] == 0 && (bool?)coating["coated"] == true, "using the toxin: " + coating.ToString(Newtonsoft.Json.Formatting.None));
            Game.Instance.IsPaused = true;
        }

        // ---- 4: the ordnance damage lines ----

        /// <summary>
        /// Fixes what the ordnance dice show, through the game's own generator: a seed is searched whose next dice of that size
        /// add up to the wanted number, and it is set as the mod starts to roll. The number is therefore known without the mod.
        /// </summary>
        private static class OrdnanceDice
        {
            private const string HarmonyId = "KmgLoaderCompatHarness.follow-up-ordnance-dice";
            internal static int Sum, Rolled;

            private static MethodInfo Target() => Product("KingmakerGunslinger.GunChemist.OrdnanceConversionRuntime").GetMethod("RollDice", Any);
            internal static void Install() => Harmony12.HarmonyInstance.Create(HarmonyId).Patch(Target(),
                new Harmony12.HarmonyMethod(typeof(OrdnanceDice).GetMethod("Before", Any)), null, null);
            internal static void Remove() => Harmony12.HarmonyInstance.Create(HarmonyId).Unpatch(Target(), Harmony12.HarmonyPatchType.Prefix, HarmonyId);

            private static void Before(object conversion, int dice)
            {
                if (Sum <= 0) return;
                int sides = Convert.ToInt32(Member(conversion, "DieSides"));
                for (int seed = 1; seed < 100000; seed++)
                {
                    UnityEngine.Random.InitState(seed);
                    int sum = 0;
                    for (int die = 0; die < dice; die++) sum += sides == 4 ? RulebookEvent.Dice.D4 : RulebookEvent.Dice.D6;
                    if (sum != Sum) continue;
                    UnityEngine.Random.InitState(seed);
                    Rolled = sum;
                    return;
                }
            }
        }

        private sealed class DamageLines : IGlobalRulebookHandler<RuleDealDamage>
        {
            internal UnitEntityData Actor;
            internal JArray Rows = new JArray();
            private int hitPoints;
            public void OnEventAboutToTrigger(RuleDealDamage evt) { hitPoints = evt.Target.HPLeft; }
            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor)) return;
                var data = LocalizedTexts.Instance.GameLog.Damage.GetData(evt);
                Rows.Add(new JObject { ["target"] = evt.Target.UniqueId, ["weapon"] = evt.AttackRoll != null, ["message"] = data?.Msg, ["detail"] = (data?.Tooltip as string)?.Replace("\r", ""),
                    ["dealt"] = evt.Damage, ["hitPointsLost"] = hitPoints - evt.Target.HPLeft,
                    ["packets"] = new JArray(evt.ResultDamage.Select(value => new JObject { ["type"] = value.Source.GetType().Name, ["dice"] = value.Source.Dice.ToString(),
                        ["bonus"] = value.Source.Bonus, ["half"] = value.Source.Half, ["amount"] = value.ValueWithoutReduction, ["final"] = value.FinalValue })) });
            }
        }

        private static BlueprintFeature FireDefence(bool immune)
        {
            return ResourcesLibrary.GetBlueprints<BlueprintFeature>().Where(feature => feature.ComponentsArray != null && feature.ComponentsArray.Length > 0 && (immune
                    ? feature.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.AddEnergyDamageImmunity>().Any(all => all.EnergyType == Kingmaker.Enums.Damage.DamageEnergyType.Fire)
                    : feature.ComponentsArray.Length == 1 && feature.ComponentsArray[0] is Kingmaker.UnitLogic.FactLogic.AddDamageResistanceEnergy some && some.Type == Kingmaker.Enums.Damage.DamageEnergyType.Fire &&
                        !some.UsePool && some.Value.ValueType == Kingmaker.UnitLogic.Mechanics.ContextValueType.Simple && some.Value.Value == 5))
                .OrderBy(feature => feature.ComponentsArray.Length).ThenBy(feature => feature.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
        }

        private IEnumerator<object> FollowUpDamageLines()
        {
            Game.Instance.IsPaused = true;
            Record["locale"] = Kingmaker.Localization.LocalizationManager.CurrentLocale.ToString();
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var features = (IDictionary)Member(set, "ConversionFeatures");
            var toggles = (IDictionary)Member(set, "ConversionToggles");
            var codes = new Dictionary<string, object>();
            foreach (object conversion in (IEnumerable)ProductStatic("KingmakerGunslinger.GunChemist.OrdnanceConversionCatalog", "All"))
                codes[(string)Member(conversion, "Key")] = Member(conversion, "Code");
            Record["codes"] = new JObject(codes.Select(pair => new JProperty(pair.Key, pair.Value.ToString())));
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.IsBrainActive = false;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            chemist.Descriptor.Stats.Intelligence.BaseValue = 30;
            Level(chemist, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid), ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid), 14);
            foreach (string key in new[] { "force-bomb", "holy-bomb" }) chemist.Descriptor.AddFact((BlueprintFeature)features[key]);
            chemist.Descriptor.AddFact((BlueprintFeature)Member(set, "ExplodingBullet"));
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            var ammo = new AmmunitionScope();
            repairReleases.Add(ammo.Dispose);
            ammo.Exactly(60, 60, 0);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            var ring = Kingmaker.Items.ItemsEntityFactory.CreateEntity(ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipment>("a4aa862b9e7771d4fae3402aa905ae3b"));
            ring.Identify();
            BlueprintFeature resist = FireDefence(false), immune = FireDefence(true);
            Record["defences"] = new JObject { ["resistance"] = resist?.name, ["immunity"] = immune?.name };
            var lines = new DamageLines { Actor = chemist };
            repairReleases.Add(EventBus.Subscribe(lines).Dispose);
            // The splash of an Exploding Bullet must not end the fixture's game: a clear lane, and nobody else can die.
            FindProjectileLane(out Vector3 from, out Vector3 to);
            chemist.Translocate(from, Quaternion.LookRotation(to - from).eulerAngles.y);
            foreach (UnitEntityData unit in Game.Instance.State.Units.Where(value => value.IsInGame && value != chemist).ToArray())
            {
                UnitEntityData kept = unit;
                kept.Descriptor.State.Immortality.Retain();
                repairReleases.Add(() => kept.Descriptor.State.Immortality.Release());
            }
            Game.Instance.IsPaused = false;
            var shots = new JObject();
            Record["shots"] = shots;
            OrdnanceDice.Install();
            repairReleases.Add(OrdnanceDice.Remove);
            UnitEntityData borrower = Gunslinger("Borrower", from + Vector3.Cross((to - from).normalized, Vector3.up) * 1.5f, 7, 14);
            borrower.IsBrainActive = false;
            borrower.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(borrower);
            // name, conversion, Intelligence, ring, the target's fire defence, what the seven dice show, the shot's own roll
            var cases = new[]
            {
                new { Name = "force-no-ring", Key = "force-bomb", Mind = 30, Ring = false, Defence = "none", Dice = 19, Natural = 19 },
                new { Name = "force-ring", Key = "force-bomb", Mind = 30, Ring = true, Defence = "none", Dice = 19, Natural = 19 },
                new { Name = "force-critical", Key = "force-bomb", Mind = 30, Ring = false, Defence = "none", Dice = 19, Natural = 20 },
                new { Name = "force-lent-pistol", Key = "force-bomb", Mind = 30, Ring = false, Defence = "none", Dice = 19, Natural = 19 },
                new { Name = "fire-positive", Key = (string)null, Mind = 30, Ring = false, Defence = "none", Dice = 24, Natural = 19 },
                new { Name = "fire-zero", Key = (string)null, Mind = 10, Ring = false, Defence = "none", Dice = 24, Natural = 19 },
                new { Name = "fire-negative", Key = (string)null, Mind = 6, Ring = false, Defence = "none", Dice = 24, Natural = 19 },
                new { Name = "fire-resisted", Key = (string)null, Mind = 30, Ring = false, Defence = "resist", Dice = 24, Natural = 19 },
                new { Name = "fire-immune", Key = (string)null, Mind = 30, Ring = false, Defence = "immune", Dice = 24, Natural = 19 },
                new { Name = "holy-neutral", Key = "holy-bomb", Mind = 30, Ring = false, Defence = "none", Dice = 25, Natural = 19 },
                new { Name = "exploding-splash", Key = (string)null, Mind = 30, Ring = false, Defence = "none", Dice = 24, Natural = 19 }
            };
            foreach (var test in cases)
            {
                Vector3 spot = from + (to - from).normalized * 5f;
                UnitEntityData foe = Dummy(chemist, spot), beside = Dummy(chemist, spot + new Vector3(1f, 0f, 0f));
                foreach (UnitEntityData unit in new[] { foe, beside })
                {
                    unit.Descriptor.Stats.Dexterity.BaseValue = 1;
                    unit.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.TrueNeutral);
                }
                BlueprintFeature defence = test.Defence == "resist" ? resist : test.Defence == "immune" ? immune : null;
                if (defence != null) foe.Descriptor.AddFact(defence);
                yield return GameSeconds(0.3);
                chemist.Descriptor.Stats.Intelligence.BaseValue = test.Mind;
                if (test.Ring) chemist.Body.Ring1.InsertItem(ring);
                chemist.Descriptor.Resources.Restore((BlueprintAbilityResource)Member(set, "Resource"));
                foreach (string key in new[] { "force-bomb", "holy-bomb" }) Owned(chemist, (BlueprintActivatableAbility)toggles[codes[key]]).IsOn = key == test.Key;
                SetState(pistol, EmptyNormal());
                Toggle(chemist).IsOn = true;
                Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle")).IsOn = test.Name == "exploding-splash";
                int usesBefore = Uses(chemist);
                JObject reload = ProductReload(chemist, ammo.Powder, ammo.Ball);
                int usesPaid = usesBefore - Uses(chemist);
                Type runtime = Product(GunChemistRuntimeType);
                object record = runtime.GetMethod("PreviewLayer", Any).Invoke(null, new object[] { pistol });
                lines.Rows = new JArray();
                bool lent = test.Name == "force-lent-pistol";
                UnitEntityData shooter = lent ? borrower : chemist;
                if (lent)
                {
                    ItemSlot.IgnoreLock.Retain();
                    try
                    {
                        chemist.Body.PrimaryHand.RemoveItem(false);
                        if (borrower.Body.PrimaryHand.HasItem) borrower.Body.PrimaryHand.RemoveItem(false);
                        borrower.Body.PrimaryHand.InsertItem(pistol);
                    }
                    finally { ItemSlot.IgnoreLock.Release(); }
                    yield return GameSeconds(1.0);
                }
                lines.Actor = shooter;
                OrdnanceDice.Sum = test.Dice;
                OrdnanceDice.Rolled = 0;
                foreach (object wait in FireHeld(shooter, foe, shots, test.Name, test.Natural)) yield return wait;
                OrdnanceDice.Sum = 0;
                if (lent)
                {
                    ItemSlot.IgnoreLock.Retain();
                    try { borrower.Body.PrimaryHand.RemoveItem(false); chemist.Body.PrimaryHand.InsertItem(pistol); }
                    finally { ItemSlot.IgnoreLock.Release(); }
                }
                var row = (JObject)shots[test.Name];
                row["usesPaid"] = usesPaid;
                row["usesAfterShot"] = usesBefore - Uses(chemist);
                row["diceShown"] = OrdnanceDice.Rolled;
                row["delivery"] = (string)ProductStatic(GunChemistRuntimeType, "LastDelivery");
                row["critical"] = observer.Shots.Count == 0 ? null : observer.Shots.Last().Value["criticalConfirmed"];
                row["expected"] = ExpectedOrdnance(test.Name, test.Mind, test.Dice);
                Judge(usesPaid == 1 && (int)row["usesAfterShot"] == 1, test.Name + ": " + usesPaid + " uses for the reload, " + row["usesAfterShot"] + " after the shot");
                if (test.Natural == 20) Judge((bool?)row["critical"] == true, test.Name + ": the shot was not a confirmed critical");
                row["reload"] = reload["status"];
                row["lines"] = lines.Rows;
                row["foe"] = foe.UniqueId;
                // Splash: a neighbour of an Exploding Bullet's target, and the scatter route's holy share for a neutral creature.
                if (test.Name == "holy-neutral") runtime.GetMethod("DeliverAreaMinimum", Any).Invoke(null, new object[] { chemist, record, new[] { beside }, "followUpDamageLines" });
                JudgeLines(test.Name, row, foe, test.Mind, test.Ring, test.Defence, test.Dice);
                if (test.Name == "holy-neutral" || test.Name == "exploding-splash")
                {
                    string[] near = lines.Rows.Where(line => (string)line["target"] == beside.UniqueId).Select(line => (string)line["detail"] ?? "").ToArray();
                    row["splash"] = new JArray(near);
                    // Seven dice at 1 and the +10: 17. Half of it for a neutral creature or a made save.
                    JToken[] beaten = lines.Rows.Where(line => (string)line["target"] == beside.UniqueId).ToArray();
                    Judge(beaten.Length == 1 && (int)beaten[0]["dealt"] == (near[0].Contains(" / 2") ? 8 : 17) && (int)beaten[0]["hitPointsLost"] == (int)beaten[0]["dealt"],
                        test.Name + ": the splash took " + string.Join(",", beaten.Select(line => line["dealt"] + "/" + line["hitPointsLost"]).ToArray()));
                    Judge(near.Length == 1 && (near[0].Contains("17 / 2 = <b>8</b>") || test.Name == "exploding-splash" && near[0].Contains("17 = <b>17</b>")),
                        test.Name + ": the splash line does not explain its amount: " + string.Join(" | ", near));
                }
                if (chemist.Body.Ring1.HasItem) TakeOff(chemist.Body.Ring1);
                RemoveWitness(foe);
                RemoveWitness(beside);
                yield return GameSeconds(6.5);
            }

            // Two more routes to the same packet: Dead Shot with a lent infused pistol, and that pistol exploding on a misfire.
            chemist.Descriptor.Stats.Intelligence.BaseValue = 30;
            foreach (string key in new[] { "force-bomb", "holy-bomb" }) Owned(chemist, (BlueprintActivatableAbility)toggles[codes[key]]).IsOn = false;
            Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle")).IsOn = false;
            MethodInfo deadShot = Product("KingmakerGunslinger.Deeds.DeadShotRuntime").GetMethod("ExecuteForRuntimeTest", Any, null, new[] { typeof(UnitEntityData), typeof(UnitEntityData), typeof(int[]) }, null);
            foreach (string name in new[] { "dead-shot", "explosion" })
            {
                UnitEntityData foe = Dummy(borrower, borrower.Position + (to - from).normalized * 1.5f);
                foe.Descriptor.Stats.Dexterity.BaseValue = 1;
                borrower.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                yield return GameSeconds(0.3);
                ItemEntityWeapon gun;
                ItemSlot.IgnoreLock.Retain();
                try { gun = InfusedHandOver(chemist, borrower, "Pistol", (BlueprintAbilityResource)Member(set, "Resource"), name == "explosion" ? "Broken" : "Normal"); }
                finally { ItemSlot.IgnoreLock.Release(); }
                yield return GameSeconds(0.5);
                lines.Actor = borrower;
                lines.Rows = new JArray();
                OrdnanceDice.Sum = 24;
                OrdnanceDice.Rolled = 0;
                JObject row = Explode(borrower, gun, () => deadShot.Invoke(null, new object[] { borrower, foe, name == "explosion" ? new[] { 1, 1 } : new[] { 19, 19 } }), foe);
                yield return GameSeconds(1.5);
                OrdnanceDice.Sum = 0;
                shots[name] = row;
                row["lines"] = lines.Rows;
                row["diceShown"] = OrdnanceDice.Rolled;
                row["delivery"] = (string)ProductStatic(GunChemistRuntimeType, "LastDelivery");
                Judge(row["error"] == null, name + ": " + row["error"]);
                if (name == "dead-shot") JudgeLines(name, row, foe, 30, false, "none", 24);
                else
                {
                    // These dice are the explosion's own, so the line is compared with the packet it belongs to.
                    JToken[] hits = lines.Rows.Where(line => line["packets"].Any(packet => ((string)packet["dice"]).StartsWith("7d6", StringComparison.Ordinal))).ToArray();
                    Judge(hits.Length > 0 && hits.All(line => line["packets"].Where(packet => ((string)packet["dice"]).StartsWith("7d6", StringComparison.Ordinal)).All(packet =>
                        // A successful save halves the packet, and the line says so.
                        (int)packet["amount"] >= (Halved(line) ? 8 : 17) && (int)packet["amount"] <= (Halved(line) ? 26 : 52) && ((string)line["detail"] ?? "").Contains("7d6+10 = <b>" + packet["amount"] + "</b>")) &&
                        (int)line["dealt"] == (int)line["hitPointsLost"]), name + ": " + hits.Length + " ordnance lines, or one does not explain its amount: " + lines.Rows.ToString(Newtonsoft.Json.Formatting.None));
                }
                RemoveWitness(foe);
                yield return GameSeconds(6.5);
            }
            Game.Instance.IsPaused = true;
            RemoveSpawned();
        }

        /// <summary>The direct amount before the target's defences, from the dice shown and the shooter's Intelligence alone.</summary>
        private static int ExpectedOrdnance(string name, int mind, int dice)
        {
            int total = Math.Max(0, dice + (mind - 10) / 2);
            return name.StartsWith("holy", StringComparison.Ordinal) ? total / 2 : total;
        }

        private void JudgeLines(string name, JObject row, UnitEntityData foe, int mind, bool ring, string defence, int dice)
        {
            int bonus = (mind - 10) / 2, before = ExpectedOrdnance(name, mind, dice);
            int after = defence == "immune" ? 0 : defence == "resist" ? Math.Max(0, before - 5) : before;
            var direct = ((JArray)row["lines"]).Where(line => (string)line["target"] == foe.UniqueId).ToArray();
            JToken[] bombs = direct.Where(line => line["packets"].Any(packet => ((string)packet["dice"]).StartsWith("7d", StringComparison.Ordinal))).ToArray();
            Judge(bombs.Length == 1 && (int)row["diceShown"] == dice, name + ": " + bombs.Length + " ordnance hits, dice " + row["diceShown"]);
            if (bombs.Length != 1) return;
            JToken bomb = bombs[0], packetOf = bomb["packets"].First(packet => ((string)packet["dice"]).StartsWith("7d", StringComparison.Ordinal));
            string die = name.StartsWith("force", StringComparison.Ordinal) ? "7d4" : "7d6";
            // The game itself writes a negative bonus as "–" followed by the signed number.
            string wanted = die + (bonus > 0 ? "+" + bonus : bonus < 0 ? "–" + bonus : "") + (name.StartsWith("holy", StringComparison.Ordinal) ? " / 2" : "") +
                " = <b>" + before + "</b>";
            Judge(((string)bomb["detail"] ?? "").Contains(wanted), name + ": the log says \"" + bomb["detail"] + "\", expected \"" + wanted + "\"");
            Judge((int)packetOf["amount"] == before && (int)bomb["dealt"] == after && (int)bomb["hitPointsLost"] == after,
                name + ": packet " + packetOf["amount"] + ", dealt " + bomb["dealt"] + ", lost " + bomb["hitPointsLost"] + ", expected " + before + " and " + after);
            Judge(System.Text.RegularExpressions.Regex.IsMatch((string)bomb["message"] ?? "", "(?<![0-9])" + after + "(?![0-9])"), name + ": the summary does not say " + after + ": " + bomb["message"]);
            Judge(((string)row["delivery"] ?? "").Contains(";rolled=" + dice + ";total=" + before + ";applied=" + after + ";gear=" + (ring ? 12 : 0) + ";"), name + ": delivery " + row["delivery"]);
            JToken[] separate = direct.Where(line => line != bomb && !(bool)line["weapon"]).ToArray();
            Judge(separate.Length == (ring ? 1 : 0) && separate.All(line => ((string)line["detail"] ?? "").Contains("12 = <b>12</b>") && (int)line["dealt"] == 12 && (int)line["hitPointsLost"] == 12),
                name + ": " + separate.Length + " separate ring lines");
        }

        // ---- the bomb belt: more bombs for an Alchemist, a separate pool for a Gun Chemist ----

        private IEnumerator<object> FollowUpBelt()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var belt = ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipment>("f8ce35e547965db47b1b3ffce9fac8f1");
            Record["belt"] = belt?.name;
            var ordnance = (BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource");
            var rows = new JObject();
            Record["daily"] = rows;
            foreach (bool gunChemist in new[] { false, true })
            {
                UnitEntityData unit = SpawnFriendly(gunChemist ? "BeltGunChemist" : "BeltAlchemist", Near(gunChemist ? 3f : -3f, 0f));
                unit.IsBrainActive = false;
                Level(unit, alchemist, gunChemist ? ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid) : null, 8);
                Func<JObject> daily = () => new JObject(unit.Descriptor.Resources.PersistantResources
                    .Where(value => value.Blueprint is BlueprintAbilityResource && (ReferenceEquals(value.Blueprint, ordnance) || value.Blueprint.name.IndexOf("Bomb", StringComparison.Ordinal) >= 0))
                    .Select(value => new JProperty(value.Blueprint.name, value.GetMaxAmount(unit.Descriptor))));
                var row = new JObject { ["before"] = daily() };
                rows[gunChemist ? "gunChemist" : "alchemist"] = row;
                unit.Body.Belt.InsertItem(ItemsEntityFactory.CreateEntity(belt));
                yield return null;
                row["worn"] = daily();
                bool changed = !JToken.DeepEquals(row["before"], row["worn"]);
                Judge(((JObject)row["before"]).HasValues && changed != gunChemist, (gunChemist ? "Gun Chemist" : "Alchemist") + " with the bomb belt: " + row.ToString(Newtonsoft.Json.Formatting.None));
            }
        }

        // ---- 5: Weapon Focus Plus labels ----

        private IEnumerator<object> FollowUpLabels()
        {
            Assembly plus = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(value => value.GetName().Name == "WeaponFocusPlus");
            Record["provider"] = plus != null;
            Record["locale"] = Kingmaker.Localization.LocalizationManager.CurrentLocale.ToString();
            Type integration = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Compatibility.WeaponFocusPlusCompatibility", false);
            PropertyInfo status = integration?.GetProperty("LabelStatus", Any);
            Record["labelStatus"] = status == null ? "none" : (string)status.GetValue(null, null);
            object settings = plus?.GetType("WeaponFocusPlus.Main").GetField("Settings", Any)?.GetValue(null) ?? plus?.GetType("WeaponFocusPlus.Main").GetProperty("Settings", Any)?.GetValue(null, null);
            FieldInfo feat = settings?.GetType().GetField("FeatFormatIndex"), item = settings?.GetType().GetField("WeaponCategoryFormatIndex");
            MethodInfo hand = typeof(Kingmaker.UI.Common.UIUtilityItem).GetMethod("GetHandUse", Any);
            var weapons = FirearmKindNames.ToDictionary(kind => kind, Firearm);
            foreach (WeaponCategory category in new[] { WeaponCategory.LightCrossbow, WeaponCategory.HeavyCrossbow, WeaponCategory.Longbow }) weapons[category.ToString()] = PlainWeapon(category);
            foreach (int category in new[] { 4934983, 4934984, 4934985, 4934986 }) weapons[category.ToString()] = PlainWeapon((WeaponCategory)category);
            var map = plus?.GetType("WeaponFocusPlus.WeaponFocus").GetProperty("WeaponGroupsMap", Any).GetValue(null, null) as Dictionary<string, string>;
            Func<JObject> read = () => new JObject(weapons.Select(pair => new JProperty(pair.Key, new JObject { ["type"] = pair.Value.SubtypeName,
                ["hands"] = (string)hand.Invoke(null, new object[] { new ItemEntityWeapon(pair.Value) }),
                ["feat"] = LocalizedTexts.Instance.Stats.GetText(pair.Value.Category) })));
            var rows = new JObject();
            Record["labels"] = rows;
            // The feat's own name as the character sheet and the level-up list write it.
            UnitEntityData owner = SpawnFriendly("LabelOwner", Near(5f, -2f));
            owner.IsBrainActive = false;
            foreach (int category in new[] { 4934983, 4934984, 4934985, 4934986 }) owner.Descriptor.Proficiencies.Add((WeaponCategory)category);
            var focusRoot = Root(WeaponFocusParametrized);
            Func<JObject> featNames = () => new JObject(weapons.Select(pair =>
            {
                FeatureParam param = FirearmKindNames.Contains(pair.Key) ? Choice(focusRoot, pair.Key) : new FeatureParam(pair.Value.Category);
                Feature feature = owner.Descriptor.Progression.Features.AddFeature(focusRoot, null);
                feature.Param = param;
                string sheet = feature.Name;
                owner.Descriptor.RemoveFact(feature);
                return new JProperty(pair.Key, new JObject { ["sheet"] = sheet, ["list"] = new JArray(focusRoot.Items.Where(value => value.Param == param ||
                    value.Param?.Blueprint != null && ReferenceEquals(value.Param.Blueprint, param.Blueprint)).Select(value => value.Name)) });
            }));
            // What the item card is filled with.
            Func<JObject> cards = () => new JObject(weapons.Select(pair =>
            {
                var weapon = new ItemEntityWeapon(pair.Value);
                weapon.Identify();
                var data = Kingmaker.UI.Common.UIUtilityItem.FillTooltipData(weapon, new Kingmaker.UI.Tooltip.TooltipData());
                return new JProperty(pair.Key, new JObject { ["subname"] = data.Texts.TryGetValue(Kingmaker.UI.Tooltip.TooltipElement.Subname, out string sub) ? sub : null,
                    ["hands"] = data.Texts.TryGetValue(Kingmaker.UI.Tooltip.TooltipElement.Twohanded, out string held) ? held : null });
            }));
            Func<string, string, int> times = (text, part) => string.IsNullOrEmpty(part) ? 0 : ((text ?? "").Length - (text ?? "").Replace(part, "").Length) / part.Length;
            if (settings == null)
            {
                rows["absent"] = read();
                rows["absentFeats"] = featNames();
                rows["absentCards"] = cards();
                Judge(Id("product") == "baseline" || (string)Record["labelStatus"] == "none" || string.IsNullOrEmpty((string)Record["labelStatus"]), "labels were installed without Weapon Focus Plus");
                // Without the other mod every weapon shows its own type and hands, with no group.
                foreach (string kind in FirearmKindNames)
                    Judge((string)rows["absent"][kind]["type"] == weapons[kind].Type.TypeName && ((string)rows["absentCards"][kind]["subname"] ?? "").Contains(weapons[kind].Type.TypeName),
                        kind + " without Weapon Focus Plus: " + rows["absent"][kind].ToString(Newtonsoft.Json.Formatting.None));
                RemoveSpawned();
                yield return null;
                yield break;
            }
            int featBefore = (int)feat.GetValue(settings), itemBefore = (int)item.GetValue(settings);
            string crossbows = map != null && map.TryGetValue("LightCrossbow", out string named) ? named : null;
            Record["crossbowGroup"] = crossbows;
            var eastern = new[] { "4934983", "4934984", "4934985", "4934986" };
            Judge(eastern.All(category => map.ContainsKey(category)), "a group for one of the four Eastern weapons is missing");
            Record["easternGroups"] = new JObject(eastern.Where(map.ContainsKey).Select(category => new JProperty(category, map[category])));
            try
            {
                foreach (int featFormat in new[] { 0, 1, 2 }) foreach (int format in new[] { 0, 1, 2 })
                {
                    feat.SetValue(settings, featFormat);
                    item.SetValue(settings, format);
                    JObject row = read(), names = featNames(), card = cards();
                    string at = "feat format " + featFormat + ", item format " + format + ": ";
                    rows["feat-" + featFormat + "-item-" + format] = new JObject { ["items"] = row, ["feats"] = names, ["cards"] = card };
                    string shown = format == 0 ? "hands" : "type", cardShown = format == 0 ? "hands" : "subname";
                    foreach (string kind in FirearmKindNames)
                        // "feat" is the name of the native category a firearm borrows, a crossbow's own; no firearm feat or card shows it.
                        Judge(times((string)row[kind]["type"] + row[kind]["hands"], crossbows) == 0 && times(card[kind].ToString(), crossbows) == 0 && times(names[kind].ToString(), crossbows) == 0,
                            at + kind + " is labelled " + row[kind].ToString(Newtonsoft.Json.Formatting.None) + names[kind].ToString(Newtonsoft.Json.Formatting.None));
                    foreach (string bow in new[] { "LightCrossbow", "HeavyCrossbow" })
                        Judge(times((string)row[bow][shown], crossbows) == 1 && times((string)card[bow][cardShown], crossbows) == 1, at + bow + ": " + row[bow].ToString(Newtonsoft.Json.Formatting.None));
                    foreach (string category in eastern.Where(map.ContainsKey))
                    {
                        string group = map[category];
                        Judge(times((string)row[category][shown], group) == 1 && times((string)card[category][cardShown], group) == 1, at + category + " shows its group " +
                            times((string)row[category][shown], group) + " times: " + row[category].ToString(Newtonsoft.Json.Formatting.None));
                        Judge(times((string)names[category]["sheet"], group) == (featFormat == 0 ? times((string)names["LightCrossbow"]["sheet"], crossbows) : 1),
                            at + category + "'s feat: " + names[category].ToString(Newtonsoft.Json.Formatting.None));
                    }
                }
                feat.SetValue(settings, 1);
                item.SetValue(settings, 1);
                // A player's own groups.json: another name for the crossbow group.
                foreach (string key in map.Where(pair => pair.Value == crossbows).Select(pair => pair.Key).ToArray()) map[key] = "Custom Bolts";
                rows["custom-map"] = read();
                foreach (string kind in FirearmKindNames) Judge(!((string)rows["custom-map"][kind]["type"] + rows["custom-map"][kind]["hands"]).Contains("Custom Bolts"), kind + " reads the custom crossbow group");
                Judge(rows["custom-map"]["LightCrossbow"].ToString().Contains("Custom Bolts"), "a real crossbow lost the custom group");
                foreach (string key in map.Where(pair => pair.Value == "Custom Bolts").Select(pair => pair.Key).ToArray()) map[key] = crossbows;
                // The card itself, as the inventory draws it.
                var photos = new JArray();
                Record["photos"] = photos;
                Game.Instance.IsPaused = false;
                var drawn = new JObject();
                rows["drawnCards"] = drawn;
                // The group on the hand-use line, on the type line, and on the type line with the player's own group name.
                foreach (string place in new[] { "hands", "type", "custom" })
                {
                    item.SetValue(settings, place == "hands" ? 0 : 1);
                    string bolts = place == "custom" ? "Custom Bolts" : crossbows;
                    string[] renamed = map.Where(pair => pair.Value == crossbows).Select(pair => pair.Key).ToArray();
                    if (place == "custom") foreach (string key in renamed) map[key] = bolts;
                    foreach (object wait in RenderedCards(weapons, place, crossbows, bolts, eastern.Where(map.ContainsKey).ToDictionary(value => value, value => map[value]), cards(), photos, drawn)) yield return wait;
                    if (place == "custom") foreach (string key in renamed) map[key] = crossbows;
                }
                Game.Instance.IsPaused = true;

                // The player's own switch in the mod list. The mod stays loaded; nothing of this mod may stay in its groups.
                UnityModManagerNet.UnityModManager.ModEntry entry = UnityModManagerNet.UnityModManager.modEntries.Single(value => ReferenceEquals(value.Assembly, plus));
                MethodInfo apply = integration.GetMethod("Apply", Any, null, Type.EmptyTypes, null);
                Func<string> state = () => (string)integration.GetProperty("Status", Any).GetValue(null, null);
                var off = new JObject { ["statusOn"] = state(), ["oursOn"] = eastern.Count(map.ContainsKey) };
                rows["switched-off"] = off;
                entry.Active = false;
                try
                {
                    apply.Invoke(null, null);
                    off["active"] = entry.Active;
                    off["loaded"] = entry.Assembly != null;
                    off["status"] = state();
                    off["ours"] = eastern.Count(map.ContainsKey);
                    off["items"] = read();
                    off["cards"] = cards();
                    foreach (string kind in FirearmKindNames)
                        Judge(times(off["items"][kind]["type"] + "" + off["items"][kind]["hands"], crossbows) == 0 && times(off["cards"][kind].ToString(), crossbows) == 0 && ((string)off["items"][kind]["type"]).StartsWith(weapons[kind].Type.TypeName, StringComparison.Ordinal),
                            kind + " with Weapon Focus Plus switched off: " + off["items"][kind].ToString(Newtonsoft.Json.Formatting.None));
                }
                finally
                {
                    entry.Active = true;
                    apply.Invoke(null, null);
                }
                off["statusAgain"] = state();
                off["oursAgain"] = eastern.Count(map.ContainsKey);
                Judge((string)off["statusOn"] == "ready" && !(bool)off["active"] && (bool)off["loaded"] && (string)off["status"] == "provider-off" && (int)off["ours"] == 0 && (string)off["statusAgain"] == "ready" && (int)off["oursAgain"] == eastern.Length,
                    "Weapon Focus Plus switched off and on again: " + off["status"] + ", " + off["ours"] + ", " + off["statusAgain"] + ", " + off["oursAgain"]);
            }
            finally
            {
                feat.SetValue(settings, featBefore);
                item.SetValue(settings, itemBefore);
                foreach (string key in map.Where(pair => pair.Value == "Custom Bolts").Select(pair => pair.Key).ToArray()) map[key] = crossbows;
            }
            // Its blueprint is only this process's: a save that holds it could not be loaded.
            RemoveSpawned();
            yield return null;
        }

        /// <summary>
        /// Puts each weapon in the open inventory's stash and reads the card the game draws for its slot: every text with the place
        /// it stands in, none left out. The character's hands are empty meanwhile, so no card of another item is drawn beside it.
        /// </summary>
        private IEnumerable<object> RenderedCards(Dictionary<string, BlueprintItemWeapon> weapons, string place, string crossbows, string bolts, Dictionary<string, string> eastern, JObject expected, JArray photos, JObject places)
        {
            UnitEntityData unit = Game.Instance.Player.MainCharacter.Value;
            var drawn = new JObject();
            places[place] = drawn;
            var opened = new JObject();
            var stock = new Dictionary<string, ItemEntityWeapon>();
            var laidAside = unit.Body.HandsEquipmentSets.SelectMany(hands => new HandSlot[] { hands.PrimaryHand, hands.SecondaryHand }).Where(hand => hand.HasItem).ToDictionary(hand => hand, hand => hand.Item);
            ItemSlot.IgnoreLock.Retain();
            try
            {
                foreach (HandSlot hand in laidAside.Keys) hand.RemoveItem(false);
                foreach (string name in new[] { "Pistol", "Musket", "Blunderbuss", "LightCrossbow", "4934984" })
                {
                    var weapon = new ItemEntityWeapon(weapons[name]);
                    weapon.Identify();
                    stock[name] = (ItemEntityWeapon)Game.Instance.Player.Inventory.Add(weapon);
                }
                foreach (object wait in OpenInventoryFor(unit, opened)) yield return wait;
                foreach (string name in stock.Keys.ToArray())
                {
                    var slot = StashSlot(stock[name]);
                    var trigger = slot == null ? null : slot.GetComponentInChildren<Kingmaker.UI.Tooltip.TooltipTrigger>(true) ?? slot.GetComponentInParent<Kingmaker.UI.Tooltip.TooltipTrigger>();
                    if (trigger == null) { Judge(false, name + ": the inventory has no slot with a card for it"); continue; }
                    RevealIconRow(slot.transform);
                    KeyValuePair<string, string>[] texts;
                    try
                    {
                        trigger.ShowTooltipManual(true);
                        float shown = Time.realtimeSinceStartup;
                        yield return Until("the card", () => Time.realtimeSinceStartup - shown > 1f, 10);
                        texts = CardTexts();
                        foreach (object wait in CaptureGc(photos, Id("product") + "-card-" + place + "-" + name)) yield return wait;
                    }
                    finally { trigger.ShowTooltipManual(false); }
                    string group = eastern.TryGetValue(name, out string own) ? own : name == "LightCrossbow" ? bolts : null;
                    string line = (string)expected[name][place == "hands" ? "hands" : "subname"], other = (string)expected[name][place == "hands" ? "subname" : "hands"];
                    string[] with = texts.Where(text => text.Value.Contains(group ?? crossbows) || text.Value.Contains(bolts)).Select(text => text.Key).ToArray();
                    drawn[name] = new JObject { ["title"] = stock[name].Name, ["group"] = group, ["placesWithGroup"] = new JArray(with), ["line"] = line,
                        ["texts"] = new JArray(texts.Select(text => new JObject { ["place"] = text.Key, ["text"] = text.Value })) };
                    Judge(texts.Any(text => text.Value.Contains(stock[name].Name)) && !string.IsNullOrEmpty(line) && texts.Any(text => text.Value.Contains(line)) && with.Length == (group == null ? 0 : 1) &&
                        (group == null || line.Contains(group) && !(other ?? "").Contains(group)), place + ", " + name + ": the drawn card says " + string.Join(" | ", texts.Select(text => text.Key + "=" + text.Value).ToArray()));
                    float left = Time.realtimeSinceStartup;
                    yield return Until("the card to go", () => Time.realtimeSinceStartup - left > 0.5f, 10);
                }
            }
            finally
            {
                CloseServiceWindow();
                foreach (ItemEntityWeapon weapon in stock.Values) Game.Instance.Player.Inventory.Remove(weapon);
                foreach (var pair in laidAside) pair.Key.InsertItem(pair.Value);
                ItemSlot.IgnoreLock.Release();
            }
            float closed = Time.realtimeSinceStartup;
            yield return Until("the inventory to close", () => Time.realtimeSinceStartup - closed > 1.5f, 10);
        }

        private static KeyValuePair<string, string>[] CardTexts()
        {
            var card = Game.Instance.UI.TooltipsController?.TooltipConstructor;
            if (card == null) return new KeyValuePair<string, string>[0];
            return card.GetComponentsInChildren<Component>(false).Where(part => part != null && (part.GetType().Name == "TextMeshProUGUI" || part.GetType().Name == "Text"))
                .Select(part => new KeyValuePair<string, string>((part.transform.parent == null ? "" : part.transform.parent.name + "/") + part.name, part.GetType().GetProperty("text")?.GetValue(part, null) as string))
                .Where(text => !string.IsNullOrEmpty(text.Value)).ToArray();
        }

        // ---- 6: the stored pistol in the inventory ----

        private static JArray DollSlots(UnitEntityData unit, out bool shown)
        {
            var rows = new JArray();
            var room = UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.DollRoom>();
            shown = room?.AvatarHands != null;
            if (!shown) return rows;
            FieldInfo renderers = typeof(UnitViewHandSlotData).GetField("m_VisualModelRenderers", Any);
            int index = 0;
            foreach (HandsEquipmentSet hands in unit.Body.HandsEquipmentSets)
            {
                WeaponSet view = room.AvatarHands.Sets[hands];
                foreach (UnitViewHandSlotData slot in new[] { view.MainHand, view.OffHand })
                {
                    if (slot.VisibleItem == null) continue;
                    var list = ((IEnumerable)renderers.GetValue(slot)).Cast<Renderer>().Where(value => value).ToArray();
                    rows.Add(new JObject { ["set"] = index, ["hand"] = slot.IsOff ? "off" : "main", ["item"] = slot.VisibleItem.Blueprint.name, ["selected"] = slot.IsActiveSet,
                        ["inHand"] = slot.IsInHand, ["place"] = slot.VisualSlot.ToString(), ["model"] = (bool)slot.VisualModel, ["renderers"] = list.Length, ["visible"] = list.Count(value => value.enabled) });
                }
                index++;
            }
            return rows;
        }

        private void JudgeDoll(string stage, JArray rows)
        {
            foreach (JToken slot in rows.Where(value => (bool)value["model"]))
            {
                bool pistol = ((string)slot["item"]).IndexOf("Pistol", StringComparison.Ordinal) >= 0, selected = (bool)slot["selected"];
                bool visible = (int)slot["visible"] > 0;
                if (selected || !pistol) Judge(visible, stage + ": " + slot["item"] + " of set " + slot["set"] + " is not shown");
                else Judge(!visible, stage + ": the stored " + slot["item"] + " of set " + slot["set"] + " is shown at " + slot["place"]);
            }
        }

        private IEnumerator<object> FollowUpInventoryPistol()
        {
            bool loaded = Id("doll") == "loaded";
            UnitEntityData unit = Game.Instance.Player.MainCharacter.Value;
            string[][] sets = { new[] { "Pistol", null }, new[] { "Musket", null }, new[] { "Pistol", "Pistol" }, new[] { "Longsword", null } };
            if (!loaded)
            {
                Game.Instance.IsPaused = true;
                for (int index = 0; index < 4; index++)
                {
                    HandsEquipmentSet hands = unit.Body.HandsEquipmentSets[index];
                    if (hands.PrimaryHand.HasItem) hands.PrimaryHand.RemoveItem(false);
                    if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
                    Func<string, ItemEntityWeapon> make = name => new ItemEntityWeapon(FirearmKindNames.Contains(name) ? Firearm(name) : PlainWeapon(WeaponCategory.Longsword));
                    hands.PrimaryHand.InsertItem(make(sets[index][0]));
                    if (sets[index][1] != null) hands.SecondaryHand.InsertItem(make(sets[index][1]));
                }
                unit.Body.CurrentHandEquipmentSetIndex = 0;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
            }
            var photos = new JArray();
            Record["photos"] = photos;
            var stages = new JObject();
            Record["stages"] = stages;
            EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
            float opened = Time.realtimeSinceStartup;
            Func<bool> open = () => UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.Inventory>()?.IsShow == true;
            yield return Until("the inventory", () => open() && Time.realtimeSinceStartup - opened > 3f, 30);
            var steps = loaded ? new[] { 0, 1 } : new[] { 0, 1, 0, 2, 3, 0, -1, 1 };
            int number = 0;
            foreach (int step in steps)
            {
                string stage = (++number) + (step < 0 ? "-reopened" : "-set-" + (step + 1));
                if (step < 0)
                {
                    EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
                    opened = Time.realtimeSinceStartup;
                    yield return Until("the inventory to close", () => Time.realtimeSinceStartup - opened > 1.5f, 10);
                    EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
                    opened = Time.realtimeSinceStartup;
                    yield return Until("the inventory again", () => open() && Time.realtimeSinceStartup - opened > 3f, 30);
                }
                else
                {
                    unit.Body.CurrentHandEquipmentSetIndex = step;
                    opened = Time.realtimeSinceStartup;
                    yield return Until("the drawn set", () => Time.realtimeSinceStartup - opened > 2.5f, 10);
                }
                JArray rows = DollSlots(unit, out bool shown);
                stages[stage] = rows;
                Judge(shown && rows.Count > 0, stage + ": the inventory character was not readable");
                JudgeDoll(stage, rows);
                foreach (object wait in CaptureGc(photos, Id("product") + (loaded ? "-loaded" : "") + "-doll-" + stage)) yield return wait;
            }
            EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
            opened = Time.realtimeSinceStartup;
            yield return Until("the inventory to close", () => Time.realtimeSinceStartup - opened > 1.5f, 10);
            unit.Body.CurrentHandEquipmentSetIndex = 0;
            Game.Instance.IsPaused = true;
        }

        // ---- 8: the upright dashed line ----

        private static JObject LineOf(UnitEntityData unit)
        {
            CharacterUIDecal decal = unit.View.GetComponentsInChildren<CharacterUIDecal>(true).FirstOrDefault(value => ReferenceEquals(value.Unit, unit));
            if (decal == null) return new JObject { ["decal"] = false };
            IntentionLine line = decal.AttackLine;
            Func<string, object> read = name => typeof(IntentionLine).GetField(name, Any).GetValue(line);
            var renderer = line.GetComponent<LineRenderer>();
            var end = read("m_EndUnit") as UnitEntityData;
            bool active = (bool)read("m_IsActive");
            var row = new JObject { ["shown"] = active && line.gameObject.activeInHierarchy, ["to"] = !active ? null : end == null ? "a point" : ReferenceEquals(end, unit) ? "the shooter" : "the enemy" };
            if (active && renderer.positionCount > 1)
            {
                var points = new Vector3[renderer.positionCount];
                renderer.GetPositions(points);
                row["widthMeters"] = Math.Round(points.Max(point => new Vector2(point.x - points[0].x, point.z - points[0].z).magnitude), 2);
                row["heightMeters"] = Math.Round(points.Max(point => point.y) - points.Min(point => point.y), 2);
                row["alpha"] = Math.Round(renderer.startColor.a, 2);
            }
            return row;
        }

        /// <summary>One moment of the line's life: its ends, the character's own orders and queue, the target and the mode.</summary>
        private static JObject LineMoment(UnitEntityData unit, UnitEntityData foe, float began, Vector3 from)
        {
            JObject row = LineOf(unit);
            Func<UnitCommand, string> name = command => command.GetType().Name + (command.IsRunning ? ":running" : command.IsFinished ? ":finished" : ":waiting") + ">" +
                (ReferenceEquals(command.TargetUnit, foe) ? "the enemy" : ReferenceEquals(command.TargetUnit, unit) ? "the shooter" : "none");
            row["seconds"] = Math.Round(Time.realtimeSinceStartup - began, 2);
            row["orders"] = new JArray(unit.Commands.Raw.Where(command => command != null).Select(name));
            row["queue"] = new JArray(unit.Commands.Queue.Select(name));
            row["metresFromOrder"] = Math.Round(Vector3.Distance(unit.Position, from), 2);
            row["speed"] = Math.Round(unit.CurrentSpeedMps, 2);
            row["foeDead"] = foe.Descriptor.State.IsDead;
            row["inCombat"] = unit.IsInCombat;
            row["turnBased"] = CombatController.IsInTurnBasedCombat();
            return row;
        }

        /// <summary>The order the game predicts for the pointer, as its own line drawing receives it.</summary>
        private sealed class PredictionWatch : ICombatUpdateActionPredictions
        {
            internal JArray Rows = new JArray();

            public void ActionPrediction(Kingmaker.UnitLogic.Commands.Base.UnitCommand command, Kingmaker.TurnBasedMode.ActionsState states, Kingmaker.TurnBasedMode.PathVisualizer.VisualPathElement last)
            {
                var use = command as UnitUseAbility;
                Rows.Add(new JObject
                {
                    ["order"] = command.GetType().Name, ["ability"] = use?.Spell?.Blueprint?.name,
                    ["target"] = command.TargetUnit == null ? null : ReferenceEquals(command.TargetUnit, command.Executor) ? "the shooter" : "the enemy",
                    ["overused"] = states.Overused, ["outOfRange"] = states.IsOutOfRange, ["standard"] = states.Standard.Type.ToString(),
                    ["path"] = last.Position != Vector3.zero
                });
            }

            public void ClearPrediction() { Rows.Add("cleared"); }
        }

        private void HoverNothing(TurnController turn, UnitEntityData from)
        {
            turn.OnHoverObjectChanged(from.View.gameObject, null);
            typeof(TurnController).GetMethod("UpdateActionPredictions", Any).Invoke(turn, null);
        }

        private IEnumerator<object> FollowUpDashedLine()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            game.IsPaused = true;
            var silenced = SilenceOthers();
            if (!ReachLane(out Vector3 spot, out Vector3 away)) throw new InvalidOperationException("The fixture has no clear firing lane.");
            CloseTurnTutorial();
            UnitEntityData actor = Gunslinger("LineShooter", spot + away * 6f, 1, 20), foe = SpawnHostile(actor, spot), main = game.Player.MainCharacter.Value;
            actor.IsBrainActive = foe.IsBrainActive = false;
            foe.Descriptor.State.AddCondition(UnitCondition.CantMove);
            foe.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            observer.Shooters.Add(actor);
            ReachWeapon(actor, "Pistol");
            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            ammunition.Exactly(20, 20, 0);
            float radii = actor.View.Corpulence + foe.View.Corpulence;
            var rows = new JObject();
            Record["cases"] = rows;
            var photos = new JArray();
            Record["photos"] = photos;
            Func<double, Vector3> at = feet => ObstacleAnalyzer.GetNearestNode(spot + away * (float)(feet / FeetPerMeter + radii)).clampedPosition;
            try
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                Fight(actor, foe);
                actor.Memory.Add(foe).Visible = true;
                foe.Memory.Add(actor).Visible = true;
                main.JoinCombat();
                if (!foe.Memory.Contains(main)) foe.Memory.Add(main);
                game.Player.UpdateIsInCombat();
                game.IsPaused = false;
                yield return GameSeconds(0.3);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                foreach (object wait in WaitWitnessTurn(actor, controller, rows, "turn")) yield return wait;
                if (!WitnessTurnReady(actor, controller)) { findings.Add("the shooter never got a usable turn"); yield break; }
                TurnController turn = controller.CurrentTurn;
                game.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
                var predictions = new PredictionWatch();
                repairReleases.Add(EventBus.Subscribe(predictions).Dispose);
                var cases = new[]
                {
                    new { Name = "loaded-15", Weapon = "Pistol", Feet = 15d, Loaded = true, Auto = true, Armed = false },
                    new { Name = "loaded-23", Weapon = "Pistol", Feet = 23d, Loaded = true, Auto = true, Armed = false },
                    new { Name = "loaded-45", Weapon = "Pistol", Feet = 45d, Loaded = true, Auto = true, Armed = false },
                    new { Name = "deadeye-15", Weapon = "Pistol", Feet = 15d, Loaded = true, Auto = true, Armed = true },
                    new { Name = "deadeye-23", Weapon = "Pistol", Feet = 23d, Loaded = true, Auto = true, Armed = true },
                    new { Name = "deadeye-45", Weapon = "Pistol", Feet = 45d, Loaded = true, Auto = true, Armed = true },
                    new { Name = "crossbow-15", Weapon = "Crossbow", Feet = 15d, Loaded = true, Auto = false, Armed = false },
                    new { Name = "empty-manual-15", Weapon = "Pistol", Feet = 15d, Loaded = false, Auto = false, Armed = false },
                    new { Name = "empty-automatic-15", Weapon = "Pistol", Feet = 15d, Loaded = false, Auto = true, Armed = false },
                    new { Name = "empty-automatic-45", Weapon = "Pistol", Feet = 45d, Loaded = false, Auto = true, Armed = false }
                };
                string held = "Pistol";
                foreach (var test in cases)
                {
                    if (Id("play") == "loaded") break;
                    actor.Translocate(at(test.Feet), null);
                    // A weapon change spends the turn's actions, so it happens only when needed and the actions are given back.
                    ItemEntityWeapon weapon = test.Weapon == held ? actor.Body.PrimaryHand.MaybeWeapon : ReachWeapon(actor, test.Weapon);
                    held = test.Weapon;
                    yield return ReachRealSeconds(0.2f);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    foreach (var live in LiveDeadeye(actor, Blueprint<BlueprintBuff>("buff"))) live.Remove();
                    if (test.Armed)
                    {
                        actor.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                        var arming = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>("ability"))), new TargetWrapper(actor));
                        actor.Commands.Run(arming);
                        yield return Finished(arming);
                    }
                    if (test.Weapon != "Crossbow") SetRounds(weapon, test.Loaded);
                    if (test.Auto) AutoUseReload(actor); else actor.AutoUseAbility = null;
                    HoverNothing(turn, foe);
                    yield return ReachRealSeconds(0.4f);
                    var row = new JObject { ["before"] = LineOf(actor) };
                    rows[test.Name] = row;
                    row["usableTurn"] = WitnessTurnReady(actor, controller);
                    row["armed"] = LiveDeadeye(actor, Blueprint<BlueprintBuff>("buff")).Length;
                    row["feet"] = Math.Round((actor.DistanceTo(foe) - radii) * FeetPerMeter, 1);
                    predictions.Rows = new JArray();
                    row["pointer"] = R6NativeHoverPrediction(actor, foe, turn);
                    row["predicted"] = predictions.Rows;
                    // Read at once: the real mouse pointer of the desktop can replace this prediction a moment later.
                    row["hover"] = LineOf(actor);
                    yield return ReachRealSeconds(0.4f);
                    row["hoverLater"] = LineOf(actor);
                    foreach (object wait in CaptureGc(photos, Id("product") + "-line-" + test.Name)) yield return wait;
                    HoverNothing(turn, foe);
                    yield return ReachRealSeconds(0.5f);
                    row["hoverLeft"] = LineOf(actor);
                    bool empty = test.Weapon == "Pistol" && !test.Loaded;
                    Judge((string)row["hover"]["to"] != "the shooter", test.Name + ": the line runs from the shooter to the shooter");
                    // At 45 feet the line depends on whether the turn's movement still brings the target into range.
                    if (!empty && test.Feet < 40d) Judge((bool)row["hover"]["shown"], test.Name + ": the ordinary target line is missing");
                }

                // The reported play: point at an enemy with an empty pistol and click. While the reload runs the game predicts
                // nothing new, and the fight ends (another character's kill) before it would. A loaded pistol is the control.
                foreach (bool loaded in new[] { true, false })
                {
                    if (loaded != Id("play").Equals("loaded")) continue;
                    actor.Translocate(at(15d), null);
                    yield return ReachRealSeconds(0.2f);
                    SetRounds(actor.Body.PrimaryHand.MaybeWeapon, loaded);
                    AutoUseReload(actor);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    var play = new JObject { ["loaded"] = loaded };
                    rows["play"] = play;
                    play["usableTurn"] = WitnessTurnReady(actor, controller);
                    predictions.Rows = new JArray();
                    play["predicted"] = predictions.Rows;
                    R6NativeHoverPrediction(actor, foe, turn);
                    play["hover"] = LineOf(actor);
                    float clickedAt = Time.realtimeSinceStartup;
                    Vector3 orderedAt = actor.Position;
                    var life = new JArray();
                    play["life"] = life;
                    life.Add(LineMoment(actor, foe, clickedAt, orderedAt));
                    play["clicked"] = new ClickUnitHandler().OnClick(foe.View.gameObject, foe.Position, 0);
                    yield return ReachRealSeconds(0.4f);
                    play["ordered"] = LineOf(actor);
                    life.Add(LineMoment(actor, foe, clickedAt, orderedAt));
                    play["orders"] = new JArray(actor.Commands.Raw.Where(command => command != null).Select(command => command.GetType().Name + (command.IsRunning ? ":running" : "")));
                    foe.Descriptor.State.Immortality.Release();
                    foe.Descriptor.State.MarkedForDeath = true;
                    float began = Time.realtimeSinceStartup;
                    yield return Until("the end of the fight", () => foe.Descriptor.State.IsDead || Time.realtimeSinceStartup > began + 6f, 20);
                    play["foeDead"] = foe.Descriptor.State.IsDead;
                    life.Add(LineMoment(actor, foe, clickedAt, orderedAt));
                    // The game ends the fight by itself once no enemy is left. Only if it does not is it ended here, and the record says so.
                    began = Time.realtimeSinceStartup;
                    yield return Until("the fight to end by itself", () => !CombatController.IsInTurnBasedCombat() && !actor.IsInCombat || Time.realtimeSinceStartup > began + 10f, 25);
                    play["endedByItself"] = !CombatController.IsInTurnBasedCombat() && !actor.IsInCombat;
                    life.Add(LineMoment(actor, foe, clickedAt, orderedAt));
                    main.CombatState.LeaveCombat();
                    actor.CombatState.LeaveCombat();
                    game.Player.UpdateIsInCombat();
                    began = Time.realtimeSinceStartup;
                    yield return Until("real time", () => !CombatController.IsInTurnBasedCombat() || Time.realtimeSinceStartup > began + 8f, 20);
                    play["fightOver"] = LineOf(actor);
                    yield return ReachRealSeconds(1.0f);
                    life.Add(LineMoment(actor, foe, clickedAt, orderedAt));
                    if (!loaded) JudgeBaseline((string)play["hover"]["to"] == "the shooter" && life.Cast<JObject>().All(value => (bool)value["shown"] && (string)value["to"] == "the shooter") &&
                        ((JArray)life.Last()["orders"]).All(value => ((string)value).IndexOf(":finished", StringComparison.Ordinal) >= 0), "the line to the shooter itself did not outlive its order: " + life.ToString(Newtonsoft.Json.Formatting.None));
                    play["predictionsAfterTheOrder"] = predictions.Rows.Count;
                    // The play itself must have happened: a usable turn, a click on the enemy that became an order, and the end of the fight.
                    Judge((bool)play["usableTurn"] && (bool)play["clicked"] && ((JArray)play["orders"]).Count > 0 && ((JArray)play["predicted"]).Any(line => line is JObject) && (bool)play["foeDead"] &&
                        !CombatController.IsInTurnBasedCombat(), "the reported play did not take place: " + play.ToString(Newtonsoft.Json.Formatting.None));
                    Judge((bool)play["hover"]["shown"] == loaded && (string)play["hover"]["to"] != "the shooter" && (string)play["ordered"]["to"] != "the shooter" && (bool)play["fightOver"]["shown"] == false,
                        "the line of the reported play is wrong: " + play.ToString(Newtonsoft.Json.Formatting.None));
                }
            }
            finally
            {
                actor.CombatState.LeaveCombat();
                foe.CombatState.LeaveCombat();
                main.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
            }
            var after = new JObject();
            rows["afterCombat"] = after;
            RemoveWitness(foe);
            game.IsPaused = false;
            yield return GameSeconds(2.0);
            after["turnBased"] = CombatController.IsInTurnBasedCombat();
            after["standing"] = LineOf(actor);
            foreach (object wait in CaptureGc(photos, Id("product") + "-line-after-combat-" + Id("play"))) yield return wait;
            Vector3 left = actor.Position;
            float walkedAt = Time.realtimeSinceStartup;
            after["idle"] = LineMoment(actor, foe, walkedAt, left);
            actor.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(at(25d), 0.3f));
            yield return Until("the walk", () => Vector3.Distance(actor.Position, left) > 1f || Time.realtimeSinceStartup > walkedAt + 8f, 15);
            after["onTheWay"] = LineMoment(actor, foe, walkedAt, left);
            yield return GameSeconds(3.0);
            after["walking"] = LineOf(actor);
            after["arrived"] = LineMoment(actor, foe, walkedAt, left);
            Expect((double)after["onTheWay"]["metresFromOrder"] > 0.9d && (double)after["onTheWay"]["speed"] > 0d && !(bool)after["turnBased"], "the character did not walk after the fight: " + after.ToString(Newtonsoft.Json.Formatting.None));
            if (Id("play") != "loaded") JudgeBaseline(new[] { "idle", "onTheWay", "arrived" }.All(stage => (bool)after[stage]["shown"] && (string)after[stage]["to"] == "the shooter"), "the line did not stay with the standing and walking character: " + after.ToString(Newtonsoft.Json.Formatting.None));
            foreach (object wait in CaptureGc(photos, Id("product") + "-line-walking-" + Id("play"))) yield return wait;
            foreach (string stage in new[] { "standing", "walking" }) Judge((bool?)after[stage]["shown"] == false, "a line stays on the character after the fight (" + stage + ")");
            game.IsPaused = true;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
            controller.Activate();
            Restore(silenced);
        }
    }
}
