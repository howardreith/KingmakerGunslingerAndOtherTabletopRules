using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Round 4 defect fixes on the selectable main character: the desktop click after a misfire, when the held-back
    /// pistol is loaded and its partner cannot fire (R3-F6); and sheathing provoked only by the player's own inventory
    /// action, once, while a scripted removal into the party bag provokes nothing (R3-F8).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolDefectsMain()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defectsMain"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("clickAfterMisfire", rows, () => ClickAfterMisfireCase(from, to, rows))) yield return w;
                foreach (string mode in new[] { "inventory-double-click", "scripted-removal-into-party-bag" })
                    foreach (object w in Round2Step("stow-" + mode, rows, () => VoluntaryStowCase(mode, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private static JObject Engagement(UnitEntityData unit, UnitEntityData foe)
        {
            return new JObject
            {
                ["inCombat"] = unit.IsInCombat, ["engaged"] = unit.CombatState.IsEngaged,
                ["engagedBy"] = unit.CombatState.EngagedBy.Count, ["engagedByFoe"] = unit.CombatState.EngagedBy.Contains(foe),
                ["paused"] = Game.Instance.IsPaused, ["mode"] = Game.Instance.CurrentMode.ToString()
            };
        }

        // ---- R3-F6: a fresh desktop click after a misfire ----

        private IEnumerable<object> ClickAfterMisfireCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["clickAfterMisfire"] = row;
            row["fixture"] = "fixture main character (selectable party member) with two early pistols and Reload Firearm as auto-use; the main pistol is held back through the product's committed-degradation entry (BrokenSequenceSuppressionRuntime.OnCommittedDegradation, the call a committed misfire makes) and then loaded; the off-hand pistol is empty with no free reload (no paper, no Rapid Reload); native ClickUnitHandler.OnClick on the enemy";
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            bool grantedReload = main.Descriptor.Abilities.GetAbility(reloadBlueprint) == null;
            if (grantedReload) main.Descriptor.AddFact(reloadBlueprint);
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
            Game.Instance.IsPaused = true;
            var ammunition = new AmmunitionScope();
            UnitEntityData target = SpawnHostile(main, main.Position + (to - from).normalized * 5f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            ItemEntityWeapon primary = new ItemEntityWeapon(Firearm("Pistol")), secondary = new ItemEntityWeapon(Firearm("Pistol"));
            Type suppression = Product("KingmakerGunslinger.Firing.BrokenSequenceSuppressionRuntime");
            var log = new ProductLogTap("dual.", "attack-order", "firearms");
            try
            {
                main.IsBrainActive = false;
                if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                main.Body.PrimaryHand.InsertItem(primary);
                main.Body.SecondaryHand.InsertItem(secondary);
                main.View.HandsEquipment.UpdateAll();
                ammunition.Exactly(4, 4, 0);
                PaperMode(main, false);
                SetRounds(secondary, false);
                main.AutoUseAbility = new AbilityData(main.Descriptor.Abilities.GetAbility(reloadBlueprint));
                Fight(main, target);
                yield return GameSeconds(0.5);
                suppression.GetMethod("OnCommittedDegradation", Any).Invoke(null, new object[] { main, primary });
                SetRounds(primary, true);
                row["primaryHeldBack"] = (bool)suppression.GetMethod("IsSuppressed", Any).Invoke(null, new object[] { main, primary });
                row["before"] = Pair(primary, secondary);
                Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                row["selected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Contains(main);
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
                yield return Until("click after misfire", () => retained == null || retained.IsFinished || Now() > started + 10, 30);
                yield return GameSeconds(0.5);
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(main, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
                row["after"] = Pair(primary, secondary);
                row["primaryHeldBackAfter"] = (bool)suppression.GetMethod("IsSuppressed", Any).Invoke(null, new object[] { main, primary });
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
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
            if (priorPrimary != null && priorPrimary.Collection != null) main.Body.PrimaryHand.InsertItem(priorPrimary);
            if (priorSecondary != null && priorSecondary.Collection != null) main.Body.SecondaryHand.InsertItem(priorSecondary);
            main.AutoUseAbility = priorAutoUse;
            main.IsBrainActive = priorBrain;
            observer.Shooters.Remove(main);
            foreach (Feature feat in addedFeats) if (feat != null) main.Descriptor.Progression.Features.RemoveFact(feat);
            if (grantedReload) main.Descriptor.RemoveFact(main.Descriptor.Abilities.GetAbility(reloadBlueprint));
        }

        // ---- R3-F8: a voluntary stow through the inventory, versus a scripted removal ----

        /// <summary>
        /// Every engine attack of opportunity a watched foe makes (raised by UnitCombatState.AttackOfOpportunity once it has
        /// started the attack and before it spends the budget), with the call path that issued it, and every weapon attack
        /// by the foe or the stowing character on any target.
        /// </summary>
        private sealed class OpportunityRecorder : IAttackOfOpportunityHandler, IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon>
        {
            internal UnitEntityData Foe, Character;
            internal readonly JArray Opportunities = new JArray();
            internal readonly JArray Attacks = new JArray();

            private string Name(UnitEntityData unit) { return unit == null ? null : unit == Foe ? "foe" : unit == Character ? "character" : unit.Blueprint.name; }

            public void HandleAttackOfOpportunity(UnitEntityData attacker, UnitEntityData target)
            {
                if (attacker != Foe) return;
                var frames = new System.Diagnostics.StackTrace(1, false).GetFrames() ?? new System.Diagnostics.StackFrame[0];
                Opportunities.Add(new JObject
                {
                    ["frame"] = Time.frameCount, ["target"] = Name(target), ["remainingBeforeSpend"] = attacker.CombatState.AttackOfOpportunityCount,
                    ["callPath"] = new JArray(frames.Take(10).Select(f => f.GetMethod() == null ? "?" :
                        (f.GetMethod().DeclaringType == null ? "" : f.GetMethod().DeclaringType.Name + ".") + f.GetMethod().Name))
                });
            }

            public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon evt) { }

            public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon evt)
            {
                if (evt == null || (evt.Initiator != Foe && evt.Initiator != Character)) return;
                Attacks.Add(new JObject
                {
                    ["frame"] = Time.frameCount, ["attacker"] = Name(evt.Initiator), ["target"] = Name(evt.Target),
                    ["weapon"] = evt.Weapon == null ? null : evt.Weapon.Blueprint.name, ["attackOfOpportunity"] = evt.IsAttackOfOpportunity
                });
            }
        }

        private IEnumerable<object> VoluntaryStowCase(string mode, JObject rows)
        {
            var row = new JObject();
            rows["stow-" + mode] = row;
            row["fixture"] = "fixture main character (selectable, the inventory's current character) holding a native shortsword in the main hand, engaged by an adjacent Combat Reflexes foe; " +
                (mode == "inventory-double-click"
                    ? "the native inventory window is opened (IServiceWindowUIHandler.HandleOpenInventory) and the doll's main-hand slot receives its own double-click (ItemSlot.OnDoubleClick, which raises the native ISlotsController event)"
                    : mode == "inventory-drop"
                    ? "the native inventory window is opened and the doll's main-hand slot drops its item (ItemSlot.DropItem, the native drop raised when an item is dragged out of the window: ISlotsController.HandleSlotDrop, then UIUtilityItem.DropItem puts it on the ground)"
                    : "a script removes the sword from the hand slot (HandSlot.RemoveItem, which leaves it in the party inventory), with no inventory action");
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            bool priorBrain = main.IsBrainActive;
            Game.Instance.IsPaused = true;
            UnitEntityData foe = ThreateningFoe(main, main.Position + Vector3.forward * 1.3f, true);
            var sword = new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem));
            var counter = new RollCounter { Attacker = foe, Target = main };
            IDisposable subscription = EventBus.Subscribe(counter);
            var recorder = new OpportunityRecorder { Foe = foe, Character = main };
            IDisposable recording = EventBus.Subscribe(recorder);
            var log = new ProductLogTap("quick-draw", "handling.");
            Kingmaker.EntitySystem.Stats.ModifiableValue.Modifier hpModifier = null;
            try
            {
                main.IsBrainActive = false;
                if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                main.Body.PrimaryHand.InsertItem(sword);
                main.View.HandsEquipment.UpdateAll();
                hpModifier = main.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
                foreach (object w in Engage(main, foe)) yield return w;
                Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                yield return GameSeconds(0.6);
                row["foeBefore"] = FoeBudget(foe);
                row["engagementBefore"] = Engagement(main, foe);
                if (mode == "inventory-double-click" || mode == "inventory-drop")
                {
                    EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
                    Kingmaker.UI.ServiceWindow.Inventory inventory = null;
                    float opened = Time.realtimeSinceStartup;
                    yield return Until("inventory window", () =>
                    {
                        inventory = UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.Inventory>();
                        return (inventory != null && inventory.IsShow && Time.realtimeSinceStartup > opened + 0.5f) || Time.realtimeSinceStartup > opened + 15f;
                    }, 20);
                    row["inventoryShown"] = inventory != null && inventory.IsShow;
                    Kingmaker.UI.GenericSlot.EquipSlotBase handSlot = inventory == null ? null :
                        inventory.Doll.GetSlotList().FirstOrDefault(s => s != null && ReferenceEquals(s.Slot, main.Body.PrimaryHand));
                    row["dollHandSlotFound"] = handSlot != null;
                    row["dollHandSlotItem"] = handSlot == null || handSlot.Item == null ? null : handSlot.Item.Blueprint.name;
                    if (handSlot != null)
                    {
                        row["engagementAtDoubleClick"] = Engagement(main, foe);
                        if (mode == "inventory-drop") handSlot.DropItem();
                        else
                        {
                            MethodInfo doubleClick = typeof(Kingmaker.UI.ServiceWindow.ItemSlot).GetMethod("OnDoubleClick", Any);
                            doubleClick.Invoke(handSlot, null);
                        }
                    }
                    // The inventory window pauses game time; it is closed before the reactions are observed.
                    var tabs = Game.Instance.UI.ServiceWindow == null ? null : Game.Instance.UI.ServiceWindow.WindowTabs;
                    if (tabs != null && tabs.IsShow) tabs.ToggleShow();
                    row["inventoryClosed"] = tabs == null || !tabs.IsShow;
                }
                else
                {
                    main.Body.PrimaryHand.RemoveItem(false);
                }
                row["engagementAfter"] = Engagement(main, foe);
                row["swordInHand"] = ReferenceEquals(main.Body.PrimaryHand.MaybeItem, sword);
                row["swordInPartyInventory"] = sword.HoldingSlot == null && sword.Collection == Game.Instance.Player.Inventory;
                row["swordDestination"] = sword.HoldingSlot != null ? "slot" : sword.Collection == null ? "none" :
                    sword.Collection == Game.Instance.Player.Inventory ? "party-inventory" :
                    sword.Collection.IsPlayerInventory ? "other-player-inventory" : "other-collection (not the stowing unit's inventory)";
                row["sourceUnit"] = main.CharacterName;
                yield return GameSeconds(3.0);
                row["reactions"] = counter.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["foeOpportunities"] = recorder.Opportunities;
                row["weaponAttacks"] = recorder.Attacks;
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                recording.Dispose();
                subscription.Dispose();
                try
                {
                    var tabs = Game.Instance.UI.ServiceWindow == null ? null : Game.Instance.UI.ServiceWindow.WindowTabs;
                    if (tabs != null && tabs.IsShow) tabs.ToggleShow();
                }
                catch (Exception exception) { row["closeFault"] = exception.GetType().Name; }
                if (sword.HoldingSlot != null) sword.HoldingSlot.RemoveItem(false);
                if (sword.Collection != null) sword.Collection.Remove(sword);
                if (hpModifier != null) hpModifier.Remove();
            }
            RemoveWitness(foe); spawned.Remove(foe); observer.Units.Remove(foe);
            foreach (UnitEntityData unit in new[] { main })
                if (unit.IsInCombat) unit.CombatState.LeaveCombat();
            if (priorPrimary != null && priorPrimary.Collection != null) main.Body.PrimaryHand.InsertItem(priorPrimary);
            if (priorSecondary != null && priorSecondary.Collection != null) main.Body.SecondaryHand.InsertItem(priorSecondary);
            main.IsBrainActive = priorBrain;
        }
    }
}
