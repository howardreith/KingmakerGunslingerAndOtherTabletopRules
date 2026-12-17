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

        private IEnumerator<object> ReplacementSeries(bool pilot, bool edges=false, bool preloadOnly=false)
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
            var survivor=Dummy(actor,centre+direction*6.7f);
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
            typeof(ActionBarSlot).GetMethod("OnRightClick",Any).Invoke(slot,null);
            rows["auto"]="ActionBarSlot.OnRightClick once";
            var selected=actor.AutoUseAbility;
            if(group.ToggleState) group.OnClick();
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
                harmony.Patch(payment,null,Hook("FollowPayment",Priority.Last-10));
                using(var stock=new AmmunitionScope())
                {
                    foreach(string key in preloadOnly ? new[]{"replaceOrdinary","miss"} : pilot ? new[]{"replaceFull"} : edges ? new[]{"replaceOrdinary","switch","last"} :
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
                            commits=current;
                        }
                        Game.Instance.IsPaused=true;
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
                        if(!pilot && !miss)
                        {
                            var successor=row["successorReceipts"] as JArray;
                            bool acidNext=key=="replaceFull" || key=="durableFull" || key=="replaceOrdinary";
                            string acidContact="Acid/"+survivor.UniqueId+"/"+actor.UniqueId+"/2";
                            Expect(successor!=null && successor.Count>=2 &&
                                (int?)successor[0]["commandId"]!=Id19(cmd) &&
                                successor.Take(2).All(e=>(string)e["targetId"]==survivor.UniqueId && (bool?)e["observed"]?["hit"]==true) &&
                                (string)successor[0]["receipt"]=="ordinary/1/0" && (int?)successor[0]["applied"]==0 &&
                                (string)successor[1]["receipt"]==(acidNext?"live":"ordinary")+"/1/0" &&
                                (bool?)successor[1]["delivered"]==acidNext &&
                                (acidNext ? (int?)successor[1]["applied"]>0 && (string)successor[1]["contact"]==acidContact :
                                    (int?)successor[1]["applied"]==0),key+" independent successor");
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
                            (bool?)dual["off"]["attachmentCommitted"]==false &&
                            (int)dual["afterMain"]==initialUses-1 && Uses(actor)==initialUses-1 &&
                            (string)paidItem["layerStatus"]=="Present" && (string)kept["record"]==(string)paidItem["record"] &&
                            (long?)kept["deadlineTicks"]==(long?)paidItem["deadlineTicks"] &&
                            ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon,gun) && ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon,second) &&
                            (int)kept["loadedRounds"]==1 && (int)other["loadedRounds"]==1 &&
                            (string)other["layerStatus"]=="Absent" && (int)stock.Counts()["paperCartridges"]==10,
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
                foreach(var m in new[]{payment,ended,action})harmony.Unpatch(m,HarmonyPatchType.All,harmony.Id);
            }
        }
    }
}
