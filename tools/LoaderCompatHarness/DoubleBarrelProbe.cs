using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS03 and GS04, the double-barreled pistol and musket: table values and menus, two rounds on one item, Gun Training with five
    /// types and the missed choice, exact-type and family bonuses, the models in both hands, and all of it after a save.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string TwoBarrels = "KingmakerGunslinger.Firearms.DoubleBarreledFirearms";
        private const string MakeUpType = "KingmakerGunslinger.Classes.GunTrainingMakeUp";
        private static readonly string[] DoubleKinds = { "DoubleBarreledPistol", "DoubleBarreledMusket" };

        private static object DoubleFamily(string kind) =>
            ((Array)ProductStatic("KingmakerGunslinger.Firearms.DoubleBarreledFamilies", "All")).Cast<object>().Single(value => Member(value, "Kind").ToString() == kind);

        private static BlueprintItemWeapon DoubleGun(string kind) => (BlueprintItemWeapon)Member(Member(DoubleFamily(kind), "Weapon"), "Item");

        private static BlueprintItemWeapon AnyGun(string kind) => kind.StartsWith("Double", StringComparison.Ordinal) ? DoubleGun(kind) : Firearm(kind);

        private static BlueprintFeature DoubleFeature(string kind, string member) => (BlueprintFeature)Member(DoubleFamily(kind), member);

        private static object GunTraining() => Member(ProductStatic(Bootstrap, "GunslingerClass"), "GunTraining");

        private static BlueprintFeatureSelection TrainingSelection() => (BlueprintFeatureSelection)Member(GunTraining(), "Selection");

        private static BlueprintFeature Training(string kind)
        {
            if (kind.StartsWith("Double", StringComparison.Ordinal)) return DoubleFeature(kind, "Training");
            object training = GunTraining();
            return (BlueprintFeature)training.GetType().GetMethod("ChoiceFor", Any).Invoke(training, new[] { Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmKind"), kind) });
        }

        private static object Ammo2(string name) => name == null ? null : name == "ball" ? ProductStatic("KingmakerGunslinger.Firearms.FirearmStateTokenCatalog", "DiagnosticLeadBall")
            : Member(ProductStatic("KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog", name == "paper" ? "PaperCartridge" : "FlareCartridge"), "LoadedAmmunition");

        /// <summary>A state of two barrels: what each holds ("ball", "paper", "flare" or null), which fires next (1 or 2), and the condition.</summary>
        private static object TwoRounds(string first, string second, int next, string condition = "Normal")
        {
            object barrels = first == null && second == null ? null : Product("KingmakerGunslinger.Firearms.FirearmBarrels").GetConstructors(Any).Single()
                .Invoke(new[] { Ammo2(first), Ammo2(second), (object)(next - 1) });
            return Product("KingmakerGunslinger.Firearms.FirearmState").GetMethod("WithBarrels", Any)
                .Invoke(null, new[] { barrels, Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), condition) });
        }

        /// <summary>"ball/paper next 1, Normal"; "empty, Broken".</summary>
        private static string Barrels(ItemEntityWeapon weapon)
        {
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            var arguments = new object[] { weapon, null, null };
            if (!(bool)service.GetType().GetMethod("TryGetExisting", Any).Invoke(service, arguments)) return "none: " + arguments[2];
            object state = Member(Member(arguments[1], "Repository"), "State"), barrels = Member(state, "Barrels");
            string condition = ", " + Member(state, "Condition");
            if (barrels == null) return "empty" + condition;
            Func<string, string> load = member =>
            {
                object held = Member(barrels, member);
                return held == null ? "-" : new[] { "ball", "paper", "flare" }.FirstOrDefault(name => Ammo2(name).Equals(held)) ?? held.ToString();
            };
            return load("First") + "/" + load("Second") + " next " + ((int)Member(barrels, "Next") + 1) + condition;
        }

        private void ExpectBarrels(JObject row, string key, ItemEntityWeapon weapon, string expected, string title)
        {
            string actual = Barrels(weapon);
            row[key] = actual;
            Expect(actual == expected, title + ": " + actual + " instead of " + expected);
        }

        // ---- identities, table values and menus ----

        private IEnumerator<object> DoubleBarrelFamilies()
        {
            Game.Instance.IsPaused = true;
            Record["status"] = (string)ProductStatic(TwoBarrels, "Status");
            Expect((string)Record["status"] == "ready", "the double-barreled firearms are not ready");
            UnitEntityData medium = Gunslinger("TableMedium", Near(2f, 0f), 1, 14), small = Gunslinger("TableSmall", Near(2f, 1.5f), 1, 14), target = SpawnHostile(medium, Near(5f, 0f));
            target.IsBrainActive = false;
            small.Descriptor.State.Size = Size.Small;
            var rows = new JObject();
            Record["table"] = rows;
            foreach (var one in new[] { Tuple.Create("DoubleBarreledPistol", "1d8", "1d6", 20, 1750, 5f, "Pistol"), Tuple.Create("DoubleBarreledMusket", "1d12", "1d10", 40, 2500, 11f, "Musket") })
            {
                BlueprintItemWeapon gun = DoubleGun(one.Item1), single = Firearm(one.Item7);
                ItemEntityWeapon held = Equip(medium, gun);
                JObject numbers = BrokenNumbers(medium, target, held);
                ItemEntityWeapon heldSmall = Equip(small, gun);
                JObject numbersSmall = BrokenNumbers(small, target, heldSmall);
                object definition = Member(Member(Member(DoubleFamily(one.Item1), "Weapon"), "Spec"), "Definition");
                var row = new JObject
                {
                    ["name"] = gun.Name, ["text"] = gun.Description, ["medium"] = numbers, ["small"] = numbersSmall, ["range"] = gun.AttackRange.Value, ["cost"] = gun.Cost, ["weight"] = gun.Weight,
                    ["twoHanded"] = gun.Type.IsTwoHanded, ["icon"] = gun.Icon == null ? null : gun.Icon.name, ["singleIcon"] = single.Icon == null ? null : single.Icon.name,
                    ["damageType"] = gun.Type.DamageType.Physical.Form.ToString(), ["definition"] = definition.ToString(), ["capacity"] = (int)Member(definition, "Capacity"),
                    ["misfire"] = (int)Member(definition, "MisfireValue"), ["burst"] = (int)Member(definition, "MisfireBurstRadiusFeet"),
                    ["model"] = gun.VisualParameters.Model == null ? null : gun.VisualParameters.Model.name,
                    ["projectiles"] = new JArray(gun.VisualParameters.Projectiles.Select(value => value.name).ToArray()),
                    ["singleProjectiles"] = new JArray(single.VisualParameters.Projectiles.Select(value => value.name).ToArray())
                };
                rows[one.Item1] = row;
                Expect((string)numbers["dice"] == one.Item2 && (string)numbersSmall["dice"] == one.Item3, one.Item1 + ": damage dice " + numbers["dice"] + " and " + numbersSmall["dice"]);
                Expect((int)numbers["edge"] == 20 && (int)numbers["multiplier"] == 4, one.Item1 + ": critical");
                Expect((int)Math.Round((float)row["range"]) == one.Item4 && (int)row["cost"] == one.Item5 && Math.Abs((float)row["weight"] - one.Item6) < 0.01f, one.Item1 + ": range, price or weight");
                Expect((int)row["capacity"] == 2 && (int)row["misfire"] == (one.Item7 == "Pistol" ? 2 : 3) && (int)row["burst"] == 5, one.Item1 + ": rounds, misfire or burst");
                Expect((bool)row["twoHanded"] == (one.Item7 == "Musket") && (string)row["damageType"] == single.Type.DamageType.Physical.Form.ToString(), one.Item1 + ": hands or damage type");
                Expect((string)row["icon"] != null && (string)row["icon"] != (string)row["singleIcon"], one.Item1 + ": no icon of its own");
                Expect((string)row["model"] != null && ((string)row["model"]).Contains(one.Item1), one.Item1 + ": no model of its own");
                Expect(JToken.DeepEquals(row["projectiles"], row["singleProjectiles"]), one.Item1 + ": another projectile than the single-barreled gun");
                yield return null;
            }

            // What the menus offer a proficient Gunslinger, and what stays known for old saves only.
            var menus = new JObject();
            Record["menus"] = menus;
            menus["Gun Training"] = Names(TrainingSelection().AllFeatures);
            menus["Rapid Reload"] = Names(((BlueprintFeatureSelection)Member(ProductStatic(Bootstrap, "FirearmFeats"), "RapidReload")).AllFeatures);
            foreach (string guid in new[] { WeaponFocusParametrized, "09c9e82965fb4334b984a1e9df3bd088", "31470b17e8446ae4ea0dacd6c5817d86", "7cf5edc65e785a24f9cf93af987d66b3", "f4201c85a991369408740c6888362e20" })
            {
                var feat = ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(guid);
                string[] firearms = feat.GetFullSelectionItems().Where(item => item != null && !ReferenceEquals(item.Param, null) && item.Param.Blueprint != null).Select(item => item.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
                menus[feat.Name] = new JArray(firearms);
                Expect(DoubleKinds.All(kind => firearms.Count(name => name.IndexOf(DoubleGun(kind).Name, StringComparison.OrdinalIgnoreCase) >= 0) == 1), feat.Name + ": not one entry for each new firearm");
            }
            Expect(menus["Gun Training"].Count() == 5 && menus["Rapid Reload"].Count() == 5, "Gun Training or Rapid Reload does not offer five types");
            Expect(!menus.Properties().SelectMany(menu => menu.Value).Any(name => ((string)name).Contains("Rifle") || ((string)name).Contains("Revolver")), "a menu offers a firearm of old saves");
            Record["legacy"] = new JArray(new[] { "Rifle", "Revolver" }.Select(kind => (object)new JObject { ["item"] = Firearm(kind).name, ["training"] = Training(kind).name }).ToArray());
            BlueprintAbility change = (BlueprintAbility)ProductStatic(TwoBarrels, "SwitchBarrel");
            Record["switchBarrel"] = new JObject { ["name"] = change.Name, ["icon"] = change.Icon == null ? null : change.Icon.name, ["held"] = medium.Descriptor.Abilities.GetAbility(change) != null };
            Expect((bool)Record["switchBarrel"]["held"], "no Switch Barrel with a double-barreled firearm in hand");
            Equip(medium, Firearm("Pistol"));
            yield return null;
            Expect(medium.Descriptor.Abilities.GetAbility(change) == null, "Switch Barrel stays with a single-barreled firearm");
        }

        private static JArray Names(IEnumerable<BlueprintFeature> features) => new JArray(features.Select(value => value.Name).ToArray());

        // ---- two rounds on one item ----

        private IEnumerator<object> DoubleBarrelRounds()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 near = from + (to - from).normalized * 2.4f;
            var rows = new JObject();
            Record["rounds"] = rows;
            string variant = ids.ContainsKey("variant") ? Id("variant") : "plain";
            Record["variant"] = variant;
            var ammunition = new AmmunitionScope();
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            var change = (BlueprintAbility)ProductStatic(TwoBarrels, "SwitchBarrel");
            try
            {
                foreach (string kind in DoubleKinds)
                {
                    var row = new JObject();
                    rows[kind] = row;
                    UnitEntityData actor = Gunslinger("TwoRounds", from, 7, 14), target = SpawnHostile(actor, near);
                    actor.IsBrainActive = target.IsBrainActive = false;
                    target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                    actor.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
                    actor.Descriptor.AddFact(FeatureNamed("PreciseShot"));
                    observer.Shooters.Add(actor);
                    ItemEntityWeapon gun = Equip(actor, DoubleGun(kind, variant));
                    actor.View.HandsEquipment.UpdateAll();
                    SetState(gun, TwoRounds(null, null, 1));

                    // Two reloads with the game's own command: powder and ball, then a paper cartridge. Each fills one barrel.
                    ammunition.Exactly(3, 3, 3);
                    PaperMode(actor, false);
                    foreach (object wait in ReloadOnce(actor, reload, Row2(row, "first reload"))) yield return wait;
                    ExpectBarrels((JObject)row["first reload"], "barrels", gun, "ball/- next 1, Normal", kind + ", first reload");
                    PaperMode(actor, true);
                    foreach (object wait in ReloadOnce(actor, reload, Row2(row, "second reload"))) yield return wait;
                    ExpectBarrels((JObject)row["second reload"], "barrels", gun, "ball/paper next 1, Normal", kind + ", second reload");
                    row["spent"] = ammunition.Counts();
                    Expect((int)row["spent"]["blackPowder"] == 2 && (int)row["spent"]["leadBalls"] == 2 && (int)row["spent"]["paperCartridges"] == 2, kind + ": two reloads did not cost one ball load and one cartridge");
                    row["full, reload offered"] = Available(actor, reload);
                    Expect(!(bool)row["full, reload offered"], kind + ": a full firearm can be reloaded");

                    // Switch and back by the free action; then two attacks of one order, oldest round first.
                    Fight(actor, target);
                    yield return GameSeconds(0.3);
                    UnitUseAbility command = Use(actor, change, actor, Row2(row, "switch"));
                    yield return Finished(command);
                    ExpectBarrels((JObject)row["switch"], "barrels", gun, "ball/paper next 2, Normal", kind + ", switch");
                    var single = Row2(row, "one attack after the switch");
                    foreach (object wait in BrokenShot(actor, target, gun, 15, single)) yield return wait;
                    single["muzzle"] = LastMuzzle(actor, gun);
                    ExpectBarrels(single, "barrels", gun, "ball/- next 1, Normal", kind + ", one attack");
                    Expect((int)single["rolls"] == 1 && (string)single["muzzle"]["marker"] == "MuzzleSecond", kind + ": the second barrel did not fire once from its own muzzle");

                    SetState(gun, TwoRounds("paper", "ball", 2));
                    PaperMode(actor, false);
                    ammunition.Exactly(0, 0, 0);
                    var full = Row2(row, "two attacks without a reload");
                    string afterFirst = null;
                    QueueNatural(15);
                    foreach (object wait in FullAttackRecorded(actor, target, full, () => afterFirst = Barrels(gun))) yield return wait;
                    CancelNatural();
                    full["after the first"] = afterFirst;
                    full["muzzle"] = LastMuzzle(actor, gun);
                    ExpectBarrels(full, "barrels", gun, "empty, Normal", kind + ", two attacks");
                    Expect(full["attackRolls"].Count() == 2 && afterFirst == "paper/- next 1, Normal" && (string)full["muzzle"]["marker"] == "MuzzleFirst", kind + ": two attacks did not fire the two rounds in order");

                    // One attack a round: the loaded second barrel gives no extra attack.
                    actor.Descriptor.Stats.BaseAttackBonus.AddModifier(-6, (GameLogicComponent)null, ModifierDescriptor.None);
                    SetState(gun, TwoRounds("ball", "ball", 1));
                    var lowly = Row2(row, "base attack bonus 1");
                    QueueNatural(15);
                    foreach (object wait in FullAttackRecorded(actor, target, lowly)) yield return wait;
                    CancelNatural();
                    ExpectBarrels(lowly, "barrels", gun, "-/ball next 2, Normal", kind + ", base attack bonus 1");
                    Expect(lowly["attackRolls"].Count() == 1, kind + ": a loaded barrel gave an extra attack");
                    actor.Descriptor.Stats.BaseAttackBonus.AddModifier(6, (GameLogicComponent)null, ModifierDescriptor.None);

                    // A misfire breaks the whole gun and keeps the other round; the second one explodes and loses both.
                    SetState(gun, TwoRounds("ball", "paper", 1));
                    JObject sound = BrokenNumbers(actor, target, gun);
                    var misfire = Row2(row, "misfire");
                    foreach (object wait in BrokenShot(actor, target, gun, 1, misfire)) yield return wait;
                    ExpectBarrels(misfire, "barrels", gun, "-/paper next 2, Broken", kind + ", misfire");
                    misfire["penalties"] = BrokenDelta(sound, BrokenNumbers(actor, target, gun));
                    Expect(OncePenalty((JObject)misfire["penalties"]), kind + ": Broken penalties");
                    SetState(gun, TwoRounds("ball", "ball", 1, "Broken"));
                    var second = Row2(row, "second misfire");
                    foreach (object wait in BrokenShot(actor, target, gun, 1, second)) yield return wait;
                    ExpectBarrels(second, "barrels", gun, "empty, Wrecked", kind + ", second misfire");

                    actor.Commands.InterruptAll(true);
                    foreach (UnitEntityData unit in new[] { target, actor })
                    {
                        unit.CombatState.LeaveCombat();
                        observer.Units.Remove(unit);
                        observer.Shooters.Remove(unit);
                        RemoveWitness(unit);
                        spawned.Remove(unit);
                    }
                    foreach (UnitEntityData unit in Game.Instance.State.Units.Where(value => value.IsInCombat).ToArray()) { unit.Commands.InterruptAll(true); unit.CombatState.LeaveCombat(); }
                    Game.Instance.Player.UpdateIsInCombat();
                    yield return GameSeconds(0.4);
                }
            }
            finally { ammunition.Dispose(); }
        }

        private IEnumerable<object> ReloadOnce(UnitEntityData actor, BlueprintAbility reload, JObject row)
        {
            actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
            UnitUseAbility command = Use(actor, reload, actor, row);
            double began = Now();
            yield return Until("a reload", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded) || Now() > began + 12, 40);
            yield return GameSeconds(0.2);
            row["result"] = command.Result.ToString();
            row["seconds"] = Math.Round(Now() - began, 2);
            actor.Commands.InterruptAll(true);
        }

        /// <summary>The marker the product uses for this gun's last shot.</summary>
        private static JObject LastMuzzle(UnitEntityData actor, ItemEntityWeapon gun)
        {
            var arguments = new object[] { actor, gun, null };
            var muzzle = (Transform)Product("KingmakerGunslinger.Assets.FirearmMuzzleDischargeCue").GetMethod("FindMuzzle", Any).Invoke(null, arguments);
            return new JObject { ["marker"] = muzzle == null ? null : muzzle.name, ["offHand"] = (bool)arguments[2], ["position"] = muzzle == null ? null : Point(muzzle.position) };
        }

        private static JArray Point(Vector3 value) => new JArray(Math.Round(value.x, 4), Math.Round(value.y, 4), Math.Round(value.z, 4));

        // ---- Gun Training with five types ----

        private static Pick TrainingPick(string kind) => new Pick(TrainingSelection().AssetGuid, Training(kind).AssetGuid);

        private UnitEntityData Trained(Func<Vector3, UnitEntityData> make, Vector3 at, string archetype, int levels, JObject row, params string[] kinds)
        {
            UnitEntityData unit = make(at);
            SetStats(unit, 12, 18, 14, 10, 14, 10);
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            int taken = 0;
            for (int level = 1; level <= levels; level++)
            {
                var step = new JObject();
                bool chooses = TrainingLevels(archetype).Contains(level);
                Pick[] picks = level == 1 ? StarterPick("Pistol") : chooses && taken < kinds.Length ? new[] { TrainingPick(kinds[taken++]) } : new Pick[0];
                LevelWith(unit, slinger, level, picks, step, archetype: level == 1 && archetype != null ? SlingerArchetype(archetype) : null);
                if (level > 1 && picks.Length > 0) row["level " + level] = step["picks"];
            }
            return unit;
        }

        private static int[] TrainingLevels(string archetype) => archetype == null ? new[] { 5, 9, 13, 17 } : archetype == "MysteriousStranger" ? new[] { 9, 13, 17 } : new int[0];

        private static JArray TrainingHeld(UnitEntityData unit) =>
            new JArray(new[] { "Pistol", "Musket", "Blunderbuss", "DoubleBarreledPistol", "DoubleBarreledMusket" }.Where(kind => unit.Descriptor.Progression.Features.HasFact(Training(kind))).ToArray());

        /// <summary>The recorded picks, "level: feature".</summary>
        private static JArray TrainingRecord(UnitEntityData unit) => new JArray(unit.Descriptor.Progression.GetSelectionData(TrainingSelection()).SelectionsByLevel
            .OrderBy(entry => entry.Key).SelectMany(entry => entry.Value.Select(value => entry.Key + ": " + value.name)).ToArray());

        /// <summary>At the next level: what can be chosen, then one choice, another instead, and leaving the page.</summary>
        private JObject TrainingPage(UnitEntityData unit, BlueprintCharacterClass slinger)
        {
            var row = new JObject();
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
            try
            {
                controller.SelectClass(slinger, false);
                controller.ApplyClassMechanics();
                FeatureSelectionState state = controller.State.Selections.FirstOrDefault(value => ReferenceEquals(value.Selection, TrainingSelection()));
                row["present"] = state != null;
                if (state == null) return row;
                IFeatureSelectionItem[] open = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview).Where(item => state.Selection.CanSelect(controller.Preview, controller.State, state, item)).ToArray();
                row["open"] = new JArray(open.Select(item => item.Feature.name).ToArray());
                if (open.Length > 1)
                {
                    row["first"] = controller.SelectFeature(state, open[0]);
                    FeatureSelectionState again = controller.State.Selections.First(value => ReferenceEquals(value.Selection, TrainingSelection()));
                    row["another instead"] = controller.SelectFeature(again, open[1]);
                    row["preview holds"] = new JArray(open.Where(item => controller.Preview.Progression.Features.HasFact((BlueprintFeature)item.Feature)).Select(item => item.Feature.name).ToArray());
                }
            }
            finally { controller.Cancel(); }
            return row;
        }

        private IEnumerator<object> DoubleBarrelProgression()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            var rows = new JObject();
            Record["progression"] = rows;
            int at = 0;
            foreach (var one in new[]
            {
                Tuple.Create("three old types first", (string)null, new[] { "Pistol", "Musket", "Blunderbuss" }, "DoubleBarreledPistol", 2),
                Tuple.Create("mixed order", (string)null, new[] { "DoubleBarreledMusket", "Pistol", "DoubleBarreledPistol" }, "Blunderbuss", 2),
                Tuple.Create("Mysterious Stranger", "MysteriousStranger", new[] { "Musket", "DoubleBarreledMusket" }, "Pistol", 3)
            })
            {
                var row = Row2(rows, one.Item1);
                UnitEntityData unit = Trained(where => Mercenary("Training", where), Near(2f, at++ * 1.5f), one.Item2, 16, row, one.Item3);
                row["page at 17"] = TrainingPage(unit, slinger);
                row["after leaving the page"] = TrainingHeld(unit);
                Expect(row["page at 17"]["open"] != null && row["page at 17"]["open"].Count() == one.Item5 && row["page at 17"]["preview holds"].Count() == 1, one.Item1 + ": choices at 17");
                Expect(row["after leaving the page"].Count() == one.Item3.Length, one.Item1 + ": leaving the page changed the training");
                var last = Row2(row, "level 17");
                LevelWith(unit, slinger, 17, new[] { TrainingPick(one.Item4) }, last);
                row["held"] = TrainingHeld(unit);
                row["record"] = TrainingRecord(unit);
                Expect(row["held"].Count() == one.Item3.Length + 1 && row["record"].Count() == one.Item3.Length + 1, one.Item1 + ": not one training for each choice");
                Expect(LostLevel(unit) == null, one.Item1 + ": a complete character is offered a missed choice");
                yield return null;
            }
        }

        // ---- the missed choice ----

        private static object LostLevel(UnitEntityData unit) => Product(MakeUpType).GetMethod("LostLevel", Any).Invoke(null, new object[] { unit.Descriptor });

        private static BlueprintAbility MakeUp() => (BlueprintAbility)ProductStatic(MakeUpType, "Ability");

        private static BlueprintAbility MakeUpFor(string kind) => MakeUp().GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityVariants>().Variants.Single(value => value.name.EndsWith("_" + kind, StringComparison.Ordinal));

        private static bool HasMakeUp(UnitEntityData unit) => unit.Descriptor.Abilities.GetAbility(MakeUp()) != null;

        /// <summary>A Gunslinger levelled as in earlier versions: with the two new types absent from the choice, the last one is lost.</summary>
        private UnitEntityData Veteran(Func<Vector3, UnitEntityData> make, Vector3 at, string archetype, int levels, JObject row, params string[] kinds)
        {
            BlueprintFeatureSelection selection = TrainingSelection();
            BlueprintFeature[] features = selection.Features, all = selection.AllFeatures;
            BlueprintFeature[] added = DoubleKinds.Select(Training).ToArray();
            selection.Features = features.Except(added).ToArray();
            selection.AllFeatures = all.Except(added).ToArray();
            try { return Trained(make, at, archetype, levels, row, kinds); }
            finally
            {
                selection.Features = features;
                selection.AllFeatures = all;
            }
        }

        /// <summary>Uses the missed choice with the game's own command and answers its question.</summary>
        private IEnumerable<object> AnswerMakeUp(UnitEntityData unit, string kind, bool accept, JObject row)
        {
            Ability root = unit.Descriptor.Abilities.GetAbility(MakeUp());
            row["offered"] = root != null;
            if (root == null) yield break;
            var data = new AbilityData(new AbilityData(root), MakeUpFor(kind));
            row["available"] = data.IsAvailable;
            bool paused = Game.Instance.IsPaused;
            Game.Instance.IsPaused = false;
            var command = new UnitUseAbility(data, new Kingmaker.Utility.TargetWrapper(unit));
            command.IgnoreCooldown(null);
            unit.Commands.Run(command);
            Func<Kingmaker.UI.DialogMessageBox> box = () => Kingmaker.UI.DialogMessageBox.Instance;
            yield return Until("the question", () => box() != null && box().IsShown, 20);
            for (int frame = 0; frame < 20; frame++) yield return null;
            row["shown"] = box() != null && box().IsShown;
            if (!(bool)row["shown"]) { findings.Add("the question did not open"); yield break; }
            row["text"] = ((TMPro.TextMeshProUGUI)Member(box(), "m_Messagelabel")).text;
            foreach (object wait in CaptureNamed(new JArray(), "missed-training-" + kind + (accept ? "-yes" : "-no"))) yield return wait;
            ((UnityEngine.UI.Button)Member(box(), accept ? "m_ButtonYes" : "m_ButtonNo")).onClick.Invoke();
            for (int frame = 0; frame < 30; frame++) yield return null;
            row["closed"] = !box().IsShown;
            Game.Instance.IsPaused = paused;
            row["held"] = TrainingHeld(unit);
            row["record"] = TrainingRecord(unit);
            row["stillOffered"] = HasMakeUp(unit);
        }

        private IEnumerator<object> DoubleBarrelMakeUp()
        {
            var rows = new JObject();
            Record["makeUp"] = rows;
            MethodInfo refresh = Product(MakeUpType).GetMethod("Refresh", Any);
            var people = new[]
            {
                Tuple.Create("level 17", (string)null, 17, new[] { "Pistol", "Musket", "Blunderbuss" }, true),
                Tuple.Create("level 20", (string)null, 20, new[] { "Blunderbuss", "Pistol", "Musket" }, true),
                Tuple.Create("level 16", (string)null, 16, new[] { "Pistol", "Musket", "Blunderbuss" }, false),
                Tuple.Create("Mysterious Stranger 20", "MysteriousStranger", 20, new[] { "Pistol", "Musket", "Blunderbuss" }, false),
                Tuple.Create("Pistolero 20", "Pistolero", 20, new string[0], false),
                Tuple.Create("Musket Master 20", "MusketMaster", 20, new string[0], false)
            };
            int at = 0;
            foreach (var one in people)
            {
                Game.Instance.IsPaused = true;
                var row = Row2(rows, one.Item1);
                UnitEntityData unit = Veteran(StarterCompanion, Near(2f, at++ * 1.2f), one.Item2, one.Item3, row, one.Item4);
                refresh.Invoke(null, new object[] { unit.Descriptor });
                row["held"] = TrainingHeld(unit);
                row["record"] = TrainingRecord(unit);
                row["lostLevel"] = LostLevel(unit) == null ? null : LostLevel(unit).ToString();
                row["offered"] = HasMakeUp(unit);
                Expect((bool)row["offered"] == one.Item5 && (row["lostLevel"].Type != JTokenType.Null) == one.Item5, one.Item1 + ": missed choice offered: " + row["offered"]);
                if (!one.Item5) { yield return null; continue; }
                string kind = one.Item3 == 17 ? "DoubleBarreledMusket" : "DoubleBarreledPistol";
                int before = TrainingBonus(unit, kind);
                foreach (object wait in AnswerMakeUp(unit, kind, false, Row2(row, "declined"))) yield return wait;
                Expect((bool?)row["declined"]["stillOffered"] == true && row["declined"]["held"].Count() == 3, one.Item1 + ": declining changed something");
                if (one.Item3 == 20)
                {
                    // Stays undecided for the save.
                    Record["undecided"] = unit.UniqueId;
                    continue;
                }
                foreach (object wait in AnswerMakeUp(unit, kind, true, Row2(row, "accepted"))) yield return wait;
                Expect((bool?)row["accepted"]["stillOffered"] == false && row["accepted"]["held"].Count() == 4 && row["accepted"]["record"].Last().ToString().StartsWith("17: ", StringComparison.Ordinal), one.Item1 + ": accepting did not record one choice at level 17");
                row["damageBonusGained"] = TrainingBonus(unit, kind) - before;
                Expect((int)row["damageBonusGained"] == unit.Descriptor.Stats.Dexterity.Bonus, one.Item1 + ": the accepted training does not add Dexterity to damage");
                object second = Product(MakeUpType).GetMethod("Accept", Any).Invoke(null, new[] { unit.Descriptor, Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmKind"), "DoubleBarreledPistol") });
                row["acceptedTwice"] = (bool)second;
                Expect(!(bool)second && TrainingHeld(unit).Count() == 4, one.Item1 + ": a second answer gave another training");
                Record["decided"] = unit.UniqueId;
            }
            Game.Instance.IsPaused = true;
        }

        private int TrainingBonus(UnitEntityData unit, string kind)
        {
            ItemEntityWeapon gun = Equip(unit, AnyGun(kind));
            int bonus = Rulebook.Trigger(new RuleCalculateWeaponStats(unit, gun, null)).DamageDescription.First().Bonus;
            unit.Body.PrimaryHand.RemoveItem();
            gun.Collection?.Remove(gun);
            return bonus;
        }

        // ---- exact types, families and a crossbow ----

        private IEnumerator<object> DoubleBarrelFeats()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["bonuses"] = rows;
            string[] kinds = { "Pistol", "Musket", "Blunderbuss", "DoubleBarreledPistol", "DoubleBarreledMusket" };
            BlueprintItemWeapon crossbow = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value.Category == WeaponCategory.LightCrossbow && value.Enchantments.Count == 0 &&
                !value.name.StartsWith("KMG", StringComparison.Ordinal)).OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            Func<UnitEntityData, UnitEntityData, JObject> all = (unit, target) =>
            {
                var numbers = new JObject();
                foreach (string kind in kinds.Concat(new[] { "crossbow" }))
                {
                    ItemEntityWeapon gun = Equip(unit, kind == "crossbow" ? crossbow : AnyGun(kind));
                    numbers[kind] = BrokenNumbers(unit, target, gun);
                    unit.Body.PrimaryHand.RemoveItem();
                    gun.Collection?.Remove(gun);
                }
                return numbers;
            };
            var parametrized = new Dictionary<string, BlueprintParametrizedFeature>
            {
                { "Weapon Focus", ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(WeaponFocusParametrized) },
                { "Greater Weapon Focus", ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>("09c9e82965fb4334b984a1e9df3bd088") },
                { "Weapon Specialization", ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>("31470b17e8446ae4ea0dacd6c5817d86") },
                { "Greater Weapon Specialization", ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>("7cf5edc65e785a24f9cf93af987d66b3") },
                { "Improved Critical", ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>("f4201c85a991369408740c6888362e20") }
            };
            var cases = new List<Tuple<string, string, Action<UnitEntityData>, string[], string, int>>();
            foreach (string kind in DoubleKinds)
            {
                string exact = kind;
                cases.Add(Tuple.Create("Gun Training, " + kind, (string)null, (Action<UnitEntityData>)(unit => unit.Descriptor.Progression.Features.AddFeature(Training(exact), null)), new[] { exact }, "damageBonus", 4));
                foreach (var feat in parametrized)
                    cases.Add(Tuple.Create(feat.Key + ", " + kind, (string)null, (Action<UnitEntityData>)(unit => unit.Descriptor.AddFact(feat.Value, null, new FeatureParam(DoubleFeature(exact, "Focus")))), new[] { exact },
                        feat.Key.EndsWith("Focus", StringComparison.Ordinal) ? "attack" : feat.Key == "Improved Critical" ? "edge" : "damageBonus", feat.Key.EndsWith("Focus", StringComparison.Ordinal) ? 1 : feat.Key == "Improved Critical" ? -1 : 2));
            }
            cases.Add(Tuple.Create("Gun Training, Pistol", (string)null, (Action<UnitEntityData>)(unit => unit.Descriptor.Progression.Features.AddFeature(Training("Pistol"), null)), new[] { "Pistol" }, "damageBonus", 4));
            int at = 0;
            foreach (var one in cases)
            {
                var row = Row2(rows, one.Item1);
                UnitEntityData unit = Gunslinger("Bonus", Near(2f + at % 4, at / 4 * 1.2f), 4, 14), target = SpawnHostile(unit, Near(6f, 0f));
                at++;
                target.IsBrainActive = false;
                JObject before = all(unit, target);
                one.Item3(unit);
                JObject after = all(unit, target);
                foreach (string kind in kinds.Concat(new[] { "crossbow" }))
                {
                    var delta = new JObject();
                    foreach (string value in new[] { "attack", "damageBonus", "edge", "multiplier" }) if ((int)after[kind][value] != (int)before[kind][value]) delta[value] = (int)after[kind][value] - (int)before[kind][value];
                    row[kind] = delta;
                    bool meant = one.Item4.Contains(kind);
                    Expect(meant ? delta.Count == 1 && (int?)delta[one.Item5] == one.Item6 : delta.Count == 0, one.Item1 + " with a " + kind + ": " + delta.ToString(Newtonsoft.Json.Formatting.None));
                }
                foreach (UnitEntityData gone in new[] { target, unit }) { observer.Units.Remove(gone); RemoveWitness(gone); spawned.Remove(gone); }
                yield return null;
            }

            // The specialists' own training goes by hand: what one-handed or two-handed training gives the single gun, it gives the double one.
            foreach (var one in new[] { Tuple.Create("Pistolero", "Pistol", "DoubleBarreledPistol", "DoubleBarreledMusket"), Tuple.Create("MusketMaster", "Musket", "DoubleBarreledMusket", "DoubleBarreledPistol") })
            {
                var row = Row2(rows, one.Item1 + " 5");
                UnitEntityData unit = Gunslinger("Specialist", Near(2f, 4f), 4, 14, SlingerArchetype(one.Item1)), target = SpawnHostile(unit, Near(6f, 0f));
                target.IsBrainActive = false;
                JObject before = all(unit, target);
                LevelWith(unit, Blueprint<BlueprintCharacterClass>("class"), 5, new Pick[0], Row2(row, "level 5"));
                JObject after = all(unit, target);
                foreach (string kind in kinds.Concat(new[] { "crossbow" })) row[kind] = new JObject { ["damage"] = (int)after[kind]["damageBonus"] - (int)before[kind]["damageBonus"], ["attack"] = (int)after[kind]["attack"] - (int)before[kind]["attack"] };
                Expect((int)row[one.Item2]["damage"] > 0 && JToken.DeepEquals(row[one.Item2], row[one.Item3]), one.Item1 + ": the double-barreled gun does not get the training of the single one");
                Expect(JToken.DeepEquals(row[one.Item4], row["crossbow"]), one.Item1 + ": the training leaks to the other hand's double-barreled gun");
                yield return null;
            }
        }

        // ---- models ----

        private IEnumerator<object> DoubleBarrelModels()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["models"] = rows;
            var stills = new JArray();
            Record["stills"] = stills;
            BlueprintRace[] races = BlueprintRoot.Instance.Progression.CharacterRaces.ToArray();
            foreach (var body in new[] { Tuple.Create("medium", "Human"), Tuple.Create("small", "Halfling") })
            {
                foreach (var hold in new[] { Tuple.Create("pistol main", "DoubleBarreledPistol", (string)null), Tuple.Create("pistol off hand", (string)null, "DoubleBarreledPistol"), Tuple.Create("two pistols", "DoubleBarreledPistol", "DoubleBarreledPistol"),
                    Tuple.Create("musket", "DoubleBarreledMusket", (string)null), Tuple.Create("single musket for comparison", "Musket", (string)null), Tuple.Create("single pistol for comparison", "Pistol", (string)null) })
                {
                    string key = body.Item1 + ", " + hold.Item1;
                    var row = Row2(rows, key);
                    Game.Instance.IsPaused = true;
                    UnitEntityData actor = Shaped(races.First(race => race.name.IndexOf(body.Item2, StringComparison.OrdinalIgnoreCase) >= 0), from);
                    actor.IsBrainActive = false;
                    row["size"] = actor.Descriptor.State.Size.ToString();
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
                    if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                    ItemEntityWeapon main = hold.Item2 == null ? null : new ItemEntityWeapon(AnyGun(hold.Item2)), off = hold.Item3 == null ? null : new ItemEntityWeapon(AnyGun(hold.Item3));
                    if (main != null) actor.Body.PrimaryHand.InsertItem(main);
                    if (off != null) actor.Body.SecondaryHand.InsertItem(off);
                    UnitEntityData target = SpawnHostile(actor, to);
                    target.IsBrainActive = false;
                    actor.View.HandsEquipment.UpdateAll();
                    row["on the back"] = new JObject();
                    actor.Orientation = Quaternion.LookRotation(to - from).eulerAngles.y;
                    yield return GameSeconds(0.8);
                    string file = "double-" + key.Replace(", ", "-").Replace(" ", "-");
                    SideStills(actor, file + "-stowed", stills);
                    Fight(actor, target);
                    actor.View.HandsEquipment.ForceSwitch(true);
                    yield return GameSeconds(1.4);
                    row["pose"] = MeasurePose(actor);
                    foreach (var held in new[] { Tuple.Create("main", main, false), Tuple.Create("off", off, true) })
                    {
                        if (held.Item2 == null) continue;
                        GameObject model = actor.View.HandsEquipment.GetWeaponModel(held.Item3);
                        row[held.Item1 + " model"] = ModelFacts(model, hold.Item1.StartsWith("single", StringComparison.Ordinal), key);
                    }
                    SideStills(actor, file, stills);
                    using (var camera = new SideCamera())
                    {
                        camera.AimAbove(actor);
                        string path = Path.Combine(evidenceDirectory, file + "-above.jpg");
                        camera.Still(path);
                        stills.Add(Path.GetFileName(path));
                    }
                    actor.Commands.InterruptAll(true);
                    foreach (UnitEntityData unit in new[] { target, actor }) { unit.CombatState.LeaveCombat(); observer.Units.Remove(unit); RemoveWitness(unit); spawned.Remove(unit); }
                    yield return GameSeconds(0.3);
                }
            }
            foreach (string size in new[] { "medium", "small" })
                foreach (var pair in new[] { Tuple.Create("pistol main", "single pistol for comparison"), Tuple.Create("musket", "single musket for comparison") })
                {
                    JToken two = rows[size + ", " + pair.Item1]["main model"], one = rows[size + ", " + pair.Item2]["main model"];
                    Expect(Math.Abs((double)two["gripToHandMeters"] - (double)one["gripToHandMeters"]) < 0.02, size + " " + pair.Item1 + ": the grip is not where the single-barreled gun has it");
                }
        }

        private UnitEntityData Shaped(BlueprintRace race, Vector3 at)
        {
            UnitEntityData unit = Mercenary("Shape", at);
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            unit.Descriptor.Progression.SetRace(race);
            LevelWith(unit, slinger, 1, StarterPick("Pistol"), new JObject());
            unit.Position = at;
            spawned.Add(unit);
            observer.Units.Add(unit);
            return unit;
        }

        private JObject ModelFacts(GameObject model, bool single, string title)
        {
            if (model == null) { findings.Add(title + ": no weapon model"); return null; }
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true).Where(value => value.enabled).ToArray();
            Transform grip = model.transform.Find("Grip") ?? model.transform.Find("KMG_Grip"), first = model.transform.Find("MuzzleFirst"), second = model.transform.Find("MuzzleSecond");
            var facts = new JObject
            {
                ["name"] = model.name, ["visible"] = renderers.Length > 0 && model.activeInHierarchy, ["meshes"] = new JArray(model.GetComponentsInChildren<MeshFilter>(true).Select(value => value.sharedMesh == null ? null : value.sharedMesh.name).ToArray()),
                ["gripToHandMeters"] = grip == null || model.transform.parent == null ? -1d : Math.Round(Vector3.Distance(grip.position, model.transform.parent.position), 4),
                ["muzzles"] = first == null || second == null ? null : new JArray(Point(first.position), Point(second.position)),
                ["betweenMuzzlesMeters"] = first == null || second == null ? 0d : Math.Round(Vector3.Distance(first.position, second.position), 4)
            };
            if (!single) Expect((bool)facts["visible"] && (double)facts["betweenMuzzlesMeters"] > 0.005 && facts["meshes"].Any(name => ((string)name ?? "").Contains("DoubleBarreled")), title + ": the gun has no model or muzzles of its own");
            return facts;
        }

        // ---- a save ----

        /// <summary>Two items in every kind of state on the fixture's main character, and the two veterans of the earlier script.</summary>
        private IEnumerator<object> DoubleBarrelSave()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var states = new JObject();
            Record["states"] = states;
            foreach (var one in SavedStates())
            {
                var gun = new ItemEntityWeapon(DoubleGun(one.Item1));
                Game.Instance.Player.Inventory.Add(gun);
                SetState(gun, TwoRounds(one.Item2, one.Item3, one.Item4, one.Item5));
                states[Barrels(gun)] = one.Item1;
            }
            Expect(states.Count == SavedStates().Length, "two saved states are the same");

            var undecided = Row2(Record, "undecided");
            Veteran(StarterCompanion, Near(2f, 0f), null, 17, undecided, "Pistol", "Musket", "Blunderbuss");
            UnitEntityData decided = Veteran(StarterCompanion, Near(2f, 1.2f), null, 17, Row2(Record, "decided"), "Musket", "Blunderbuss", "Pistol");
            Product(MakeUpType).GetMethod("Accept", Any).Invoke(null, new[] { decided.Descriptor, Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmKind"), "DoubleBarreledPistol") });
            Expect(TrainingHeld(decided).Count() == 4, "the accepted choice before the save");

            // One infused round in each barrel, by the same chemist.
            UnitEntityData chemist = StarterCompanion(Near(2f, 2.4f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 20;
            Level(chemist, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid), ChemistArchetype(), 4);
            ItemEntityWeapon infused = Equip(chemist, DoubleGun("DoubleBarreledPistol"));
            SetState(infused, TwoRounds(null, null, 1));
            Toggle(chemist).IsOn = true;
            Game.Instance.Player.Inventory.Add(Ammo("BlackPowder"), 4);
            Game.Instance.Player.Inventory.Add(Ammo("LeadBall"), 4);
            int uses = Uses(chemist);
            var layers = Row2(Record, "infusions");
            layers["first reload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            layers["after one"] = LayersOf(infused);
            layers["second reload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            layers["after two"] = LayersOf(infused);
            layers["uses spent"] = uses - Uses(chemist);
            layers["barrels"] = Barrels(infused);
            Expect((int)layers["uses spent"] == 2 && ((JArray)layers["after two"]).All(value => (string)value["status"] == "Present") && (string)layers["after one"][1]["status"] == "Absent", "each barrel did not get an infusion of its own");
            yield return GameSeconds(0.1);
        }

        private static Tuple<string, string, string, int, string>[] SavedStates() => new[]
        {
            Tuple.Create("DoubleBarreledPistol", "ball", "paper", 1, "Normal"), Tuple.Create("DoubleBarreledPistol", "ball", "paper", 2, "Normal"),
            Tuple.Create("DoubleBarreledPistol", "flare", (string)null, 1, "Broken"), Tuple.Create("DoubleBarreledMusket", (string)null, "ball", 2, "Normal"),
            Tuple.Create("DoubleBarreledMusket", "paper", "paper", 2, "Broken"), Tuple.Create("DoubleBarreledMusket", (string)null, (string)null, 1, "Broken")
        };

        private static JArray LayersOf(ItemEntityWeapon weapon)
        {
            Type carrier = Product(GunChemistRuntimeType).GetNestedType("Carrier", Any);
            return new JArray(new[] { "Instance", "Second" }.Select(name =>
            {
                object read = carrier.GetMethod("Read", Any).Invoke(carrier.GetField(name, Any).GetValue(null), new object[] { weapon });
                object record = Member(read, "Record");
                return (object)new JObject { ["status"] = Member(read, "Status").ToString(), ["record"] = record == null ? null : record.ToString() };
            }).ToArray());
        }

        private IEnumerator<object> DoubleBarrelLoad()
        {
            Game.Instance.IsPaused = true;
            var states = new JObject();
            Record["states"] = states;
            foreach (ItemEntityWeapon gun in Game.Instance.Player.Inventory.Items.OfType<ItemEntityWeapon>().Where(item => DoubleKinds.Any(kind => ReferenceEquals(item.Blueprint, DoubleGun(kind))) && item.HoldingSlot == null))
                states[Barrels(gun)] = DoubleKinds.Single(kind => ReferenceEquals(gun.Blueprint, DoubleGun(kind)));
            foreach (var one in SavedStates())
            {
                string text = (one.Item2 == null && one.Item3 == null ? "empty" : (one.Item2 ?? "-") + "/" + (one.Item3 ?? "-") + " next " + one.Item4) + ", " + one.Item5;
                Expect((string)states[text] == one.Item1, "after the load there is no " + one.Item1 + " with " + text);
            }
            Expect(states.Count == SavedStates().Length, "the load changed the number of different firearms");

            UnitEntityData[] people = Game.Instance.Player.AllCharacters.Where(unit => unit.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>("class")) == 17).ToArray();
            UnitEntityData undecided = people.Single(unit => TrainingHeld(unit).Count() == 3), decided = people.Single(unit => TrainingHeld(unit).Count() == 4);
            var veterans = Row2(Record, "veterans");
            veterans["undecided"] = HasMakeUp(undecided);
            veterans["decided"] = HasMakeUp(decided);
            veterans["decidedRecord"] = TrainingRecord(decided);
            Expect((bool)veterans["undecided"] && !(bool)veterans["decided"], "after the load the missed choice is offered to the wrong character");
            foreach (object wait in AnswerMakeUp(undecided, "DoubleBarreledMusket", true, Row2(veterans, "accepted after the load"))) yield return wait;
            Expect(TrainingHeld(undecided).Count() == 4 && !HasMakeUp(undecided), "accepting after the load");

            UnitEntityData chemist = Game.Instance.Player.AllCharacters.Single(unit => unit.Body.PrimaryHand.MaybeWeapon != null && ReferenceEquals(unit.Body.PrimaryHand.MaybeWeapon.Blueprint, DoubleGun("DoubleBarreledPistol")));
            var layers = Row2(Record, "infusions");
            ItemEntityWeapon infused = chemist.Body.PrimaryHand.MaybeWeapon;
            layers["barrels"] = Barrels(infused);
            layers["layers"] = LayersOf(infused);
            Expect((string)layers["barrels"] == "ball/ball next 1, Normal" && ((JArray)layers["layers"]).All(value => (string)value["status"] == "Present"), "the two infusions after the load");
            FindProjectileLane(out Vector3 from, out Vector3 to);
            UnitEntityData target = SpawnHostile(chemist, from + (to - from).normalized * 2.4f);
            chemist.Position = from;
            chemist.IsBrainActive = target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            chemist.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
            observer.Shooters.Add(chemist);
            Fight(chemist, target);
            yield return GameSeconds(0.4);
            foreach (object wait in BrokenShot(chemist, target, infused, 15, Row2(layers, "first shot"))) yield return wait;
            layers["after the first shot"] = LayersOf(infused);
            layers["barrels after"] = Barrels(infused);
            Expect((string)layers["barrels after"] == "-/ball next 2, Normal" && (string)layers["after the first shot"][0]["status"] == "Absent" && JToken.DeepEquals(layers["after the first shot"][1], layers["layers"][1]), "the first shot touched the other barrel's infusion");
        }
    }
}
