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
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Buffs.Blueprints;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Evidence for one accepted order. The command's final target can differ from
        // its earlier shots. Each immutable binding is paired to the action and roll
        // captured while that victim was current, never to a display name.
        internal static bool ReplacementProof(JObject row, string key)
        {
            bool replace=key.StartsWith("replace"), ordinary=key=="replaceOrdinary";
            bool firstOnly=key.EndsWith("Basic"), last=key=="last", switchOff=key=="switch";
            var intended=(JArray)row["targets"];
            var rolls=row["receipts"] as JArray;
            var actions=row["actions"] as JArray;
            var loads=row["loads"] as JArray;
            if ((bool?)row["handled"]!=true || (bool?)row["selected"]!=true ||
                (bool?)row["fullAttack"]!=true || (bool?)row["forced"]!=false ||
                (bool?)row["ignoreCooldown"]!=false || (int?)row["earned"]!=3 ||
                (string)row["result"]!="Success" || rolls?.Count!=3 || actions?.Count!=3 ||
                loads?.Count!=3 || intended?.Count!=3 || intended.Distinct(JToken.EqualityComparer).Count()!=(replace?3:1) ||
                (replace && ((bool?)row["deadA"]!=true || ((bool?)row["deadB"]!=true && (bool?)row["downB"]!=true))) ||
                (int?)row["usesBefore"]!=(last?1:11) || (int?)row["level"]!=8 || (bool?)row["haste"]!=true || (int?)row["commandId"]==0 ||
                (bool?)row["opening"]?["accepted"]!=true || (bool?)row["opening"]["brain"]!=true ||
                (int?)row["opening"]["owner"]!=(int?)row["opening"]["command"] ||
                (int?)row["opening"]["order"]==0 || (int?)row["stockBefore"]["paperCartridges"]!=24 ||
                (int?)row["firstRolls"]!=3) return false;
            if(ordinary && ((bool?)row["opening"]["exact"]!=true ||
                (string)row["preload"]?["layerStatus"]!="Absent" ||
                (int?)row["preload"]?["loadedRounds"]!=1 || (bool?)row["opening"]["fullMode"]!=true))
                return false;
            int uses=last?1:11;
            var receipts=new HashSet<long>();
            for(int i=0;i<3;i++)
            {
                bool paid=i==0 ? !ordinary : !firstOnly && !last && !switchOff;
                var load=loads[i];
                if (paid) uses--;
                if ((bool?)load["succeeded"]!=true || (bool?)load["paid"]!=paid ||
                    (int?)load["item"]?["loadedRounds"]!=1 ||
                    (string)load["item"]?["loadedAmmunition"]!="kmg.ammunition.paper-cartridge" ||
                    (string)load["item"]?["layerStatus"]!=(paid?"Present":"Absent") ||
                    (paid && (((string)load["item"]["record"])?.Contains(i==0?";modifier=1;":";modifier=2;")!=true ||
                        !((long?)load["item"]["deadlineTicks"]>(long?)load["item"]["observedTicks"]))) ||
                    (int?)load["uses"]!=uses || (int?)load["nextBar"]!=uses || (int?)load["fullBar"]!=uses ||
                    (int?)load["stock"]?["paperCartridges"]!=23-i || (int?)load["item"]?["instanceHash"]!=(int?)row["itemBefore"]["instanceHash"] ||
                    (i>0 && ((int?)load["command"]!=(int?)row["commandId"] || (string)load["target"]!=(string)intended[i]))) return false;
                var a=actions[i];
                var b=rolls[i];
                var expectedTarget=(string)intended[i];
                string contact=(i==0?"Fire/":"Acid/")+expectedTarget+"/"+(string)row["actorId"]+(i==0?"/1":"/2");
                var expected = new JObject { ["commandId"]=row["commandId"], ["actorId"]=row["actorId"],
                    ["targetId"]=expectedTarget, ["itemBefore"]=row["itemBefore"] };
                if ((int?)a["order"]!=(int?)row["opening"]["order"] ||
                    (int?)a["owner"]!=(int?)row["commandId"] || (bool?)a["brain"]!=true ||
                    (string)a["result"]!=(i==2?"Success":"None") ||
                    string.IsNullOrEmpty(expectedTarget) || (string)a["target"]!=expectedTarget ||
                    (int?)a["uses"]!=uses || (int?)a["stock"]["paperCartridges"]!=23-i ||
                    (int?)a["frame"]<(int?)load["frame"] || a["rolls"]?.Count()!=1 ||
                    (int?)a["rolls"][0]["rollId"]!=(int?)b["rollId"] ||
                    (string)a["rolls"][0]["target"]!=expectedTarget ||
                    !BoundRoll(expected,b,i,paid?"live":"ordinary") || !receipts.Add((long)b["receiptId"]) ||
                    (bool?)b["observed"]?["hit"]!=true || (bool?)b["delivered"]!=paid ||
                    (paid ? !((int?)b["applied"]>0) || (string)b["contact"]!=contact :
                        (int?)b["applied"]!=0 || (string)b["contact"]!=null)) return false;
            }
            return !last || ((bool?)actions[2]["fullMode"]==false && (bool?)actions[2]["reloadMode"]==false);
        }

        private static bool SuccessorLoads(JObject row,string key,string target)
        {
            var shots=row["successorReceipts"] as JArray;
            var loads=row["events"].Where(e=>(string)e["event"]=="reload").ToArray();
            var actions=row["events"].Where(e=>(string)e["event"]=="action").ToArray();
            if(shots==null || shots.Count<2 || loads.Length<5 || actions.Length<5 ||
                loads.Take(5).Select(e=>(int?)e["transaction"]).Distinct().Count()!=5 ||
                (int?)loads[3]["frame"]<=(int?)actions[2]["frame"] || (bool?)loads[3]["allowanceSpent"]!=true) return false;
            int balance=(int)loads[2]["uses"];
            for(int i=0;i<2;i++)
            {
                var load=loads[3+i]; var shot=shots[i]; var a=actions[3+i];
                bool full=key=="replaceFull" || key=="durableFull" || key=="replaceOrdinary";
                bool basic=key.EndsWith("Basic");
                bool paid=full || basic && (bool?)load["before"]?["purchased"]==false;
                var expected=new JObject{["actorId"]=row["actorId"],["itemBefore"]=row["itemBefore"],
                    ["commandId"]=row["next"]?["command"],["targetId"]=target};
                if((int?)load["before"]?["uses"]!=balance || (int?)load["before"]?["stock"]?["paperCartridges"]!=21-i)
                    return false;
                if(paid) balance--;
                if((bool?)load["succeeded"]!=true || (bool?)load["paid"]!=paid ||
                    (int?)load["item"]?["instanceHash"]!=(int?)row["itemBefore"]["instanceHash"] ||
                    (string)load["item"]?["layerStatus"]!=(paid?"Present":"Absent") ||
                    (int?)load["item"]?["loadedRounds"]!=1 || (string)load["item"]?["loadedAmmunition"]!="kmg.ammunition.paper-cartridge" ||
                    (paid && ((string)load["item"]?["record"])?.Contains(";modifier=2;")!=true) ||
                    (paid && !((long?)load["item"]["deadlineTicks"]>(long?)load["item"]["observedTicks"])) ||
                    (int?)load["uses"]!=balance || (int?)a["uses"]!=balance ||
                    (int?)load["nextBar"]!=balance || (int?)load["fullBar"]!=balance ||
                    (int?)load["stock"]?["paperCartridges"]!=20-i ||
                    (int?)a["command"]==(int?)row["commandId"] || (int?)a["command"]!=(int?)expected["commandId"] ||
                    (int?)a["owner"]!=(int?)a["command"] || (int?)a["order"]!=(int?)row["opening"]["order"] ||
                    (int?)load["frame"]>(int?)a["frame"] || (int?)a["rolls"]?[0]?["rollId"]!=(int?)shot["rollId"] ||
                    !BoundRoll(expected,shot,i,paid?"live":"ordinary") ||
                    (bool?)shot["observed"]?["hit"]!=true || (bool?)shot["delivered"]!=paid ||
                    (paid ? !((int?)shot["applied"]>0) || (string)shot["contact"]!="Acid/"+target+"/"+(string)row["actorId"]+"/2"
                        : (int?)shot["applied"]!=0 || (string)shot["contact"]!=null)) return false;
            }
            return true;
        }

        // Keep the command receipt separate from the later load and discharge.
        private static JObject reloadOrigin;
        private static void ObserveOrigin(Kingmaker.UnitLogic.Abilities.AbilityExecutionContext __0,
            UnitDescriptor __1, ItemEntityWeapon __2)
        {
            if (follow==null || __1!=follow.Actor.Descriptor || __0==null) return;
            var cast=Product(Factory19).GetMethod("Cast",Any).Invoke(null,new object[]{__0.Ability});
            var cmd=cast==null?null:Member(cast,"Command") as UnitUseAbility;
            var binding=cmd==null?null:Binding22(cmd);
            var actor=follow.Actor;
            reloadOrigin=new JObject {
                ["frame"]=Time.frameCount, ["command"]=Id19(cmd), ["cast"]=Id19(cast), ["context"]=Id19(__0),
                ["actor"]=actor.UniqueId, ["item"]=Id19(__2), ["ability"]=Id19(__0.Ability),
                ["slot"]=Id19(actor.AutoUseAbility), ["selected"]=actor.AutoUseAbility!=null &&
                    ReferenceEquals(actor.AutoUseAbility.Blueprint,__0.Ability.Blueprint),
                ["action"]=__0.Ability.Blueprint.AssetGuid, ["playerFaction"]=actor.IsPlayerFaction,
                ["created"]=cmd?.CreatedByPlayer, ["ai"]=cmd?.AiAction?.GetType().Name,
                ["scope"]=cast!=null && (bool)Member(cast,"Automatic"), ["binding"]=Id19(binding),
                ["order"]=binding==null?0:Id19(Member(binding,"Order")), ["occasion"]=cast==null?"Background":Member(cast,"Classification").ToString(),
                ["before"]=Uses(actor), ["purchased"]=PreparationSpent(actor), ["spent"]=UsedAllowance(actor),
                ["exact"]=cmd!=null && cmd.Executor==actor && ReferenceEquals(cmd.Spell,__0.Ability) &&
                    ReferenceEquals(cmd.ExecutionProcess?.Context,__0) && ReferenceEquals(Member(cast,"Item"),__2)
            };
        }

        private static void ObservePrepare(UnitDescriptor __0, ItemEntityWeapon __1, int __3, object __4)
        {
            if(follow==null || __0!=follow.Actor.Descriptor) return;
            var actor=follow.Actor;
            var before=follow.Snapshot(__4==null?null:Member(__4,"Command") as UnitCommand);
            before["occasion"]=Enum.GetName(Product("KingmakerGunslinger.GunChemist.ReloadOccasion"),__3);
            before["item"]=ItemProof(__1);
            before["hand"]=ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon,__1)?"main":
                ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon,__1)?"off":"other";
            before["inCombat"]=actor.IsInCombat;
            before["purchased"]=PreparationSpent(actor);
            before["nextBar"]=actor.UISettings.GetSlot(0,actor)?.GetResource();
            before["fullBar"]=actor.UISettings.GetSlot(1,actor)?.GetResource();
            if (__4==null) before["origin"]=reloadOrigin;
            reloadOrigin=null;
            pendingLoad=before;
            loadWeapon=__1;
        }
        private static JObject pendingLoad;
        private static ItemEntityWeapon loadWeapon;

        private IEnumerable<object> BarPairs(UnitEntityData actor,ItemEntityWeapon gun,
            UnitEntityData target,ActivatableAbility next,ActivatableAbility full,MechanicActionBarSlot button,
            AmmunitionScope stock,JObject rows)
        {
            foreach(bool all in new[]{true,false})
            foreach(bool reverse in new[]{false,true})
            {
                var test=new JObject();
                rows[(all?"full":"basic")+(reverse?"Off":"Main")]=test;
                foreach(var w in EligiblePreparation(actor,test,"window")) yield return w;
                var other=new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.SecondaryHand.InsertItem(other);

                SetState(other,EmptyNormal());
                SetState(gun,EmptyNormal());
                actor.Descriptor.Resources.Restore((BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType,"Blueprints"),"Resource"));
                if(Uses(actor)>11) actor.Descriptor.Resources.Spend((BlueprintAbilityResource)
                    Member(ProductStatic(GunChemistRuntimeType,"Blueprints"),"Resource"),Uses(actor)-11);
                next.IsOn=full.IsOn=false;
                if(all) full.IsOn=true; else next.IsOn=true;
                stock.Exactly(0,0,12);
                var log=new FollowTrace{Actor=actor,Target=target,Weapon=gun,Firearm=true,Stock=stock,Watch=observer,Counters=true};
                test["events"]=log.Events;
                test["main"]=Id19(gun);test["off"]=Id19(other);
                follow=log;
                foreach(bool off in new[]{reverse,!reverse})
                {
                    // A pure chemist needs a free hand. Put away the other
                    // weapon, as in LoadHand, without removing any paid layer.
                    var select=SelectionToggle(actor);
                    if(select!=null)select.IsOn=off;
                    var away=off?actor.Body.PrimaryHand:actor.Body.SecondaryHand;
                    var held=away.MaybeWeapon;
                    away.RemoveItem(false);
                    foreach(var w in Frames(5))yield return w;
                    int n=log.Events.Count(e=>(string)e["event"]=="reload");
                    var click=new JObject {["possible"]=button.IsPossibleActive,["slot"]=button.GetType().Name,
                        ["main"]=Id19(actor.Body.PrimaryHand.MaybeWeapon),["off"]=Id19(actor.Body.SecondaryHand.MaybeWeapon),
                        ["frame"]=Time.frameCount,["time"]=Now(),["pause"]=Game.Instance.IsPaused};
                    test[off?"secondaryClick":"primaryClick"]=click;
                    button.OnClick();
                    click["commands"]=new JArray(actor.Commands.Raw.Concat(actor.Commands.Queue)
                        .Where(c=>c!=null).Select(c=>log.Snapshot(c)));
                    Game.Instance.IsPaused=false;
                    double until=Time.realtimeSinceStartup+9;
                    while(Time.realtimeSinceStartup<until && n==log.Events.Count(e=>(string)e["event"]=="reload"))
                    {
                        yield return null;
                    }
                    Game.Instance.IsPaused=true;
                    foreach(var w in Frames(6))yield return w;
                    click["end"]=Now();
                    click["completed"]=n+1==log.Events.Count(e=>(string)e["event"]=="reload");
                    away.InsertItem(held);
                    if(!(bool)click["completed"])
                        throw new InvalidOperationException("manual slot did not load the requested weapon before timeout");
                }
                follow=null;
                var loads=log.Events.Where(e=>(string)e["event"]=="reload").ToArray();
                test["firstAfter"]=ItemProof(reverse?other:gun);
                test["secondAfter"]=ItemProof(reverse?gun:other);
                test["balance"]=Uses(actor);
                test["passed"]=loads.Length==2 && (int)loads[0]["uses"]==10 && Uses(actor)==(all?9:10) &&
                    loads.All(l=>(string)l["before"]?["origin"]?["occasion"]=="Manual" &&
                        (bool?)l["before"]["origin"]["exact"]==true && (bool?)l["succeeded"]==true) &&
                    (string)loads[0]["before"]["hand"]==(reverse?"off":"main") &&
                    (string)loads[1]["before"]["hand"]==(reverse?"main":"off") &&
                    (bool)loads[1]["before"]["purchased"] && (int)stock.Counts()["paperCartridges"]==10 &&
                    (string)test["firstAfter"]["layerStatus"]=="Present" &&
                    (long?)test["firstAfter"]["deadlineTicks"]==(long?)loads[0]["item"]["deadlineTicks"] &&
                    (string)test["secondAfter"]["layerStatus"]==(all?"Present":"Absent");
                Expect((bool)test["passed"],"manual slot pair "+all+"/"+reverse);
                actor.Body.SecondaryHand.RemoveItem(false);
            }
        }

        private IEnumerator<object> ReplacementSeries(bool pilot, bool edges=false, bool preloadOnly=false, bool manualOnly=false)
        {
            Game.Instance.IsPaused=true;
            var rows=new JObject();
            Record["replacement"]=rows;
            var actor=BoundaryChemist(out var gun,out var pool,out var next,true);
            actor.AutoUseAbility=null;
            var full=FullAttackArm(actor);
            var set=ProductStatic(GunChemistRuntimeType,"Blueprints");
            actor.Descriptor.AddFact((BlueprintFeature)Member(set,"ExplodingBullet"));
            var features=(System.Collections.IDictionary)Member(set,"ConversionFeatures");
            actor.Descriptor.AddFact((BlueprintFeature)features["acid-bomb"]);
            var toggles=(System.Collections.IDictionary)Member(set,"ConversionToggles");
            var direction=actor.OrientationDirection;
            var centre=actor.Position;
            // During manual preparation there must be no pending enemy,
            // initiative roll or combat-entry pause. The trace uses the actor
            // as a health witness only. No enemy is passed to the command.
            var survivor=pilot?actor:Dummy(actor,centre+direction*6.7f);
            rows["isolated"]=IsolateAttackWitnesses(actor,survivor);
            var photos=new JArray();
            rows["photos"]=photos;
            SelectAsPlayer(actor);
            foreach(var w in Frames(30)) yield return w;
            var explode=Owned(actor,(BlueprintActivatableAbility)Member(set,"ExplodingBulletToggle"));
            var acid=Owned(actor,(BlueprintActivatableAbility)toggles[2]);
            var group=ActionBarManager.Instance.Group.GroupElements.First(v=>v.SlotType==ActionBarSlotType.ActivatableAbility);
            if(!group.ToggleState) group.OnClick();
            foreach(var w in Frames(20)) yield return w;
            var reload=ProductStatic(Bootstrap,"ReloadTestMusketAbility");
            var slot=group.GetComponentsInChildren<ActionBarGroupSlot>(false).Single(s=>ReferenceEquals(SlotFact(s),reload));
            RevealIconRow(slot.transform);
            var button=slot.MechanicSlot;
            var prepare=Product(GunChemistRuntimeType).GetMethod("PrepareReload",Any);
            var origin=Product(Factory19).GetMethod("Purpose",Any);
            actor.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility {Unit=actor,ActivatableAbility=next},0);
            actor.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility {Unit=actor,ActivatableAbility=full},1);
            actor.Descriptor.AddBuff(ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeHasteBuff),actor,TimeSpan.FromMinutes(10));
            var harmony=HarmonyInstance.Create("KmgLoaderCompatHarness.Replacement");
            var action=typeof(UnitAttack).GetMethod("OnAction",Any);
            var ended=typeof(UnitCommand).GetMethod("OnEnded",Any);
            var payment=Product(GunChemistRuntimeType).GetMethod("AfterReload",Any);
            HarmonyMethod Hook(string name,int priority) => new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod(name,Any)) { prioritiy=priority };
            try
            {
                harmony.Patch(action,Hook("BeforeFollowAction",Priority.First+10),Hook("FollowAction",Priority.Last-10));
                harmony.Patch(ended,null,Hook("EndFollow",Priority.Last-10));
                harmony.Patch(origin,null,Hook("ObserveOrigin",Priority.Last));
                harmony.Patch(prepare,Hook("ObservePrepare",Priority.First));
                harmony.Patch(payment,null,Hook("FollowPayment",Priority.Last-10));
                using(var stock=new AmmunitionScope())
                {
                    actor.UISettings.SetSlot(button,2);
                    if(group.ToggleState) group.OnClick();
                    if(pilot)
                    {
                        rows["beforePairsInCombat"]=actor.IsInCombat;
                        Expect(!actor.IsInCombat,"manual preparation unexpectedly in combat");
                        rows["input"]="MechanicActionBarSlotAbility.OnClick";
                        foreach(var w in BarPairs(actor,gun,survivor,next,full,actor.UISettings.GetSlot(2,actor),stock,rows))yield return w;
                        full.IsOn=next.IsOn=false;
                        if(manualOnly)yield break;
                        survivor=Dummy(actor,centre+direction*6.7f);
                        foreach(var w in Frames(16))yield return w;
                    }
                    if(!group.ToggleState) group.OnClick();
                    foreach(var w in Frames(10))yield return w;
                    slot=group.GetComponentsInChildren<ActionBarGroupSlot>(false).Single(s=>ReferenceEquals(SlotFact(s),reload));
                    RevealIconRow(slot.transform);
                    typeof(ActionBarSlot).GetMethod("OnRightClick",Any).Invoke(slot,null);
                    rows["auto"]="ActionBarSlot.OnRightClick once";
                    var selected=actor.AutoUseAbility;
                    if(group.ToggleState)group.OnClick();
                    foreach(string key in preloadOnly ? new[]{"replaceOrdinary","miss"} : pilot ? new[]{"replaceOrdinary"} : edges ? new[]{"replaceOrdinary","switch","last"} :
                        new[]{"durableBasic","durableFull","replaceFull","replaceBasic","replaceOrdinary","switch","last"})
                    {
                        bool replace=key.StartsWith("replace");
                        bool miss=key=="miss";
                        // An ordinary pistol can leave a 1 hp enemy merely unconscious.
                        // Require actual death for this kill comparison. This changes
                        // weapon damage only, never the number or price of attacks.
                        actor.Stats.AdditionalDamage.BaseValue=key=="replaceOrdinary"?40:0;
                        actor.Stats.AdditionalAttackBonus.BaseValue=miss?-100:100;
                        var row=new JObject();
                        rows[key]=row;
                        var side=Vector3.Cross(Vector3.up,direction);
                        var a=replace?Killable(actor,centre+direction*3.2f+side*2.4f):survivor;
                        var b=replace?Killable(actor,centre+direction*4.6f-side*2.5f):survivor;
                        Fight(actor,survivor);
                        Game.Instance.IsPaused=false;
                        yield return GameSeconds(6.6);
                        Game.Instance.IsPaused=true;
                        if(replace)
                        {
                            Fight(actor,a); Fight(actor,b);
                            row["a"]=ArmKillable(a); row["b"]=ArmKillable(b);
                            row["names"]=new JArray(a.CharacterName,b.CharacterName,survivor.CharacterName);
                            row["distance"]=new JArray((a.Position-b.Position).magnitude,(b.Position-survivor.Position).magnitude);
                        }
                        row["targets"]=new JArray(a.UniqueId,b.UniqueId,survivor.UniqueId);
                        stock.Exactly(20,20,24);
                        SetState(gun,EmptyNormal());
                        actor.Descriptor.Resources.Restore(pool);
                        int balance=key=="last"?1:11;
                        if(Uses(actor)>balance) actor.Descriptor.Resources.Spend(pool,Uses(actor)-balance);
                        full.IsOn=next.IsOn=acid.IsOn=false;
                        explode.IsOn=true;
                        if(key.EndsWith("Basic") || miss) next.IsOn=true;
                        else if(key!="replaceOrdinary") full.IsOn=true;
                        SelectAsPlayer(actor);
                        foreach(var w in Frames(16)) yield return w;
                        row["actorId"]=actor.UniqueId;
                        row["itemBefore"]=ItemProof(gun);
                        row["usesBefore"]=Uses(actor);
                        row["stockBefore"]=stock.Counts();
                        row["earned"]=Order17(actor).Count;
                        row["selected"]=selected!=null && ReferenceEquals(selected,actor.AutoUseAbility);
                        row["haste"]=actor.Descriptor.Buffs.RawFacts.Any(x=>x.Blueprint.AssetGuid==NativeHasteBuff);
                        row["level"]=actor.Descriptor.Progression.GetClassLevel(ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid));
                        var log=new FollowTrace {Actor=actor,Target=a,Weapon=gun,Firearm=true,Stock=stock,Watch=observer,Counters=true};
                        row["events"]=log.Events;
                        if(key=="durableFull")
                            foreach(var w in CaptureGc(photos,key+"-11")) yield return w;
                        int start=observer.Shots.Count;
                        inlineSteps=new JArray();
                        follow=log;
                        if(key=="replaceOrdinary")
                        {
                            row["prepared"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                            row["preload"]=ItemProof(gun);
                            full.IsOn=true;
                        }
                        QueueNatural(miss?12:19);
                        actor.IsBrainActive=true;
                        row["handled"]=new ClickUnitHandler().OnClick(a.View.gameObject,a.Position,0);
                        var initial=actor.Commands.Raw.Concat(actor.Commands.Queue).FirstOrDefault(c=>c!=null && !c.IsFinished && Binding22(c)!=null);
                        row["opening"]=log.Snapshot(initial);
                        int seen=0,commits=0;
                        double begin=Now(),limit=Time.realtimeSinceStartup+75;
                        Game.Instance.IsPaused=false;
                        while(Now()-begin<(key=="replaceOrdinary"?17:11) && Time.realtimeSinceStartup<limit)
                        {
                            yield return null;
                            int count=observer.Shots.Skip(start).Count(e=>e.Key.Initiator==actor);
                            if(count!=seen)
                            {
                                if(seen==0)
                                {
                                    actor.Stats.AdditionalAttackBonus.BaseValue=100;
                                    acid.IsOn=true;
                                    if(key=="switch")full.IsOn=false;
                                }
                                seen=count;
                                QueueNatural(19);
                            }
                            int current=log.Events.Count(e=>(string)e["event"]=="reload");
                            if(current>commits && current<=3 && key=="durableFull")
                            {
                                Game.Instance.IsPaused=true;
                                foreach(var w in Frames(8)) yield return w;
                                foreach(var w in CaptureGc(photos,key+"-"+(11-current))) yield return w;
                                Game.Instance.IsPaused=false;
                            }
                            // The third attack must finish on a living target.
                            // Make only the first shot of the next command lethal.
                            if(pilot && seen==3 && current==4 && row["lastTarget"]==null)
                                row["lastTarget"]=ArmKillable(survivor);
                            commits=current;
                            if(pilot && seen==4 && !actor.IsInCombat && survivor.Descriptor.State.IsDead &&
                                !UsedAllowance(actor) && !PreparationSpent(actor)) break;
                        }
                        Game.Instance.IsPaused=true;
                        if(pilot)
                        {
                            row["outOfCombat"]=!actor.IsInCombat;
                            row["finalKill"]=survivor.Descriptor.State.IsDead;
                            row["afterCombat"]=ItemProof(gun);
                            if(!actor.IsInCombat && (int)row["afterCombat"]["loadedRounds"]==0)
                            {
                                row["lastInput"]="MechanicActionBarSlotAbility.OnClick";
                                actor.UISettings.GetSlot(2,actor).OnClick();
                                Game.Instance.IsPaused=false;
                                double till=Time.realtimeSinceStartup+5;
                                while(Time.realtimeSinceStartup<till && log.Events.Count(e=>(string)e["event"]=="reload")<5)
                                    yield return null;
                                Game.Instance.IsPaused=true;
                            }
                            row["finalRound"]=ItemProof(gun);
                            row["finalUses"]=Uses(actor);
                            row["finalStock"]=stock.Counts();
                            Expect(!actor.IsInCombat && survivor.Descriptor.State.IsDead && Uses(actor)==7 &&
                                (string)row["finalRound"]["layerStatus"]=="Present","four eligible loads and a paid bullet after combat");
                        }
                        var cmd=log.Attacks.FirstOrDefault();
                        row["commandId"]=Id19(cmd);
                        row["fullAttack"]=cmd?.IsFullAttack;
                        row["forced"]=cmd?.ForceFullAttack;
                        row["ignoreCooldown"]=cmd?.IsIgnoreCooldown;
                        row["result"]=cmd?.Result.ToString();
                        row["deadA"]=a.Descriptor.State.IsDead;
                        row["deadB"]=b.Descriptor.State.IsDead;
                        row["downB"]=b.Descriptor.State.IsUnconscious;
                        row["firstRolls"]=log.Events.Where(e=>(string)e["event"]=="action" &&
                            (int?)e["command"]==Id19(cmd)).Sum(e=>e["rolls"].Count());
                        if(log.Attacks.Count>1)
                            row["successorReceipts"]=new JArray(DischargesSince(start,actor,gun,log.Attacks[1],true).Where(e=>(bool)e["bound"]));
                        row["next"]=log.Attacks.Count>1?log.Snapshot(log.Attacks[1]):null;
                        row["actions"]=new JArray(log.Events.Where(e=>(string)e["event"]=="action" && (int?)e["command"]==Id19(cmd)));
                        row["loads"]=new JArray(log.Events.Where(e=>(string)e["event"]=="reload").Take(3));
                        row["receipts"]=new JArray(DischargesSince(start,actor,gun,cmd,true).Where(e=>(bool)e["bound"]));
                        row["observedSeconds"]=Now()-begin;
                        if(miss)
                        {
                            var shots=(JArray)row["receipts"];
                            row["passed"]=(bool)row["handled"] && (bool?)row["fullAttack"]==true &&
                                shots.Count==3 && (int)row["firstRolls"]==3 &&
                                (bool?)shots[0]["observed"]["hit"]==false && (int?)shots[0]["observed"]["natural"]==12 &&
                                (string)shots[0]["receipt"]=="live/1/0" && (bool?)row["loads"][0]["paid"]==true &&
                                shots.All(e=>(string)e["targetId"]==survivor.UniqueId && (bool?)e["delivered"]==false &&
                                    (int?)e["applied"]==0 && (string)e["contact"]==null) &&
                                shots.Skip(1).All(e=>(string)e["receipt"]=="ordinary/1/0") &&
                                (int?)row["actions"][2]["uses"]==10 && (int?)row["actions"][2]["stock"]["paperCartridges"]==21;
                        }
                        else row["passed"]=ReplacementProof(row,key);
                        Expect((bool)row["passed"],key+" receipts, loads, counters or damage");
                        if(pilot)
                        {
                            var five=log.Events.Where(e=>(string)e["event"]=="reload").ToArray();
                            var later=row["successorReceipts"] as JArray;
                            var expected=new JObject{["commandId"]=row["next"]?["command"],
                                ["itemBefore"]=row["itemBefore"],["actorId"]=row["actorId"],["targetId"]=survivor.UniqueId};
                            bool paid=five.Length==5 && five.Select(l=>(int?)l["transaction"]).Distinct().Count()==5;
                            for(int i=1;paid && i<5;i++)
                            {
                                var l=five[i];
                                paid=(int?)l["uses"]==11-i && (int?)l["before"]?["uses"]==12-i &&
                                    (int?)l["stock"]["paperCartridges"]==23-i && (bool?)l["paid"]==true &&
                                    (int?)l["nextBar"]==11-i && (int?)l["fullBar"]==11-i &&
                                    (int?)l["item"]["instanceHash"]==Id19(gun) && (int?)l["item"]["loadedRounds"]==1 &&
                                    (string)l["item"]["layerStatus"]=="Present" &&
                                    ((string)l["item"]["record"])?.Contains(";modifier=2;")==true &&
                                    (long?)l["item"]["deadlineTicks"]>(long?)l["item"]["observedTicks"];
                            }
                            var shotsAfter=log.Events.Where(e=>(string)e["event"]=="action" &&
                                (int?)e["command"]!=(int?)row["commandId"]).ToArray();
                            var pre=shotsAfter.FirstOrDefault()?["beforeShot"];
                            row["ownerShape"]=paid && later?.Count==1 && shotsAfter.Length==1 &&
                                (bool?)pre?["allowanceSpent"]==false && (int?)pre["uses"]==8 &&
                                (int?)pre["order"]==(int?)row["opening"]["order"] && (int?)pre["owner"]==(int?)pre["command"] &&
                                (int?)pre["command"]==(int?)expected["commandId"] &&
                                (int?)pre["item"]?["instanceHash"]==Id19(gun) &&
                                (string)pre["item"]["record"]==(string)five[3]["item"]["record"] &&
                                (long?)pre["item"]["deadlineTicks"]==(long?)five[3]["item"]["deadlineTicks"] &&
                                (int?)pre["frame"]>(int?)five[3]["frame"] &&
                                (bool?)five[3]["before"]?["origin"]?["selected"]==true &&
                                (bool?)five[3]["before"]["origin"]["exact"]==true &&
                                (bool?)five[3]["before"]["purchased"]==true && (bool?)five[3]["before"]["allowanceSpent"]==true &&
                                (bool?)five[4]["before"]?["inCombat"]==false &&
                                (bool?)five[4]["before"]["origin"]?["exact"]==true &&
                                BoundRoll(expected,later[0],0,"live") && (bool?)later[0]["delivered"]==true &&
                                (int?)later[0]["applied"]>0 && (string)later[0]["contact"]=="Acid/"+survivor.UniqueId+"/"+actor.UniqueId+"/2" &&
                                (string)row["finalRound"]["record"]==(string)five[4]["item"]["record"];
                            Expect((bool)row["ownerShape"],"one inter-order discharge followed by one post-combat attachment");
                        }
                        if(pilot && (bool?)row["ownerShape"]==true)
                        {
                            follow=null;
                            var again=new JObject();
                            rows["secondEncounter"]=again;
                            actor.IsBrainActive=false;
                            full.IsOn=false; next.IsOn=true;
                            acid.IsOn=false; explode.IsOn=true;
                            foreach(var w in EligiblePreparation(actor,again,"fresh",true)) yield return w;
                            var witness=Dummy(actor,centre+direction*6.3f);
                            foreach(var w in Frames(16))yield return w;
                            Fight(actor,witness);
                            again["preload"]=ItemProof(gun);
                            again["sameSelection"]=ReferenceEquals(actor.AutoUseAbility,selected);
                            var two=new FollowTrace{Actor=actor,Target=witness,Weapon=gun,Firearm=true,
                                Stock=stock,Watch=observer,Counters=true};
                            again["events"]=two.Events;
                            follow=two;
                            int prior=observer.Shots.Count;
                            actor.IsBrainActive=true;
                            QueueNatural(19);
                            again["handled"]=new ClickUnitHandler().OnClick(witness.View.gameObject,witness.Position,0);
                            Game.Instance.IsPaused=false;
                            double wall=Time.realtimeSinceStartup+15;
                            int seenAgain=0;
                            while(Time.realtimeSinceStartup<wall && seenAgain<3)
                            {
                                yield return null;
                                if(Game.Instance.IsPaused && actor.IsInCombat) Game.Instance.IsPaused=false;
                                int hits=observer.Shots.Skip(prior).Count(e=>e.Key.Initiator==actor);
                                if(hits!=seenAgain){ seenAgain=hits; QueueNatural(19); }
                            }
                            foreach(var w in Frames(8))yield return w;
                            Game.Instance.IsPaused=true;
                            var first=two.Attacks.FirstOrDefault();
                            var shots=new JArray(DischargesSince(prior,actor,gun,first,true).Where(e=>(bool)e["bound"]));
                            again["receipts"]=shots;
                            var reloads=two.Events.Where(e=>(string)e["event"]=="reload").ToArray();
                            var bound=new JObject{["commandId"]=Id19(first),["actorId"]=actor.UniqueId,
                                ["targetId"]=witness.UniqueId,["itemBefore"]=again["preload"]};
                            again["passed"]=(bool)again["sameSelection"] && (bool)again["handled"] &&
                                (string)again["preload"]["record"]==(string)row["finalRound"]["record"] &&
                                (long?)again["preload"]["deadlineTicks"]==(long?)row["finalRound"]["deadlineTicks"] &&
                                shots.Count==3 && reloads.Length==2 && (bool?)reloads[0]["paid"]==true &&
                                (bool?)reloads[1]["paid"]==false && (int?)reloads[0]["uses"]==6 &&
                                (int?)reloads[1]["uses"]==6 && (int?)reloads[1]["stock"]["paperCartridges"]==17 &&
                                BoundRoll(bound,shots[0],0,"live") && BoundRoll(bound,shots[1],1,"live") &&
                                BoundRoll(bound,shots[2],2,"ordinary") && (int?)shots[0]["applied"]>0 &&
                                (int?)shots[1]["applied"]>0 && (int?)shots[2]["applied"]==0 &&
                                (string)shots[0]["contact"]=="Acid/"+witness.UniqueId+"/"+actor.UniqueId+"/2" &&
                                (string)shots[1]["contact"]=="Fire/"+witness.UniqueId+"/"+actor.UniqueId+"/1";
                            Expect((bool)again["passed"],"paid carryover and first Basic reload in the second encounter");

                            // Matched Full control, exactly three rounds available.
                            // Observe past the next automatic opportunity while
                            // the enemy survives. No fourth transaction can pay.
                            follow=null;
                            actor.IsBrainActive=false;
                            actor.Commands.InterruptAll(true);
                            CancelNatural();
                            Game.Instance.IsPaused=false;
                            yield return GameSeconds(6.6);
                            Game.Instance.IsPaused=true;
                            var control=new JObject();
                            rows["threeOnly"]=control;
                            stock.Exactly(0,0,3);
                            SetState(gun,EmptyNormal());
                            actor.Descriptor.Resources.Restore(pool);
                            if(Uses(actor)>11)actor.Descriptor.Resources.Spend(pool,Uses(actor)-11);
                            next.IsOn=false;
                            full.IsOn=true;
                            control["start"]=Uses(actor);
                            control["selected"]=ReferenceEquals(actor.AutoUseAbility,selected);
                            var dry=new FollowTrace{Actor=actor,Target=witness,Weapon=gun,Firearm=true,
                                Stock=stock,Watch=observer,Counters=true};
                            follow=dry;
                            control["events"]=dry.Events;
                            int beginDry=observer.Shots.Count;
                            actor.IsBrainActive=true;
                            QueueNatural(19);
                            control["handled"]=new ClickUnitHandler().OnClick(witness.View.gameObject,witness.Position,0);
                            int made=0;
                            Game.Instance.IsPaused=false;
                            double finish=Now()+10, cap=Time.realtimeSinceStartup+24;
                            while(Now()<finish && Time.realtimeSinceStartup<cap)
                            {
                                yield return null;
                                int count=observer.Shots.Skip(beginDry).Count(p=>p.Key.Initiator==actor);
                                if(count!=made){made=count;if(made<3)QueueNatural(19);}
                            }
                            Game.Instance.IsPaused=true;
                            var order=dry.Attacks.FirstOrDefault();
                            var receipts=DischargesSince(beginDry,actor,gun,order,true);
                            var paidLoads=dry.Events.Where(e=>(string)e["event"]=="reload").ToArray();
                            control["receipts"]=receipts;
                            control["end"]=dry.Snapshot(order);
                            bool valid=(int)control["start"]==11 && (bool)control["selected"] && (bool)control["handled"] &&
                                order!=null && order.IsFullAttack && order.IsFinished && made==3 && Now()>=finish &&
                                paidLoads.Length==3 && receipts.Count==3 && Uses(actor)==8 &&
                                (int)stock.Counts()["paperCartridges"]==0 && !witness.Descriptor.State.IsDead;
                            var identity=new JObject{["command"]=Id19(order),["actorId"]=actor.UniqueId,
                                ["targetId"]=witness.UniqueId,["itemBefore"]=row["itemBefore"]};
                            for(int n=0;valid && n<3;n++)
                                valid=BoundRoll(identity,receipts[n],n,"live") && (int?)receipts[n]["applied"]>0 &&
                                    (bool?)paidLoads[n]["paid"]==true && (int?)paidLoads[n]["uses"]==10-n &&
                                    (int?)paidLoads[n]["nextBar"]==10-n && (int?)paidLoads[n]["fullBar"]==10-n &&
                                    LivePreparation(paidLoads[n]["item"]);
                            control["passed"]=valid;
                            Expect(valid,"three earned paid shots and no fourth debit without a reload");
                        }
                        if(!pilot && !miss)
                        {
                            var successor=row["successorReceipts"] as JArray;
                            Expect(SuccessorLoads(row,key,survivor.UniqueId), key+" independent successor");
                            if(key=="replaceFull" && successor!=null && successor.Count>=2)
                            {
                                foreach(string fault in new[]{"missing","unpaid","layer","duplicate","double"})
                                {
                                    var changed=(JObject)row.DeepClone();
                                    var loads=changed["events"].Where(e=>(string)e["event"]=="reload").ToArray();
                                    if(loads.Length<5)break;
                                    if(fault=="missing") ((JArray)changed["successorReceipts"]).RemoveAt(1);
                                    if(fault=="unpaid") loads[3]["paid"]=false;
                                    if(fault=="layer") loads[3]["item"]["layerStatus"]="Absent";
                                    if(fault=="duplicate") loads[3]["transaction"]=loads[2]["transaction"];
                                    if(fault=="double") loads[3]["uses"]=(int)loads[3]["uses"]-1;
                                    Expect(!SuccessorLoads(changed,key,survivor.UniqueId),"accepted altered "+fault);
                                }
                            }
                        }
                        if(key=="replaceFull" && (bool)row["passed"])
                        {
                            var unpaid=(JObject)row.DeepClone();
                            unpaid["loads"][2]["paid"]=false;
                            unpaid["loads"][2]["uses"]=unpaid["loads"][2]["fullBar"]=unpaid["loads"][2]["nextBar"]=9;
                            unpaid["loads"][2]["item"]["layerStatus"]="Absent";
                            unpaid["loads"][2]["item"]["record"]=null;
                            unpaid["loads"][2]["item"]["deadlineTicks"]=null;
                            unpaid["actions"][2]["uses"]=9;
                            unpaid["receipts"][2]["receipt"]="ordinary/1/0";
                            unpaid["receipts"][2]["delivered"]=false;
                            unpaid["receipts"][2]["contact"]=null;
                            unpaid["receipts"][2]["applied"]=0;
                            var missing=(JObject)row.DeepClone();
                            missing["receipts"][2]["delivered"]=false;
                            var stale=(JObject)row.DeepClone();
                            stale["receipts"][1]["targetId"]=a.UniqueId;
                            row["rejectOrdinary"]=!ReplacementProof(unpaid,key);
                            row["rejectMissing"]=!ReplacementProof(missing,key);
                            row["rejectStale"]=!ReplacementProof(stale,key);
                            Expect((bool)row["rejectOrdinary"] && (bool)row["rejectMissing"] && (bool)row["rejectStale"],
                                "false positive replacement comparison");
                        }
                        follow=null;
                        actor.IsBrainActive=false;
                        CancelNatural();
                        actor.Commands.InterruptAll(true);
                    }
                    if(edges)
                    {
                        // Each setup has a fresh interval. Do not grant cooldowns,
                        // normalise command outcomes or force extra attacks.
                        Game.Instance.IsPaused=false;
                        yield return GameSeconds(6.6);
                        Game.Instance.IsPaused=true;
                        stock.Exactly(12,12,12);
                        actor.Descriptor.Resources.Restore(pool);
                        var dual=new JObject();
                        rows["hands"]=dual;
                        var second=new ItemEntityWeapon(Firearm("Pistol"));
                        actor.Body.SecondaryHand.InsertItem(second);
                        SetState(gun,EmptyNormal());
                        SetState(second,EmptyNormal());
                        var selector=SelectionToggle(actor);
                        full.IsOn=false;
                        int initialUses=Uses(actor);
                        dual["uses"]=initialUses;
                        dual["main"]=LoadHand(actor,next,selector,false,true);
                        var paidItem=ItemProof(gun);
                        dual["original"]=paidItem;
                        dual["afterMain"]=Uses(actor);
                        dual["off"]=LoadHand(actor,full,selector,true,true);
                        var kept=ItemProof(gun);
                        var other=ItemProof(second);
                        dual["kept"]=kept;
                        dual["other"]=other;
                        dual["afterOff"]=Uses(actor);
                        dual["stock"]=stock.Counts();
                        Expect((bool?)dual["main"]["attachmentCommitted"]==true &&
                            (bool?)dual["off"]["attachmentCommitted"]==true &&
                            (int)dual["afterMain"]==initialUses-1 && Uses(actor)==initialUses-2 &&
                            (string)paidItem["layerStatus"]=="Present" && (string)kept["record"]==(string)paidItem["record"] &&
                            (long?)kept["deadlineTicks"]==(long?)paidItem["deadlineTicks"] &&
                            ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon,gun) && ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon,second) &&
                            (int)kept["loadedRounds"]==1 && (int)other["loadedRounds"]==1 &&
                            LivePreparation(other) && (int)stock.Counts()["paperCartridges"]==10,
                            "switch hands and modes before first discharge");
                        selector.IsOn=false;
                        var clean=new ItemEntityWeapon(Firearm("Pistol"));
                        actor.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(clean);
                        SwitchSet(actor,1);
                        SetState(clean,EmptyNormal());
                        Game.Instance.IsPaused=false;
                        yield return GameSeconds(6.6);
                        Game.Instance.IsPaused=true;
                        stock.Exactly(10,10,10);
                        full.IsOn=true;
                        var cancel=new JObject();
                        rows["cancel"]=cancel;
                        cancel["uses"]=Uses(actor);
                        cancel["handled"]=new ClickUnitHandler().OnClick(survivor.View.gameObject,survivor.Position,0);
                        var cast=actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitUseAbility>()
                            .FirstOrDefault(c=>!c.IsFinished && Binding22(c)!=null);
                        var trace=new FollowTrace {Actor=actor,Target=survivor,Weapon=clean,Firearm=true,Stock=stock,Watch=observer};
                        cancel["before"]=trace.Snapshot(cast);
                        actor.Commands.InterruptAll(true);
                        Game.Instance.IsPaused=false;
                        yield return GameSeconds(1.0);
                        Game.Instance.IsPaused=true;
                        cancel["after"]=trace.Snapshot(cast);
                        cancel["item"]=ItemProof(clean);
                        Expect((bool)cancel["handled"] && cast!=null && (bool?)cancel["before"]["accepted"]==true &&
                            cast.IsFinished && !cast.IsActed && Uses(actor)==(int)cancel["uses"] &&
                            (int)stock.Counts()["paperCartridges"]==10 && (int)cancel["item"]["loadedRounds"]==0,
                            "cancelled accepted opener");
                        Game.Instance.IsPaused=false;
                        yield return GameSeconds(6.6);
                        Game.Instance.IsPaused=true;
                        var lost=new JObject();
                        rows["loss"]=lost;
                        lost["witness"]=ArmKillable(survivor);
                        lost["initial"]=trace.Snapshot(null);
                        lost["events"]=trace.Events;
                        int start=observer.Shots.Count;
                        follow=trace;
                        inlineSteps=new JArray();
                        QueueNatural(19);
                        actor.IsBrainActive=true;
                        lost["handled"]=new ClickUnitHandler().OnClick(survivor.View.gameObject,survivor.Position,0);
                        Game.Instance.IsPaused=false;
                        yield return GameSeconds(5.0);
                        Game.Instance.IsPaused=true;
                        var lastAttack=trace.Attacks.FirstOrDefault();
                        lost["gone"]=survivor.Descriptor.State.IsDead || survivor.Descriptor.State.IsUnconscious;
                        lost["end"]=trace.Snapshot(lastAttack);
                        var rolls=DischargesSince(start,actor,clean,lastAttack,true);
                        lost["rolls"]=rolls;
                        Expect((bool)lost["handled"] && (bool)lost["gone"] && lastAttack!=null &&
                            lastAttack.IsFullAttack && lastAttack.IsFinished && rolls.Count==1 &&
                            (bool?)rolls[0]["bound"]==true && (bool?)rolls[0]["delivered"]==true &&
                            (int)lost["initial"]["uses"]-Uses(actor)==1 &&
                            !trace.Events.Any(e=>(string)e["event"]=="reload" && (int?)e["command"]==Id19(lastAttack)),
                            "no successor must not spend inline");
                    }
                }
            }
            finally
            {
                follow=null;
                inlineSteps=null;
                CancelNatural();
                actor.IsBrainActive=false;
                pendingLoad=reloadOrigin=null;
                loadWeapon=null;
                foreach(var m in new[]{payment,ended,action,prepare,origin})harmony.Unpatch(m,HarmonyPatchType.All,harmony.Id);
            }
        }
    }
}
