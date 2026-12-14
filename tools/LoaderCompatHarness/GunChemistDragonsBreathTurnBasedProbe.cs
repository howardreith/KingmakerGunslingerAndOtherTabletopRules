using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist review F7, real turn-based combat. A level-8 Gun Chemist with an infused Dragon's Breath load. During
    /// its turn the wielder's one live discharge this round is already used (fixture: the product's own round marker), and
    /// a real Dragon's Breath order is cancelled before it acts: the turn keeps its standard action, the Blunderbuss keeps
    /// its load and infusion, no cone resolves and the execution backstop is not reached. In a later turn the marker has
    /// expired and the same real order fires: the cone resolves once, the standard action is spent, the load is expended,
    /// and the creatures' actual damage taken equals the resolution's applied amounts.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> GunChemistDragonsBreathTurnBased()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            game.IsPaused = true;
            var silenced = SilenceOthers();
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 14;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.IsBrainActive = false;
            object cartridges = Cartridges();
            var dragonItem = (BlueprintItem)Member(cartridges, "DragonsBreath");
            var coneBlueprint = (BlueprintAbility)Member(cartridges, "DragonsBreathCone");
            Game.Instance.Player.Inventory.Add(dragonItem, 4);
            ActivatableAbility useDragon = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
            var blunderbuss = new ItemEntityWeapon(Firearm("Blunderbuss"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(blunderbuss);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            useDragon.IsOn = true;
            Toggle(chemist).IsOn = true;
            Record["infusedReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            Record["loadBefore"] = ItemProof(blunderbuss);
            Expect((string)Record["loadBefore"]["layerStatus"] == "Present", "the Dragon's Breath load was not infused");
            UnitEntityData coneA = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 2.5f);
            UnitEntityData coneB = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 3.5f + new Vector3(0.6f, 0f, 0f));
            Vector3 aim = chemist.Position + chemist.OrientationDirection * 4f;
            Ability coneFact = chemist.Descriptor.Abilities.GetAbility(coneBlueprint);
            Expect(coneFact != null, "the Gun Chemist lacks the Dragon's Breath action");
            if (coneFact == null) yield break;
            var turns = new JObject();
            Record["turns"] = turns;
            try
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                chemist.JoinCombat();
                coneA.JoinCombat();
                coneB.JoinCombat();
                UnitEntityData mainCharacter = game.Player.MainCharacter.Value;
                mainCharacter.JoinCombat();
                foreach (UnitEntityData foe in new[] { coneA, coneB })
                {
                    if (!foe.Memory.Contains(mainCharacter)) foe.Memory.Add(mainCharacter);
                    if (!foe.Memory.Contains(chemist)) foe.Memory.Add(chemist);
                    if (!chemist.Memory.Contains(foe)) chemist.Memory.Add(foe);
                }
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();

                // Index 0: the refused order. Then up to three genuine firing turns: a legitimate random misfire (either
                // d6 showing 1, 11/36) is recorded and followed by a fresh infused load next turn; one successful cone is
                // required (review F12).
                const int maximumFiringAttempts = 3;
                bool succeeded = false;
                for (int index = 0; index <= maximumFiringAttempts && !succeeded; index++)
                {
                    var row = new JObject();
                    turns[index == 0 ? "refused" : "fire" + index] = row;
                    Func<bool> ready = () => controller.CurrentTurn?.Unit == chemist && !controller.WaitingForUI.Value &&
                        (controller.CurrentTurn.Status == TurnController.TurnStatus.Preparing ||
                         controller.CurrentTurn.Status == TurnController.TurnStatus.Acting);
                    yield return Until("the Gun Chemist's turn", () =>
                    {
                        TurnController current = controller.CurrentTurn;
                        if (current != null && current.Unit != chemist &&
                            (current.Status == TurnController.TurnStatus.Acting || current.Status == TurnController.TurnStatus.Preparing))
                            current.ForceToEnd(true);
                        return ready();
                    }, 40);
                    if (!ready()) { findings.Add("turn-based: the Gun Chemist never got a usable turn"); yield break; }
                    TurnController turn = controller.CurrentTurn;
                    row["turnBased"] = CombatController.IsInTurnBasedCombat();
                    row["round"] = controller.RoundNumber;
                    if (index == 0)
                        // Fixture: this round's one live infused discharge is already used (the product's own marker).
                        Product(GunChemistRuntimeType).GetMethod("UseAllowance", Any).Invoke(null, new object[] { chemist });
                    else
                    {
                        // A fresh infused load in this turn (product reload transaction, no action).
                        SetState(blunderbuss, EmptyNormal());
                        Toggle(chemist).IsOn = true;
                        row["freshLoad"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    }
                    row["allowanceUsed"] = (bool)Product(GunChemistRuntimeType).GetMethod("UsedAllowance", Any)
                        .Invoke(null, new object[] { chemist });
                    row["before"] = States(turn);
                    row["itemBefore"] = ItemProof(blunderbuss);
                    var data = new AbilityData(coneFact);
                    row["availableForCast"] = data.IsAvailableForCast;
                    row["providersAllow"] = coneBlueprint.ComponentsArray
                        .OfType<Kingmaker.UnitLogic.Abilities.Components.Base.IAbilityAvailabilityProvider>()
                        .All(provider => provider.IsAvailableFor(data));
                    long cones = Counter(ResolutionRuntimeType, "DragonsBreathCones");
                    long withheld = Counter(GunChemistRuntimeType, "WithheldShots");
                    int[] taken = { coneA.Descriptor.Damage, coneB.Descriptor.Damage };
                    var command = new UnitUseAbility(data, new TargetWrapper(aim));
                    chemist.Commands.Run(command);
                    float r0 = Time.realtimeSinceStartup;
                    yield return Until("the Dragon's Breath order", () => command.IsFinished || Time.realtimeSinceStartup > r0 + 10f, 60);
                    for (int frame = 0; frame < 10; frame++) yield return null;
                    row["commandResult"] = command.Result.ToString();
                    row["isActed"] = command.IsActed;
                    row["after"] = States(turn);
                    row["itemAfter"] = ItemProof(blunderbuss);
                    row["conesDelta"] = Counter(ResolutionRuntimeType, "DragonsBreathCones") - cones;
                    row["withheldDelta"] = Counter(GunChemistRuntimeType, "WithheldShots") - withheld;
                    row["damageTaken"] = new JArray(coneA.Descriptor.Damage - taken[0], coneB.Descriptor.Damage - taken[1]);
                    row["resolution"] = (string)ProductStatic(ResolutionRuntimeType, "LastResolution");
                    if (index == 0)
                    {
                        Expect((bool)row["allowanceUsed"] && !(bool)row["providersAllow"],
                            "Dragon's Breath was offered while the round's live discharge was used");
                        Expect(!(bool)row["isActed"] && (bool)row["after"]["hasStandard"] && (bool)row["before"]["hasStandard"],
                            "the refused Dragon's Breath order spent the turn's standard action");
                        Expect((long)row["conesDelta"] == 0 && (long)row["withheldDelta"] == 0,
                            "the refused order reached the cone or the execution backstop");
                        Expect((string)row["itemAfter"]["layerStatus"] == "Present" &&
                            (int)row["itemAfter"]["loadedRounds"] == 1,
                            "the refused order changed the load or the infusion");
                        if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
                    }
                    else if (((string)row["resolution"] ?? string.Empty).Contains("misfire") && (long)row["conesDelta"] == 0)
                    {
                        // A legitimate misfire: recorded, then the Blunderbuss is restored and freshly loaded for the next turn.
                        row["misfire"] = true;
                        Expect((bool)row["isActed"] && (int)row["itemAfter"]["loadedRounds"] == 0,
                            "the misfiring Dragon's Breath order did not act and expend its load");
                        if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
                    }
                    else
                    {
                        succeeded = true;
                        Record["successfulAttempt"] = index;
                        string resolution = (string)row["resolution"] ?? string.Empty;
                        int applied = AppliedSum(resolution);
                        row["appliedFromResolution"] = applied;
                        Expect(!(bool)row["allowanceUsed"], "the round marker did not expire by the next turn");
                        Expect((long)row["conesDelta"] == 1 && (bool)row["isActed"] && !(bool)row["after"]["hasStandard"],
                            "the real Dragon's Breath order did not resolve once for the standard action");
                        Expect((int)row["itemAfter"]["loadedRounds"] == 0 && (string)row["itemAfter"]["layerStatus"] == "Absent",
                            "the fired Dragon's Breath kept its load or infusion");
                        Expect(resolution.Contains("infused=True") && System.Text.RegularExpressions.Regex.Matches(
                                resolution, ":cartridge=").Count >= 2,
                            "the successful cone did not carry its infusion to both creatures");
                        Expect(((int)row["damageTaken"][0] + (int)row["damageTaken"][1]) == applied && applied > 0,
                            "the creatures' damage taken differs from the resolution's applied amounts");
                    }
                }
            }
            finally
            {
                Record["successfulCone"] = Record["successfulAttempt"] != null;
                chemist.CombatState.LeaveCombat();
                coneA.CombatState.LeaveCombat();
                coneB.CombatState.LeaveCombat();
                game.Player.MainCharacter.Value.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                Restore(silenced);
                Record["turnBasedRestored"] = !CombatController.IsInTurnBasedCombat() &&
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue == wasEnabled;
            }
            Expect(Record["successfulAttempt"] != null,
                "no successful Dragon's Breath cone in " + 3 + " genuine turns (each misfire is recorded)");
        }

        /// <summary>The sum of applied cartridge and ordnance damage in a Dragon's Breath resolution line.</summary>
        private static int AppliedSum(string resolution)
        {
            int sum = 0;
            foreach (System.Text.RegularExpressions.Match match in
                System.Text.RegularExpressions.Regex.Matches(resolution, @"(?:cartridge|ordnance)=\d+/(\d+)"))
                sum += int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            return sum;
        }
    }
}
