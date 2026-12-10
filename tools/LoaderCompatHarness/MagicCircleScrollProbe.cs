using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Common;
using Kingmaker.UI.Context;
using Kingmaker.UI.Group;
using Kingmaker.UI.Tooltip;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using InventorySlot = Kingmaker.UI.ServiceWindow.ItemSlot;
using InventoryWindow = Kingmaker.UI.ServiceWindow.Inventory;
using StashMenu = Kingmaker.UI.Context.ContextMenu;
using UiButton = UnityEngine.UI.Button;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// A player's report: a level-5 wizard whose book shows the grouped "Magic Circle against Alignment" cannot read a
    /// Scroll of Magic Circle against Evil ("Can't be used by this character") from the shared inventory or her belt.
    ///
    /// The script plays that case with ordinary party members (the engine's persistent-party unit, a character-creation
    /// doll, the level-up controller with real spell and skill choices; nobody is a cheater and nobody is handed a child
    /// spell) and with the desktop controls the player used:
    /// <list type="bullet">
    /// <item>the inventory: the reader is the inventory's character; the scroll's stash slot receives its own right-click
    /// (ContextMenuData.OnPointerUp), the menu that opens is read from its visible buttons, and "Use" (or "Copy to
    /// Spellbook") is clicked with a pointer click only when the menu shows that button enabled. The tooltip sentence is
    /// the one the tooltip prints for that character (UIUtilityTexts.GetCanDoText).</item>
    /// <item>the belt: the reader is selected as a player selects (with the selection event), the scroll goes into a quick
    /// slot, the action bar's quick-items group is opened through its header, and the group's own visible slot bound to
    /// that reader and scroll receives the pointer click. The bearer is then clicked with the selected ability
    /// (Game.SelectedAbilityHandler) while time runs. Nothing fills the group or clicks a slot model on the game's
    /// behalf: a group that does not show the slot, or a click that starts nothing, is a failed case.</item>
    /// </list>
    /// Readers: a wizard who learned only the grouped spell at level 5 and has no Use Magic Device ranks; a rogue with
    /// ordinary Use Magic Device ranks and no spellbook (every roll is recorded; a failed roll keeps the scroll and is
    /// retried); a fighter with neither, the negative control; a second wizard who copies a scroll into her book; a
    /// paladin for the restricted list; and, where the session requires it, Call of the Wild's Oracle. A native scroll
    /// from the wizard list is read by the same wizard on the same targets as the control. Every case states what it
    /// must show: the inventory character, the tooltip sentence, the offered action, the reader the game nominates, the
    /// item-sourced cast rule and its Use Magic Device check, the named circle on the intended bearer at caster level 5
    /// for 50 minutes, one scroll spent and unchanged spell slots. Anything else is a finding and fails the session.
    ///
    /// Everything the script puts into the game (cast observer, party members, items, silenced brains, the opened
    /// quick-items group) is given back by ReleaseMagicCircleScroll, which the probe's Release calls once however the
    /// step ends, including a step timeout while the script is waiting.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string OracleClassGuid = "32c02466b2364c8a906e6e4761175099";
        private const int ScrollUmdAttemptLimit = 14;

        /// <summary>Cast observers this harness still has subscribed, across probe instances (the residue script reads it).</summary>
        internal static int ScrollObserversLive;

        /// <summary>Units whose brains a scroll script switched off and has not switched back on.</summary>
        internal static int ScrollSilencedOutstanding;

        /// <summary>The party, remote, former-companion and cross-scene rosters as the last scroll script found them (the residue script compares).</summary>
        internal static string ScrollIntakeRosters;

        /// <summary>What the last scroll script had set up when it held for the pending-control interruption check (JSON; null when it did not).</summary>
        internal static string ScrollLastHold;

        /// <summary>The cleanup row of the last scroll script's release (JSON), for the residue script.</summary>
        internal static string ScrollLastRelease;

        private sealed class ScrollCircle
        {
            internal string Alignment;
            internal BlueprintAbility Spell, Delivery;
            internal BlueprintBuff Carrier, Recipient;
            internal BlueprintItemEquipmentUsable Scroll;
        }

        private sealed class MenuButton
        {
            internal string Text;
            internal UiButton Button;
        }

        /// <summary>Every cast rule the game resolves while the script runs: who cast what from which item, and the Use Magic Device check if one was rolled.</summary>
        private sealed class ScrollCastObserver : IGlobalRulebookHandler<RuleCastSpell>
        {
            public readonly JArray Casts = new JArray();

            public void OnEventAboutToTrigger(RuleCastSpell evt) { }

            public void OnEventDidTrigger(RuleCastSpell evt)
            {
                RuleSkillCheck check = evt.UseMagicDeviceCheck;
                Casts.Add(new JObject
                {
                    ["initiator"] = evt.Initiator == null ? null : evt.Initiator.CharacterName,
                    ["ability"] = evt.Spell.Blueprint.name,
                    ["abilityGuid"] = evt.Spell.Blueprint.AssetGuid,
                    ["sourceItem"] = evt.Spell.SourceItem == null ? null : evt.Spell.SourceItem.Blueprint.name,
                    ["deliveryOf"] = evt.Spell.StickyTouch == null ? null : evt.Spell.StickyTouch.Blueprint.name,
                    ["target"] = evt.SpellTarget == null || evt.SpellTarget.Unit == null ? null : evt.SpellTarget.Unit.CharacterName,
                    ["forced"] = evt.Context != null && evt.Context.IsForced,
                    ["useMagicDeviceRolled"] = check != null,
                    ["useMagicDevice"] = check == null ? null : new JObject
                    {
                        ["d20"] = (int)check.D20, ["skill"] = check.StatValue, ["bonus"] = check.Bonus.ModifiedValue,
                        ["total"] = check.BaseRollResult, ["dc"] = check.DC, ["passed"] = check.IsPassed
                    },
                    ["success"] = evt.Success,
                    ["gameSeconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 2)
                });
            }
        }

        private readonly List<UnitEntityData> scrollParty = new List<UnitEntityData>();
        private readonly List<ItemEntity> scrollItems = new List<ItemEntity>();
        private ScrollCastObserver scrollCasts;
        private bool scrollCastsSubscribed;
        private List<UnitEntityData> scrollSilenced;
        private ActionBarGroupElement scrollOpenedGroup;
        private JObject scrollRows;
        private bool scrollStarted, scrollReleased;
        private Kingmaker.UnitLogic.Commands.UnitMoveTo[] scrollWitnesses = new Kingmaker.UnitLogic.Commands.UnitMoveTo[0];
        private UnitEntityData scrollWitnessUnit;
        private Dictionary<UnitEntityData, List<ScrollProbeVerdicts.BuffObservation>> scrollIntakeBuffs;
        /// <summary>Blueprints of the buffs the probe's casts apply (the circles' and the control scroll's).</summary>
        private readonly HashSet<string> scrollProbeBuffBlueprints = new HashSet<string>();
        /// <summary>Changes to existing actors' effects that removing the probe's own buffs cannot undo; release reports them as a fault.</summary>
        private readonly List<string> scrollUnrestorable = new List<string>();
        /// <summary>Other actors' buffs as they were just before a control cast was dispatched, until that cast's own check has run.</summary>
        private Dictionary<UnitEntityData, List<ScrollProbeVerdicts.BuffObservation>> scrollPendingControl;
        /// <summary>Set for the pending-control interruption check: the control route records into it and waits once its cast is dispatched.</summary>
        private JObject scrollHoldAtPendingControl;
        /// <summary>
        /// The ally the pending-control check adds to the scene after intake. From the moment it is spawned it is owned
        /// by the scroll script's release alone (LateAllyLeaves) and is never entered in the generic list of spawned units.
        /// </summary>
        private UnitEntityData scrollLateAlly;
        private readonly Dictionary<object, string> scrollIdentities = new Dictionary<object, string>(new ByReference());

        private sealed class ByReference : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object left, object right) { return ReferenceEquals(left, right); }
            int IEqualityComparer<object>.GetHashCode(object value) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value); }
        }

        /// <summary>A stable name for one object instance within this run (buff instances, commands).</summary>
        private string Identity(object instance, string prefix)
        {
            if (instance == null) return "-";
            string id;
            if (!scrollIdentities.TryGetValue(instance, out id)) scrollIdentities[instance] = id = prefix + (scrollIdentities.Count + 1);
            return id;
        }

        /// <summary>Identities of the party, the remote and former companions, and every cross-scene entity, each sorted.</summary>
        private static JObject Rosters()
        {
            Player player = Game.Instance.Player;
            Func<IEnumerable<UnitReference>, JArray> ids = references => new JArray(references.Select(r => r.Value == null ? "<null>" : r.Value.UniqueId)
                .OrderBy(id => id, StringComparer.Ordinal).Cast<object>().ToArray());
            return new JObject
            {
                ["party"] = ids(player.PartyCharacters), ["remote"] = ids(player.RemoteCompanions), ["former"] = ids(player.ExCompanions),
                ["crossScene"] = new JArray(player.CrossSceneState.AllEntityData.Select(e => e.UniqueId).OrderBy(id => id, StringComparer.Ordinal).Cast<object>().ToArray())
            };
        }

        private static string RosterText() => Rosters().ToString(Newtonsoft.Json.Formatting.None);

        /// <summary>An actor's buffs by instance: blueprint, caster and absolute expiry of each.</summary>
        private List<ScrollProbeVerdicts.BuffObservation> BuffState(UnitEntityData unit)
        {
            return unit.Buffs.Enumerable.Select(buff =>
            {
                UnitEntityData caster = buff.Context == null ? null : buff.Context.MaybeCaster;
                return new ScrollProbeVerdicts.BuffObservation(Identity(buff, "b"), buff.Blueprint.AssetGuid, caster == null ? null : caster.UniqueId, buff.EndTime.Ticks,
                    buff.Blueprint.name + (caster == null ? string.Empty : " of " + caster.CharacterName));
            }).ToList();
        }

        /// <summary>The actors release reads and judges: those of the run's intake and those of a pending control cast's snapshot.</summary>
        private List<UnitEntityData> JudgedAtRelease()
        {
            return ScrollProbeVerdicts.ActorsJudgedAtRelease<UnitEntityData>(scrollIntakeBuffs == null ? null : scrollIntakeBuffs.Keys.ToList(),
                scrollPendingControl == null ? null : scrollPendingControl.Keys.ToList());
        }

        private string[] ProbeCasterIds()
        {
            return scrollParty.Where(member => member != null).Select(member => member.UniqueId).ToArray();
        }

        /// <summary>Cross-scene entities that were not there at intake, described.</summary>
        private static JArray CrossSceneNotAtIntake()
        {
            var intake = new HashSet<string>(((JArray)JObject.Parse(ScrollIntakeRosters ?? "{\"crossScene\":[]}")["crossScene"]).Select(id => (string)id));
            var rows = new JArray();
            foreach (Kingmaker.EntitySystem.EntityDataBase entity in Game.Instance.Player.CrossSceneState.AllEntityData.Where(e => !intake.Contains(e.UniqueId)))
            {
                var unit = entity as UnitEntityData;
                rows.Add(new JObject
                {
                    ["id"] = entity.UniqueId, ["type"] = entity.GetType().Name,
                    ["blueprint"] = unit == null || unit.Blueprint == null ? null : unit.Blueprint.name,
                    ["name"] = unit == null || unit.Descriptor == null ? null : unit.CharacterName,
                    ["isInGame"] = entity.IsInGame,
                    ["master"] = unit == null || unit.Descriptor == null || unit.Descriptor.Master.Value == null ? null : unit.Descriptor.Master.Value.CharacterName
                });
            }

            return rows;
        }

        private sealed class CommandState
        {
            internal List<string> Active, Queue;
            internal JObject Row() { return new JObject { ["activeSlots"] = new JArray(Active.Cast<object>().ToArray()), ["queue"] = new JArray(Queue.Cast<object>().ToArray()) }; }
        }

        /// <summary>An actor's commands, the active slots (one per command type, "-" when free) apart from the queue, in order.</summary>
        private CommandState CommandsOf(UnitEntityData unit)
        {
            Func<UnitCommand, string> named = CommandName;
            return new CommandState { Active = unit.Commands.Raw.Select(named).ToList(), Queue = unit.Commands.Queue.Select(named).ToList() };
        }

        /// <summary>Instance, kind and, for a move, its destination.</summary>
        private string CommandName(UnitCommand command)
        {
            if (command == null) return "-";
            var move = command as Kingmaker.UnitLogic.Commands.UnitMoveTo;
            string destination = move == null ? string.Empty : "@(" + move.Target.x.ToString("0.0", CultureInfo.InvariantCulture) + "," +
                move.Target.y.ToString("0.0", CultureInfo.InvariantCulture) + "," + move.Target.z.ToString("0.0", CultureInfo.InvariantCulture) + ")";
            return Identity(command, "c") + ":" + command.GetType().Name + destination;
        }

        private static bool Holds(JObject row, string name, IEnumerable<KeyValuePair<string, bool>> checks)
        {
            bool all = true;
            var listed = new JObject();
            foreach (KeyValuePair<string, bool> check in checks) { listed[check.Key] = check.Value; all &= check.Value; }
            row[name] = listed;
            return all;
        }

        private IEnumerator<object> MagicCircleScroll()
        {
            Game.Instance.IsPaused = true;
            scrollRows = new JObject();
            Record["magicCircleScroll"] = scrollRows;
            scrollStarted = true;
            scrollSilenced = new List<UnitEntityData>();
            scrollCasts = new ScrollCastObserver();
            EventBus.Subscribe(scrollCasts);
            scrollCastsSubscribed = true;
            ScrollObserversLive++;
            ScrollIntakeRosters = RosterText();
            ScrollLastHold = null;
            ScrollLastRelease = null;
            scrollRows["rostersAtIntake"] = Rosters();
            List<UnitEntityData> existing = Game.Instance.State.Units.Where(unit => unit != null && !spawned.Contains(unit)).Distinct().ToList();
            scrollIntakeBuffs = existing.ToDictionary(unit => unit, BuffState);
            List<UnitEntityData> toSilence = existing.Where(unit => unit.IsBrainActive).ToList();
            // Every existing actor's commands are read before the probe changes anything: active slots and queue apart.
            Dictionary<UnitEntityData, CommandState> atIntake = existing.ToDictionary(unit => unit, CommandsOf);
            var none = new string[0];
            var actors = new JObject
            {
                ["count"] = existing.Count, ["toSilence"] = toSilence.Count,
                ["activeCommandsAtIntake"] = atIntake.Values.Sum(state => state.Active.Count(command => command != "-")),
                ["queuedCommandsAtIntake"] = atIntake.Values.Sum(state => state.Queue.Count)
            };
            scrollRows["existingActors"] = actors;
            // Two witnesses: an existing actor outside the party whose movement slot is free receives two queued moves to
            // where it stands, one after the other. Each is entered as a queue entry by the engine's own queue insertion
            // (UnitCommands.AddToQueueInternal), never through AddToQueue, which runs a command at once when its slot is
            // free and clears the queue. The first then stands for an existing queued action while the second is set up.
            scrollWitnessUnit = toSilence.FirstOrDefault(unit => !Game.Instance.Player.Party.Contains(unit) && unit.Descriptor.State.CanAct &&
                unit.Commands.GetCommand(UnitCommand.CommandType.Move) == null);
            bool witnessed = false;
            if (scrollWitnessUnit != null)
            {
                MethodInfo enqueue = typeof(Kingmaker.UnitLogic.Commands.UnitCommands).GetMethod("AddToQueueInternal", Any);
                if (enqueue == null) throw new MissingMethodException("UnitCommands.AddToQueueInternal");
                var first = new Kingmaker.UnitLogic.Commands.UnitMoveTo(scrollWitnessUnit.Position, 0.3f);
                var second = new Kingmaker.UnitLogic.Commands.UnitMoveTo(scrollWitnessUnit.Position, 0.3f);
                scrollWitnesses = new[] { first, second };
                CommandState before = atIntake[scrollWitnessUnit];
                enqueue.Invoke(scrollWitnessUnit.Commands, new object[] { first, false });
                // Named once queued: the queue insertion gives the command its executor and destination.
                string firstName = CommandName(first);
                CommandState afterFirst = CommandsOf(scrollWitnessUnit);
                enqueue.Invoke(scrollWitnessUnit.Commands, new object[] { second, false });
                string secondName = CommandName(second);
                CommandState afterSecond = CommandsOf(scrollWitnessUnit);
                var witness = new JObject
                {
                    ["actor"] = scrollWitnessUnit.CharacterName, ["movementSlotFreeAtSetup"] = before.Active[(int)UnitCommand.CommandType.Move] == "-",
                    ["commands"] = "two queued moves to its own position, withdrawn before game time advances", ["atIntake"] = before.Row(), ["afterFirstWitness"] = afterFirst.Row(),
                    ["afterSecondWitness"] = afterSecond.Row()
                };
                actors["witness"] = witness;
                witnessed = Holds(witness, "firstWitnessSetup", ScrollProbeVerdicts.CommandsPreserved(before.Active, before.Queue, afterFirst.Active, afterFirst.Queue, new[] { firstName }));
                // The existing queued action (the first witness) across the second setup, with the movement slot free.
                witnessed &= Holds(witness, "existingQueuedActionAcrossSecondSetup",
                    ScrollProbeVerdicts.CommandsPreserved(afterFirst.Active, afterFirst.Queue, afterSecond.Active, afterSecond.Queue, new[] { secondName }));
                witnessed &= (bool)witness["movementSlotFreeAtSetup"];
            }

            Dictionary<UnitEntityData, CommandState> beforeSilencing = existing.ToDictionary(unit => unit, CommandsOf);
            // Each brain is recorded before it is switched off, so an interruption at any point can switch it back on.
            // Only the brain is switched off: no command of an existing actor is interrupted or removed.
            foreach (UnitEntityData unit in toSilence)
            {
                scrollSilenced.Add(unit);
                ScrollSilencedOutstanding++;
                unit.IsBrainActive = false;
            }

            var changedActors = new JArray();
            foreach (UnitEntityData unit in existing)
            {
                CommandState now = CommandsOf(unit), was = beforeSilencing[unit], intake = atIntake[unit];
                bool same = ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(was.Active, was.Queue, now.Active, now.Queue, none));
                // Every actor but the witness must also still hold exactly what it held at intake.
                if (!ReferenceEquals(unit, scrollWitnessUnit)) same &= ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(intake.Active, intake.Queue, now.Active, now.Queue, none));
                if (!same) changedActors.Add(unit.CharacterName);
            }

            scrollRows["silencedUnits"] = scrollSilenced.Count;
            actors["silenced"] = scrollSilenced.Count;
            actors["actorsWhoseCommandsChanged"] = changedActors;
            if (scrollWitnessUnit != null)
            {
                CommandState afterSilencing = CommandsOf(scrollWitnessUnit);
                ((JObject)actors["witness"])["afterSilencing"] = afterSilencing.Row();
                witnessed &= Holds((JObject)actors["witness"], "queueAcrossSilencing", ScrollProbeVerdicts.CommandsPreserved(beforeSilencing[scrollWitnessUnit].Active,
                    beforeSilencing[scrollWitnessUnit].Queue, afterSilencing.Active, afterSilencing.Queue, none));
            }

            // The witnesses' lifetime ends here, while the game is still paused: they are queue observations only and
            // must never run, or they would move the actor back to this spot after a move of its own.
            if (scrollWitnessUnit != null)
            {
                var witness = (JObject)actors["witness"];
                string[] names = scrollWitnesses.Select(command => CommandName(command)).ToArray();
                witness["gamePausedThroughoutTheObservation"] = Game.Instance.IsPaused;
                Vector3 stood = scrollWitnessUnit.Position;
                scrollWitnessUnit.Commands.InterruptAll(command => scrollWitnesses.Any(mine => ReferenceEquals(mine, command)));
                CommandState withdrawn = CommandsOf(scrollWitnessUnit), intake = atIntake[scrollWitnessUnit];
                witness["afterWitnessesWithdrawn"] = withdrawn.Row();
                witnessed &= Game.Instance.IsPaused;
                witnessed &= Holds(witness, "witnessesWithdrawnBeforeTimeAdvances", ScrollProbeVerdicts.WitnessesWithdrawn(intake.Active, intake.Queue, withdrawn.Active, withdrawn.Queue, names));
                // The exact comparison with intake belongs to the paused boundary above. Once time resumes the actor is
                // free to run commands of its own (a queued move may start, travel and finish), so the only things
                // required afterwards are that no witness is held and none ever started. The actor's commands and its
                // displacement are recorded as observations, not judged.
                yield return GameSeconds(0.5);
                CommandState resumed = CommandsOf(scrollWitnessUnit);
                bool started = scrollWitnesses.Any(command => command.IsStarted || command.IsFinished && command.Result == UnitCommand.ResultType.Success);
                witness["afterTimeResumed"] = resumed.Row();
                witness["metresMovedAfterTimeResumed"] = Math.Round((scrollWitnessUnit.Position - stood).magnitude, 2);
                witness["actorHadCommandsOfItsOwnAtIntake"] = intake.Active.Any(command => command != "-") || intake.Queue.Count != 0;
                witness["witnessesStartedOrFinished"] = started;
                witnessed &= Holds(witness, "noWitnessRanAfterTimeResumed", ScrollProbeVerdicts.WitnessesNeverRan(resumed.Active, resumed.Queue, names, started));
                Game.Instance.IsPaused = true;
            }

            actors["witnessQueuePreserved"] = witnessed;
            if (changedActors.Count != 0) findings.Add("magic circle scroll: setting up the witness or quieting the fixture changed existing actors' commands: " + string.Join(", ", changedActors.Select(n => (string)n).ToArray()));
            if (!witnessed) findings.Add("magic circle scroll: an existing actor's queued action was not shown to survive the witness setup and the quieting of the fixture, or the witnesses were not withdrawn before game time advanced (or no actor with a free movement slot was available)");
            foreach (object w in Round2Step("magicCircleScroll", scrollRows, () => MagicCircleScrollCases(scrollRows))) yield return w;
            if (scrollRows["magicCircleScrollFault"] != null) findings.Add("magic circle scroll: the cases faulted before they finished");
        }

        /// <summary>
        /// Gives back what the scroll script put into the game. Called by the probe's Release (verdict, fault, step
        /// timeout or run end), so a script suspended in a wait is cleaned up as well. Every part is attempted; any
        /// fault is thrown to the release report, which decides whether isolation was restored.
        /// </summary>
        private void ReleaseMagicCircleScroll()
        {
            if (!scrollStarted || scrollReleased) return;
            scrollReleased = true;
            var faults = new List<string>();
            Action<string, Action> attempt = (name, action) =>
            {
                try { action(); }
                catch (Exception exception) { faults.Add(name + ": " + exception.GetType().Name + ": " + exception.Message); }
            };
            attempt("cast observer", () =>
            {
                if (!scrollCastsSubscribed) return;
                EventBus.Unsubscribe(scrollCasts);
                scrollCastsSubscribed = false;
                ScrollObserversLive--;
            });
            // Surviving actors' buffs are read before cleanup takes anything away: a replacement by a probe caster is
            // still there to be seen, also when a cast was interrupted before its own check ran.
            Dictionary<UnitEntityData, List<ScrollProbeVerdicts.BuffObservation>> beforeCleanup = null;
            attempt("existing actors' effects before cleanup", () =>
            {
                // The actors of the run's intake and of a pending control cast's snapshot: an actor that entered the
                // scene after intake is known only from the latter.
                beforeCleanup = JudgedAtRelease().Where(unit => unit != null && unit.IsInState).ToDictionary(unit => unit, BuffState);
            });
            attempt("context menu", CloseStashMenu);
            attempt("inventory window", () =>
            {
                CloseServiceWindow();
                var tabs = Game.Instance.UI.ServiceWindow == null ? null : Game.Instance.UI.ServiceWindow.WindowTabs;
                if (tabs != null && tabs.IsShow) throw new InvalidOperationException("the service window is still shown after it was told to close");
            });
            // The pointer controller of the default and pause modes, addressed directly: while the inventory is open
            // the game is in its full-screen mode, where Game.ClickEventsController is null (a script interrupted
            // between a Use click and its cast's check is released in that state).
            attempt("pointer mode", () => Game.Instance.DefaultPointerController.ClearPointerMode());
            attempt("quick-items group", () =>
            {
                if (scrollOpenedGroup != null && scrollOpenedGroup.ToggleState) scrollOpenedGroup.OnClick();
                scrollOpenedGroup = null;
            });
            foreach (UnitEntityData unit in scrollParty.ToArray())
            {
                UnitEntityData member = unit;
                attempt("commands of " + member.CharacterName, () => member.Commands.InterruptAll(true));
                attempt("touch of " + member.CharacterName, () => member.Remove<UnitPartTouch>());
                attempt("belt of " + member.CharacterName, () =>
                {
                    foreach (UsableSlot slot in member.Body.QuickSlots)
                        if (slot.HasItem) slot.RemoveItem();
                });
            }

            // A circle's aura is an area effect of its own in the cross-scene state. Each one a probe character made is
            // ended and given the engine's own tick, which takes its recipients out and marks it for destruction.
            attempt("auras of probe characters", () =>
            {
                foreach (AreaEffectEntityData area in Game.Instance.State.AreaEffects.Concat(Game.Instance.Player.CrossSceneState.AllEntityData.OfType<AreaEffectEntityData>()).Distinct().ToList())
                {
                    if (area.Context == null || !(scrollParty.Contains(area.Context.MaybeCaster) || scrollParty.Contains(area.Context.MaybeOwner))) continue;
                    area.ForceEnd();
                    area.Tick();
                }
            });

            // Effects the probe's characters left on surviving actors (a circle's recipients, a control scroll's buff).
            attempt("effects on existing actors", () =>
            {
                foreach (UnitEntityData unit in Game.Instance.State.Units.Where(unit => unit != null && !scrollParty.Contains(unit)).ToList())
                    foreach (Buff buff in unit.Buffs.Enumerable.Where(buff => buff.Context != null && buff.Context.MaybeCaster != null && scrollParty.Contains(buff.Context.MaybeCaster)).ToArray())
                        buff.Remove();
                string[] left = Game.Instance.State.Units.Where(unit => unit != null && !scrollParty.Contains(unit))
                    .SelectMany(unit => unit.Buffs.Enumerable.Where(buff => buff.Context != null && buff.Context.MaybeCaster != null && scrollParty.Contains(buff.Context.MaybeCaster))
                        .Select(buff => unit.CharacterName + ":" + buff.Blueprint.name)).ToArray();
                if (left.Length != 0) throw new InvalidOperationException("still present: " + string.Join(", ", left));
            });

            // Each companion leaves the way a player's own character leaves for good: Player.DismissCompanion takes it
            // out of the party, remote and former rosters and marks it destroyed; the engine's destruction pass then
            // removes it from the cross-scene state (which disposes it). This is the companions' only disposal: they are
            // never entered in the probe's generic list of spawned units, whose release disposes each unit itself.
            foreach (UnitEntityData unit in scrollParty.ToArray())
            {
                UnitEntityData member = unit;
                attempt("dismissal of " + member.CharacterName, () =>
                {
                    member.Descriptor.State.CanRemoveFromParty = true;
                    Game.Instance.Player.DismissCompanion(member);
                });
            }

            // Names are read before the destruction pass disposes the units.
            Dictionary<UnitEntityData, string> names = scrollParty.Distinct().ToDictionary(member => member, member =>
            {
                try { return member.CharacterName; }
                catch (Exception) { return "a probe companion"; }
            });
            attempt("destruction of dismissed companions", () => Game.Instance.EntityDestroyer.Tick());
            foreach (UnitEntityData unit in scrollParty.ToArray())
            {
                UnitEntityData member = unit;
                attempt("registrations of " + names[member], () =>
                {
                    Player player = Game.Instance.Player;
                    var where = new List<string>();
                    if (player.PartyCharacters.Any(r => r.Value == member)) where.Add("party");
                    if (player.RemoteCompanions.Any(r => r.Value == member)) where.Add("remote companions");
                    if (player.ExCompanions.Any(r => r.Value == member)) where.Add("former companions");
                    if (player.CrossSceneState.AllEntityData.Contains(member) || member.HoldingState != null) where.Add("cross-scene state");
                    if (where.Count != 0) throw new InvalidOperationException("still registered in " + string.Join(", ", where.ToArray()));
                    if (spawned.Contains(member)) throw new InvalidOperationException("also handed to the probe's generic unit disposal");
                });
            }

            foreach (ItemEntity item in scrollItems.ToArray())
            {
                ItemEntity owned = item;
                attempt("item " + owned.Blueprint.name, () =>
                {
                    if (owned.Collection != null) owned.Collection.Remove(owned);
                    if (owned.Collection != null) throw new InvalidOperationException("still in a collection");
                });
            }

            attempt("selection", () =>
            {
                UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
                if (main != null && main.View != null) Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, true, false);
            });
            foreach (UnitEntityData unit in (scrollSilenced ?? new List<UnitEntityData>()).ToArray())
            {
                UnitEntityData silenced = unit;
                attempt("brain of a silenced unit", () =>
                {
                    silenced.IsBrainActive = true;
                    scrollSilenced.Remove(silenced);
                    ScrollSilencedOutstanding--;
                });
            }

            // The witnesses are withdrawn at setup, before game time advances. Should setup have been cut short, any
            // still held is withdrawn here, alone; the actor's other commands are left as they are.
            var witnessStates = new JArray();
            attempt("witness commands", () =>
            {
                Func<Kingmaker.UnitLogic.Commands.UnitMoveTo, bool> held = witness => scrollWitnessUnit.Commands.Raw.Contains(witness) || scrollWitnessUnit.Commands.Queue.Contains(witness);
                foreach (Kingmaker.UnitLogic.Commands.UnitMoveTo witness in scrollWitnesses)
                    witnessStates.Add(scrollWitnessUnit != null && scrollWitnessUnit.IsInState && held(witness) ? "unfinished" :
                        witness.IsStarted ? "ran: " + witness.Result : "withdrawn at setup before game time advanced; never ran");
                if (scrollWitnessUnit == null || !scrollWitnessUnit.IsInState || !scrollWitnesses.Any(held)) return;
                Func<UnitCommand, bool> ours = command => scrollWitnesses.Any(witness => ReferenceEquals(witness, command));
                UnitCommand[] activeOthers = scrollWitnessUnit.Commands.Raw.Where(command => command != null && !ours(command)).ToArray();
                UnitCommand[] queuedOthers = scrollWitnessUnit.Commands.Queue.Where(command => !ours(command)).ToArray();
                scrollWitnessUnit.Commands.InterruptAll(ours);
                if (scrollWitnesses.Any(held)) throw new InvalidOperationException("a witness command of the probe is still held by " + scrollWitnessUnit.CharacterName);
                if (!scrollWitnessUnit.Commands.Raw.Where(command => command != null).SequenceEqual(activeOthers) || !scrollWitnessUnit.Commands.Queue.SequenceEqual(queuedOthers))
                    throw new InvalidOperationException("withdrawing the witness commands changed other commands of " + scrollWitnessUnit.CharacterName);
                for (int index = 0; index < witnessStates.Count; index++)
                    if ((string)witnessStates[index] == "unfinished") witnessStates[index] = "still held when the script ended; withdrawn, the actor's other commands unchanged";
            });

            // Existing actors' buffs against intake, by instance. Whatever a probe cast changed and could not be undone
            // (during the control casts or over the run) is a fault; the scene's own changes are listed.
            var sceneOwn = new JArray();
            JArray firstSeenBeforeTheControl = new JArray(), probeEffectsBeforeCleanup = new JArray();
            int judged = 0;
            attempt("existing actors' effects against intake", () =>
            {
                var unrestorable = new List<string>(scrollUnrestorable);
                string[] casters = ProbeCasterIds();
                if (beforeCleanup == null) throw new InvalidOperationException("existing actors' effects could not be read before cleanup");
                // Every surviving actor with a baseline is judged: against intake if it was there then, and against
                // the snapshot of a control cast that was dispatched and whose own check never ran if it is in that
                // snapshot. The probe's own characters are gone by now and are not judged.
                var actors = new List<ScrollProbeVerdicts.ReleaseActor>();
                foreach (UnitEntityData unit in JudgedAtRelease())
                {
                    if (unit == null) continue;
                    bool survives = unit.IsInState && !scrollParty.Contains(unit);
                    List<ScrollProbeVerdicts.BuffObservation> intake = null, control = null, earlier;
                    if (scrollIntakeBuffs != null) scrollIntakeBuffs.TryGetValue(unit, out intake);
                    if (scrollPendingControl != null) scrollPendingControl.TryGetValue(unit, out control);
                    beforeCleanup.TryGetValue(unit, out earlier);
                    var actor = new ScrollProbeVerdicts.ReleaseActor
                    {
                        Name = survives ? unit.CharacterName : "an actor no longer in the scene", Survives = survives, AtIntake = intake, BeforePendingControl = control,
                        BeforeCleanup = earlier, AfterCleanup = survives ? BuffState(unit) : null
                    };
                    actors.Add(actor);
                    if (!survives) continue;
                    judged++;
                    if (intake == null) firstSeenBeforeTheControl.Add(actor.Name);
                    else
                        foreach (string change in ScrollProbeVerdicts.BuffChanges(intake, actor.AfterCleanup, casters, scrollProbeBuffBlueprints).SceneOwn) sceneOwn.Add(actor.Name + ": " + change);
                    foreach (ScrollProbeVerdicts.BuffObservation buff in earlier ?? new List<ScrollProbeVerdicts.BuffObservation>())
                        if (buff.Caster != null && casters.Contains(buff.Caster)) probeEffectsBeforeCleanup.Add(actor.Name + ": " + buff.Name);
                }

                unrestorable.AddRange(ScrollProbeVerdicts.ReleaseIsolationFaults(actors, casters, scrollProbeBuffBlueprints));
                if (unrestorable.Count != 0) throw new InvalidOperationException("the probe's casts changed existing actors' effects: " + string.Join("; ", unrestorable.Distinct().ToArray()));
            });

            // The late ally of the pending-control check has served as a surviving actor for the comparison above. It
            // now leaves through its one teardown path and must be gone by identity.
            JObject lateAllyRow = null;
            attempt("late ally", () => lateAllyRow = LateAllyLeaves(firstSeenBeforeTheControl));
            string rostersNow = null;
            attempt("party, remote, former and cross-scene rosters", () =>
            {
                rostersNow = RosterText();
                if (rostersNow != ScrollIntakeRosters)
                    throw new InvalidOperationException("the rosters differ from intake: " + rostersNow + "; not at intake: " + CrossSceneNotAtIntake().ToString(Newtonsoft.Json.Formatting.None));
            });
            var cleanup = new JObject
            {
                ["faults"] = new JArray(faults.Cast<object>().ToArray()),
                ["partyAfter"] = new JArray(Game.Instance.Player.Party.Select(u => (object)u.CharacterName).ToArray()),
                ["remainingProbeItems"] = scrollItems.Count(item => item.Collection != null),
                ["observersLive"] = ScrollObserversLive, ["silencedOutstanding"] = ScrollSilencedOutstanding,
                ["rostersEqualIntake"] = rostersNow != null && rostersNow == ScrollIntakeRosters,
                ["sceneOwnBuffChangesOverTheRun"] = sceneOwn,
                ["existingActorsReadBeforeCleanup"] = beforeCleanup == null ? 0 : beforeCleanup.Count,
                ["survivingActorsJudged"] = judged,
                ["controlCastPendingAtRelease"] = scrollPendingControl != null,
                ["survivingActorsFirstSeenInThePendingControlSnapshot"] = firstSeenBeforeTheControl,
                ["probeEffectsOnSurvivingActorsBeforeCleanup"] = probeEffectsBeforeCleanup,
                ["lateAlly"] = lateAllyRow,
                ["witnessCommands"] = witnessStates,
                ["companionDisposal"] = scrollParty.Count + " through Player.DismissCompanion and the engine's destruction pass; " +
                    scrollParty.Count(member => spawned.Contains(member)) + " also in the generic unit disposal"
            };
            ScrollLastRelease = cleanup.ToString(Newtonsoft.Json.Formatting.None);
            if (scrollRows != null)
            {
                scrollRows["castRules"] = scrollCasts.Casts;
                scrollRows["cleanup"] = cleanup;
            }

            scrollParty.Clear();
            scrollItems.Clear();
            if (faults.Count != 0) throw new InvalidOperationException(string.Join("; ", faults.ToArray()));
        }

        /// <summary>Where an entity with this identity is still registered: the game's unit registry, the area's scene entities, the cross-scene state, the creation queue.</summary>
        private static List<string> LateAllyRegistrations(string id)
        {
            Game game = Game.Instance;
            var where = new List<string>();
            if (game.State.Units.Any(unit => unit != null && unit.UniqueId == id)) where.Add("the game's unit registry");
            if (game.State.LoadedAreaState != null && new[] { game.State.LoadedAreaState.MainState }.Concat(game.State.LoadedAreaState.GetAdditionalSceneStates())
                .Any(scene => scene != null && scene.AllEntityData.Any(entity => entity.UniqueId == id)))
                where.Add("the area's scene entities");
            if (game.Player.CrossSceneState.AllEntityData.Any(entity => entity.UniqueId == id)) where.Add("the cross-scene state");
            var queue = CreationQueueField == null ? null : CreationQueueField.GetValue(game.EntityCreator) as System.Collections.IList;
            if (queue != null)
                foreach (object entry in queue)
                {
                    FieldInfo entity = entry == null ? null : entry.GetType().GetField("Entity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    var queued = entity == null ? null : entity.GetValue(entry) as Kingmaker.EntitySystem.EntityDataBase;
                    if (queued != null && queued.UniqueId == id) where.Add("the entity-creation queue");
                }

            return where;
        }

        /// <summary>
        /// The late ally's one teardown. An ally the engine has added to the scene is destroyed and the engine's
        /// destruction pass removes it from its scene and from the unit registry; one still waiting in the creation
        /// queue is taken out of the queue and disposed (RemoveWitness has both paths). A unit that is only disposed
        /// stays registered without a view, and the engine's select-all then fails on it. Afterwards the ally's
        /// identity must be registered nowhere.
        /// </summary>
        private JObject LateAllyLeaves(JArray judgedOnlyAgainstThePendingSnapshot)
        {
            if (scrollLateAlly == null) return null;
            UnitEntityData late = scrollLateAlly;
            string id = late.UniqueId, name = late.IsInState ? late.CharacterName : "Scroll Late Ally";
            bool inScene = late.IsInState;
            List<string> before = LateAllyRegistrations(id);
            if (spawned.Contains(late)) throw new InvalidOperationException("the late ally is also in the probe's generic unit disposal");
            RemoveWitness(late);
            scrollLateAlly = null;
            List<string> after = LateAllyRegistrations(id);
            var row = new JObject
            {
                ["id"] = id, ["name"] = name, ["inSceneWhenReleaseBegan"] = inScene,
                ["judgedBeforeRemoval"] = judgedOnlyAgainstThePendingSnapshot.Any(judged => (string)judged == name),
                ["registeredBeforeRemoval"] = new JArray(before.Cast<object>().ToArray()),
                ["removedThrough"] = inScene ? "UnitEntityData.Destroy and the engine's destruction pass" : "the creation queue, then Dispose",
                ["registeredAfterRemoval"] = new JArray(after.Cast<object>().ToArray()),
                ["alsoInGenericUnitDisposal"] = false
            };
            if (after.Count != 0) throw new InvalidOperationException("the late ally " + id + " is still registered in " + string.Join(", ", after.ToArray()));
            return row;
        }

        /// <summary>
        /// After an interrupted scroll script: nothing of it may be left. Run as its own step in the same launch.
        /// </summary>
        private IEnumerator<object> MagicCircleScrollResidue()
        {
            Game game = Game.Instance;
            var row = new JObject();
            Record["magicCircleScrollResidue"] = row;
            // A service window the release told to close hides its inventory page when its closing animation ends, some
            // frames later. The page is read after that; one still shown five seconds on is residue.
            float began = Time.realtimeSinceStartup;
            yield return Until("the closing animation of a window the release closed", () =>
            {
                InventoryWindow closing = UnityEngine.Object.FindObjectOfType<InventoryWindow>();
                return closing == null || !closing.IsShow || Time.realtimeSinceStartup > began + 5f;
            }, 10);
            row["secondsWaitedForAClosingWindow"] = Math.Round(Time.realtimeSinceStartup - began, 2);
            string[] party = game.Player.Party.Select(u => u.CharacterName).ToArray();
            // Probe characters anywhere: in the loaded scene or in the cross-scene state, in game or not.
            string[] probeUnits = game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>())
                .Where(u => u != null && u.Descriptor != null && (u.Descriptor.CustomName ?? string.Empty).StartsWith("Scroll ", StringComparison.Ordinal))
                .Select(u => u.CharacterName).Distinct().ToArray();
            string rosters = RosterText();
            var sets = ProductStatic("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", "MagicCircles") as Array;
            int scrolls = 0;
            foreach (object set in sets ?? new object[0]) scrolls += Held((BlueprintItemEquipmentUsable)Member(set, "Scroll"));
            int beltScrolls = game.Player.Party.Sum(u => u.Body.QuickSlots.Count(slot => slot.HasItem && slot.Item.Blueprint.name.StartsWith("KMG_MagicCircle", StringComparison.Ordinal)));
            row["observersLive"] = ScrollObserversLive;
            row["silencedOutstanding"] = ScrollSilencedOutstanding;
            row["party"] = new JArray(party.Cast<object>().ToArray());
            row["probeUnitsRegistered"] = new JArray(probeUnits.Cast<object>().ToArray());
            // The engine's select-all walks every directly controllable unit of the registry and reads its view; a unit
            // left registered without a view makes it throw (the party's companion-removed callbacks call it one frame
            // after a dismissal). Both are read here, after those callbacks have run.
            string[] withoutView = game.State.Units.Where(u => u != null && u.IsDirectlyControllable && u.View == null).Select(u => u.UniqueId).ToArray();
            row["controllableUnitsRegisteredWithoutAView"] = new JArray(withoutView.Cast<object>().ToArray());
            string selectAll = "completed";
            try { game.UI.SelectionManager.SelectAll(); }
            catch (Exception exception) { selectAll = exception.GetType().Name + ": " + exception.Message; }
            row["partySelectAllAfterCleanup"] = selectAll;
            row["selectedAfterSelectAll"] = new JArray(game.UI.SelectionManager.SelectedUnits.Select(u => (object)u.CharacterName).ToArray());
            if (withoutView.Length != 0) findings.Add("magic circle scroll residue: " + withoutView.Length + " controllable unit(s) are registered without a view");
            if (selectAll != "completed") findings.Add("magic circle scroll residue: the party's select-all fails after cleanup: " + selectAll);
            row["rosters"] = Rosters();
            row["rostersEqualIntake"] = rosters == ScrollIntakeRosters;
            if (rosters != ScrollIntakeRosters) findings.Add("magic circle scroll residue: the party, remote, former or cross-scene rosters differ from the interrupted script's intake");
            row["circleScrollsHeld"] = scrolls;
            row["circleScrollsOnBelts"] = beltScrolls;
            InventoryWindow inventory = UnityEngine.Object.FindObjectOfType<InventoryWindow>();
            row["inventoryShown"] = inventory != null && inventory.IsShow;
            row["abilitySelected"] = game.SelectedAbilityHandler.Ability != null;
            if (ScrollObserversLive != 0) findings.Add("magic circle scroll residue: " + ScrollObserversLive + " cast observer(s) still subscribed");
            if (ScrollSilencedOutstanding != 0) findings.Add("magic circle scroll residue: " + ScrollSilencedOutstanding + " silenced brain(s) not restored");
            if (party.Any(name => name.StartsWith("Scroll ", StringComparison.Ordinal)) || probeUnits.Length != 0) findings.Add("magic circle scroll residue: probe party members remain");
            if (scrolls != 0 || beltScrolls != 0) findings.Add("magic circle scroll residue: probe scrolls remain");
            if (inventory != null && inventory.IsShow) findings.Add("magic circle scroll residue: the inventory window is still open");
            if (game.SelectedAbilityHandler.Ability != null) findings.Add("magic circle scroll residue: an ability is still selected");
            // What the interrupted script had set up when it held, and what its release reported.
            JObject hold = ScrollLastHold == null ? null : JObject.Parse(ScrollLastHold), release = ScrollLastRelease == null ? null : JObject.Parse(ScrollLastRelease);
            row["interruptedScriptsHold"] = hold;
            row["interruptedScriptsRelease"] = release;
            string require;
            if (ids.TryGetValue("requirePendingControl", out require) && require == "true")
            {
                // This session is the pending-control case only if the script got that far before its step ended.
                Func<JToken, bool> yes = token => token != null && token.Type == JTokenType.Boolean && (bool)token;
                Func<JToken, int> count = token => token is JArray ? ((JArray)token).Count : -1;
                JObject late = hold == null ? null : hold["lateAlly"] as JObject;
                var required = new JObject
                {
                    ["holdReachedWithTheControlDispatched"] = hold != null && yes(hold["reached"]) && yes(hold["useClicked"]) && yes(hold["controlEffectOnTheReader"]) &&
                        yes(hold["snapshotAwaitsTheCastsOwnCheck"]),
                    ["lateAllyAbsentAtIntakeWithItsOwnEffect"] = late != null && yes(late["inScene"]) && !yes(late["inTheRunsIntake"]) && yes(late["carriesOwnEffect"]),
                    ["earlierProbeEffectOnLateAllyAndRetainedMember"] = late != null && yes(late["carriesEarlierProbeEffect"]) && yes(hold["retainedPartyMemberCarriesEarlierProbeEffect"]),
                    ["releaseRanWithTheControlPending"] = release != null && yes(release["controlCastPendingAtRelease"]),
                    ["releaseJudgedTheLateAlly"] = release != null && late != null &&
                        (release["survivingActorsFirstSeenInThePendingControlSnapshot"] as JArray ?? new JArray()).Any(name => (string)name == (string)late["name"]),
                    // The same identity: in the area for the comparison, judged, then removed by release and registered nowhere now.
                    ["lateAllyRemovedByReleaseAfterItWasJudged"] = release != null && late != null && release["lateAlly"] is JObject &&
                        (string)release["lateAlly"]["id"] == (string)late["id"] && yes(late["inTheAreasEntities"]) && yes(release["lateAlly"]["judgedBeforeRemoval"]) &&
                        count(release["lateAlly"]["registeredBeforeRemoval"]) > 0 && count(release["lateAlly"]["registeredAfterRemoval"]) == 0,
                    ["lateAllyRegisteredNowhereNow"] = late != null && LateAllyRegistrations((string)late["id"]).Count == 0,
                    ["releaseSawTheEarlierProbeEffectsBeforeCleanup"] = release != null && count(release["probeEffectsOnSurvivingActorsBeforeCleanup"]) >= 2,
                    ["releaseReportedNoFault"] = release != null && count(release["faults"]) == 0,
                    ["rostersEqualIntakeAtRelease"] = release != null && yes(release["rostersEqualIntake"])
                };
                row["pendingControlCase"] = required;
                foreach (KeyValuePair<string, JToken> check in required)
                    if (!(bool)check.Value) findings.Add("magic circle scroll residue: the pending-control interruption case does not hold: " + check.Key);
            }

            yield break;
        }

        private static void CloseServiceWindow()
        {
            var tabs = Game.Instance.UI.ServiceWindow == null ? null : Game.Instance.UI.ServiceWindow.WindowTabs;
            if (tabs != null && tabs.IsShow) tabs.ToggleShow();
        }

        private static void CloseStashMenu()
        {
            if (ContextMenuCanvas.Instance == null) return;
            foreach (StashMenu menu in ContextMenuCanvas.Instance.GetComponentsInChildren<StashMenu>(true))
                if (menu != null && menu.IsVisible) menu.Hide();
        }

        /// <summary>Selects a unit as a player's click does: single selection, with the selection event the HUD listens to.</summary>
        private static void SelectAsPlayer(UnitEntityData unit)
        {
            Game.Instance.UI.SelectionManager.SelectUnit(unit.View, true, true, false);
        }

        private static bool PointerClick(GameObject target)
        {
            var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            return ExecuteEvents.Execute(target, click, ExecuteEvents.pointerClickHandler);
        }

        // ---- the cases ----

        private IEnumerable<object> MagicCircleScrollCases(JObject rows)
        {
            Game game = Game.Instance;
            UnitEntityData main = game.Player.MainCharacter.Value;
            object publication = ProductStatic("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", "MagicCirclePublication");
            var sets = ProductStatic("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", "MagicCircles") as Array;
            var family = ProductStatic("KingmakerGunslinger.Blueprints.MagicCircleBlueprints", "Family") as BlueprintAbility;
            rows["environment"] = new JObject
            {
                ["area"] = game.CurrentlyLoadedArea == null ? null : game.CurrentlyLoadedArea.name,
                ["areaGuid"] = game.CurrentlyLoadedArea == null ? null : game.CurrentlyLoadedArea.AssetGuid,
                ["isCapital"] = game.CurrentlyLoadedArea != null && game.CurrentlyLoadedArea.IsCapital,
                ["partyInCombat"] = game.Player.IsInCombat,
                ["gameMode"] = game.CurrentMode.ToString(),
                ["serviceCaster"] = game.State.LoadedAreaState.ServiceCaster.Value == null ? null : game.State.LoadedAreaState.ServiceCaster.Value.CharacterName,
                ["magicCirclePublicationLive"] = publication != null,
                ["magicCircleSets"] = sets == null ? 0 : sets.Length,
                ["familyGuid"] = family == null ? null : family.AssetGuid,
                ["partyAtStart"] = new JArray(game.Player.Party.Select(u => (object)u.CharacterName).ToArray())
            };
            if (MagicCircleConditions.Registered.Count != 0) rows["foreignNamedAbilities"] = MagicCircleConditions.Describe();
            if (sets == null || sets.Length != 4 || family == null)
            {
                findings.Add("magic circle scroll: the product registered no Magic Circle family (four circles and the grouped spell are needed)");
                yield break;
            }

            var circles = new Dictionary<string, ScrollCircle>(StringComparer.Ordinal);
            foreach (object set in sets)
            {
                var circle = new ScrollCircle
                {
                    Alignment = (string)Member(set, "Alignment"), Spell = (BlueprintAbility)Member(set, "Spell"),
                    Delivery = (BlueprintAbility)Member(set, "Delivery"), Carrier = (BlueprintBuff)Member(set, "Carrier"),
                    Recipient = (BlueprintBuff)Member(set, "Recipient"), Scroll = (BlueprintItemEquipmentUsable)Member(set, "Scroll")
                };
                circles[circle.Alignment] = circle;
                if (circle.Carrier != null) scrollProbeBuffBlueprints.Add(circle.Carrier.AssetGuid);
                if (circle.Recipient != null) scrollProbeBuffBlueprints.Add(circle.Recipient.AssetGuid);
            }

            rows["scrolls"] = new JArray(circles.Values.Select(c => (object)new JObject
            {
                ["alignment"] = c.Alignment, ["scroll"] = c.Scroll.AssetGuid, ["scrollName"] = c.Scroll.Name, ["type"] = c.Scroll.Type.ToString(),
                ["itemAbility"] = c.Scroll.Ability == null ? null : c.Scroll.Ability.name, ["itemAbilityGuid"] = c.Scroll.Ability == null ? null : c.Scroll.Ability.AssetGuid,
                ["itemAbilityParent"] = c.Scroll.Ability == null || c.Scroll.Ability.Parent == null ? null : c.Scroll.Ability.Parent.name,
                ["delivery"] = c.Delivery.name, ["casterLevel"] = c.Scroll.CasterLevel, ["spellLevel"] = c.Scroll.SpellLevel,
                ["charges"] = c.Scroll.Charges, ["spendCharges"] = c.Scroll.SpendCharges
            }).ToArray());

            BlueprintCharacterClass wizardClass = ClassNamed("WizardClass"), rogueClass = ClassNamed("RogueClass"), fighterClass = ClassNamed("FighterClass");
            string expectation, hold, oracleRule;
            if (ids.TryGetValue("expect", out expectation) && expectation == "guarded")
            {
                // Another mod's named ability that is not the identified encounter content is installed: the product
                // must stand aside as the released guard did, and only that is checked.
                rows["guarded"] = GuardedByCompetingSpell(publication != null, wizardClass.Spellbook.SpellList, circles["Evil"]);
                yield break;
            }

            bool requireOracle = ids.TryGetValue("requireOracle", out oracleRule) && oracleRule == "true";
            var oracleClass = ResourcesLibrary.TryGetBlueprint(OracleClassGuid) as BlueprintCharacterClass;
            rows["oracleRequired"] = requireOracle;
            if (requireOracle && oracleClass == null) findings.Add("magic circle scroll: this session requires Call of the Wild's Oracle, and the class is not loaded");
            var human = game.BlueprintRoot.Progression.CharacterRaces.First(r => r != null && r.name == "HumanRace");
            rows["mainCharacter"] = ReaderFacts(main, circles["Evil"]);

            // ---- the fighter: on no list, no Use Magic Device ranks ----
            UnitEntityData fighter = ScrollPartyMember("Scroll Fighter", Near(2.0f, 0f), human, Gender.Male, fighterClass, Alignment.TrueNeutral, null);
            ScrollLevel(fighter, fighterClass, 5, null, null);
            rows["fighter"] = ReaderFacts(fighter, circles["Evil"]);
            yield return GameSeconds(0.5);
            if (ids.TryGetValue("holdAfter", out hold) && hold == "partyAndItem")
            {
                // The interruption check: the script owns a cast observer, silenced brains, a party member and an item,
                // and stays in a wait until the step's timeout ends it through the probe's release.
                NewScroll(circles["Evil"].Scroll);
                rows["heldForInterruption"] = new JObject
                {
                    ["party"] = new JArray(game.Player.Party.Select(u => (object)u.CharacterName).ToArray()),
                    ["circleScrollsHeld"] = Held(circles["Evil"].Scroll), ["observersLive"] = ScrollObserversLive, ["silencedOutstanding"] = ScrollSilencedOutstanding
                };
                yield return Until("the interruption check's hold", () => false, 3600);
                yield break;
            }

            if (hold == "controlCastPending")
            {
                foreach (object w in HoldWithControlCastPending(rows, main, fighter, human, wizardClass, circles["Evil"])) yield return w;
                yield break;
            }

            bool mainQualifies = ScrollQualifies(main, circles["Evil"].Scroll);
            var negative = new JObject { ["partyHasAnotherQualifiedReader"] = mainQualifies };
            rows["negativeControl"] = negative;
            foreach (object w in InventoryUse(negative, "inventoryEvil", fighter, circles["Evil"], mainQualifies ? "native-other-reader" : "refused")) yield return w;
            foreach (object w in BeltUse(negative, "beltEvil", fighter, fighter, circles["Evil"], "refused")) yield return w;

            // ---- the rogue: no spellbook, ordinary Use Magic Device ranks; the reported scroll on both routes ----
            UnitEntityData rogue = ScrollPartyMember("Scroll Rogue", Near(-2.0f, 0f), human, Gender.Female, rogueClass, Alignment.ChaoticNeutral, u => u.Stats.Charisma.BaseValue = 16);
            ScrollLevel(rogue, rogueClass, 5, null, StatType.SkillUseMagicDevice);
            rows["rogue"] = ReaderFacts(rogue, circles["Evil"]);
            yield return GameSeconds(0.5);
            var trained = new JObject();
            rows["trainedRogue"] = trained;
            foreach (object w in InventoryUse(trained, "inventoryEvil", rogue, circles["Evil"], "umd")) yield return w;
            foreach (object w in BeltUse(trained, "beltEvil", rogue, fighter, circles["Evil"], "umd")) yield return w;

            // ---- the wizard of the report ----
            var chosen = new JObject();
            UnitEntityData wizard = ScrollPartyMember("Scroll Wizard", Near(0f, 2.0f), human, Gender.Female, wizardClass, Alignment.NeutralGood, u => u.Stats.Intelligence.BaseValue = 25);
            ScrollLevel(wizard, wizardClass, 5, (controller, level) =>
            {
                if (level == 5) chosen["familyChosenAtLevel5"] = ChooseSpell(controller, wizardClass.Spellbook, 3, family);
            }, null);
            Spellbook book = wizard.Descriptor.Spellbooks.FirstOrDefault(b => ReferenceEquals(b.Blueprint, wizardClass.Spellbook));
            JObject wizardFacts = ReaderFacts(wizard, circles["Evil"]);
            rows["wizard"] = wizardFacts;
            wizardFacts["levelUp"] = chosen;
            wizardFacts["knowsGroupedSpell"] = book != null && book.IsKnown(family);
            wizardFacts["knowsAnAlignmentChild"] = book != null && circles.Values.Any(c => book.IsKnown(c.Spell));
            wizardFacts["knownThirdLevel"] = book == null ? null : new JArray(book.GetKnownSpells(3).Select(s => (object)s.Blueprint.name).ToArray());
            if (book == null || !book.IsKnown(family) || circles.Values.Any(c => book.IsKnown(c.Spell)))
                findings.Add("magic circle scroll: the wizard did not learn exactly the grouped spell through her level-5 choice");
            if (book != null && !book.IsKnown(family))
            {
                // The report's wizard already has the grouped spell in her book. Where this session's level-up could not
                // offer it, the book entry is written directly: it stands for a spell learned in an earlier session, and
                // the finding above already fails the session.
                book.AddKnown(3, family);
                wizardFacts["groupedSpellWrittenAsLearnedEarlier"] = book.IsKnown(family);
            }

            if (wizard.Stats.SkillUseMagicDevice.BaseValue != 0) findings.Add("magic circle scroll: the wizard has Use Magic Device ranks");
            yield return GameSeconds(0.5);

            var reported = new JObject();
            rows["wizardCases"] = reported;
            if (book != null && book.IsKnown(family))
                foreach (object w in PreparedCast(reported, wizard, book, family, circles["Evil"], fighter)) yield return w;
            BlueprintItemEquipmentUsable native = NativeControlScroll(wizardClass.Spellbook.SpellList);
            reported["nativeControlScroll"] = native == null ? null : new JObject
            {
                ["scroll"] = native.AssetGuid, ["name"] = native.Name, ["ability"] = native.Ability.name,
                ["spellLevel"] = native.SpellLevel, ["casterLevel"] = native.CasterLevel
            };
            if (native != null)
            {
                // Known to release before the control is ever dispatched: the buffs the control spell applies.
                BlueprintBuff[] applied = AppliedBuffs(native.Ability);
                foreach (BlueprintBuff buff in applied) scrollProbeBuffBlueprints.Add(buff.AssetGuid);
                ((JObject)reported["nativeControlScroll"])["buffsKnownToReleaseBeforeDispatch"] = new JArray(applied.Select(buff => (object)buff.name).ToArray());
            }

            if (native == null) findings.Add("magic circle scroll: no native wizard-list touch scroll was found for the control");
            else
            {
                foreach (object w in NativeInventoryUse(reported, "nativeInventory", wizard, native)) yield return w;
                foreach (object w in NativeBeltUse(reported, "nativeBelt", wizard, fighter, native)) yield return w;
            }

            foreach (object w in InventoryUse(reported, "inventoryEvil", wizard, circles["Evil"], "list")) yield return w;
            foreach (object w in BeltUse(reported, "beltEvil", wizard, fighter, circles["Evil"], "list")) yield return w;
            foreach (object w in InventoryUse(reported, "inventoryGood", wizard, circles["Good"], "list")) yield return w;
            foreach (object w in BeltUse(reported, "beltLaw", wizard, fighter, circles["Law"], "list")) yield return w;
            foreach (object w in InventoryUse(reported, "inventoryChaos", wizard, circles["Chaos"], "list")) yield return w;

            // ---- a second wizard copies the scroll into her book: one grouped spell, never an alignment child ----
            UnitEntityData scribe = ScrollPartyMember("Scroll Scribe", Near(2.0f, 2.0f), human, Gender.Female, wizardClass, Alignment.TrueNeutral, u => u.Stats.Intelligence.BaseValue = 18);
            ScrollLevel(scribe, wizardClass, 5, null, null);
            yield return GameSeconds(0.5);
            var scribing = new JObject();
            rows["scribing"] = scribing;
            foreach (object w in CopyToSpellbook(scribing, scribe, wizardClass.Spellbook, family, circles)) yield return w;

            // ---- a paladin: the restricted list offers Evil and Chaos only ----
            BlueprintCharacterClass paladinClass = ClassNamed("PaladinClass");
            UnitEntityData paladin = ScrollPartyMember("Scroll Paladin", Near(-2.0f, 2.0f), human, Gender.Male, paladinClass, Alignment.LawfulGood, u => u.Stats.Charisma.BaseValue = 14);
            ScrollLevel(paladin, paladinClass, 5, null, null);
            rows["paladin"] = ReaderFacts(paladin, circles["Good"]);
            yield return GameSeconds(0.5);
            var restricted = new JObject();
            rows["paladinCases"] = restricted;
            foreach (object w in TooltipSentences(restricted, paladin, circles, new Dictionary<string, string>
                { { "Evil", "can be used" }, { "Chaos", "can be used" }, { "Good", "cannot be used" }, { "Law", "cannot be used" } })) yield return w;
            foreach (object w in InventoryUse(restricted, "inventoryChaos", paladin, circles["Chaos"], "list")) yield return w;
            foreach (object w in BeltUse(restricted, "beltGood", paladin, fighter, circles["Good"], "refused")) yield return w;

            // ---- the Oracle (Call of the Wild), through its own class list ----
            if (oracleClass == null) rows["oracle"] = "Call of the Wild's Oracle class is not loaded in this session";
            else
            {
                UnitEntityData oracle = ScrollPartyMember("Scroll Oracle", Near(0f, -2.0f), human, Gender.Male, oracleClass, Alignment.NeutralGood, u => u.Stats.Charisma.BaseValue = 18);
                ScrollLevel(oracle, oracleClass, 5, null, null);
                rows["oracle"] = ReaderFacts(oracle, circles["Evil"]);
                yield return GameSeconds(0.5);
                var oracleCases = new JObject();
                rows["oracleCases"] = oracleCases;
                foreach (object w in InventoryUse(oracleCases, "inventoryEvil", oracle, circles["Evil"], "list")) yield return w;
                foreach (object w in BeltUse(oracleCases, "beltChaos", oracle, fighter, circles["Chaos"], "list")) yield return w;
            }
        }

        /// <summary>
        /// The interruption check with a control cast pending. The script is brought to the state release must handle
        /// when a step ends between a control scroll's Use click and that cast's own check, and then waits for the
        /// step's timeout:
        /// <list type="bullet">
        /// <item>an ally that entered the scene after the run's intake, so the snapshot taken before the control click
        /// is the only baseline it has; it carries an effect of its own, of the blueprint the control spell applies;</item>
        /// <item>an effect of an earlier probe cast (the circle's recipient buff with the probe's fighter as its
        /// caster) on that ally and on the retained party member, present when the snapshot is taken;</item>
        /// <item>the control scroll read by the wizard from her inventory, its buff on her, its own check not run.</item>
        /// </list>
        /// Release must then read and judge the late ally, remove the earlier probe effects without reporting them as
        /// a loss, and leave the ally's own effect as it was. What was set up is kept in ScrollLastHold and what release
        /// did in ScrollLastRelease; the residue step requires both (a step that timed out earlier is not this case).
        /// </summary>
        private IEnumerable<object> HoldWithControlCastPending(JObject rows, UnitEntityData main, UnitEntityData fighter, BlueprintRace human,
            BlueprintCharacterClass wizardClass, ScrollCircle circle)
        {
            var held = new JObject { ["holdAfter"] = "controlCastPending" };
            rows["heldForInterruption"] = held;
            ScrollLastHold = held.ToString(Newtonsoft.Json.Formatting.None);
            UnitEntityData wizard = ScrollPartyMember("Scroll Wizard", Near(0f, 2.0f), human, Gender.Female, wizardClass, Alignment.NeutralGood, u => u.Stats.Intelligence.BaseValue = 25);
            ScrollLevel(wizard, wizardClass, 5, null, null);
            yield return GameSeconds(0.5);
            BlueprintItemEquipmentUsable native = NativeControlScroll(wizardClass.Spellbook.SpellList);
            BlueprintBuff[] applied = native == null ? new BlueprintBuff[0] : AppliedBuffs(native.Ability);
            // Known to release before the control is dispatched, as in the full script.
            foreach (BlueprintBuff buff in applied) scrollProbeBuffBlueprints.Add(buff.AssetGuid);
            BlueprintBuff earlierEffect = circle.Recipient;
            held["nativeControlScroll"] = native == null ? null : native.Name;
            held["controlSpellApplies"] = new JArray(applied.Select(buff => (object)buff.name).ToArray());
            held["earlierProbeEffect"] = earlierEffect == null ? null : earlierEffect.name + " with " + fighter.CharacterName + " as its caster";
            if (native == null || applied.Length == 0 || earlierEffect == null)
            {
                findings.Add("magic circle scroll: the pending-control hold could not be set up (no control scroll, no buff it applies, or no circle recipient buff)");
                yield break;
            }

            // The late ally: a copy of the default player character spawned into the area after intake. It is not one
            // of the probe's party members, so it is still in the scene when release compares buffs. Release is its
            // only cleanup owner, from this assignment on, whether the engine has added it to the scene yet or not.
            BlueprintUnit lateBlueprint = UnityEngine.Object.Instantiate(Game.Instance.BlueprintRoot.DefaultPlayerCharacter);
            lateBlueprint.name = "KmgLoaderCompat_ScrollLateAlly_" + (++unitIndex);
            lateBlueprint.IsCheater = false;
            clones.Add(lateBlueprint);
            UnitEntityData late = Game.Instance.EntityCreator.SpawnUnit(lateBlueprint, Near(-2.0f, -2.0f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            scrollLateAlly = late;
            if (late == null)
            {
                findings.Add("magic circle scroll: the game did not spawn the late ally; the pending-control hold was not set up");
                yield break;
            }

            late.Descriptor.CustomName = "Scroll Late Ally";
            yield return Until("the late ally in the scene", () => late.IsInState, 20);
            if (!late.IsInState)
            {
                findings.Add("magic circle scroll: the late ally did not enter the scene; the pending-control hold was not set up");
                yield break;
            }

            yield return GameSeconds(0.3);
            late.IsBrainActive = false;
            bool atIntake = scrollIntakeBuffs != null && scrollIntakeBuffs.ContainsKey(late);
            Buff own = late.Descriptor.AddBuff(applied[0], late, TimeSpan.FromMinutes(30));
            Buff earlierOnLate = late.Descriptor.AddBuff(earlierEffect, fighter, TimeSpan.FromMinutes(50));
            Buff earlierOnMain = main.Descriptor.AddBuff(earlierEffect, fighter, TimeSpan.FromMinutes(50));
            yield return GameSeconds(0.3);
            Func<UnitEntityData, Buff, bool> carries = (unit, buff) => buff != null && unit.Buffs.Enumerable.Any(candidate => ReferenceEquals(candidate, buff));
            held["lateAlly"] = new JObject
            {
                ["name"] = late.CharacterName, ["id"] = late.UniqueId, ["inScene"] = late.IsInState, ["inTheRunsIntake"] = atIntake,
                ["registeredIn"] = new JArray(LateAllyRegistrations(late.UniqueId).Cast<object>().ToArray()),
                ["inTheAreasEntities"] = LateAllyRegistrations(late.UniqueId).Contains("the area's scene entities"),
                ["ownEffect"] = own == null ? null : own.Blueprint.name + " (caster: itself) until " + own.EndTime.Ticks,
                ["carriesOwnEffect"] = carries(late, own), ["carriesEarlierProbeEffect"] = carries(late, earlierOnLate)
            };
            held["retainedPartyMemberCarriesEarlierProbeEffect"] = carries(main, earlierOnMain);
            ScrollLastHold = held.ToString(Newtonsoft.Json.Formatting.None);
            scrollHoldAtPendingControl = held;
            foreach (object w in NativeInventoryUse(held, "controlCast", wizard, native)) yield return w;
            // Reached only if the control route returned without holding.
            findings.Add("magic circle scroll: the pending-control hold was not reached");
        }

        /// <summary>With another mod's ability named like Magic Circle that is not the identified encounter content, the product withdraws its own.</summary>
        private JObject GuardedByCompetingSpell(bool publicationLive, BlueprintSpellList wizardList, ScrollCircle circle)
        {
            var families = (BlueprintAbility[])ProductStatic("KingmakerGunslinger.Blueprints.MagicCircleBlueprints", "Families");
            // The other mod's own private list is a copy it made of the Wizard list's entries; the product published
            // nothing to it and does not own it, so it is counted apart from the lists the product must have left.
            BlueprintSpellList[] holding = ResourcesLibrary.GetBlueprints<BlueprintSpellList>().Where(list => list.SpellsByLevel != null &&
                list.SpellsByLevel.Any(level => level != null && level.Spells != null && level.Spells.Any(spell => families.Any(f => ReferenceEquals(f, spell))))).ToArray();
            int otherModsOwnCopies = holding.Count(list => list.AssetGuid == MagicCircleConditions.PrivateListGuid);
            int listsHoldingOurs = holding.Length - otherModsOwnCopies;
            JArray registered = MagicCircleConditions.Describe();
            bool competitorOffered = registered.OfType<JObject>().Any(row => (bool?)row["identifiedEncounterAbility"] == false);
            bool scrollOnList = circle.Scroll.Ability.IsInSpellList(wizardList);
            if (publicationLive) findings.Add("magic circle scroll: the product kept its Magic Circle published beside another mod's named ability");
            if (listsHoldingOurs != 0) findings.Add("magic circle scroll: " + listsHoldingOurs + " spell list(s) still carry the product's grouped spell beside another mod's named ability");
            if (!competitorOffered) findings.Add("magic circle scroll: no named ability other than the identified encounter content is registered (the condition did not apply)");
            if (scrollOnList) findings.Add("magic circle scroll: the product's scroll spell still counts as on the Wizard list beside another mod's named ability");
            return new JObject
            {
                ["publicationLive"] = publicationLive, ["spellListsCarryingOurGroupedSpell"] = listsHoldingOurs,
                ["otherModsOwnListCopiesCarryingIt"] = otherModsOwnCopies,
                ["namedAbilityOtherThanTheIdentifiedEncounterContent"] = competitorOffered, ["scrollSpellCountsAsOnWizardList"] = scrollOnList,
                ["foreignNamedAbilities"] = registered
            };
        }

        // ---- characters ----

        private static BlueprintCharacterClass ClassNamed(string name)
        {
            BlueprintCharacterClass found = Game.Instance.BlueprintRoot.Progression.CharacterClasses.FirstOrDefault(c => c != null && c.name == name);
            if (found == null) throw new InvalidOperationException("the game has no class named " + name);
            return found;
        }

        /// <summary>
        /// A party member made the way the engine makes a player's own character: the persistent-party unit of the default
        /// player blueprint, a character-creation doll, the native view, then Player.AddCompanion. Not a cheater. The
        /// unit is recorded as owned the moment the engine returns it, before any later step can throw.
        /// </summary>
        private UnitEntityData ScrollPartyMember(string name, Vector3 position, BlueprintRace race, Gender gender, BlueprintCharacterClass dollClass,
            Alignment alignment, Action<UnitEntityData> abilityScores)
        {
            var preset = race.Presets == null || race.Presets.Length == 0 ? null : race.Presets[0];
            if (preset == null) throw new InvalidOperationException("no visual preset for " + race.name);
            var state = new DollState();
            state.SetGender(gender);
            state.SetRace(race);
            state.SetRacePreset(preset);
            state.SetClass(dollClass);
            if (state.GetSkinRamps().Count > 0) state.SetSkinColor(0);
            if (state.GetHairRamps().Count > 0) state.SetHairColor(0);
            if (state.GetHornsRamps().Count > 0) state.SetHornsColor(0);
            MethodInfo add = typeof(Game).GetMethod("AddUnitToPersistentSate", BindingFlags.Instance | BindingFlags.NonPublic);
            var unit = (UnitEntityData)add.Invoke(Game.Instance, new object[] { Game.Instance.BlueprintRoot.DefaultPlayerCharacter });
            // Owned by the scroll script's release from this moment (dismissal and the engine's destruction pass), and by
            // nothing else: the unit is not entered in the generic list of spawned units.
            scrollParty.Add(unit);
            unit.Descriptor.State.CanRemoveFromParty = true;
            unit.Descriptor.CustomName = name;
            unit.Descriptor.Doll = state.CreateData();
            unit.Descriptor.CustomGender = gender;
            unit.Descriptor.Progression.SetRace(race);
            unit.Descriptor.State.Size = race.Size;
            unit.Descriptor.State.CanRemoveFromParty = true;
            unit.Descriptor.Alignment.Set(alignment);
            unit.AttachToViewOnLoad(null);
            Game.Instance.Player.AddCompanion(unit);
            unit.IsInGame = true;
            unit.Position = position;
            if (unit.View == null) throw new InvalidOperationException("the party member has no view (" + name + ")");
            if (unit.Blueprint.IsCheater) throw new InvalidOperationException("the default player blueprint is a cheater");
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            unit.IsBrainActive = false;
            if (abilityScores != null) abilityScores(unit);
            return unit;
        }

        /// <summary>Ordinary levels through the level-up controller, with its spellbook and skill-point steps and the choices the case names.</summary>
        private static void ScrollLevel(UnitEntityData unit, BlueprintCharacterClass characterClass, int levels, Action<LevelUpController, int> choose, StatType? skill)
        {
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            if (apply == null) throw new MissingMethodException("LevelUpController.ApplyLevelup");
            for (int level = 1; level <= levels; level++)
            {
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                    level == 1 ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(characterClass)) throw new InvalidOperationException("the level-up controller refused " + characterClass.name + " at level " + level);
                    if (skill.HasValue && !controller.SpendSkillPoint(skill.Value))
                        throw new InvalidOperationException("the level-up controller refused a rank in " + skill.Value + " at level " + level);
                    if (choose != null) choose(controller, level);
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally
                {
                    controller.Cancel();
                }

                int reached = unit.Descriptor.Progression.GetClassLevel(characterClass);
                if (reached != level) throw new InvalidOperationException("levelling reached " + reached + " after requested level " + level);
            }
        }

        /// <summary>The level-up screen's own spell choice: the first free slot (ordinary, then extra) of that spell level takes the spell.</summary>
        private static JToken ChooseSpell(LevelUpController controller, BlueprintSpellbook spellbook, int spellLevel, BlueprintAbility spell)
        {
            foreach (var selection in controller.State.SpellSelections.ToArray())
            {
                if (!ReferenceEquals(selection.Spellbook, spellbook)) continue;
                bool listed = selection.SpellList.GetSpells(spellLevel).Contains(spell);
                BlueprintAbility[] normal = spellLevel < selection.LevelCount.Length && selection.LevelCount[spellLevel] != null
                    ? selection.LevelCount[spellLevel].SpellSelections : new BlueprintAbility[0];
                int index = Array.FindIndex(normal, value => value == null);
                bool extra = false;
                if (index < 0 && selection.ExtraSelected != null && spellLevel <= selection.ExtraMaxLevel)
                {
                    index = Array.FindIndex(selection.ExtraSelected, value => value == null);
                    extra = index >= 0;
                }

                // The level-up screen only shows what the list offers; the controller itself would accept any spell.
                bool selected = listed && index >= 0 && controller.SelectSpell(selection.Spellbook, selection.SpellList, spellLevel, spell, index);
                return new JObject
                {
                    ["list"] = selection.SpellList.name, ["listGuid"] = selection.SpellList.AssetGuid, ["offeredAtThatLevel"] = listed,
                    ["slot"] = index, ["allowance"] = extra ? "any level" : "that level", ["selected"] = selected
                };
            }

            return "the level-up offered no spell choice for " + spellbook.name;
        }

        private static bool ScrollQualifies(UnitEntityData unit, BlueprintItemEquipmentUsable scroll)
        {
            return !scroll.IsUnitNeedUMDForUse(unit.Descriptor) || unit.Descriptor.HasUMDSkill;
        }

        /// <summary>What the game holds about a reader, and each identity the scroll's checks consult for that reader.</summary>
        private static JObject ReaderFacts(UnitEntityData unit, ScrollCircle circle)
        {
            var lists = new JArray();
            foreach (ClassData data in unit.Descriptor.Progression.Classes)
            {
                BlueprintSpellList list = data.Spellbook == null ? null : data.Spellbook.SpellList;
                lists.Add(new JObject
                {
                    ["class"] = data.CharacterClass.name, ["level"] = data.Level, ["book"] = data.Spellbook == null ? null : data.Spellbook.name,
                    ["list"] = list == null ? null : list.name, ["listGuid"] = list == null ? null : list.AssetGuid,
                    ["thirdLevelHoldsGroupedOrChild"] = list == null ? null : new JArray(list.SpellsByLevel.Where(l => l != null && l.SpellLevel == 3)
                        .SelectMany(l => l.Spells).Where(s => s != null && (ReferenceEquals(s, circle.Spell) || ReferenceEquals(s, circle.Spell.Parent) || s.HasVariant(circle.Spell)))
                        .Select(s => (object)s.name).ToArray()),
                    ["itemAbilityInThatList"] = list == null ? (JToken)null : circle.Scroll.Ability.IsInSpellList(list),
                    ["deliveryInThatList"] = list == null ? (JToken)null : circle.Delivery.IsInSpellList(list)
                });
            }

            return new JObject
            {
                ["name"] = unit.CharacterName, ["cheater"] = unit.Blueprint.IsCheater, ["alignment"] = unit.Descriptor.Alignment.Value.ToString(),
                ["intelligence"] = unit.Stats.Intelligence.ModifiedValue, ["charisma"] = unit.Stats.Charisma.ModifiedValue,
                ["useMagicDeviceRanks"] = unit.Stats.SkillUseMagicDevice.BaseValue, ["useMagicDeviceTotal"] = unit.Stats.SkillUseMagicDevice.ModifiedValue,
                ["hasUseMagicDeviceSkill"] = unit.Descriptor.HasUMDSkill, ["classes"] = lists,
                ["scrollChecked"] = circle.Scroll.name,
                ["itemAbilityInSpellListOfUnit"] = circle.Scroll.Ability.IsInSpellListOfUnit(unit.Descriptor),
                ["itemInSpellListOfUnit"] = UIUtilityItem.IsItemAbilityInSpellListOfUnit(circle.Scroll, unit.Descriptor),
                ["needsUseMagicDevice"] = circle.Scroll.IsUnitNeedUMDForUse(unit.Descriptor),
                ["canAct"] = unit.Descriptor.State.CanAct, ["conscious"] = unit.Descriptor.State.IsConscious
            };
        }

        private static void ClearCooldown(UnitEntityData unit)
        {
            unit.CombatState.Cooldown.StandardAction = 0f;
            unit.CombatState.Cooldown.MoveAction = 0f;
            unit.CombatState.Cooldown.SwiftAction = 0f;
        }

        private static string SlotFingerprint(UnitEntityData unit)
        {
            var parts = new List<string>();
            foreach (Spellbook book in unit.Descriptor.Spellbooks)
                for (int level = 0; level <= book.MaxSpellLevel; level++)
                {
                    int ready = book.GetMemorizedSpells(level).Count(slot => slot.Available && slot.Spell != null);
                    parts.Add(book.Blueprint.name + ":" + level + "=" + ready + "/" + book.GetSpontaneousSlots(level));
                }
            return string.Join(",", parts.ToArray());
        }

        // ---- items ----

        private ItemEntity NewScroll(BlueprintItemEquipmentUsable blueprint)
        {
            ItemEntity item = new ItemEntityUsable(blueprint);
            scrollItems.Add(item);
            item.Identify();
            Game.Instance.Player.Inventory.Add(item, true);
            return item;
        }

        private static int Held(BlueprintItemEquipmentUsable blueprint)
        {
            return Game.Instance.Player.Inventory.Where(item => ReferenceEquals(item.Blueprint, blueprint)).Sum(item => item.Count);
        }

        /// <summary>A native scroll of a wizard-list touch spell without variants, cast on a friend: the same reader and target read it as the control.</summary>
        /// <summary>The spell (or its touch delivery) applies a buff to the touched creature unconditionally: an effect the control can observe.</summary>
        private static bool AppliesBuffToItsTarget(BlueprintAbility ability)
        {
            var touch = ability.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectStickyTouch>();
            BlueprintAbility effect = touch != null && touch.TouchDeliveryAbility != null ? touch.TouchDeliveryAbility : ability;
            var run = effect.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction>();
            return run != null && run.Actions != null && run.Actions.Actions != null &&
                run.Actions.Actions.Any(action => action is Kingmaker.UnitLogic.Mechanics.Actions.ContextActionApplyBuff);
        }

        /// <summary>Every buff the spell, or its touch delivery, can apply through its action lists (nested lists included).</summary>
        private static BlueprintBuff[] AppliedBuffs(BlueprintAbility ability)
        {
            var found = new List<BlueprintBuff>();
            var seen = new HashSet<object>(new ByReference());
            Action<object, int> walk = null;
            walk = (node, depth) =>
            {
                if (node == null || depth > 8 || !seen.Add(node)) return;
                var apply = node as Kingmaker.UnitLogic.Mechanics.Actions.ContextActionApplyBuff;
                if (apply != null && apply.Buff != null && !found.Contains(apply.Buff)) found.Add(apply.Buff);
                var list = node as Kingmaker.ElementsSystem.ActionList;
                if (list != null)
                {
                    foreach (Kingmaker.ElementsSystem.GameAction action in list.Actions ?? new Kingmaker.ElementsSystem.GameAction[0]) walk(action, depth + 1);
                    return;
                }

                foreach (FieldInfo field in node.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    if (typeof(Kingmaker.ElementsSystem.ActionList).IsAssignableFrom(field.FieldType)) walk(field.GetValue(node), depth + 1);
            };
            foreach (BlueprintAbility effect in new[] { ability, ability.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectStickyTouch>() == null ? null :
                ability.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectStickyTouch>().TouchDeliveryAbility })
            {
                if (effect == null) continue;
                foreach (Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction run in effect.GetComponents<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction>())
                    walk(run.Actions, 0);
            }

            return found.ToArray();
        }

        private static BlueprintItemEquipmentUsable NativeControlScroll(BlueprintSpellList wizardList)
        {
            return ResourcesLibrary.GetBlueprints<BlueprintItemEquipmentUsable>()
                .Where(item => item != null && item.Type == UsableItemType.Scroll && item.Ability != null && item.SpendCharges && item.Charges == 1 &&
                    !item.name.StartsWith("KMG", StringComparison.Ordinal) && item.Ability.Range == AbilityRange.Touch && item.Ability.CanTargetFriends &&
                    !item.Ability.HasVariants && item.Ability.Parent == null && item.Ability.IsInSpellList(wizardList) &&
                    item.Ability.EffectOnAlly == AbilityEffectOnUnit.Helpful &&
                    AppliesBuffToItsTarget(item.Ability) &&
                    // One touched creature only: no area or communal spell.
                    item.Ability.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityTargetsAround>() == null &&
                    item.name.IndexOf("Communal", StringComparison.OrdinalIgnoreCase) < 0 && item.Ability.name.IndexOf("Communal", StringComparison.OrdinalIgnoreCase) < 0)
                .OrderBy(item => item.Ability.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectStickyTouch>() != null ? 0 : 1)
                .ThenBy(item => Math.Abs(item.SpellLevel - 3)).ThenBy(item => item.AssetGuid, StringComparer.Ordinal)
                .FirstOrDefault();
        }

        // ---- the inventory route ----

        private IEnumerable<object> OpenInventoryFor(UnitEntityData reader, JObject row)
        {
            SelectAsPlayer(reader);
            yield return GameSeconds(0.3);
            InventoryWindow inventory = UnityEngine.Object.FindObjectOfType<InventoryWindow>();
            if (inventory == null || !inventory.IsShow)
            {
                EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
                float opened = Time.realtimeSinceStartup;
                yield return Until("inventory window", () =>
                {
                    inventory = UnityEngine.Object.FindObjectOfType<InventoryWindow>();
                    return (inventory != null && inventory.IsShow && Time.realtimeSinceStartup > opened + 1.0f) || Time.realtimeSinceStartup > opened + 15f;
                }, 20);
            }

            row["inventoryShown"] = inventory != null && inventory.IsShow;
            if (GroupController.Instance != null) GroupController.Instance.SelectUnit(reader);
            for (int frame = 0; frame < 6; frame++) yield return null;
            UnitEntityData current = UIUtility.GetCurrentCharacter();
            row["inventoryCharacter"] = current == null ? null : current.CharacterName;
        }

        private static InventorySlot StashSlot(ItemEntity item)
        {
            InventoryWindow inventory = UnityEngine.Object.FindObjectOfType<InventoryWindow>();
            if (inventory == null || inventory.Stash == null) return null;
            return inventory.Stash.GetComponentsInChildren<InventorySlot>(false).FirstOrDefault(slot => slot != null && ReferenceEquals(slot.Item, item) && slot.gameObject.activeInHierarchy);
        }

        private static string Plain(string text)
        {
            if (text == null) return null;
            var plain = new System.Text.StringBuilder();
            bool tag = false;
            foreach (char c in text)
            {
                if (c == '<') tag = true;
                else if (c == '>') tag = false;
                else if (!tag) plain.Append(c);
            }
            return plain.ToString().Trim();
        }

        /// <summary>The tooltip's sentence about the inventory's current character, and which of the three native sentences it is.</summary>
        private static JObject TooltipSentence(ItemEntity item)
        {
            string text = Plain(UIUtilityTexts.GetCanDoText(new TooltipData { Item = item }));
            UITooltips strings = UIStrings.Instance.Tooltips;
            string kind = text == Plain(strings.CanBeUsed) ? "can be used" : text == Plain(strings.CanBeUsedWithSkill) ? "can be used with skill" :
                text == Plain(strings.CannotbeUsed) ? "cannot be used" : "other";
            bool[] flags = UIUtilityItem.GetEquipPosibility(item);
            UnitEntityData current = UIUtility.GetCurrentCharacter();
            return new JObject
            {
                ["text"] = text, ["kind"] = kind, ["forCharacter"] = current == null ? null : current.CharacterName,
                ["slotShownUsable"] = flags[0], ["slotShownUsableWithSkill"] = flags[1]
            };
        }

        /// <summary>
        /// The button text of the slot's menu entry whose own click callback calls the named ItemSlot method ("UseItem",
        /// "CopyItem"), composed as the menu composes it: the entry's content callback if it has one, else its text.
        /// </summary>
        private static string MenuEntryText(InventorySlot slot, string method)
        {
            ContextMenuData data = slot == null ? null : slot.GetComponent<ContextMenuData>() ?? slot.GetComponentInParent<ContextMenuData>() ?? slot.GetComponentInChildren<ContextMenuData>(true);
            if (data == null) return null;
            foreach (MenuItem entry in data.Items)
                for (int i = 0; entry.OnClick != null && i < entry.OnClick.GetPersistentEventCount(); i++)
                    if (entry.OnClick.GetPersistentMethodName(i) == method)
                        return Plain(entry.ContentCallback != null && entry.ContentCallback.Validate() ? entry.ContentCallback.Invoke() : entry.Text == null ? null : (string)entry.Text);
            return null;
        }

        /// <summary>
        /// The stash slot's own right-click (ContextMenuData.OnPointerUp with the right button), then the buttons of the
        /// menu that opened, as the menu built them: only entries the menu shows are present, each with its enabled state.
        /// </summary>
        private IEnumerable<object> RightClickStashSlot(InventorySlot slot, JObject record, Action<List<MenuButton>> opened, ItemEntity intended = null)
        {
            var buttons = new List<MenuButton>();
            CloseStashMenu();
            // The item the widget is bound to when it is clicked (the stash is virtual and can rebind a widget).
            ItemEntity bound = slot == null || !slot.gameObject.activeInHierarchy ? null : slot.Item;
            record["slotItemAtClick"] = bound == null ? null : bound.Blueprint.name;
            if (intended != null)
            {
                record["intendedItem"] = intended.Blueprint.name;
                record["slotBoundToIntendedItemAtClick"] = ReferenceEquals(bound, intended);
                record["slotBoundToIntendedItemWhenMenuRead"] = false;
            }

            ContextMenuData data = slot == null ? null : slot.GetComponent<ContextMenuData>() ?? slot.GetComponentInParent<ContextMenuData>() ?? slot.GetComponentInChildren<ContextMenuData>(true);
            StashMenu menu = data == null || ContextMenuCanvas.Instance == null ? null : ContextMenuCanvas.Instance.GetMenu(data.Style);
            if (data == null || menu == null)
            {
                record["menuOpened"] = false;
                record["menuButtons"] = data == null ? "the stash slot carries no context menu" : "the game has no menu of that style";
                opened(buttons);
                yield break;
            }

            var release = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Right,
                position = RectTransformUtility.WorldToScreenPoint(null, slot.transform.position)
            };
            data.OnPointerUp(release);
            for (int frame = 0; frame < 3; frame++) yield return null;
            record["menuOpened"] = menu.IsVisible;
            ItemEntity boundNow = slot.gameObject.activeInHierarchy ? slot.Item : null;
            record["slotItemWhenMenuRead"] = boundNow == null ? null : boundNow.Blueprint.name;
            if (intended != null) record["slotBoundToIntendedItemWhenMenuRead"] = ReferenceEquals(boundNow, intended);
            var rows = new JArray();
            if (menu.IsVisible)
            {
                var visible = typeof(StashMenu).GetField("m_VisibleItems", Any).GetValue(menu) as List<GameObject>;
                foreach (GameObject item in visible ?? new List<GameObject>())
                {
                    if (item == null || !item.activeInHierarchy) continue;
                    UiButton button = item.GetComponentInChildren<UiButton>();
                    if (button == null) continue;
                    var label = item.GetComponentInChildren<UnityEngine.UI.Text>();
                    var meshLabel = item.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                    string text = Plain(label != null ? label.text : meshLabel != null ? meshLabel.text : null);
                    buttons.Add(new MenuButton { Text = text, Button = button });
                    rows.Add(new JObject { ["text"] = text, ["enabled"] = button.IsInteractable() });
                }
            }

            record["menuButtons"] = rows;
            opened(buttons);
        }

        private static JObject Checks(IEnumerable<KeyValuePair<string, bool>> checks)
        {
            var result = new JObject();
            foreach (KeyValuePair<string, bool> check in checks) result[check.Key] = check.Value;
            return result;
        }

        /// <summary>The checks that are false, as one finding; true when every check held.</summary>
        private bool AllHold(JObject record, JObject checks, string prefix, string expectation)
        {
            record["checks"] = checks;
            string[] failed = checks.Properties().Where(property => (bool?)property.Value != true).Select(property => property.Name).ToArray();
            if (failed.Length == 0) return true;
            findings.Add(prefix + expectation + "; not shown: " + string.Join(", ", failed));
            return false;
        }

        /// <summary>
        /// One inventory case. The reader is the inventory's character (and the bearer: the inventory casts on that
        /// character), the scroll lies in the shared stash, its slot is right-clicked, and "Use" is clicked only if the
        /// menu shows it enabled. Expect: "list" (the reader reads it through a class list, no Use Magic Device roll),
        /// "umd" (the reader reads it with a passed Use Magic Device roll, repeated while a roll fails), "refused" (the
        /// menu offers no Use, nothing is clicked, cast or spent) or "native-other-reader" (the game hands the scroll to
        /// another qualified party member; recorded, not judged).
        /// </summary>
        private IEnumerable<object> InventoryUse(JObject rows, string name, UnitEntityData reader, ScrollCircle circle, string expect)
        {
            var row = new JObject { ["route"] = "inventory right-click Use", ["reader"] = reader.CharacterName, ["bearer"] = reader.CharacterName, ["scroll"] = circle.Scroll.Name, ["expect"] = expect };
            rows[name] = row;
            string prefix = "magic circle scroll: " + reader.CharacterName + " " + name + ": ";
            int findingsBefore = findings.Count;
            ItemEntity item = NewScroll(circle.Scroll);
            foreach (object w in OpenInventoryFor(reader, row)) yield return w;
            InventorySlot slot = null;
            float sought = Time.realtimeSinceStartup;
            yield return Until("the scroll's stash slot", () => (slot = StashSlot(item)) != null || Time.realtimeSinceStartup > sought + 6f, 10);
            row["stashSlotShown"] = slot != null;
            JObject tooltip = TooltipSentence(item);
            row["tooltip"] = tooltip;
            string useText = MenuEntryText(slot, "UseItem");
            row["useEntryText"] = useText;
            var attempts = new JArray();
            row["attempts"] = attempts;
            bool done = false;
            for (int attempt = 1; attempt <= (expect == "umd" ? ScrollUmdAttemptLimit : 1) && !done; attempt++)
            {
                var record = new JObject { ["attempt"] = attempt };
                attempts.Add(record);
                int heldBefore = Held(circle.Scroll), castsBefore = scrollCasts.Casts.Count;
                string slotsBefore = SlotFingerprint(reader);
                UnitEntityData current = UIUtility.GetCurrentCharacter();
                UnitEntityData best = item.Collection == null ? null : item.GetBestAvailableUser();
                record["inventoryCharacter"] = current == null ? null : current.CharacterName;
                record["nominatedReader"] = best == null ? null : best.CharacterName;
                List<MenuButton> buttons = null;
                foreach (object w in RightClickStashSlot(slot, record, opened => buttons = opened)) yield return w;
                MenuButton use = useText == null ? null : buttons.FirstOrDefault(button => button.Text == useText);
                bool shown = use != null, enabled = use != null && use.Button.IsInteractable();
                record["useShown"] = shown;
                record["useEnabled"] = enabled;
                if (attempt == 1) foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(reader.CharacterName) + "-" + name)) yield return w;
                bool clicked = false;
                if (shown && enabled) clicked = PointerClick(use.Button.gameObject);
                else CloseStashMenu();
                record["useClicked"] = clicked;
                for (int frame = 0; frame < 4; frame++) yield return null;
                JObject outcome = CircleOutcome(circle, reader, castsBefore);
                record["outcome"] = outcome;
                record["scrollsHeld"] = heldBefore + "->" + Held(circle.Scroll);
                record["readerSlots"] = slotsBefore == SlotFingerprint(reader) ? "unchanged" : slotsBefore + " -> " + SlotFingerprint(reader);

                var rules = (JArray)outcome["castRules"];
                // The inventory casts the touch delivery ability with the scroll as its source item.
                JObject itemRule = rules.OfType<JObject>().FirstOrDefault(rule => (string)rule["sourceItem"] == circle.Scroll.name);
                bool circleArrived = CircleArrived(outcome), spentOne = Held(circle.Scroll) == heldBefore - 1, spentNone = Held(circle.Scroll) == heldBefore;
                var checks = new JObject { ["stashSlotShown"] = slot != null, ["inventoryCharacterIsReader"] = ReferenceEquals(current, reader) };
                if (expect == "list")
                {
                    checks["tooltipSaysCanBeUsed"] = (string)tooltip["kind"] == "can be used";
                    checks["useShownEnabled"] = shown && enabled;
                    checks["useClicked"] = clicked;
                    checks["gameNominatesTheReader"] = ReferenceEquals(best, reader);
                    checks["itemCastByTheReader"] = itemRule != null && (string)itemRule["initiator"] == reader.CharacterName && (bool)itemRule["success"];
                    checks["noUseMagicDeviceRoll"] = !rules.OfType<JObject>().Any(rule => (bool)rule["useMagicDeviceRolled"]);
                    checks["namedCircleOnBearerAtCl5For50Minutes"] = circleArrived;
                    checks["circleCastByTheReader"] = (string)outcome["caster"] == reader.CharacterName;
                    checks["oneScrollSpent"] = spentOne;
                    checks["spellSlotsUnchanged"] = slotsBefore == SlotFingerprint(reader);
                    bool read = AllHold(record, checks, prefix, "expected the reader to read it through a class list without a Use Magic Device roll");
                    record["verdict"] = read ? "read through the class list" : "NOT read through the class list";
                    done = true;
                }
                else if (expect == "umd")
                {
                    bool rolled = itemRule != null && (bool)itemRule["useMagicDeviceRolled"] && (string)itemRule["initiator"] == reader.CharacterName;
                    bool passed = rolled && (bool)itemRule["useMagicDevice"]["passed"];
                    checks["tooltipSaysWithSkillCheck"] = (string)tooltip["kind"] == "can be used with skill";
                    checks["useShownEnabled"] = shown && enabled;
                    checks["useClicked"] = clicked;
                    checks["gameNominatesTheReader"] = ReferenceEquals(best, reader);
                    checks["useMagicDeviceRolledByTheReader"] = rolled;
                    if (rolled && !passed)
                    {
                        checks["failedRollCreatesNoCircle"] = (int)outcome["carriersOnBearer"] == 0;
                        checks["failedRollKeepsTheScroll"] = spentNone;
                        bool consistent = AllHold(record, checks, prefix, "a failed Use Magic Device roll must create nothing and keep the scroll");
                        record["verdict"] = "Use Magic Device roll failed";
                        done = !consistent;
                    }
                    else
                    {
                        checks["rollPassed"] = passed;
                        checks["namedCircleOnBearerAtCl5For50Minutes"] = circleArrived;
                        checks["circleCastByTheReader"] = (string)outcome["caster"] == reader.CharacterName;
                        checks["oneScrollSpent"] = spentOne;
                        checks["spellSlotsUnchanged"] = slotsBefore == SlotFingerprint(reader);
                        bool read = AllHold(record, checks, prefix, "expected a genuine Use Magic Device roll and, on a pass, the circle");
                        record["verdict"] = read ? "read with a passed Use Magic Device roll" : "NOT read with Use Magic Device";
                        if (read) row["passedOnAttempt"] = attempt;
                        done = true;
                    }
                }
                else if (expect == "refused")
                {
                    // An absent Use counts only on a menu that opened for this slot and reader (ScrollProbeVerdicts).
                    checks = Checks(ScrollProbeVerdicts.InventoryRefusal(slot != null, ReferenceEquals(current, reader), (string)tooltip["kind"] == "cannot be used",
                        (bool?)record["menuOpened"] == true, shown, enabled, clicked, rules.Count, (int)outcome["carriersOnBearer"], spentNone));
                    bool refused = AllHold(record, checks, prefix, "expected an opened menu with no offered Use and no activation at all");
                    record["verdict"] = refused ? "refused, nothing spent" : "NOT refused";
                    done = true;
                }
                else
                {
                    record["verdict"] = "recorded (the game may hand the scroll to another qualified party member)";
                    done = true;
                }

                ClearCircles(reader, circle);
            }

            if (expect == "umd" && row["passedOnAttempt"] == null && findings.Count == findingsBefore)
                findings.Add(prefix + "no Use Magic Device roll passed in " + ScrollUmdAttemptLimit + " attempts");
            CloseStashMenu();
            CloseServiceWindow();
            yield return GameSeconds(0.4);
        }

        /// <summary>The tooltip sentence of each alignment's scroll for one inventory character, against what that character's lists allow.</summary>
        private IEnumerable<object> TooltipSentences(JObject rows, UnitEntityData reader, Dictionary<string, ScrollCircle> circles, Dictionary<string, string> expected)
        {
            var row = new JObject { ["reader"] = reader.CharacterName };
            rows["tooltips"] = row;
            var items = new Dictionary<string, ItemEntity>();
            foreach (string alignment in expected.Keys) items[alignment] = NewScroll(circles[alignment].Scroll);
            foreach (object w in OpenInventoryFor(reader, row)) yield return w;
            foreach (KeyValuePair<string, string> pair in expected)
            {
                JObject sentence = TooltipSentence(items[pair.Key]);
                sentence["expected"] = pair.Value;
                sentence["needsUseMagicDevice"] = circles[pair.Key].Scroll.IsUnitNeedUMDForUse(reader.Descriptor);
                row[pair.Key] = sentence;
                if ((string)sentence["kind"] != pair.Value || (string)sentence["forCharacter"] != reader.CharacterName)
                    findings.Add("magic circle scroll: " + reader.CharacterName + ": the " + pair.Key + " scroll's tooltip reads \"" + sentence["text"] + "\" for " +
                        sentence["forCharacter"] + ", expected \"" + pair.Value + "\"");
            }

            CloseServiceWindow();
            yield return GameSeconds(0.4);
        }

        /// <summary>
        /// The stash slot's "Copy to Spellbook" button for a wizard who does not know the spell: clicked only when the
        /// right-click menu shows it enabled. One scroll is spent and her book gains the grouped spell (never an
        /// alignment child); a second alignment's scroll then shows no such button.
        /// </summary>
        private IEnumerable<object> CopyToSpellbook(JObject row, UnitEntityData scribe, BlueprintSpellbook spellbook, BlueprintAbility family, Dictionary<string, ScrollCircle> circles)
        {
            row["reader"] = scribe.CharacterName;
            Spellbook book = scribe.Descriptor.Spellbooks.FirstOrDefault(b => ReferenceEquals(b.Blueprint, spellbook));
            row["knewGroupedSpellBefore"] = book != null && book.IsKnown(family);
            ItemEntity good = NewScroll(circles["Good"].Scroll), law = NewScroll(circles["Law"].Scroll);
            foreach (object w in OpenInventoryFor(scribe, row)) yield return w;
            InventorySlot slot = null, second = null;
            float sought = Time.realtimeSinceStartup;
            yield return Until("the scrolls' stash slots", () => ((slot = StashSlot(good)) != null && (second = StashSlot(law)) != null) || Time.realtimeSinceStartup > sought + 6f, 10);
            int heldBefore = Held(circles["Good"].Scroll), knownBefore = book == null ? -1 : book.GetKnownSpells(3).Count();
            string copyText = MenuEntryText(slot, "CopyItem");
            row["copyEntryText"] = copyText;
            var first = new JObject();
            row["goodScroll"] = first;
            List<MenuButton> buttons = null;
            foreach (object w in RightClickStashSlot(slot, first, opened => buttons = opened, good)) yield return w;
            MenuButton copy = copyText == null ? null : buttons.FirstOrDefault(button => button.Text == copyText);
            bool offered = copy != null && copy.Button.IsInteractable();
            foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(scribe.CharacterName) + "-copy")) yield return w;
            bool clicked = offered && PointerClick(copy.Button.gameObject);
            if (!clicked) CloseStashMenu();
            for (int frame = 0; frame < 4; frame++) yield return null;
            var secondMenu = new JObject();
            row["lawScrollAfterwards"] = secondMenu;
            buttons = null;
            // The first scroll is gone and the stash may have rebuilt or rebound its widgets: the Law scroll's slot is
            // looked up again now, by the item it is bound to, and its own copy entry is read from that slot.
            InventorySlot secondNow = null;
            float soughtAgain = Time.realtimeSinceStartup;
            yield return Until("the Law scroll's stash slot after the first copy", () => (secondNow = StashSlot(law)) != null || Time.realtimeSinceStartup > soughtAgain + 6f, 10);
            secondMenu["slotFoundAgainAfterFirstCopy"] = secondNow != null;
            secondMenu["sameWidgetAsBeforeTheFirstCopy"] = secondNow != null && ReferenceEquals(secondNow, second);
            string secondCopyText = MenuEntryText(secondNow, "CopyItem");
            secondMenu["copyEntryText"] = secondCopyText;
            foreach (object w in RightClickStashSlot(secondNow, secondMenu, opened => buttons = opened, law)) yield return w;
            bool offeredAgain = buttons.Any(button => button.Button.IsInteractable() && ((secondCopyText != null && button.Text == secondCopyText) || (copyText != null && button.Text == copyText)));
            CloseStashMenu();
            UnitEntityData current = UIUtility.GetCurrentCharacter();
            var checks = new JObject
            {
                ["stashSlotsShown"] = slot != null && second != null,
                ["inventoryCharacterIsTheScribe"] = ReferenceEquals(current, scribe),
                ["firstScrollMenuOpened"] = (bool?)first["menuOpened"] == true,
                ["firstMenuIsTheGoodScrolls"] = (bool?)first["slotBoundToIntendedItemAtClick"] == true && (bool?)first["slotBoundToIntendedItemWhenMenuRead"] == true,
                ["copyShownEnabled"] = offered,
                ["copyClicked"] = clicked,
                ["groupedSpellLearned"] = book != null && book.IsKnown(family),
                ["noAlignmentChildLearned"] = book != null && !circles.Values.Any(c => book.IsKnown(c.Spell)),
                ["exactlyOneThirdLevelSpellAdded"] = book != null && book.GetKnownSpells(3).Count() == knownBefore + 1,
                ["oneScrollSpent"] = Held(circles["Good"].Scroll) == heldBefore - 1
            };
            // No further copy counts only on the Law scroll's own opened menu, on the slot found for it after the first
            // copy and bound to it at the click and when the menu was read (ScrollProbeVerdicts).
            foreach (KeyValuePair<string, bool> check in ScrollProbeVerdicts.NoSecondCopy(secondNow != null, (bool?)secondMenu["slotBoundToIntendedItemAtClick"] == true,
                (bool?)secondMenu["menuOpened"] == true, (bool?)secondMenu["slotBoundToIntendedItemWhenMenuRead"] == true, offeredAgain))
                checks[check.Key] = check.Value;
            row["scrollsHeld"] = heldBefore + "->" + Held(circles["Good"].Scroll);
            bool pass = AllHold(row, checks, "magic circle scroll: " + scribe.CharacterName + " copy: ", "expected one grouped spell copied from one scroll through the shown button");
            row["verdict"] = pass ? "one grouped spell copied from one scroll; no second copy offered" : "NOT copied as one grouped spell";
            CloseServiceWindow();
            yield return GameSeconds(0.4);
        }

        // ---- the belt route ----

        /// <summary>
        /// The reader's quick-items group on the action bar, as a player reaches it. The reader is already selected with
        /// the selection event and the scroll is already on the belt; the game fills the group itself. The group's header
        /// is clicked if the group is closed. Returns the group's own active slot bound to that reader and item, or null
        /// when the action bar shows none. Nothing is filled or bound here.
        /// </summary>
        private IEnumerable<object> QuickItemsSlot(UnitEntityData reader, ItemEntity item, JObject record, Action<ActionBarGroupSlot> found)
        {
            ActionBarGroupElement group = null;
            float sought = Time.realtimeSinceStartup;
            yield return Until("the quick-items group", () =>
            {
                group = Resources.FindObjectsOfTypeAll<ActionBarGroupElement>().FirstOrDefault(element => element != null &&
                    element.SlotType == ActionBarSlotType.Item && element.gameObject.scene.IsValid() && element.gameObject.activeInHierarchy);
                return group != null || Time.realtimeSinceStartup > sought + 6f;
            }, 10);
            record["quickItemsGroupShown"] = group != null;
            record["quickItemsGroupWasOpen"] = group != null && group.ToggleState;
            record["quickItemsHeaderFound"] = false;
            record["quickItemsHeaderActive"] = false;
            record["quickItemsHeaderInteractable"] = false;
            record["quickItemsHeaderClicked"] = false;
            record["quickItemsGroupOpen"] = group != null && group.ToggleState;
            if (group == null) { found(null); yield break; }
            if (!group.ToggleState)
            {
                // The header button wired to the group's own OnClick. A closed group is opened only by a pointer click
                // that this button receives while it is active and interactable; there is no other way in here.
                UiButton header = group.GetComponentsInChildren<UiButton>(true).FirstOrDefault(button =>
                {
                    for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                        if (ReferenceEquals(button.onClick.GetPersistentTarget(i), group) && button.onClick.GetPersistentMethodName(i) == "OnClick") return true;
                    return false;
                });
                bool active = header != null && header.gameObject.activeInHierarchy, interactable = active && header.IsInteractable();
                record["quickItemsHeaderFound"] = header != null;
                record["quickItemsHeaderActive"] = active;
                record["quickItemsHeaderInteractable"] = interactable;
                if (interactable)
                {
                    record["quickItemsHeaderClicked"] = PointerClick(header.gameObject);
                    if (scrollOpenedGroup == null) scrollOpenedGroup = group;
                    float clicked = Time.realtimeSinceStartup;
                    yield return Until("the quick-items group to open", () => group.ToggleState || Time.realtimeSinceStartup > clicked + 3f, 6);
                    yield return GameSeconds(0.4);
                }

                record["quickItemsGroupOpen"] = group.ToggleState;
                if (!group.ToggleState) { record["beltSlotShownInGroup"] = false; found(null); yield break; }
            }

            ActionBarGroupSlot slot = null;
            sought = Time.realtimeSinceStartup;
            yield return Until("the belt scroll's action-bar slot", () =>
            {
                slot = group.GetComponentsInChildren<ActionBarGroupSlot>(false).FirstOrDefault(candidate =>
                {
                    var mechanic = candidate == null ? null : candidate.MechanicSlot as MechanicActionBarSlotItem;
                    return mechanic != null && ReferenceEquals(mechanic.Item, item) && ReferenceEquals(mechanic.Unit, reader) && candidate.gameObject.activeInHierarchy;
                });
                return slot != null || Time.realtimeSinceStartup > sought + 6f;
            }, 10);
            record["beltSlotShownInGroup"] = slot != null;
            if (slot != null)
            {
                var bound = (MechanicActionBarSlotItem)slot.MechanicSlot;
                record["beltSlotReader"] = bound.Unit.CharacterName;
                record["beltSlotItem"] = bound.Item.Blueprint.name;
            }

            found(slot);
        }

        private static List<KeyValuePair<string, bool>> BeltGroupChecks(JObject record, bool selectedIsReader, bool slotShown)
        {
            return ScrollProbeVerdicts.BeltGroup(selectedIsReader, (bool?)record["quickItemsGroupShown"] == true, (bool?)record["quickItemsGroupWasOpen"] == true,
                (bool?)record["quickItemsHeaderFound"] == true, (bool?)record["quickItemsHeaderActive"] == true, (bool?)record["quickItemsHeaderInteractable"] == true,
                (bool?)record["quickItemsHeaderClicked"] == true, (bool?)record["quickItemsGroupOpen"] == true, slotShown);
        }

        /// <summary>
        /// One belt case: the reader is selected, the scroll goes into a quick slot, the quick-items group's visible slot
        /// for it is clicked, and the bearer is clicked with the selected ability; time runs until the circle arrives or
        /// the command ends. Expect "list", "umd" or "refused" (the slot is shown but disabled and its click starts
        /// nothing).
        /// </summary>
        private IEnumerable<object> BeltUse(JObject rows, string name, UnitEntityData reader, UnitEntityData bearer, ScrollCircle circle, string expect)
        {
            var row = new JObject { ["route"] = "belt quick slot", ["reader"] = reader.CharacterName, ["bearer"] = bearer.CharacterName, ["scroll"] = circle.Scroll.Name, ["expect"] = expect };
            rows[name] = row;
            string prefix = "magic circle scroll: " + reader.CharacterName + " " + name + ": ";
            int findingsBefore = findings.Count;
            SelectAsPlayer(reader);
            yield return GameSeconds(0.4);
            var item = (ItemEntityUsable)NewScroll(circle.Scroll);
            UsableSlot quick = reader.Body.QuickSlots.First(slot => !slot.HasItem);
            row["canInsert"] = quick.CanInsertItem(item);
            quick.InsertItem(item);
            row["beltHoldsScroll"] = quick.HasItem && ReferenceEquals(quick.Item, item);
            row["beltAbility"] = item.Ability == null ? null : item.Ability.Blueprint.name;
            yield return GameSeconds(0.4);
            var attempts = new JArray();
            row["attempts"] = attempts;
            bool done = false;
            for (int attempt = 1; attempt <= (expect == "umd" ? ScrollUmdAttemptLimit : 1) && !done; attempt++)
            {
                var record = new JObject { ["attempt"] = attempt };
                attempts.Add(record);
                int heldBefore = Held(circle.Scroll), castsBefore = scrollCasts.Casts.Count;
                string slotsBefore = SlotFingerprint(reader);
                bool selectedIsReader = Game.Instance.UI.SelectionManager.IsSingleSelected && ReferenceEquals(UIUtility.GetCurrentCharacter(), reader);
                record["selectedCharacterIsReader"] = selectedIsReader;
                ActionBarGroupSlot bar = null;
                foreach (object w in QuickItemsSlot(reader, item, record, slot => bar = slot)) yield return w;
                AbilityData data = item.Ability == null ? null : item.Ability.Data;
                bool active = bar != null && bar.MechanicSlot.IsPossibleActive;
                record["slotPossibleActive"] = active;
                record["slotCount"] = bar == null ? (JToken)null : bar.MechanicSlot.GetResource();
                record["abilityAvailable"] = data != null && data.IsAvailable;
                record["unavailableReason"] = data == null || data.IsAvailable ? null : data.GetUnavailableReason();
                record["needsUseMagicDevice"] = data != null && data.ShouldUseMagicDevice;
                if (attempt == 1) foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(reader.CharacterName) + "-" + name)) yield return w;
                Game.Instance.ClickEventsController.ClearPointerMode();
                bool slotClicked = bar != null && PointerClick(bar.Button.gameObject);
                record["slotClicked"] = slotClicked;
                AbilityData selected = Game.Instance.SelectedAbilityHandler.Ability;
                bool selectionStarted = selected != null && data != null && ReferenceEquals(selected, data);
                record["targetSelectionStartedFromSlot"] = selectionStarted;
                record["abilitySelectedAfterClick"] = selected == null ? null : selected.Blueprint.name;
                bool ordered = false;
                if (selectionStarted)
                {
                    record["canTargetBearer"] = selected.CanTarget(bearer);
                    ordered = Game.Instance.SelectedAbilityHandler.OnClick(bearer.View.gameObject, bearer.Position, 0);
                }

                record["castOrdered"] = ordered;
                if (ordered)
                {
                    float started = Time.realtimeSinceStartup;
                    yield return Until("the belt scroll's cast", () =>
                        bearer.Buffs.Enumerable.Any(buff => ReferenceEquals(buff.Blueprint, circle.Carrier)) ||
                        (Time.realtimeSinceStartup > started + 1.5f && reader.Commands.Empty && reader.Get<UnitPartTouch>() == null), 40);
                    yield return GameSeconds(0.5);
                }
                else for (int frame = 0; frame < 4; frame++) yield return null;

                JObject outcome = CircleOutcome(circle, bearer, castsBefore);
                record["outcome"] = outcome;
                record["scrollsHeld"] = heldBefore + "->" + Held(circle.Scroll);
                record["beltStillHoldsScroll"] = quick.HasItem && ReferenceEquals(quick.Item, item);
                record["readerSlots"] = slotsBefore == SlotFingerprint(reader) ? "unchanged" : slotsBefore + " -> " + SlotFingerprint(reader);

                var rules = (JArray)outcome["castRules"];
                // The belt casts the scroll's own spell with the scroll as its source item, then the touch delivery.
                JObject itemRule = rules.OfType<JObject>().FirstOrDefault(rule => (string)rule["sourceItem"] == circle.Scroll.name && (string)rule["ability"] == circle.Spell.name);
                bool delivered = rules.OfType<JObject>().Any(rule => (string)rule["ability"] == circle.Delivery.name && (string)rule["initiator"] == reader.CharacterName && (bool)rule["success"]);
                bool circleArrived = CircleArrived(outcome), spentOne = Held(circle.Scroll) == heldBefore - 1, spentNone = Held(circle.Scroll) == heldBefore;
                var checks = new JObject { ["beltHoldsScroll"] = (bool)row["beltHoldsScroll"] };
                foreach (KeyValuePair<string, bool> check in BeltGroupChecks(record, selectedIsReader, bar != null)) checks[check.Key] = check.Value;
                if (expect == "list" || expect == "umd")
                {
                    checks["slotEnabled"] = active;
                    checks["slotClicked"] = slotClicked;
                    checks["targetSelectionStartedFromSlot"] = selectionStarted;
                    checks["castOrderedOnBearer"] = ordered;
                }

                if (expect == "list")
                {
                    checks["itemCastByTheReader"] = itemRule != null && (string)itemRule["initiator"] == reader.CharacterName && (bool)itemRule["success"];
                    checks["noUseMagicDeviceRoll"] = !rules.OfType<JObject>().Any(rule => (bool)rule["useMagicDeviceRolled"]);
                    checks["touchDelivered"] = delivered;
                    checks["namedCircleOnBearerAtCl5For50Minutes"] = circleArrived;
                    checks["circleCastByTheReader"] = (string)outcome["caster"] == reader.CharacterName;
                    checks["oneScrollSpent"] = spentOne;
                    checks["spellSlotsUnchanged"] = slotsBefore == SlotFingerprint(reader);
                    bool read = AllHold(record, checks, prefix, "expected the reader to read it from the belt through a class list without a Use Magic Device roll");
                    record["verdict"] = read ? "read through the class list" : "NOT read through the class list";
                    done = true;
                }
                else if (expect == "umd")
                {
                    bool rolled = itemRule != null && (bool)itemRule["useMagicDeviceRolled"] && (string)itemRule["initiator"] == reader.CharacterName;
                    bool passed = rolled && (bool)itemRule["useMagicDevice"]["passed"];
                    checks["useMagicDeviceRolledByTheReader"] = rolled;
                    if (rolled && !passed)
                    {
                        checks["failedRollCreatesNoCircle"] = (int)outcome["carriersOnBearer"] == 0;
                        checks["failedRollKeepsTheScroll"] = spentNone;
                        bool consistent = AllHold(record, checks, prefix, "a failed Use Magic Device roll must create nothing and keep the scroll");
                        record["verdict"] = "Use Magic Device roll failed";
                        done = !consistent;
                    }
                    else
                    {
                        checks["rollPassed"] = passed;
                        checks["touchDelivered"] = delivered;
                        checks["namedCircleOnBearerAtCl5For50Minutes"] = circleArrived;
                        checks["circleCastByTheReader"] = (string)outcome["caster"] == reader.CharacterName;
                        checks["oneScrollSpent"] = spentOne;
                        checks["spellSlotsUnchanged"] = slotsBefore == SlotFingerprint(reader);
                        bool read = AllHold(record, checks, prefix, "expected a genuine Use Magic Device roll and, on a pass, the circle");
                        record["verdict"] = read ? "read with a passed Use Magic Device roll" : "NOT read with Use Magic Device";
                        if (read) row["passedOnAttempt"] = attempt;
                        done = true;
                    }
                }
                else
                {
                    // The slot is shown, disabled; it receives the click a player can make, and afterwards no ability at
                    // all may be selected (ScrollProbeVerdicts).
                    foreach (KeyValuePair<string, bool> check in ScrollProbeVerdicts.BeltRefusal(bar != null, active, slotClicked, selected != null, rules.Count,
                        (int)outcome["carriersOnBearer"], spentNone)) checks[check.Key] = check.Value;
                    bool refused = AllHold(record, checks, prefix, "expected a disabled belt slot and no activation at all");
                    record["verdict"] = refused ? "refused, nothing spent" : "NOT refused";
                    done = true;
                }

                ClearCircles(bearer, circle);
                reader.Commands.InterruptAll(true);
                reader.Remove<UnitPartTouch>();
                ClearCooldown(reader);
                if (!done) yield return GameSeconds(0.5);
            }

            if (expect == "umd" && row["passedOnAttempt"] == null && findings.Count == findingsBefore)
                findings.Add(prefix + "no Use Magic Device roll passed in " + ScrollUmdAttemptLimit + " attempts");
            Game.Instance.ClickEventsController.ClearPointerMode();
            if (quick.HasItem && ReferenceEquals(quick.Item, item)) quick.RemoveItem();
            yield return GameSeconds(0.3);
        }

        // ---- outcomes ----

        private static JArray Stills(JObject row)
        {
            var stills = row["stills"] as JArray;
            if (stills == null) row["stills"] = stills = new JArray();
            return stills;
        }

        private static string Slug(string name) => new string((name ?? "unit").ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());

        private static Buff[] Carriers(UnitEntityData bearer, ScrollCircle circle)
        {
            return bearer.Buffs.Enumerable.Where(buff => ReferenceEquals(buff.Blueprint, circle.Carrier)).ToArray();
        }

        private static void ClearCircles(UnitEntityData bearer, ScrollCircle circle)
        {
            foreach (Buff buff in Carriers(bearer, circle)) buff.Remove();
        }

        private static bool CircleArrived(JObject outcome)
        {
            return (int)outcome["carriersOnBearer"] == 1 && (int?)outcome["casterLevel"] == 5 && Math.Abs((double)outcome["secondsLeft"] - 3000.0) <= 15.0;
        }

        /// <summary>What reached the bearer, and the cast rules the game resolved since the mark.</summary>
        private JObject CircleOutcome(ScrollCircle circle, UnitEntityData bearer, int castsBefore)
        {
            Buff[] carriers = Carriers(bearer, circle);
            var rules = new JArray();
            for (int index = castsBefore; index < scrollCasts.Casts.Count; index++) rules.Add(scrollCasts.Casts[index].DeepClone());
            var outcome = new JObject { ["bearer"] = bearer.CharacterName, ["carriersOnBearer"] = carriers.Length, ["castRules"] = rules };
            if (carriers.Length == 1)
            {
                Buff carrier = carriers[0];
                outcome["carrier"] = carrier.Blueprint.name;
                outcome["carrierName"] = carrier.Name;
                outcome["casterLevel"] = carrier.Context.Params == null ? (JToken)null : carrier.Context.Params.CasterLevel;
                outcome["secondsLeft"] = Math.Round(carrier.TimeLeft.TotalSeconds, 1);
                outcome["caster"] = carrier.Context.MaybeCaster == null ? null : carrier.Context.MaybeCaster.CharacterName;
            }

            return outcome;
        }

        // ---- the wizard's own prepared cast ----

        private IEnumerable<object> PreparedCast(JObject rows, UnitEntityData wizard, Spellbook book, BlueprintAbility family, ScrollCircle circle, UnitEntityData bearer)
        {
            var row = new JObject { ["route"] = "prepared level-3 slot, alignment chosen at cast", ["caster"] = wizard.CharacterName, ["bearer"] = bearer.CharacterName };
            rows["preparedEvil"] = row;
            row["memorized"] = book.Memorize(new AbilityData(family, book));
            book.Rest();
            SpellSlot slot = book.GetMemorizedSpells(3).FirstOrDefault(s => s.Available && s.Spell != null && ReferenceEquals(s.Spell.Blueprint, family));
            row["preparedSlotReady"] = slot != null;
            if (slot == null) { findings.Add("magic circle scroll: the wizard could not prepare the grouped spell in a level-3 slot"); yield break; }
            var barSlot = new MechanicActionBarSlotMemorizedSpell { SpellSlot = slot, Unit = wizard };
            AbilityData variant = barSlot.GetConvertedAbilityData().FirstOrDefault(data => ReferenceEquals(data.Blueprint, circle.Spell));
            row["variantOffered"] = variant != null;
            if (variant == null) { findings.Add("magic circle scroll: the prepared grouped spell offers no " + circle.Alignment + " choice"); yield break; }
            row["variantAvailable"] = variant.IsAvailable;
            row["unavailableReason"] = variant.IsAvailable ? null : variant.GetUnavailableReason();
            int castsBefore = scrollCasts.Casts.Count;
            SelectAsPlayer(wizard);
            Game.Instance.ClickEventsController.ClearPointerMode();
            Game.Instance.SelectedAbilityHandler.SetAbility(variant);
            bool ordered = Game.Instance.SelectedAbilityHandler.OnClick(bearer.View.gameObject, bearer.Position, 0);
            row["castOrdered"] = ordered;
            if (ordered)
            {
                float started = Time.realtimeSinceStartup;
                yield return Until("the prepared cast", () =>
                    bearer.Buffs.Enumerable.Any(buff => ReferenceEquals(buff.Blueprint, circle.Carrier)) ||
                    (Time.realtimeSinceStartup > started + 1.5f && wizard.Commands.Empty && wizard.Get<UnitPartTouch>() == null), 40);
                yield return GameSeconds(0.5);
            }

            JObject outcome = CircleOutcome(circle, bearer, castsBefore);
            row["outcome"] = outcome;
            row["slotSpent"] = !slot.Available;
            bool cast = (int)outcome["carriersOnBearer"] == 1 && (int?)outcome["casterLevel"] == book.CasterLevel &&
                (string)outcome["caster"] == wizard.CharacterName && !slot.Available;
            row["verdict"] = cast ? "cast from one prepared slot" : "NOT cast";
            if (!cast) findings.Add("magic circle scroll: the wizard's prepared cast against " + circle.Alignment + " did not create the circle from one slot");
            ClearCircles(bearer, circle);
            wizard.Commands.InterruptAll(true);
            wizard.Remove<UnitPartTouch>();
            ClearCooldown(wizard);
            // The same preparation is restored, so that a later scroll use can be shown to leave it alone.
            book.Rest();
            row["slotsAfterRest"] = SlotFingerprint(wizard);
            Game.Instance.ClickEventsController.ClearPointerMode();
            yield return GameSeconds(0.3);
        }

        // ---- the native scroll, same reader and targets ----

        /// <summary>The buffs, by instance, of every actor in the scene except the intended recipient, before a control cast.</summary>
        private Dictionary<UnitEntityData, List<ScrollProbeVerdicts.BuffObservation>> OtherActorsBuffs(UnitEntityData recipient)
        {
            return Game.Instance.State.Units.Where(unit => unit != null && !ReferenceEquals(unit, recipient)).Distinct().ToDictionary(unit => unit, BuffState);
        }

        /// <summary>
        /// After the control cast and the removal of its effect on the recipient. Every other actor's buffs are compared
        /// by instance, caster and absolute expiry (ScrollProbeVerdicts.BuffChanges). A new buff from a probe character
        /// on another actor is removed and reported. An earlier buff of another actor that the cast replaced, removed
        /// or re-timed cannot be given back: it fails the control and is kept for the release report, which fails the
        /// isolation verdict. The retained party member must be exactly unchanged. What the scene's actors change by
        /// themselves is listed apart.
        /// </summary>
        private bool OtherActorsUnchanged(JObject row, UnitEntityData reader, UnitEntityData recipient, Dictionary<UnitEntityData, List<ScrollProbeVerdicts.BuffObservation>> before,
            IEnumerable<Buff> gainedByRecipient)
        {
            var control = new HashSet<string>(gainedByRecipient.Select(buff => buff.Blueprint.AssetGuid));
            foreach (string blueprint in control) scrollProbeBuffBlueprints.Add(blueprint);
            string[] casters = ProbeCasterIds();
            JArray attributable = new JArray(), unrestorable = new JArray(), scene = new JArray();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            bool retainedSeen = false, retainedUnchanged = false;
            foreach (UnitEntityData unit in before.Keys.Where(unit => unit.IsInState).ToList())
            {
                ScrollProbeVerdicts.BuffChangeReport report = ScrollProbeVerdicts.BuffChanges(before[unit], BuffState(unit), casters, control);
                foreach (string change in report.Attributable) attributable.Add(unit.CharacterName + ": " + change);
                foreach (string change in report.SceneOwn) scene.Add(unit.CharacterName + ": " + change);
                foreach (string change in report.Unrestorable)
                {
                    unrestorable.Add(unit.CharacterName + ": " + change);
                    scrollUnrestorable.Add(unit.CharacterName + " (control cast by " + reader.CharacterName + "): " + change);
                }

                if (ReferenceEquals(unit, main)) { retainedSeen = true; retainedUnchanged = report.Unchanged; }
                // The probe's own new buffs on this actor are taken off again.
                var earlier = new HashSet<string>(before[unit].Select(buff => buff.Instance));
                foreach (Buff buff in unit.Buffs.Enumerable.Where(buff => !earlier.Contains(Identity(buff, "b")) && buff.Context != null && scrollParty.Contains(buff.Context.MaybeCaster)).ToArray())
                    buff.Remove();
            }

            row["otherActorsChecked"] = before.Count;
            row["buffComparison"] = "by instance, caster and absolute expiry";
            row["effectsOfTheCastOnOtherActors"] = attributable;
            row["changesTheCleanupCannotRestore"] = unrestorable;
            row["sceneOwnBuffChangesMeanwhile"] = scene;
            row["retainedPartyMember"] = main == null ? null : main.CharacterName;
            row["retainedPartyMemberMetresFromRecipient"] = main == null ? (JToken)null : Math.Round((main.Position - recipient.Position).magnitude, 1);
            row["retainedPartyMemberBuffs"] = main == null || !before.ContainsKey(main) ? null : new JArray(before[main].Select(buff => (object)(buff.Name + " until " + buff.EndTicks)).ToArray());
            row["retainedPartyMemberBuffsUnchanged"] = retainedSeen && retainedUnchanged;
            // The cast's own check has run; what it found that cannot be given back is already kept for release.
            scrollPendingControl = null;
            return attributable.Count == 0 && retainedSeen && retainedUnchanged;
        }

        private static Buff[] BuffsFrom(UnitEntityData bearer, UnitEntityData caster, HashSet<Buff> before)
        {
            return bearer.Buffs.Enumerable.Where(buff => !before.Contains(buff) && buff.Context != null && ReferenceEquals(buff.Context.MaybeCaster, caster)).ToArray();
        }

        private IEnumerable<object> NativeInventoryUse(JObject rows, string name, UnitEntityData reader, BlueprintItemEquipmentUsable scroll)
        {
            var row = new JObject { ["route"] = "inventory right-click Use (native scroll)", ["reader"] = reader.CharacterName, ["scroll"] = scroll.Name };
            rows[name] = row;
            ItemEntity item = NewScroll(scroll);
            foreach (object w in OpenInventoryFor(reader, row)) yield return w;
            InventorySlot slot = null;
            float sought = Time.realtimeSinceStartup;
            yield return Until("the native scroll's stash slot", () => (slot = StashSlot(item)) != null || Time.realtimeSinceStartup > sought + 6f, 10);
            JObject tooltip = TooltipSentence(item);
            row["tooltip"] = tooltip;
            int heldBefore = Held(scroll), castsBefore = scrollCasts.Casts.Count;
            var buffsBefore = new HashSet<Buff>(reader.Buffs.Enumerable);
            Dictionary<UnitEntityData, List<ScrollProbeVerdicts.BuffObservation>> othersBefore = OtherActorsBuffs(reader);
            scrollPendingControl = othersBefore;
            UnitEntityData current = UIUtility.GetCurrentCharacter(), best = item.GetBestAvailableUser();
            row["nominatedReader"] = best == null ? null : best.CharacterName;
            string useText = MenuEntryText(slot, "UseItem");
            List<MenuButton> buttons = null;
            foreach (object w in RightClickStashSlot(slot, row, opened => buttons = opened)) yield return w;
            MenuButton use = useText == null ? null : buttons.FirstOrDefault(button => button.Text == useText);
            bool offered = use != null && use.Button.IsInteractable();
            foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(reader.CharacterName) + "-" + name)) yield return w;
            bool clicked = offered && PointerClick(use.Button.gameObject);
            if (!clicked) CloseStashMenu();
            for (int frame = 0; frame < 4; frame++) yield return null;
            Buff[] gained = BuffsFrom(reader, reader, buffsBefore);
            row["buffsGained"] = new JArray(gained.Select(buff => (object)buff.Blueprint.name).ToArray());
            row["scrollsHeld"] = heldBefore + "->" + Held(scroll);
            var rules = new JArray();
            for (int index = castsBefore; index < scrollCasts.Casts.Count; index++) rules.Add(scrollCasts.Casts[index].DeepClone());
            row["castRules"] = rules;
            if (scrollHoldAtPendingControl != null)
            {
                // The interruption check: the control was dispatched and its own check (below) has not run. The step's
                // timeout ends the script here, through the probe's release.
                JObject held = scrollHoldAtPendingControl;
                held["useClicked"] = clicked;
                held["controlCastRules"] = rules.Count;
                held["controlEffectOnTheReader"] = gained.Length > 0;
                held["actorsInTheSnapshotBeforeTheClick"] = othersBefore.Count;
                held["snapshotAwaitsTheCastsOwnCheck"] = ReferenceEquals(scrollPendingControl, othersBefore);
                held["reached"] = true;
                ScrollLastHold = held.ToString(Newtonsoft.Json.Formatting.None);
                yield return Until("the pending control cast's hold", () => false, 3600);
                yield break;
            }

            var checks = new JObject
            {
                ["stashSlotShown"] = slot != null, ["inventoryCharacterIsReader"] = ReferenceEquals(current, reader),
                ["tooltipSaysCanBeUsed"] = (string)tooltip["kind"] == "can be used", ["useShownEnabled"] = offered, ["useClicked"] = clicked,
                ["gameNominatesTheReader"] = ReferenceEquals(best, reader),
                ["itemCastByTheReader"] = rules.OfType<JObject>().Any(rule => (string)rule["sourceItem"] == scroll.name && (string)rule["initiator"] == reader.CharacterName && (bool)rule["success"]),
                ["noUseMagicDeviceRoll"] = !rules.OfType<JObject>().Any(rule => (bool)rule["useMagicDeviceRolled"]),
                ["effectOnTheReader"] = gained.Length > 0, ["oneScrollSpent"] = Held(scroll) == heldBefore - 1
            };
            checks["noEffectOnAnyOtherActorAndRetainedAllyUnchanged"] = OtherActorsUnchanged(row, reader, reader, othersBefore, gained);
            foreach (Buff buff in gained) buff.Remove();
            bool read = AllHold(row, checks, "magic circle scroll: " + reader.CharacterName + " " + name + ": ", "expected the native control scroll to be read from the inventory");
            row["verdict"] = read ? "read through the class list" : "NOT read";
            CloseServiceWindow();
            yield return GameSeconds(0.4);
        }

        private IEnumerable<object> NativeBeltUse(JObject rows, string name, UnitEntityData reader, UnitEntityData bearer, BlueprintItemEquipmentUsable scroll)
        {
            var row = new JObject { ["route"] = "belt quick slot (native scroll)", ["reader"] = reader.CharacterName, ["bearer"] = bearer.CharacterName, ["scroll"] = scroll.Name };
            rows[name] = row;
            SelectAsPlayer(reader);
            yield return GameSeconds(0.4);
            var item = (ItemEntityUsable)NewScroll(scroll);
            UsableSlot quick = reader.Body.QuickSlots.First(slot => !slot.HasItem);
            quick.InsertItem(item);
            yield return GameSeconds(0.4);
            int heldBefore = Held(scroll), castsBefore = scrollCasts.Casts.Count;
            var buffsBefore = new HashSet<Buff>(bearer.Buffs.Enumerable);
            Dictionary<UnitEntityData, List<ScrollProbeVerdicts.BuffObservation>> othersBefore = OtherActorsBuffs(bearer);
            scrollPendingControl = othersBefore;
            bool selectedIsReader = Game.Instance.UI.SelectionManager.IsSingleSelected && ReferenceEquals(UIUtility.GetCurrentCharacter(), reader);
            ActionBarGroupSlot bar = null;
            foreach (object w in QuickItemsSlot(reader, item, row, slot => bar = slot)) yield return w;
            AbilityData data = item.Ability == null ? null : item.Ability.Data;
            bool active = bar != null && bar.MechanicSlot.IsPossibleActive;
            foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(reader.CharacterName) + "-" + name)) yield return w;
            Game.Instance.ClickEventsController.ClearPointerMode();
            bool slotClicked = bar != null && PointerClick(bar.Button.gameObject);
            AbilityData selected = Game.Instance.SelectedAbilityHandler.Ability;
            bool selectionStarted = selected != null && data != null && ReferenceEquals(selected, data);
            bool ordered = selectionStarted && Game.Instance.SelectedAbilityHandler.OnClick(bearer.View.gameObject, bearer.Position, 0);
            if (ordered)
            {
                float started = Time.realtimeSinceStartup;
                yield return Until("the native belt scroll's cast", () => BuffsFrom(bearer, reader, buffsBefore).Length > 0 ||
                    (Time.realtimeSinceStartup > started + 1.5f && reader.Commands.Empty && reader.Get<UnitPartTouch>() == null), 40);
                yield return GameSeconds(0.5);
            }

            Buff[] gained = BuffsFrom(bearer, reader, buffsBefore);
            row["buffsGained"] = new JArray(gained.Select(buff => (object)buff.Blueprint.name).ToArray());
            row["scrollsHeld"] = heldBefore + "->" + Held(scroll);
            var rules = new JArray();
            for (int index = castsBefore; index < scrollCasts.Casts.Count; index++) rules.Add(scrollCasts.Casts[index].DeepClone());
            row["castRules"] = rules;
            var checks = Checks(BeltGroupChecks(row, selectedIsReader, bar != null));
            bool othersUnchanged = OtherActorsUnchanged(row, reader, bearer, othersBefore, gained);
            foreach (Buff buff in gained) buff.Remove();
            foreach (KeyValuePair<string, JToken> check in new JObject
            {
                ["noEffectOnAnyOtherActorAndRetainedAllyUnchanged"] = othersUnchanged,
                ["slotEnabled"] = active, ["slotClicked"] = slotClicked,
                ["targetSelectionStartedFromSlot"] = selectionStarted, ["castOrderedOnBearer"] = ordered,
                ["itemCastByTheReader"] = rules.OfType<JObject>().Any(rule => (string)rule["sourceItem"] == scroll.name && (string)rule["initiator"] == reader.CharacterName && (bool)rule["success"]),
                ["noUseMagicDeviceRoll"] = !rules.OfType<JObject>().Any(rule => (bool)rule["useMagicDeviceRolled"]),
                ["effectOnTheBearer"] = gained.Length > 0, ["oneScrollSpent"] = Held(scroll) == heldBefore - 1
            }) checks[check.Key] = check.Value;
            bool read = AllHold(row, checks, "magic circle scroll: " + reader.CharacterName + " " + name + ": ", "expected the native control scroll to be read from the belt");
            row["verdict"] = read ? "read through the class list" : "NOT read";
            reader.Commands.InterruptAll(true);
            reader.Remove<UnitPartTouch>();
            ClearCooldown(reader);
            Game.Instance.ClickEventsController.ClearPointerMode();
            if (quick.HasItem && ReferenceEquals(quick.Item, item)) quick.RemoveItem();
            yield return GameSeconds(0.3);
        }
    }
}
