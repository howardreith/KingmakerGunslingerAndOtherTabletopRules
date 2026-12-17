using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Harmony12.ILCopying;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Separate from the forced full-attack fixtures. One handler call, live brain,
        // unchanged cooldowns, same shooter, victim and observation period in each row.
        private sealed class FollowTrace
        {
            internal UnitEntityData Actor, Target;
            internal ItemEntityWeapon Weapon;
            internal UnitAttack First;
            internal object Order;
            internal bool Firearm, Counters;
            internal AmmunitionScope Stock;
            internal readonly JArray Events = new JArray();
            internal readonly List<UnitAttack> Attacks = new List<UnitAttack>();
            internal readonly Stack<JObject> Advances = new Stack<JObject>();
            internal readonly Stack<JObject> BeforeShot = new Stack<JObject>();
            internal readonly Stack<int> Starts = new Stack<int>();
            internal Observer Watch;
            internal readonly object Ledger = ProductStatic(OrderType22,"Ledger");

            internal object Query(string name, params object[] args) =>
                Ledger.GetType().GetMethod(name, Any).Invoke(Ledger, args);

            internal JObject Snapshot(UnitCommand c)
            {
                var binding = Binding22(c);
                object order = binding == null ? null : Member(binding,"Order");
                object current = Query("Current", Actor);
                var attack = c as UnitAttack;
                var cd = Actor.CombatState.Cooldown;
                return new JObject {
                    ["command"]=Id19(c), ["frame"]=Time.frameCount, ["seconds"]=Now(),
                    ["kind"]=c?.GetType().Name, ["target"]=attack?.Target?.UniqueId,
                    ["victimHP"]=Target.HPLeft, ["actor"]=Actor.UniqueId,
                    ["weapon"]=Id19(Actor.Body.PrimaryHand.MaybeWeapon), ["brain"]=Actor.IsBrainActive,
                    ["acted"]=c?.IsActed, ["finished"]=c?.IsFinished, ["result"]=c?.Result.ToString(),
                    ["standard"]=cd.StandardAction, ["move"]=cd.MoveAction, ["swift"]=cd.SwiftAction,
                    ["stock"]=Stock.Counts(), ["uses"]=Uses(Actor),
                    ["order"]=Id19(order), ["current"]=Id19(current),
                    ["owner"]=order==null ? 0 : Id19(Member(order,"Owner")),
                    ["originalOwner"]=Order==null ? 0 : Id19(Member(Order,"Owner")),
                    ["originalCancelled"]=Order!=null && (bool)Member(Order,"Cancelled"),
                    ["submission"]=binding==null ? 0L : (long)Member(binding,"Submission"),
                    ["accepted"]=order!=null && (bool)Member(order,"Accepted"),
                    ["exact"]=order!=null && ReferenceEquals(order,current) &&
                        ReferenceEquals(Member(order,"Owner"),c) && ReferenceEquals(c.Executor,Actor) &&
                        ReferenceEquals(Member(order,"CommandContainer"),Actor.Commands) &&
                        ReferenceEquals(Member(order,"Actor"),Actor) && ReferenceEquals(Member(order,"Weapon"),Weapon) &&
                        ReferenceEquals(Member(order,"Target"),Target) && ReferenceEquals(attack?.Target,Target) &&
                        !(bool)Member(order,"Cancelled") && !(bool)Member(binding,"Preview") &&
                        !(bool)Member(binding,"Proposal") && (Actor.Commands.Raw.Contains(c) || Actor.Commands.Queue.Contains(c)),
                    ["suppressed"]=Firearm && (bool)Query("IsSuppressed",Actor,Weapon),
                    ["requiresOrder"]=Firearm && (bool)Query("RequiresOrder",Actor,Weapon),
                    ["fullMode"]=FullAttackArm(Actor).IsOn, ["reloadMode"]=Toggle(Actor).IsOn,
                    ["selected"]=Actor.AutoUseAbility!=null, ["allowanceSpent"]=UsedAllowance(Actor)
                };
            }

            internal JObject Record(string name, UnitCommand c)
            {
                var e = Snapshot(c);
                e["event"]=name;
                Events.Add(e);
                return e;
            }
        }

        private static FollowTrace follow;
        private static bool Observing(UnitCommand c) => follow!=null && c!=null &&
            ReferenceEquals(c.Executor,follow.Actor) && (c is UnitAttack || c is UnitUseAbility);

        private static JObject PlanAt(UnitAttack cmd) => new JObject {
            ["index"]=cmd.GetAttackIndex(), ["count"]=cmd.AllAttacks.Count,
            ["remaining"]=cmd.PlannedAttack!=null, ["plan"]=Id19(cmd.PlannedAttack),
            ["result"]=cmd.Result.ToString(), ["frame"]=Time.frameCount
        };

        private static void BeforeAdvance(UnitAttack __instance, bool __0)
        {
            if (!Observing(__instance)) return;
            var e = follow.Record("advance", __instance);
            e["entry"]=PlanAt(__instance);
            e["animationSeconds"]=(float)Member(__instance,"m_AnimationsDuration");
            e["ignoreCooldown"]=__instance.IsIgnoreCooldown;
            e["first"]=__0;
            e["priorResult"]=__instance.Result.ToString();
            e["originalRan"]=false;
            follow.Advances.Push(e);
        }

        // A skipped original also reaches a Harmony postfix. Mark actual execution
        // inside the body and preserve every existing instruction and return.
        private static IEnumerable<CodeInstruction> MarkAdvance(IEnumerable<CodeInstruction> source)
        {
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return new CodeInstruction(OpCodes.Call,typeof(DeedLifecycleProbe).GetMethod("InAdvance",Any));
            foreach (var instruction in source) yield return instruction;
        }

        private static void InAdvance(UnitAttack cmd)
        {
            if (!Observing(cmd)) return;
            var e = follow.Advances.Peek();
            e["originalRan"]=true;
            e["body"]=PlanAt(cmd);
        }

        private static void AfterAdvance(UnitAttack __instance, bool __result)
        {
            if (!Observing(__instance)) return;
            var e = follow.Advances.Pop();
            e["exit"]=PlanAt(__instance);
            e["started"]=__result;
            e["planRemaining"]=__instance.PlannedAttack!=null;
        }

        private static void BeforeFollowAction(UnitAttack __instance)
        {
            if (!Observing(__instance)) return;
            follow.Starts.Push(follow.Watch.Shots.Count);
            var before = follow.Snapshot(__instance);
            if (follow.Firearm && __instance.PlannedAttack?.Weapon != null)
                before["item"] = ItemProof(__instance.PlannedAttack.Weapon);
            follow.BeforeShot.Push(before);
        }

        private static void FollowAction(UnitAttack __instance, UnitCommand.ResultType __result)
        {
            if (!Observing(__instance)) return;
            var e = follow.Record("action",__instance);
            e["beforeShot"] = follow.BeforeShot.Pop();
            e["priorResult"]=__instance.Result.ToString();
            e["result"]=__result.ToString();
            e["reloads"]=inlineSteps.Count;
            e["planAfter"]=PlanAt(__instance);
            if (!follow.Attacks.Contains(__instance)) follow.Attacks.Add(__instance);
            e["rolls"]=new JArray(follow.Watch.Shots.Skip(follow.Starts.Pop())
                .Where(p=>p.Key.Initiator==follow.Actor).Select(p=>new JObject {
                ["rollId"]=Id19(p.Key), ["weapon"]=Id19(p.Key.Weapon), ["actor"]=p.Key.Initiator.UniqueId,
                ["target"]=p.Key.Target?.UniqueId, ["observed"]=p.Value.DeepClone() }));
        }

        private static void FollowInterrupt(UnitCommand __instance)
        {
            if (!Observing(__instance)) return;
            var stack = new StackTrace(false).GetFrames() ?? new StackFrame[0];
            var e = follow.Record("interrupt",__instance);
            e["priorResult"]=__instance.Result.ToString();
            e["reloads"]=inlineSteps.Count;
            e["stack"]=new JArray(stack.Select(f=>{
                var m=f.GetMethod();
                return new JObject { ["type"]=m?.DeclaringType?.FullName, ["method"]=m?.Name,
                    ["assembly"]=m?.Module?.Assembly?.GetName()?.Name, ["il"]=f.GetILOffset() };
            }));
            e["callers"]=new JArray(stack.Select(f=>f.GetMethod()).Where(m=>
                m?.DeclaringType?.Namespace?.StartsWith("Kingmaker.")==true).Select(m=>m.DeclaringType.Name+"."+m.Name));
        }

        private static void EndFollow(UnitCommand __instance)
        {
            if (Observing(__instance)) follow.Record("ended",__instance);
        }

        private static void FollowPayment(object __0, object __1)
        {
            if (follow==null || __0==null || !follow.Firearm) return;
            var c = Member(__0,"FullAttack") as UnitAttack;
            var e = follow.Record("reload",c);
            e["succeeded"]=__1!=null && (bool)Member(__1,"Succeeded");
            e["paid"]=__1!=null && (bool)Member(__1,"AttachmentCommitted");
            e["item"]=ItemProof(loadWeapon??follow.Weapon);
            e["transaction"]=Id19(__1);
            e["before"]=pendingLoad;
            pendingLoad=null;
            loadWeapon=null;
            if (follow.Counters)
            {
                e["nextBar"]=follow.Actor.UISettings.GetSlot(0,follow.Actor)?.GetResource();
                e["fullBar"]=follow.Actor.UISettings.GetSlot(1,follow.Actor)?.GetResource();
            }
            if (c!=null && ReferenceEquals(c,follow.First)) inlineSteps.Add(e.DeepClone());
        }

        private static bool FollowOpener(JObject row, bool gun, bool paid)
        {
            var click = row["click"];
            if ((bool?)row["handled"]!=true || (int?)row["bab"]!=11 || (bool?)row["haste"]!=false ||
                (int?)row["level"]!=15 || (bool?)row["turnBased"]!=false ||
                (bool?)row["offHandEmpty"]!=true || (bool?)row["forced"]!=false ||
                (bool?)row["isFullAttack"]!=true || (int?)row["plannedAttacks"]!=3 ||
                row["earnedOrder"]?.Count()!=3 || row["earnedOrder"].Any(t=>(string)t["hand"]!="primary") ||
                (bool?)click?["selected"]!=gun || (bool?)click["fullMode"]!=paid || (bool?)click["reloadMode"]!=false ||
                (bool?)click["brain"]!=true || (bool?)click["requiresOrder"]!=false ||
                (bool?)click["suppressed"]!=false || (string)click["target"]!=(string)row["targetId"]) return false;
            if (!gun) return (int?)click["order"]==0;
            return (bool?)click["exact"]==true && (bool?)click["accepted"]==true && (long?)click["submission"]>0 &&
                (int?)click["command"]==(int?)row["commandId"] && (int?)click["owner"]==(int?)row["commandId"] &&
                (int?)row["itemBefore"]?["loadedRounds"]==1 &&
                (string)row["itemBefore"]["layerStatus"]==(paid?"Present":"Absent") &&
                (!paid || ((string)row["itemBefore"]["record"]??"").Contains(";modifier=1;"));
        }

        private static bool FollowFirst(JObject row, bool gun, bool paid)
        {
            var chain = row["lifecycle"].Where(e=>(int?)e["command"]==(int?)row["commandId"]).ToArray();
            var actions = chain.Where(e=>(string)e["event"]=="action").ToArray();
            var end = chain.Where(e=>(string)e["event"]=="ended").ToArray();
            if (actions.Length!=3 || end.Length!=1 || (int?)end[0]["victimHP"]<=0 ||
                (int?)end[0]["uses"]!=(int?)row["click"]["uses"]-(paid?2:0) ||
                (int?)row["click"]["stock"]["paperCartridges"]-(int?)end[0]["stock"]["paperCartridges"]!=(gun?2:0) ||
                chain.TakeWhile(e=>e!=actions[2]).Any(e=>(string)e["event"]=="interrupt" || (string)e["event"]=="ended")) return false;
            if (gun && row["boundRolls"]?.Count()!=3) return false;
            var seen = new HashSet<int>();
            for (int i=0;i<3;i++)
            {
                var action = actions[i];
                var rolls = action["rolls"];
                if (rolls?.Count()!=1 || !seen.Add((int)rolls[0]["rollId"]) ||
                    (int?)rolls[0]["weapon"]!=(int?)row["itemId"] || (string)rolls[0]["target"]!=(string)row["targetId"] ||
                    (bool?)rolls[0]["observed"]["hit"]!=true || (string)action["result"]!=(i==2?"Success":"None")) return false;
                if (!gun) continue;
                var b = row["boundRolls"][i];
                string contact = (i==0?"Fire/":"Acid/")+(string)row["targetId"]+"/"+(string)row["actorId"]+(i==0?"/1":"/2");
                if (!BoundRoll(row,b,i,paid?"live":"ordinary") || (int?)b["rollId"]!=(int?)rolls[0]["rollId"] ||
                    (bool?)b["delivered"]!=paid || (paid ? !((int?)b["applied"]>0) || (string)b["contact"]!=contact
                    : (int?)b["applied"]!=0 || (string)b["contact"]!=null)) return false;
            }
            return !gun || row["reloads"].Count()==2 &&
                row["reloads"].All(e=>(bool?)e["succeeded"]==true && (bool?)e["paid"]==paid);
        }

        private static bool RanPlan(JToken e, int index, bool present)
        {
            var state=e["entry"];
            return (bool?)e["originalRan"]==true && (bool?)e["first"]==(index==0) &&
                (bool?)e["started"]==present && (bool?)e["planRemaining"]==present &&
                (int?)state?["count"]==3 && (int?)state["index"]==index &&
                (bool?)state["remaining"]==present && ((int?)state["plan"]!=0)==present &&
                (string)state["result"]==(present?"None":"Success") &&
                JToken.DeepEquals(state,e["body"]) && JToken.DeepEquals(state,e["exit"]);
        }

        private static bool ChargedAfter(JObject row,JToken action)
        {
            // OnAction runs before native cooldown accounting. Require the
            // acted command itself in the next recorded frame, never a later turn.
            return (double?)action["standard"]==0 && row["changes"].Any(e=>
                (int?)e["frame"]==(int?)action["frame"]+1 && (double?)e["standard"]>0 &&
                e["commands"]["active"].Any(c=>(int?)c["id"]==(int?)action["command"] &&
                    (string)c["class"]=="UnitAttack" && (bool?)c["acted"]==true));
        }

        private static bool FollowNext(JObject row)
        {
            var events = row["lifecycle"].ToArray();
            bool gun = row["itemBefore"]!=null;
            var id=(int)row["commandId"];
            var actions=events.Where(e=>(string)e["event"]=="action").ToArray();
            var first=events.Where(e=>(int?)e["command"]==id).ToArray();
            var advances=first.Where(e=>(string)e["event"]=="advance").ToArray();
            if (id==0 || advances.Length!=3 || actions.Length<4 || actions.Length!=(int?)row["actorRolls"] ||
                (string)row["commandResult"]!="Success" || (string)first.Last()["event"]!="ended" ||
                (string)first.Last()["result"]!="Success" || (int?)first.Last()["victimHP"]<=0 ||
                events.Any(e=>(string)e["event"]=="interrupt" || (bool?)e["suppressed"]!=false ||
                    (bool?)e["originalCancelled"]!=false || (bool?)e["brain"]!=true) ||
                (int?)row["final"]["victimHP"]<=0 || (double?)row["elapsed"]<10.5) return false;
            for (int i=0;i<3;i++)
                if (!RanPlan(advances[i],i,true) || (int?)actions[i]["command"]!=id ||
                    (int?)advances[i]["frame"]>=(int?)actions[i]["frame"]) return false;
            var next=actions[3];
            int successor=(int)next["command"];
            if (successor==id || successor==0 || (int?)first.Last()["frame"]>=(int?)next["frame"] ||
                (double?)next["seconds"]-(double?)actions[0]["seconds"]<5.9 ||
                !ChargedAfter(row,actions[0]) || !ChargedAfter(row,next) ||
                !events.Any(e=>(int?)e["command"]==successor && (string)e["event"]=="advance" &&
                    (int?)e["frame"]>(int?)first.Last()["frame"] && (int?)e["frame"]<(int?)next["frame"] &&
                    RanPlan(e,0,true) && (double?)e["standard"]==0)) return false;
            if (actions.Any(e=>(string)e["target"]!=(string)row["targetId"] || e["rolls"]?.Count()!=1 ||
                (string)e["rolls"][0]["target"]!=(string)row["targetId"] ||
                (string)e["rolls"][0]["actor"]!=(string)row["actorId"] ||
                (int?)e["rolls"][0]["weapon"]!=(int?)row["itemId"]) ||
                actions.Select(e=>(int)e["rolls"][0]["rollId"]).Distinct().Count()!=actions.Length) return false;
            var reloads=events.Where(e=>(string)e["event"]=="reload").ToArray();
            if (!gun) return reloads.Length==0 && JToken.DeepEquals(row["click"]["stock"],row["final"]["stock"]) &&
                (int?)row["click"]["uses"]==(int?)row["final"]["uses"];
            var click=row["click"];
            var reload=events.Where(e=>(string)e["event"]=="ended" && (string)e["kind"]=="UnitUseAbility" &&
                (int?)e["frame"]>(int?)first.Last()["frame"] && (int?)e["frame"]<(int?)next["frame"]).ToArray();
            if (reload.Length!=1 || (string)reload[0]["result"]!="Success" ||
                (long?)reload[0]["submission"]<=(long?)click["submission"] ||
                (long?)next["submission"]<=(long?)reload[0]["submission"] ||
                actions.Concat(reload).Any(e=>(int?)e["current"]!=(int?)click["order"] ||
                    (int?)e["order"]!=(int?)click["order"] || (int?)e["owner"]!=(int?)e["command"] ||
                    (bool?)e["accepted"]!=true) || actions.Any(e=>(bool?)e["exact"]!=true) ||
                reloads.Length!=actions.Length-1 || row["allReceipts"]?.Count()!=actions.Length) return false;
            int paper=(int)click["stock"]["paperCartridges"], uses=(int)click["uses"];
            long last=0;
            for(int i=0;i<actions.Length;i++)
            {
                var b=row["allReceipts"][i];
                bool paid=(string)b["receipt"]=="live/1/0";
                if ((int?)b["commandId"]!=(int?)actions[i]["command"] ||
                    (int?)b["rollId"]!=(int?)actions[i]["rolls"][0]["rollId"] ||
                    (long?)b["receiptId"]<=last || (int?)b["ordinal"]!=i%3 ||
                    (string)b["hand"]!="primary" || (bool?)b["bound"]!=true ||
                    (string)b["actorId"]!=(string)row["actorId"] || (string)b["targetId"]!=(string)row["targetId"] ||
                    (int?)b["itemId"]!=(int?)row["itemId"] || (!paid && (string)b["receipt"]!="ordinary/1/0")) return false;
                last=(long)b["receiptId"];
                if (i==0) continue;
                var r=reloads[i-1];
                if (paid) uses--;
                if ((bool?)r["succeeded"]!=true || (bool?)r["paid"]!=paid ||
                    (int?)r["frame"]<=(int?)actions[i-1]["frame"] || (int?)r["frame"]>(int?)actions[i]["frame"] ||
                    (int?)r["item"]["instanceHash"]!=(int?)row["itemId"] ||
                    (int?)r["stock"]["paperCartridges"]!=--paper || (int?)r["uses"]!=uses ||
                    (int?)actions[i]["uses"]!=uses || (int?)actions[i]["stock"]["paperCartridges"]!=paper) return false;
            }
            return (int?)row["final"]["uses"]==uses && (int?)row["final"]["stock"]["paperCartridges"]==paper;
        }

        // Deliberately accelerated diagnostic only. No credit for an early interrupt.
        private static bool PacingTrace(JObject row,bool ignore)
        {
            var events=row["lifecycle"].ToArray();
            var advances=events.Where(e=>(string)e["event"]=="advance").ToArray();
            var stops=events.Where(e=>(string)e["event"]=="interrupt").ToArray();
            var actions=events.Where(e=>(string)e["event"]=="action").ToArray();
            if ((bool?)row["forced"]!=true || (bool?)row["isFullAttack"]!=true ||
                (int?)row["actorRolls"]!=3 || actions.Length!=3 || advances.Length<3 ||
                advances.Any(e=>(bool?)e["ignoreCooldown"]!=ignore ||
                    (double?)e["animationSeconds"]!=(ignore?3:6)) ||
                (int?)row["bab"]!=11 || (bool?)row["haste"]!=false) return false;
            for(int i=0;i<3;i++)
                if (!RanPlan(advances[i],i,true) || (int?)advances[i]["frame"]>=(int?)actions[i]["frame"]) return false;
            if (!ignore) return stops.Length==0 && advances.Length==3 && (string)row["commandResult"]=="Success";
            if (stops.Length!=1 || advances.Length!=4 || !RanPlan(advances[3],3,false)) return false;
            var stop=stops[0];
            return (string)row["commandResult"]=="Interrupt" && (string)actions[2]["result"]=="Success" &&
                (int?)advances[3]["frame"]>(int?)actions[2]["frame"] &&
                (int?)stop["frame"]==(int?)advances[3]["frame"] && (int?)stop["command"]==(int?)row["commandId"] &&
                (string)stop["priorResult"]=="Success" && (bool?)stop["finished"]==false &&
                stop["stack"].Any(f=>(string)f["type"]==typeof(UnitAttack).FullName && (string)f["method"]=="OnTick");
        }

        private IEnumerator<object> GunChemistNextOrder(bool comparePacing=false)
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["nextOrder"]=rows;
            var actor = BoundaryChemist(out var gun,out var pool,out var next,true,15);
            var target = Dummy(actor,actor.Position + actor.OrientationDirection*5f);
            rows["isolated"]=IsolateAttackWitnesses(actor,target);
            var set = ProductStatic(GunChemistRuntimeType,"Blueprints");
            actor.Descriptor.AddFact((BlueprintFeature)Member(set,"ExplodingBullet"));
            var explode = Owned(actor,(BlueprintActivatableAbility)Member(set,"ExplodingBulletToggle"));
            var features = (System.Collections.IDictionary)Member(set,"ConversionFeatures");
            var toggles = (System.Collections.IDictionary)Member(set,"ConversionToggles");
            actor.Descriptor.AddFact((BlueprintFeature)features["acid-bomb"]);
            foreach (var frame in Frames(8)) yield return frame;
            var acid = Owned(actor,(BlueprintActivatableAbility)toggles[2]);
            var mode = FullAttackArm(actor);
            var harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.NextOrder");
            var advance = typeof(UnitAttack).GetMethod("TryStartNextAttack",Any);
            var action = typeof(UnitAttack).GetMethod("OnAction",Any);
            var interrupt = typeof(UnitCommand).GetMethod("Interrupt",Any);
            var ended = typeof(UnitCommand).GetMethod("OnEnded",Any);
            var payment = Product(GunChemistRuntimeType).GetMethod("AfterReload",Any);
            HarmonyMethod Hook(string name,int priority) => new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod(name,Any)) { prioritiy=priority };
            try
            {
                harmony.Patch(advance,Hook("BeforeAdvance",Priority.First+10),Hook("AfterAdvance",Priority.Last-10),
                    Hook("MarkAdvance",Priority.First));
                harmony.Patch(action,Hook("BeforeFollowAction",Priority.First+10),Hook("FollowAction",Priority.Last-10));
                harmony.Patch(interrupt,Hook("FollowInterrupt",Priority.First+10));
                harmony.Patch(ended,null,Hook("EndFollow",Priority.Last-10));
                harmony.Patch(payment,null,Hook("FollowPayment",Priority.Last-10));
                using (var stock = new AmmunitionScope())
                {
                    var cases = comparePacing ? new[] {"crossbow","ordinary","infused","pacedBow","fastBow","pacedGun","fastGun"}
                        : new[] {"crossbow","ordinary","infused"};
                    foreach (string name in cases)
                    {
                        bool forced=name.StartsWith("paced") || name.StartsWith("fast");
                        bool ignore=name.StartsWith("fast");
                        bool firearm=name!="crossbow" && !name.EndsWith("Bow"), paid=name=="infused" || name.EndsWith("Gun");
                        var row = new JObject();
                        rows[name]=row;
                        actor.AutoUseAbility=null;
                        mode.IsOn=next.IsOn=explode.IsOn=acid.IsOn=false;
                        if (!firearm)
                        {
                            if (actor.Body.PrimaryHand.MaybeWeapon?.Blueprint!=Blueprint<BlueprintItemWeapon>("crossbow"))
                                Equip(actor,Blueprint<BlueprintItemWeapon>("crossbow"));
                        }
                        else if (!ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon,gun))
                            actor.Body.PrimaryHand.InsertItem(gun);
                        Fight(actor,target);
                        Game.Instance.IsPaused=false;
                        yield return GameSeconds(6.6);
                        Game.Instance.IsPaused=true;
                        var weapon = actor.Body.PrimaryHand.MaybeWeapon;
                        stock.Exactly(20,20,24);
                        if (firearm)
                        {
                            AutoUseReload(actor);
                            if (paid) explode.IsOn=true;
                            PrepareLoad(actor,gun,pool,next,paid);
                            mode.IsOn=paid;
                            row["itemBefore"]=ItemProof(gun);
                        }
                        Game.Instance.UI.SelectionManager.SelectUnit(actor.View,true,false,false);
                        row["level"]=actor.Descriptor.Progression.GetClassLevel(
                            ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid));
                        row["bab"]=actor.Descriptor.Stats.BaseAttackBonus.ModifiedValue;
                        row["turnBased"]=TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
                        row["haste"]=actor.Descriptor.Buffs.RawFacts.Any(b=>b.Blueprint.AssetGuid==NativeHasteBuff);
                        row["offHandEmpty"]=actor.Body.SecondaryHand.MaybeItem==null;
                        row["earnedOrder"]=Order17(actor);
                        row["actorId"]=actor.UniqueId;
                        row["targetId"]=target.UniqueId;
                        row["itemId"]=Id19(weapon);
                        row["weapon"]=weapon.Blueprint.name;
                        row["input"]=forced?"direct diagnostic command":"ClickUnitHandler.OnClick once, software";
                        int start=observer.Shots.Count;
                        inlineSteps=new JArray();
                        var log = new FollowTrace { Actor=actor,Target=target,Weapon=weapon,
                            Firearm=firearm,Stock=stock,Watch=observer };
                        row["lifecycle"]=log.Events;
                        actor.IsBrainActive=!forced;
                        follow=log;
                        QueueNatural(19);
                        if (forced)
                        {
                            var diagnostic=new UnitAttack(target) { ForceFullAttack=true };
                            if (ignore) diagnostic.IgnoreCooldown(null);
                            actor.Commands.Run(diagnostic);
                        }
                        else row["handled"]=new ClickUnitHandler().OnClick(target.View.gameObject,target.Position,0);
                        var cmd=actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitAttack>()
                            .FirstOrDefault(c=>!c.IsFinished && c.Executor==actor && c.Target==target);
                        log.First=cmd;
                        var binding=Binding22(cmd);
                        log.Order=binding==null?null:Member(binding,"Order");
                        row["commandId"]=Id19(cmd);
                        row["click"]=log.Snapshot(cmd);
                        row["issued"]=Container25(actor);
                        double begin=Now();
                        int seen=start;
                        var transitions=new JArray();
                        row["changes"]=transitions;
                        JObject previous=null;
                        Game.Instance.IsPaused=false;
                        yield return Until("unassisted attack continuation",()=>{
                            var container=Container25(actor);
                            if (!JToken.DeepEquals(container,previous))
                            {
                                var e=log.Snapshot(cmd);
                                e["commands"]=container;
                                transitions.Add(e);
                                previous=container;
                            }
                            if (seen!=observer.Shots.Count)
                            {
                                seen=observer.Shots.Count;
                                if (paid && row["changed"]==null && observer.Shots.Skip(start).Any(p=>p.Key.Initiator==actor))
                                {
                                    acid.IsOn=true;
                                    row["changed"]=Time.frameCount;
                                    row["acid"]=acid.IsOn && !explode.IsOn;
                                }
                                QueueNatural(19);
                            }
                            return Now()-begin>=10.5;
                        },60);
                        Game.Instance.IsPaused=true;
                        row["elapsed"]=Now()-begin;
                        row["final"]=log.Snapshot(cmd);
                        row["terminalContainer"]=Container25(actor);
                        row["forced"]=cmd?.ForceFullAttack;
                        row["isFullAttack"]=cmd?.IsFullAttack;
                        row["plannedAttacks"]=cmd?.AllAttacks.Count;
                        row["commandResult"]=cmd?.Result.ToString();
                        row["reloads"]=inlineSteps;
                        row["actorRolls"]=observer.Shots.Skip(start).Count(p=>p.Key.Initiator==actor);
                        if (firearm)
                        {
                            var receipts=new JArray();
                            foreach (var c in log.Attacks)
                                foreach (var receipt in DischargesSince(start,actor,gun,c).Where(b=>(bool)b["bound"]))
                                    receipts.Add(receipt);
                            row["allReceipts"]=receipts;
                            row["boundRolls"]=new JArray(receipts.Where(b=>(int)b["commandId"]==Id19(cmd)));
                            row["itemAfter"]=ItemProof(gun);
                        }
                        if (!forced) row["acceptedCheck"]=FollowOpener(row,firearm,paid);
                        row["firstCheck"]=FollowFirst(row,firearm,paid);
                        if (forced)
                        {
                            row["pacingCheck"]=PacingTrace(row,ignore);
                            Expect((bool)row["pacingCheck"],name+" timing control");
                        }
                        else
                        {
                            row["nextCheck"]=FollowNext(row);
                            Expect((bool)row["acceptedCheck"],name+" acceptance");
                            Expect((bool)row["nextCheck"],name+" unassisted next shot");
                        }
                        Expect((bool)row["firstCheck"],name+" first attack sequence");
                        // Only after the full fixed observation period has ended.
                        follow=null;
                        CancelNatural();
                        actor.IsBrainActive=false;
                        actor.Commands.InterruptAll(true);
                    }
                }
            }
            finally
            {
                follow=null;
                inlineSteps=null;
                CancelNatural();
                actor.IsBrainActive=false;
                foreach (var m in new[] { payment,ended,interrupt,action,advance })
                    harmony.Unpatch(m,HarmonyPatchType.All,harmony.Id);
            }
        }
    }
}
