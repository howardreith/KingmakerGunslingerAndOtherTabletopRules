using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UI.ActionBar;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Only the disposable encounter is unpaused. A startup pause and
        // initiative are observations, never reasons to replace a pending cast.
        private static JObject Entry296(UnitEntityData actor, ItemEntityWeapon gun, AmmunitionScope stock, UnitUseAbility cmd)
        {
            var cd=actor.CombatState.Cooldown;
            return new JObject {
                ["time"]=Now(), ["frame"]=Time.frameCount, ["paused"]=Game.Instance.IsPaused,
                ["initiative"]=cd.Initiative, ["standard"]=cd.StandardAction, ["move"]=cd.MoveAction,
                ["swift"]=cd.SwiftAction, ["ready"]=actor.HasStandardAction(),
                ["canAct"]=actor.Descriptor.State.CanAct, ["combat"]=actor.IsInCombat,
                ["actor"]=actor.UniqueId, ["uses"]=Uses(actor), ["paper"]=stock.Counts()["paperCartridges"],
                ["command"]=Id19(cmd), ["kind"]=cmd?.Type.ToString(), ["started"]=cmd?.IsStarted,
                ["owns"]=cmd!=null && cmd.Executor==actor, ["inSlot"]=cmd!=null && actor.Commands.Raw.Contains(cmd),
                ["queued"]=cmd!=null && actor.Commands.Queue.Contains(cmd), ["ended"]=cmd?.IsFinished, ["acted"]=cmd?.IsActed,
                ["result"]=cmd?.Result.ToString(), ["item"]=Id19(gun),
                ["primary"]=ReferenceEquals(gun,actor.Body.PrimaryHand.MaybeWeapon), ["layer"]=ItemProof(gun)
            };
        }

        private IEnumerable<object> EntryBar296(UnitEntityData actor, ItemEntityWeapon gun,
            UnitEntityData victim,AmmunitionScope stock,JObject row,bool full)
        {
            actor.AutoUseAbility=null;
            actor.IsBrainActive=false;
            // Bind the selected companion's UI before using its saved bar.
            // Reuse the real palette slot exactly as the isolated pairs do.
            SelectAsPlayer(actor);
            foreach(var wait in Frames(30))yield return wait;
            var reload=(BlueprintAbility)ProductStatic(Bootstrap,"ReloadTestMusketAbility");
            var group=ActionBarManager.Instance.Group.GroupElements.First(g=>g.SlotType==ActionBarSlotType.ActivatableAbility);
            if(!group.ToggleState)group.OnClick();
            foreach(var wait in Frames(20))yield return wait;
            var palette=group.GetComponentsInChildren<ActionBarGroupSlot>(false).Single(s=>ReferenceEquals(SlotFact(s),reload));
            RevealIconRow(palette.transform);
            actor.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility {Unit=actor,ActivatableAbility=Toggle(actor)},0);
            actor.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility {Unit=actor,ActivatableAbility=FullAttackArm(actor)},1);
            actor.UISettings.SetSlot(palette.MechanicSlot,2);
            if(group.ToggleState)group.OnClick();
            var button=actor.UISettings.GetSlot(2,actor);
            row["slot"]=button.GetType().Name;
            actor.Descriptor.AddBuff(ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeHasteBuff),actor,TimeSpan.FromMinutes(2));
            Fight(actor,victim);
            Game.Instance.IsPaused=false;
            foreach(var wait in Frames(15))yield return wait;
            Game.Instance.IsPaused=true;
            var off=new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(off);
            SetState(off,EmptyNormal());
            SetState(gun,EmptyNormal());
            var selector=SelectionToggle(actor);
            if(selector!=null)selector.IsOn=false;
            Toggle(actor).IsOn=false;
            FullAttackArm(actor).IsOn=full;
            stock.Exactly(0,0,12);
            actor.Body.SecondaryHand.RemoveItem(false);
            foreach(var wait in Frames(5))yield return wait;
            var log=new FollowTrace {Actor=actor,Target=victim,Weapon=gun,Firearm=true,Stock=stock,Watch=observer};
            follow=log;
            row["events"]=log.Events;
            row["full"]=full;
            row["available"]=button.IsPossibleActive;
            var samples=new JArray();
            row["samples"]=samples;
            var start=Entry296(actor,gun,stock,null);
            row["before"]=start;
            button.OnClick();
            var command=actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitUseAbility>()
                .FirstOrDefault(c=>!c.IsFinished && c.Spell.Blueprint==reload);
            row["issue"]=Entry296(actor,gun,stock,command);
            double end=Time.realtimeSinceStartup+18, last=-1;
            Game.Instance.IsPaused=false;
            while(command!=null && Time.realtimeSinceStartup<end &&
                (!command.IsFinished || (command.ExecutionProcess!=null && !command.ExecutionProcess.IsEnded)))
            {
                yield return null;
                if(Now()-last>=0.25 || Game.Instance.IsPaused)
                {
                    if(samples.Count<100)samples.Add(Entry296(actor,gun,stock,command));
                    last=Now();
                }
                if(Game.Instance.IsPaused && actor.IsInCombat && row["pauseCleared"]==null)
                {
                    row["pauseCleared"]=Time.frameCount;
                    Game.Instance.IsPaused=false;
                }
            }
            var after=Entry296(actor,gun,stock,command);
            row["end"]=after;
            Game.Instance.IsPaused=true;
            follow=null;
            var receipts=log.Events.Where(e=>(string)e["event"]=="reload").ToArray();
            row["timeout"]=command!=null && !command.IsFinished;
            row["passed"]=command!=null && command.IsFinished && command.IsActed &&
                command.Result==UnitCommand.ResultType.Success && command.Executor==actor &&
                (bool)after["primary"] && (bool)start["combat"] && (int)after["paper"]==11 &&
                receipts.Length==1 && (int?)receipts[0]["before"]?["origin"]?["command"]==Id19(command) &&
                (bool?)receipts[0]["before"]["origin"]["exact"]==true && (bool?)receipts[0]["paid"]==full &&
                (int?)after["layer"]["loadedRounds"]==1 && (string)after["layer"]["layerStatus"]==(full?"Present":"Absent") &&
                (int)after["uses"]==(int)start["uses"]-(full?1:0);
            if(!(bool)row["passed"])
                row["noDebit"]=(int)after["uses"]==(int)start["uses"] && (int)after["paper"]==12;
            Expect((bool)row["passed"],"entry bar "+full);
        }

        private IEnumerable<object> Single296(UnitEntityData actor, ItemEntityWeapon main, UnitEntityData target,
            AmmunitionScope stock,JObject row,bool full)
        {
            actor.IsBrainActive=false;
            var choice=new JObject();
            LevelWith(actor,Blueprint<BlueprintCharacterClass>("class"),1,new Pick[0],choice,true);
            HandlingFeats(actor);
            actor.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"));
            var off=new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(off);
            actor.View.HandsEquipment.UpdateAll();
            AutoUseReload(actor);
            var lightning=(BlueprintBuff)Member(Member(ProductStatic(Bootstrap,"GunslingerClass"),"LightningReload"),"UsedMarker");
            SetState(main,EmptyNormal());
            SetState(off,EmptyNormal());
            stock.Exactly(0,0,4);
            SelectionToggle(actor).IsOn=false;
            Toggle(actor).IsOn=true;
            row["prior"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
            row["donor"]=ItemProof(main);
            if(!full)foreach(var w in EligiblePreparation(actor,row,"carry"))yield return w;
            if(full)FullAttackArm(actor).IsOn=true;
            QueueNatural(19);
            try { Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(actor,target,main,0)); }
            finally { CancelNatural(); }
            var unavailable=Product("KingmakerGunslinger.Firing.AutomaticAttackAvailability").GetMethod("Unavailable",Any);
            var factory=Product(DualType17).GetMethods(Any).Single(m=>m.Name=="MayConstructAttack" && m.GetParameters().Length==2);
            row["selection"]=Id19(actor.AutoUseAbility);
            row["primaryFree"]=Free17(actor,main);
            row["fired"]=UsedAllowance(actor);
            row["purchased"]=PreparationSpent(actor);
            row["full"]=FullAttackArm(actor).IsOn;
            row["basic"]=Toggle(actor).IsOn;
            row["bothBlocked"]=(bool)unavailable.Invoke(null,new object[]{actor}) &&
                !(bool)factory.Invoke(null,new object[]{actor,null});
            SetState(off,PaperLoaded());
            int start=observer.Shots.Count, uses=Uses(actor), grit=Grit(actor);
            var before=stock.Counts();
            row["uses"]=uses;row["stock"]=before;row["grit"]=grit;
            row["empty"]=ItemProof(main);row["ordinary"]=ItemProof(off);
            row["available"]=!(bool)unavailable.Invoke(null,new object[]{actor}) &&
                (bool)factory.Invoke(null,new object[]{actor,null});
            var order=new UnitAttack(target){ IsSingleAttack=true };
            row["command"]=Id19(order);row["target"]=target.UniqueId;row["actor"]=actor.UniqueId;
            QueueNatural(19);
            actor.Commands.Run(order);
            Game.Instance.IsPaused=false;
            double end=Time.realtimeSinceStartup+12;
            while(!order.IsFinished && Time.realtimeSinceStartup<end)yield return null;
            Game.Instance.IsPaused=true;
            CancelNatural();
            Rolls17(actor,order,main,off,start,row);
            row["result"]=order.Result.ToString();
            row["acted"]=order.IsActed;
            row["after"]=ItemProof(main);row["secondaryAfter"]=ItemProof(off);
            row["usesAfter"]=Uses(actor);row["stockAfter"]=stock.Counts();
            row["lightning"]=OnUnit(actor,lightning)!=null;
            var shot=row["rolls"].First;
            row["passed"]=(bool)row["bothBlocked"] && (bool)row["available"] && (bool)row["primaryFree"] &&
                (bool)row["full"]==full && (bool)row["basic"]!=full && (bool)row["fired"] && (bool)row["purchased"]==full &&
                LivePreparation(row["donor"]) && (int)row["allRolls"]==1 && order.IsActed && !order.IsFullAttack &&
                (bool?)shot?["bound"]==true && (string)shot["hand"]=="secondary" && (string)shot["receipt"]=="ordinary/1/0" &&
                (int?)shot["itemId"]==Id19(off) && (string)shot["targetId"]==target.UniqueId &&
                (int)row["empty"]["loadedRounds"]==0 && (int)row["after"]["loadedRounds"]==0 &&
                (int)row["secondaryAfter"]["loadedRounds"]==0 && !(bool)row["lightning"] && Grit(actor)==grit &&
                Uses(actor)==uses && JToken.DeepEquals(before,row["stockAfter"]);
            Expect((bool)row["passed"],"ordinary single offhand "+full);
        }

        private static void Resume296(object __0, UnitCommand __result)
        {
            var log=follow;
            if(log==null || !ReferenceEquals(Member(__0,"Executor"),log.Actor))return;
            var reload=Member(__0,"Reload") as UnitUseAbility;
            var e=log.Record("resumeAttempt",reload);
            e["queuedAttack"]=Id19(__result);
            e["live"]=ItemProof(log.Weapon);
            e["held"]=Member(__0,"Held")!=null;
            e["target"]=((UnitEntityData)Member(__0,"Target")).UniqueId;
        }

        private IEnumerable<object> Delayed296(UnitEntityData actor,ItemEntityWeapon gun,UnitEntityData enemy,
            AmmunitionScope stock,JObject row,string change)
        {
            SetState(gun,EmptyNormal());
            FullAttackArm(actor).IsOn=true;
            AutoUseReload(actor);
            var selected=actor.AutoUseAbility;
            stock.Exactly(0,0,5);
            row["donor"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
            row["donorRound"]=ItemProof(gun);
            QueueNatural(19);
            try { Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(actor,enemy,gun,0)); }
            finally { CancelNatural(); }
            int start=observer.Shots.Count,uses=Uses(actor);
            var log=new FollowTrace {Actor=actor,Target=enemy,Weapon=gun,Firearm=true,Stock=stock,Watch=observer};
            row["events"]=log.Events;
            follow=log;
            row["before"]=log.Snapshot(null);
            // The native attack factory converts an empty-gun attack to a
            // reload. No ClickUnitHandler, order proposal, or artificial binding.
            var cmd=UnitAttack.CreateAttackCommand(actor,enemy) as UnitUseAbility;
            if(cmd==null){Expect(false,"no independent opening "+change);yield break;}
            actor.Commands.Run(cmd);
            row["issued"]=log.Snapshot(cmd);
            actor.IsBrainActive=true;
            Game.Instance.IsPaused=false;
            double limit=Time.realtimeSinceStartup+10;
            while(Time.realtimeSinceStartup<limit && !log.Events.Any(e=>(string)e["event"]=="resumeAttempt"))
                yield return null;
            Game.Instance.IsPaused=true;
            actor.IsBrainActive=false;
            row["committed"]=ItemProof(gun);
            row["stopAt"]=log.Snapshot(cmd);
            row["enemy"]=enemy.UniqueId;
            var controller=Game.Instance.TurnBasedCombatController;
            if(change=="stop")actor.Commands.InterruptAll(true);
            else if(change=="move")
            {
                var move=new UnitMoveTo(actor.Position+(actor.Position-enemy.Position).normalized*1.4f,0.3f);
                actor.Commands.Run(move);
                row["move"]=log.Snapshot(move);
                row["move"]["ownsMove"]=move.Executor==actor && (actor.Commands.Raw.Contains(move) || actor.Commands.Queue.Contains(move));
            }
            else
            {
                Game.Instance.Player.MainCharacter.Value.JoinCombat();
                Game.Instance.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue=true;
                controller.Activate();
            }
            row["immediate"]=log.Snapshot(cmd);
            bool queued=false,cleared=false,turn=false;
            int extra=0;
            limit=Time.realtimeSinceStartup+(change=="turn"?24:12);
            Game.Instance.IsPaused=false;
            while(Time.realtimeSinceStartup<limit && extra<24)
            {
                yield return null;
                if(change=="turn" && CombatController.IsInTurnBasedCombat())
                {
                    var active=controller.CurrentTurn;
                    turn |= active?.Unit==actor;
                    if(active!=null && active.Unit!=actor &&
                        (active.Status==TurnController.TurnStatus.Acting || active.Status==TurnController.TurnStatus.Preparing))
                        active.ForceToEnd(true);
                }
                if(!cleared && !UsedAllowance(actor))
                {
                    cleared=true;
                    row["cleared"]=log.Snapshot(cmd);
                }
                if(cleared) extra++;
                if(actor.Commands.Raw.Concat(actor.Commands.Queue).Any(c=>c is UnitAttack && !c.IsFinished))queued=true;
            }
            Game.Instance.IsPaused=true;
            row["turn"]=turn;row["queued"]=queued;
            row["after"]=log.Snapshot(cmd);
            row["kept"]=ItemProof(gun);
            row["shots"]=observer.Shots.Skip(start).Count(p=>p.Key.Initiator==actor);
            var resumes=log.Events.Where(e=>(string)e["event"]=="resumeAttempt").ToList();
            var loads=log.Events.Where(e=>(string)e["event"]=="reload").ToList();
            row["passed"]=LivePreparation(row["donorRound"]) && (bool)row["before"]["allowanceSpent"] &&
                (int)row["issued"]["order"]==0 && (int)row["issued"]["current"]==0 &&
                loads.Count==1 && (bool?)loads[0]["paid"]==true &&
                (string)loads[0]["before"]?["origin"]?["occasion"]=="Opening" &&
                (int?)loads[0]["before"]["origin"]["command"]==Id19(cmd) &&
                (bool?)loads[0]["before"]["origin"]["exact"]==true &&
                resumes.Count==1 && (bool)resumes[0]["allowanceSpent"] && (int)resumes[0]["queuedAttack"]==0 &&
                (int)resumes[0]["command"]==Id19(cmd) && (string)resumes[0]["target"]==enemy.UniqueId &&
                (bool)row["stopAt"]["allowanceSpent"] && !enemy.Descriptor.State.IsDead &&
                ReferenceEquals(actor.AutoUseAbility,selected) && !actor.IsBrainActive && !queued &&
                (change!="turn" || turn) && (change!="move" || (bool)row["move"]["ownsMove"]) &&
                cleared && extra>=24 && (int)row["shots"]==0 && Uses(actor)==uses-1 &&
                (int)stock.Counts()["paperCartridges"]==3 && SamePaid22(row["committed"],row["kept"]);
            Expect((bool)row["passed"],"autonomous wait "+change);
            follow=null;
        }

        private IEnumerator<object> Review296(string scenario)
        {
            var game=Game.Instance;
            game.IsPaused=true;
            var rows=new JObject();
            Record["review296"]=rows;
            var harmony=HarmonyInstance.Create("KmgLoaderCompatHarness.Review296");
            var prepare=Product(GunChemistRuntimeType).GetMethod("PrepareReload",Any);
            var payment=Product(GunChemistRuntimeType).GetMethod("AfterReload",Any);
            var purpose=Product(Factory19).GetMethod("Purpose",Any);
            var resume=Product(Factory19).GetMethod("ResumeAttack",Any);
            var ended=typeof(UnitCommand).GetMethod("OnEnded",Any);
            var prior=SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod(name,Any));
            var actors=new List<UnitEntityData>();
            try
            {
                harmony.Patch(payment,null,Hook("FollowPayment"));
                harmony.Patch(prepare,Hook("ObservePrepare"));
                harmony.Patch(purpose,null,Hook("ObserveOrigin"));
                harmony.Patch(resume,null,Hook("Resume296"));
                harmony.Patch(ended,null,Hook("EndFollow"));
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue=false;
                game.TurnBasedCombatController.Activate();
                using(var stock=new AmmunitionScope())
                foreach(var name in scenario=="single"?new[]{"full","basic"}:
                    scenario=="entry"?new[]{"full","off"}:new[]{"stop","move","turn"})
                {
                    if(name=="off" && (bool?)rows["full"]?["passed"]==true)break;
                    var actor=BoundaryChemist(out var gun,out var pool,out var next,true);
                    actor.IsBrainActive=false;
                    var target=Dummy(actor,actor.Position+actor.OrientationDirection*5f);
                    var row=new JObject();
                    rows[name]=row;
                    row["isolation"]=IsolateAttackWitnesses(actor,target);
                    actors.Add(actor); actors.Add(target);
                    actor.Descriptor.Resources.Restore(pool);
                    if(Uses(actor)>11)actor.Descriptor.Resources.Spend(pool,Uses(actor)-11);
                    if(scenario=="entry")
                    {
                        foreach(var w in EntryBar296(actor,gun,target,stock,row,name=="full"))yield return w;
                        continue;
                    }
                    Fight(actor,target);
                    game.IsPaused=false;
                    double start=Now(),cap=Time.realtimeSinceStartup+15;
                    while(Now()-start<6.6 && Time.realtimeSinceStartup<cap)
                    {
                        yield return null;
                        if(game.IsPaused && actor.IsInCombat)game.IsPaused=false;
                    }
                    game.IsPaused=true;
                    row["ready"]=Entry296(actor,gun,stock,null);
                    if(scenario=="single")
                    {
                        foreach(var w in Single296(actor,gun,target,stock,row,name=="full"))yield return w;
                    }
                    else
                    {
                        foreach(var w in Delayed296(actor,gun,target,stock,row,name))yield return w;
                    }
                    follow=null;
                }
            }
            finally
            {
                follow=null;
                pendingLoad=reloadOrigin=null;
                loadWeapon=null;
                CancelNatural();
                foreach(var m in new[]{payment,prepare,purpose,resume,ended})harmony.Unpatch(m,HarmonyPatchType.All,harmony.Id);
                foreach(var u in actors)u.CombatState.LeaveCombat();
                game.Player.MainCharacter.Value.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue=prior;
                game.TurnBasedCombatController.Activate();
            }
        }
    }
}
