using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.Equipment;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>The follow-up repairs in states other than the reported one: other weapon layouts, other lines, other mod structures.</summary>
    internal sealed partial class DeedLifecycleProbe
    {
        // ---- stored handguns: world and inventory character, every frame ----

        private static JArray StoredSlots(UnitEntityData unit, UnitViewHandsEquipment equipment)
        {
            var rows = new JArray();
            FieldInfo renderers = typeof(UnitViewHandSlotData).GetField("m_VisualModelRenderers", Any);
            int index = 0;
            foreach (HandsEquipmentSet hands in unit.Body.HandsEquipmentSets)
            {
                WeaponSet view;
                equipment.Sets.TryGetValue(hands, out view);
                foreach (HandSlot hand in new[] { hands.PrimaryHand, hands.SecondaryHand })
                {
                    if (!hand.HasItem) continue;
                    UnitViewHandSlotData slot = view == null ? null : ReferenceEquals(hand, hands.PrimaryHand) ? view.MainHand : view.OffHand;
                    var list = slot == null || renderers.GetValue(slot) == null ? new Renderer[0] : ((System.Collections.IEnumerable)renderers.GetValue(slot)).Cast<Renderer>().Where(value => value).ToArray();
                    // During a change the character still shows the weapon that was there before; that one is judged.
                    rows.Add(new JObject { ["set"] = index, ["item"] = (slot?.VisibleItem ?? hand.Item).Blueprint.name, ["place"] = slot?.VisualSlot.ToString(), ["same"] = slot != null && ReferenceEquals(slot.VisibleItem, hand.Item), ["selected"] = slot?.IsActiveSet, ["hand"] = ReferenceEquals(hand, hands.PrimaryHand) ? "main" : "off",
                        ["id"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(slot?.VisibleItem ?? hand.Item), ["room"] = equipment.IsDollRoom, ["parent"] = slot != null && slot.VisualModel && slot.VisualModel.transform.parent ? slot.VisualModel.transform.parent.name : null,
                        ["inHand"] = slot?.IsInHand, ["model"] = slot != null && slot.VisualModel, ["visible"] = list.Count(value => value.enabled) });
                }
                index++;
            }
            return rows;
        }

        private static bool Handgun(JToken slot) => ((string)slot["item"]).IndexOf("Pistol", StringComparison.Ordinal) >= 0;

        private static bool LongGun(JToken slot) => new[] { "Musket", "Blunderbuss" }.Any(kind => ((string)slot["item"]).IndexOf(kind, StringComparison.Ordinal) >= 0);

        // A stored handgun that can be seen, in any frame.
        private static string[] SeenHandguns(JArray rows) => rows.Where(slot => Handgun(slot) && (bool?)slot["selected"] == false && (bool?)slot["inHand"] == false && (int)slot["visible"] > 0)
            .Select(slot => slot["item"] + " of set " + slot["set"]).ToArray();

        private IEnumerator<object> FollowUpStoredSets()
        {
            // "reported": the reported order, pistol in the first set and blades in the second, with and without a third.
            bool reported = Id("doll").StartsWith("reported", StringComparison.Ordinal), loaded = Id("doll").EndsWith("loaded", StringComparison.Ordinal);
            Game game = Game.Instance;
            UnitEntityData unit = game.Player.MainCharacter.Value;
            Func<string, ItemEntityWeapon> make = name => new ItemEntityWeapon(FirearmKindNames.Contains(name) ? Firearm(name) : PlainWeapon((WeaponCategory)Enum.Parse(typeof(WeaponCategory), name)));
            var layouts = new Dictionary<string, string[]>
            {
                ["two-sets"] = new[] { "Longsword", "Pistol" },
                ["three-sets"] = new[] { "Longsword", "Pistol", "Greatsword" },
                ["long-guns"] = new[] { "Longsword", "Musket", "Blunderbuss", "Pistol+Pistol" },
                // Saved in this state and read again after loading.
                ["saved"] = new[] { "Longsword", "Pistol", "Greatsword", "Blunderbuss" }
            };
            if (reported) layouts = new Dictionary<string, string[]>
            {
                ["reported-two"] = new[] { "Pistol", "Longsword+Shortsword" },
                ["reported-three-sets"] = new[] { "Pistol", "Longsword+Shortsword", "Greatsword" },
                ["pairs-and-long-guns"] = new[] { "Pistol+Pistol", "Musket", "Blunderbuss", "Longsword+Shortsword" },
                ["saved"] = new[] { "Pistol", "Longsword+Shortsword", "Greatsword", "Blunderbuss" }
            };
            Func<UnitViewHandsEquipment> doll = () => UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.DollRoom>()?.AvatarHands;
            Func<bool> open = () => UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.Inventory>()?.IsShow == true;
            var stages = new JObject();
            Record["stages"] = stages;
            var photos = new JArray();
            Record["photos"] = photos;
            string layout = null;
            // Every frame of a change, then the settled state of both characters.
            Func<string, IEnumerable<object>> settle = stage => Settle(stage, stages, unit, doll, photos);
            // Opening is watched from the first frame in which the inventory's character exists, before any refresh of its weapons.
            Func<IEnumerable<object>> toggle = () => ToggleInventory(open, unit, doll, stages, layout);
            foreach (string name in loaded ? new[] { "saved" } : layouts.Keys.ToArray())
            {
                layout = name;
                string[] weapons = layouts[name];
                if (!loaded)
                {
                    game.IsPaused = true;
                    unit.Body.CurrentHandEquipmentSetIndex = 0;
                    for (int index = 0; index < 4; index++)
                    {
                        HandsEquipmentSet hands = unit.Body.HandsEquipmentSets[index];
                        if (hands.PrimaryHand.HasItem) hands.PrimaryHand.RemoveItem(false);
                        if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
                        if (index >= weapons.Length) continue;
                        string[] pair = weapons[index].Split('+');
                        hands.PrimaryHand.InsertItem(make(pair[0]));
                        if (pair.Length > 1) hands.SecondaryHand.InsertItem(make(pair[1]));
                    }
                    game.IsPaused = false;
                    yield return GameSeconds(0.5);
                }
                else Judge(weapons.Select((weapon, index) => unit.Body.HandsEquipmentSets[index].PrimaryHand.MaybeItem?.Blueprint.name.IndexOf(weapon.Split('+')[0], StringComparison.OrdinalIgnoreCase) >= 0).All(value => value),
                    "the four weapon sets were not loaded");
                foreach (object wait in toggle()) yield return wait;
                foreach (object wait in settle(layout + (loaded ? "-loaded" : "-opened"))) yield return wait;
                for (int index = 1; index <= weapons.Length; index++)
                {
                    unit.Body.CurrentHandEquipmentSetIndex = index % weapons.Length;
                    foreach (object wait in settle(layout + (loaded ? "-loaded" : "") + "-to-" + (index % weapons.Length + 1))) yield return wait;
                }
                if (layout.EndsWith("three-sets", StringComparison.Ordinal))
                {
                    // The reported play: the third slot is changed while the pistol lies in the second, then switched to and back.
                    HandSlot third = unit.Body.HandsEquipmentSets[2].PrimaryHand;
                    foreach (string weapon in new[] { "Longsword", "Pistol", "Greatsword" })
                    {
                        third.RemoveItem(false);
                        third.InsertItem(make(weapon));
                        foreach (object wait in settle(layout + "-third-" + weapon)) yield return wait;
                        foreach (int index in new[] { 2, 0, 1, 0 })
                        {
                            unit.Body.CurrentHandEquipmentSetIndex = index;
                            foreach (object wait in settle(layout + "-third-" + weapon + "-to-" + (index + 1) + "-" + stages.Count)) yield return wait;
                        }
                    }
                }
                // To the other set and away again before it is drawn.
                unit.Body.CurrentHandEquipmentSetIndex = 1;
                float turned = Time.realtimeSinceStartup;
                yield return Until("a moment", () => Time.realtimeSinceStartup - turned > 0.3f, 5);
                unit.Body.CurrentHandEquipmentSetIndex = 0;
                foreach (object wait in settle(layout + (loaded ? "-loaded" : "") + "-quick-return")) yield return wait;
                foreach (object wait in toggle()) yield return wait;
                foreach (object wait in toggle()) yield return wait;
                foreach (object wait in settle(layout + (loaded ? "-loaded" : "") + "-reopened")) yield return wait;
                foreach (object wait in toggle()) yield return wait;
                foreach (object wait in settle(layout + (loaded ? "-loaded" : "") + "-closed")) yield return wait;
                if (!reported) continue;
                // The world with weapons drawn, as in a fight: the selected pistol is in the hand and seen, a stored one is not.
                unit.View.HandsEquipment.OnCombatStateChanged(true);
                foreach (int index in new[] { 0, 1, 0 })
                {
                    unit.Body.CurrentHandEquipmentSetIndex = index;
                    string stage = layout + (loaded ? "-loaded" : "") + "-drawn-" + (index + 1) + "-" + stages.Count;
                    foreach (object wait in settle(stage)) yield return wait;
                    JToken[] chosen = stages[stage]["world"].Where(slot => (bool?)slot["selected"] == true).ToArray();
                    Expect(chosen.Length > 0 && chosen.All(slot => (bool)slot["inHand"] && (int)slot["visible"] > 0 && ((string)slot["parent"] ?? "").Length > 0),
                        stage + ": the selected weapons are not drawn in the world: " + new JArray(chosen).ToString(Newtonsoft.Json.Formatting.None));
                    foreach (object wait in CaptureGc(photos, Id("product") + "-world-" + stage)) yield return wait;
                }
                unit.View.HandsEquipment.OnCombatStateChanged(false);
                foreach (object wait in settle(layout + (loaded ? "-loaded" : "") + "-sheathed")) yield return wait;
            }
            // The build without the repair shows the stored pistol while the blades are selected.
            if (reported && !loaded) JudgeBaseline(new[] { "reported-two-to-2", "reported-three-sets-to-2" }.All(stage => SeenHandguns((JArray)stages[stage]["inventory"]).Length > 0),
                "no stored pistol was seen with the blades selected: " + string.Join(", ", stages.Properties().Where(stage => stage.Value["inventory"] is JArray && SeenHandguns((JArray)stage.Value["inventory"]).Length > 0).Select(stage => stage.Name).ToArray()));
            unit.Body.CurrentHandEquipmentSetIndex = 0;
            yield return GameSeconds(0.5);
            game.IsPaused = true;
        }

        private IEnumerable<object> ToggleInventory(Func<bool> open, UnitEntityData unit, Func<UnitViewHandsEquipment> doll, JObject stages, string layout)
        {
            bool closing = open();
            var seen = new List<string>();
            int frames = 0, first = 0;
            JArray initial = null;
            Action sample = () =>
            {
                frames++;
                UnitViewHandsEquipment now = doll();
                if (closing || now == null) return;
                JArray slots = StoredSlots(unit, now);
                if (first == 0) { first = frames; initial = slots; }
                seen.AddRange(SeenHandguns(slots).Select(value => value + ", opening frame " + (frames - first)));
            };
            EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
            float began = Time.realtimeSinceStartup;
            yield return Until(closing ? "the inventory to close" : "the inventory", () => { sample(); return open() != closing && Time.realtimeSinceStartup - began > (closing ? 1.5f : 2.5f); }, 30);
            if (closing) yield break;
            string stage = layout + "-opening-" + stages.Count;
            stages[stage] = new JObject { ["firstFrameWithCharacter"] = first, ["framesWatched"] = first == 0 ? 0 : frames - first + 1, ["seen"] = new JArray(seen.Take(6)), ["inventoryAtFirst"] = initial };
            Expect(first > 0 && initial != null && initial.Count > 0, stage + ": the inventory's character or its weapons never appeared");
            Judge(seen.Count == 0, stage + ": " + seen.Count + " sightings of a stored handgun, first " + seen.FirstOrDefault());
        }

        private IEnumerable<object> Settle(string stage, JObject stages, UnitEntityData unit, Func<UnitViewHandsEquipment> doll, JArray photos)
        {
            var seen = new List<string>();
            int frames = 0;
            float began = Time.realtimeSinceStartup;
            // The inventory character draws and stows with an animation; the end of it is the settled state.
            FieldInfo changing = typeof(UnitViewHandsEquipment).GetField("m_IsAnimatingWeaponsChange", Any);
            Func<bool> busy = () => new[] { doll(), unit.View.HandsEquipment }.Any(value => value != null && (value.AreHandsBusyWithAnimation || (bool)changing.GetValue(value)));
            float quiet = began;
            while (Time.realtimeSinceStartup - quiet < 0.6f && Time.realtimeSinceStartup - began < 10f)
            {
                if (busy()) quiet = Time.realtimeSinceStartup;
                yield return null;
                frames++;
                UnitViewHandsEquipment now = doll();
                if (now != null) seen.AddRange(SeenHandguns(StoredSlots(unit, now)).Select(value => value + ", inventory frame " + frames));
                seen.AddRange(SeenHandguns(StoredSlots(unit, unit.View.HandsEquipment)).Select(value => value + ", world frame " + frames));
            }
            UnitViewHandsEquipment room = doll();
            JArray world = StoredSlots(unit, unit.View.HandsEquipment), inventory = room == null ? null : StoredSlots(unit, room);
            stages[stage] = new JObject { ["frames"] = frames, ["settled"] = !busy(), ["seconds"] = Math.Round(Time.realtimeSinceStartup - began, 1), ["seen"] = new JArray(seen.Take(6)), ["world"] = world, ["inventory"] = inventory };
            Judge(!busy(), stage + ": the weapon change never ended");
            // Two changes in quick succession: the game finishes drawing the pistol before it stows it. Only the end is judged there.
            if (stage.IndexOf("-quick-", StringComparison.Ordinal) < 0) Judge(seen.Count == 0, stage + ": " + seen.Count + " sightings of a stored handgun, first " + seen.FirstOrDefault());
            Judge(SeenHandguns(world).Length == 0 && (inventory == null || SeenHandguns(inventory).Length == 0), stage + ": a stored handgun is shown at the end");
            // The game has one place on the back for a long gun: of a stored musket and blunderbuss only one can have a model.
            Func<JArray, bool> complete = rows =>
            {
                JToken[] bare = rows.Where(slot => !(bool)slot["model"]).ToArray();
                return rows.All(slot => (bool)slot["same"]) && bare.Length <= 1 && bare.All(slot => (bool?)slot["selected"] == false && LongGun(slot) && rows.Any(other => other != slot && LongGun(other) && (bool)other["model"]));
            };
            Judge(complete(world), stage + ": a weapon has no model in the world");
            if (inventory != null)
            {
                Judge(complete(inventory), stage + ": a weapon has no model in the inventory");
                // Everything but a stored handgun stays on show: the drawn weapon and every other stored one.
                foreach (JToken slot in inventory.Where(value => (bool?)value["selected"] == true || !Handgun(value) && (bool)value["model"]))
                    Judge((int)slot["visible"] > 0, stage + ": " + slot["item"] + " of set " + slot["set"] + " is not shown");
                foreach (object wait in CaptureGc(photos, Id("product") + "-stored-" + stage)) yield return wait;
            }
        }

        // ---- dashed line: other owners, other orders, and what follows them ----

        private static CharacterUIDecal DecalOf(UnitEntityData unit) => unit.View.GetComponentsInChildren<CharacterUIDecal>(true).First(value => ReferenceEquals(value.Unit, unit));

        private static bool Shown(JObject line) => (bool?)line["shown"] == true;

        private IEnumerator<object> FollowUpLineStates()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRootTurnBased.CurrentValue;
            game.IsPaused = true;
            var silenced = SilenceOthers();
            if (!ReachLane(out Vector3 spot, out Vector3 away)) throw new InvalidOperationException("The fixture has no clear firing lane.");
            CloseTurnTutorial();
            UnitEntityData actor = Gunslinger("LineShooter", spot + away * 6f, 1, 20), second = Gunslinger("SecondShooter", spot + away * 7.5f, 1, 14),
                foe = SpawnHostile(actor, spot), main = game.Player.MainCharacter.Value;
            foreach (UnitEntityData unit in new[] { actor, second, foe }) unit.IsBrainActive = false;
            foe.Descriptor.State.AddCondition(UnitCondition.CantMove);
            foe.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            observer.Shooters.Add(actor);
            observer.Shooters.Add(second);
            ItemEntityWeapon pistol = ReachWeapon(actor, "Pistol");
            SetRounds(ReachWeapon(second, "Pistol"), true);
            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            ammunition.Exactly(20, 20, 0);
            float radii = actor.View.Corpulence + foe.View.Corpulence;
            Vector3 near = ObstacleAnalyzer.GetNearestNode(spot + away * (15f / (float)FeetPerMeter + radii)).clampedPosition;
            var rows = new JObject();
            Record["states"] = rows;
            Func<JObject> lines = () => new JObject { ["shooter"] = LineOf(actor), ["other"] = LineOf(second) };
            Action<string> noSelfLine = name => Judge(rows[name].SelectTokens("..to").All(value => (string)value != "the shooter"), name + ": a line runs from a character to the same character");
            Func<JArray> orders = () => new JArray(actor.Commands.Raw.Where(command => command != null).Select(command => command.GetType().Name + (command.IsRunning ? ":running" : "") +
                "|" + (ReferenceEquals(command.TargetUnit, foe) ? "the enemy" : ReferenceEquals(command.TargetUnit, actor) ? "the shooter" : "none")));
            try
            {
                SettingsRootTurnBased.CurrentValue = false;
                controller.Activate();
                Fight(actor, foe);
                foreach (UnitEntityData unit in new[] { actor, second })
                {
                    unit.Memory.Add(foe).Visible = true;
                    foe.Memory.Add(unit).Visible = true;
                    unit.JoinCombat();
                }
                main.JoinCombat();
                if (!foe.Memory.Contains(main)) foe.Memory.Add(main);
                game.Player.UpdateIsInCombat();
                actor.Translocate(near, null);
                game.IsPaused = false;
                yield return GameSeconds(0.3);
                SettingsRootTurnBased.CurrentValue = true;
                controller.Activate();
                yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                foreach (object wait in WaitWitnessTurn(actor, controller, rows, "turn")) yield return wait;
                if (!WitnessTurnReady(actor, controller)) { findings.Add("the shooter never got a usable turn"); yield break; }
                TurnController turn = controller.CurrentTurn;
                game.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
                var predictions = new PredictionWatch();
                repairReleases.Add(EventBus.Subscribe(predictions).Dispose);
                Action<bool> ready = loaded =>
                {
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = actor.CombatState.Cooldown.SwiftAction = 0f;
                    SetRounds(pistol, loaded);
                    AutoUseReload(actor);
                    HoverNothing(turn, foe);
                    DecalOf(second).AttackLine.Hide();
                    predictions.Rows = new JArray();
                };

                // Another character's line, then a prediction of this one: first an attack, which only the game handles, then the reload.
                foreach (bool loaded in new[] { true, false })
                {
                    ready(loaded);
                    DecalOf(second).AttackLine.Show(second, foe);
                    var row = new JObject { ["before"] = lines() };
                    rows[loaded ? "other-line-attack" : "other-line-reload"] = row;
                    row["pointer"] = R6NativeHoverPrediction(actor, foe, turn);
                    row["predicted"] = predictions.Rows;
                    row["after"] = lines();
                    Judge(Shown((JObject)row["before"]["other"]) && (bool?)row["pointer"]["unitClickHandlerSelected"] == true && predictions.Rows.Count > 0, "the other character's line or the prediction was not set up");
                    Judge(Shown((JObject)row["after"]["shooter"]) == loaded, "the shooter's own line is wrong with " + (loaded ? "a loaded" : "an empty") + " pistol");
                    if (!loaded) Judge(JToken.DeepEquals(row["after"]["other"]["shown"], rows["other-line-attack"]["after"]["other"]["shown"]), "the reload changes another character's line differently than an attack does");
                    noSelfLine(loaded ? "other-line-attack" : "other-line-reload");
                    yield return ReachRealSeconds(0.2f);
                }

                // This character's own line is up when its order becomes a reload.
                {
                    ready(true);
                    R6NativeHoverPrediction(actor, foe, turn);
                    FieldInfo stale = typeof(TurnController).GetField("m_NeedNewPredictions", Any) ?? throw new MissingFieldException("m_NeedNewPredictions");
                    var row = new JObject { ["attack"] = LineOf(actor) };
                    rows["attack-becomes-reload"] = row;
                    // The pointer stays where it is; the turn is asked for a new prediction, as the game does after any change.
                    SetRounds(pistol, false);
                    stale.SetValue(turn, true);
                    R6NativeHoverPrediction(actor, foe, turn);
                    row["reload"] = LineOf(actor);
                    SetRounds(pistol, true);
                    stale.SetValue(turn, true);
                    R6NativeHoverPrediction(actor, foe, turn);
                    row["attackAgain"] = LineOf(actor);
                    Judge(Shown((JObject)row["attack"]) && !Shown((JObject)row["reload"]) && Shown((JObject)row["attackAgain"]) && (string)row["attackAgain"]["to"] == "the enemy", "the line does not follow the predicted order: " + row);
                    noSelfLine("attack-becomes-reload");
                }

                // A whole shot: line, order, shot, no line. It comes before any other order, while the turn still has all its actions.
                {
                    yield return ReachRealSeconds(0.5f);
                    ready(true);
                    var row = new JObject { ["usableTurn"] = WitnessTurnReady(actor, controller) };
                    rows["completed-shot"] = row;
                    int shots = observer.Shots.Count;
                    R6NativeHoverPrediction(actor, foe, turn);
                    row["hover"] = LineOf(actor);
                    row["clicked"] = new ClickUnitHandler().OnClick(foe.View.gameObject, foe.Position, 0);
                    row["orders"] = orders();
                    float began = Time.realtimeSinceStartup;
                    yield return Until("the shot", () => observer.Shots.Count > shots && actor.Commands.Empty || Time.realtimeSinceStartup > began + 12f, 25);
                    row["shots"] = observer.Shots.Count - shots;
                    row["rounds"] = RoundsIn(pistol);
                    HoverNothing(turn, foe);
                    yield return ReachRealSeconds(0.5f);
                    row["after"] = LineOf(actor);
                    Judge(Shown((JObject)row["hover"]) && (bool)row["clicked"] && (int)row["shots"] == 1 && !Shown((JObject)row["after"]), "the line of a completed shot is wrong: " + row);
                    noSelfLine("completed-shot");
                }

                // A reload ordered by hand, to its end, and then the ordinary line of the loaded pistol.
                {
                    ready(false);
                    var row = new JObject();
                    rows["manual-reload"] = row;
                    var reload = (Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                    if (actor.Descriptor.Abilities.GetAbility(reload) == null) actor.Descriptor.AddFact(reload);
                    var use = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(reload)), new TargetWrapper(actor));
                    actor.Commands.Run(use);
                    var during = new JArray();
                    float began = Time.realtimeSinceStartup;
                    yield return Until("the reload", () =>
                    {
                        if (during.Count < 40) during.Add(LineOf(actor));
                        return use.IsFinished || Time.realtimeSinceStartup > began + 10f;
                    }, 20);
                    row["during"] = during;
                    row["result"] = use.Result.ToString();
                    row["rounds"] = RoundsIn(pistol);
                    row["after"] = LineOf(actor);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    HoverNothing(turn, foe);
                    predictions.Rows = new JArray();
                    R6NativeHoverPrediction(actor, foe, turn);
                    row["hover"] = LineOf(actor);
                    row["predicted"] = predictions.Rows;
                    // The game draws the line only when its own prediction still has the action for the attack.
                    JObject order = predictions.Rows.OfType<JObject>().LastOrDefault();
                    bool drawn = order != null && (string)order["target"] == "the enemy" && !(bool)order["overused"] && !(bool)order["outOfRange"] && (string)order["standard"] != "Move";
                    Judge((int)row["rounds"] == 1 && !Shown((JObject)row["after"]) && order != null && (string)order["order"] == "UnitAttack" && Shown((JObject)row["hover"]) == drawn, "the reload by hand or the line after it is wrong: " + row["result"] + ", " + row["after"] + row["hover"] + row["predicted"]);
                    noSelfLine("manual-reload");
                }

                // Clicked with an empty pistol and stopped at once; then the character walks.
                {
                    ready(false);
                    var row = new JObject();
                    rows["clicked-then-stopped"] = row;
                    R6NativeHoverPrediction(actor, foe, turn);
                    row["clicked"] = new ClickUnitHandler().OnClick(foe.View.gameObject, foe.Position, 0);
                    row["orders"] = orders();
                    row["ordered"] = LineOf(actor);
                    actor.Commands.InterruptAll(true);
                    HoverNothing(turn, foe);
                    yield return ReachRealSeconds(0.4f);
                    row["stopped"] = LineOf(actor);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    Vector3 left = actor.Position;
                    float ordered = Time.realtimeSinceStartup;
                    actor.Commands.Run(new UnitMoveTo(actor.Position + away * 1.5f, 0.3f));
                    yield return ReachRealSeconds(1.0f);
                    row["walked"] = LineMoment(actor, foe, ordered, left);
                    Judge((bool)row["clicked"] && ((JArray)row["orders"]).Count > 0 && !Shown((JObject)row["stopped"]) && !Shown((JObject)row["walked"]), "a line stays after a stopped order: " + row);
                    noSelfLine("clicked-then-stopped");
                }

                // The fight ends while the reload is predicted.
                {
                    ready(false);
                    var row = new JObject();
                    rows["fight-ends"] = row;
                    R6NativeHoverPrediction(actor, foe, turn);
                    row["hover"] = LineOf(actor);
                    // The foe is gone; if it stayed, it would start the fight again at once.
                    foe.IsInGame = false;
                    foreach (UnitEntityData unit in game.State.Units.Where(value => value.IsInCombat).ToArray()) unit.CombatState.LeaveCombat();
                    game.Player.UpdateIsInCombat();
                    float began = Time.realtimeSinceStartup;
                    yield return Until("real time", () => !CombatController.IsInTurnBasedCombat() || Time.realtimeSinceStartup > began + 8f, 20);
                    row["turnBased"] = CombatController.IsInTurnBasedCombat();
                    // This end is forced: the scene removes the foe and takes everybody out of combat. The natural one is in the reported play.
                    row["forced"] = true;
                    Vector3 left = actor.Position;
                    float ordered = Time.realtimeSinceStartup;
                    row["standing"] = LineMoment(actor, foe, ordered, left);
                    row["otherStanding"] = LineOf(second);
                    // Towards the place of the foe, which is gone.
                    Func<Vector3, double> nearest = goal => Math.Round(game.State.Units.Where(unit => unit.IsInGame && unit != actor).Select(unit => Vector3.Distance(unit.Position, goal)).DefaultIfEmpty(99f).Min(), 2);
                    // What the game asks before it moves anybody, once a second.
                    var moments = new JArray();
                    row["whileWalking"] = moments;
                    TimeSpan clock = game.TimeController.GameTime;
                    float sampled = 0f;
                    Action sample = () =>
                    {
                        if (Time.realtimeSinceStartup < sampled + 1f) return;
                        sampled = Time.realtimeSinceStartup;
                        Kingmaker.View.UnitMovementAgent agent = actor.View.AgentASP;
                        moments.Add(new JObject
                        {
                            ["seconds"] = Math.Round(sampled - ordered, 2), ["gameSeconds"] = Math.Round((game.TimeController.GameTime - clock).TotalSeconds, 2), ["frame"] = Math.Round(game.TimeController.DeltaTime, 4),
                            ["mode"] = game.CurrentMode.ToString(), ["paused"] = game.IsPaused, ["waitingForInterface"] = (bool)controller.WaitingForUI, ["awake"] = game.State.AwakeUnits.Contains(actor),
                            ["canMove"] = actor.Descriptor.State.CanMove, ["animationHolds"] = actor.View.AnimationManager != null && actor.View.AnimationManager.IsPreventingMovement, ["ordersHold"] = actor.View.IsCommandsPreventMovement,
                            ["wantsToMove"] = agent.WantsToMove, ["moves"] = agent.IsReallyMoving, ["path"] = agent.Path != null, ["pathFailed"] = agent.PathFailed,
                            ["otherAgent"] = actor.View.AgentOverride != null, ["metres"] = Math.Round(Vector3.Distance(actor.Position, left), 2)
                        });
                    };
                    row["nearestBodyToTheGoal"] = nearest(left - away * 2f);
                    row["nearestBodyToTheWayBack"] = nearest(left + away * 2f);
                    actor.Commands.Run(new UnitMoveTo(left - away * 2f, 0.3f));
                    yield return Until("the walk", () => { sample(); return Vector3.Distance(actor.Position, left) > 0.8f || Time.realtimeSinceStartup > ordered + 6f; }, 12);
                    row["walking"] = LineMoment(actor, foe, ordered, left);
                    Judge((double)row["walking"]["metresFromOrder"] > 0.7d, "the character did not walk after the fight");
                    Judge(!(bool)row["turnBased"] && !Shown((JObject)row["standing"]) && !Shown((JObject)row["walking"]) && !Shown((JObject)row["otherStanding"]), "a line stays after the fight: " + row);
                    noSelfLine("fight-ends");
                }
            }
            finally
            {
                foreach (UnitEntityData unit in new[] { actor, second, foe, main }) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRootTurnBased.CurrentValue = wasEnabled;
                controller.Activate();
                game.IsPaused = true;
                Restore(silenced);
            }
        }

        private static Kingmaker.UI.SettingsUI.SettingsEntityBool SettingsRootTurnBased => Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;

        // ---- the contracts with the other mods ----

        private static object Ask(string type, string method, params object[] arguments)
        {
            MethodInfo own = Product(type).GetMethods(Any).Single(value => value.Name == method && value.GetParameters().Length == arguments.Length);
            try { return own.Invoke(null, arguments); }
            catch (TargetInvocationException exception) { throw exception.InnerException ?? exception; }
        }

        /// <summary>Whether the call was refused, with what the feature's requirements were before and after it.</summary>
        private JObject Refusal(string name, BlueprintFeature feature, Action call, bool refused)
        {
            BlueprintComponent[] before = feature.ComponentsArray, copy = before.ToArray();
            var row = new JObject();
            try { call(); row["refused"] = false; }
            catch (Exception exception) { row["refused"] = true; row["reason"] = exception.GetType().Name + ": " + exception.Message; }
            row["unchanged"] = ReferenceEquals(feature.ComponentsArray, before) && before.SequenceEqual(copy);
            row["alternatives"] = feature.ComponentsArray.Count(value => value.GetType().Name == "PrerequisiteFirearmWeaponFocus");
            Judge((bool)row["refused"] == refused && (!refused || (bool)row["unchanged"]), name + ": " + row.ToString(Newtonsoft.Json.Formatting.None));
            return row;
        }

        private IEnumerator<object> FollowUpContracts()
        {
            Game.Instance.IsPaused = true;
            const string focusRules = "KingmakerGunslinger.Compatibility.CotwFirearmFocusCompatibility", snapRules = "KingmakerGunslinger.Compatibility.CotwFirearmSnapShot",
                finder = "KingmakerGunslinger.Compatibility.OptionalProvider";
            var rows = new JObject();
            Record["contracts"] = rows;
            UnityModManagerNet.UnityModManager.ModEntry entry = UnityModManagerNet.UnityModManager.modEntries.Single(value => value.Assembly != null && value.Assembly.GetName().Name == "CallOfTheWild");
            Assembly provider = entry.Assembly;
            Func<string, string, BlueprintFeature> live = (type, field) => (BlueprintFeature)provider.GetType(type, true).GetField(field, Any).GetValue(null);
            BlueprintFeature study = live("CallOfTheWild.Investigator", "ranged_study"), combat = live("CallOfTheWild.Investigator", "studied_combat"),
                snap = live("CallOfTheWild.NewFeats", "snap_shot"), improved = live("CallOfTheWild.NewFeats", "improved_snap_shot"), greater = live("CallOfTheWild.NewFeats", "greater_snap_shot");
            BlueprintFeature[] shots = { ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("0da0c194d6e1d43419eb8d990b28e0ab"), ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("9c928dc570bb9e54a9649b3ebfe47a41") };
            StatType[] stats = { StatType.Dexterity, StatType.BaseAttackBonus };
            rows["providers"] = new JObject { ["version"] = entry.Info.Version, ["greaterUntouched"] = greater.ComponentsArray.Count(value => value.GetType().Name == "PrerequisiteFirearmWeaponFocus") };
            foreach (BlueprintFeature feature in new[] { study, snap, improved })
                Judge(feature.ComponentsArray.Count(value => value.GetType().Name == "PrerequisiteFirearmWeaponFocus") == 1, feature.name + " does not have exactly one firearm alternative");
            Judge((int)rows["providers"]["greaterUntouched"] == 0, "Greater Snap Shot was changed");

            Func<BlueprintFeature, BlueprintFeature> bare = feature =>
            {
                BlueprintFeature clone = UnityEngine.Object.Instantiate(feature);
                clone.name = feature.name;
                clone.ComponentsArray = feature.ComponentsArray.Where(value => value.GetType().Name != "PrerequisiteFirearmWeaponFocus").ToArray();
                return clone;
            };
            Func<BlueprintFeature, Func<BlueprintComponent, bool>, BlueprintFeature> without = (feature, drop) =>
            {
                BlueprintFeature clone = bare(feature);
                int before = clone.ComponentsArray.Length;
                clone.ComponentsArray = clone.ComponentsArray.Where(value => !drop(value)).ToArray();
                if (clone.ComponentsArray.Length == before) throw new InvalidOperationException(feature.name + ": nothing to leave out");
                return clone;
            };
            Func<BlueprintFeature, Func<Prerequisite, bool>, BlueprintFeature> optional = (feature, which) =>
            {
                BlueprintFeature clone = bare(feature);
                int index = Array.FindIndex(clone.ComponentsArray, value => value is Prerequisite && which((Prerequisite)value));
                var changed = (Prerequisite)UnityEngine.Object.Instantiate(clone.ComponentsArray[index]);
                changed.Group = Prerequisite.GroupType.Any;
                clone.ComponentsArray[index] = changed;
                return clone;
            };
            Func<BlueprintComponent, WeaponCategory, bool> category = (value, wanted) => value is PrerequisiteParametrizedFeature && ((PrerequisiteParametrizedFeature)value).WeaponCategory == wanted;
            Func<BlueprintComponent, BlueprintFeature, bool> needs = (value, wanted) => value is PrerequisiteFeature && ReferenceEquals(((PrerequisiteFeature)value).Feature, wanted);
            Action<BlueprintFeature> asStudy = feature => Ask(focusRules, "AddAlternative", feature, new[] { combat }, new StatType[0], true);
            Action<BlueprintFeature> asSnap = feature => Ask(focusRules, "AddAlternative", feature, shots, stats, false);

            foreach (var kind in new[] { new { Name = "study", Source = study, Call = asStudy }, new { Name = "snap", Source = snap, Call = asSnap } })
            {
                BlueprintFeature clone = bare(kind.Source);
                // Another language, another internal name: neither is part of the contract.
                clone.name = "Traduit_" + kind.Name;
                typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetField("m_DisplayName", Any).SetValue(clone, new Kingmaker.Localization.LocalizedString());
                BlueprintComponent[] others = clone.ComponentsArray;
                JObject row = Refusal(kind.Name + " renamed", clone, () => kind.Call(clone), false);
                rows[kind.Name + "-renamed"] = row;
                Judge((int)row["alternatives"] == 1 && clone.ComponentsArray.Take(others.Length).SequenceEqual(others) && clone.ComponentsArray.Length == others.Length + 1, kind.Name + ": the alternative was not added once behind the rest");
                row = Refusal(kind.Name + " repeated", clone, () => kind.Call(clone), false);
                rows[kind.Name + "-repeated"] = row;
                Judge((int)row["alternatives"] == 1 && (bool)row["unchanged"], kind.Name + ": a second call changed the feat");
            }
            var broken = new Dictionary<string, KeyValuePair<BlueprintFeature, Action<BlueprintFeature>>>();
            Action<string, BlueprintFeature, Action<BlueprintFeature>> refuse = (name, feature, call) => broken[name] = new KeyValuePair<BlueprintFeature, Action<BlueprintFeature>>(feature, call);
            refuse("study-without-studied-combat", without(study, value => needs(value, combat)), asStudy);
            refuse("study-without-archetype-exclusion", without(study, value => value is PrerequisiteNoArchetype), asStudy);
            refuse("study-without-longbow", without(study, value => category(value, WeaponCategory.Longbow)), asStudy);
            refuse("study-with-optional-gate", optional(study, value => needs(value, combat)), asStudy);
            refuse("snap-without-dexterity", without(snap, value => value is PrerequisiteStatValue && ((PrerequisiteStatValue)value).Stat == StatType.Dexterity), asSnap);
            refuse("snap-without-base-attack", without(snap, value => value is PrerequisiteStatValue && ((PrerequisiteStatValue)value).Stat == StatType.BaseAttackBonus), asSnap);
            refuse("snap-without-point-blank-shot", without(snap, value => needs(value, shots[0])), asSnap);
            refuse("snap-without-rapid-shot", without(snap, value => needs(value, shots[1])), asSnap);
            refuse("snap-without-light-crossbow", without(snap, value => category(value, WeaponCategory.LightCrossbow)), asSnap);
            refuse("snap-with-optional-gate", optional(snap, value => value is PrerequisiteStatValue), asSnap);
            BlueprintFeature foreign = bare(study);
            var stranger = ScriptableObject.CreateInstance<PrerequisiteFeature>();
            stranger.Feature = shots[0];
            stranger.Group = Prerequisite.GroupType.Any;
            foreign.ComponentsArray = foreign.ComponentsArray.Concat(new BlueprintComponent[] { stranger }).ToArray();
            refuse("study-with-foreign-alternative", foreign, asStudy);
            foreach (var pair in broken) rows[pair.Key] = Refusal(pair.Key, pair.Value.Key, () => pair.Value.Value(pair.Value.Key), true);
            yield return null;

            // The feats' identity and their threat component.
            rows["feature-by-identity"] = Refusal("the right identity", snap, () => Ask(focusRules, "Feature", provider, "CallOfTheWild.NewFeats", "snap_shot", snap.AssetGuid), false);
            rows["feature-other-identity"] = Refusal("another identity", snap, () => Ask(focusRules, "Feature", provider, "CallOfTheWild.NewFeats", "snap_shot", improved.AssetGuid), true);
            rows["feature-missing"] = Refusal("a missing field", snap, () => Ask(focusRules, "Feature", provider, "CallOfTheWild.NewFeats", "snap_shot_of_old", null), true);
            Type threat = provider.GetType("CallOfTheWild.AooMechanics.AooWithRangedWeapon", true);
            rows["threat"] = Refusal("the live threat", snap, () => Ask(snapRules, "RequireThreat", snap, threat), false);
            BlueprintFeature noThreat = without(snap, value => value.GetType() == threat);
            rows["threat-missing"] = Refusal("no threat", noThreat, () => Ask(snapRules, "RequireThreat", noThreat, threat), true);
            foreach (string field in new[] { "weapon_categories", "required_feature" })
            {
                BlueprintFeature other = bare(snap);
                int index = Array.FindIndex(other.ComponentsArray, value => value.GetType() == threat);
                var changed = UnityEngine.Object.Instantiate(other.ComponentsArray[index]);
                threat.GetField(field, Any).SetValue(changed, field == "weapon_categories" ? (object)new[] { WeaponCategory.Longbow } : Root(WeaponSpecializationGuid));
                other.ComponentsArray[index] = changed;
                rows["threat-other-" + field] = Refusal("a threat with another " + field, other, () => Ask(snapRules, "RequireThreat", other, threat), true);
            }

            // Installed but switched off, and not installed at all.
            FieldInfo active = entry.GetType().GetFields(Any).Single(value => value.FieldType == typeof(bool) && value.Name.TrimStart('m', '_').Equals("Active", StringComparison.OrdinalIgnoreCase));
            Func<string, string> find = name =>
            {
                var arguments = new object[] { name, null };
                bool found = Product(finder).GetMethod("Find", Any).Invoke(null, arguments) != null;
                return arguments[1] + ":" + found;
            };
            var states = new JObject { ["on"] = find("CallOfTheWild"), ["absent"] = find("NoSuchMod") };
            rows["switched"] = states;
            BlueprintComponent[] snapBefore = snap.ComponentsArray, improvedBefore = improved.ComponentsArray, studyBefore = study.ComponentsArray;
            FieldInfo readyField = Product(snapRules).GetField("_ready", Any);
            object context = Product(focusRules).GetField("_context", Any).GetValue(null);
            active.SetValue(entry, false);
            try
            {
                states["off"] = find("CallOfTheWild");
                states["snapOff"] = (string)Ask(snapRules, "Apply");
                states["studyOff"] = (string)Ask(focusRules, "Apply", context);
            }
            finally { active.SetValue(entry, true); }
            Judge((string)states["on"] == "ready:True" && (string)states["absent"] == "absent:False" && (string)states["off"] == "provider-off:False" &&
                (string)states["snapOff"] == "provider-off" && (string)states["studyOff"] == "provider-off" && ReferenceEquals(snap.ComponentsArray, snapBefore) && ReferenceEquals(study.ComponentsArray, studyBefore),
                "a mod that is switched off is used: " + states.ToString(Newtonsoft.Json.Formatting.None));

            // The second of the two feats is wrong: the first one, already changed, gets its requirements back and nothing is patched.
            MethodInfo asks = threat.GetMethod("canMakeAoo", Any);
            var harmony = (Harmony12.HarmonyInstance)Member(context, "Harmony");
            Func<int> patches = () => harmony.GetPatchInfo(asks)?.Prefixes.Count ?? 0;
            var rollback = new JObject { ["readyBefore"] = (bool)readyField.GetValue(null), ["patchesBefore"] = patches() };
            rows["rollback"] = rollback;
            BlueprintComponent[] bareSnap = bare(snap).ComponentsArray, badImproved = without(improved, value => value is PrerequisiteStatValue).ComponentsArray;
            try
            {
                snap.ComponentsArray = bareSnap;
                improved.ComponentsArray = badImproved;
                rollback["status"] = (string)Ask(snapRules, "Apply");
                rollback["firstRestored"] = ReferenceEquals(snap.ComponentsArray, bareSnap);
                rollback["secondUntouched"] = ReferenceEquals(improved.ComponentsArray, badImproved);
                rollback["ready"] = (bool)readyField.GetValue(null);
                rollback["patchesAfter"] = patches();
            }
            finally
            {
                snap.ComponentsArray = snapBefore;
                improved.ComponentsArray = improvedBefore;
                readyField.SetValue(null, rollback["readyBefore"].Value<bool>());
            }
            Judge((bool)rollback["readyBefore"] && (string)rollback["status"] == "incompatible" && (bool)rollback["firstRestored"] && (bool)rollback["secondUntouched"] && !(bool)rollback["ready"] &&
                (int)rollback["patchesAfter"] == (int)rollback["patchesBefore"], "a refused Snap Shot leaves changes behind: " + rollback.ToString(Newtonsoft.Json.Formatting.None));
            yield return null;

            // Extra Discovery, in a private library of copies.
            var extra = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(ExtraDiscoveryGuid);
            var native = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NativeDiscoveryGuid);
            if (extra == null) { findings.Add("Tweak or Treat's Extra Discovery is missing"); yield break; }
            Func<string, BlueprintScriptableObject, BlueprintFeatureSelection, string> resolve = (name, found, parent) =>
            {
                var library = ScriptableObject.CreateInstance<LibraryScriptableObject>();
                if (library.BlueprintsByAssetId == null) typeof(LibraryScriptableObject).GetProperty("BlueprintsByAssetId", Any).SetValue(library, new Dictionary<string, BlueprintScriptableObject>(), null);
                if (found != null) library.BlueprintsByAssetId[ExtraDiscoveryGuid] = found;
                object answer = Ask("KingmakerGunslinger.GunChemist.GunChemistBlueprints", "ExtraDiscovery", library, parent);
                return answer == null ? "refused" : ReferenceEquals(answer, found) ? "accepted" : "another";
            };
            FieldInfo identity = typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any);
            Func<Action<BlueprintFeatureSelection>, BlueprintFeatureSelection> copy = change =>
            {
                var clone = UnityEngine.Object.Instantiate(extra);
                identity.SetValue(clone, ExtraDiscoveryGuid);
                clone.ComponentsArray = extra.ComponentsArray.ToArray();
                change(clone);
                return clone;
            };
            var openParent = UnityEngine.Object.Instantiate(native);
            openParent.IgnorePrerequisites = true;
            BlueprintFeatureSelection forOpenParent = copy(value => value.ComponentsArray = value.ComponentsArray.Select(component =>
            {
                if (!needs(component, native)) return component;
                var changed = (PrerequisiteFeature)UnityEngine.Object.Instantiate(component);
                changed.Feature = openParent;
                return changed;
            }).ToArray());
            var discovery = new JObject
            {
                ["live"] = resolve("live", extra, native),
                ["renamed"] = resolve("renamed", copy(value => value.name = "Autre"), native),
                ["absent"] = resolve("absent", null, native),
                ["other-identity"] = resolve("identity", copy(value => identity.SetValue(value, "00000000000000000000000000b1ac05")), native),
                ["other-type"] = resolve("other type", combat, native),
                ["ignores-prerequisites"] = resolve("ignores", copy(value => value.IgnorePrerequisites = true), native),
                ["parent-ignores-prerequisites"] = resolve("parent", forOpenParent, openParent),
                ["parent-optional"] = resolve("optional", copy(value => value.ComponentsArray = value.ComponentsArray.Select(component =>
                {
                    if (!needs(component, native)) return component;
                    var changed = (PrerequisiteFeature)UnityEngine.Object.Instantiate(component);
                    changed.Group = Prerequisite.GroupType.Any;
                    return changed;
                }).ToArray()), native),
                ["parent-missing"] = resolve("missing", copy(value => value.ComponentsArray = value.ComponentsArray.Where(component => !needs(component, native)).ToArray()), native)
            };
            rows["extra-discovery"] = discovery;

            // The publication itself, on copies of both lists: who is offered the discoveries and who is filtered.
            UnityModManagerNet.UnityModManager.ModEntry tweak = UnityModManagerNet.UnityModManager.modEntries.Single(value => value.Assembly != null && value.Assembly.GetName().Name == "TweakOrTreat");
            const string blueprints = "KingmakerGunslinger.GunChemist.GunChemistBlueprints";
            object owned = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var offered = new JObject();
            rows["extra-discovery-publication"] = offered;
            foreach (string state in new[] { "active", "switched-off", "other-identity" })
            {
                var parent = UnityEngine.Object.Instantiate(native);
                identity.SetValue(parent, NativeDiscoveryGuid);
                BlueprintFeatureSelection child = copy(value =>
                {
                    if (state == "other-identity") identity.SetValue(value, "00000000000000000000000000b1ac05");
                    value.ComponentsArray = value.ComponentsArray.Select(component =>
                    {
                        if (!needs(component, native)) return component;
                        var changed = (PrerequisiteFeature)UnityEngine.Object.Instantiate(component);
                        changed.Feature = parent;
                        return changed;
                    }).ToArray();
                });
                // As the provider left it, before any Gun Chemist discovery.
                var ours = new HashSet<BlueprintFeature>(((System.Collections.IDictionary)Member(owned, "ConversionFeatures")).Values.Cast<BlueprintFeature>()
                    .Concat(new[] { "ChemicalStability", "ExplodingBullet", "FastOrdnance" }.Select(name => (BlueprintFeature)Member(owned, name))));
                child.AllFeatures = child.AllFeatures.Where(value => !ours.Contains(value)).ToArray();
                child.Features = child.Features.Where(value => !ours.Contains(value)).ToArray();
                parent.AllFeatures = parent.AllFeatures.Where(value => !ours.Contains(value)).ToArray();
                parent.Features = parent.Features.Where(value => !ours.Contains(value)).ToArray();
                BlueprintFeature[] all = child.AllFeatures, some = child.Features;
                var library = ScriptableObject.CreateInstance<LibraryScriptableObject>();
                if (library.BlueprintsByAssetId == null) typeof(LibraryScriptableObject).GetProperty("BlueprintsByAssetId", Any).SetValue(library, new Dictionary<string, BlueprintScriptableObject>(), null);
                library.BlueprintsByAssetId[NativeDiscoveryGuid] = parent;
                library.BlueprintsByAssetId[ExtraDiscoveryGuid] = child;
                object set = typeof(object).GetMethod("MemberwiseClone", Any).Invoke(owned, null);
                var filtered = new HashSet<BlueprintFeatureSelection>();
                set.GetType().GetField("DiscoverySelections", Any).SetValue(set, filtered);
                FieldInfo journal = set.GetType().GetField("Registration", Any);
                journal.SetValue(set, Activator.CreateInstance(journal.FieldType, true));
                bool wasOn = (bool)active.GetValue(tweak);
                if (state == "switched-off") active.SetValue(tweak, false);
                try
                {
                    Ask(blueprints, "OfferDiscoveries", library, set, true);
                    // Registered again, as after another rebuild of the library.
                    Ask(blueprints, "OfferDiscoveries", library, set, true);
                }
                finally { active.SetValue(tweak, wasOn); }
                bool accepted = state == "active";
                var row = new JObject { ["wasOn"] = wasOn, ["listsUnchanged"] = ReferenceEquals(child.AllFeatures, all) && ReferenceEquals(child.Features, some), ["filtered"] = filtered.Contains(child),
                    ["offered"] = child.AllFeatures.Count(ours.Contains), ["offeredToo"] = child.Features.Count(ours.Contains), ["ordinaryList"] = parent.AllFeatures.Count(ours.Contains), ["ordinaryFiltered"] = filtered.Contains(parent), ["ours"] = ours.Count };
                offered[state] = row;
                Judge((bool)row["wasOn"] && (int)row["ordinaryList"] == ours.Count && (bool)row["ordinaryFiltered"] && (bool)row["filtered"] == accepted && (bool)row["listsUnchanged"] == !accepted &&
                    (int)row["offered"] == (accepted ? ours.Count : 0) && (int)row["offeredToo"] == (accepted ? ours.Count : 0), "Extra Discovery with a provider " + state + ": " + row.ToString(Newtonsoft.Json.Formatting.None));
            }
            foreach (JProperty answer in discovery.Properties())
                Judge((string)answer.Value == (answer.Name == "live" || answer.Name == "renamed" ? "accepted" : "refused"), "Extra Discovery, " + answer.Name + ": " + answer.Value);
        }
    }
}
