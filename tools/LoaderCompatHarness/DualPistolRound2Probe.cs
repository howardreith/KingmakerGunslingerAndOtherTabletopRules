using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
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
    /// Review round 1 corrections, observed natively on disposable synthetic fixtures: the player's chosen pistol for
    /// explicit actions (R1-F1), full-attack planning against shared ammunition and grit regained in the sequence (R1-F2),
    /// Lightning Reload for the exact pistol (R1-F3), dual order authority across a misfire (R1-F4) and the Broken
    /// critical rule (R1-F8).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string SelectionType = "KingmakerGunslinger.Actions.DualPistolSelection";
        private const string ResolverType = "KingmakerGunslinger.Actions.ExactEquippedFirearmResolver";

        private IEnumerator<object> DualPistolRound2()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["round2"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("selection", rows, () => SelectionCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("sharedAmmunition", rows, () => SharedAmmunitionCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("gritRegained", rows, () => GritRegainedCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("lightning", rows, () => LightningCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("orderEpoch", rows, () => OrderEpochCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("brokenCritical", rows, () => BrokenCriticalCase(from, to, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        /// <summary>Runs one case; a thrown case is recorded and the next case still runs. A case that is abandoned gives back what it holds.</summary>
        private IEnumerable<object> Round2Step(string name, JObject rows, Func<IEnumerable<object>> body)
        {
            using (IEnumerator<object> steps = body().GetEnumerator())
            {
                while (true)
                {
                    object current;
                    try
                    {
                        if (!steps.MoveNext()) break;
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
        }

        private ActivatableAbility SelectionToggle(UnitEntityData actor)
        {
            var blueprint = (BlueprintActivatableAbility)ProductStatic(SelectionType, "Ability");
            return actor.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>()
                .FirstOrDefault(fact => ReferenceEquals(fact.Blueprint, blueprint));
        }

        private static bool PrefersOffHand(UnitEntityData actor)
        {
            return (bool)Product(SelectionType).GetMethod("PrefersOffHand", Any).Invoke(null, new object[] { actor.Descriptor });
        }

        private static string SelectedHand(UnitEntityData actor)
        {
            object[] args = { actor.Descriptor, null, null };
            bool ok = (bool)Product(ResolverType).GetMethod("TryResolveSelected", Any).Invoke(null, args);
            return ok ? Hand(actor, (ItemEntityWeapon)Member(args[1], "Weapon")) : "refused: " + args[2];
        }

        private void HandlingFeats(UnitEntityData actor)
        {
            var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ??
                ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            AddFeat(actor, DazzlingDisplayFeature);
            AddFeat(actor, WeaponFocusParametrized, PistolFocusParam());
            AddFeat(actor, GunTwirlingFeat);
            AddFeat(actor, quickDraw.AssetGuid);
        }

        private static void AutoUseReload(UnitEntityData actor)
        {
            var reload = actor.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
            actor.AutoUseAbility = reload == null ? null : new AbilityData(reload);
        }

        private static void PaperMode(UnitEntityData actor, bool on)
        {
            object mode = ProductStatic(Bootstrap, "PaperCartridgeMode");
            var toggleBlueprint = (BlueprintActivatableAbility)Member(mode, "Ability");
            var toggle = (ActivatableAbility)(actor.Descriptor.ActivatableAbilities.RawFacts.FirstOrDefault(a => a.Blueprint == toggleBlueprint)
                ?? actor.Descriptor.AddFact(toggleBlueprint));
            toggle.IsOn = on;
        }

        private sealed class AmmunitionScope : IDisposable
        {
            private readonly ItemsCollection _inventory;
            private readonly Dictionary<BlueprintItem, int> _before = new Dictionary<BlueprintItem, int>();
            internal readonly BlueprintItem Powder, Ball, Paper;

            internal AmmunitionScope()
            {
                object ammunition = ProductStatic(Bootstrap, "BasicAmmunition");
                Powder = (BlueprintItem)Member(ammunition, "BlackPowder");
                Ball = (BlueprintItem)Member(ammunition, "LeadBall");
                Paper = (BlueprintItem)Member(ammunition, "PaperCartridge");
                _inventory = Game.Instance.Player.Inventory;
                foreach (BlueprintItem item in new[] { Powder, Ball, Paper }) _before[item] = _inventory.Count(item);
            }

            /// <summary>Sets the shared inventory to exactly these counts for the case.</summary>
            internal void Exactly(int powder, int balls, int paper)
            {
                Set(Powder, powder);
                Set(Ball, balls);
                Set(Paper, paper);
            }

            private void Set(BlueprintItem item, int count)
            {
                int now = _inventory.Count(item);
                if (now > count) _inventory.Remove(item, now - count);
                else if (now < count) _inventory.Add(item, count - now);
            }

            internal JObject Counts()
            {
                return new JObject { ["blackPowder"] = _inventory.Count(Powder), ["leadBalls"] = _inventory.Count(Ball), ["paperCartridges"] = _inventory.Count(Paper) };
            }

            public void Dispose()
            {
                foreach (var pair in _before) Set(pair.Key, pair.Value);
            }
        }

        private static JObject Pair(ItemEntityWeapon primary, ItemEntityWeapon secondary)
        {
            return new JObject { ["primary"] = FullState(primary), ["secondary"] = FullState(secondary) };
        }

        // ---- R1-F1 ----

        private IEnumerable<object> SelectionCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["selection"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("SelectionWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            row["fixture"] = "synthetic level-1 Gunslinger, two identical early pistols, Gun Twirling and Quick Draw added directly";
            var ammunition = new AmmunitionScope();
            ItemEntityWeapon replacement = null;
            try
            {
                HandlingFeats(actor);
                ammunition.Exactly(6, 6, 0);
                yield return GameSeconds(0.3);
                row["toggleGrantedWithTwoPistols"] = SelectionToggle(actor) != null;
                actor.Body.SecondaryHand.RemoveItem(false);
                yield return GameSeconds(0.3);
                row["toggleAfterOffHandRemoved"] = SelectionToggle(actor) != null;
                actor.Body.SecondaryHand.InsertItem(secondary);
                yield return GameSeconds(0.3);
                row["toggleRegrantedWithTwoPistols"] = SelectionToggle(actor) != null;

                SetRounds(primary, false);
                SetRounds(secondary, false);
                row["reloadTargetToggleOff"] = EvaluateReload(actor);
                row["deedPistolToggleOff"] = SelectedHand(actor);
                SelectionToggle(actor).IsOn = true;
                yield return GameSeconds(0.3);
                row["prefersOffHandAfterToggleOn"] = PrefersOffHand(actor);
                row["reloadTargetToggleOn"] = EvaluateReload(actor);
                row["deedPistolToggleOn"] = SelectedHand(actor);

                // Reload Firearm with the toggle on loads the off-hand pistol only.
                var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                var reloadRow = new JObject();
                row["reloadWithToggleOn"] = reloadRow;
                reloadRow["ammunitionBefore"] = ammunition.Counts();
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                UnitUseAbility use = Use(actor, reloadBlueprint, actor, reloadRow);
                double started = Now();
                yield return Until("selected reload", () => (use.IsFinished && use.ExecutionProcess != null && use.ExecutionProcess.IsEnded) || Now() > started + 12, 30);
                reloadRow["result"] = Used(use);
                reloadRow["after"] = Pair(primary, secondary);
                reloadRow["ammunitionAfter"] = ammunition.Counts();

                // Quick Clear with the toggle on clears the off-hand pistol only.
                SetState(primary, StateOf(0, "Broken"));
                SetState(secondary, StateOf(0, "Broken"));
                object gunslinger = ProductStatic(Bootstrap, "GunslingerClass");
                var quickClear = (BlueprintAbility)Member(Member(gunslinger, "QuickClear"), "StandardAbility");
                var clearRow = new JObject();
                row["quickClearWithToggleOn"] = clearRow;
                clearRow["gritBefore"] = GritOf(actor);
                actor.CombatState.Cooldown.StandardAction = 0f;
                UnitUseAbility clear = Use(actor, quickClear, actor, clearRow);
                started = Now();
                yield return Until("selected quick clear", () => (clear.IsFinished && clear.ExecutionProcess != null && clear.ExecutionProcess.IsEnded) || Now() > started + 12, 30);
                clearRow["result"] = Used(clear);
                clearRow["after"] = Pair(primary, secondary);
                clearRow["gritAfter"] = GritOf(actor);

                // A reload bound to the off-hand pistol, whose pistol is replaced by an identical one before delivery.
                SetState(primary, StateOf(0, "Normal"));
                SetState(secondary, StateOf(0, "Normal"));
                var swapRow = new JObject();
                row["reloadTargetReplacedBeforeDelivery"] = swapRow;
                swapRow["ammunitionBefore"] = ammunition.Counts();
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                UnitUseAbility swap = Use(actor, reloadBlueprint, actor, swapRow);
                yield return null;
                replacement = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.SecondaryHand.RemoveItem(false);
                actor.Body.SecondaryHand.InsertItem(replacement);
                SetRounds(replacement, false);
                started = Now();
                yield return Until("replaced reload", () => (swap.IsFinished && (swap.ExecutionProcess == null || swap.ExecutionProcess.IsEnded)) || Now() > started + 12, 30);
                swapRow["result"] = Used(swap);
                swapRow["replacedPistol"] = FullState(secondary);
                swapRow["replacementPistol"] = FullState(replacement);
                swapRow["primary"] = FullState(primary);
                swapRow["ammunitionAfter"] = ammunition.Counts();
                SelectionToggle(actor).IsOn = false;
            }
            finally
            {
                ammunition.Dispose();
                if (secondary.Wielder == null && !Game.Instance.Player.Inventory.Contains(secondary)) secondary.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        // ---- R1-F2 ----

        private IEnumerable<object> SharedAmmunitionCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["sharedAmmunition"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("SharedAmmoWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            row["fixture"] = "synthetic level-1 Gunslinger, Gun Twirling, Quick Draw and Rapid Reload (Pistol) added directly, paper mode, Reload Firearm auto-use";
            var ammunition = new AmmunitionScope();
            try
            {
                HandlingFeats(actor);
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                AutoUseReload(actor);
                ammunition.Exactly(0, 0, 1);
                SetRounds(primary, false);
                SetRounds(secondary, false);
                yield return GameSeconds(0.3);
                row["ammunitionBefore"] = ammunition.Counts();
                foreach (object w in ObservedFullAttack(actor, target, row, null)) yield return w;
                row["after"] = Pair(primary, secondary);
                row["ammunitionAfter"] = ammunition.Counts();
            }
            finally
            {
                ammunition.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> GritRegainedCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["gritRegained"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("GritRegainWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            row["fixture"] = "synthetic level-1 Gunslinger with +5 base attack bonus (BAB 6), Gun Twirling, Quick Draw, Rapid Reload (Pistol), paper mode, auto-use; grit emptied";
            var ammunition = new AmmunitionScope();
            try
            {
                actor.Descriptor.Stats.BaseAttackBonus.AddModifier(5, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                // Grit is regained only against a qualifying foe (in combat, not helpless, not far below the gunslinger's
                // level): the hostile fixture gets four Fighter levels.
                Level(target, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass), null, 4);
                row["targetCharacterLevel"] = target.Descriptor.Progression.CharacterLevel;
                HandlingFeats(actor);
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                AutoUseReload(actor);
                ammunition.Exactly(0, 0, 4);
                SetRounds(primary, true);
                SetRounds(secondary, true);
                var grit = Blueprint<BlueprintAbilityResource>("grit");
                actor.Descriptor.Resources.Spend(grit, actor.Descriptor.Resources.GetResourceAmount(grit));
                yield return GameSeconds(0.3);
                row["gritBefore"] = GritOf(actor);
                row["ammunitionBefore"] = ammunition.Counts();
                // The first shot is a natural 20 (a confirmed critical regains grit); later rolls are not forced.
                foreach (object w in ObservedFullAttack(actor, target, row, 20)) yield return w;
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

        /// <summary>A native full attack against the target, recording the plan, each roll's hand, bonus and natural result.</summary>
        private IEnumerable<object> ObservedFullAttack(UnitEntityData actor, UnitEntityData target, JObject row, int? firstNatural)
        {
            Fight(actor, target);
            yield return GameSeconds(0.4);
            int before = observer.Shots.Count;
            if (firstNatural.HasValue) QueueNatural(firstNatural.Value);
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            var command = new UnitAttack(target) { ForceFullAttack = true };
            command.IgnoreCooldown(null);
            actor.Commands.Run(command);
            double started = Now();
            bool released = false;
            yield return Until("observed full attack", () =>
            {
                if (!released && observer.Shots.Count > before) { CancelNatural(); released = true; }
                return command.IsFinished || Now() > started + 12;
            }, 60);
            CancelNatural();
            yield return GameSeconds(0.3);
            row["commandResult"] = command.Result.ToString();
            row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
            row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
            {
                ["hand"] = Hand(actor, s.Key.Weapon),
                ["attackBonusWithoutAdditional100"] = s.Key.AttackBonus - 100,
                ["natural"] = s.Key.Roll.ToString(),
                ["result"] = s.Key.Result.ToString()
            }));
        }

        // ---- R1-F3 ----

        private IEnumerable<object> LightningCase(Vector3 from, Vector3 to, JObject rows)
        {
            foreach (bool primaryLoaded in new[] { true, false })
            {
                string key = primaryLoaded ? "loadedPrimaryEmptyOffHand" : "bothEmpty";
                var row = new JObject();
                rows["lightning-" + key] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = DualWitness("LightningWitness", from, to, out UnitEntityData target,
                    out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
                row["fixture"] = "synthetic level-1 Gunslinger with the Lightning Reload deed, Gun Twirling, Quick Draw and Rapid Reload (Pistol) added directly; loose ammunition (ordinary reload is a move action); auto-use";
                var ammunition = new AmmunitionScope();
                try
                {
                    object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
                    actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
                    var lightningAbility = (BlueprintAbility)Member(lightning, "Ability");
                    var marker = (BlueprintBuff)Member(lightning, "UsedMarker");
                    row["lightningGranted"] = actor.Descriptor.Abilities.GetAbility(lightningAbility) != null;
                    HandlingFeats(actor);
                    AddFeat(actor, RapidReloadPistolChoice);
                    PaperMode(actor, false);
                    AutoUseReload(actor);
                    ammunition.Exactly(4, 4, 0);
                    SetRounds(primary, primaryLoaded);
                    SetRounds(secondary, false);
                    yield return GameSeconds(0.3);
                    row["ammunitionBefore"] = ammunition.Counts();
                    foreach (object w in ObservedFullAttack(actor, target, row, null)) yield return w;
                    row["after"] = Pair(primary, secondary);
                    row["ammunitionAfter"] = ammunition.Counts();
                    row["roundMarkerOn"] = OnUnit(actor, marker) != null;
                    row["lightningAvailableAgainThisRound"] = Available(actor, lightningAbility);
                }
                finally
                {
                    ammunition.Dispose();
                }
                ReleaseWitness(actor, target);
            }
        }

        // ---- R1-F4 ----

        private IEnumerable<object> OrderEpochCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["orderEpoch"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("OrderWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            row["fixture"] = "synthetic; orders built and submitted through the product's player-order construction and input submission (the entry points the native click handlers are rewritten to call)";
            Type orders = Product("KingmakerGunslinger.Firing.NativeFirearmAttackOrder");
            Type suppression = Product("KingmakerGunslinger.Firing.BrokenSequenceSuppressionRuntime");
            Func<UnitCommand> construct = () => (UnitCommand)orders.GetMethod("CreateAttack", Any).Invoke(null, new object[] { actor, target });
            Action<UnitCommand, bool> submit = (command, simulated) =>
            {
                object invocation = orders.GetMethod("BeginInput", Any).Invoke(null, null);
                orders.GetMethod("SetInputSimulation", Any).Invoke(null, new[] { invocation, (object)simulated });
                orders.GetMethod("Submit", Any).Invoke(null, new object[] { actor.Commands, command, invocation });
                orders.GetMethod("CompleteInput", Any).Invoke(null, new[] { invocation });
                orders.GetMethod("EndInput", Any).Invoke(null, new[] { invocation });
            };
            Func<ItemEntityWeapon, bool> held = item => (bool)suppression.GetMethod("IsSuppressed", Any).Invoke(null, new object[] { actor, item });
            try
            {
                Fight(actor, target);
                SetRounds(primary, true);
                SetRounds(secondary, true);
                yield return GameSeconds(0.4);

                // An order built before the main-hand pistol's committed misfire, submitted after it.
                UnitCommand stale = construct();
                suppression.GetMethod("OnCommittedDegradation", Any).Invoke(null, new object[] { actor, primary });
                row["primaryHeldAfterMisfire"] = held(primary);
                var staleRow = new JObject();
                row["orderBuiltBeforeMisfire"] = staleRow;
                foreach (object w in SubmittedAttack(actor, stale, submit, staleRow)) yield return w;
                staleRow["primaryHeldAfter"] = held(primary);

                // A previewed order releases nothing.
                SetRounds(primary, true);
                SetRounds(secondary, true);
                UnitCommand preview = construct();
                submit(preview, true);
                yield return null;
                row["previewReleasedPrimaryHold"] = !held(primary);
                actor.Commands.InterruptAll(true);
                yield return GameSeconds(0.5);

                // A fresh order built and submitted after the misfire authorizes both pistols.
                UnitCommand fresh = construct();
                var freshRow = new JObject();
                row["freshOrderAfterMisfire"] = freshRow;
                foreach (object w in SubmittedAttack(actor, fresh, submit, freshRow)) yield return w;
                freshRow["primaryHeldAfter"] = held(primary);
                freshRow["after"] = Pair(primary, secondary);
            }
            finally
            {
                CancelNatural();
            }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> SubmittedAttack(UnitEntityData actor, UnitCommand command, Action<UnitCommand, bool> submit, JObject row)
        {
            int before = observer.Shots.Count;
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            command.IgnoreCooldown(null);
            submit(command, false);
            double started = Now();
            yield return Until("submitted order", () => command.IsFinished || Now() > started + 10, 60);
            yield return GameSeconds(0.3);
            row["commandResult"] = command.Result.ToString();
            row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
            {
                ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString()
            }));
        }

        // ---- R1-F8 ----

        private IEnumerable<object> BrokenCriticalCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["brokenCritical"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("BrokenCritWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            try
            {
                SetState(primary, StateOf(1, "Broken"));
                SetState(secondary, StateOf(1, "Normal"));
                yield return GameSeconds(0.2);
                foreach (var pair in new[] { new KeyValuePair<string, ItemEntityWeapon>("brokenPrimary", primary), new KeyValuePair<string, ItemEntityWeapon>("soundSecondary", secondary) })
                {
                    var stats = Rulebook.Trigger(new RuleCalculateWeaponStats(actor, pair.Value));
                    var bonus = Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(actor, pair.Value, 0));
                    row[pair.Key] = new JObject
                    {
                        ["condition"] = FullState(pair.Value)["condition"],
                        ["criticalEdge"] = stats.CriticalEdge,
                        ["criticalMultiplier"] = stats.CriticalMultiplier,
                        ["bonusDamage"] = stats.BonusDamage,
                        ["blueprintCriticalEdge"] = pair.Value.Blueprint.CriticalRollEdge,
                        ["attackBonusWithoutAdditional100"] = bonus.Result - 100
                    };
                }
            }
            finally { }
            ReleaseWitness(actor, target);
        }
    }
}
