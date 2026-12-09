using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.Components;
using Newtonsoft.Json.Linq;
using UnityEngine;
using ConsoleSelection = Kingmaker.UI._ConsoleUI.Models.UnitSelectionManager;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Pistolero playtest repairs, third review: the firearm rule on the routes that do not pass through native attack
    /// construction or the desktop click.
    /// <list type="bullet">
    /// <item>Controller input: the native InGameInputLayer.OnInteract with its selected actor and chosen target (the
    /// controller builds "new UnitAttack" itself). The route is only reachable out of combat, with the controller's
    /// cursor mode off, so every case starts there; a case whose actor or target was already in combat did not use the
    /// route and is a finding.</item>
    /// <item>A raw "new UnitAttack" run directly (any other way such a command is built).</item>
    /// <item>The party member's own brain with a pistol that is already loaded.</item>
    /// </list>
    /// A character without the grit class feature: one or two pistols are refused before action cost, cooldown,
    /// animation, roll or ammunition; a longsword beside a pistol attacks with the longsword; two pistols with a bite
    /// bite. A legal Gunslinger's controller attack still fires. Each case states what it must show and is a finding
    /// (the session fails) otherwise.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>The native console selection, cursor mode bit and input layer, owned for one case (no device input).</summary>
        private sealed class ControllerInputScope : IDisposable
        {
            private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            private readonly Game.ControllerModeType modeBefore = Game.Instance.ControllerMode;
            private readonly bool cursorVisible = Cursor.visible;
            private readonly RewiredCursorController cursorBefore = RewiredCursorController.Instance;
            private readonly PropertyInfo cursorInstance = typeof(RewiredCursorController).GetProperty("Instance",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            private GameObject selectionRoot, cursorRoot;
            private InGameInputLayer layer;

            internal ControllerInputScope(UnitEntityData actor)
            {
                if (ConsoleSelection.Instance != null || cursorBefore != null)
                    throw new InvalidOperationException("The console input services are already present; this fixture owns them only when absent.");
                try
                {
                    selectionRoot = new GameObject("KmgLoaderCompat_ConsoleSelection") { hideFlags = HideFlags.HideAndDontSave };
                    ConsoleSelection selection = selectionRoot.AddComponent<ConsoleSelection>();
                    selection.SelectUnit(actor.View, true, false, false);
                    if (!ReferenceEquals(selection.CurrentSelectUnitValue, actor))
                        throw new InvalidOperationException("Native console selection did not select the actor.");
                    cursorRoot = new GameObject("KmgLoaderCompat_CursorMode") { hideFlags = HideFlags.HideAndDontSave };
                    cursorRoot.SetActive(false);
                    var cursor = cursorRoot.AddComponent<RewiredCursorController>();
                    foreach (string name in new[] { "m_Image", "m_AbilityImage", "m_AbilityForbiddenImage", "m_OutOfRangeImage", "m_Text" })
                    {
                        FieldInfo field = typeof(RewiredCursorController).GetField(name, Members);
                        if (field == null || !typeof(Component).IsAssignableFrom(field.FieldType))
                            throw new InvalidOperationException("Native cursor presentation contract changed: " + name);
                        var child = new GameObject(name, typeof(RectTransform));
                        child.transform.SetParent(cursorRoot.transform, false);
                        field.SetValue(cursor, child.AddComponent(field.FieldType));
                    }
                    cursorInstance.SetValue(null, cursor, null);
                    typeof(RewiredCursorController).GetField("m_Enabled", Members).SetValue(cursor, false);
                    Game.Instance.ControllerMode = (Game.ControllerModeType)1;
                    layer = new InGameInputLayer();
                    layer.StopUpdates();
                }
                catch { Dispose(); throw; }
            }

            internal void Interact(UnitEntityData target)
            {
                typeof(InGameInputLayer).GetField("m_ChoosenInteractableObject", Members).SetValue(layer, target.View.gameObject);
                layer.OnInteract();
            }

            public void Dispose()
            {
                if (layer != null) { EventBus.Unsubscribe(layer); layer = null; }
                Game.Instance.ControllerMode = modeBefore;
                Cursor.visible = cursorVisible;
                if (selectionRoot != null) UnityEngine.Object.DestroyImmediate(selectionRoot);
                if (cursorRoot != null)
                {
                    var cursor = cursorRoot.GetComponent<RewiredCursorController>();
                    var sprites = (Dictionary<Texture2D, Sprite>)typeof(RewiredCursorController).GetField("m_Cursors", Members).GetValue(cursor);
                    if (sprites != null)
                    {
                        foreach (Sprite sprite in sprites.Values) UnityEngine.Object.DestroyImmediate(sprite);
                        sprites.Clear();
                    }
                    UnityEngine.Object.DestroyImmediate(cursorRoot);
                }
                cursorInstance.SetValue(null, cursorBefore, null);
                selectionRoot = cursorRoot = null;
            }
        }

        private sealed class RouteCase
        {
            internal string Name, Route;             // Route: "controller", "raw" or "brain"
            internal string Primary, Secondary;      // "sword", "pistol" or null
            internal bool Bite, Gunslinger;
            internal string Expect;                  // "refused", "sword", "bite" or "shot"
        }

        private IEnumerator<object> PistoleroControllerRoutes()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["controllerRoutes"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("controllerRoutes", rows, () => ControllerRouteCases(from, to, rows))) yield return w;
                if (rows["controllerRoutesFault"] != null) findings.Add("controller routes: the cases faulted before they finished");
                var brain = new JObject();
                Record["brainRoutes"] = brain;
                foreach (object w in Round2Step("brainRoutes", brain, () => BrainRouteCases(from, to, brain))) yield return w;
                if (brain["brainRoutesFault"] != null) findings.Add("brain routes: the cases faulted before they finished");
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> ControllerRouteCases(Vector3 from, Vector3 to, JObject rows)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var setup = new JObject();
            rows["setup"] = setup;
            setup["fixture"] = "fixture main character (party member, no grit class feature) for every case but the Gunslinger control " +
                "(a level-1 Gunslinger); controller cases call the native InGameInputLayer.OnInteract with the native console selection " +
                "on the actor, the controller's cursor mode off and the hostile as its chosen target, out of combat";
            setup["mayFire"] = MayFire(main);
            setup["classGrit"] = ClassGrit(main);
            var weapons = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().ToList();
            BlueprintItemWeapon swordBlueprint = weapons.FirstOrDefault(b => b.name == "StandardLongsword");
            BlueprintItemWeapon biteBlueprint = weapons.FirstOrDefault(b => b.name == "Bite1d6");
            string pistolName = Firearm("Pistol").name;
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            var priorAutoUse = main.AutoUseAbility;
            bool priorBrain = main.IsBrainActive;
            const string withholding = "KingmakerGunslinger.Firing.FirearmShotWithholding";
            const string eligibility = "KingmakerGunslinger.Firing.FirearmUseEligibility";
            var cases = new[]
            {
                new RouteCase { Name = "controllerPistolOnly", Route = "controller", Primary = "pistol", Expect = "refused" },
                new RouteCase { Name = "controllerTwoPistols", Route = "controller", Primary = "pistol", Secondary = "pistol", Expect = "refused" },
                new RouteCase { Name = "controllerSwordPistol", Route = "controller", Primary = "sword", Secondary = "pistol", Expect = "sword" },
                new RouteCase { Name = "controllerTwoPistolsBite", Route = "controller", Primary = "pistol", Secondary = "pistol", Bite = true, Expect = "bite" },
                new RouteCase { Name = "rawAttackPistolOnly", Route = "raw", Primary = "pistol", Expect = "refused" },
                new RouteCase { Name = "rawAttackTwoPistols", Route = "raw", Primary = "pistol", Secondary = "pistol", Expect = "refused" },
                new RouteCase { Name = "controllerGunslingerControl", Route = "controller", Primary = "pistol", Gunslinger = true, Expect = "shot" }
            };
            foreach (RouteCase mode in cases)
            {
                var row = new JObject();
                rows[mode.Name] = row;
                Game.Instance.IsPaused = true;
                // The product shows its refusal warning at most once per character every three real seconds: each case
                // starts after that interval, so a missing warning is a real absence.
                float warningClear = Time.realtimeSinceStartup + 3.3f;
                yield return Until("warning interval before " + mode.Name, () => Time.realtimeSinceStartup >= warningClear, 15);
                UnitEntityData actor = mode.Gunslinger ? Gunslinger("CtlGunslinger", from, 1, 14) : main;
                float reach = mode.Expect == "shot" || mode.Expect == "refused" ? 5f : 1.6f;
                UnitEntityData target = SpawnHostile(actor, actor.Position + (to - from).normalized * reach);
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                var ammunition = new AmmunitionScope();
                var warnings = new WarningWitness();
                IDisposable subscription = EventBus.Subscribe(warnings);
                var made = new List<ItemEntityWeapon>();
                Func<string, ItemEntityWeapon> make = kind =>
                {
                    if (kind == null) return null;
                    var item = new ItemEntityWeapon(kind == "sword" ? swordBlueprint : Firearm("Pistol"));
                    made.Add(item);
                    return item;
                };
                ItemEntityWeapon primary = make(mode.Primary), secondary = make(mode.Secondary);
                var pistols = made.Where(item => item.Blueprint.name == pistolName).ToList();
                int limb = -1;
                ControllerInputScope controller = null;
                observer.Shooters.Add(actor);
                try
                {
                    actor.IsBrainActive = false;
                    actor.AutoUseAbility = null;
                    actor.Commands.InterruptAll(true);
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
                    if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                    actor.Body.PrimaryHand.InsertItem(primary);
                    if (secondary != null) actor.Body.SecondaryHand.InsertItem(secondary);
                    if (mode.Bite) limb = actor.Body.AddAdditionalLimb(biteBlueprint);
                    actor.View.HandsEquipment.UpdateAll();
                    ammunition.Exactly(4, 4, 0);
                    foreach (ItemEntityWeapon pistol in pistols) SetRounds(pistol, true);
                    actor.Stats.AdditionalAttackBonus.BaseValue = mode.Gunslinger ? 100 : actor.Stats.AdditionalAttackBonus.BaseValue;
                    if (mode.Route == "controller")
                    {
                        actor.CombatState.LeaveCombat();
                        target.CombatState.LeaveCombat();
                    }
                    else Fight(actor, target);
                    yield return GameSeconds(0.3);
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    row["route"] = mode.Route;
                    row["actor"] = new JObject { ["blueprint"] = actor.Blueprint.name, ["mayFire"] = MayFire(actor), ["classGrit"] = ClassGrit(actor) };
                    row["hands"] = new JObject { ["primary"] = primary.Blueprint.name, ["secondary"] = secondary == null ? null : secondary.Blueprint.name,
                        ["additionalLimbs"] = new JArray(actor.Body.AdditionalLimbs.Where(l => l != null && l.HasWeapon).Select(l => l.MaybeWeapon.Blueprint.name)) };
                    var pistolsBefore = new JArray(pistols.Select(p => (object)FullState(p)));
                    JObject ammunitionBefore = ammunition.Counts();
                    long refusedBefore = Convert.ToInt64(ProductStatic(withholding, "RefusedCommands"));
                    long deniedBefore = Convert.ToInt64(ProductStatic(eligibility, "Denied"));
                    int shotsBefore = observer.Shots.Count;
                    var seen = new JArray();
                    var problems = new List<string>();
                    UnitCommand issued = null;
                    Game.Instance.IsPaused = false;
                    if (mode.Route == "controller")
                    {
                        // Let the pause lift. A hostile in sight joins combat by itself within a frame, and the controller's
                        // interact only attacks out of combat (as when the party has not been noticed yet): both units
                        // are taken out of combat in the same frame as the input, and the route's reachability is then
                        // confirmed from the live state the native method reads.
                        yield return null;
                        yield return null;
                        row["joinedCombatBeforeInput"] = actor.IsInCombat || target.IsInCombat;
                        actor.CombatState.LeaveCombat();
                        target.CombatState.LeaveCombat();
                        actor.CombatState.Cooldown.StandardAction = 0f;
                        actor.CombatState.Cooldown.MoveAction = 0f;
                        row["atInput"] = new JObject { ["gameMode"] = Game.Instance.CurrentMode.ToString(), ["actorInCombat"] = actor.IsInCombat,
                            ["targetInCombat"] = target.IsInCombat, ["targetIsPlayersEnemy"] = target.IsPlayersEnemy,
                            ["distanceMeters"] = Math.Round(Vector3.Distance(actor.Position, target.Position), 2) };
                        if (actor.IsInCombat || target.IsInCombat) problems.Add("the actor or the target was already in combat: the controller route was not used");
                        if (!target.IsPlayersEnemy) problems.Add("the target is not the player's enemy: the controller route does not attack it");
                        controller = new ControllerInputScope(actor);
                        controller.Interact(target);
                        issued = actor.Commands.Raw.FirstOrDefault(c => c != null && !c.IsFinished);
                    }
                    else if (mode.Route == "raw")
                    {
                        issued = new UnitAttack(target);
                        actor.Commands.Run(issued);
                    }
                    else actor.IsBrainActive = true;
                    row["commandAfterInput"] = issued == null ? null : issued.GetType().Name;
                    row["cooldownAfterInput"] = Math.Round(actor.CombatState.Cooldown.StandardAction, 2);
                    double started = Now();
                    UnitCommand watched = issued;
                    double limit = mode.Route == "brain" ? 5 : 10;
                    float peakCooldown = 0f, peakInitiative = 0f;
                    yield return Until(mode.Name, () =>
                    {
                        // An attack begun out of combat joins combat and waits out its rolled initiative first; the
                        // fixture removes that wait (as its in-combat cases do) and records that it did.
                        peakInitiative = Math.Max(peakInitiative, actor.CombatState.Cooldown.Initiative);
                        if (mode.Route == "controller" && actor.CombatState.Cooldown.Initiative > 0f) actor.CombatState.Cooldown.Initiative = 0f;
                        peakCooldown = Math.Max(peakCooldown, actor.CombatState.Cooldown.StandardAction);
                        foreach (UnitCommand c in actor.Commands.Raw.Where(c => c != null))
                        {
                            string name = c.GetType().Name + (c is UnitUseAbility ? ":" + ((UnitUseAbility)c).Spell.Blueprint.name : "");
                            if (!seen.Any(t => (string)t == name)) seen.Add(name);
                        }
                        if (Now() > started + limit) return true;
                        return mode.Route != "brain" && Now() > started + 1.5 && (watched == null || watched.IsFinished);
                    }, 30);
                    Game.Instance.IsPaused = true;
                    actor.IsBrainActive = false;
                    row["commandsSeen"] = seen;
                    row["commandFinished"] = issued == null ? (bool?)null : issued.IsFinished;
                    row["commandResult"] = issued == null ? null : issued.Result.ToString();
                    row["peakStandardCooldown"] = Math.Round(peakCooldown, 2);
                    row["initiativeWaitRemoved"] = Math.Round(peakInitiative, 2);
                    var pistolsAfter = new JArray(pistols.Select(p => (object)FullState(p)));
                    JObject ammunitionAfter = ammunition.Counts();
                    row["pistols"] = new JObject { ["before"] = pistolsBefore, ["after"] = pistolsAfter };
                    row["ammunition"] = new JObject { ["before"] = ammunitionBefore, ["after"] = ammunitionAfter };
                    var rolls = new JArray(observer.Shots.Skip(shotsBefore).Select(s => new JObject
                    {
                        ["weapon"] = s.Key.Weapon == null ? null : s.Key.Weapon.Blueprint.name, ["hand"] = Hand(actor, s.Key.Weapon),
                        ["attackBonus"] = s.Key.AttackBonus, ["result"] = s.Key.Result.ToString(), ["autoMiss"] = s.Key.AutoMiss
                    }));
                    row["attackRolls"] = rolls;
                    row["commandsRefusedAtAttackList"] = Convert.ToInt64(ProductStatic(withholding, "RefusedCommands")) - refusedBefore;
                    row["refusalsRecorded"] = Convert.ToInt64(ProductStatic(eligibility, "Denied")) - deniedBefore;
                    row["warnings"] = warnings.Text;

                    bool pistolRoll = rolls.Any(r => (string)r["weapon"] == pistolName);
                    if (mode.Expect == "refused")
                    {
                        if (rolls.Count != 0) problems.Add("an attack roll was made");
                        if (peakCooldown > 0f) problems.Add("the standard action was spent (cooldown " + Math.Round(peakCooldown, 2) + ")");
                        if (!JToken.DeepEquals(pistolsBefore, pistolsAfter)) problems.Add("a pistol's state changed");
                        if (!JToken.DeepEquals(ammunitionBefore, ammunitionAfter)) problems.Add("ammunition changed");
                        if ((long)row["refusalsRecorded"] == 0) problems.Add("no refusal was recorded");
                        if (mode.Route == "controller" && issued != null) problems.Add("the controller input left a command (" + issued.GetType().Name + ")");
                        if (mode.Route == "controller" && warnings.Text.Count == 0) problems.Add("no warning was shown");
                        if (mode.Route == "raw" && (long)row["commandsRefusedAtAttackList"] == 0) problems.Add("the raw command was not refused at its attack list");
                        if (mode.Route == "raw" && (issued == null || !issued.IsFinished)) problems.Add("the raw command did not end");
                    }
                    else if (mode.Expect == "shot")
                    {
                        if (!pistolRoll) problems.Add("the Gunslinger's pistol attack roll was not made");
                        if (JToken.DeepEquals(pistolsBefore, pistolsAfter)) problems.Add("the Gunslinger's pistol did not fire its round");
                    }
                    else
                    {
                        string expected = mode.Expect == "sword" ? swordBlueprint.name : biteBlueprint.name;
                        if (!rolls.Any(r => (string)r["weapon"] == expected)) problems.Add("no " + expected + " attack roll");
                        if (pistolRoll) problems.Add("a pistol attack roll was made");
                        if (mode.Expect == "bite" && rolls.Any(r => (string)r["weapon"] != expected)) problems.Add("an attack other than the bite was made");
                        if (!JToken.DeepEquals(pistolsBefore, pistolsAfter)) problems.Add("a pistol's state changed");
                        if (!JToken.DeepEquals(ammunitionBefore, ammunitionAfter)) problems.Add("ammunition changed");
                    }
                    row["problems"] = new JArray(problems.Cast<object>().ToArray());
                    foreach (string problem in problems) findings.Add("route " + mode.Name + ": " + problem);
                }
                finally
                {
                    if (controller != null) controller.Dispose();
                    subscription.Dispose();
                    ammunition.Dispose();
                    observer.Shooters.Remove(actor);
                    actor.IsBrainActive = false;
                    actor.Commands.InterruptAll(true);
                    if (limb >= 0) actor.Body.RemoveAdditionalLimb(limb);
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
                    if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                    foreach (ItemEntityWeapon item in made) item.Dispose();
                    actor.CombatState.LeaveCombat();
                }
                var gone = new List<UnitEntityData> { target };
                if (!ReferenceEquals(actor, main)) gone.Add(actor);
                foreach (UnitEntityData unit in gone)
                {
                    observer.Units.Remove(unit);
                    RemoveWitness(unit);
                    spawned.Remove(unit);
                }
                yield return GameSeconds(0.3);
            }
            if (priorPrimary != null && priorPrimary.Collection != null) main.Body.PrimaryHand.InsertItem(priorPrimary);
            if (priorSecondary != null && priorSecondary.Collection != null) main.Body.SecondaryHand.InsertItem(priorSecondary);
            main.AutoUseAbility = priorAutoUse;
            main.IsBrainActive = priorBrain;
        }
    }
}
