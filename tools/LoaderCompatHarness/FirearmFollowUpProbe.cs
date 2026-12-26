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
            Judge((bool)build["sameLevel-Pistol"]["taken"] == (bool)build["sameLevel-LightCrossbow"]["taken"], "a pistol's same-level pick differs from a crossbow's: " + build.ToString(Newtonsoft.Json.Formatting.None));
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
                bool reload = test.Held == "Reload", offHand = test.Held == "OffHand", crossbow = test.Held == "Crossbow";
                ItemSlot.IgnoreLock.Retain();
                ItemEntityWeapon weapon;
                try
                {
                    weapon = Equip(actor, crossbow ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid)
                        : offHand ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem) : Firearm(reload ? "Pistol" : test.Held));
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
                    if (offHand) actor.Body.SecondaryHand.InsertItem(weapon = new ItemEntityWeapon(Firearm("Pistol")));
                }
                finally { ItemSlot.IgnoreLock.Release(); }
                if (!crossbow) SetRounds(weapon, !reload);
                Feature feature = test.Master == null ? null : Give(actor, PointBlankMasterGuid, test.Master);
                actor.View.HandsEquipment.UpdateAll();
                actor.View.HandsEquipment.ForceSwitch(true);
                yield return GameSeconds(1.2);
                var row = new JObject { ["held"] = weapon.Blueprint.name };
                shots[test.Name] = row;
                foe.CombatState.AttackOfOpportunityCount = 1;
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
                    foe.CombatState.AttackOfOpportunityCount = 1;
                    counter.Count = 0;
                }
                row["ableToAct"] = actor.Descriptor.State.CanAct && actor.CombatState.CanActInCombat;
                if (!crossbow) QueueNatural(15);
                var attack = new UnitAttack(foe) { IsSingleAttack = !offHand };
                attack.IgnoreCooldown(null);
                actor.Commands.Run(attack);
                started = Now();
                yield return Until(test.Name, () => attack.IsFinished || Now() > started + 6, 30);
                yield return GameSeconds(1.0);
                CancelNatural();
                row["result"] = attack.Result.ToString();
                row["attacks"] = repairWatch.Attacks;
                row["opportunities"] = counter.Count;
                if (feature != null) actor.Descriptor.RemoveFact(feature);
                int fired = repairWatch.Attacks.Count(entry => (string)entry["weapon"] == weapon.Blueprint.name);
                row["shotsFired"] = fired;
                Judge(fired == 1, test.Name + ": " + fired + " shots");
                if (reload) Judge((int)row["reloadOpportunities"] == 1 && counter.Count == 0, test.Name + ": the reload provoked " + row["reloadOpportunities"] + " and the shot " + counter.Count);
                else Judge(counter.Count == test.Provokes, test.Name + ": provoked " + counter.Count + ", expected " + test.Provokes);
            }
            Game.Instance.IsPaused = true;
            ReleaseWitness(actor, foe);
        }

        private const string SavedMaster = "v217 Point-Blank Master";

        /// <summary>A character without a temporary blueprint, so that the save it is written to can be loaded again.</summary>
        private IEnumerator<object> FollowUpMasterSaved()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData master = PersistentWitness(Near(-3f, 0f));
            master.IsBrainActive = false;
            master.Descriptor.CustomName = SavedMaster;
            Level(master, Blueprint<BlueprintCharacterClass>("class"), null, 1);
            foreach (string root in new[] { WeaponFocusParametrized, WeaponSpecializationGuid, PointBlankMasterGuid }) Give(master, root, "Pistol");
            Record["owned"] = Has(master.Descriptor, PointBlankMasterGuid, "Pistol");
            Judge((bool)Record["owned"], "the feat was not given");
            yield return null;
        }

        private IEnumerator<object> FollowUpMasterLoaded()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData master = NamedUnit(SavedMaster);
            if (master == null) { findings.Add("the saved character was not found"); yield break; }
            Record["owned"] = Has(master.Descriptor, PointBlankMasterGuid, "Pistol");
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
                new { Name = "pistol-plain", Weapon = "Pistol", Feet = 15d, Studied = false },
                new { Name = "pistol-studied-near", Weapon = "Pistol", Feet = 15d, Studied = true },
                new { Name = "musket-studied-near", Weapon = "Musket", Feet = 20d, Studied = true },
                new { Name = "musket-studied-far", Weapon = "Musket", Feet = 48d, Studied = true },
                new { Name = "bow-plain", Weapon = "Longbow", Feet = 20d, Studied = false },
                new { Name = "bow-studied-near", Weapon = "Longbow", Feet = 20d, Studied = true },
                new { Name = "bow-studied-far", Weapon = "Longbow", Feet = 48d, Studied = true }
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
                row["feet"] = Math.Round(student.DistanceTo(foe) * FeetPerMeter, 1);
                row["rolls"] = repairWatch.Rolls;
                row["damage"] = repairWatch.Damage;
                row["marksAfter"] = new JArray(marks());
                if (stance != null) stance.Remove();
                student.Commands.InterruptAll(true);
                RemoveWitness(foe);
                yield return GameSeconds(3.0);
            }
            Func<string, int> bonus = name => (int?)((JArray)shots[name]["rolls"]).FirstOrDefault()?["bonus"] ?? int.MinValue;
            Func<string, int> packets = name => ((JArray)shots[name]["damage"]).Sum(value => ((JArray)value["packets"]).Count);
            Func<string, bool> spent = name => shots[name]["marksBefore"].Any() && shots[name]["marksAfter"].Count() < shots[name]["marksBefore"].Count();
            Judge(bonus("pistol-studied-near") > bonus("pistol-plain"), "a pistol gains no studied attack bonus");
            Judge(bonus("pistol-studied-near") - bonus("pistol-plain") == bonus("bow-studied-near") - bonus("bow-plain"), "a pistol's studied bonus differs from a bow's");
            Judge(packets("pistol-studied-near") > packets("pistol-plain") && packets("musket-studied-near") == packets("bow-studied-near") &&
                packets("musket-studied-far") == packets("bow-studied-far"), "studied strike treats a firearm differently from a bow");
            Judge(spent("pistol-studied-near") == spent("bow-studied-near") && spent("musket-studied-far") == spent("bow-studied-far"), "a firearm uses up studied combat differently from a bow");
            Record["studiedStrikeSpent"] = new JObject { ["pistolNear"] = spent("pistol-studied-near"), ["bowNear"] = spent("bow-studied-near"),
                ["musketFar"] = spent("musket-studied-far"), ["bowFar"] = spent("bow-studied-far") };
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
                ["FastOrdnance"] = (BlueprintFeature)Member(set, "FastOrdnance") };
            foreach (DictionaryEntry entry in (IDictionary)Member(set, "ConversionFeatures")) own[(string)entry.Key] = (BlueprintFeature)entry.Value;
            var extra = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(ExtraDiscoveryGuid);
            var ordinary = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NativeDiscoveryGuid);
            Record["installed"] = extra != null;
            Record["ordinaryOffers"] = new JObject(own.Select(pair => new JProperty(pair.Key, ordinary.AllFeatures.Count(value => ReferenceEquals(value, pair.Value)))));
            if (extra == null) { Judge(Id("provider") == "absent", "Extra Discovery is not installed"); yield break; }
            Record["extraOffers"] = new JObject(own.Select(pair => new JProperty(pair.Key, extra.AllFeatures.Count(value => ReferenceEquals(value, pair.Value)))));
            Record["others"] = new JArray(ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().Where(value => value != extra && value != ordinary &&
                value.AllFeatures != null && own.Values.Any(value.AllFeatures.Contains)).Select(value => value.name));
            var gates = new JObject();
            Record["gunChemist"] = gates;
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.IsBrainActive = false;
            chemist.Descriptor.CustomName = SavedChemist;
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            Level(chemist, alchemist, archetype, 4);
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
            Record["reload"] = ProductReload(chemist, ammo.Powder, ammo.Ball);
            UnitEntityData foe = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.4);
            var shots = new JObject();
            Record["shots"] = shots;
            WatchRepairs(chemist);
            foreach (object wait in FireHeld(chemist, foe, shots, "loaded-force")) yield return wait;
            Record["packets"] = repairWatch.Damage;
            Judge(repairWatch.Damage.ToString().Contains("ForceDamage"), "the round did not deal force damage after loading");
            Game.Instance.IsPaused = true;
        }

        // ---- 4: the ordnance damage lines ----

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
                Rows.Add(new JObject { ["target"] = evt.Target.UniqueId, ["message"] = data?.Msg, ["detail"] = (data?.Tooltip as string)?.Replace("\r", ""),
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
            // name, conversion, Intelligence, ring, the target's fire defence
            var cases = new[]
            {
                new { Name = "force-ring", Key = "force-bomb", Mind = 30, Ring = true, Defence = "none" },
                new { Name = "fire-positive", Key = (string)null, Mind = 30, Ring = false, Defence = "none" },
                new { Name = "fire-zero", Key = (string)null, Mind = 10, Ring = false, Defence = "none" },
                new { Name = "fire-negative", Key = (string)null, Mind = 6, Ring = false, Defence = "none" },
                new { Name = "fire-resisted", Key = (string)null, Mind = 30, Ring = false, Defence = "resist" },
                new { Name = "fire-immune", Key = (string)null, Mind = 30, Ring = false, Defence = "immune" },
                new { Name = "holy-neutral", Key = "holy-bomb", Mind = 30, Ring = false, Defence = "none" },
                new { Name = "exploding-splash", Key = (string)null, Mind = 30, Ring = false, Defence = "none" }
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
                JObject reload = ProductReload(chemist, ammo.Powder, ammo.Ball);
                Type runtime = Product(GunChemistRuntimeType);
                object record = runtime.GetMethod("PreviewLayer", Any).Invoke(null, new object[] { pistol });
                lines.Rows = new JArray();
                foreach (object wait in FireHeld(chemist, foe, shots, test.Name)) yield return wait;
                var row = (JObject)shots[test.Name];
                row["reload"] = reload["status"];
                row["lines"] = lines.Rows;
                row["foe"] = foe.UniqueId;
                // Splash: a neighbour of an Exploding Bullet's target, and the scatter route's holy share for a neutral creature.
                if (test.Name == "holy-neutral") runtime.GetMethod("DeliverAreaMinimum", Any).Invoke(null, new object[] { chemist, record, new[] { beside }, "followUpDamageLines" });
                JudgeLines(test.Name, row, foe, test.Mind, test.Ring, test.Defence);
                if (test.Name == "holy-neutral" || test.Name == "exploding-splash")
                {
                    string[] near = lines.Rows.Where(line => (string)line["target"] == beside.UniqueId).Select(line => (string)line["detail"] ?? "").ToArray();
                    row["splash"] = new JArray(near);
                    Judge(near.Length == 1 && (near[0].Contains("17 / 2 = <b>8</b>") || test.Name == "exploding-splash" && near[0].Contains("17 = <b>17</b>")),
                        test.Name + ": the splash line does not explain its amount: " + string.Join(" | ", near));
                }
                if (chemist.Body.Ring1.HasItem) TakeOff(chemist.Body.Ring1);
                RemoveWitness(foe);
                RemoveWitness(beside);
                yield return GameSeconds(6.5);
            }
            Game.Instance.IsPaused = true;
            RemoveSpawned();
        }

        private void JudgeLines(string name, JObject row, UnitEntityData foe, int mind, bool ring, string defence)
        {
            int bonus = (mind - 10) / 2;
            var direct = ((JArray)row["lines"]).Where(line => (string)line["target"] == foe.UniqueId).ToArray();
            JToken bomb = direct.FirstOrDefault(line => line["packets"].Any(packet => ((string)packet["dice"]).StartsWith("7d", StringComparison.Ordinal)));
            Judge(bomb != null, name + ": no ordnance damage was dealt");
            if (bomb == null) return;
            JToken packetOf = bomb["packets"].First(packet => ((string)packet["dice"]).StartsWith("7d", StringComparison.Ordinal));
            string die = name.StartsWith("force", StringComparison.Ordinal) ? "7d4" : "7d6";
            // The game itself writes a negative bonus as "–" followed by the signed number.
            string wanted = die + (bonus > 0 ? "+" + bonus : bonus < 0 ? "–" + bonus : "") + (name.StartsWith("holy", StringComparison.Ordinal) ? " / 2" : "") +
                " = <b>" + packetOf["amount"] + "</b>";
            Judge(((string)bomb["detail"] ?? "").Contains(wanted), name + ": the log says \"" + bomb["detail"] + "\", expected \"" + wanted + "\"");
            // The game applies immunity to the line's total and leaves the single packet's number as it was.
            int expected = defence == "immune" ? 0 : defence == "resist" ? Math.Max(0, (int)packetOf["amount"] - 5) : (int)packetOf["amount"];
            Judge((int)bomb["dealt"] == expected && (int)bomb["hitPointsLost"] == expected, name + ": dealt " + bomb["dealt"] + ", lost " + bomb["hitPointsLost"] + ", expected " + expected);
            JToken[] separate = direct.Where(line => line != bomb && ((string)line["detail"] ?? "").Contains("12 = <b>12</b>")).ToArray();
            Judge(separate.Length == (ring ? 1 : 0), name + ": " + separate.Length + " separate ring lines");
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
            if (settings == null) { rows["absent"] = read(); yield break; }
            int featBefore = (int)feat.GetValue(settings), itemBefore = (int)item.GetValue(settings);
            string crossbows = map != null && map.TryGetValue("LightCrossbow", out string named) ? named : null;
            Record["crossbowGroup"] = crossbows;
            try
            {
                foreach (int format in new[] { 0, 1, 2 })
                {
                    feat.SetValue(settings, format);
                    item.SetValue(settings, format);
                    JObject row = read();
                    rows["format-" + format] = row;
                    string shown = format == 0 ? "hands" : "type";
                    foreach (string kind in FirearmKindNames)
                        Judge(!((string)row[kind]["type"] ?? "").Contains(crossbows) && !((string)row[kind]["hands"] ?? "").Contains(crossbows), kind + " is labelled " + row[kind].ToString(Newtonsoft.Json.Formatting.None));
                    foreach (string bow in new[] { "LightCrossbow", "HeavyCrossbow" })
                        Judge(((string)row[bow][shown] ?? "").Contains(crossbows), bow + " lost its group: " + row[bow].ToString(Newtonsoft.Json.Formatting.None));
                    foreach (int category in new[] { 4934983, 4934984, 4934985, 4934986 })
                        if (map.TryGetValue(category.ToString(), out string group))
                            Judge(((string)row[category.ToString()][shown] ?? "").Contains(group) && (format == 0 || ((string)row[category.ToString()]["feat"] ?? "").Contains(group)),
                                category + " lost its group: " + row[category.ToString()].ToString(Newtonsoft.Json.Formatting.None));
                }
                // A player's own groups.json: another name for the crossbow group.
                foreach (string key in map.Where(pair => pair.Value == crossbows).Select(pair => pair.Key).ToArray()) map[key] = "Custom Bolts";
                rows["custom-map"] = read();
                foreach (string kind in FirearmKindNames) Judge(!((string)rows["custom-map"][kind]["type"] + rows["custom-map"][kind]["hands"]).Contains("Custom Bolts"), kind + " reads the custom crossbow group");
                Judge(rows["custom-map"]["LightCrossbow"].ToString().Contains("Custom Bolts"), "a real crossbow lost the custom group");
            }
            finally
            {
                feat.SetValue(settings, featBefore);
                item.SetValue(settings, itemBefore);
                foreach (string key in map.Where(pair => pair.Value == "Custom Bolts").Select(pair => pair.Key).ToArray()) map[key] = crossbows;
            }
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
                    play["clicked"] = new ClickUnitHandler().OnClick(foe.View.gameObject, foe.Position, 0);
                    yield return ReachRealSeconds(0.4f);
                    play["ordered"] = LineOf(actor);
                    play["orders"] = new JArray(actor.Commands.Raw.Where(command => command != null).Select(command => command.GetType().Name + (command.IsRunning ? ":running" : "")));
                    foe.Descriptor.State.Immortality.Release();
                    foe.Descriptor.State.MarkedForDeath = true;
                    float began = Time.realtimeSinceStartup;
                    yield return Until("the end of the fight", () => foe.Descriptor.State.IsDead || Time.realtimeSinceStartup > began + 6f, 20);
                    play["foeDead"] = foe.Descriptor.State.IsDead;
                    main.CombatState.LeaveCombat();
                    actor.CombatState.LeaveCombat();
                    game.Player.UpdateIsInCombat();
                    began = Time.realtimeSinceStartup;
                    yield return Until("real time", () => !CombatController.IsInTurnBasedCombat() || Time.realtimeSinceStartup > began + 8f, 20);
                    play["fightOver"] = LineOf(actor);
                    play["predictionsAfterTheOrder"] = predictions.Rows.Count;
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
            actor.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(at(25d), 0.3f));
            yield return GameSeconds(3.0);
            after["walking"] = LineOf(actor);
            foreach (object wait in CaptureGc(photos, Id("product") + "-line-walking-" + Id("play"))) yield return wait;
            foreach (string stage in new[] { "standing", "walking" }) Judge((bool?)after[stage]["shown"] == false, "a line stays on the character after the fight (" + stage + ")");
            game.IsPaused = true;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
            controller.Activate();
            Restore(silenced);
        }
    }
}
