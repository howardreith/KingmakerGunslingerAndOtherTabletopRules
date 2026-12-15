using System;
using Harmony12;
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
        // The discharge counter includes misfires. Read the observed outcome
        // independently of the renderer, rejecting unknown classifications.
        internal static bool ValidFanReadback(JObject row)
        {
            string outcome = (string)row["classification"];
            bool success = outcome == "success";
            bool misfire = outcome == "misfire";
            return (success || misfire || outcome == "refused") &&
                (long)row["conesDelta"] == (outcome == "refused" ? 0 : 1) &&
                (long)row["misfiresDelta"] == (misfire ? 1 : 0) &&
                (int)row["fanCount"] == (success ? 1 : 0) && (int)row["fxFailure"] == 0;
        }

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
            // Fixture: a full ordnance pool (the pool fills once when gained and level-ups do not refill it); the scenario
            // needs four infusions (the refused-case load and three fresh firing loads).
            object gunChemistSet = ProductStatic(GunChemistRuntimeType, "Blueprints");
            chemist.Descriptor.Resources.Restore((BlueprintScriptableObject)Member(gunChemistSet, "Resource"));
            Record["usesAfterRefill"] = Uses(chemist);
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

                // Index 0: the refused order. Then three genuine firing turns with seeded native dice (review F12): two
                // controlled misfires (faces 1+4, then 3+1) and a success on the third (6+4). A harness-only prefix seeds the
                // native generator as Dragon's Breath execution begins; the product's counters and rules are unchanged.
                int[][] plannedFaces = { null, new[] { 1, 4 }, new[] { 3, 1 }, new[] { 6, 4 } };
                dragonsBreathSeedHarmony.Patch(Product(ResolutionRuntimeType).GetMethod("Execute", Any),
                    new HarmonyMethod(typeof(GunChemistDragonsBreathSeed).GetMethod("Prefix", Any)), null);
                for (int index = 0; index < plannedFaces.Length; index++)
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
                        // Fixture: the Blunderbuss restored to Normal and empty (a misfire leaves it Broken), then a fresh
                        // infused load through the product reload transaction (no action). The load must carry an infusion.
                        SetState(blunderbuss, EmptyNormal());
                        Toggle(chemist).IsOn = true;
                        row["usesBeforeLoad"] = Uses(chemist);
                        row["freshLoad"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                        row["freshLoadLayer"] = (string)ItemProof(blunderbuss)["layerStatus"];
                        if ((string)row["freshLoadLayer"] != "Present")
                        {
                            findings.Add("fire" + index + ": the fresh reload attached no infusion (uses before " +
                                row["usesBeforeLoad"] + ")");
                            yield break;
                        }
                        row["plannedFaces"] = new JArray(plannedFaces[index]);
                        GunChemistDragonsBreathSeed.Pending = SeedD6Pair(plannedFaces[index][0], plannedFaces[index][1]);
                    }
                    var timed = ItemProof(blunderbuss);
                    row["timedLayer"] = timed;
                    Expect((bool)row["turnBased"] && (string)timed["layerStatus"] == "Present" &&
                        (decimal)timed["expires"] - (decimal)timed["applied"] >= 12m &&
                        ((JArray)timed["nativeDeadlines"]).Values<long>().Contains((long)timed["deadlineTicks"]),
                        "turn-based paid deadline does not match the native enchantment");
                    row["allowanceUsed"] = (bool)Product(GunChemistRuntimeType).GetMethod("UsedAllowance", Any)
                        .Invoke(null, new object[] { chemist });
                    row["before"] = States(turn);
                    row["itemBefore"] = ItemProof(blunderbuss);
                    var data = new AbilityData(coneFact);
                    row["availableForCast"] = data.IsAvailableForCast;
                    row["providersAllow"] = coneBlueprint.ComponentsArray
                        .OfType<Kingmaker.UnitLogic.Abilities.Components.Base.IAbilityAvailabilityProvider>()
                        .All(provider => provider.IsAvailableFor(data));
                    int fans = Convert.ToInt32(ProductStatic(CueType, "Fans"));
                    int failed = Convert.ToInt32(ProductStatic(CueType, "Failed"));
                    var photos = new JArray();
                    row["motion"] = photos;
                    long cones = Counter(ResolutionRuntimeType, "DragonsBreathCones");
                    long misfires = Counter(ResolutionRuntimeType, "DragonsBreathMisfires");
                    long withheld = Counter(GunChemistRuntimeType, "WithheldShots");
                    long seeded = GunChemistDragonsBreathSeed.Applied;
                    int[] taken = { coneA.Descriptor.Damage, coneB.Descriptor.Damage };
                    var command = new UnitUseAbility(data, new TargetWrapper(aim));
                    chemist.Commands.Run(command);
                    float r0 = Time.realtimeSinceStartup;
                    yield return Until("the Dragon's Breath order or release", () => command.IsFinished ||
                        Convert.ToInt32(ProductStatic(CueType, "Fans")) != fans || Time.realtimeSinceStartup > r0 + 10f, 60);
                    if (Convert.ToInt32(ProductStatic(CueType, "Fans")) != fans)
                    {
                        foreach (object w in CaptureGc(photos, "dragon-" + index + "-release")) yield return w;
                        foreach (object w in Frames(3)) yield return w;
                        foreach (object w in CaptureGc(photos, "dragon-" + index + "-fan")) yield return w;
                    }
                    yield return Until("the Dragon's Breath order", () => command.IsFinished || Time.realtimeSinceStartup > r0 + 10f, 60);
                    for (int frame = 0; frame < 10; frame++) yield return null;
                    GunChemistDragonsBreathSeed.Pending = null;
                    row["commandResult"] = command.Result.ToString();
                    row["isActed"] = command.IsActed;
                    row["after"] = States(turn);
                    row["itemAfter"] = ItemProof(blunderbuss);
                    // The runtime counts a committed discharge before it rolls; a misfire also increments the misfire count.
                    row["conesDelta"] = Counter(ResolutionRuntimeType, "DragonsBreathCones") - cones;
                    row["fanCount"] = Convert.ToInt32(ProductStatic(CueType, "Fans")) - fans;
                    row["fxFailure"] = Convert.ToInt32(ProductStatic(CueType, "Failed")) - failed;
                    row["misfiresDelta"] = Counter(ResolutionRuntimeType, "DragonsBreathMisfires") - misfires;
                    row["withheldDelta"] = Counter(GunChemistRuntimeType, "WithheldShots") - withheld;
                    row["seedApplied"] = GunChemistDragonsBreathSeed.Applied - seeded;
                    row["damageTaken"] = new JArray(coneA.Descriptor.Damage - taken[0], coneB.Descriptor.Damage - taken[1]);
                    string resolution = (string)ProductStatic(ResolutionRuntimeType, "LastResolution") ?? string.Empty;
                    row["resolution"] = resolution;
                    bool committed = (long)row["conesDelta"] == 1;
                    bool misfire = committed && (long)row["misfiresDelta"] == 1 && resolution.Contains(";misfire");
                    bool success = committed && (long)row["misfiresDelta"] == 0 && resolution.Contains("infused=True");
                    row["classification"] = index == 0 ? "refused" : misfire ? "misfire" : success ? "success" : "unclassified";
                    Expect(ValidFanReadback(row), "one fan required per successful discharge, none on misfire");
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
                        continue;
                    }
                    Expect((long)row["seedApplied"] == 1, "fire" + index + ": the planned dice were not applied");
                    Expect(!(bool)row["allowanceUsed"], "fire" + index + ": the round marker did not expire by this turn");
                    Expect((bool)row["isActed"] && !(bool)row["after"]["hasStandard"] && (long)row["withheldDelta"] == 0,
                        "fire" + index + ": the Dragon's Breath order did not act for the standard action");
                    Expect((int)row["itemAfter"]["loadedRounds"] == 0 && (string)row["itemAfter"]["layerStatus"] == "Absent",
                        "fire" + index + ": the discharge kept its load or infusion");
                    if (index < 3)
                    {
                        // A controlled misfire: committed and counted, no cone damage, the Blunderbuss Broken.
                        Expect(misfire, "fire" + index + ": the planned misfire was classified " + row["classification"]);
                        Expect((string)row["itemAfter"]["condition"] == "Broken" &&
                            (int)row["damageTaken"][0] + (int)row["damageTaken"][1] == 0,
                            "fire" + index + ": the misfire did not leave the Blunderbuss Broken without cone damage");
                        if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
                    }
                    else
                    {
                        int applied = AppliedSum(resolution);
                        row["appliedFromResolution"] = applied;
                        Record["successfulAttempt"] = index;
                        Expect(success, "fire3: the planned success was classified " + row["classification"]);
                        Expect(System.Text.RegularExpressions.Regex.Matches(resolution, ":cartridge=").Count >= 2 &&
                            resolution.Contains("faces=6,4"),
                            "fire3: the successful cone did not carry its infusion to both creatures with the planned faces");
                        Expect(((int)row["damageTaken"][0] + (int)row["damageTaken"][1]) == applied && applied > 0,
                            "fire3: the creatures' damage taken differs from the resolution's applied amounts");
                    }
                }
            }
            finally
            {
                GunChemistDragonsBreathSeed.Pending = null;
                dragonsBreathSeedHarmony.UnpatchAll(DragonsBreathSeedHarmonyId);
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
            Expect(Record["successfulAttempt"] != null, "no successful Dragon's Breath cone on the third genuine turn");
        }

        private const string DragonsBreathSeedHarmonyId = "KmgLoaderCompatHarness.gun-chemist-dragons-breath-seed";
        private readonly HarmonyInstance dragonsBreathSeedHarmony = HarmonyInstance.Create(DragonsBreathSeedHarmonyId);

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

    /// <summary>Harness-only: seeds the native generator as Dragon's Breath execution begins, once per planned attempt.</summary>
    internal static class GunChemistDragonsBreathSeed
    {
        internal static int? Pending;
        internal static long Applied;

        internal static void Prefix()
        {
            if (!Pending.HasValue) return;
            UnityEngine.Random.InitState(Pending.Value);
            Pending = null;
            Applied++;
        }
    }
}

