using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Review round 2 corrections observed natively: the desktop click with Reload Firearm as auto-use and two pistols
    /// (R2-F1), an order captured before a misfire after the pistol's recovery (R1-F4), a reload whose ammunition mode
    /// changes while its reaction is outstanding (R2-F2), a queued Quick Clear whose selection changes before delivery
    /// and an armed Stunning Shot bound to the off-hand pistol (R1-F1), and mid-sequence loss of handling (R1-F16).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolRound3()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["round3"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("autoUseClick", rows, () => AutoUseClickCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("staleAfterRecovery", rows, () => StaleAfterRecoveryCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("repricing", rows, () => RepricingCase(from, rows))) yield return w;
                foreach (object w in Round2Step("boundDeeds", rows, () => BoundDeedsCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("handlingLoss", rows, () => HandlingLossCase(from, to, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        // ---- R2-F1: the native desktop click with auto-use ----

        private IEnumerable<object> AutoUseClickCase(Vector3 from, Vector3 to, JObject rows)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            bool grantedReload = main.Descriptor.Abilities.GetAbility(reloadBlueprint) == null;
            if (grantedReload) main.Descriptor.AddFact(reloadBlueprint);
            // A legal loading hand with two pistols: Amateur Gunslinger (a grit pool), Gun Twirling and Quick Draw.
            var addedFeats = new List<Feature>();
            var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ?? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            foreach (string guid in new[] { AmateurGunslingerFeat, DazzlingDisplayFeature, GunTwirlingFeat, quickDraw.AssetGuid })
            {
                var feat = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid);
                if (feat != null && !main.Descriptor.HasFact(feat)) addedFeats.Add(main.Descriptor.Progression.Features.AddFeature(feat));
            }
            addedFeats.Add(AddFeat(main, WeaponFocusParametrized, PistolFocusParam()));
            main.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 10);
            observer.Shooters.Add(main);
            var priorAutoUse = main.AutoUseAbility;
            bool priorBrain = main.IsBrainActive;
            foreach (bool bothEmpty in new[] { false, true })
            {
                string key = bothEmpty ? "autoUseClick-bothEmpty" : "autoUseClick-offHandEmpty";
                var row = new JObject();
                rows[key] = row;
                Game.Instance.IsPaused = true;
                row["fixture"] = "fixture main character (selectable party member) with two early pistols and Reload Firearm as auto-use; native ClickUnitHandler.OnClick on the enemy";
                var ammunition = new AmmunitionScope();
                UnitEntityData target = SpawnHostile(main, main.Position + (to - from).normalized * 5f);
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                ItemEntityWeapon primary = new ItemEntityWeapon(Firearm("Pistol")), secondary = new ItemEntityWeapon(Firearm("Pistol"));
                try
                {
                    main.IsBrainActive = false;
                    if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                    if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                    main.Body.PrimaryHand.InsertItem(primary);
                    main.Body.SecondaryHand.InsertItem(secondary);
                    main.View.HandsEquipment.UpdateAll();
                    ammunition.Exactly(4, 4, 0);
                    SetRounds(primary, !bothEmpty);
                    SetRounds(secondary, false);
                    main.AutoUseAbility = new AbilityData(main.Descriptor.Abilities.GetAbility(reloadBlueprint));
                    Fight(main, target);
                    yield return GameSeconds(0.5);
                    Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                    row["selected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Contains(main);
                    row["autoUseAvailable"] = main.GetAvailableAutoUseAbility() != null;
                    row["gritBefore"] = main.Descriptor.Resources.GetResourceAmount(Blueprint<BlueprintAbilityResource>("grit"));
                    row["ammunitionBefore"] = ammunition.Counts();
                    int before = observer.Shots.Count;
                    main.CombatState.Cooldown.StandardAction = 0f;
                    main.CombatState.Cooldown.MoveAction = 0f;
                    bool handled = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                    row["clickHandled"] = handled;
                    UnitCommand retained = main.Commands.Raw.FirstOrDefault(c => c != null && !c.IsFinished);
                    row["commandRetained"] = retained == null ? null : retained.GetType().Name;
                    row["commandTarget"] = retained == null || retained.Target == null || retained.Target.Unit == null ? null :
                        (ReferenceEquals(retained.Target.Unit, target) ? "enemy" : ReferenceEquals(retained.Target.Unit, main) ? "self" : "other");
                    double started = Now();
                    yield return Until(key, () => retained == null || retained.IsFinished || Now() > started + 10, 30);
                    yield return GameSeconds(0.5);
                    row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(main, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
                    row["after"] = Pair(primary, secondary);
                    row["ammunitionAfter"] = ammunition.Counts();
                }
                finally
                {
                    ammunition.Dispose();
                    main.Commands.InterruptAll(true);
                    if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                    if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                    primary.Dispose();
                    secondary.Dispose();
                }
                observer.Units.Remove(target);
                RemoveWitness(target);
                spawned.Remove(target);
            }
            if (priorPrimary != null && priorPrimary.Collection != null) main.Body.PrimaryHand.InsertItem(priorPrimary);
            if (priorSecondary != null && priorSecondary.Collection != null) main.Body.SecondaryHand.InsertItem(priorSecondary);
            main.AutoUseAbility = priorAutoUse;
            main.IsBrainActive = priorBrain;
            observer.Shooters.Remove(main);
            foreach (Feature feat in addedFeats) if (feat != null) main.Descriptor.Progression.Features.RemoveFact(feat);
            if (grantedReload) main.Descriptor.RemoveFact(main.Descriptor.Abilities.GetAbility(reloadBlueprint));
        }

        // ---- R1-F4: a pre-misfire order after recovery ----

        private IEnumerable<object> StaleAfterRecoveryCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["staleAfterRecovery"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("StaleRecoveryWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            Type orders = Product("KingmakerGunslinger.Firing.NativeFirearmAttackOrder");
            Type suppression = Product("KingmakerGunslinger.Firing.BrokenSequenceSuppressionRuntime");
            Func<UnitCommand> construct = () => (UnitCommand)orders.GetMethod("CreateAttack", Any).Invoke(null, new object[] { actor, target });
            Action<UnitCommand> submit = command =>
            {
                object invocation = orders.GetMethod("BeginInput", Any).Invoke(null, null);
                orders.GetMethod("Submit", Any).Invoke(null, new object[] { actor.Commands, command, invocation });
                orders.GetMethod("CompleteInput", Any).Invoke(null, new[] { invocation });
                orders.GetMethod("EndInput", Any).Invoke(null, new[] { invocation });
            };
            Func<ItemEntityWeapon, JObject> flags = item => new JObject
            {
                ["suppressed"] = (bool)suppression.GetMethod("IsSuppressed", Any).Invoke(null, new object[] { actor, item }),
                ["epoch"] = (int)suppression.GetMethod("GetDegradationEpoch", Any).Invoke(null, new object[] { actor, item })
            };
            try
            {
                Fight(actor, target);
                SetRounds(primary, true);
                SetRounds(secondary, true);
                yield return GameSeconds(0.4);
                UnitCommand stale = construct();
                suppression.GetMethod("OnCommittedDegradation", Any).Invoke(null, new object[] { actor, primary });
                row["primaryAfterMisfire"] = flags(primary);
                // The pistol is cleared to Normal and the committed recovery releases its locks; it is loaded again.
                SetState(primary, StateOf(1, "Normal"));
                row["locksReleasedByRecovery"] = (int)suppression.GetMethod("OnCommittedRecovery", Any).Invoke(null, new object[] { primary });
                row["primaryAfterRecovery"] = flags(primary);
                foreach (var pair in new[] { new KeyValuePair<string, UnitCommand>("orderBuiltBeforeMisfire", stale), new KeyValuePair<string, UnitCommand>("freshOrder", null) })
                {
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                    UnitCommand command = pair.Value ?? construct();
                    var sub = new JObject();
                    row[pair.Key] = sub;
                    int before = observer.Shots.Count;
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    command.IgnoreCooldown(null);
                    submit(command);
                    double started = Now();
                    yield return Until(pair.Key, () => command.IsFinished || Now() > started + 10, 30);
                    yield return GameSeconds(0.3);
                    sub["commandResult"] = command.Result.ToString();
                    sub["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
                    sub["after"] = Pair(primary, secondary);
                }
            }
            finally { }
            ReleaseWitness(actor, target);
        }

        // ---- R2-F2: ammunition mode changed while a reload's reaction is outstanding ----

        private IEnumerable<object> RepricingCase(Vector3 from, JObject rows)
        {
            foreach (bool change in new[] { true, false })
            {
                string key = change ? "repricing-modeChangedDuringReaction" : "repricing-unchangedControl";
                var row = new JObject();
                rows[key] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = Gunslinger("RepriceWitness", from, 1, 20);
                UnitEntityData hostile = SpawnHostile(actor, from + Vector3.forward * 1.3f);
                hostile.IsBrainActive = false;
                actor.IsBrainActive = false;
                hostile.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
                hostile.View.HandsEquipment.UpdateAll();
                ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                var ammunition = new AmmunitionScope();
                try
                {
                    AddFeat(actor, RapidReloadPistolChoice);
                    PaperMode(actor, true);
                    ammunition.Exactly(4, 4, 4);
                    SetRounds(pistol, false);
                    Fight(actor, hostile);
                    if (!hostile.Memory.Contains(actor)) hostile.Memory.Add(actor);
                    hostile.Memory.Add(actor).Visible = true;
                    yield return Until("engagement", () => actor.CombatState.IsEngaged && hostile.CombatState.CanActInCombat, 10);
                    hostile.CombatState.AttackOfOpportunityCount = hostile.Descriptor.Stats.AttackOfOpportunityCount.ModifiedValue;
                    row["evaluationBefore"] = EvaluateReload(actor);
                    row["ammunitionBefore"] = ammunition.Counts();
                    var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    UnitUseAbility use = Use(actor, reload, actor, row);
                    row["commandType"] = use.Type.ToString();
                    if (change)
                    {
                        yield return Until("reload delivery begins", () => use.ExecutionProcess != null || use.IsFinished, 10);
                        PaperMode(actor, false);
                        row["paperModeTurnedOffDuringReaction"] = true;
                    }
                    double started = Now();
                    yield return Until(key, () => (use.IsFinished && use.ExecutionProcess != null && use.ExecutionProcess.IsEnded) || Now() > started + 12, 30);
                    row["result"] = Used(use);
                    row["pistolAfter"] = Loaded(pistol);
                    row["ammunitionAfter"] = ammunition.Counts();
                }
                finally
                {
                    ammunition.Dispose();
                }
                ReleaseWitness(actor, hostile);
            }
        }

        // ---- R1-F1: bound queued and armed deeds ----

        private IEnumerable<object> BoundDeedsCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["boundDeeds"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("BoundDeedWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 15);
            object gunslinger = ProductStatic(Bootstrap, "GunslingerClass");
            try
            {
                yield return GameSeconds(0.3);
                // Quick Clear created with the off hand chosen, the choice switched back before delivery.
                SetState(primary, StateOf(0, "Broken"));
                SetState(secondary, StateOf(0, "Broken"));
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                var quickClear = (BlueprintAbility)Member(Member(gunslinger, "QuickClear"), "StandardAbility");
                var clear = new JObject();
                row["quickClearChoiceChangedBeforeDelivery"] = clear;
                actor.CombatState.Cooldown.StandardAction = 0f;
                UnitUseAbility use = Use(actor, quickClear, actor, clear);
                SelectionToggle(actor).IsOn = false;
                double started = Now();
                yield return Until("bound quick clear", () => (use.IsFinished && use.ExecutionProcess != null && use.ExecutionProcess.IsEnded) || Now() > started + 10, 30);
                clear["result"] = Used(use);
                clear["after"] = Pair(primary, secondary);

                // Stunning Shot armed with the off hand chosen; a main-hand shot first, then an off-hand shot.
                object stunning = Member(gunslinger, "StunningShot");
                actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(stunning, "Feature"));
                var arm = (BlueprintAbility)Member(stunning, "Ability");
                var marker = (BlueprintBuff)Member(stunning, "ArmedMarker");
                var armed = new JObject();
                row["stunningShotArmedForOffHand"] = armed;
                armed["granted"] = actor.Descriptor.Abilities.GetAbility(arm) != null;
                SetState(primary, StateOf(1, "Normal"));
                SetState(secondary, StateOf(1, "Normal"));
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.SwiftAction = 0f;
                UnitUseAbility arming = Use(actor, arm, actor, armed);
                started = Now();
                yield return Until("arm stunning shot", () => arming.IsFinished || Now() > started + 6, 30);
                armed["markerAfterArming"] = OnUnit(actor, marker) != null;
                SelectionToggle(actor).IsOn = false;
                Fight(actor, target);
                foreach (bool offHand in new[] { false, true })
                {
                    var shot = new JObject();
                    armed[offHand ? "offHandShot" : "mainHandShot"] = shot;
                    if (offHand)
                    {
                        // An off-hand single shot: the main hand is emptied so the native single attack uses the off hand.
                        SetRounds(primary, false);
                    }
                    int before = observer.Shots.Count;
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    var command = new UnitAttack(target) { IsSingleAttack = true };
                    command.IgnoreCooldown(null);
                    actor.Commands.Run(command);
                    started = Now();
                    yield return Until("armed shot", () => command.IsFinished || Now() > started + 8, 30);
                    yield return GameSeconds(0.3);
                    shot["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
                    shot["markerStillArmed"] = OnUnit(actor, marker) != null;
                }
            }
            finally { }
            ReleaseWitness(actor, target);
        }

        // ---- R1-F16: losing handling mid-sequence ----

        private IEnumerable<object> HandlingLossCase(Vector3 from, Vector3 to, JObject rows)
        {
            foreach (string loss in new[] { "quick-draw-removed-after-first-shot", "last-grit-spent-after-first-shot" })
            {
                var row = new JObject();
                rows["handlingLoss-" + loss] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = DualWitness("HandlingLossWitness", from, to, out UnitEntityData target,
                    out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
                var ammunition = new AmmunitionScope();
                try
                {
                    actor.Descriptor.Stats.BaseAttackBonus.AddModifier(5, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                    HandlingFeats(actor);
                    AddFeat(actor, RapidReloadPistolChoice);
                    PaperMode(actor, true);
                    AutoUseReload(actor);
                    ammunition.Exactly(0, 0, 6);
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                    var grit = Blueprint<BlueprintAbilityResource>("grit");
                    if (loss.StartsWith("last-grit"))
                        actor.Descriptor.Resources.Spend(grit, Math.Max(0, actor.Descriptor.Resources.GetResourceAmount(grit) - 1));
                    row["gritBefore"] = GritOf(actor);
                    Fight(actor, target);
                    yield return GameSeconds(0.4);
                    int before = observer.Shots.Count;
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    var command = new UnitAttack(target) { ForceFullAttack = true };
                    command.IgnoreCooldown(null);
                    actor.Commands.Run(command);
                    bool acted = false;
                    double started = Now();
                    yield return Until(loss, () =>
                    {
                        if (!acted && observer.Shots.Count > before)
                        {
                            acted = true;
                            if (loss.StartsWith("quick-draw"))
                            {
                                var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ?? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
                                var held = actor.Descriptor.Progression.Features.Enumerable.FirstOrDefault(f => f.Blueprint == quickDraw);
                                if (held != null) actor.Descriptor.Progression.Features.RemoveFact(held);
                            }
                            else actor.Descriptor.Resources.Spend(grit, actor.Descriptor.Resources.GetResourceAmount(grit));
                        }
                        return command.IsFinished || Now() > started + 12;
                    }, 60);
                    yield return GameSeconds(0.3);
                    row["commandResult"] = command.Result.ToString();
                    row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
                    row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
                    row["gritAfter"] = GritOf(actor);
                    row["after"] = Pair(primary, secondary);
                    row["ammunitionAfter"] = ammunition.Counts();
                }
                finally
                {
                    ammunition.Dispose();
                }
                ReleaseWitness(actor, target);
            }
        }
    }
}
