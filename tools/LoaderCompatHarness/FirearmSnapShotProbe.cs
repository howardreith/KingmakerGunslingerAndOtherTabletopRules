using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Call of the Wild's Snap Shot feats with firearms. Every reaction is provoked through the game's own engagement
    /// controller, so its threat, budget and command rules decide; the probe only sets the starting state and counts.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class SnapCase
        {
            internal string Name, Held = "Pistol", Focus = "Pistol", By = "engine";
            internal bool Improved, Greater, Loaded = true, Auto, Paper, Rapid, Wrecked, Reflexes, Twice, Deadeye, Sword, TurnBased;
            internal int Powder = 20, PaperCount = 20;
            internal double Meters = 1.3;
            // What the repaired build must do: shots, reloads, opportunities spent and the foe's answers to a reload.
            internal int Shots, Reloads, Spent, Answers;
            // The cases below bind one shot to its trigger: what is held, what changes and when, and what must be left.
            internal string Group, Off, State, Meddle, Stage, After;
            internal bool Twirl, Lightning, Miss, NoThreat, NoGrit;
            internal int Natural = 15, Loose, Uses, Discharges, Pool = -1, Flares;
            internal bool Infuse, InfuseFullAttack, Live, UsedRound, Bought;
        }

        private static readonly SnapCase[] SnapCases =
        {
            new SnapCase { Name = "crossbow-first", Held = "Crossbow", Focus = "LightCrossbow", Shots = 1, Spent = 1 },
            new SnapCase { Name = "loaded", Shots = 1, Spent = 1 },
            new SnapCase { Name = "loaded-musket", Held = "Musket", Focus = "Musket", Shots = 1, Spent = 1 },
            new SnapCase { Name = "loaded-blunderbuss", Held = "Blunderbuss", Focus = "Blunderbuss", Shots = 1, Spent = 1 },
            new SnapCase { Name = "loaded-other-firearm-focus", Focus = "Musket" },
            new SnapCase { Name = "loaded-crossbow-focus", Focus = "LightCrossbow" },
            new SnapCase { Name = "crossbow-control", Held = "Crossbow", Focus = "LightCrossbow", Shots = 1, Spent = 1 },
            new SnapCase { Name = "crossbow-pistol-focus", Held = "Crossbow", Focus = "Pistol" },
            new SnapCase { Name = "empty-automatic-off", Loaded = false, Paper = true, Rapid = true },
            new SnapCase { Name = "empty-paid-reload", Loaded = false, Auto = true },
            new SnapCase { Name = "empty-no-cartridges", Loaded = false, Auto = true, Paper = true, Rapid = true, PaperCount = 0 },
            new SnapCase { Name = "empty-free-reload", Loaded = false, Auto = true, Paper = true, Rapid = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "empty-last-cartridge-twice", Loaded = false, Auto = true, Paper = true, Rapid = true, PaperCount = 1, Reflexes = true, Twice = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "wrecked", Wrecked = true, Loaded = false, Auto = true, Paper = true, Rapid = true },
            new SnapCase { Name = "reflexes-loaded-twice", Reflexes = true, Twice = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "reflexes-reload-twice", Reflexes = true, Twice = true, Auto = true, Paper = true, Rapid = true, Shots = 2, Reloads = 1, Spent = 2, Answers = 1 },
            new SnapCase { Name = "bow", Held = "Longbow", Focus = "Longbow", Shots = 1, Spent = 1 },
            new SnapCase { Name = "reach-improved-bow", Held = "Longbow", Focus = "Longbow", Meters = 2.8, Improved = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "greater-bow", Held = "Longbow", Focus = "Longbow", Improved = true, Greater = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "sword-beside-empty-pistol", Loaded = false, Sword = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "reach-basic", Meters = 2.8 },
            new SnapCase { Name = "reach-improved", Meters = 2.8, Improved = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "reach-improved-crossbow", Held = "Crossbow", Focus = "LightCrossbow", Meters = 2.8, Improved = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "greater", Improved = true, Greater = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "greater-crossbow", Held = "Crossbow", Focus = "LightCrossbow", Improved = true, Greater = true, Shots = 1, Spent = 1 },
            new SnapCase { Name = "deadeye-adds-no-reach", Meters = 6, Improved = true, Deadeye = true },
            // The foe's own acts: a shot of its own beside the shooter (that attack is the one "answer"), and walking away.
            new SnapCase { Name = "foe-shoots", By = "shot", Shots = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "foe-shoots-empty", By = "shot", Loaded = false, Auto = true, Answers = 1 },
            new SnapCase { Name = "foe-leaves", By = "leave", Shots = 1, Spent = 1 },
            new SnapCase { Name = "foe-leaves-crossbow", By = "leave", Held = "Crossbow", Focus = "LightCrossbow", Shots = 1, Spent = 1 },
            // The foe holds a crossbow here, so the shooter's reload draws no answer from it.
            new SnapCase { Name = "turn-based-free-reload", TurnBased = true, By = "shot", Loaded = false, Auto = true, Paper = true, Rapid = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "turn-based-foe-shoots", TurnBased = true, By = "shot", Shots = 1, Spent = 1, Answers = 1 },
            new SnapCase { Name = "turn-based-foe-shoots-empty", TurnBased = true, By = "shot", Loaded = false, Auto = true, Answers = 1 },
            new SnapCase { Name = "turn-based-sword-control", TurnBased = true, By = "shot", Loaded = false, Sword = true, Shots = 1, Spent = 1, Answers = 1 }
        };

        /// <summary>A Snap Shot feat by Call of the Wild's name for it. Without that mod there is only this mod's own base feat.</summary>
        private static BlueprintFeature WildFeat(string field)
        {
            if (!HasCallOfTheWild && field == "snap_shot") return Feat(OwnSnapShot);
            Assembly wild = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name == "CallOfTheWild");
            return (BlueprintFeature)wild.GetType("CallOfTheWild.NewFeats").GetField(field, Any).GetValue(null);
        }

        private static int RoundsIn(ItemEntityWeapon weapon) => (int)Loaded(weapon)["loadedRounds"];

        private static JToken Rounds(ItemEntityWeapon weapon) => weapon.Blueprint.IsRanged && FirearmKindNames.Any(kind => ReferenceEquals(Firearm(kind), weapon.Blueprint)) ? Loaded(weapon) : null;

        private IEnumerator<object> FollowUpSnapShot()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            Record["component"] = new JArray(WildFeat("snap_shot").ComponentsArray.Select(value => value.GetType().Name).Distinct());
            Type integration = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Compatibility.CotwFirearmSnapShot", false);
            Record["status"] = integration == null ? "none" : (string)integration.GetProperty("Status", Any).GetValue(null, null);
            bool wild = HasCallOfTheWild;
            Record["callOfTheWild"] = wild;
            Judge((string)Record["status"] == (wild ? "ready" : "own-feat"), "the Snap Shot integration is " + Record["status"]);

            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            controller.Activate();
            CloseTurnTutorial();
            var silenced = SilenceOthers();
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 along = (to - from).normalized;
            string group = ids.TryGetValue("cases", out string chosen) ? chosen : null;
            UnitEntityData shooter = group == "infused" ? BoundaryChemist(out _, out _, out _, false) : Gunslinger("SnapShooter", from, 1, 20);
            shooter.Translocate(from, null);
            UnitEntityData foe = SpawnHostile(shooter, from + along * 1.3f), main = game.Player.MainCharacter.Value;
            shooter.IsBrainActive = foe.IsBrainActive = false;
            shooter.Descriptor.Proficiencies.Add(WeaponCategory.LightCrossbow);
            shooter.Descriptor.Proficiencies.Add(WeaponCategory.Longbow);
            shooter.Stats.AdditionalAttackBonus.BaseValue = 40;
            shooter.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            foe.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            foe.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
            foe.View.HandsEquipment.UpdateAll();
            shooter.Descriptor.AddFact(WildFeat("snap_shot"));
            observer.Shooters.Add(shooter);

            // The feat's own requirement, with each Weapon Focus on its own.
            var gates = new JObject();
            Record["prerequisites"] = gates;
            SnapPrerequisites(shooter, gates);
            // This mod's own feat asks for any Weapon Focus; only Call of the Wild's has a group of alternatives to compare.
            foreach (string weapon in wild ? FirearmKindNames.Concat(new[] { "Longbow", "Longsword" }) : new string[0])
            {
                Feature focus = Give(shooter, WeaponFocusParametrized, weapon);
                foreach (string feat in new[] { "snap_shot", "improved_snap_shot" })
                {
                    // Dexterity, attack bonus and the other feats are left out: only the "one of these" group is compared.
                    bool met = WildFeat(feat).ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite>()
                        .Where(value => value.Group == Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite.GroupType.Any)
                        .Any(value => value.Check(null, shooter.Descriptor, null));
                    gates[feat + "-" + weapon] = met;
                    Judge(met == (weapon != "Longsword"), feat + " with Weapon Focus (" + weapon + "): " + met);
                }
                shooter.Descriptor.RemoveFact(focus);
            }

            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            var answers = new RollCounter { Attacker = foe, Target = shooter };
            repairReleases.Add(EventBus.Subscribe(answers).Dispose);
            WatchRepairs(shooter);
            var rows = new JObject();
            Record["cases"] = rows;
            game.IsPaused = false;
            try
            {
                Fight(shooter, foe);
                shooter.Memory.Add(foe).Visible = true;
                foe.Memory.Add(shooter).Visible = true;
                // The game allows no reaction before a combatant's own initiative.
                yield return GameSeconds(1);
                shooter.CombatState.Cooldown.Initiative = foe.CombatState.Cooldown.Initiative = 0f;
                yield return Until("both to act in combat", () => shooter.CombatState.CanActInCombat && foe.CombatState.CanActInCombat, 20);
                bool all = group == null;
                if (group == "bound" || group == "supply")
                {
                    SightWall.Install();
                    repairReleases.Add(SightWall.Remove);
                    AfterReactionReload.Install();
                    repairReleases.Add(AfterReactionReload.Remove);
                }
                // The improved and the greater feat are Call of the Wild's alone.
                foreach (SnapCase test in SnapCases.Concat(BoundSnapCases).Where(value => wild || !value.Improved && !value.Greater).Where(value => all ? value.Group == null : value.Group == group || value.TurnBased && group == "turn-based"))
                {
                    if (test.TurnBased && !SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue)
                    {
                        main.JoinCombat();
                        if (!foe.Memory.Contains(main)) foe.Memory.Add(main);
                        game.Player.UpdateIsInCombat();
                        yield return GameSeconds(0.3);
                        SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                        controller.Activate();
                        CloseTurnTutorial();
                        yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                        foreach (object wait in WaitWitnessTurn(shooter, controller, rows, "turn")) yield return wait;
                    }
                    foreach (object wait in RunSnapCase(test, shooter, foe, from, along, ammunition, answers, rows)) yield return wait;
                    // These shots have no second one to compare with. After a natural 1 the same shot is taken again, and the miss stays in the record.
                    for (int again = 1; again <= 3 && new[] { "crossbow-control", "bow", "greater", "greater-crossbow", "greater-bow" }.Contains(test.Name) &&
                        rows[test.Name]?["rolls"] is JArray rolled && rolled.Count == 1 && (int)rolled[0]["die"] == 1; again++)
                    {
                        rows[test.Name + " natural 1, " + again] = rows[test.Name];
                        foreach (object wait in RunSnapCase(test, shooter, foe, from, along, ammunition, answers, rows)) yield return wait;
                    }
                    if (!test.TurnBased) continue;
                    // Every turn-based case starts its own turn-based fight.
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                    controller.Activate();
                    yield return GameSeconds(1);
                    Fight(shooter, foe);
                }
                // A natural 1 deals no damage; the ordinary shots are alike, so any of them that hit can be compared.
                double plain = new[] { "loaded", "foe-shoots", "foe-leaves", "empty-free-reload" }.Select(name => SnapBonus(rows, name)).FirstOrDefault(value => !double.IsNaN(value));
                if (all && wild)
                {
                    var greater = new JObject { ["pistol"] = SnapBonus(rows, "greater") - plain,
                        ["crossbow"] = SnapBonus(rows, "greater-crossbow") - SnapBonus(rows, "crossbow-control"), ["bow"] = SnapBonus(rows, "greater-bow") - SnapBonus(rows, "bow"),
                        ["pistolAttack"] = SnapAttack(rows, "greater") - SnapAttack(rows, "loaded"), ["bowAttack"] = SnapAttack(rows, "greater-bow") - SnapAttack(rows, "bow") };
                    Record["greaterSnapShotAdds"] = greater;
                    Judge(new[] { "pistol", "crossbow", "bow" }.All(name => Math.Abs((double)greater[name] - 2) < 0.1) && (int)greater["pistolAttack"] == (int)greater["bowAttack"],
                        "Greater Snap Shot treats a pistol differently: " + greater.ToString(Newtonsoft.Json.Formatting.None));
                }
            }
            finally
            {
                shooter.CombatState.LeaveCombat();
                foe.CombatState.LeaveCombat();
                main.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
            }

            yield return GameSeconds(0.5);
            if (group == null) foreach (object wait in OpposedSnapShots(shooter, foe, from, along, ammunition, rows)) yield return wait;
            game.IsPaused = true;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
            controller.Activate();
            Restore(silenced);
        }

        private static int SnapAttack(JObject rows, string name) => (int?)rows[name]?["rolls"]?.FirstOrDefault()?["bonus"] ?? int.MinValue;

        private static double SnapBonus(JObject rows, string name)
        {
            JToken packet = rows[name]?["damage"]?.FirstOrDefault()?["packets"]?.FirstOrDefault();
            if (packet == null) return double.NaN;
            string text = (string)packet;
            int plus = text.LastIndexOf('+'), equal = text.LastIndexOf('=');
            return double.Parse(text.Substring(plus + 1, equal - plus - 1), System.Globalization.CultureInfo.InvariantCulture);
        }

        private IEnumerable<object> RunSnapCase(SnapCase test, UnitEntityData shooter, UnitEntityData foe, Vector3 from, Vector3 along,
            AmmunitionScope ammunition, RollCounter answers, JObject rows)
        {
            // A foe that stands still and is only out of sight has not left: this mod's own feat gives no weapon a reaction then.
            // The game with Call of the Wild's feat gives a bow one.
            if (test.Name == "sight-lost-bow" && !HasCallOfTheWild) test.Shots = test.Spent = 0;
            var row = new JObject();
            rows[test.Name] = row;
            var added = new List<Fact>();
            ModifiableValue.Modifier missing = null;
            row["began"] = Math.Round(Now(), 1);
            shooter.Commands.InterruptAll(true);
            foe.Commands.InterruptAll(true);
            // Out of reach while the case is prepared, so that nothing is provoked early.
            foe.Translocate(from + along * 12f, null);
            // A free Lightning Reload is one a round; an earlier case's belongs to an earlier round.
            if (test.Lightning) yield return GameSeconds(6.6);
            Vector3 origin = from, spot = from + along * (float)test.Meters;
            shooter.Translocate(origin, null);
            ammunition.Exactly(test.Powder, test.Powder, test.PaperCount);
            ItemSlot.IgnoreLock.Retain();
            ItemEntityWeapon weapon;
            try
            {
                if (shooter.Body.SecondaryHand.HasItem) shooter.Body.SecondaryHand.RemoveItem(false);
                weapon = Equip(shooter, test.Held == "Crossbow" ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid) :
                    test.Held == "Longbow" ? PlainWeapon(WeaponCategory.Longbow) : Firearm(test.Held));
                string held = test.By == "shot" ? NativeLightCrossbowGuid : NativeShortswordItem;
                if (test.TurnBased || foe.Body.PrimaryHand.MaybeWeapon?.Blueprint.AssetGuid != held)
                {
                    Equip(foe, ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(held));
                    foe.View.HandsEquipment.UpdateAll();
                    foe.View.HandsEquipment.ForceSwitch(true);
                }
                if (test.Off != null)
                {
                    var other = new ItemEntityWeapon(Firearm(test.Off));
                    shooter.Body.SecondaryHand.InsertItem(other);
                    SetRounds(other, true);
                }
                if (test.Sword) shooter.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
            }
            finally { ItemSlot.IgnoreLock.Release(); }
            bool firearm = test.Held != "Crossbow" && test.Held != "Longbow";
            if (firearm) SetRounds(weapon, test.Loaded);
            if (test.State == "broken") SetLoadedState(weapon, "Broken", 1);
            if (test.State == "dragon") LoadDragonsBreath(weapon);

            if (test.Wrecked) SetState(weapon, WreckedState());
            added.Add(Give(shooter, WeaponFocusParametrized, test.Focus));
            if (test.Improved) added.Add(shooter.Descriptor.AddFact(WildFeat("improved_snap_shot")));
            if (test.Greater) added.Add(shooter.Descriptor.AddFact(WildFeat("greater_snap_shot")));
            if (test.Rapid) added.Add(AddFeat(shooter, RapidReloadPistolChoice));
            if (test.Twirl)
            {
                added.Add(AddFeat(shooter, GunTwirlingFeat));
                added.Add(AddFeat(shooter, ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) != null ? FallbackQuickDraw : ProviderQuickDraw));
            }
            if (test.Lightning)
            {
                shooter.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                added.Add(shooter.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload"), "Feature")));
            }
            if (test.Reflexes) added.Add(shooter.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(CombatReflexesFeat)));
            PaperMode(shooter, test.Paper);
            if (test.Auto) AutoUseReload(shooter); else shooter.AutoUseAbility = null;
            if (test.Deadeye)
            {
                shooter.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                var arming = Use(shooter, Blueprint<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>("ability"), shooter, row);
                yield return Finished(arming);
                row["deadeyeArmed"] = LiveDeadeye(shooter, Blueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>("buff")).Length;
                Expect((int)row["deadeyeArmed"] > 0, test.Name + ": Deadeye was not armed");
            }
            shooter.View.HandsEquipment.UpdateAll();
            shooter.View.HandsEquipment.ForceSwitch(true);
            yield return SnapWait(test, 1.0);
            shooter.Commands.InterruptAll(true);
            shooter.CombatState.Cooldown.StandardAction = shooter.CombatState.Cooldown.MoveAction = 0f;
            shooter.CombatState.AttackOfOpportunityCount = test.Reflexes ? 3 : 1;
            shooter.CombatState.Cooldown.AttackOfOpportunity = 0f;
            foe.CombatState.AttackOfOpportunityCount = 5;
            if (test.Group == "infused") foreach (object wait in PrepareInfusion(test, shooter, weapon, ammunition, row)) yield return wait;
            if (test.Miss)
            {
                ModifiableValue.Modifier armour = foe.Stats.AC.AddModifier(300, (GameLogicComponent)null, ModifierDescriptor.UntypedStackable);
                repairReleases.Add(() => armour.Remove());
                missing = armour;
            }
            int flaresFound = Game.Instance.Player.Inventory.Count(FlareItem);
            if (test.Flares > 0)
            {
                Stock(FlareItem, test.Flares);
                // Each choice alone, while the foe is away: an empty firearm must have a free reload with either.
                var alone = new JObject { ["first"] = ReloadChoice(shooter, weapon) };
                FlareMode(shooter, true);
                alone["flare"] = ReloadChoice(shooter, weapon);
                FlareMode(shooter, false);
                PaperMode(shooter, test.Paper);
                alone["again"] = ReloadChoice(shooter, weapon);
                row["choices"] = alone;
                Expect((string)alone["first"]["chosen"] == (test.Paper ? "Paper" : "Loose") && (string)alone["flare"]["chosen"] == "Flare" && JToken.DeepEquals(alone["first"], alone["again"]) &&
                    (bool)alone["first"]["free"] == !test.Loaded && (bool)alone["flare"]["free"] == !test.Loaded, test.Name + ": the two choices do not each give an empty firearm a free reload: " + alone.ToString(Newtonsoft.Json.Formatting.None));
            }
            // The wall is there before the foe comes: a foe that walks behind one leaves a threatened square, which provokes.
            if (test.By == "wall") { SightWall.From = origin; SightWall.To = spot; SightWall.Look(shooter); }
            // A case may empty the pool or take the class's grit away; the next one starts with what this one found.
            var pool = Blueprint<BlueprintAbilityResource>("grit");
            int gritFound = shooter.Descriptor.Resources.GetResourceAmount(pool);
            row["gritFound"] = gritFound;
            if (test.NoGrit)
            {
                // Class grit is a feature that is owned, whatever is left in the pool.
                shooter.Descriptor.Resources.Spend(pool, shooter.Descriptor.Resources.GetResourceAmount(pool));
                row["gritLeft"] = shooter.Descriptor.Resources.GetResourceAmount(pool);
                Judge((int)row["gritLeft"] == 0, test.Name + ": grit is left");
            }
            foe.Translocate(spot, null);
            var ledger = new ReactionLedger { Reactor = shooter, Foe = foe };
            IDisposable listening = EventBus.Subscribe(ledger);
            repairWatch.Clear();
            answers.Count = 0;
            if (firearm) { QueueNatural(test.Natural); if (test.Twice) QueueNatural(test.Natural); }
            // Threat alone, asked for a while, must change nothing.
            JObject counts = ammunition.Counts();
            JToken before = Rounds(weapon);
            int uses = test.Group == "infused" ? Uses(shooter) : 0;
            long discharges = test.Group == "infused" ? LiveDischarges() : 0;
            yield return SnapWait(test, 0.5);
            row["threatens"] = shooter.IsEngage(foe);
            Judge(!test.NoThreat || !(bool)row["threatens"], test.Name + ": it threatens");
            Expect(JToken.DeepEquals(counts, ammunition.Counts()) && JToken.DeepEquals(before, Rounds(weapon)) && repairWatch.Attacks.Count == 0,
                test.Name + ": asking about threat changed something");
            if (!test.TurnBased)
            {
                shooter.CombatState.Cooldown.Initiative = foe.CombatState.Cooldown.Initiative = 0f;
                yield return Until(test.Name + " initiative", () => shooter.CombatState.CanActInCombat, 10);
            }
            if (test.TurnBased)
            {
                // A fresh turn of the foe, so that its shot is an order given in its own turn.
                CombatController controller = Game.Instance.TurnBasedCombatController;
                TurnController current = controller.CurrentTurn;
                foreach (object wait in WaitWitnessTurn(foe, controller, row, "turnOfFoe", current != null && current.Unit == foe ? current : null)) yield return wait;
                row["foeTurn"] = WitnessTurnReady(foe, controller);
                shooter.CombatState.AttackOfOpportunityCount = 1;
                shooter.CombatState.Cooldown.AttackOfOpportunity = 0f;
                repairWatch.Clear();
                answers.Count = 0;
            }
            row["canAct"] = shooter.CombatState.CanActInCombat;
            row["remembered"] = foe.Memory.Contains(shooter);
            row["couldReact"] = shooter.CombatState.AttackOfOpportunity(foe, true);
            int budget = shooter.CombatState.AttackOfOpportunityCount;
            float standard = shooter.CombatState.Cooldown.StandardAction, move = shooter.CombatState.Cooldown.MoveAction, swift = shooter.CombatState.Cooldown.SwiftAction;
            Vector3 stood = shooter.Position, foeStood = foe.Position;
            row["trigger"] = test.By;
            row["budget"] = budget;
            row["engagedBefore"] = shooter.CombatState.IsEngage(foe);
            int spent = 0;
            ItemEntityWeapon replacement = null;
            for (int provocation = 0; provocation < (test.Twice ? 2 : 1); provocation++)
            {
                if (test.By == "direct" || test.By == "forced-moved" || test.By == "wall")
                {
                    if (test.Stage == "before") Meddle(test, shooter, foe, out replacement);
                    if (test.By == "forced-moved")
                    {
                        // The game checks its threat when the attack is asked for; the foe is gone when it is made.
                        Game.Instance.CombatEngagementController.ForceAttackOfOpportunity(shooter, foe);
                        foe.Translocate(from + along * 12f, null);
                    }
                    else if (test.Stage == "loaded")
                    {
                        ItemEntityWeapon other = null;
                        bool changed = false;
                        AfterReactionReload.Then = () => { Meddle(test, shooter, foe, out other); changed = true; };
                        row["accepted"] = shooter.CombatState.AttackOfOpportunity(foe, false);
                        yield return Until(test.Name + " loaded", () => changed || !shooter.Commands.Raw.Any(value => value is UnitAttackOfOpportunity && !value.IsFinished), 15);
                        AfterReactionReload.Then = null;
                        replacement = other;
                        row["reachedStage"] = changed;
                        Judge(changed, test.Name + ": nothing was reloaded");
                    }
                    else row["accepted"] = shooter.CombatState.AttackOfOpportunity(foe, false);
                    UnitAttackOfOpportunity order = shooter.Commands.Raw.OfType<UnitAttackOfOpportunity>().LastOrDefault(value => !value.IsFinished);
                    row["ordered"] = order != null;
                    if (order != null && test.Meddle != null && test.Stage != "loaded")
                    {
                        MethodInfo waiting = Product("KingmakerGunslinger.Compatibility.CotwFirearmSnapShot").GetMethod("Waiting", Any);
                        Func<bool> reached = () => test.Stage == "ordered" || test.Stage == "answer" && (bool)waiting.Invoke(null, new object[] { shooter });
                        if (!reached()) yield return Until(test.Name + " " + test.Stage, () => reached() || order.IsFinished, 15);
                        row["reachedStage"] = !order.IsFinished && !order.IsActed && reached();
                        Judge((bool)row["reachedStage"], test.Name + ": the change came too late");
                        Meddle(test, shooter, foe, out replacement);
                        if (test.Stage == "ordered" && test.Meddle == "stun")
                        {
                            yield return SnapWait(test, 2.0);
                            row["shotsWhileStunned"] = repairWatch.Attacks.Count;
                            Judge(repairWatch.Attacks.Count == 0, test.Name + ": it fired while stunned");
                            shooter.Descriptor.State.RemoveCondition(UnitCondition.CantAct);
                        }
                    }
                }
                else if (test.By == "shot")
                {
                    var attack = new UnitAttack(shooter) { IsSingleAttack = true };
                    attack.IgnoreCooldown(null);
                    foe.Commands.Run(attack);
                    UnitAttack first = attack;
                    var held = new JArray();
                    row["foeOrder"] = held;
                    string last = null;
                    yield return Until(test.Name + " foe's shot", () =>
                    {
                        string now = "started=" + first.IsStarted + " close=" + first.IsUnitEnoughClose + " handsBusy=" + foe.AreHandsBusyWithAnimation +
                            " handsPending=" + Game.Instance.HandsEquipmentController.IsUpdateScheduledFor(foe) + " canAct=" + foe.Descriptor.State.CanAct +
                            " canStart=" + first.CanStart + " stop=" + first.ShouldBeInterrupted + " turn=" + TurnLabel(foe, null, Game.Instance.TurnBasedCombatController);
                        if (now != last && held.Count < 12) { held.Add(now); last = now; }
                        return first.IsActed || first.IsFinished;
                    }, 15);
                    // An idle foe's turn can end before its order starts. Nothing has happened then; it is given again next turn.
                    for (int again = 0; test.TurnBased && again < 4 && !attack.IsStarted && attack.IsFinished && answers.Count == 0 &&
                        repairWatch.Attacks.Count == 0; again++)
                    {
                        CombatController controller = Game.Instance.TurnBasedCombatController;
                        TurnController ended = controller.CurrentTurn;
                        foreach (object wait in WaitWitnessTurn(foe, controller, row, "turnOfFoeAgain" + again,
                            ended != null && ended.Unit == foe && !WitnessTurnReady(foe, controller) ? ended : null)) yield return wait;
                        attack = new UnitAttack(shooter) { IsSingleAttack = true };
                        attack.IgnoreCooldown(null);
                        foe.Commands.Run(attack);
                        UnitAttack order = attack;
                        yield return Until(test.Name + " foe's next shot", () => order.IsActed || order.IsFinished, 15);
                    }
                    if (test.TurnBased) budget = Math.Max(budget, 1);
                    row["foeStarted"] = attack.IsStarted;
                    row["foeShot"] = attack.Result.ToString();
                }
                else if (test.By == "sight-lost")
                {
                    // Both stand still; only the view between them is closed. The game then ends the engagement by itself.
                    SightWall.From = origin;
                    SightWall.To = spot;
                    SightWall.Look(shooter);
                    yield return Until(test.Name + " engagement", () => !shooter.CombatState.IsEngage(foe), 10);
                    row["threatensBehindIt"] = shooter.IsEngage(foe);
                    Judge(!(bool)row["threatensBehindIt"] && (bool)row["engagedBefore"], test.Name + ": the view was not open before and closed after");
                }
                else if (test.By == "leave") foe.Commands.Run(new UnitMoveTo(from + along * 7f, 0.3f));
                else Game.Instance.CombatEngagementController.ProvokeAttackOfOpportunity(foe);
                double started = Now();
                yield return SnapWait(test, 0.4);
                float real = Time.realtimeSinceStartup;
                yield return Until(test.Name, () => !shooter.Commands.Raw.Any(value => value is UnitAttackOfOpportunity && !value.IsFinished) ||
                    Now() > started + 12 || Time.realtimeSinceStartup > real + 20f, 40);
                yield return SnapWait(test, 0.8);
            }
            spent = budget - shooter.CombatState.AttackOfOpportunityCount;
            CancelNatural();
            EventBus.Unsubscribe(ledger);
            row["engagedAfter"] = shooter.CombatState.IsEngage(foe);
            row["foeMoved"] = Math.Round((foe.Position - foeStood).magnitude, 3);
            if (test.By == "sight-lost") Judge((double)row["foeMoved"] == 0d, test.Name + ": the foe moved");
            if (test.By == "leave") Judge((double)row["foeMoved"] > 1d && !(bool)row["engagedAfter"], test.Name + ": the foe did not leave");
            if (missing != null) missing.Remove();
            JObject after = ammunition.Counts();
            row["shots"] = ledger.Rows;
            row["rolls"] = repairWatch.Rolls.DeepClone();
            row["attacks"] = repairWatch.Attacks.DeepClone();
            row["damage"] = repairWatch.Damage.DeepClone();
            row["spent"] = spent;
            row["answers"] = answers.Count;
            row["cartridges"] = new JObject { ["before"] = counts, ["after"] = after };
            row["rounds"] = new JObject { ["before"] = before, ["after"] = Rounds(weapon) };
            row["standardAction"] = shooter.CombatState.Cooldown.StandardAction - standard;
            row["moveAction"] = shooter.CombatState.Cooldown.MoveAction - move;
            row["swiftAction"] = shooter.CombatState.Cooldown.SwiftAction - swift;
            row["moved"] = Math.Round((shooter.Position - stood).magnitude, 2);
            row["unfinished"] = shooter.Commands.Raw.Count(value => value != null && !value.IsFinished);
            int reloads = (int)counts["paperCartridges"] - (int)after["paperCartridges"];
            if (test.Flares > 0)
            {
                row["flares"] = new JObject { ["before"] = test.Flares, ["after"] = Game.Instance.Player.Inventory.Count(FlareItem) };
                row["chosenAfter"] = ReloadChoice(shooter, weapon)["chosen"];
                var used = (BlueprintBuff)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload"), "UsedMarker");
                row["lightningUsed"] = shooter.Descriptor.HasFact(used);
                Judge((int)row["flares"]["after"] == test.Flares && !(bool)row["lightningUsed"] && (string)row["chosenAfter"] == (test.Meddle == "flare" ? "Flare" : "Paper"),
                    test.Name + ": flares or the free Lightning Reload were used, or the choice was not kept");
                Judge((float)(shooter.CombatState.Cooldown.StandardAction - standard) <= 0f && (float)(shooter.CombatState.Cooldown.MoveAction - move) <= 0f && (float)(shooter.CombatState.Cooldown.SwiftAction - swift) <= 0f,
                    test.Name + ": an action was spent");
                FlareMode(shooter, false);
                Stock(FlareItem, flaresFound);
            }
            row["reloads"] = reloads;
            Judge(repairWatch.Attacks.Count == test.Shots && reloads == test.Reloads && (int)counts["blackPowder"] - (int)after["blackPowder"] == test.Loose && (int)counts["leadBalls"] - (int)after["leadBalls"] == test.Loose &&
                spent == test.Spent && answers.Count == test.Answers, test.Name + ": shots " + repairWatch.Attacks.Count + "/" + test.Shots + ", reloads " +
                reloads + "/" + test.Reloads + ", opportunities " + spent + "/" + test.Spent + ", answers " + answers.Count + "/" + test.Answers);
            // Handling a weapon in the middle of a case costs its own action; that is the case's doing, not the reaction's.
            Judge((int)row["unfinished"] == 0 && (double)row["moved"] < 0.1 && (test.Meddle != null || (float)row["standardAction"] <= 0f && (float)row["moveAction"] <= 0f && (float)row["swiftAction"] <= 0f),
                test.Name + ": an order, movement or action was left behind");
            // Every shot is a completed attack roll with the exact item held at the provocation, at the exact foe that provoked.
            ItemEntityWeapon exact = test.Sword ? shooter.Body.SecondaryHand.MaybeWeapon : weapon;
            Judge(ledger.Shots.Count == test.Shots && ledger.Shots.All(value => ReferenceEquals(value.Weapon, exact) && ReferenceEquals(value.Target, foe) && value.AttackRoll != null) &&
                repairWatch.Rolls.Count == test.Shots, test.Name + ": the completed rolls are not exactly the reaction shots: " + ledger.Rows.ToString(Newtonsoft.Json.Formatting.None));
            if (test.Miss || test.Natural == 1) Judge(ledger.Shots.All(value => !value.AttackRoll.IsHit) && repairWatch.Damage.Count == 0, test.Name + ": the shot did not miss");
            if (firearm)
            {
                JObject state = FullState(weapon);
                row["state"] = state;
                // Rounds are conserved: what was loaded, plus what went in, less what was fired.
                int left = (int)before["loadedRounds"] + test.Reloads + test.Loose - (test.Sword ? 0 : test.Shots);
                Judge((int)state["loadedRounds"] == left && (test.After == null || (string)state["condition"] == test.After), test.Name + ": the firearm was left " + state.ToString(Newtonsoft.Json.Formatting.None));
            }
            if (replacement != null) Judge(RoundsIn(replacement) == 1, test.Name + ": the other pistol was fired");
            if (test.Off != null) Judge(RoundsIn(shooter.Body.SecondaryHand.MaybeWeapon) == 1, test.Name + ": the other hand's pistol was used");
            if (test.Group == "infused") JudgeInfusion(test, shooter, weapon, uses, discharges, row);
            SightWall.From = SightWall.To = null;
            if (test.By == "wall" || test.By == "sight-lost")
            {
                // The control: the same two at the same places, without the wall.
                SightWall.Look(shooter);
                yield return SnapWait(test, 0.5);
                row["threatensWithoutWall"] = shooter.IsEngage(foe);
                Judge((bool)row["threatensWithoutWall"], test.Name + ": it does not threaten without the wall either");
            }
            Unmeddle(test, shooter, foe);
            int gritMissing = gritFound - shooter.Descriptor.Resources.GetResourceAmount(pool);
            if (gritMissing > 0) shooter.Descriptor.Resources.Restore(pool, gritMissing);
            Expect(shooter.Descriptor.Resources.GetResourceAmount(pool) == gritFound, test.Name + ": the shooter's grit was not put back");
            string expected = test.Sword ? NativeShortswordName() : weapon.Blueprint.name;
            Judge(repairWatch.Attacks.All(value => (string)value["weapon"] == expected && (string)value["target"] == foe.UniqueId), test.Name + ": another weapon or target was used");
            if (test.Deadeye) foreach (var live in LiveDeadeye(shooter, Blueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>("buff"))) live.Remove();
            PaperMode(shooter, false);
            foreach (Fact fact in added) if (fact != null) shooter.Descriptor.RemoveFact(fact);
        }

        /// <summary>Game time stands still during a turn without an order, so turn-based cases wait in real time.</summary>
        private object SnapWait(SnapCase test, double seconds) => test.TurnBased ? ReachRealSeconds((float)seconds) : GameSeconds(seconds);

        /// <summary>The fixture's save has not seen the turn-based tutorial; its window would pause the game and cover it.</summary>
        private static void CloseTurnTutorial()
        {
            Kingmaker.Blueprints.Root.BlueprintRoot.Instance.UITutorials.TBMStarted.Lock?.Unlock();
            foreach (var hint in UnityEngine.Object.FindObjectsOfType<Kingmaker.UI.Tooltip.TutorialWindow>()) if (hint.isActiveAndEnabled) hint.CloseWindow();
        }

        private static string NativeShortswordName() => ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem).name;

        private static object WreckedState()
        {
            object empty = EmptyNormal();
            Type state = empty.GetType();
            Type condition = state.GetProperty("Condition", Any).PropertyType;
            return Activator.CreateInstance(state, Any, null, new[] { Member(empty, "SchemaVersion"), 0, null, Enum.Parse(condition, "Wrecked") }, null);
        }

        /// <summary>Two opposing Snap Shot users: every answer comes from its own budget, and nothing is left running.</summary>
        private IEnumerable<object> OpposedSnapShots(UnitEntityData shooter, UnitEntityData foe, Vector3 from, Vector3 along, AmmunitionScope ammunition, JObject rows)
        {
            var row = new JObject();
            rows["opposed"] = row;
            shooter.Commands.InterruptAll(true);
            foe.Commands.InterruptAll(true);
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            Level(foe, gunslinger, null, 1);
            ammunition.Exactly(20, 20, 20);
            foreach (UnitEntityData unit in new[] { shooter, foe })
            {
                ItemEntityWeapon weapon = Equip(unit, Firearm("Pistol"));
                SetRounds(weapon, ReferenceEquals(unit, foe));
                if (unit != shooter) { unit.Descriptor.AddFact(WildFeat("snap_shot")); unit.Stats.AdditionalAttackBonus.BaseValue = 40; }
                Give(unit, WeaponFocusParametrized, "Pistol");
                AddFeat(unit, RapidReloadPistolChoice);
                unit.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(CombatReflexesFeat));
                PaperMode(unit, true);
                AutoUseReload(unit);
                unit.View.HandsEquipment.UpdateAll();
                unit.View.HandsEquipment.ForceSwitch(true);
            }
            foe.Translocate(from + along * 1.3f, null);
            Fight(shooter, foe);
            shooter.Memory.Add(foe).Visible = true;
            foe.Memory.Add(shooter).Visible = true;
            yield return GameSeconds(1.2);
            var ledger = new ReactionLedger { Reactor = shooter, Foe = foe, Both = true };
            repairReleases.Add(EventBus.Subscribe(ledger).Dispose);
            ItemEntityWeapon mine = shooter.Body.PrimaryHand.MaybeWeapon, theirs = foe.Body.PrimaryHand.MaybeWeapon;
            Func<bool> quiet = () => new[] { shooter, foe }.All(unit => !unit.Commands.Raw.Any(value => value is UnitAttackOfOpportunity && !value.IsFinished));
            // name, who provokes, paper cartridges, completed shots in order, cartridges spent
            var stages = new[]
            {
                new { Name = "reload-answered", Provokes = foe, Loaded = true, Paper = 20, Expected = "foe,shooter", Spent = 1 },
                new { Name = "empty-foe-party-cartridges", Provokes = shooter, Loaded = false, Paper = 20, Expected = "", Spent = 0 },
                new { Name = "empty-foe-no-cartridges", Provokes = shooter, Loaded = false, Paper = 0, Expected = "", Spent = 0 },
                new { Name = "loaded-foe", Provokes = shooter, Loaded = true, Paper = 20, Expected = "foe", Spent = 0 }
            };
            foreach (var stage in stages)
            {
                var part = new JObject();
                row[stage.Name] = part;
                SetRounds(mine, false);
                SetRounds(theirs, stage.Loaded);
                ammunition.Exactly(20, 20, stage.Paper);
                foreach (UnitEntityData unit in new[] { shooter, foe })
                {
                    // The game refills the count to the character's own number whenever no cooldown runs.
                    unit.CombatState.AttackOfOpportunityCount = unit.CombatState.AttackOfOpportunityPerRound;
                    unit.CombatState.Cooldown.AttackOfOpportunity = 0f;
                    unit.CombatState.Cooldown.StandardAction = unit.CombatState.Cooldown.MoveAction = 0f;
                }
                yield return GameSeconds(0.6);
                int mineBefore = shooter.CombatState.AttackOfOpportunityCount, theirsBefore = foe.CombatState.AttackOfOpportunityCount;
                part["before"] = new JArray(mineBefore, theirsBefore);
                ledger.Rows = new JArray();
                ledger.Shots.Clear();
                QueueNatural(15);
                QueueNatural(15);
                part["threat"] = new JArray(shooter.IsEngage(foe), foe.IsEngage(shooter));
                Game.Instance.CombatEngagementController.ProvokeAttackOfOpportunity(stage.Provokes);
                double started = Now();
                yield return GameSeconds(1.0);
                yield return Until("opposed reactions", () => quiet() || Now() > started + 35, 60);
                yield return GameSeconds(2.0);
                CancelNatural();
                JObject after = ammunition.Counts();
                part["seconds"] = Math.Round(Now() - started, 1);
                part["shots"] = ledger.Rows;
                part["left"] = new JArray(shooter.CombatState.AttackOfOpportunityCount, foe.CombatState.AttackOfOpportunityCount);
                part["quiet"] = quiet();
                part["cartridges"] = after;
                part["rounds"] = new JArray(RoundsIn(mine), RoundsIn(theirs));
                string[] expected = stage.Expected.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                string[] made = ledger.Shots.Select(value => ReferenceEquals(value.Initiator, foe) ? "foe" : "shooter").ToArray();
                bool each = ledger.Shots.All(value => value.AttackRoll != null && ReferenceEquals(value.Weapon, ReferenceEquals(value.Initiator, foe) ? theirs : mine) &&
                    ReferenceEquals(value.Target, ReferenceEquals(value.Initiator, foe) ? shooter : foe));
                // One provocation gives exactly these shots, each from its own user's budget and chamber: one more or one less fails.
                Judge(quiet() && each && made.SequenceEqual(expected) &&
                    shooter.CombatState.AttackOfOpportunityCount == mineBefore - expected.Count(value => value == "shooter") &&
                    foe.CombatState.AttackOfOpportunityCount == theirsBefore - expected.Count(value => value == "foe") &&
                    (int)after["paperCartridges"] == stage.Paper - stage.Spent && (int)after["blackPowder"] == 20 && (int)after["leadBalls"] == 20 &&
                    RoundsIn(mine) == 0 && RoundsIn(theirs) == (stage.Loaded && !expected.Contains("foe") ? 1 : 0) &&
                    new[] { shooter, foe }.All(unit => unit.CombatState.Cooldown.StandardAction <= 0f && unit.CombatState.Cooldown.MoveAction <= 0f),
                    "two Snap Shot users, " + stage.Name + ": " + part.ToString(Newtonsoft.Json.Formatting.None));
            }
            ReleaseWitness(shooter, foe);
        }
    }
}
