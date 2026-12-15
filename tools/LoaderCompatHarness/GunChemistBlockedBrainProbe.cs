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
                if (__result) active.Offers++;
            }
            private static void Constructed(UnitEntityData __0, UnitCommand __result)
            {
                if (active == null || __0 != active.actor) return;
                active.Attempts++;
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
            row["loadPrimary"] = LoadHand(actor, next, selector, false, true);
            row["loadSecondary"] = LoadHand(actor, next, selector, true, true);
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
                    yield return Until("native recovery after blocked interval", () => observer.Shots.Count > first ||
                        Now() - start > 12, 25);
                    row["afterRecovery"] = window.Counts();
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
