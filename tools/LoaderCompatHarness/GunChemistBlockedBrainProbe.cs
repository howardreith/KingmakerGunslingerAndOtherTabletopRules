using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Brain;
using Kingmaker.Controllers.Brain.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Read the brain's actual questions and construction results. Do not invoke IsAvailable, build
        // a command ourselves or sample the cache while the brain is running.
        private sealed class BrainWindow : IDisposable
        {
            private static BrainWindow active;
            private readonly UnitEntityData actor;
            private readonly HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.GunChemistBrain");
            private readonly MethodInfo available = AccessTools.Method(typeof(BlueprintAiAction), "IsAvailable", new[] { typeof(DecisionContext) });
            private readonly MethodInfo create = AccessTools.Method(typeof(UnitAttack), "CreateAttackCommand",
                new[] { typeof(UnitEntityData), typeof(UnitEntityData) });
            internal int Questions, Offers, Attempts, Refused;
            internal double? FirstOffer, FirstAttempt;
            internal bool MarkerAtOffer, MarkerAtAttempt;
            internal BrainWindow(UnitEntityData unit)
            {
                actor = unit;
                try
                {
                    harmony.Patch(available, null, new HarmonyMethod(typeof(BrainWindow).GetMethod("Asked", Any)) { prioritiy = Priority.Last });
                    harmony.Patch(create, null, new HarmonyMethod(typeof(BrainWindow).GetMethod("Constructed", Any)));
                    active = this;
                }
                catch { Dispose(); throw; }
            }
            private static void Asked(BlueprintAiAction __instance, DecisionContext context, bool __result)
            {
                if (active == null || context == null || context.Unit != active.actor ||
                    __instance.GetType().Name != "BlueprintAiAttack") return;
                active.Questions++;
                if (__result && active.Offers++==0)
                {
                    active.FirstOffer=Now();
                    active.MarkerAtOffer=UsedAllowance(active.actor);
                }
            }
            private static void Constructed(UnitEntityData __0, UnitCommand __result)
            {
                if (active == null || __0 != active.actor) return;
                if(active.Attempts++==0)
                {
                    active.FirstAttempt=Now();
                    active.MarkerAtAttempt=UsedAllowance(active.actor);
                }
                if (__result == null) active.Refused++;
            }
            public void Dispose()
            {
                active = null;
                harmony.Unpatch(create, HarmonyPatchType.Postfix, harmony.Id);
                harmony.Unpatch(available, HarmonyPatchType.Postfix, harmony.Id);
            }
            internal JObject Counts()
            {
                return new JObject { ["questions"] = Questions, ["offers"] = Offers,
                    ["attempts"] = Attempts, ["nullResults"] = Refused };
            }
        }

        private IEnumerable<object> SingleBrain(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon item,
            ActivatableAbility next, AmmunitionScope ammunition, JObject rows, bool automatic)
        {
            const string factory = "KingmakerGunslinger.Firing.EmptyFirearmAttackCommandPatch";
            const string reloads = "KingmakerGunslinger.Reloading.ReloadRuntimeDiagnostics";
            var row = new JObject { ["automatic"] = automatic };
            rows[automatic ? "automatic" : "manual"] = row;
            actor.Commands.InterruptAll(true);
            actor.AutoUseAbility = null;
            SetState(item, EmptyNormal());
            ammunition.Exactly(1, 1, 0);
            row["lastSupply"] = ammunition.Counts();
            // The dual-hand selector is revoked when the second item is put away.
            next.IsOn = false;
            row["lastLoad"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
            row["loaded"] = ItemProof(item);
            QueueNatural(19);
            try { Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, item, 0)); }
            finally { CancelNatural(); }
            if (automatic) AutoUseReload(actor);
            row["before"] = ItemProof(item);
            row["depleted"] = ammunition.Counts();
            row["availableReload"] = actor.GetAvailableAutoUseAbility() != null;
            bool onlyItem = ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, item) &&
                actor.Body.SecondaryHand.MaybeItem == null && (actor.Body.AdditionalLimbs == null || actor.Body.AdditionalLimbs.Count == 0);
            row["onlyItem"] = onlyItem;
            row["autoSet"] = actor.AutoUseAbility != null;
            Expect(onlyItem && MayFire(actor) && (int)row["loaded"]["loadedRounds"] == 1 &&
                (int)row["before"]["loadedRounds"] == 0 && (actor.AutoUseAbility != null) == automatic &&
                !(bool)row["availableReload"] && ((JObject)row["depleted"]).Properties().All(p => (int)p.Value == 0),
                "single brain setup, supply or auto mode is not discriminating");
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            Fight(actor, target);
            int first = observer.Shots.Count;
            long rejected = Counter(factory, "Rejected"), replaced = Counter(factory, "AutoReloadReplacements");
            var brain = BrainCounters.Read();
            using (var window = new BrainWindow(actor))
            {
                actor.IsBrainActive = true;
                try
                {
                    double start = Now();
                    int frames = 0;
                    var samples = new JArray();
                    row["samples"] = samples;
                    Game.Instance.IsPaused = false;
                    while (Now() - start < 3.5 && frames < 3000)
                    {
                        yield return null;
                        frames++;
                        if (Now() - start >= (samples.Count + 1) * 0.5)
                        {
                            var sample = window.Counts();
                            sample["time"] = Now() - start;
                            sample["frame"] = frames;
                            sample["standard"] = actor.CombatState.Cooldown.StandardAction;
                            sample["move"] = actor.CombatState.Cooldown.MoveAction;
                            samples.Add(sample);
                        }
                    }
                    Game.Instance.IsPaused = true;
                    row["blocked"] = window.Counts();
                    row["brain"] = BrainCounters.Read().Since(brain);
                    row["rejected"] = Counter(factory, "Rejected") - rejected;
                    row["replaced"] = Counter(factory, "AutoReloadReplacements") - replaced;
                    row["afterBlock"] = ItemProof(item);
                    row["frames"] = frames;
                    row["elapsed"] = Now() - start;
                    row["blockedRolls"] = observer.Shots.Count - first;
                    row["cooldown"] = actor.CombatState.Cooldown.StandardAction;
                    row["move"] = actor.CombatState.Cooldown.MoveAction;
                    row["autoStillSet"] = actor.AutoUseAbility != null;
                    replaced = Counter(factory, "AutoReloadReplacements");
                    long resumed = Counter(factory, "AutoReloadResumedAttacks");
                    ammunition.Exactly(1, 1, 0);
                    if (!automatic) row["ordinary"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                    row["ready"] = ItemProof(item);
                    row["legalReload"] = actor.GetAvailableAutoUseAbility() != null;
                    row["readySupply"] = ammunition.Counts();
                    // Native auto-use may select Reload directly instead of asking the attack
                    // factory to replace an order. Measure actual ability delivery either way.
                    long loads = Counter(reloads, "Loaded");
                    long loadAttempts = Counter(reloads, "Attempts");
                    long loadFaults = Counter(reloads, "Faults");
                    QueueNatural(19);
                    Game.Instance.IsPaused = false;
                    yield return Until("single item brain recovery", () => observer.Shots.Count > first ||
                        Now() - start > 21, 35);
                    Game.Instance.IsPaused = true;
                    row["recovered"] = window.Counts();
                    row["recoveryRejected"] = Counter(factory, "Rejected") - rejected - (long)row["rejected"];
                    row["reloadAttempts"] = Counter(reloads, "Attempts") - loadAttempts;
                    row["reloadDeliveries"] = Counter(reloads, "Loaded") - loads;
                    row["reloadFaults"] = Counter(reloads, "Faults") - loadFaults;
                    row["after"] = ItemProof(item);
                    row["supply"] = ammunition.Counts();
                    row["replacement"] = Counter(factory, "AutoReloadReplacements") - replaced;
                    row["resumed"] = Counter(factory, "AutoReloadResumedAttacks") - resumed;
                    row["sameItem"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, item) &&
                        observer.Shots.Count == first + 1 && ReferenceEquals(observer.Shots[first].Key.Weapon, item);
                    row["recoveryTime"] = Now() - start;
                    Expect((double)row["elapsed"] >= 3 && frames > 3 && (int)row["blocked"]["questions"] > 1 &&
                        (int)row["blockedRolls"] == 0 && (float)row["cooldown"] == 0 && (float)row["move"] == 0 &&
                        (long)row["replaced"] == 0 && (int)row["afterBlock"]["loadedRounds"] == 0 &&
                        (bool)row["autoStillSet"] == automatic, "single item blocked control is incomplete");
                    Expect((bool)row["sameItem"] && (bool)row["legalReload"] == automatic &&
                        (long)row["recoveryRejected"] == (long)row["replacement"] &&
                        (int)row["recovered"]["nullResults"] == (int)row["blocked"]["nullResults"] &&
                        (int)row["ready"]["loadedRounds"] == (automatic ? 0 : 1) &&
                        (int)row["after"]["loadedRounds"] == 0 &&
                        ((JObject)row["supply"]).Properties().All(p => (int)p.Value == 0) &&
                        (long)row["reloadAttempts"] == (automatic ? 1 : 0) &&
                        (long)row["reloadDeliveries"] == (automatic ? 1 : 0) && (long)row["reloadFaults"] == 0 &&
                        (long)row["replacement"] <= (automatic ? 1 : 0) &&
                        (long)row["resumed"] == (long)row["replacement"], "single item ordinary or automatic recovery failed");
                    Expect((int)row["blocked"]["offers"] == 0 && (int)row["blocked"]["attempts"] == 0 &&
                        (int)row["blocked"]["nullResults"] == 0 && (long)row["brain"]["availabilityChangesLogged"] <= 1 &&
                        (long)row["rejected"] == 0, "single item repeatedly offered or rejected an impossible order");
                }
                finally
                {
                    CancelNatural();
                    actor.IsBrainActive = false;
                    actor.AutoUseAbility = null;
                    actor.Commands.InterruptAll(true);
                    Game.Instance.IsPaused = true;
                }
            }
        }

        private IEnumerable<object> BlockedBrain(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon p1,
            ItemEntityWeapon p2, ActivatableAbility next, ActivatableAbility selector, BlueprintAbilityResource resource,
            AmmunitionScope ammunition, JObject rows, bool livePrimary)
        {
            Game.Instance.IsPaused = true;
            actor.Commands.InterruptAll(true);
            actor.Descriptor.Resources.Restore(resource);
            ammunition.Exactly(2, 2, 0);
            SetState(p1, EmptyNormal());
            SetState(p2, EmptyNormal());
            var row = new JObject();
            rows[livePrimary ? "livePrimary" : "liveSecondary"] = row;
            int initial=Uses(actor);
            foreach(var w in EligiblePreparation(actor,row,"firstWindow",tickNormally:true))yield return w;
            row["loadPrimary"]=LoadHand(actor,next,SelectionToggle(actor),false,true);
            row["firstPaid"]=ItemProof(p1);
            foreach(var w in EligiblePreparation(actor,row,"secondWindow",tickNormally:true))yield return w;
            row["loadSecondary"]=LoadHand(actor,next,SelectionToggle(actor),true,true);
            selector=SelectionToggle(actor);
            row["pair"]=new JArray(ItemProof(p1),ItemProof(p2));
            Expect(Uses(actor)==initial-2 && Hands22(actor,p1,p2) && row["pair"].All(LivePreparation) &&
                (long?)row["firstPaid"]["deadlineTicks"]==(long?)row["pair"][0]["deadlineTicks"],
                "two distinct preparation windows for blocked brain");
            var live = livePrimary ? p1 : p2;
            var empty = livePrimary ? p2 : p1;
            QueueNatural(19);
            try { Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, empty, 0)); }
            finally { CancelNatural(); }
            ammunition.Exactly(0, 0, 0);
            row["liveBefore"] = ItemProof(live);
            row["emptyBefore"] = ItemProof(empty);
            var check = Product("KingmakerGunslinger.Firing.DualFirearmAttackRuntime").GetMethods(Any)
                .Single(m => m.Name == "MayConstructAttack" && m.GetParameters().Length == 2);
            var args = new object[] { actor, null };
            row["canConstruct"] = (bool)check.Invoke(null, args);
            row["reason"] = (string)args[1];
            row["marker"] = UsedAllowance(actor);
            Expect(UsedAllowance(actor) && (string)row["liveBefore"]["layerStatus"] == "Present" &&
                (int)row["emptyBefore"]["loadedRounds"] == 0 && !(bool)row["canConstruct"], "blocked brain precondition");
            int first = observer.Shots.Count;
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            Fight(actor, target);
            var brain = BrainCounters.Read();
            const string construction = "KingmakerGunslinger.Firing.EmptyFirearmAttackCommandPatch";
            long rejected = Counter(construction, "Rejected");
            using (var window = new BrainWindow(actor))
            {
                actor.IsBrainActive = true;
                try
                {
                    double start = Now();
                    int frames = 0;
                    var samples = new JArray();
                    row["samples"] = samples;
                    Game.Instance.IsPaused = false;
                    while (Now() - start < (livePrimary ? 4.5 : 3.0) && UsedAllowance(actor) && frames < 3000)
                    {
                        yield return null;
                        frames++;
                        if (Now() - start >= (samples.Count + 1) * 0.5)
                        {
                            var sample = window.Counts();
                            sample["time"] = Now() - start;
                            sample["frame"] = frames;
                            samples.Add(sample);
                        }
                    }
                    Game.Instance.IsPaused = true;
                    row["blocked"] = window.Counts();
                    row["brainCounters"] = BrainCounters.Read().Since(brain);
                    row["rejected"] = Counter(construction, "Rejected") - rejected;
                    row["cooldown"] = actor.CombatState.Cooldown.StandardAction;
                    row["frames"] = frames;
                    row["elapsed"] = Now() - start;
                    row["markerStillActive"] = UsedAllowance(actor);
                    row["rollsWhileBlocked"] = observer.Shots.Count - first;
                    row["liveAfter"] = ItemProof(live);
                    row["emptyAfter"] = ItemProof(empty);
                    bool blocked = UsedAllowance(actor) && Kept(row, "live") && observer.Shots.Count == first &&
                        (int)row["emptyAfter"]["loadedRounds"] == 0 && frames >= 3 && window.Questions > 1;
                    if (!livePrimary)
                    {
                        ammunition.Exactly(1, 1, 0);
                        row["ordinaryLoad"] = LoadHand(actor, next, selector, false, false);
                        row["ordinaryReady"] = ItemProof(empty);
                    }
                    row["sameHands"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, p1) &&
                        ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, p2);
                    Game.Instance.IsPaused = false;
                    var recoverySamples=new JArray();
                    row["recoverySamples"]=recoverySamples;
                    double previous=-1;
                    yield return Until("native recovery after blocked interval", () => {
                        double elapsed=Now()-start;
                        if(elapsed-previous>=0.25)
                        {
                            var entry=window.Counts();
                            entry["elapsed"]=elapsed;
                            entry["marker"]=UsedAllowance(actor);
                            entry["standard"]=actor.CombatState.Cooldown.StandardAction;
                            entry["move"]=actor.CombatState.Cooldown.MoveAction;
                            entry["initiative"]=actor.CombatState.Cooldown.Initiative;
                            entry["running"]=new JArray(actor.Commands.Raw.Where(c=>c!=null && !c.IsFinished).Select(c=>c.GetType().Name));
                            recoverySamples.Add(entry);
                            previous=elapsed;
                        }
                        return observer.Shots.Count>first || elapsed>12;
                    },25);
                    row["afterRecovery"] = window.Counts();
                    row["offerSeconds"]=window.FirstOffer-start;
                    row["attemptSeconds"]=window.FirstAttempt-start;
                    row["markerAtOffer"]=window.MarkerAtOffer;
                    row["markerAtAttempt"]=window.MarkerAtAttempt;
                    row["firstRecoveryHand"] = observer.Shots.Count > first ? Hand(actor, observer.Shots[first].Key.Weapon) : null;
                    row["atRecovery"] = Now() - start;
                    row["markerAtRecovery"] = UsedAllowance(actor);
                    row["recoveredLive"] = ItemProof(live);
                    row["recoveredOther"] = ItemProof(empty);
                    Expect(blocked && (bool)row["sameHands"] && observer.Shots.Count > first &&
                        ReferenceEquals(observer.Shots[first].Key.Weapon, livePrimary ? live : empty),
                        "blocked state or recovery not discriminated");
                    row["repeatRefusal"] = (long)row["rejected"] > 3 && (int)row["blocked"]["attempts"] > 3;
                    Expect((int)row["blocked"]["offers"] == 0 && (int)row["blocked"]["attempts"] == 0 &&
                        (long)row["rejected"] == 0 && (float)row["cooldown"] == 0 &&
                        (long)row["brainCounters"]["attackActionWithheldFromBrain"] > 1 &&
                        (int)row["afterRecovery"]["attempts"] > 0 &&
                        window.FirstOffer.HasValue && window.FirstAttempt.HasValue &&
                        window.MarkerAtOffer==!livePrimary && window.MarkerAtAttempt==!livePrimary &&
                        (livePrimary ? (double)row["atRecovery"] >= 6 && (int)row["recoveredLive"]["loadedRounds"] == 0 :
                            (bool)row["markerAtRecovery"] && (int)row["recoveredOther"]["loadedRounds"] == 0 &&
                            (string)row["recoveredLive"]["layerStatus"] == "Present"),
                        "the brain offered or constructed a blocked order, spent an action, or lost legal recovery");
                }
                finally
                {
                    actor.IsBrainActive = false;
                    actor.Commands.InterruptAll(true);
                    Game.Instance.IsPaused = true;
                }
            }
        }
    }
}
