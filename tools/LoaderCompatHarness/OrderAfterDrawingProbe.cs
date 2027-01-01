using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "orderAfterDrawing": a Gunslinger in a real-time fight changes from a dagger to an early pistol with auto-use Reload
    /// Firearm and Rapid Reload (a move-action reload), and the player clicks an enemy once. Drawing costs the engine's own
    /// move action. The click, the draw and everything after it are the game's; only the d20 face is chosen.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class DrawCase
        {
            internal string Name, Then;
            /// <summary>Seconds of the draw's move action left at the click; null clicks in the frame of the weapon change.</summary>
            internal float? Left = 2.5f;
            internal bool Loaded, QuickDraw, NoStandard, AutoUse = true;
            internal int Rounds = 5, Reloads = 1, Shots = 1, Clicks = 1;
        }

        private static readonly DrawCase[] DrawCases =
        {
            new DrawCase { Name = "sameFrame", Left = null },
            new DrawCase { Name = "justDrawn" },
            new DrawCase { Name = "partway", Left = 1.2f },
            new DrawCase { Name = "afterwards", Left = 0f },
            new DrawCase { Name = "loaded", Loaded = true, Reloads = 0 },
            new DrawCase { Name = "quickDraw", QuickDraw = true },
            new DrawCase { Name = "twoClicks", Clicks = 2 },
            new DrawCase { Name = "noAmmunition", Rounds = 0, Reloads = 0, Shots = 0 },
            new DrawCase { Name = "autoUseOff", AutoUse = false, Reloads = 0, Shots = 0 },
            new DrawCase { Name = "stopped", Then = "stop", Reloads = 0, Shots = 0 },
            new DrawCase { Name = "targetDied", Then = "kill", Reloads = 0, Shots = 0 },
            new DrawCase { Name = "ammunitionLost", Then = "ammunition", Reloads = 0, Shots = 0 },
            new DrawCase { Name = "weaponChanged", Then = "weapon", Reloads = 0, Shots = 0 },
            new DrawCase { Name = "weaponPutAwayAndDrawnAgain", Then = "back", Reloads = 0, Shots = 0 },
            new DrawCase { Name = "sameFramePutAwayAndDrawnAgain", Left = null, Then = "back", Reloads = 0, Shots = 0 },
            new DrawCase { Name = "autoUseTurnedOff", Then = "autoUse", Reloads = 0, Shots = 0 },
            new DrawCase { Name = "otherTarget", Then = "other" }
        };

        private IEnumerator<object> OrderAfterDrawing()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["orderAfterDrawing"] = rows;
            List<UnitEntityData> thinking = Game.Instance.State.Units.Where(unit => unit != null && unit.IsBrainActive).ToList();
            if (DrawFault != null) { DrawWatch.Before = DrawState(); DrawWatch.AtFault = null; }
            using (tentacles.Hold("brains", () => Restore(thinking)))
            {
                SilenceOthers();
                // In turns the drawing takes the move action. The standard action may still pay for the reload; then no shot is left.
                var turnCases = new[] { new DrawCase { Name = "turnMoveSpent", Shots = 0 },
                    new DrawCase { Name = "turnNothingLeft", NoStandard = true, Reloads = 0, Shots = 0 } };
                string only;
                ids.TryGetValue("case", out only);
                DrawCase[] chosen = DrawCases.Concat(turnCases).Where(one => only == null || one.Name == only).ToArray();
                if (chosen.Length == 0) throw new ArgumentException("no case " + only);
                foreach (DrawCase item in DrawFault == null ? chosen :
                    new[] { new DrawCase { Name = "fault", Rounds = (int)DrawWatch.Before["ammunition"]["blackPowder"] + 3 } })
                {
                    DrawCase one = item;
                    bool inTurns = DrawFault != null || turnCases.Contains(one);
                    foreach (object wait in DrawStep(one.Name, rows, DrawOrder(one, from, to, rows, inTurns))) yield return wait;
                    Expect(rows[one.Name + "Fault"] == null, one.Name + ": " + rows[one.Name + "Fault"]);
                }
            }
            if (DrawFault == null) yield break;
            // Only a release that is made to fail gets here. The launch stops after this step, so the game is compared now.
            string[] left = DrawLeftBehind();
            throw new InvalidOperationException("control: " + (left.Length == 0 ? "everything else was given back" : string.Join("; ", left)));
        }

        /// <summary>Runs one case; a thrown case is recorded and the next still runs. A case that is abandoned while it waits is ended too.</summary>
        private static IEnumerable<object> DrawStep(string name, JObject rows, IEnumerable<object> body)
        {
            using (IEnumerator<object> steps = body.GetEnumerator())
                while (true)
                {
                    object current;
                    try
                    {
                        if (!steps.MoveNext()) yield break;
                        current = steps.Current;
                    }
                    catch (Exception exception)
                    {
                        rows[name + "Fault"] = exception.ToString();
                        yield break;
                    }
                    yield return current;
                }
        }

        /// <summary>What a step that is made to end badly leaves for the step after it.</summary>
        private static class DrawWatch
        {
            internal static JObject Before, AtFault;
            internal static string[] Spawned;
        }

        /// <summary>"timeout": the case waits without an end and the runner's time limit ends it. "release": giving back the turn mode reports a failure.</summary>
        private string DrawFault { get { string value; return ids.TryGetValue("fault", out value) ? value : null; } }

        /// <summary>What a case changes in the running game and must give back.</summary>
        private static JObject DrawState()
        {
            System.Reflection.FieldInfo listeners = typeof(Application).GetField("s_LogCallbackHandler", Any);
            if (listeners == null) throw new MissingFieldException("Application", "s_LogCallbackHandler");
            var log = (Delegate)listeners.GetValue(null);
            UnitEntityData[] units = Game.Instance.State.Units.Where(unit => unit != null).ToArray();
            return new JObject
            {
                ["turnBasedSetting"] = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue,
                ["turnBasedCombat"] = CombatController.IsInTurnBasedCombat(),
                ["partyInCombat"] = Game.Instance.Player.IsInCombat,
                ["ammunition"] = new AmmunitionScope().Counts(),
                ["logReaders"] = log == null ? 0 : log.GetInvocationList().Count(one => one.Target is ProductLogTap),
                ["units"] = new JArray(units.Select(unit => unit.UniqueId).Concat(Game.Instance.EntityCreator.CreationQueue
                    .Where(entry => entry.Entity != null).Select(entry => entry.Entity.UniqueId)).Distinct().Cast<object>().ToArray()),
                ["silenced"] = new JArray(units.Where(unit => !unit.IsBrainActive).Select(unit => unit.UniqueId).Cast<object>().ToArray())
            };
        }

        /// <summary>Everything that differs from before the fault. Guests of this area walk out by themselves, so only new units count.</summary>
        private string[] DrawLeftBehind()
        {
            JObject before = DrawWatch.Before, dirty = DrawWatch.AtFault, now = DrawState();
            Record["before"] = before;
            Record["atFault"] = dirty;
            Record["now"] = now;
            if (before == null || dirty == null) return new[] { "the fault was not reached" };
            string[] single = { "turnBasedSetting", "turnBasedCombat", "partyInCombat", "ammunition", "logReaders" }, many = { "units", "silenced" };
            Func<JObject, string, IEnumerable<string>> added = (state, kind) => state[kind].Select(id => (string)id).Except(before[kind].Select(id => (string)id));
            // A fault that changed nothing would prove nothing. The setting shows a change only where the game is played in real time.
            return single.Where(kind => JToken.DeepEquals(before[kind], dirty[kind]) && !(kind == "turnBasedSetting" && (bool)before[kind]))
                .Concat(many.Where(kind => !added(dirty, kind).Any())).Select(kind => kind + " had not changed at the fault")
                .Concat(single.Where(kind => !JToken.DeepEquals(before[kind], now[kind])).Select(kind => kind + " " + before[kind] + " -> " + now[kind]))
                .Concat(many.SelectMany(kind => added(now, kind).Select(id => kind + ": " + id)))
                .Concat(DrawWatch.Spawned.Where(id => Registrations(id).Count != 0).Select(id => "still registered: " + id)).ToArray();
        }

        /// <summary>The step after a case that the runner's time limit ended.</summary>
        private IEnumerator<object> OrderAfterDrawingLeft()
        {
            string[] left = DrawLeftBehind();
            Expect(left.Length == 0, string.Join("; ", left));
            yield break;
        }

        /// <summary>
        /// The game charges for drawing a weapon only once the character's hands follow the fight and no earlier change is still
        /// being shown (UnitViewHandsEquipment). A change before that is free and leaves nothing to wait for.
        /// </summary>
        private object HandsFollowTheFight(UnitEntityData actor)
        {
            var hands = actor.View.HandsEquipment;
            System.Reflection.FieldInfo changing = hands.GetType().GetField("m_IsAnimatingWeaponsChange", Any);
            if (changing == null) throw new MissingFieldException("UnitViewHandsEquipment", "m_IsAnimatingWeaponsChange");
            return Until("the hands to follow the fight", () => hands.InCombat && !(bool)changing.GetValue(hands), 20);
        }

        private static JObject DrawCommands(UnitEntityData actor)
        {
            Func<UnitCommand, JToken> show = command => command == null ? null : new JObject { ["type"] = command.GetType().Name,
                ["spell"] = (command as UnitUseAbility)?.Spell?.Blueprint?.name, ["started"] = command.IsStarted, ["finished"] = command.IsFinished };
            return new JObject { ["raw"] = new JArray(actor.Commands.Raw.Where(command => command != null).Select(show)),
                ["queue"] = new JArray(actor.Commands.Queue.Select(show)) };
        }

        private IEnumerable<object> DrawOrder(DrawCase item, Vector3 from, Vector3 to, JObject rows, bool inTurns)
        {
            var row = new JObject();
            rows[item.Name] = row;
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasTurnBased = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            game.IsPaused = true;
            UnitEntityData actor = DualWitness("OrderAfterDrawing", from, to, out UnitEntityData target, out ItemEntityWeapon pistol,
                out ItemEntityWeapon spare), other = null, main = game.Player.MainCharacter.Value;
            var dagger = new ItemEntityWeapon(PlainWeapon(Kingmaker.Enums.WeaponCategory.Dagger));
            var ammunition = new AmmunitionScope();
            ProductLogTap log = null;
            // Each is given back on its own, the last one first: one that fails is reported and keeps none of the others.
            using (tentacles.Hold("the two characters", () => ReleaseWitness(actor, target)))
            using (tentacles.Hold("the other target", () =>
            {
                if (other == null) return;
                observer.Units.Remove(other);
                RemoveWitness(other);
                spawned.Remove(other);
            }))
            using (tentacles.Hold("weapons", () =>
            {
                actor.Commands.InterruptAll(true);
                Kingmaker.Items.Slots.ItemSlot.IgnoreLock.Retain();
                try
                {
                    foreach (int set in new[] { 1, 0 })
                    {
                        actor.Body.CurrentHandEquipmentSetIndex = set;
                        if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                    }
                }
                finally { Kingmaker.Items.Slots.ItemSlot.IgnoreLock.Release(); }
                pistol.Dispose();
                dagger.Dispose();
            }))
            using (tentacles.Hold("turn-based mode", () =>
            {
                if (SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue != wasTurnBased)
                {
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasTurnBased;
                    controller.Activate();
                }
                if (DrawFault == "release") throw new InvalidOperationException("made to fail by the test");
            }))
            using (tentacles.Hold("fight", () =>
            {
                foreach (UnitEntityData unit in new[] { actor, target, other, main }.Where(unit => unit != null)) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
            }))
            using (tentacles.Hold("ammunition", ammunition.Dispose))
            using (tentacles.Hold("log reader", () => { if (log != null) log.Dispose(); }))
            using (tentacles.Hold("chosen roll", CancelNatural))
            {
                log = new ProductLogTap("[firearms]");
                actor.Body.SecondaryHand.RemoveItem(false);
                spare.Dispose();
                AddFeat(actor, RapidReloadPistolChoice);
                if (item.QuickDraw) AddFeat(actor, (ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ??
                    ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw)).AssetGuid);
                actor.Body.CurrentHandEquipmentSetIndex = 1;
                // Quick Draw makes drawing free, not putting another weapon away: that case starts with an empty hand.
                if (!item.QuickDraw) actor.Body.PrimaryHand.InsertItem(dagger);
                SetRounds(pistol, item.Loaded);
                PaperMode(actor, false);
                if (item.AutoUse) AutoUseReload(actor); else actor.AutoUseAbility = null;
                ammunition.Exactly(item.Rounds, item.Rounds, 0);
                if (item.Then == "other") other = Dummy(actor, Vector3.Lerp(from, to, 0.6f) + Vector3.Cross(to - from, Vector3.up).normalized * 2.5f);
                Fight(actor, target);
                if (other != null) Fight(actor, other);
                if (inTurns)
                {
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                    controller.Activate();
                    main.JoinCombat();
                    if (!target.Memory.Contains(main)) target.Memory.Add(main);
                    game.Player.UpdateIsInCombat();
                }
                yield return GameSeconds(0.6);
                yield return HandsFollowTheFight(actor);
                if (inTurns)
                {
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                    controller.Activate();
                    yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                    // The game's turn display sometimes never finishes scrolling to the first turn. Then turn mode is started again.
                    int restarts = 0;
                    for (; restarts < 3; restarts++)
                    {
                        float asked = Time.realtimeSinceStartup;
                        yield return Until("the turn display", () => !controller.WaitingForUI.Value && controller.CurrentTurn != null &&
                            controller.CurrentTurn.Status != TurnController.TurnStatus.Scrolling || Time.realtimeSinceStartup > asked + 15f, 30);
                        if (!controller.WaitingForUI.Value) break;
                        SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                        controller.Activate();
                        yield return ReachRealSeconds(2f);
                        SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                        controller.Activate();
                        yield return Until("turn-based combat again", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                    }
                    row["turnModeRestarts"] = restarts;
                    if (DrawFault != null)
                    {
                        DrawWatch.Spawned = new[] { actor.UniqueId, target.UniqueId };
                        DrawWatch.AtFault = DrawState();
                        // No end of its own: only the time limit of the runner's step ends this wait.
                        if (DrawFault == "timeout") yield return Until("the injected stall", () => false, 3600);
                        yield break;
                    }
                    foreach (object wait in WaitWitnessTurn(actor, controller, row, "turns")) yield return wait;
                    if (!WitnessTurnReady(actor, controller)) throw new InvalidOperationException("The character's turn did not come.");
                }
                else
                {
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    actor.CombatState.Cooldown.StandardAction = 0f;
                }
                yield return Until("the actor may act", () => actor.CombatState.CanActInCombat, 10);
                actor.Commands.InterruptAll(true);
                game.UI.SelectionManager.SelectUnit(actor.View, true, false, false);

                // The weapon change, then the click at the chosen point of its move action.
                float most = 0f;
                double changed = Now(), realChanged = Time.realtimeSinceStartup;
                actor.Body.CurrentHandEquipmentSetIndex = 0;
                if (inTurns)
                {
                    yield return Until("the draw to use the move action", () => actor.CombatState.Cooldown.MoveAction > 0f || Time.realtimeSinceStartup > realChanged + 8d, 20);
                    yield return ReachRealSeconds(1f);
                    // Only now, right before the click: the game soon ends a turn that has no action left.
                    if (item.NoStandard) actor.CombatState.Cooldown.StandardAction = 6f;
                    row["moveActionLeft"] = actor.HasMoveAction();
                    row["standardActionLeft"] = actor.HasStandardAction();
                }
                else if (item.Left != null)
                    yield return Until("the chosen point of the draw", () =>
                    {
                        float left = actor.CombatState.Cooldown.MoveAction;
                        most = Math.Max(most, left);
                        return (most > 0f || item.QuickDraw || Now() > changed + 4d) && left <= item.Left.Value && Now() > changed + 0.4d;
                    }, 30);
                row["drawCost"] = most;
                row["secondsLeftAtClick"] = actor.CombatState.Cooldown.MoveAction;
                row["holdsPistol"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, pistol);
                row["reloadAction"] = actor.AutoUseAbility == null ? null : actor.AutoUseAbility.ActionType.ToString();
                row["autoUseOfferedByGame"] = actor.GetAvailableAutoUseAbility() != null;
                JObject stock = ammunition.Counts();
                int before = observer.Shots.Count;
                QueueNatural(19);
                double clicked = Now(), realClicked = Time.realtimeSinceStartup;
                var clicks = new JArray();
                row["clicksHandled"] = clicks;
                for (int click = 0; click < item.Clicks; click++) clicks.Add(new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0));
                row["commandsAfterClick"] = DrawCommands(actor);
                if (item.Then != null)
                {
                    yield return GameSeconds(0.3);
                    row["reloadsBeforeChange"] = (int)stock["blackPowder"] - (int)ammunition.Counts()["blackPowder"];
                    if (item.Then == "stop") game.UI.SelectionManager.Stop();
                    if (item.Then == "ammunition") ammunition.Exactly(0, 0, 0);
                    if (item.Then == "weapon") actor.Body.CurrentHandEquipmentSetIndex = 1;
                    if (item.Then == "back")
                    {
                        row["switches"] = new JArray();
                        Action<string> note = when => ((JArray)row["switches"]).Add(new JObject { ["when"] = when, ["seconds"] = Math.Round(Now() - clicked, 2),
                            ["holdsPistol"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, pistol), ["inHand"] = actor.Body.PrimaryHand.MaybeItem?.Blueprint.name,
                            ["moveLeft"] = Math.Round(actor.CombatState.Cooldown.MoveAction, 2), ["pistol"] = FullState(pistol), ["commands"] = DrawCommands(actor) });
                        note("before");
                        actor.Body.CurrentHandEquipmentSetIndex = 1;
                        note("put away");
                        yield return GameSeconds(0.3);
                        note("before drawing it again");
                        actor.Body.CurrentHandEquipmentSetIndex = 0;
                        note("drawn again");
                    }
                    if (item.Then == "autoUse") actor.AutoUseAbility = null;
                    if (item.Then == "other") clicks.Add(new ClickUnitHandler().OnClick(other.View.gameObject, other.Position, 0));
                    if (item.Then == "kill")
                    {
                        target.Descriptor.State.Immortality.Release();
                        target.Descriptor.Damage = target.Descriptor.Stats.HitPoints.ModifiedValue + target.Descriptor.Stats.Constitution.ModifiedValue + 100;
                    }
                    if (item.Then == "ammunition") stock = ammunition.Counts();
                    row["commandsAfterChange"] = DrawCommands(actor);
                }
                var course = new JArray();
                row["course"] = course;
                string last = null;
                double? startedAt = null, reloadedAt = null, shotAt = null;
                yield return Until("the order to run its course", () =>
                {
                    double at = inTurns ? Time.realtimeSinceStartup - realClicked : Now() - clicked;
                    if (startedAt == null && actor.Commands.Raw.Any(command => command is UnitUseAbility && command.IsStarted)) startedAt = at;
                    if (reloadedAt == null && (int)stock["blackPowder"] - (int)ammunition.Counts()["blackPowder"] > 0) reloadedAt = at;
                    if (shotAt == null && observer.Shots.Count > before) shotAt = at;
                    string now = DrawCommands(actor).ToString(Newtonsoft.Json.Formatting.None);
                    if (now != last && course.Count < 30)
                    {
                        last = now;
                        course.Add(new JObject { ["seconds"] = Math.Round(at, 2), ["moveLeft"] = Math.Round(actor.CombatState.Cooldown.MoveAction, 2),
                            ["shots"] = observer.Shots.Count - before, ["commands"] = DrawCommands(actor) });
                    }
                    // Long enough for a late shot or a second reload to show.
                    return at > (inTurns ? 6d : 10d);
                }, 60);
                CancelNatural();
                row["reloadStartedSeconds"] = startedAt;
                row["reloadSeconds"] = reloadedAt;
                row["shotSeconds"] = shotAt;
                var shots = observer.Shots.Skip(before).Select(shot => shot.Key).ToArray();
                row["shots"] = new JArray(shots.Select(shot => new JObject { ["samePistol"] = ReferenceEquals(shot.Weapon, pistol),
                    ["target"] = ReferenceEquals(shot.Target, target) ? "clicked" : ReferenceEquals(shot.Target, other) ? "other" : "unknown" }));
                JObject after = ammunition.Counts();
                row["spent"] = new JObject { ["blackPowder"] = (int)stock["blackPowder"] - (int)after["blackPowder"],
                    ["leadBalls"] = (int)stock["leadBalls"] - (int)after["leadBalls"] };
                row["productLog"] = log.Lines;
                JudgeDrawOrder(item, row, inTurns);
                if (item.Then == "back")
                {
                    // The withdrawn order leaves the next one free.
                    row["pistolAfterWait"] = FullState(pistol);
                    int shotsBefore = observer.Shots.Count;
                    JObject stockBefore = ammunition.Counts();
                    QueueNatural(19);
                    new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                    double again = Now();
                    yield return Until("the new order to run its course", () => Now() > again + 10d, 60);
                    CancelNatural();
                    var fresh = new JObject { ["shots"] = observer.Shots.Count - shotsBefore,
                        ["samePistolAndTarget"] = observer.Shots.Skip(shotsBefore).All(shot => ReferenceEquals(shot.Key.Weapon, pistol) && ReferenceEquals(shot.Key.Target, target)),
                        ["blackPowder"] = (int)stockBefore["blackPowder"] - (int)ammunition.Counts()["blackPowder"],
                        ["leadBalls"] = (int)stockBefore["leadBalls"] - (int)ammunition.Counts()["leadBalls"] };
                    row["newClick"] = fresh;
                    Expect((int)fresh["shots"] == 1 && (bool)fresh["samePistolAndTarget"] && (int)fresh["blackPowder"] == 1 && (int)fresh["leadBalls"] == 1,
                        item.Name + ": a new click did not reload and fire once: " + fresh.ToString(Newtonsoft.Json.Formatting.None));
                }
            }
            game.IsPaused = false;
            yield return GameSeconds(0.3);
        }

        private void JudgeDrawOrder(DrawCase item, JObject row, bool inTurns)
        {
            Action<bool, string> check = (passed, text) => Expect(passed, item.Name + ": " + text);
            float left = (float)row["secondsLeftAtClick"];
            check((bool)row["holdsPistol"] && (bool)row["clicksHandled"][0], "the click did not reach a character holding the pistol");
            // Without an empty pistol or without ammunition there is no reload to price.
            if (item.AutoUse && !item.Loaded && item.Rounds > 0) check((string)row["reloadAction"] == "Move", "the reload is a " + row["reloadAction"] + " action, not a move action");
            // Without this the case would not have measured the moment it names.
            if (inTurns) check(Math.Abs(left - 3f) < 0.01f && (bool)row["standardActionLeft"] == !item.NoStandard && (bool)row["moveActionLeft"] == !item.NoStandard,
                "the draw did not take exactly the move action of the turn");
            else if (item.QuickDraw) check((float)row["drawCost"] == 0f, "Quick Draw still cost " + row["drawCost"]);
            else if (item.Left > 0f) check(left > 0.5f, "only " + left + " s of the draw were left at the click");
            var shots = (JArray)row["shots"];
            check(shots.Count == item.Shots, "expected " + item.Shots + " shots, saw " + shots.Count);
            check(shots.All(shot => (bool)shot["samePistol"] && (string)shot["target"] == (item.Then == "other" ? "other" : "clicked")), "a shot used another pistol or target");
            check((int)row["spent"]["blackPowder"] == item.Reloads && (int)row["spent"]["leadBalls"] == item.Reloads, "spent " +
                row["spent"].ToString(Newtonsoft.Json.Formatting.None) + ", expected " + item.Reloads + " of each");
            if (item.Then != null) check((int)row["reloadsBeforeChange"] == 0, "the reload was over before the change");
            JToken[] accepted = row["commandsAfterClick"]["raw"].Where(command => (string)command["spell"] == "KMG_ReloadTestMusket_Ability").ToArray();
            bool reloadOrdered = item.AutoUse && !item.Loaded && item.Rounds > 0 && !item.NoStandard;
            check(accepted.Length == (reloadOrdered ? 1 : 0), "the click left " + accepted.Length + " reloads waiting");
            if (item.Then != null) check(accepted.All(command => !(bool)command["started"]), "the reload had started before the change");
            if (item.Reloads == 0) check(row["reloadStartedSeconds"].Type == JTokenType.Null, "a reload started");
            else if (!inTurns) check(row["reloadStartedSeconds"].Type != JTokenType.Null && (double)row["reloadStartedSeconds"] >= left - 0.1f,
                "the reload started after " + row["reloadStartedSeconds"] + " s with " + left + " s of the draw left");
            // A click in the frame of the weapon change comes before the game charges for the draw; the others find the move action running down.
            if (reloadOrdered && !inTurns && !item.QuickDraw) check((bool)row["autoUseOfferedByGame"] == (left <= 0f), "the game " + ((bool)row["autoUseOfferedByGame"] ? "offered" : "did not offer") +
                " the reload at the click with " + left + " s of the draw left");
            if (item.Then == "back")
            {
                var switches = (JArray)row["switches"];
                check((bool)switches[0]["holdsPistol"] && !(bool)switches[1]["holdsPistol"] && !(bool)switches[2]["holdsPistol"] && (bool)switches[3]["holdsPistol"] &&
                    switches.All(one => (double)one["moveLeft"] > 0.3d), "the pistol was not put away and drawn again within the wait");
                check(new[] { 1, 3 }.All(at => switches[at]["commands"]["raw"].All(command => (bool)command["finished"])), "the waiting reload was not withdrawn when the pistol was put away");
                check(JToken.DeepEquals(switches[0]["pistol"], switches[3]["pistol"]), "the pistol changed");
            }
            // The wait is the engine's: no reload while the draw still runs.
            if (!inTurns && item.Reloads == 1 && row["reloadSeconds"].Type != JTokenType.Null)
                check((double)row["reloadSeconds"] >= left - 0.1f, "the reload came after " + row["reloadSeconds"] + " s with " + left + " s of the draw left");
        }
    }
}
