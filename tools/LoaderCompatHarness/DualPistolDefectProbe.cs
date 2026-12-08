using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Round 4 defect fixes, natively: a reaction reserved before the foe's real-time budget window closed is declined
    /// and never charged to the refilled budget; a reaction that cannot be offered within the safety bound never
    /// authorizes the reload; an ally spending the last shared cartridge during the holster reaction leaves the loading
    /// step unprovoked; a single pistol's provoking iterative reload resolves its reaction before the next shot.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ProvocationType = "KingmakerGunslinger.Reloading.FirearmHandlingProvocation";
        private const string BindingType = "KingmakerGunslinger.Actions.DualPistolActionBinding";

        /// <summary>Every weapon attack of the listed units, in order, with frame and game time.</summary>
        private sealed class AttackSequence : IGlobalRulebookHandler<RuleAttackWithWeapon>
        {
            internal readonly List<UnitEntityData> Units = new List<UnitEntityData>();
            internal readonly JArray Rows = new JArray();
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (evt == null || !Units.Contains(evt.Initiator)) return;
                Rows.Add(new JObject
                {
                    ["frame"] = Time.frameCount, ["gameSeconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 2),
                    ["attacker"] = evt.Initiator.CharacterName, ["target"] = evt.Target == null ? null : evt.Target.CharacterName,
                    ["weapon"] = evt.Weapon == null ? null : evt.Weapon.Blueprint.name,
                    ["attackOfOpportunity"] = evt.IsAttackOfOpportunity, ["result"] = evt.AttackRoll == null ? null : evt.AttackRoll.Result.ToString()
                });
            }
        }

        /// <summary>Product log lines ([KMG]) seen while a case runs, when the loader forwards them to the Unity log.</summary>
        private sealed class ProductLogTap : IDisposable
        {
            internal readonly JArray Lines = new JArray();
            private readonly string[] _filters;

            internal ProductLogTap(params string[] filters)
            {
                _filters = filters;
                Application.logMessageReceived += OnLog;
            }

            private void OnLog(string condition, string stackTrace, LogType type)
            {
                if (condition == null || condition.IndexOf("[KMG]", StringComparison.Ordinal) < 0) return;
                if (_filters.Length == 0 || _filters.Any(filter => condition.IndexOf(filter, StringComparison.Ordinal) >= 0))
                    Lines.Add("f" + Time.frameCount + " " + condition);
            }

            public void Dispose() { Application.logMessageReceived -= OnLog; }
        }

        private static int BudgetGeneration(UnitEntityData foe)
        {
            return (int)Product(ProvocationType).GetMethod("BudgetGeneration", Any).Invoke(null, new object[] { foe });
        }

        private static JObject FoeBudget(UnitEntityData foe)
        {
            return new JObject
            {
                ["remaining"] = foe.CombatState.AttackOfOpportunityCount,
                ["perRound"] = foe.CombatState.AttackOfOpportunityPerRound,
                ["cooldown"] = Math.Round(foe.CombatState.Cooldown.AttackOfOpportunity, 2),
                ["generation"] = BudgetGeneration(foe)
            };
        }

        private static bool _dispatchHeld;
        private static HarmonyInstance _holdHarmony;
        private static MethodInfo _dispatchTick;

        private static bool _holdLoading;

        /// <summary>
        /// While held, the product's reaction-dispatch tick does not run; while _holdLoading is set it runs until a loading
        /// step's reservation exists, then stops (decided in the tick itself, so the loading reaction cannot be offered first).
        /// </summary>
        private static bool HoldDispatchPrefix()
        {
            if (_dispatchHeld) return false;
            if (_holdHolster && HolsterPending()) return false;
            return !(_holdLoading && LoadingPending());
        }

        private static bool LoadingPending()
        {
            var pending = Product(ProvocationType).GetField("Pending", Any).GetValue(null) as System.Collections.IEnumerable;
            if (pending == null) return false;
            foreach (object entry in pending)
            {
                Type t = entry.GetType();
                if (Convert.ToString(t.GetField("Action", Any).GetValue(entry)) == "Reload" &&
                    Convert.ToString(t.GetField("Outcome", Any).GetValue(entry)) == "Pending" && !(bool)t.GetField("Dispatched", Any).GetValue(entry))
                    return true;
            }
            return false;
        }

        /// <summary>Induced delay: while held, the product's reaction-dispatch tick does not run.</summary>
        private static void HoldDispatch(bool hold)
        {
            if (_dispatchTick == null)
            {
                _dispatchTick = Product(ProvocationType).GetMethod("Tick", Any);
                _holdHarmony = HarmonyInstance.Create("kmg.loadercompat.defects.hold");
                _holdHarmony.Patch(_dispatchTick, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("HoldDispatchPrefix", Any)), null, null);
            }
            _dispatchHeld = hold;
        }

        private static bool RunningOpportunity(UnitEntityData unit)
        {
            return unit.Commands.Raw.Any(command => command is UnitAttackOfOpportunity && !command.IsFinished);
        }

        private IEnumerator<object> DualPistolDefects()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["defects"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("budgetWindow", rows, () => BudgetWindowCase(from, rows, false))) yield return w;
                foreach (object w in Round2Step("reactionTimeout", rows, () => BudgetWindowCase(from, rows, true))) yield return w;
                foreach (bool ally in new[] { true, false })
                    foreach (object w in Round2Step("lastCartridge", rows, () => LastCartridgeCase(from, rows, ally))) yield return w;
                foreach (bool survive in new[] { true, false })
                    foreach (object w in Round2Step("singleIterative", rows, () => SingleIterativeCase(from, to, rows, survive))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        // ---- R1-F6: the foe's budget ends while the reservation waits; and a reaction that never resolves ----

        /// <summary>
        /// Decline case: a Combat Reflexes foe spends one attack of opportunity natively on a bystander (the engine opens its
        /// real-time cooldown window); the actor then reloads (a provoking early pistol), reserving one reaction against the
        /// foe's current budget. The product's reaction dispatch is held by an induced harness prefix until the engine's own
        /// cooldown controller refills the foe's budget, then released. Timeout case: no spend (the foe's full budget never
        /// ends), and the dispatch is held past the product's 30-second safety bound.
        /// </summary>
        private IEnumerable<object> BudgetWindowCase(Vector3 from, JObject rows, bool timeout)
        {
            var row = new JObject();
            rows[timeout ? "reactionTimeout" : "budgetWindow"] = row;
            row["fixture"] = timeout
                ? "Combat Reflexes foe with its full budget (no spend, so the engine never refills it); the actor's Reload Firearm provokes; an induced delay: a harness Harmony prefix skips the product's reaction-dispatch tick (FirearmHandlingProvocation.Tick) for 34 game seconds, past the product's 30-second safety bound, then lets it run"
                : "Combat Reflexes foe; one native attack of opportunity spent on an immortal bystander (UnitCombatState.AttackOfOpportunity) opens the engine's cooldown window; the actor's Reload Firearm then provokes (one reservation against that budget); an induced delay: a harness Harmony prefix skips the product's reaction-dispatch tick (FirearmHandlingProvocation.Tick) until the engine's own cooldown controller refills the foe's budget, then 1 game second more, then lets it run";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger(timeout ? "TimeoutWitness" : "WindowWitness", from, 1, 20);
            actor.IsBrainActive = false;
            UnitEntityData foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            UnitEntityData bystander = SpawnFriendly("BudgetBystander", from + Vector3.forward * 2.6f);
            bystander.IsBrainActive = false;
            bystander.Descriptor.State.Immortality.Retain();
            bystander.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            actor.View.HandsEquipment.UpdateAll();
            actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
            var log = new ProductLogTap("handling.", "ability.");
            try
            {
                ammunition.Exactly(4, 4, 0);
                SetRounds(pistol, false);
                foreach (object w in Engage(actor, foe)) yield return w;
                Fight(bystander, foe);
                if (!foe.Memory.Contains(bystander)) foe.Memory.Add(bystander);
                yield return GameSeconds(0.5);
                row["foeBeforeSpend"] = FoeBudget(foe);
                if (!timeout)
                {
                    bool spent = foe.CombatState.AttackOfOpportunity(bystander);
                    row["nativeSpendOnBystander"] = spent;
                    row["foeAfterSpend"] = FoeBudget(foe);
                    yield return GameSeconds(0.3);
                }
                // The actor reloads: one reservation against the foe's current budget.
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                int generationAtReload = BudgetGeneration(foe);
                row["generationAtReload"] = generationAtReload;
                HoldDispatch(true);
                UnitUseAbility use = Use(actor, (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"), actor, row);
                double started = Now();
                bool refilledSeen = false;
                double refilledAt = 0;
                double holdUntil = timeout ? started + 34.0 : double.MaxValue;
                float realDeadline = Time.realtimeSinceStartup + 120f;
                while (true)
                {
                    if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                    if (!refilledSeen && BudgetGeneration(foe) != generationAtReload)
                    {
                        refilledSeen = true;
                        refilledAt = Now();
                        row["foeAtRefill"] = FoeBudget(foe);
                        row["refillAfterGameSeconds"] = Math.Round(refilledAt - started, 2);
                        if (!timeout) holdUntil = refilledAt + 1.0;
                    }
                    if (Now() >= holdUntil || Now() > started + 40.0 || Time.realtimeSinceStartup > realDeadline) break;
                    yield return null;
                }
                row["dispatchHeldGameSeconds"] = Math.Round(Now() - started, 2);
                row["reactionsWhileHeld"] = onActor.Count;
                row["foeWhenReleased"] = FoeBudget(foe);
                HoldDispatch(false);
                yield return Until("reload command", () => (use.IsFinished && (use.ExecutionProcess == null || use.ExecutionProcess.IsEnded)) || Now() > started + 60.0, 60);
                yield return GameSeconds(1.0);
                row["result"] = Used(use);
                row["reactionsOnActor"] = onActor.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["pistolAfter"] = Loaded(pistol);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                HoldDispatch(false);
                log.Dispose();
                subscription.Dispose();
                ammunition.Dispose();
            }
            RemoveWitness(bystander); spawned.Remove(bystander); observer.Units.Remove(bystander);
            ReleaseWitness(actor, foe);
        }

        // ---- R3-F9: the last shared cartridge is spent by an ally during the holster reaction ----

        private IEnumerable<object> LastCartridgeCase(Vector3 from, JObject rows, bool ally)
        {
            var row = new JObject();
            rows[ally ? "lastCartridge-allySpendsDuringHolster" : "lastCartridge-control"] = row;
            row["fixture"] = "two early pistols (main empty, off hand loaded), Gun Twirling's free holster with Quick Draw, one powder-and-ball load in the shared inventory, a Combat Reflexes foe; Reload Firearm holsters (provokes) then loads (provokes). " +
                (ally ? "When the foe's holster reaction starts, an ally gunslinger's empty pistol is loaded through the product's own reload transaction (ReloadTestMusketRuntime.Commit), using the last shared load." : "No ally reload (control).");
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("CartridgeWitness", from, 1, 20);
            actor.IsBrainActive = false;
            UnitEntityData foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(secondary);
            actor.View.HandsEquipment.UpdateAll();
            HandlingFeats(actor);
            actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
            UnitEntityData friend = ally ? Gunslinger("CartridgeAlly", from + Vector3.back * 3f, 1, 20) : null;
            ItemEntityWeapon allyPistol = friend == null ? null : Equip(friend, Firearm("Pistol"));
            if (friend != null) friend.IsBrainActive = false;
            var ammunition = new AmmunitionScope();
            var onActor = new RollCounter { Attacker = foe, Target = actor };
            IDisposable subscription = EventBus.Subscribe(onActor);
            var log = new ProductLogTap("handling.", "ability.", "reload");
            try
            {
                ammunition.Exactly(1, 1, 0);
                SetRounds(primary, false);
                SetRounds(secondary, true);
                if (allyPistol != null) SetRounds(allyPistol, false);
                foreach (object w in Engage(actor, foe)) yield return w;
                row["foeBefore"] = FoeBudget(foe);
                row["ammunitionBefore"] = ammunition.Counts();
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                actor.CombatState.Cooldown.SwiftAction = 0f;
                UnitUseAbility use = Use(actor, (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"), actor, row);
                double started = Now();
                if (friend != null)
                {
                    yield return Until("holster reaction running", () => RunningOpportunity(foe) || onActor.Count > 0 || Now() > started + 6, 20);
                    row["holsterReactionRunningWhenAllyReloaded"] = RunningOpportunity(foe);
                    row["reactionsWhenAllyReloaded"] = onActor.Count;
                    Type runtime = Product("KingmakerGunslinger.Reloading.ReloadTestMusketRuntime");
                    MethodInfo evaluate = runtime.GetMethods(Any).Single(m => m.Name == "EvaluateItem" && m.GetParameters().Length == 4);
                    object availability = evaluate.Invoke(null, new object[] { friend.Descriptor, allyPistol, ammunition.Powder, ammunition.Ball });
                    row["allyReloadAvailable"] = (bool)Member(availability, "IsAvailable");
                    MethodInfo commit = runtime.GetMethods(Any).Single(m => m.Name == "Commit" && m.GetParameters().Length == 4);
                    object result = commit.Invoke(null, new object[] { friend.Descriptor, ammunition.Powder, ammunition.Ball, availability });
                    row["allyReload"] = result == null ? null : result.ToString();
                    row["ammunitionAfterAlly"] = ammunition.Counts();
                }
                yield return Until("reload", () => (use.IsFinished && (use.ExecutionProcess == null || use.ExecutionProcess.IsEnded)) || Now() > started + 20, 40);
                yield return GameSeconds(1.5);
                row["result"] = Used(use);
                row["reactionsOnActor"] = onActor.Count;
                row["foeAfter"] = FoeBudget(foe);
                row["after"] = Pair(primary, secondary);
                row["allyPistolAfter"] = allyPistol == null ? null : Loaded(allyPistol);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                subscription.Dispose();
                ammunition.Dispose();
            }
            if (friend != null) { RemoveWitness(friend); spawned.Remove(friend); observer.Units.Remove(friend); }
            ReleaseWitness(actor, foe);
        }

        // ---- R3-F5: a single pistol's provoking reload between iterative attacks ----

        private IEnumerable<object> SingleIterativeCase(Vector3 from, Vector3 to, JObject rows, bool survive)
        {
            var row = new JObject();
            rows[survive ? "singleIterative-survivor" : "singleIterative-knockout"] = row;
            row["fixture"] = "Gunslinger 6 (two iterative attacks) with one early pistol and a free off hand, paper cartridges with Rapid Reload (free reload), Reload Firearm auto-use; an adjacent Combat Reflexes foe with a sure hit; " +
                (survive ? "the actor survives the reaction" : "the actor at 1 hit point without fixture immortality");
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("SingleIterWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 6);
            actor.Body.SecondaryHand.RemoveItem(false);
            secondary.Dispose();
            actor.View.HandsEquipment.UpdateAll();
            UnitEntityData foe = ThreateningFoe(actor, from + Vector3.forward * 1.3f, true);
            var ammunition = new AmmunitionScope();
            var sequence = new AttackSequence();
            sequence.Units.Add(actor);
            sequence.Units.Add(foe);
            IDisposable subscription = EventBus.Subscribe(sequence);
            var log = new ProductLogTap("full-attack.", "handling.");
            try
            {
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                AutoUseReload(actor);
                ammunition.Exactly(0, 0, 4);
                SetRounds(primary, true);
                foreach (object w in Engage(actor, foe)) yield return w;
                if (survive) actor.Descriptor.Stats.HitPoints.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.None);
                else
                {
                    actor.Descriptor.State.Immortality.Release();
                    actor.Descriptor.Damage = Math.Max(0, actor.Descriptor.Stats.HitPoints.ModifiedValue - 1);
                }
                row["foeBefore"] = FoeBudget(foe);
                row["ammunitionBefore"] = ammunition.Counts();
                Fight(actor, target);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var command = new UnitAttack(target) { ForceFullAttack = true };
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("single iterative", () => command.IsFinished || Now() > started + 20, 60);
                yield return GameSeconds(1.0);
                row["commandResult"] = command.Result.ToString();
                row["plannedAttacks"] = command.AllAttacks == null ? 0 : command.AllAttacks.Count;
                row["sequence"] = sequence.Rows;
                row["foeAfter"] = FoeBudget(foe);
                row["actorCanAct"] = actor.Descriptor.State.CanAct;
                row["pistolAfter"] = Loaded(primary);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                subscription.Dispose();
                ammunition.Dispose();
                actor.Descriptor.Damage = 0;
                if (!survive) actor.Descriptor.State.Immortality.Retain();
            }
            RemoveWitness(foe); spawned.Remove(foe); observer.Units.Remove(foe);
            ReleaseWitness(actor, target);
        }
    }
}
